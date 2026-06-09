using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Um único seletor de palavra para o puzzle NEXO.
/// Auto-contido: recebe suas opções via Setup() e expõe estado via propriedades.
/// NexoLockUI é responsável por chamar os métodos públicos — este script não lê input.
/// </summary>
public class WordSelector : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("UI References")]
    [SerializeField] private TMP_Text _optionText;
    [Tooltip("GameObject ativado quando este seletor está em foco (ex: borda, seta).")]
    [SerializeField] private GameObject _focusIndicator;
    [Tooltip("GameObject ativado quando a palavra foi confirmada (ex: ícone de check).")]
    [SerializeField] private GameObject _confirmedIndicator;
    [Tooltip("Setas de ciclo opcionais — aparecem apenas com foco.")]
    [SerializeField] private GameObject _arrowsContainer;

    [Header("Colors")]
    [SerializeField] private Color _colorNormal    = new Color(0.7f, 0.7f, 0.7f);
    [SerializeField] private Color _colorFocused   = new Color(1f,   0.92f, 0.4f);
    [SerializeField] private Color _colorConfirmed = new Color(0.4f, 1f,   0.5f);
    [SerializeField] private float _colorTweenDuration = 0.15f;

    // ── State ─────────────────────────────────────────────────────────────────
    private List<string> _options = new();
    private string _correctAnswer;
    private int _currentIndex;

    public bool IsConfirmed  { get; private set; }
    public string CurrentValue => _options.Count > 0 ? _options[_currentIndex] : string.Empty;
    public bool IsCorrect => string.Equals(CurrentValue, _correctAnswer, StringComparison.OrdinalIgnoreCase);

    // ── Events ────────────────────────────────────────────────────────────────
    public event Action OnConfirmed;
    public event Action OnDeconfirmed;

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Inicializa o seletor com a lista de opções e a resposta correta.</summary>
    public void Setup(List<string> options, string correctAnswer)
    {
        _options       = new List<string>(options);
        _correctAnswer = correctAnswer;
        _currentIndex  = 0;
        IsConfirmed    = false;
        ApplyVisualState(VisualState.Normal);
        RefreshText();
    }

    /// <summary>Cicla para a opção anterior.</summary>
    public void CycleUp()
    {
        if (IsConfirmed) return;
        _currentIndex = (_currentIndex - 1 + _options.Count) % _options.Count;
        RefreshText();
    }

    /// <summary>Cicla para a próxima opção.</summary>
    public void CycleDown()
    {
        if (IsConfirmed) return;
        _currentIndex = (_currentIndex + 1) % _options.Count;
        RefreshText();
    }

    /// <summary>Confirma a opção atual e trava o seletor.</summary>
    public void Confirm()
    {
        if (IsConfirmed) return;
        IsConfirmed = true;
        ApplyVisualState(VisualState.Confirmed);
        OnConfirmed?.Invoke();
    }

    /// <summary>Desfaz a confirmação, liberando o seletor para edição.</summary>
    public void Deconfirm()
    {
        if (!IsConfirmed) return;
        IsConfirmed = false;
        ApplyVisualState(VisualState.Normal);
        OnDeconfirmed?.Invoke();
    }

    /// <summary>Define se este seletor está em foco (visualmente destacado).</summary>
    public void SetFocus(bool focused)
    {
        if (IsConfirmed) return;
        ApplyVisualState(focused ? VisualState.Focused : VisualState.Normal);
    }

    /// <summary>Efeito de shake para feedback de erro.</summary>
    public void PlayError()
    {
        transform.DOKill();
        transform.DOShakePosition(0.35f, new Vector3(10f, 0f, 0f), 20, 90, false, true);
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private enum VisualState { Normal, Focused, Confirmed }

    private void RefreshText()
    {
        if (_optionText != null)
            _optionText.text = CurrentValue;
    }

    private void ApplyVisualState(VisualState state)
    {
        // Indicators
        if (_focusIndicator   != null) _focusIndicator.SetActive(state == VisualState.Focused);
        if (_confirmedIndicator != null) _confirmedIndicator.SetActive(state == VisualState.Confirmed);
        if (_arrowsContainer   != null) _arrowsContainer.SetActive(state == VisualState.Focused);

        // Text color
        if (_optionText != null)
        {
            Color target = state switch
            {
                VisualState.Focused   => _colorFocused,
                VisualState.Confirmed => _colorConfirmed,
                _                     => _colorNormal,
            };
            _optionText.DOKill();
            _optionText.DOColor(target, _colorTweenDuration);
        }

        // Scale
        transform.DOKill();
        float targetScale = state == VisualState.Focused ? 1.06f : 1f;
        transform.DOScale(targetScale, _colorTweenDuration).SetEase(Ease.OutSine);
    }
}
