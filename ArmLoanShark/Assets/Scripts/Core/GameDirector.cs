using System;
using System.Collections.Generic;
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
    public SceneChapter CurrentChapter => chapters != null && _chapterIndex >= 0 && _chapterIndex < chapters.Count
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

    void OnDisable() => CancelCurrentEvent();

    void OnDestroy()
    {
        CancelCurrentEvent();
        if (Instance == this) Instance = null;
    }

    private void CancelCurrentEvent()
    {
        var chapter = CurrentChapter;
        if (chapter == null || chapter.Events == null || _eventIndex < 0 || _eventIndex >= chapter.Events.Count) return;
        chapter.Events[_eventIndex]?.Cancel();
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
        CancelCurrentEvent();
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
        CancelCurrentEvent();
        if (chapters == null || chapters.Count == 0)
        {
            Debug.LogWarning("[GameDirector] Nenhum capítulo configurado para carregar.");
            return;
        }

        // Save feito depois do último capítulo: a narrativa já acabou. Sem isso o load voltava pro
        // último evento e repetia ele (ex.: a cutscene do portão tocando na sala dos agiotas).
        if (chapterIndex >= chapters.Count)
        {
            _chapterIndex = chapters.Count;
            _eventIndex = 0;
            _isProcessing = false;
            CutsceneTarget.ApplyPlayedCutscenes(chapters, _chapterIndex, _eventIndex);
            return;
        }

        _chapterIndex = Mathf.Clamp(chapterIndex, 0, chapters.Count - 1);

        var chapter = CurrentChapter;
        int lastEvent = chapter?.Events != null ? chapter.Events.Count - 1 : -1;
        _eventIndex = (chapter != null && chapter.RestartFromBeginningOnLoad) || lastEvent < 0
            ? 0 : Mathf.Clamp(eventIndex, 0, lastEvent);
        _isProcessing = false;

        // Cutscenes que já passaram não tocam de novo; o que elas deixaram no mundo (ex.: portão aberto) é reaplicado.
        CutsceneTarget.ApplyPlayedCutscenes(chapters, _chapterIndex, _eventIndex);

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
        if (_chapterIndex >= chapters.Count) return;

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
        // Pausing must also work in scenes without a player.
        Time.timeScale = state == GameState.Paused ? 0f : 1f;
        if (_player == null) _player = FindAnyObjectByType<PlayerController>();
        if (_player == null) return;

        var playerMotor = _player.GetComponent<PlayerMotor>();
        var playerLook  = _player.GetComponent<PlayerLook>();

        switch (state)
        {
            case GameState.Exploring:
                playerMotor.UnlockMove();
                playerLook.UnlockLook();
                _player.LockCursor();
                break;

            case GameState.Dialogue:
            case GameState.Cutscene:
                playerMotor.LockMove();
                playerLook.LockLook();
                break;

            case GameState.Inventory:
                playerMotor.LockMove();
                playerLook.LockLook();
                _player.UnlockCursor();
                break;

            case GameState.Paused:
                playerMotor.LockMove();
                playerLook.LockLook();
                _player.UnlockCursor();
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
