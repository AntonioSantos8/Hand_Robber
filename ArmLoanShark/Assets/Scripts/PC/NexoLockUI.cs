using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class NexoLockUI : MonoBehaviour, IPcPageBehaviour
{
    [Serializable]
    public class SelectorEntry
    {
        public WordSelector Selector;
        public List<string> Options;
        public string CorrectAnswer;
    }

    [Header("Selectors")]
    [SerializeField] private List<SelectorEntry> _entries = new();

    [Header("Connect Button")]
    [SerializeField] private Button _connectButton;
    [SerializeField] private float _connectButtonFocusScale = 1.08f;
    [SerializeField] private float _connectButtonTweenDuration = 0.15f;

    [Header("Status Text")]
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private Color _colorStatusNormal = Color.white;
    [SerializeField] private Color _colorStatusError  = new Color(1f, 0.3f, 0.3f);

    [Header("Timing")]
    [SerializeField] private float _connectingDuration = 2.5f;
    [SerializeField] private float _errorResetDelay    = 1.2f;

    [Header("Navigation Page Target")]
    [SerializeField] private string _successPageId = "forum";

    [Header("References")]
    [SerializeField] private PcBrowserUI _browser;
    [SerializeField] private PcButtonNavigator _navigator;

    [Header("Events")]
    [SerializeField] private UnityEvent _onUnlocked;
    [SerializeField] private UnityEvent _onError;

    private const string PromptText = "ENTER THE ACCESS SEQUENCE";

    private int  _focusedIndex;
    private bool _isActive;
    private bool _isConnecting;

    public IReadOnlyList<SelectorEntry> Entries => _entries;
    public Button ConnectButton => _connectButton;
    public TMP_Text StatusText => _statusText;

    /// <summary>Troca as cores do texto de status (usado pelo PcScreenTheme).</summary>
    public void SetStatusColors(Color normal, Color error)
    {
        _colorStatusNormal = normal;
        _colorStatusError = error;
    }

    public void OnShow()
    {
        if (_entries.Count == 0)
        {
            Debug.LogWarning("[NexoLockUI] Nenhum SelectorEntry configurado.");
            return;
        }

        _isActive     = true;
        _isConnecting = false;
        _focusedIndex = 0;

        ResetConnectButton(show: false);
        foreach (var e in _entries)
            e.Selector.Setup(e.Options, e.CorrectAnswer);

        _navigator?.Pause();
        FocusCurrent();
        SetStatus(PromptText, _colorStatusNormal);
    }

    public void OnHide()
    {
        _isActive = false;
        _navigator?.Resume();
    }

    private void Update()
    {
        if (!_isActive || _isConnecting) return;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Paused) return;

        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            Leave();
            return;
        }

        bool onConnectButton = _focusedIndex >= _entries.Count;

        if (onConnectButton)
            HandleConnectButtonInput();
        else
            HandleSelectorInput();
    }

    private void HandleSelectorInput()
    {
        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W))
        {
            GameAudio.Play2D(Sfx.PcKey, 0.5f);
            _entries[_focusedIndex].Selector.CycleUp();
        }
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S))
        {
            GameAudio.Play2D(Sfx.PcKey, 0.5f);
            _entries[_focusedIndex].Selector.CycleDown();
        }
        else if (MenuStyle.Pressed(KeyCode.RightArrow, KeyCode.D, KeyCode.Return, KeyCode.KeypadEnter))
            ConfirmAndAdvance();
        else if (MenuStyle.Pressed(KeyCode.LeftArrow, KeyCode.A))
            GoBack();
    }

    private void HandleConnectButtonInput()
    {
        if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter))
            TryConnect();
        else if (MenuStyle.Pressed(KeyCode.LeftArrow, KeyCode.A, KeyCode.UpArrow, KeyCode.W))
            GoBack();
    }

    /// <summary>Clique no botão Connect (o PcScreenTheme cuida do mouse).</summary>
    public void SubmitConnect()
    {
        if (_isActive && !_isConnecting && _focusedIndex >= _entries.Count)
            TryConnect();
    }

    private void Leave()
    {
        if (_browser != null) _browser.NavigateTo(_browser.StartPageId);
    }

    private void ConfirmAndAdvance()
    {
        GameAudio.Play2D(Sfx.PcBeep, 0.5f, 0f);
        _entries[_focusedIndex].Selector.Confirm();
        int next = _focusedIndex + 1;
        SetFocusIndex(next);
        UpdateStatus();
    }

    private void GoBack()
    {
        GameAudio.Play2D(Sfx.PcKey, 0.45f);
        // Na primeira palavra, voltar sai da página (a cena não tem EventSystem pra clicar no Exit).
        if (_focusedIndex == 0)
        {
            Leave();
            return;
        }

        bool comingFromConnectButton = _focusedIndex >= _entries.Count;

        if (comingFromConnectButton)
            ResetConnectButton(show: false);

        int prev = _focusedIndex - 1;
        if (prev >= 0 && prev < _entries.Count)
            _entries[prev].Selector.Deconfirm();

        SetFocusIndex(prev);
        UpdateStatus();
    }

    private void SetFocusIndex(int index)
    {
        if (_focusedIndex < _entries.Count)
            _entries[_focusedIndex].Selector.SetFocus(false);

        _focusedIndex = index;

        if (_focusedIndex < _entries.Count)
        {
            _entries[_focusedIndex].Selector.SetFocus(true);
        }
        else
        {
            ShowConnectButton();
        }
    }

    private void ShowConnectButton()
    {
        _connectButton.gameObject.SetActive(true);
        _connectButton.transform.DOKill();
        _connectButton.transform
            .DOScale(_connectButtonFocusScale, _connectButtonTweenDuration)
            .SetEase(Ease.OutBack);
    }

    private void ResetConnectButton(bool show)
    {
        _connectButton.transform.DOKill();
        _connectButton.transform.localScale = Vector3.one;
        _connectButton.gameObject.SetActive(show);
    }

    private void TryConnect()
    {
        GameAudio.Play2D(Sfx.PcKey, 0.6f);
        if (AllSelectorsCorrect())
            StartCoroutine(ConnectRoutine());
        else
            StartCoroutine(ErrorRoutine());
    }

    private bool AllSelectorsCorrect()
    {
        foreach (var e in _entries)
            if (!e.Selector.IsCorrect) return false;
        return true;
    }

    private IEnumerator ConnectRoutine()
    {
        _isConnecting = true;

        if (_statusText != null)
        {
            _statusText.DOKill();
            _statusText.text  = "ESTABLISHING CONNECTION...";
            _statusText.color = _colorStatusNormal;
            _statusText.DOColor(new Color(_colorStatusNormal.r, _colorStatusNormal.g, _colorStatusNormal.b, 0.25f),
                                0.5f).SetLoops(-1, LoopType.Yoyo);
        }

        yield return new WaitForSeconds(_connectingDuration);

        if (_statusText != null)
        {
            _statusText.DOKill();
            _statusText.color = _colorStatusNormal;
        }

        GameAudio.Play2D(Sfx.PcSuccess, 0.6f, 0f);
        GameAudio.Play2D(Sfx.StingerLow, 0.5f, 0f);
        _onUnlocked?.Invoke();
        _browser?.SelectCemetery();
        _isConnecting = false;
    }

    private IEnumerator ErrorRoutine()
    {
        _onError?.Invoke();
        GameAudio.Play2D(Sfx.PcError, 0.6f, 0f);
        SetStatus("ACCESS DENIED. WRONG SEQUENCE.", _colorStatusError);

        foreach (var e in _entries)
            e.Selector.PlayError();

        yield return new WaitForSeconds(_errorResetDelay);

        ResetAll();
    }

    private void ResetAll()
    {
        foreach (var e in _entries)
            e.Selector.Deconfirm();

        ResetConnectButton(show: false);
        _focusedIndex = 0;
        FocusCurrent();
        SetStatus(PromptText, _colorStatusNormal);
    }

    private void FocusCurrent()
    {
        for (int i = 0; i < _entries.Count; i++)
            _entries[i].Selector.SetFocus(i == _focusedIndex);
    }

    private void UpdateStatus()
    {
        int confirmed = 0;
        foreach (var e in _entries)
            if (e.Selector.IsConfirmed) confirmed++;

        string msg = confirmed == 0
            ? PromptText
            : $"{confirmed}/{_entries.Count} WORDS CONFIRMED";

        SetStatus(msg, _colorStatusNormal);
    }

    private void SetStatus(string message, Color color)
    {
        if (_statusText == null) return;
        _statusText.DOKill();
        _statusText.text = message;
        _statusText.DOColor(color, 0.2f);
    }
}
