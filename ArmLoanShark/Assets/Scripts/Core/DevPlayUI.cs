using PixeLadder.EasyTransition;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Painel de desenvolvimento que aparece quando GameDirector._devMode = true.
/// Cria botões em runtime para cada capítulo, permitindo pular direto a qualquer ponto.
/// Toggle com F1.
/// </summary>
public class DevPlayUI : MonoBehaviour
{
    private Canvas _canvas;

    // ── Entry point ───────────────────────────────────────────────────────────

    /// <summary>Chamado pelo GameDirector.Start() quando _devMode está ativo.</summary>
    public static void SpawnIfNeeded()
    {
        var go = new GameObject("[DevPlay] UI");
        go.AddComponent<DevPlayUI>();
    }

    void Start()
    {
        if (GameDirector.Instance == null || !GameDirector.Instance.DevMode)
        {
            Destroy(gameObject);
            return;
        }
        BuildUI();
    }

    void Update()
    {
        if (_canvas != null && Input.GetKeyDown(KeyCode.F1))
            _canvas.gameObject.SetActive(!_canvas.gameObject.activeSelf);

        if (GameDirector.Instance == null) return;

        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
            {
                DevJump(i);
                break;
            }
        }
    }

    // ── UI construction ───────────────────────────────────────────────────────

    private void BuildUI()
    {
        // Root canvas
        var canvasGO = new GameObject("[DevPlay] Canvas");
        _canvas = canvasGO.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 99;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // Garante que existe um EventSystem para processar cliques
        if (EventSystem.current == null)
        {
            var esGO = new GameObject("[DevPlay] EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
        }

        // Side panel background
        var panel = CreatePanel(canvasGO.transform);

        // Title
        CreateLabel(panel.transform,
                    "DEV PLAY  [F1 toggle]",
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, -4f), new Vector2(0f, 30f),
                    11f, new Color(1f, 0.75f, 0.2f), FontStyles.Bold,
                    TextAlignmentOptions.Center);

        // Chapter buttons
        var chapters = GameDirector.Instance.Chapters;
        const float btnH = 42f;
        const float pad = 5f;
        float startY = -38f;

        for (int i = 0; i < chapters.Count; i++)
        {
            int captured = i;
            var chapter = chapters[i];

            var btnRT = CreateButton(panel.transform, $"Btn_Ch{i}",
                                     new Vector2(0f, startY - i * (btnH + pad)),
                                     btnH,
                                     () => DevJump(captured));

            CreateLabel(btnRT.transform,
                        $"[{i}]  {chapter.ChapterName}",
                        Vector2.zero, Vector2.one,
                        new Vector2(8f, 0f), new Vector2(-8f, 0f),
                        13f, Color.white, FontStyles.Normal);
        }
    }

    private GameObject CreatePanel(Transform parent)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(210f, 0f);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.04f, 0.04f, 0.08f, 0.93f);

        return go;
    }

    private RectTransform CreateButton(Transform parent, string name, Vector2 anchoredPos, float height, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.05f, 1f);
        rt.anchorMax = new Vector2(0.95f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(0f, height);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.12f, 0.28f, 0.62f, 0.92f);

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.highlightedColor = new Color(0.22f, 0.45f, 0.85f);
        colors.pressedColor = new Color(0.07f, 0.16f, 0.40f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        return rt;
    }

    private void CreateLabel(Transform parent, string text,
                              Vector2 anchorMin, Vector2 anchorMax,
                              Vector2 offsetMin, Vector2 offsetMax,
                              float fontSize, Color color, FontStyles style,
                              TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }

    // ── Jump logic ────────────────────────────────────────────────────────────

    private void DevJump(int index)
    {
        var chapters = GameDirector.Instance.Chapters;
        if (index < 0 || index >= chapters.Count) return;
        var chapter = chapters[index];

        // Set narrative state and start executing the chapter's first event.
        GameDirector.Instance.JumpToChapter(index);

        // Teleport player to the chapter's configured dev spawn.
        if (!string.IsNullOrEmpty(chapter.DevSpawnTargetId))
        {
            var targetTransform = SceneTransitionTarget.FindById(chapter.DevSpawnTargetId);
            if (targetTransform != null)
            {
                var st = targetTransform.GetComponent<SceneTransitionTarget>();
                if (st?.SceneRoot != null)
                    SceneTransitioner.Instance?.SetActiveSceneRoot(st.SceneRoot);

                SceneTransitioner.Instance?.TeleportPlayer(targetTransform);
            }
            else
            {
                Debug.LogWarning($"[DevPlay] DevSpawnTargetId '{chapter.DevSpawnTargetId}' não encontrado na cena.");
            }
        }

        Debug.Log($"[DevPlay] Pulou para capítulo {index}: {chapter.ChapterName}");
    }
}
