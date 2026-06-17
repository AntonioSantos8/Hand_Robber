using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton que orquestra toda a narrativa.
/// Controla o estado do jogo, capítulos e sequência de eventos.
/// </summary>
public class GameDirector : MonoBehaviour
{
    // ── Singleton ────────────────────────────────────────────────────────────
    public static GameDirector Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Narrative")]
    [SerializeField] private List<SceneChapter> chapters;
    [SerializeField] private bool autoStartOnAwake = true;

    // ── State ─────────────────────────────────────────────────────────────────
    public GameState CurrentState { get; private set; } = GameState.Exploring;
    public SceneChapter CurrentChapter => chapters != null && _chapterIndex < chapters.Count
        ? chapters[_chapterIndex] : null;

    private int _chapterIndex = 0;
    private int _eventIndex = 0;
    private bool _isProcessing = false;
    [SerializeField] private PlayerController _player;
    private SavePositionManager _savePositionManager;
    private EventsFunc _eventsFunc;
    // ── Events ────────────────────────────────────────────────────────────────
    /// <summary>Disparado sempre que o GameState muda.</summary>
    public event Action<GameState> OnStateChanged;

    /// <summary>Disparado quando um novo capítulo começa.</summary>
    public event Action<SceneChapter> OnChapterStarted;

    /// <summary>Disparado quando todos os capítulos terminam.</summary>
    public event Action OnNarrativeCompleted;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _savePositionManager = GetComponent<SavePositionManager>();
        _eventsFunc = GetComponent<EventsFunc>();
    }

    void Start()
    {
        if (autoStartOnAwake) StartCurrentChapter();
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.U))
            _savePositionManager.SavePosition();
        if (Input.GetKeyDown(KeyCode.I))
            _savePositionManager.LoadPosition();
        if (Input.GetKeyDown(KeyCode.O))
            _savePositionManager.DeleteSave();
    }
    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Muda o estado do jogo e notifica todos os ouvintes.
    /// Controla automaticamente o player (movimento/look/cursor).
    /// </summary>
    public void SetState(GameState newState)
    {
        if (CurrentState == newState) return;

        CurrentState = newState;
        ApplyStateEffects(newState);
        OnStateChanged?.Invoke(newState);
    }

    /// <summary>
    /// Avança para o próximo evento do capítulo atual.
    /// Chamado por DialogueManager, Interactable, CutscenePlayer, etc.
    /// </summary>
    public void AdvanceEvent()
    {
        if (_isProcessing) return;

        _eventIndex++;
        print($"[GameDirector] Avançando para evento {_eventIndex} do capítulo {_chapterIndex}.");
        var chapter = CurrentChapter;
        if (chapter == null || _eventIndex >= chapter.Events.Count)
        {
            LoadNextChapter();
            return;
        }

        ExecuteCurrentEvent();
    }

    /// <summary>Pula para um capítulo específico pelo índice.</summary>
    public void JumpToChapter(int index)
    {
        if (index < 0 || index >= chapters.Count)
        {
            Debug.LogWarning($"[GameDirector] Capítulo {index} não existe.");
            return;
        }
        _chapterIndex = index;
        _eventIndex = 0;
        StartCurrentChapter();
    }

    /// <summary>Pula para um capítulo pelo nome.</summary>
    public void JumpToChapter(string chapterName)
    {
        int idx = chapters.FindIndex(c => c.ChapterName == chapterName);
        if (idx < 0) { Debug.LogWarning($"[GameDirector] Capítulo '{chapterName}' não encontrado."); return; }
        JumpToChapter(idx);
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void StartCurrentChapter()
    {
        var chapter = CurrentChapter;
        if (chapter == null) { Debug.LogWarning("[GameDirector] Nenhum capítulo configurado."); return; }

        _eventIndex = 0;
        _isProcessing = false;

        OnChapterStarted?.Invoke(chapter);

        if (!string.IsNullOrEmpty(chapter.MissionText))
            _eventsFunc?.ChangeMissionText(chapter.MissionText);

        if (!string.IsNullOrEmpty(chapter.SceneName) && SceneManager.GetActiveScene().name != chapter.SceneName)
            SceneManager.LoadScene(chapter.SceneName);
        else
            ExecuteCurrentEvent();
    }
    private void ExecuteCurrentEvent()
    {
        var chapter = CurrentChapter;
        if (chapter == null || _eventIndex >= chapter.Events.Count) return;

        var evt = chapter.Events[_eventIndex];
        if (evt == null) { AdvanceEvent(); return; }

        _isProcessing = true;
        evt.Execute(OnEventFinished);
    }

    private void OnEventFinished()
    {
        _isProcessing = false;
    }

    private void LoadNextChapter()
    {
        _chapterIndex++;
        if (_chapterIndex >= chapters.Count)
        {
            Debug.Log("[GameDirector] Narrativa completa.");
            OnNarrativeCompleted?.Invoke();
            return;
        }
        StartCurrentChapter();
    }

    private void ApplyStateEffects(GameState state)
    {
        if (_player == null) _player = FindAnyObjectByType<PlayerController>();
        var player = FindAnyObjectByType<PlayerController>();
        PlayerMotor playerMotor = _player.gameObject.GetComponent<PlayerMotor>();
        PlayerLook playerLook = _player.gameObject.GetComponent<PlayerLook>();
        if (player == null) return;

        switch (state)
        {
            case GameState.Exploring:
                playerMotor.UnlockMove();
                playerLook.UnlockLook();
                player.LockCursor();
                break;

            case GameState.Dialogue:
            case GameState.Cutscene:
                playerMotor.LockMove();
                playerLook.LockLook();
                break;

            case GameState.Inventory:
                playerMotor.LockMove();
                playerLook.LockLook();
                player.UnlockCursor();
                break;

            case GameState.Paused:
                playerMotor.LockMove();
                playerLook.LockLook();
                player.UnlockCursor();
                Time.timeScale = 0f;
                break;

            case GameState.GameOver:
                playerMotor.LockMove();
                playerLook.LockLook();
                Time.timeScale = 1f;
                break;
        }

        if (state != GameState.Paused)
            Time.timeScale = 1f;
    }
}
