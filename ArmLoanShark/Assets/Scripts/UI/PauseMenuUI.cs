using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu de pause, com o mesmo visual e as mesmas animações do menu inicial (MenuStyle / MenuButtonFx).
/// Monta a própria UI por código.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private KeyCode toggleKey     = KeyCode.Escape;
    [SerializeField] private float   fadeDuration  = 0.22f;
    [SerializeField] private float   overlayAlpha  = 0.72f;

    private const float ButtonTop = -330f;
    private const float ButtonStep = 82f;

    // ── State ─────────────────────────────────────────────────────────────────
    private bool _isOpen;
    private bool _isAnimating;
    private bool _leaving;
    private bool _confirming;
    private int _highlighted = -1;
    private GameState _previousState;
    private CursorLockMode _previousCursorLock;
    private bool _previousCursorVisible;

    // ── Runtime UI ────────────────────────────────────────────────────────────
    private CanvasGroup _overlay;
    private CanvasGroup _header;
    private TextMeshProUGUI _chapter;
    private TextMeshProUGUI _status;
    private CanvasGroup _confirm;
    private readonly List<MenuButtonFx> _buttons = new();
    private readonly List<Action> _actions = new();

    public bool IsOpen => _isOpen;

    /// <summary>Esconde o menu por um frame enquanto o save tira a foto da miniatura.</summary>
    public void SetHiddenForCapture(bool hidden)
    {
        if (_overlay != null) _overlay.alpha = hidden ? 0f : 1f;
    }

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        MenuStyle.EnsureFonts();
        BuildUI();
    }

    void OnDestroy()
    {
        foreach (var button in _buttons) button.Kill();
        if (_overlay != null) _overlay.DOKill();
        if (_header != null) _header.DOKill();
        DOTween.Kill(this);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (_leaving) return;

        if (_isOpen && _confirming)
        {
            if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter)) ConfirmRestart();
            else if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(KeyCode.Backspace)) CloseConfirm();
            return;
        }

        if (Input.GetKeyDown(toggleKey) && !_isAnimating)
        {
            if (_isOpen) { Close(); return; }
            if (GameDirector.Instance != null &&
                (GameDirector.Instance.CurrentState == GameState.Dialogue ||
                 GameDirector.Instance.CurrentState == GameState.GameOver)) return;
            Open();
            return;
        }

        if (!_isOpen || _isAnimating) return;

        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W))
            Highlight(_highlighted <= 0 ? _buttons.Count - 1 : _highlighted - 1);
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S))
            Highlight(_highlighted < 0 || _highlighted >= _buttons.Count - 1 ? 0 : _highlighted + 1);
        else if (_highlighted >= 0 && MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space))
            Activate(_highlighted);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Open()
    {
        if (_isOpen || _isAnimating) return;
        _isOpen      = true;
        _isAnimating = true;
        _confirming  = false;
        GameAudio.PlayUI(Sfx.UiOpen, 0.5f);

        _previousState = GameDirector.Instance != null ? GameDirector.Instance.CurrentState : GameState.Exploring;
        _previousCursorLock = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;

        GameDirector.Instance?.SetState(GameState.Paused);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        EventSystem.current?.SetSelectedGameObject(null);

        _chapter.text = ChapterLine();
        _status.alpha = 0f;
        _confirm.gameObject.SetActive(false);

        _overlay.gameObject.SetActive(true);
        _overlay.DOKill();
        _overlay.alpha = 0f;
        _overlay.blocksRaycasts = true;
        _overlay.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad).SetUpdate(true);

        _header.DOKill();
        _header.alpha = 0f;
        _header.DOFade(1f, 0.4f).SetDelay(0.05f).SetUpdate(true);

        _highlighted = -1;
        for (int i = 0; i < _buttons.Count; i++) _buttons[i].Enter(0.08f + 0.06f * i);

        DOVirtual.DelayedCall(0.2f, () => _isAnimating = false, true).SetTarget(this);
    }

    public void Close()
    {
        if (!_isOpen || _isAnimating) return;
        _isOpen      = false;
        _isAnimating = true;
        GameAudio.PlayUI(Sfx.UiClose, 0.45f);

        foreach (var button in _buttons) button.Exit();
        _overlay.DOKill();
        _overlay.DOFade(0f, fadeDuration).SetEase(Ease.InQuad).SetUpdate(true).OnComplete(() =>
        {
            _overlay.gameObject.SetActive(false);
            _overlay.blocksRaycasts = false;
            _isAnimating = false;
            RestoreState();
        });
    }

    public void ForceClose()
    {
        DOTween.Kill(this);
        if (_overlay != null) _overlay.DOKill();
        _isOpen = false;
        _isAnimating = false;
        _confirming = false;
        if (_overlay != null) _overlay.gameObject.SetActive(false);
        GameDirector.Instance?.SetState(GameState.Exploring);
    }

    private void RestoreState()
    {
        if (GameDirector.Instance == null || GameDirector.Instance.CurrentState != GameState.Paused) return;
        GameDirector.Instance.SetState(_previousState);
        Cursor.lockState = _previousCursorLock;
        Cursor.visible = _previousCursorVisible;
    }

    void OnDisable()
    {
        if (_overlay != null) _overlay.DOKill();
        if (_isOpen || _isAnimating) RestoreState();
        _isOpen = false;
        _isAnimating = false;
        if (_overlay != null) _overlay.gameObject.SetActive(false);
    }

    // ── Botões ────────────────────────────────────────────────────────────────

    private void Highlight(int index)
    {
        _highlighted = index;
        for (int i = 0; i < _buttons.Count; i++) _buttons[i].SetHighlighted(i == index);
    }

    private void Activate(int index)
    {
        if (!_isOpen || _isAnimating || _confirming || index < 0 || index >= _buttons.Count) return;
        Highlight(index);
        _buttons[index].Press();
        DOVirtual.DelayedCall(0.15f, () => { if (_isOpen && !_leaving) _actions[index](); }, true).SetTarget(this);
    }

    private void OnResume() => Close();

    private void OnSave()
    {
        var save = FindAnyObjectByType<SavePositionManager>();
        if (save == null) return;
        save.SaveGame();
        ShowStatus("GAME SAVED");
    }

    private void OnMainMenu()
    {
        if (_leaving) return;
        _leaving = true;
        StartCoroutine(GoToMainMenu());
    }

    // Salva antes de sair (como ao fechar o jogo) e espera a miniatura do slot ser tirada.
    private IEnumerator GoToMainMenu()
    {
        FindAnyObjectByType<SavePositionManager>()?.SaveGame();
        yield return null;
        yield return null;

        DOTween.Kill(this);
        Time.timeScale = 1f;
        GameAudio.PlayUI(Sfx.TransitionOut, 0.5f);
        SceneManager.LoadScene("Menu");
    }

    // Reiniciar apaga o save deste slot, então pede confirmação.
    private void OnRestart()
    {
        _confirming = true;
        _confirm.gameObject.SetActive(true);
        _confirm.DOKill();
        _confirm.alpha = 0f;
        _confirm.DOFade(1f, 0.15f).SetUpdate(true);
    }

    private void ConfirmRestart()
    {
        _confirming = false;
        Time.timeScale = 1f;
        FindAnyObjectByType<SavePositionManager>()?.ResetGame();
    }

    private void CloseConfirm()
    {
        _confirming = false;
        _confirm.gameObject.SetActive(false);
    }

    private void OnQuit()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowStatus(string message)
    {
        _status.text = message;
        _status.DOKill();
        _status.alpha = 0f;
        DOTween.Sequence().SetUpdate(true).SetTarget(_status)
            .Append(_status.DOFade(1f, 0.2f))
            .AppendInterval(1.4f)
            .Append(_status.DOFade(0f, 0.6f));
    }

    // "5 - Find Cemetery" vira "CHAPTER 5  ·  FIND CEMETERY".
    private static string ChapterLine()
    {
        var chapter = GameDirector.Instance != null ? GameDirector.Instance.CurrentChapter : null;
        if (chapter == null || string.IsNullOrEmpty(chapter.ChapterName)) return "";
        var match = Regex.Match(chapter.ChapterName, @"^\s*(\d+)\s*-\s*(.+)$");
        return match.Success
            ? $"CHAPTER {match.Groups[1].Value}  ·  {match.Groups[2].Value.ToUpperInvariant()}"
            : chapter.ChapterName.ToUpperInvariant();
    }

    // ── UI construction ───────────────────────────────────────────────────────

    private void BuildUI()
    {
        var canvasGO = new GameObject("[Pause] Canvas", typeof(RectTransform), typeof(ExcludeFromSave));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var root = MenuStyle.Stretch(MenuStyle.NewRect("Overlay", canvasGO.transform));
        _overlay = root.gameObject.AddComponent<CanvasGroup>();
        MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Dim", root)), new Color(0f, 0f, 0f, Mathf.Max(overlayAlpha, 0.8f)), raycast: true);

        // Título, linha e capítulo atual.
        var headerRect = MenuStyle.Stretch(MenuStyle.NewRect("Header", root));
        _header = headerRect.gameObject.AddComponent<CanvasGroup>();
        _header.blocksRaycasts = false;
        var title = MenuStyle.Title("Title", headerRect, "PAUSED", 84f, MenuStyle.HeaderColor, TextAlignmentOptions.BottomLeft);
        MenuStyle.TopLeft(title.rectTransform, new Vector2(MenuStyle.Left, -80f), new Vector2(1200f, 120f));
        title.characterSpacing = 6f;
        var rule = MenuStyle.AddImage(MenuStyle.NewRect("Rule", headerRect), new Color(0.45f, 0.45f, 0.45f, 0.6f));
        MenuStyle.TopLeft(rule.rectTransform, new Vector2(MenuStyle.Left, -208f), new Vector2(MenuStyle.ContentWidth, 2f));
        _chapter = MenuStyle.Body("Chapter", headerRect, "", 26f, MenuStyle.TextDim, TextAlignmentOptions.Left);
        MenuStyle.TopLeft(_chapter.rectTransform, new Vector2(MenuStyle.Left, -222f), new Vector2(1200f, 40f));
        _chapter.characterSpacing = 4f;

        AddButton(root, "Resume", OnResume);
        AddButton(root, "Save Game", OnSave);
        AddButton(root, "Main Menu", OnMainMenu);
        AddButton(root, "Restart", OnRestart);
        AddButton(root, "Quit", OnQuit);

        _status = MenuStyle.Body("Status", root, "", 28f, MenuStyle.TextBright, TextAlignmentOptions.Left);
        var statusRect = _status.rectTransform;
        statusRect.anchorMin = statusRect.anchorMax = statusRect.pivot = new Vector2(0f, 0f);
        statusRect.anchoredPosition = new Vector2(MenuStyle.Left, 60f);
        statusRect.sizeDelta = new Vector2(600f, 40f);
        _status.characterSpacing = 6f;
        _status.alpha = 0f;

        var footer = MenuStyle.Body("Footer", root, "[W/S] Select      [Enter] Confirm      [Esc] Resume", 26f, MenuStyle.TextDim, TextAlignmentOptions.Right);
        var footerRect = footer.rectTransform;
        footerRect.anchorMin = footerRect.anchorMax = footerRect.pivot = new Vector2(1f, 0f);
        footerRect.anchoredPosition = new Vector2(-MenuStyle.Left, 60f);
        footerRect.sizeDelta = new Vector2(MenuStyle.ContentWidth, 40f);

        BuildConfirm(root);
        root.gameObject.SetActive(false);
    }

    private void AddButton(RectTransform parent, string label, Action action)
    {
        int index = _buttons.Count;
        var rect = MenuStyle.NewRect($"Btn_{label}", parent);
        MenuStyle.TopLeft(rect, new Vector2(MenuStyle.Left, ButtonTop - index * ButtonStep), new Vector2(380f, 64f));
        MenuStyle.AddImage(rect, new Color(0f, 0f, 0f, 0f), raycast: true);

        var text = MenuStyle.Body("Label", rect, label, 50f, MenuStyle.TextMenu, TextAlignmentOptions.Left);
        MenuStyle.Stretch(text.rectTransform);
        text.characterSpacing = 5f;

        var button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Activate(index));

        var trigger = rect.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (_isOpen && !_confirming) Highlight(index); });
        trigger.triggers.Add(enter);
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => { if (_isOpen && !_confirming && _highlighted == index) Highlight(-1); });
        trigger.triggers.Add(exit);

        _buttons.Add(new MenuButtonFx(rect, text));
        _actions.Add(action);
    }

    private void BuildConfirm(RectTransform parent)
    {
        var root = MenuStyle.Stretch(MenuStyle.NewRect("Confirm", parent));
        _confirm = root.gameObject.AddComponent<CanvasGroup>();
        MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Block", root)), new Color(0f, 0f, 0f, 0.6f), raycast: true);

        var box = MenuStyle.AddImage(MenuStyle.NewRect("Box", root), new Color(0.05f, 0.05f, 0.05f, 0.97f));
        box.rectTransform.sizeDelta = new Vector2(900f, 280f);
        box.gameObject.AddComponent<Outline>().effectColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);

        var question = MenuStyle.Body("Question", box.rectTransform, "Restart from the beginning?", 34f, MenuStyle.TextBright, TextAlignmentOptions.Center);
        question.rectTransform.anchoredPosition = new Vector2(0f, 62f);
        question.rectTransform.sizeDelta = new Vector2(840f, 50f);
        var warning = MenuStyle.Body("Warning", box.rectTransform, "The save in this slot will be deleted.", 24f, MenuStyle.TextDim, TextAlignmentOptions.Center);
        warning.rectTransform.anchoredPosition = new Vector2(0f, 14f);
        warning.rectTransform.sizeDelta = new Vector2(840f, 40f);

        ConfirmButton(box.rectTransform, "RESTART", new Vector2(-160f, -70f), ConfirmRestart, MenuStyle.Accent);
        ConfirmButton(box.rectTransform, "CANCEL", new Vector2(160f, -70f), CloseConfirm, MenuStyle.TextMenu);

        root.gameObject.SetActive(false);
    }

    private static void ConfirmButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action, Color color)
    {
        var text = MenuStyle.Body(label, parent, label, 32f, color, TextAlignmentOptions.Center);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = new Vector2(260f, 56f);
        text.raycastTarget = true;
        text.characterSpacing = 6f;
        var button = text.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
    }
}
