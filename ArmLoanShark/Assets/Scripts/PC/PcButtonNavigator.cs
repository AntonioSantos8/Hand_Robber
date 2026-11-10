using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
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

    /// <summary>Botão que ganhou (true) ou perdeu (false) o destaque. Usado pelo PcScreenTheme.</summary>
    public event Action<Button, bool> HighlightChanged;

    public void Pause()
    {
        _paused = true;
        DeselectCurrent();
    }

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
        ReleaseEventSystem();
        Debug.Log($"[PC] {name}: SetButtons [{string.Join(", ", _buttons.ConvertAll(b => b != null ? b.name : "null"))}]");
        SelectCurrent();
    }

    public void Clear()
    {
        DeselectCurrent();
        _buttons.Clear();
        _originalScales.Clear();
    }

    private void Update()
    {
        if (_pc == null || _pc.CurrentState != PcController.PcState.InSession) return;
        ReleaseEventSystem();
        if (_paused) return;
        if (_buttons.Count == 0) return;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Paused) return;

        if (MenuStyle.Pressed(KeyCode.LeftArrow, KeyCode.A, KeyCode.UpArrow, KeyCode.W))           Move(-1);
        else if (MenuStyle.Pressed(KeyCode.RightArrow, KeyCode.D, KeyCode.DownArrow, KeyCode.S))   Move(1);
        else if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter))
            Confirm();
    }

    /// <summary>Destaca um botão da lista atual (ex.: mouse em cima). False se ele não está na lista.</summary>
    public bool Select(Button button)
    {
        if (_paused || button == null) return false;
        int index = _buttons.IndexOf(button);
        if (index < 0) return false;
        if (index == _index) return true;

        GameAudio.Play2D(Sfx.PcKey, 0.3f);
        DeselectCurrent();
        _index = index;
        Debug.Log($"[PC] {name}: Select (mouse) -> index {_index} ({button.name})");
        SelectCurrent();
        return true;
    }

    public void ConfirmCurrent()
    {
        if (!_paused) Confirm();
    }

    // A Main tem um EventSystem (no [UI], usado pelos menus) e o SelectButtonMang deixa o botão MAIL
    // selecionado nele. Aí o Enter virava "Submit" do EventSystem no MAIL, antes deste navegador
    // confirmar o botão destacado. Quem manda na tela do PC é este navegador e as páginas, então
    // qualquer seleção do EventSystem dentro deste PC é solta.
    private void ReleaseEventSystem()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return;
        if (eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
            eventSystem.SetSelectedGameObject(null);
    }

    private void Move(int dir)
    {
        GameAudio.Play2D(Sfx.PcKey, 0.45f);
        DeselectCurrent();
        _index = (_index + dir + _buttons.Count) % _buttons.Count;
        Debug.Log($"[PC] {name}: Move({dir}) -> index {_index} ({CurrentButton()?.name})");
        SelectCurrent();
    }

    private void Confirm()
    {
        var btn = CurrentButton();
        Debug.Log($"[PC] {name}: Confirm index {_index} ({(btn != null ? btn.name : "null")}, interactable {(btn != null && btn.interactable)})");
        if (btn != null && btn.interactable)
        {
            GameAudio.Play2D(Sfx.PcBeep, 0.45f, 0f);
            btn.onClick.Invoke();
        }
        else GameAudio.Play2D(Sfx.PcError, 0.35f, 0f);
    }

    private void SelectCurrent()
    {
        var btn = CurrentButton();
        if (btn == null) return;

        var original = OriginalScale(_index);
        btn.transform.DOKill();
        btn.transform.DOScale(original * _highlightScale, _tweenDuration).SetEase(Ease.OutSine);
        HighlightChanged?.Invoke(btn, true);
    }

    private void DeselectCurrent()
    {
        var btn = CurrentButton();
        if (btn == null) return;

        var original = OriginalScale(_index);
        btn.transform.DOKill();
        btn.transform.DOScale(original, _tweenDuration).SetEase(Ease.OutSine);
        HighlightChanged?.Invoke(btn, false);
    }

    private Button CurrentButton()
    {
        if (_buttons.Count == 0 || _index >= _buttons.Count) return null;
        return _buttons[_index];
    }

    private Vector3 OriginalScale(int i) =>
        _originalScales.TryGetValue(i, out var s) ? s : Vector3.one;
}
