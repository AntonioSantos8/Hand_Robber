using TMPro;
using UnityEngine;

public class EventsFunc : MonoBehaviour
{
    [SerializeField] private TMP_Text missionText;

    [SerializeField] private GameObject[] scenesModels;
    [SerializeField] private ChangeSceneEvent changeSceneEvent;

    [Header("HUD de missão")]
    [SerializeField] private string objectiveLabel = "OBJECTIVE";
    [SerializeField] private float fadeSpeed = 3f;

    // Texto que vem da cena antes da primeira missão; nunca deve aparecer.
    private const string PlaceholderText = "New Text";

    private TextMeshProUGUI _label;
    private float _alpha;

    public void DesactiveScene()
    {
        foreach (var scene in scenesModels)
        {
            scene.SetActive(false);
        }
        Debug.Log("[EventsFunc] Desactivating scenes");
    }
    public void EventSceneChange(ChangeSceneEvent changeSceneEvent)
    {
        changeSceneEvent.Execute(() => { });
    }
    void OnEnable()  => changeSceneEvent.OnSceneChanged.AddListener(DesactiveScene);
    void OnDisable() => changeSceneEvent.OnSceneChanged.RemoveListener(DesactiveScene);

    private void Awake() => StyleMissionHud();

    public void ChangeMissionText(string newText)
    {
        if (missionText != null)
        {
            Debug.Log($"[EventsFunc] Changing mission text to: {newText}");
            if (missionText.text != newText)
            {
                _alpha = 0f; // missão nova entra com fade
                if (!string.IsNullOrEmpty(newText)) GameAudio.Play2D(Sfx.Objective, 0.55f, 0f);
            }
            missionText.text = newText;
        }
    }

    // Só aparece com o jogador no controle: some sentado no PC, em diálogo, cutscene, pause e game over.
    private void Update()
    {
        if (missionText == null) return;

        string text = missionText.text;
        bool hasMission = !string.IsNullOrWhiteSpace(text) && text != PlaceholderText;
        bool exploring = GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring;
        float target = hasMission && exploring ? 1f : 0f;

        _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime * fadeSpeed);
        missionText.alpha = _alpha;
        if (_label != null) _label.alpha = _alpha * 0.8f;
    }

    // O texto da cena usava a fonte padrão num retângulo de 200x50. Aqui ele ganha a fonte do jogo,
    // vai pro canto de cima e ganha uma etiqueta "OBJECTIVE" (objeto novo, último filho, fora do save).
    private void StyleMissionHud()
    {
        if (missionText == null) return;
        MenuStyle.EnsureFonts();

        if (missionText.text == PlaceholderText) missionText.text = "";
        if (MenuStyle.BodyFont != null)
        {
            missionText.font = MenuStyle.BodyFont;
            if (MenuStyle.BodyMaterial != null) missionText.fontSharedMaterial = MenuStyle.BodyMaterial;
        }
        missionText.fontSize = 30f;
        missionText.color = new Color(0.86f, 0.86f, 0.84f, 1f);
        missionText.characterSpacing = 2f;
        missionText.alignment = TextAlignmentOptions.TopLeft;
        missionText.textWrappingMode = TextWrappingModes.Normal;
        missionText.raycastTarget = false;

        var rect = missionText.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(60f, -82f);
        rect.sizeDelta = new Vector2(820f, 90f);

        var labelObject = new GameObject("MissionLabel", typeof(RectTransform), typeof(ExcludeFromSave));
        labelObject.transform.SetParent(rect.parent, false);
        _label = labelObject.AddComponent<TextMeshProUGUI>();
        if (MenuStyle.BodyFont != null) _label.font = MenuStyle.BodyFont;
        if (MenuStyle.BodyMaterial != null) _label.fontSharedMaterial = MenuStyle.BodyMaterial;
        _label.text = objectiveLabel;
        _label.fontSize = 20f;
        _label.characterSpacing = 8f;
        _label.color = new Color(0.62f, 0.62f, 0.62f, 1f);
        _label.alignment = TextAlignmentOptions.BottomLeft;
        _label.raycastTarget = false;

        var labelRect = _label.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(60f, -50f);
        labelRect.sizeDelta = new Vector2(400f, 30f);

        _alpha = 0f;
        missionText.alpha = 0f;
        _label.alpha = 0f;
    }
}
