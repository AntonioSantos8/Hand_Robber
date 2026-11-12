using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela da revelação ("o terceiro braço é o seu"). Fica no objeto RevealOverlay, que a Timeline ArmReveal
/// liga e desliga: ao ligar, escurece a tela, digita as duas primeiras frases com o coração acelerando,
/// faz uma pausa em silêncio e bate a última frase grande, vermelha e tremendo. Dura ~12 s
/// (a Timeline precisa durar pelo menos <see cref="Duration"/>).
/// Os textos ficam aqui (só ASCII: as fontes do jogo não têm acento).
/// </summary>
[DisallowMultipleComponent]
public class ArmRevealOverlay : MonoBehaviour
{
    public const float Duration = 12f;

    [SerializeField] private string line1 = "They asked for three arms.";
    [SerializeField] private string line2 = "The graves only had two.";
    [SerializeField] private string line3 = "The third one is yours.";
    [Tooltip("Letras por segundo ao digitar.")]
    [SerializeField] private float typeSpeed = 20f;

    private Image _background;
    private RectTransform _fx;
    private RawImage _vignette;
    private Image _flash;
    private TextMeshProUGUI _text1, _text2, _text3, _text3Shadow;
    private Sequence _sequence;
    private bool _shaking;
    private Vector2 _text3Base;

    private void Awake()
    {
        _background = GetComponent<Image>();
        // Esconde o texto antigo da cena (desliga só o componente: ligar/desligar objeto entra no save).
        foreach (var old in GetComponentsInChildren<TMP_Text>(true)) old.enabled = false;
        Build();
    }

    private void OnEnable()
    {
        if (_fx == null) return;
        Play();
    }

    private void OnDisable()
    {
        _sequence?.Kill();
        _sequence = null;
        _shaking = false;
    }

    private void Update()
    {
        if (!_shaking || _text3 == null) return;
        // Tremor nervoso da última frase.
        Vector2 jitter = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 3.5f;
        _text3.rectTransform.anchoredPosition = _text3Base + jitter;
        _text3Shadow.rectTransform.anchoredPosition = _text3Base + new Vector2(7f, -6f) - jitter * 1.6f;
    }

    private void Build()
    {
        MenuStyle.EnsureFonts();

        _fx = (RectTransform)new GameObject("RevealFx", typeof(RectTransform), typeof(ExcludeFromSave)).transform;
        _fx.SetParent(transform, false);
        Stretch(_fx);

        _vignette = new GameObject("Vignette", typeof(RectTransform)).AddComponent<RawImage>();
        _vignette.transform.SetParent(_fx, false);
        Stretch(_vignette.rectTransform);
        _vignette.texture = UiTextures.Vignette;
        _vignette.raycastTarget = false;

        _text1 = Text("Line1", line1, MenuStyle.BodyFont, 54f, new Color(0.78f, 0.74f, 0.72f), new Vector2(0f, 150f));
        _text2 = Text("Line2", line2, MenuStyle.BodyFont, 54f, new Color(0.78f, 0.74f, 0.72f), new Vector2(0f, 60f));
        _text3Shadow = Text("Line3Shadow", line3, MenuStyle.TitleFont, 112f, new Color(0.25f, 0f, 0f), new Vector2(7f, -126f));
        _text3 = Text("Line3", line3, MenuStyle.TitleFont, 112f, new Color(0.8f, 0.04f, 0.04f), new Vector2(0f, -120f));
        _text3.fontStyle = _text3Shadow.fontStyle = FontStyles.Bold;
        _text3.characterSpacing = _text3Shadow.characterSpacing = 2f;
        // A fonte de título é larga: deixa o TMP diminuir pra caber na largura.
        foreach (var t in new[] { _text3, _text3Shadow })
        {
            t.enableAutoSizing = true;
            t.fontSizeMin = 40f;
            t.fontSizeMax = 96f;
        }
        _text3Base = _text3.rectTransform.anchoredPosition;

        _flash = new GameObject("Flash", typeof(RectTransform)).AddComponent<Image>();
        _flash.transform.SetParent(_fx, false);
        Stretch(_flash.rectTransform);
        _flash.raycastTarget = false;
    }

    private void Play()
    {
        _sequence?.Kill();
        _shaking = false;

        if (_background != null) _background.color = new Color(0f, 0f, 0f, 0f);
        _vignette.color = new Color(0.22f, 0f, 0f, 0f);
        _flash.color = new Color(0.8f, 0f, 0f, 0f);
        foreach (var t in new[] { _text1, _text2 })
        {
            t.alpha = 1f;
            t.maxVisibleCharacters = 0;
            t.rectTransform.localScale = Vector3.one;
        }
        _text3.alpha = 0f;
        _text3Shadow.alpha = 0f;
        _text3.rectTransform.anchoredPosition = _text3Base;

        var s = DOTween.Sequence().SetTarget(this);
        _sequence = s;

        // Escurece devagar.
        if (_background != null) s.Insert(0f, _background.DOFade(0.96f, 1.8f).SetEase(Ease.InQuad));
        s.Insert(0.4f, _vignette.DOFade(0.45f, 3f));
        s.InsertCallback(0.2f, () => GameAudio.Play2D(Sfx.Drone, 0.45f, 0f));

        // Coração acelerando até a pausa.
        for (float t = 0.6f; t < 6.4f; t += Mathf.Lerp(0.95f, 0.38f, t / 6.4f))
            s.InsertCallback(t, () => GameAudio.Play2D(Sfx.Heartbeat, 0.75f, 0.02f));

        float at = 1.6f;
        at = TypeLine(s, _text1, line1, at) + 0.9f;
        at = TypeLine(s, _text2, line2, at) + 1.2f;

        // As duas frases apagam e tudo fica em silêncio por um instante...
        s.Insert(at, _text1.DOFade(0.25f, 0.8f));
        s.Insert(at, _text2.DOFade(0.25f, 0.8f));
        at += 1.3f;

        // ...e a última frase bate na tela.
        s.InsertCallback(at, () =>
        {
            GameAudio.Play2D(Sfx.Stinger, 0.9f, 0f);
            GameAudio.Play2D(Sfx.StingerLow, 0.9f, 0f);
            _shaking = true;
        });
        s.Insert(at, _text3.DOFade(1f, 0.08f));
        s.Insert(at, _text3Shadow.DOFade(0.9f, 0.08f));
        s.Insert(at, _text3.rectTransform.DOScale(1f, 0.22f).From(2.4f).SetEase(Ease.OutQuart));
        s.Insert(at, _text3Shadow.rectTransform.DOScale(1f, 0.26f).From(2.8f).SetEase(Ease.OutQuart));
        s.Insert(at, _flash.DOFade(0.55f, 0.05f));
        s.Insert(at + 0.05f, _flash.DOFade(0f, 0.9f));
        s.Insert(at, _vignette.DOFade(0.85f, 0.15f));
        s.Insert(at, ((RectTransform)transform).DOShakeAnchorPos(0.6f, 40f, 30, 90f, false, true));
        s.Insert(at + 0.2f, _text1.DOFade(0f, 1.5f));
        s.Insert(at + 0.2f, _text2.DOFade(0f, 1.5f));

        // Pulsa vermelho enquanto fica na tela.
        s.Insert(at + 0.6f, _vignette.DOFade(0.55f, 0.7f).SetLoops(4, LoopType.Yoyo));

        // Some.
        float end = Duration - 1.4f;
        s.Insert(end, _text3.DOFade(0f, 1.2f));
        s.Insert(end, _text3Shadow.DOFade(0f, 1.2f));
        s.Insert(end, _vignette.DOFade(0f, 1.2f));
        if (_background != null) s.Insert(end + 0.3f, _background.DOFade(0f, 1f));
        s.InsertCallback(end + 1.2f, () => _shaking = false);
    }

    // Digita a frase letra por letra. Devolve quando termina.
    private float TypeLine(Sequence s, TextMeshProUGUI text, string line, float at)
    {
        float duration = line.Length / Mathf.Max(1f, typeSpeed);
        s.Insert(at, DOTween.To(() => text.maxVisibleCharacters, v => text.maxVisibleCharacters = v, line.Length, duration).SetEase(Ease.Linear));
        return at + duration;
    }

    private TextMeshProUGUI Text(string name, string content, TMP_FontAsset font, float size, Color color, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(_fx, false);
        // Largura relativa à tela (92%), pra caber em qualquer proporção; o TMP reduz a fonte se precisar.
        rect.anchorMin = new Vector2(0.04f, 0.5f);
        rect.anchorMax = new Vector2(0.96f, 0.5f);
        rect.sizeDelta = new Vector2(0f, 160f);
        rect.anchoredPosition = position;

        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy() => _sequence?.Kill();
}
