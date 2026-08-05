using System;
using System.Collections;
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
    public int chapterIndex;
    public int eventIndex;
    public float posX, posY, posZ;
    public float rotY;
    public string lastTargetId;
    public string savedAt;
}

// Legacy alias kept so old JsonUtility files are still readable.
[Serializable]
public class PositionSaveData { public float x, y, z; }

public class SavePositionManager : MonoBehaviour
{
    // Set to true before a ChangeSceneEvent so Start() won't override the spawn point.
    public static bool SkipPositionLoad = false;

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text saveTxt;
    [SerializeField] private AnimatedTextReveal _animatedTextReveal; // kept for inspector compat
    [SerializeField] private Transform initialSpawn;

    [Header("Auto-Save")]
    [SerializeField] private float autoSaveInterval = 60f;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        // Suppress GameDirector auto-start so we control the startup sequence.
        if (HasSave())
            GetComponent<GameDirector>()?.SuppressAutoStart();
    }

    void Start()
    {
        if (SkipPositionLoad) { SkipPositionLoad = false; return; }

        if (!HasSave())
            SetPlayerPosition(initialSpawn != null ? initialSpawn.position : Vector3.zero);
        else
            LoadGame();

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

    // ── Public API ────────────────────────────────────────────────────────────

    public void SaveGame()
    {
        if (playerTransform == null || GameDirector.Instance == null) return;

        var data = new GameSaveData
        {
            chapterIndex = GameDirector.Instance.ChapterIndex,
            eventIndex = GameDirector.Instance.EventIndex,
            posX = playerTransform.position.x,
            posY = playerTransform.position.y,
            posZ = playerTransform.position.z,
            rotY = playerTransform.eulerAngles.y,
            lastTargetId = SceneTransitioner.Instance != null ? SceneTransitioner.Instance.LastTargetId : "",
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        try
        {
            File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
            Debug.Log($"[Save] Jogo salvo — cap.{data.chapterIndex} evt.{data.eventIndex} @ {data.savedAt}");
            StartCoroutine(FeedbackRoutine("Salvando...", "Jogo salvo!"));
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Save] Erro ao salvar: {ex.Message}");
        }
    }

    public void LoadGame()
    {
        if (!HasSave()) return;

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);

            // 1. Restore scene root
            if (!string.IsNullOrEmpty(data.lastTargetId))
            {
                var targetTransform = SceneTransitionTarget.FindById(data.lastTargetId);
                if (targetTransform != null)
                {
                    var st = targetTransform.GetComponent<SceneTransitionTarget>();
                    if (st?.SceneRoot != null)
                        SceneTransitioner.Instance?.SetActiveSceneRoot(st.SceneRoot);
                }
            }

            // 2. Restore player position
            SetPlayerPosition(new Vector3(data.posX, data.posY, data.posZ),
                              Quaternion.Euler(0f, data.rotY, 0f));

            // 3. Restore narrative state and resume
            GameDirector.Instance?.LoadSavedState(data.chapterIndex, data.eventIndex);

            Debug.Log($"[Save] Jogo carregado — cap.{data.chapterIndex} evt.{data.eventIndex}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Save] Erro ao carregar save (corrompido?): {ex.Message}");
            DeleteSave();
        }
    }

    public void DeleteSave()
    {
        if (File.Exists(SaveFilePath))
            File.Delete(SaveFilePath);
    }

    public bool HasSave() => File.Exists(SaveFilePath);

    /// <summary>Deleta o save e reinicia a cena atual do zero.</summary>
    public void ResetGame()
    {
        DeleteSave();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Legacy aliases so any external callers still compile.
    public void SavePosition() => SaveGame();
    public void LoadPosition() => LoadGame();

    // ── Private ───────────────────────────────────────────────────────────────

    private void SetPlayerPosition(Vector3 position, Quaternion rotation = default)
    {
        if (playerTransform == null) return;
        var cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerTransform.position = position;
        if (rotation != default)
            playerTransform.rotation = rotation;
        if (cc != null) cc.enabled = true;
    }

    private IEnumerator AutoSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(autoSaveInterval);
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
        DOVirtual.Float(1f, 0f, 0.5f, v => saveTxt.alpha = v).OnComplete(() => saveTxt.text = "");
    }

    private void ShowFeedback(string message, float duration)
    {
        StartCoroutine(SimpleFeedback(message, duration));
    }

    private IEnumerator SimpleFeedback(string message, float duration)
    {
        if (saveTxt == null) yield break;
        saveTxt.alpha = 1f;
        saveTxt.text = message;
        yield return new WaitForSecondsRealtime(duration);
        DOVirtual.Float(1f, 0f, 0.5f, v => saveTxt.alpha = v).OnComplete(() => saveTxt.text = "");
    }
}
