using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private KeyCode toggleKey     = KeyCode.Escape;
    [SerializeField] private float   fadeDuration  = 0.22f;
    [SerializeField] private float   overlayAlpha  = 0.72f;

    // ── State ─────────────────────────────────────────────────────────────────
    private bool _isOpen;
    private bool _isAnimating;
    private GameState _previousState;
    private CursorLockMode _previousCursorLock;
    private bool _previousCursorVisible;
    private Sequence _animation;

    // ── Runtime UI ────────────────────────────────────────────────────────────
    private CanvasGroup   _overlay;
    private CanvasGroup   _panelCG;
    private RectTransform _panelRT;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildUI();
    }

    void Update()
    {
        if (!Input.GetKeyDown(toggleKey) || _isAnimating) return;
        if (GameDirector.Instance != null &&
            (GameDirector.Instance.CurrentState == GameState.Dialogue ||
             GameDirector.Instance.CurrentState == GameState.GameOver)) return;

        if (_isOpen) Close();
        else          Open();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Open()
    {
        if (_isOpen || _isAnimating) return;
        _isOpen      = true;
        _isAnimating = true;

        _previousState = GameDirector.Instance != null ? GameDirector.Instance.CurrentState : GameState.Exploring;
        _previousCursorLock = Cursor.lockState;
        _previousCursorVisible = Cursor.visible;

        _overlay.gameObject.SetActive(true);
        _overlay.alpha          = 0f;
        _overlay.blocksRaycasts = true;
        _panelCG.alpha          = 0f;
        _panelRT.localScale     = Vector3.one * 0.88f;

        GameDirector.Instance?.SetState(GameState.Paused);

        var seq = _animation = DOTween.Sequence().SetUpdate(true);
        seq.Join(_overlay.DOFade(overlayAlpha, fadeDuration).SetEase(Ease.OutQuad).SetUpdate(true));
        seq.Join(_panelCG.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad).SetUpdate(true));
        seq.Join(_panelRT.DOScale(Vector3.one, fadeDuration).SetEase(Ease.OutBack).SetUpdate(true));
        seq.OnComplete(() => _isAnimating = false);
    }

    public void Close()
    {
        if (!_isOpen || _isAnimating) return;
        _isOpen      = false;
        _isAnimating = true;

        float closeDur = fadeDuration * 0.8f;
        var seq = _animation = DOTween.Sequence().SetUpdate(true);
        seq.Join(_overlay.DOFade(0f, closeDur).SetEase(Ease.InQuad).SetUpdate(true));
        seq.Join(_panelCG.DOFade(0f, closeDur).SetEase(Ease.InQuad).SetUpdate(true));
        seq.Join(_panelRT.DOScale(Vector3.one * 0.88f, closeDur).SetEase(Ease.InBack).SetUpdate(true));
        seq.OnComplete(() =>
        {
            _overlay.gameObject.SetActive(false);
            _overlay.blocksRaycasts = false;
            _isAnimating = false;
            RestoreState();
        });
    }

    public void ForceClose()
    {
        _animation?.Kill();
        _isOpen = false;
        _isAnimating = false;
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
        _animation?.Kill();
        if (_isOpen || _isAnimating) RestoreState();
        _isOpen = false;
        _isAnimating = false;
        if (_overlay != null) _overlay.gameObject.SetActive(false);
    }

    // ── Button actions ────────────────────────────────────────────────────────

    private void OnResume()  => Close();

    private void OnRestart()
    {
        Time.timeScale = 1f;
        FindAnyObjectByType<SavePositionManager>()?.ResetGame();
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

    // ── UI construction ───────────────────────────────────────────────────────

    private void BuildUI()
    {
        // ── Root canvas ───────────────────────────────────────────────────────
        var canvasGO = new GameObject("[Pause] Canvas");
        canvasGO.transform.SetParent(transform, false);

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Full-screen dark overlay ──────────────────────────────────────────
        var overlayGO = MakeRT("Overlay", canvasGO.transform,
                                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var overlayImg = overlayGO.AddComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 1f);
        _overlay = overlayGO.AddComponent<CanvasGroup>();
        _overlay.alpha          = 0f;
        _overlay.blocksRaycasts = false;
        overlayGO.SetActive(false);

        // ── Center panel ──────────────────────────────────────────────────────
        var panelGO = MakeRT("Panel", overlayGO.transform,
                              new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                              new Vector2(-220f, -200f), new Vector2(220f, 200f));
        _panelRT = panelGO.GetComponent<RectTransform>();

        var panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0.04f, 0.04f, 0.06f, 0.97f);

        _panelCG       = panelGO.AddComponent<CanvasGroup>();
        _panelCG.alpha = 0f;

        // Thin border
        var border = panelGO.AddComponent<Outline>();
        border.effectColor    = new Color(1f, 1f, 1f, 0.07f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        // ── Title ──────────────────────────────────────────────────────────────
        var titleGO = MakeRT("Title", panelGO.transform,
                              new Vector2(0f, 1f), new Vector2(1f, 1f),
                              new Vector2(0f, -52f), new Vector2(0f, -16f));
        var titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
        titleTxt.text      = "PAUSED";
        titleTxt.fontSize  = 32f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.color     = new Color(1f, 1f, 1f, 0.9f);
        titleTxt.characterSpacing = 6f;

        // Divider
        var divGO = MakeRT("Divider", panelGO.transform,
                            new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
                            new Vector2(0f, -66f), new Vector2(0f, -64f));
        var divImg = divGO.AddComponent<Image>();
        divImg.color = new Color(1f, 1f, 1f, 0.08f);

        // ── Buttons ────────────────────────────────────────────────────────────
        float btnY    = -100f;
        float btnStep = 60f;

        CreateMenuButton(panelGO.transform, "Retomar",    btnY,              OnResume);
        CreateMenuButton(panelGO.transform, "Reiniciar",  btnY - btnStep,    OnRestart);
        CreateMenuButton(panelGO.transform, "Sair",       btnY - btnStep*2f, OnQuit);
    }

    private void CreateMenuButton(Transform parent, string label, float anchoredY, UnityEngine.Events.UnityAction onClick)
    {
        var go = MakeRT($"Btn_{label}", parent,
                        new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(-120f, anchoredY - 44f), new Vector2(120f, anchoredY));
        var rt = go.GetComponent<RectTransform>();

        var img = go.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.04f);

        var btn    = go.AddComponent<Button>();
        btn.targetGraphic = img;

        var cols = btn.colors;
        cols.normalColor      = new Color(1f, 1f, 1f, 0.04f);
        cols.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
        cols.pressedColor     = new Color(1f, 1f, 1f, 0.20f);
        cols.fadeDuration     = 0.1f;
        btn.colors = cols;

        btn.onClick.AddListener(onClick);

        // Hover scale with DOTween
        var trigger = go.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        AddEventTrigger(trigger, UnityEngine.EventSystems.EventTriggerType.PointerEnter,
            _ => rt.DOScale(1.04f, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true));
        AddEventTrigger(trigger, UnityEngine.EventSystems.EventTriggerType.PointerExit,
            _ => rt.DOScale(1f, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true));

        var txtGO = MakeRT("Label", go.transform, Vector2.zero, Vector2.one,
                            new Vector2(12f, 0f), new Vector2(-12f, 0f));
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.text      = label;
        txt.fontSize  = 17f;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color     = new Color(1f, 1f, 1f, 0.88f);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GameObject MakeRT(string name, Transform parent,
                                      Vector2 anchorMin, Vector2 anchorMax,
                                      Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt      = go.AddComponent<RectTransform>();
        rt.anchorMin  = anchorMin;
        rt.anchorMax  = anchorMax;
        rt.offsetMin  = offsetMin;
        rt.offsetMax  = offsetMax;
        return go;
    }

    private static void AddEventTrigger(UnityEngine.EventSystems.EventTrigger trigger,
                                         UnityEngine.EventSystems.EventTriggerType type,
                                         UnityEngine.Events.UnityAction<UnityEngine.EventSystems.BaseEventData> action)
    {
        var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(action);
        trigger.triggers.Add(entry);
    }
}
