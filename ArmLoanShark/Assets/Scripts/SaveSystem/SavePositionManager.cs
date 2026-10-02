using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BitWave_Labs.AnimatedTextReveal;
using DG.Tweening;
using PixeLadder.EasyTransition;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class GameSaveData
{
    public int version;
    public int chapterIndex;
    public int eventIndex;
    public float posX, posY, posZ;
    public float rotY;
    public string lastTargetId;
    public string savedAt;
    public List<string> itemIds;
    public List<SavedBoolState> collectedObjects;
    public List<SavedBoolState> solvedPuzzles;
    public List<SavedBoolState> doors;
    public List<SavedBoolState> usedDialogues;
    public List<SavedBoolState> changedObjects;
    public List<SavedBoolState> cemeteryFound;
    public List<SavedBoolState> pcPoweredOn;
}

[Serializable]
public class PositionSaveData { public float x, y, z; }

[DefaultExecutionOrder(1000)]
public class SavePositionManager : MonoBehaviour
{
    public static bool SkipPositionLoad = false;

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text saveTxt;
    [SerializeField] private AnimatedTextReveal _animatedTextReveal;
    [SerializeField] private Transform initialSpawn;

    [Header("Auto-Save")]
    [SerializeField] private float autoSaveInterval = 60f;

    private string _savePathOverride;
    private string SaveFilePath => _savePathOverride ?? Path.Combine(Application.persistentDataPath, "savegame.json");
    private bool _autoStartSuppressed;
    private bool _preserveFailedSave;
    private bool _restartPending;
    private Coroutine _feedbackCoroutine;
    private Tween _feedbackTween;
    private Dictionary<string, bool> _objectBaseline;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        _objectBaseline = WorldSaveState.CaptureObjectBaseline();
        if (!SkipPositionLoad && HasSave())
        {
            var director = GetComponent<GameDirector>();
            if (director != null)
            {
                director.SuppressAutoStart();
                _autoStartSuppressed = true;
            }
        }
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _objectBaseline = WorldSaveState.CaptureObjectBaseline();
        if (playerTransform == null)
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null) playerTransform = player.transform;
        }

        if (!_restartPending) return;
        _restartPending = false;
        StartCoroutine(RestartAfterSceneLoaded());
    }

    private IEnumerator RestartAfterSceneLoaded()
    {
        yield return null;
        Inventory.Instance?.Clear();
        GameDirector.Instance?.SetState(GameState.Exploring);
        GameDirector.Instance?.JumpToChapter(0);
    }

    void Start()
    {
        if (SkipPositionLoad)
            SkipPositionLoad = false;
        else if (HasSave())
        {
            if (!TryLoadGame())
            {
                SetPlayerPosition(initialSpawn != null ? initialSpawn.position : Vector3.zero);
                if (_autoStartSuppressed) GetComponent<GameDirector>()?.StartGame();
            }
        }
        else
        {
            SetPlayerPosition(initialSpawn != null ? initialSpawn.position : Vector3.zero);
            if (_autoStartSuppressed) GetComponent<GameDirector>()?.StartGame();
        }

        StartCoroutine(AutoSaveRoutine());
    }

    void OnApplicationQuit() => SaveGame();
    void OnApplicationPause(bool paused) { if (paused) SaveGame(); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.U)) SaveGame();
        if (Input.GetKeyDown(KeyCode.I)) LoadGame();
        if (Input.GetKeyDown(KeyCode.O)) { DeleteSave(); ShowFeedback("Save deletado.", 2f); }
    }


    public void SaveGame()
    {
        if (_preserveFailedSave || playerTransform == null || GameDirector.Instance == null || Inventory.Instance == null) return;

        try
        {
            // Escondido numa cova: salva o lugar de saída, senão o load nasce dentro do buraco.
            var cemetery = FindAnyObjectByType<CemetaryManager>();
            Vector3 position = cemetery != null && cemetery.IsHiding ? cemetery.ExitPosition : playerTransform.position;

            var data = new GameSaveData
            {
                version = 5,
                chapterIndex = GameDirector.Instance.ChapterIndex,
                eventIndex = GameDirector.Instance.EventIndex,
                posX = position.x,
                posY = position.y,
                posZ = position.z,
                rotY = playerTransform.eulerAngles.y,
                lastTargetId = SceneTransitioner.Instance != null ? SceneTransitioner.Instance.LastTargetId : "",
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                itemIds = Inventory.Instance.CaptureItemIds(),
                collectedObjects = WorldSaveState.Capture<CollectableInteractable>(c => c.IsCollected),
                solvedPuzzles = WorldSaveState.Capture<PuzzleInteractable>(p => p.IsSolved),
                doors = WorldSaveState.Capture<Door>(d => d.IsOpen),
                usedDialogues = WorldSaveState.Capture<DialogueTriggerInteractable>(d => d.IsUsed),
                changedObjects = WorldSaveState.CaptureChangedObjects(_objectBaseline),
                cemeteryFound = WorldSaveState.Capture<PcBrowserUI>(b => b.IsCemeteryFound),
                pcPoweredOn = WorldSaveState.Capture<PcController>(p => p.IsPoweredOn)
            };
            string tempPath = SaveFilePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(SaveFilePath))
                File.Replace(tempPath, SaveFilePath, SaveFilePath + ".bak");
            else
                File.Move(tempPath, SaveFilePath);
            if (isActiveAndEnabled)
            {
                CancelFeedback();
                _feedbackCoroutine = StartCoroutine(FeedbackRoutine("Salvando...", "Jogo salvo!"));
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Save] Erro ao salvar: {ex.Message}");
        }
    }

    public void LoadGame() => TryLoadGame();

    private bool TryLoadGame()
    {
        if (!HasSave()) return false;

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null || string.IsNullOrEmpty(data.savedAt)
                || data.chapterIndex < 0 || data.eventIndex < 0
                || !IsFinite(data.posX) || !IsFinite(data.posY) || !IsFinite(data.posZ) || !IsFinite(data.rotY))
                throw new InvalidDataException("Dados de save inválidos.");

            if (data.version >= 2)
            {
                if (data.itemIds == null || data.collectedObjects == null || data.solvedPuzzles == null
                    || data.doors == null || data.usedDialogues == null)
                    throw new InvalidDataException("Estado do mundo incompleto no save.");
                if (Inventory.Instance == null && data.itemIds.Count > 0)
                    throw new InvalidDataException("Inventário não encontrado para carregar o save.");
            }
            if (data.version >= 3 && data.changedObjects == null)
                throw new InvalidDataException("Objetos da cena ausentes no save.");
            if (data.version >= 4 && data.cemeteryFound == null)
                throw new InvalidDataException("Estado do PC ausente no save.");
            if (data.version >= 5 && data.pcPoweredOn == null)
                throw new InvalidDataException("Estado de energia do PC ausente no save.");

            if (!string.IsNullOrEmpty(data.lastTargetId))
            {
                var targetTransform = SceneTransitionTarget.FindById(data.lastTargetId);
                if (targetTransform != null)
                {
                    SceneTransitioner.Instance?.TeleportPlayer(targetTransform);
                }
            }

            SetPlayerPosition(new Vector3(data.posX, data.posY, data.posZ),
                              Quaternion.Euler(0f, data.rotY, 0f));

            // Legacy saves only contain position and narrative progress.
            if (data.version >= 2)
            {
                Inventory.Instance?.RestoreItemIds(data.itemIds);
                if (data.version >= 3) WorldSaveState.RestoreObjects(data.changedObjects, _objectBaseline);
                WorldSaveState.Restore<CollectableInteractable>(data.collectedObjects, (c, value) => c.RestoreCollected(value));
                WorldSaveState.Restore<PuzzleInteractable>(data.solvedPuzzles, (p, value) => p.RestoreSolved(value));
                WorldSaveState.Restore<Door>(data.doors, (d, value) => d.RestoreOpen(value));
                WorldSaveState.Restore<DialogueTriggerInteractable>(data.usedDialogues, (d, value) => d.RestoreUsed(value));
                if (data.version >= 4)
                    WorldSaveState.Restore<PcBrowserUI>(data.cemeteryFound, (b, value) => b.RestoreCemeteryFound(value));
                if (data.version >= 5)
                    WorldSaveState.Restore<PcController>(data.pcPoweredOn, (p, value) => p.RestorePoweredOn(value));
            }

            GameDirector.Instance?.LoadSavedState(data.chapterIndex, data.eventIndex);

            Debug.Log($"[Save] Jogo carregado — cap.{data.chapterIndex} evt.{data.eventIndex}");
            _preserveFailedSave = false;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Save] Erro ao carregar save (corrompido?): {ex.Message}");
            // Keep the original file available for recovery; autosave must not overwrite it.
            _preserveFailedSave = true;
            return false;
        }
    }

    public void DeleteSave()
    {
        if (File.Exists(SaveFilePath))
            File.Delete(SaveFilePath);
        _preserveFailedSave = false;
    }

    public bool HasSave() => File.Exists(SaveFilePath);

    public void ResetGame()
    {
        Time.timeScale = 1f;
        DeleteSave();
        PauseMenuUI.Instance?.ForceClose();
        Inventory.Instance?.Clear();
        _restartPending = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SavePosition() => SaveGame();
    public void LoadPosition() => LoadGame();

    // ── Private ───────────────────────────────────────────────────────────────

    private void SetPlayerPosition(Vector3 position, Quaternion rotation = default)
    {
        if (playerTransform == null) return;
        var cc = playerTransform.GetComponent<CharacterController>();
        bool wasEnabled = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        playerTransform.position = position;
        if (rotation != default)
            playerTransform.rotation = rotation;
        if (cc != null) cc.enabled = wasEnabled;
    }

    private IEnumerator AutoSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(1f, autoSaveInterval));

            var state = GameDirector.Instance != null ? GameDirector.Instance.CurrentState : GameState.Exploring;
            if (state == GameState.Dialogue || state == GameState.Cutscene) continue;

            SaveGame();
        }
    }

    private IEnumerator FeedbackRoutine(string intermediate, string final)
    {
        if (saveTxt == null) yield break;
        saveTxt.alpha = 1f;
        saveTxt.text = intermediate;
        yield return new WaitForSecondsRealtime(1f);
        saveTxt.text = final;
        yield return new WaitForSecondsRealtime(2f);
        _feedbackTween = DOVirtual.Float(1f, 0f, 0.5f, v => saveTxt.alpha = v).SetUpdate(true).OnComplete(() => saveTxt.text = "");
    }

    private void ShowFeedback(string message, float duration)
    {
        CancelFeedback();
        _feedbackCoroutine = StartCoroutine(SimpleFeedback(message, duration));
    }

    private IEnumerator SimpleFeedback(string message, float duration)
    {
        if (saveTxt == null) yield break;
        saveTxt.alpha = 1f;
        saveTxt.text = message;
        yield return new WaitForSecondsRealtime(duration);
        _feedbackTween = DOVirtual.Float(1f, 0f, 0.5f, v => saveTxt.alpha = v).SetUpdate(true).OnComplete(() => saveTxt.text = "");
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private void CancelFeedback()
    {
        if (_feedbackCoroutine != null) StopCoroutine(_feedbackCoroutine);
        _feedbackCoroutine = null;
        _feedbackTween?.Kill();
        _feedbackTween = null;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        CancelFeedback();
    }
}
