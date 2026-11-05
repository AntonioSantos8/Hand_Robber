using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class WordSelector : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text _optionText;
    [SerializeField] private GameObject _focusIndicator;
    [SerializeField] private GameObject _confirmedIndicator;
    [SerializeField] private GameObject _arrowsContainer;

    [Header("Colors")]
    [SerializeField] private Color _colorNormal    = new Color(0.7f, 0.7f, 0.7f);
    [SerializeField] private Color _colorFocused   = new Color(1f,   0.92f, 0.4f);
    [SerializeField] private Color _colorConfirmed = new Color(0.4f, 1f,   0.5f);
    [SerializeField] private float _colorTweenDuration = 0.15f;

    private List<string> _options = new();
    private string _correctAnswer;
    private int _currentIndex;

    public bool IsConfirmed  { get; private set; }
    public string CurrentValue => _options.Count > 0 ? _options[_currentIndex] : string.Empty;
    public bool IsCorrect => string.Equals(CurrentValue, _correctAnswer, StringComparison.OrdinalIgnoreCase);

    public event Action OnConfirmed;
    public event Action OnDeconfirmed;

    public TMP_Text OptionText => _optionText;
    public GameObject FocusIndicator => _focusIndicator;
    public GameObject ConfirmedIndicator => _confirmedIndicator;

    /// <summary>Troca as cores dos estados (usado pelo PcScreenTheme). Vale a partir do próximo Setup/foco.</summary>
    public void SetColors(Color normal, Color focused, Color confirmed)
    {
        _colorNormal = normal;
        _colorFocused = focused;
        _colorConfirmed = confirmed;
    }

    public void Setup(List<string> options, string correctAnswer)
    {
        _options       = new List<string>(options);
        _correctAnswer = correctAnswer;
        _currentIndex  = 0;
        IsConfirmed    = false;
        ApplyVisualState(VisualState.Normal);
        RefreshText();
    }

    public void CycleUp()
    {
        if (IsConfirmed) return;
        _currentIndex = (_currentIndex - 1 + _options.Count) % _options.Count;
        RefreshText();
    }

    public void CycleDown()
    {
        if (IsConfirmed) return;
        _currentIndex = (_currentIndex + 1) % _options.Count;
        RefreshText();
    }

    public void Confirm()
    {
        if (IsConfirmed) return;
        IsConfirmed = true;
        ApplyVisualState(VisualState.Confirmed);
        OnConfirmed?.Invoke();
    }

    public void Deconfirm()
    {
        if (!IsConfirmed) return;
        IsConfirmed = false;
        ApplyVisualState(VisualState.Normal);
        OnDeconfirmed?.Invoke();
    }

    public void SetFocus(bool focused)
    {
        if (IsConfirmed) return;
        ApplyVisualState(focused ? VisualState.Focused : VisualState.Normal);
    }

    public void PlayError()
    {
        transform.DOKill();
        transform.DOShakePosition(0.35f, new Vector3(10f, 0f, 0f), 20, 90, false, true);
    }

    private enum VisualState { Normal, Focused, Confirmed }

    private void RefreshText()
    {
        if (_optionText != null)
            _optionText.text = CurrentValue;
    }

    private void ApplyVisualState(VisualState state)
    {
        if (_focusIndicator != null) _focusIndicator.SetActive(state == VisualState.Focused);
        if (_confirmedIndicator != null) _confirmedIndicator.SetActive(state == VisualState.Confirmed);
        if (_arrowsContainer != null) _arrowsContainer.SetActive(state == VisualState.Focused);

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

        transform.DOKill();
        float targetScale = state == VisualState.Focused ? 1.06f : 1f;
        transform.DOScale(targetScale, _colorTweenDuration).SetEase(Ease.OutSine);
    }
}
