using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    [Header("Narrative")]
    [SerializeField] private List<SceneChapter> chapters;
    [SerializeField] private bool autoStartOnAwake = true;

    [Header("Dev")]
    [SerializeField] private bool _devMode = false;

    public GameState CurrentState { get; private set; } = GameState.Exploring;
    public SceneChapter CurrentChapter => chapters != null && _chapterIndex < chapters.Count
        ? chapters[_chapterIndex] : null;

    private int _chapterIndex = 0;
    private int _eventIndex = 0;
    private bool _isProcessing = false;
    [SerializeField] private PlayerController _player;
    private EventsFunc _eventsFunc;

    public bool DevMode => _devMode;
    public int ChapterIndex => _chapterIndex;
    public int EventIndex => _eventIndex;
    public IReadOnlyList<SceneChapter> Chapters => chapters;

    public event Action<GameState> OnStateChanged;

    public event Action<SceneChapter> OnChapterStarted;

    public event Action OnNarrativeCompleted;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _eventsFunc = GetComponent<EventsFunc>();
    }

    void Start()
    {
        if (autoStartOnAwake) StartCurrentChapter();
        if (_devMode) DevPlayUI.SpawnIfNeeded();
    }

    public void SetState(GameState newState)
    {
        if (CurrentState == newState) return;

        CurrentState = newState;
        ApplyStateEffects(newState);
        OnStateChanged?.Invoke(newState);
    }

    // Sem parâmetro para poder ser arrastado em qualquer UnityEvent (On Left Click, Response, OnTrigger, etc.)
    public void SetStateExploring() => SetState(GameState.Exploring);
    public void SetStateDialogue()  => SetState(GameState.Dialogue);
    public void SetStateCutscene()  => SetState(GameState.Cutscene);
    public void SetStateInventory() => SetState(GameState.Inventory);
    public void SetStatePaused()    => SetState(GameState.Paused);
    public void SetStateGameOver()  => SetState(GameState.GameOver);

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

    public void JumpToChapter(string chapterName)
    {
        int idx = chapters.FindIndex(c => c.ChapterName == chapterName);
        if (idx < 0) { Debug.LogWarning($"[GameDirector] Capítulo '{chapterName}' não encontrado."); return; }
        JumpToChapter(idx);
    }

    public void SuppressAutoStart() => autoStartOnAwake = false;

    public void StartGame()
    {
        if (_isProcessing) return;
        StartCurrentChapter();
    }

    public void LoadSavedState(int chapterIndex, int eventIndex)
    {
        _chapterIndex = Mathf.Clamp(chapterIndex, 0, chapters.Count - 1);

        var chapter = CurrentChapter;
        _eventIndex   = (chapter != null && chapter.RestartFromBeginningOnLoad) ? 0 : Mathf.Max(0, eventIndex);
        _isProcessing = false;

        if (chapter == null) return;

        if (!string.IsNullOrEmpty(chapter.MissionText))
            _eventsFunc?.ChangeMissionText(chapter.MissionText);

        OnChapterStarted?.Invoke(chapter);
        ExecuteCurrentEvent();
    }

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

        if (!string.IsNullOrEmpty(evt.MissionText))
            _eventsFunc?.ChangeMissionText(evt.MissionText);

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
