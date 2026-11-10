using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de game over: respingos de sangue batem na tela, o sangue escorre do topo
/// (shader Resources/BloodScreen), tudo escurece em vermelho e aparece "GAME OVER".
/// Um clique volta pro menu. Monta a própria UI: é só chamar BloodGameOver.Show().
/// </summary>
public class BloodGameOver : MonoBehaviour
{
    private const string MenuScene = "Menu";
    private const string DripShader = "BloodScreen";
    private const int SplatterCount = 6;

    private static BloodGameOver _instance;

    private Texture2D[] _splatterTextures;
    private CanvasGroup _flood;
    private Material _dripMaterial;
    private RectTransform _splatterRoot;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _hint;
    private Sequence _sequence;
    private bool _canLeave;

    /// <param name="splatters">Texturas de respingo (ex.: as do Blood decal pack). Opcional.</param>
    public static void Show(Texture2D[] splatters = null)
    {
        if (_instance != null) return;
        var go = new GameObject("[GAME OVER]");
        go.SetActive(false);
        _instance = go.AddComponent<BloodGameOver>();
        _instance._splatterTextures = splatters;
        go.SetActive(true);
    }

    private void Awake()
    {
        GameDirector.Instance?.SetState(GameState.GameOver);
        BuildUI();
        Play();
    }

    private void Update()
    {
        if (!_canLeave || !Input.GetMouseButtonDown(0)) return;
        _canLeave = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;
        GameAudio.PlayUI(Sfx.TransitionOut, 0.5f);

        if (Application.CanStreamedLevelBeLoaded(MenuScene))
            SceneManager.LoadScene(MenuScene);
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        _sequence?.Kill();
        if (_dripMaterial != null) Destroy(_dripMaterial);
        if (_instance == this) _instance = null;
    }

    private void Play()
    {
        _sequence = DOTween.Sequence().SetUpdate(true);

        // Pancada: clarão vermelho e os respingos estourando na tela, um atrás do outro.
        _sequence.Append(_flood.DOFade(0.45f, 0.08f));
        _sequence.Append(_flood.DOFade(0.12f, 0.5f).SetEase(Ease.OutQuad));
        GameAudio.PlayUI(Sfx.StingerLow, 0.9f);
        float time = 0.05f;
        foreach (RectTransform splat in _splatterRoot)
        {
            _sequence.InsertCallback(time, () => GameAudio.PlayUI(Sfx.Splat, Random.Range(0.55f, 0.8f)));
            var image = splat.GetComponent<RawImage>();
            _sequence.Insert(time, image.DOFade(0.95f, 0.06f));
            _sequence.Insert(time, splat.DOScale(1f, 0.18f).SetEase(Ease.OutBack));
            time += Random.Range(0.06f, 0.14f);
        }

        // Sangue escorrendo do topo.
        if (_dripMaterial != null)
            _sequence.Insert(0.3f, _dripMaterial.DOFloat(1f, "_Progress", 3.4f).SetEase(Ease.Linear));

        // Escurece tudo e mostra o texto.
        _sequence.Insert(2.6f, _flood.DOFade(0.88f, 1.8f).SetEase(Ease.InSine));
        _sequence.InsertCallback(2.4f, () => GameAudio.PlayUI(Sfx.Drone, 0.7f));
        _sequence.Insert(4.2f, _title.DOFade(1f, 1.2f));
        _sequence.Insert(4.2f, _title.rectTransform.DOScale(1f, 1.6f).SetEase(Ease.OutQuad));
        _sequence.Insert(6.0f, _hint.DOFade(0.7f, 0.8f));
        _sequence.InsertCallback(6.0f, () => _canLeave = true);
    }

    private void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Camadas de baixo pra cima: escurecimento, respingos, escorrido, texto.
        var flood = MakeFullScreen("Flood", typeof(Image));
        flood.GetComponent<Image>().color = new Color(0.22f, 0f, 0f, 1f);
        _flood = flood.gameObject.AddComponent<CanvasGroup>();
        _flood.alpha = 0f;

        _splatterRoot = MakeFullScreen("Splatters");
        BuildSplatters();

        var shader = Resources.Load<Shader>(DripShader);
        if (shader != null)
        {
            _dripMaterial = new Material(shader);
            _dripMaterial.SetFloat("_Progress", 0f);
            _dripMaterial.SetFloat("_Seed", Random.Range(0f, 100f));
            _dripMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
            var drips = MakeFullScreen("Drips", typeof(RawImage)).GetComponent<RawImage>();
            drips.material = _dripMaterial;
            drips.raycastTarget = false;
        }
        else
        {
            Debug.LogWarning("[BloodGameOver] Shader Resources/BloodScreen não encontrado; sem o sangue escorrendo.");
        }

        _title = MakeText("Title", "GAME OVER", 150f, new Color(0.95f, 0.88f, 0.88f, 1f), new Vector2(0f, 40f));
        _title.fontStyle = FontStyles.Bold;
        _title.characterSpacing = 14f;
        _title.rectTransform.localScale = Vector3.one * 1.15f;

        _hint = MakeText("Hint", "Click to return to the menu", 32f, new Color(1f, 0.85f, 0.85f, 1f), new Vector2(0f, -130f));
    }

    private void BuildSplatters()
    {
        if (_splatterTextures == null || _splatterTextures.Length == 0) return;

        for (int i = 0; i < SplatterCount; i++)
        {
            var texture = _splatterTextures[Random.Range(0, _splatterTextures.Length)];
            if (texture == null) continue;

            var go = new GameObject($"Splat_{i}", typeof(RectTransform));
            go.transform.SetParent(_splatterRoot, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);

            float width = Random.Range(650f, 1250f);
            rect.sizeDelta = new Vector2(width, width * texture.height / texture.width);
            // Mais perto do centro que das bordas, como se tivesse batido na câmera.
            rect.anchoredPosition = new Vector2(Random.Range(-1f, 1f) * 700f, Random.Range(-1f, 1f) * 380f) * Random.Range(0.3f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            rect.localScale = Vector3.one * 1.4f;

            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = false;
        }
    }

    private RectTransform MakeFullScreen(string name, params System.Type[] components)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        foreach (var type in components) go.AddComponent(type);

        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var graphic = go.GetComponent<Graphic>();
        if (graphic != null) graphic.raycastTarget = false;
        return rect;
    }

    private TextMeshProUGUI MakeText(string name, string content, float size, Color color, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1600f, 220f);
        rect.anchoredPosition = position;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.alpha = 0f;
        text.raycastTarget = false;
        return text;
    }
}
