using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu principal: liga os botões Play / Options / Credits / Exit que já existem na cena "Menu",
/// anima eles (entrada, hover, clique) e abre as telas Load Game, Options e Credits.
/// Se instala sozinho quando a cena "Menu" carrega, então não precisa de nada na cena.
/// </summary>
public class MainMenu : MonoBehaviour
{
    private const string MenuScene = "Menu";
    private const float ButtonHitWidth = 380f;
    private const float ButtonHitHeight = 64f;

    private readonly List<MenuButtonFx> _buttons = new();
    private readonly List<Action> _actions = new();
    private CanvasGroup _title;
    private RectTransform _titleRect;
    private Vector2 _titleBase;
    private Image _fade;
    private int _highlighted = -1;
    private bool _menuVisible;
    private bool _busy;

    private SaveSlotMenu _slots;
    private OptionsMenu _options;
    private CreditsMenu _credits;

    // ── Instalação automática na cena do menu ────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach(scene);

    private static void Attach(Scene scene)
    {
        if (scene.name != MenuScene || FindAnyObjectByType<MainMenu>() != null) return;
        new GameObject("[MAIN MENU]").AddComponent<MainMenu>();
    }

    // ── Ciclo de vida ────────────────────────────────────────────────────────

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        TMP_Text playLabel = FindMenuButtons();
        TMP_Text title = FindTitle();
        MenuStyle.UseFonts(playLabel, title);

        var canvas = BuildCanvas();
        _slots = AddPanel<SaveSlotMenu>(canvas);
        _options = AddPanel<OptionsMenu>(canvas);
        _credits = AddPanel<CreditsMenu>(canvas);

        _fade = MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Fade", canvas)), Color.black, raycast: true);
        _fade.DOFade(0f, 0.8f).SetUpdate(true).OnComplete(() => _fade.gameObject.SetActive(false));

        ShowMenu(intro: true);
    }

    private void OnDestroy()
    {
        foreach (var button in _buttons) button.Kill();
        if (_title != null) _title.DOKill();
        if (_titleRect != null) _titleRect.DOKill();
        if (_fade != null) _fade.DOKill();
        DOTween.Kill(this);
    }

    private void Update()
    {
        if (!_menuVisible || _busy || _buttons.Count == 0) return;

        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W))
            Highlight(_highlighted <= 0 ? _buttons.Count - 1 : _highlighted - 1);
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S))
            Highlight(_highlighted < 0 || _highlighted >= _buttons.Count - 1 ? 0 : _highlighted + 1);
        else if (_highlighted >= 0 && MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space))
            Activate(_highlighted);
    }

    // ── Botões da cena ───────────────────────────────────────────────────────

    private TMP_Text FindMenuButtons()
    {
        TMP_Text playLabel = null;
        var found = new List<(Button button, TMP_Text label, Action action)>();

        foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) continue;

            switch (label.text.Trim().Trim('\'').Trim().ToLowerInvariant())
            {
                case "play": playLabel = label; found.Add((button, label, () => OpenPanel(_slots))); break;
                case "options": found.Add((button, label, () => OpenPanel(_options))); break;
                case "credits": found.Add((button, label, () => OpenPanel(_credits))); break;
                case "exit": found.Add((button, label, Quit)); break;
            }
        }

        // De cima pra baixo, na ordem em que aparecem na tela.
        found.Sort((a, b) => b.button.transform.position.y.CompareTo(a.button.transform.position.y));
        foreach (var (button, label, action) in found) SetupButton(button, label, action);

        if (playLabel == null) Debug.LogWarning("[MainMenu] Botão \"Play\" não encontrado no menu.");
        return playLabel;
    }

    private void SetupButton(Button button, TMP_Text label, Action action)
    {
        int index = _buttons.Count;
        var rect = (RectTransform)button.transform;

        // Área de clique maior que o retângulo original (o texto é bem maior que ele), mantendo a
        // borda esquerda no lugar porque o texto é alinhado à esquerda.
        rect.anchoredPosition += new Vector2(rect.pivot.x * (ButtonHitWidth - rect.sizeDelta.x), 0f);
        rect.sizeDelta = new Vector2(ButtonHitWidth, ButtonHitHeight);

        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => Activate(index));

        var trigger = button.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerEnter, () => { if (_menuVisible && !_busy) Highlight(index); });
        AddTrigger(trigger, EventTriggerType.PointerExit, () => { if (_menuVisible && !_busy && _highlighted == index) Highlight(-1); });

        _buttons.Add(new MenuButtonFx(rect, label));
        _actions.Add(action);
    }

    private TMP_Text FindTitle()
    {
        foreach (var text in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
        {
            if (!text.text.ToLowerInvariant().Contains("debt")) continue;
            _titleRect = text.rectTransform;
            _titleBase = _titleRect.anchoredPosition;
            _title = text.GetComponent<CanvasGroup>();
            if (_title == null) _title = text.gameObject.AddComponent<CanvasGroup>();
            return text;
        }
        return null;
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    // ── Animações ────────────────────────────────────────────────────────────

    private void Highlight(int index)
    {
        _highlighted = index;
        for (int i = 0; i < _buttons.Count; i++) _buttons[i].SetHighlighted(i == index);
    }

    private void Activate(int index)
    {
        if (!_menuVisible || _busy || index < 0 || index >= _buttons.Count) return;
        _busy = true;
        Highlight(index);
        _buttons[index].Press();
        DOVirtual.DelayedCall(0.18f, () =>
        {
            _busy = false;
            _actions[index]();
        }, false).SetTarget(this);
    }

    private void ShowMenu(bool intro = false)
    {
        _menuVisible = true;
        _highlighted = -1;

        if (_title != null)
        {
            _title.DOKill();
            _titleRect.DOKill();
            _title.alpha = 0f;
            _titleRect.anchoredPosition = _titleBase + new Vector2(0f, intro ? 30f : 12f);
            _title.DOFade(1f, intro ? 1.6f : 0.5f).SetDelay(intro ? 0.2f : 0f).SetEase(Ease.OutQuad).SetUpdate(true);
            _titleRect.DOAnchorPos(_titleBase, intro ? 1.8f : 0.6f).SetDelay(intro ? 0.2f : 0f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        float delay = intro ? 0.5f : 0f;
        for (int i = 0; i < _buttons.Count; i++) _buttons[i].Enter(delay + 0.08f * i);
    }

    private void HideMenu()
    {
        _menuVisible = false;
        if (_title != null)
        {
            _title.DOKill();
            _title.DOFade(0f, 0.25f).SetUpdate(true);
        }
        foreach (var button in _buttons) button.Exit();
    }

    // ── Telas ────────────────────────────────────────────────────────────────

    private void OpenPanel(MenuPanel panel)
    {
        EventSystem.current?.SetSelectedGameObject(null);
        HideMenu();
        panel.Open();
    }

    private void Quit()
    {
        _busy = true;
        HideMenu();
        _fade.gameObject.SetActive(true);
        _fade.DOKill();
        _fade.DOFade(1f, 0.6f).SetUpdate(true).OnComplete(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    private T AddPanel<T>(RectTransform canvas) where T : MenuPanel
    {
        var panel = gameObject.AddComponent<T>();
        panel.Build(canvas);
        panel.Closed += () => ShowMenu();
        return panel;
    }

    private RectTransform BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        return (RectTransform)transform;
    }
}
