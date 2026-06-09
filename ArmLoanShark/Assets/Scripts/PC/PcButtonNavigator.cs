using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PcButtonNavigator : MonoBehaviour
{
    [SerializeField] private PcController _pc;

    [Header("Visual")]
    [SerializeField] private float _highlightScale = 1.08f;
    [SerializeField] private float _tweenDuration = 0.1f;

    private List<Button> _buttons = new();
    private readonly Dictionary<int, Vector3> _originalScales = new();
    private int _index;
    private bool _paused;

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Pausa a navegação. Use quando uma página assume o input (ex: NexoLockUI).
    /// Restaure com Resume().
    /// </summary>
    public void Pause()
    {
        _paused = true;
        DeselectCurrent();
    }

    /// <summary>Retoma a navegação por botões.</summary>
    public void Resume() => _paused = false;

    public void SetButtons(List<Button> buttons)
    {
        DeselectCurrent();

        _buttons = buttons ?? new List<Button>();
        _originalScales.Clear();

        for (int i = 0; i < _buttons.Count; i++)
            if (_buttons[i] != null)
                _originalScales[i] = _buttons[i].transform.localScale;

        _index = 0;
        SelectCurrent();
    }

    public void Clear()
    {
        DeselectCurrent();
        _buttons.Clear();
        _originalScales.Clear();
    }

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Update()
    {
        if (_paused) return;
        if (_pc == null || _pc.CurrentState != PcController.PcState.InSession) return;
        if (_buttons.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.UpArrow))        Move(-1);
        else if (Input.GetKeyDown(KeyCode.DownArrow)) Move(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Confirm();
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void Move(int dir)
    {
        DeselectCurrent();
        _index = (_index + dir + _buttons.Count) % _buttons.Count;
        SelectCurrent();
    }

    private void Confirm()
    {
        var btn = CurrentButton();
        if (btn != null && btn.interactable)
            btn.onClick.Invoke();
    }

    private void SelectCurrent()
    {
        var btn = CurrentButton();
        if (btn == null) return;

        var original = OriginalScale(_index);
        btn.transform.DOKill();
        btn.transform.DOScale(original * _highlightScale, _tweenDuration).SetEase(Ease.OutSine);
    }

    private void DeselectCurrent()
    {
        var btn = CurrentButton();
        if (btn == null) return;

        var original = OriginalScale(_index);
        btn.transform.DOKill();
        btn.transform.DOScale(original, _tweenDuration).SetEase(Ease.OutSine);
    }

    private Button CurrentButton()
    {
        if (_buttons.Count == 0 || _index >= _buttons.Count) return null;
        return _buttons[_index];
    }

    private Vector3 OriginalScale(int i) =>
        _originalScales.TryGetValue(i, out var s) ? s : Vector3.one;
}
