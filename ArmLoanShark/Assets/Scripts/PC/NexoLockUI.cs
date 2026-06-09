using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Puzzle do browser NEXO: o jogador confirma uma sequência de palavras
/// usando setas (↑↓ para ciclar, → ou Enter para confirmar, ← para voltar).
/// Quando todas as palavras corretas forem confirmadas e CONECTAR for pressionado,
/// o puzzle é resolvido e OnUnlocked é disparado.
///
/// Para adicionar mais seletores: crie um novo WordSelector na cena,
/// adicione uma nova SelectorEntry na lista _entries pelo inspector.
/// </summary>
public class NexoLockUI : MonoBehaviour, IPcPageBehaviour
{
    // ── Nested types ──────────────────────────────────────────────────────────

    [Serializable]
    public class SelectorEntry
    {
        [Tooltip("O componente WordSelector desta linha na UI.")]
        public WordSelector Selector;

        [Tooltip("Todas as opções visíveis ao jogador (inclua a resposta correta).")]
        public List<string> Options;

        [Tooltip("A resposta correta — deve ser idêntica a uma opção em Options.")]
        public string CorrectAnswer;
    }

    // ── Índice virtual: 0..entries.Count-1 = seletores, entries.Count = botão CONECTAR
    private const int CONNECT_BUTTON_INDEX_OFFSET = 0; // semântico — índice do botão = _entries.Count

    // ── Inspector ─────────────────────────────────────────────────────────────

    [Header("Selectors")]
    [Tooltip("Configure cada linha do puzzle aqui. A ordem define a sequência de navegação.")]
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
    [Tooltip("ID da página para navegar após o puzzle ser resolvido.")]
    [SerializeField] private string _successPageId = "forum";

    [Header("References")]
    [SerializeField] private PcBrowserUI _browser;
    [SerializeField] private PcButtonNavigator _navigator;

    [Header("Events")]
    [Tooltip("Disparado uma única vez quando a sequência correta é inserida.")]
    [SerializeField] private UnityEvent _onUnlocked;
    [Tooltip("Disparado toda vez que a sequência errada é inserida.")]
    [SerializeField] private UnityEvent _onError;

    // ── State ─────────────────────────────────────────────────────────────────
    private int  _focusedIndex; // 0..Count-1 = selectors; Count = connect button
    private bool _isActive;
    private bool _isConnecting;

    // ── IPcPageBehaviour ──────────────────────────────────────────────────────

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
        SetStatus("Insira a sequência de acesso", _colorStatusNormal);
    }

    public void OnHide()
    {
        _isActive = false;
        _navigator?.Resume();
    }

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Update()
    {
        if (!_isActive || _isConnecting) return;

        bool onConnectButton = _focusedIndex >= _entries.Count;

        if (onConnectButton)
            HandleConnectButtonInput();
        else
            HandleSelectorInput();
    }

    // ── Private: input ────────────────────────────────────────────────────────

    private void HandleSelectorInput()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow))
            _entries[_focusedIndex].Selector.CycleUp();
        else if (Input.GetKeyDown(KeyCode.DownArrow))
            _entries[_focusedIndex].Selector.CycleDown();
        else if (Input.GetKeyDown(KeyCode.RightArrow) ||
                 Input.GetKeyDown(KeyCode.Return)     ||
                 Input.GetKeyDown(KeyCode.KeypadEnter))
            ConfirmAndAdvance();
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
            GoBack();
    }

    private void HandleConnectButtonInput()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            TryConnect();
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow))
            GoBack();
    }

    // ── Private: navigation ───────────────────────────────────────────────────

    private void ConfirmAndAdvance()
    {
        _entries[_focusedIndex].Selector.Confirm();
        int next = _focusedIndex + 1;
        SetFocusIndex(next);
        UpdateStatus();
    }

    private void GoBack()
    {
        if (_focusedIndex == 0) return;

        bool comingFromConnectButton = _focusedIndex >= _entries.Count;

        // Ocultar botão CONECTAR se estávamos nele
        if (comingFromConnectButton)
            ResetConnectButton(show: false);

        // Deconfirmar o seletor de destino para permitir reedição
        int prev = _focusedIndex - 1;
        if (prev >= 0 && prev < _entries.Count)
            _entries[prev].Selector.Deconfirm();

        SetFocusIndex(prev);
        UpdateStatus();
    }

    /// <summary>
    /// Altera o foco sem tocar no botão CONECTAR (gerenciado explicitamente).
    /// </summary>
    private void SetFocusIndex(int index)
    {
        // Retirar foco do atual
        if (_focusedIndex < _entries.Count)
            _entries[_focusedIndex].Selector.SetFocus(false);

        _focusedIndex = index;

        // Aplicar foco ao novo
        if (_focusedIndex < _entries.Count)
        {
            _entries[_focusedIndex].Selector.SetFocus(true);
        }
        else
        {
            // Passou de todos os seletores: exibir e focar o botão CONECTAR
            ShowConnectButton();
        }
    }

    // ── Private: connect button ───────────────────────────────────────────────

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

    // ── Private: puzzle logic ─────────────────────────────────────────────────

    private void TryConnect()
    {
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
            _statusText.text  = "Estabelecendo conexão...";
            _statusText.color = _colorStatusNormal;
            // Pulso visual enquanto conecta
            _statusText.DOColor(new Color(_colorStatusNormal.r, _colorStatusNormal.g, _colorStatusNormal.b, 0.25f),
                                0.5f).SetLoops(-1, LoopType.Yoyo);
        }

        yield return new WaitForSeconds(_connectingDuration);

        if (_statusText != null)
        {
            _statusText.DOKill();
            _statusText.color = _colorStatusNormal;
        }

        _onUnlocked?.Invoke();
        _browser?.NavigateTo(_successPageId);
        _isConnecting = false;
    }

    private IEnumerator ErrorRoutine()
    {
        _onError?.Invoke();
        SetStatus("Sequência incorreta.", _colorStatusError);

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
        SetStatus("Insira a sequência de acesso", _colorStatusNormal);
    }

    // ── Private: helpers ──────────────────────────────────────────────────────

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
            ? "Insira a sequência de acesso"
            : $"{confirmed}/{_entries.Count} palavras confirmadas";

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
