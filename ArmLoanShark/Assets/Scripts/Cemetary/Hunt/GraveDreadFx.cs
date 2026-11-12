using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela de quem ficou tempo demais escondido na cova: a escuridão fecha pelas bordas, terra cai do alto
/// e mãos sujas saem das bordas da tela, chegando cada vez mais perto. <see cref="PlayBurial"/> é a morte:
/// a terra cobre a tela toda e fica preto. Monta a própria UI; quem controla é o <see cref="CemetaryManager"/>.
/// </summary>
public class GraveDreadFx : MonoBehaviour
{
    private const float HalfWidth = 960f;
    private const float HalfHeight = 540f;
    private const float HandSize = 440f;

    private class Hand
    {
        public RectTransform Rect;
        public RawImage Image;
        public Vector2 Edge;       // onde fica o punho escondido, fora da tela
        public Vector2 Inward;     // direção pra dentro da tela
        public float BaseAngle;
        public float Threshold;    // nível em que começa a aparecer
        public float Reach;        // 0 = escondida, 1 = bem dentro
        public float Seed;
        public float NextJerk;
    }

    private class Speck
    {
        public RectTransform Rect;
        public RawImage Image;
        public Vector2 Velocity;
    }

    private CanvasGroup _group;
    private RawImage _dark;
    private RawImage _cover;
    private Image _black;
    private RectTransform _handRoot;
    private RectTransform _speckRoot;
    private readonly List<Hand> _hands = new List<Hand>();
    private readonly List<Speck> _specks = new List<Speck>();
    private readonly Stack<Speck> _pool = new Stack<Speck>();

    private float _level;
    private float _shown;
    private float _speckBudget;
    private bool _releasing;
    private bool _burying;

    public static GraveDreadFx Create()
    {
        var go = new GameObject("[GRAVE DREAD FX]", typeof(RectTransform), typeof(ExcludeFromSave));
        var fx = go.AddComponent<GraveDreadFx>();
        fx.Build();
        return fx;
    }

    /// <summary>0 = nada, 1 = prestes a morrer.</summary>
    public void SetLevel(float level)
    {
        _level = Mathf.Clamp01(level);
        _releasing = false;
    }

    /// <summary>Saiu da cova: tudo recua e some, depois se destrói.</summary>
    public void Release() => _releasing = true;

    /// <summary>Uma pá de terra caindo de uma vez.</summary>
    public void Clump(int count)
    {
        for (int i = 0; i < count; i++) SpawnSpeck(Random.Range(-1f, 1f) * 500f, 1.4f);
    }

    /// <summary>Morte: a terra desce cobrindo a tela e fica tudo preto.</summary>
    public void PlayBurial(float seconds)
    {
        _burying = true;
        _level = 1f;
        _cover.gameObject.SetActive(true);
        var rect = _cover.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        DOTween.To(() => rect.anchorMin.y, v => rect.anchorMin = new Vector2(0f, v), -0.1f, seconds)
            .SetEase(Ease.InQuad).SetTarget(this);
        _black.DOFade(1f, 0.6f).SetDelay(seconds * 0.85f).SetTarget(this);
    }

    /// <summary>Depois do renascimento: clareia e se destrói.</summary>
    public void FadeOutAndDestroy(float seconds)
    {
        _releasing = true;
        _group.DOFade(0f, seconds).SetTarget(this).OnComplete(() => Destroy(gameObject));
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 590; // abaixo do sangue do corte (600) e da transição (999)
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        // Mãos primeiro: a escuridão fica por cima e elas parecem sair de dentro dela.
        _handRoot = FullScreen("Hands");

        _dark = FullScreen("Dark").gameObject.AddComponent<RawImage>();
        _dark.texture = UiTextures.Vignette;
        _dark.color = new Color(0.03f, 0.02f, 0.01f, 0f);
        _dark.raycastTarget = false;

        _speckRoot = FullScreen("Dirt");

        _cover = FullScreen("Cover").gameObject.AddComponent<RawImage>();
        _cover.texture = UiTextures.Dirt;
        _cover.uvRect = new Rect(0f, 0f, 4f, 2.25f);
        _cover.raycastTarget = false;
        _cover.gameObject.SetActive(false);

        _black = FullScreen("Black").gameObject.AddComponent<Image>();
        _black.color = new Color(0f, 0f, 0f, 0f);
        _black.raycastTarget = false;

        // Mãos: de baixo (de onde ele está deitado) e dos lados. Cada uma aparece num nível diferente.
        AddHand(new Vector2(-560f, -HalfHeight - 120f), new Vector2(0.25f, 1f), -18f, 0.02f);
        AddHand(new Vector2(HalfWidth + 120f, 60f), new Vector2(-1f, 0.05f), 92f, 0.2f);
        AddHand(new Vector2(600f, -HalfHeight - 120f), new Vector2(-0.3f, 1f), 22f, 0.38f);
        AddHand(new Vector2(-HalfWidth - 120f, -60f), new Vector2(1f, 0.1f), -88f, 0.55f);
        AddHand(new Vector2(40f, -HalfHeight - 140f), new Vector2(0f, 1f), 4f, 0.75f);
    }

    private void AddHand(Vector2 edge, Vector2 inward, float angle, float threshold)
    {
        var rect = (RectTransform)new GameObject("Hand", typeof(RectTransform)).transform;
        rect.SetParent(_handRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f); // gira em volta do punho
        rect.sizeDelta = new Vector2(HandSize, HandSize);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = UiTextures.Hand;
        image.raycastTarget = false;
        image.color = new Color(0.62f, 0.6f, 0.56f, 0f);
        if (Random.value < 0.5f) rect.localScale = new Vector3(-1f, 1f, 1f); // mão esquerda/direita
        _hands.Add(new Hand
        {
            Rect = rect, Image = image, Edge = edge, Inward = inward.normalized, BaseAngle = angle,
            Threshold = threshold, Seed = Random.Range(0f, 100f)
        });
    }

    private RectTransform FullScreen(string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float target = _releasing ? 0f : _level;
        _shown = Mathf.MoveTowards(_shown, target, dt * (_releasing ? 1.5f : 0.6f));

        // Escuridão fechando, "respirando" devagar.
        float breathe = 0.92f + 0.08f * Mathf.Sin(Time.time * 2.1f);
        var dark = _dark.color;
        dark.a = Mathf.Lerp(0f, 0.93f, Mathf.Sqrt(_shown)) * breathe;
        _dark.color = dark;

        // Terra caindo do alto.
        if (!_releasing)
        {
            _speckBudget += dt * Mathf.Lerp(3f, 70f, _shown) * (_burying ? 4f : 1f);
            while (_speckBudget >= 1f)
            {
                _speckBudget -= 1f;
                SpawnSpeck(Random.Range(-1f, 1f) * HalfWidth, 1f);
            }
        }
        UpdateSpecks(dt);
        UpdateHands(dt);

        if (_releasing && _shown <= 0f && _specks.Count == 0 && !DOTween.IsTweening(this)) Destroy(gameObject);
    }

    // ── Mãos ─────────────────────────────────────────────────────────────────

    private void UpdateHands(float dt)
    {
        foreach (var hand in _hands)
        {
            float goal = _shown > hand.Threshold
                ? Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(hand.Threshold, 1f, _shown))
                : 0f;
            if (_burying) goal = 1.15f;

            // Avançam aos trancos: param, dão um puxão, param de novo. Recuam rápido.
            hand.NextJerk -= dt;
            float speed = goal < hand.Reach ? 2f : hand.NextJerk <= 0f ? 1.6f : 0.08f;
            if (hand.NextJerk <= -0.18f) hand.NextJerk = Random.Range(0.5f, 1.6f);
            hand.Reach = Mathf.MoveTowards(hand.Reach, goal, dt * speed);

            float maxIn = Mathf.Abs(hand.Inward.x) > 0.5f ? 330f : 300f;
            float twitch = (Mathf.PerlinNoise(hand.Seed, Time.time * 3f) - 0.5f) * 14f;
            hand.Rect.anchoredPosition = hand.Edge + hand.Inward * (hand.Reach * maxIn)
                                         + new Vector2(Mathf.PerlinNoise(hand.Seed + 5f, Time.time * 6f) - 0.5f, 0f) * 8f;
            hand.Rect.localRotation = Quaternion.Euler(0f, 0f, hand.BaseAngle + twitch);

            var color = hand.Image.color;
            color.a = Mathf.Clamp01(hand.Reach * 3f);
            hand.Image.color = color;
        }
    }

    // ── Terra ────────────────────────────────────────────────────────────────

    private void SpawnSpeck(float x, float power)
    {
        if (_specks.Count >= 500) return;
        var speck = _pool.Count > 0 ? _pool.Pop() : NewSpeck();
        speck.Rect.gameObject.SetActive(true);
        speck.Rect.anchoredPosition = new Vector2(x, HalfHeight + Random.Range(10f, 80f));
        float size = Random.Range(3f, 15f) * power;
        speck.Rect.sizeDelta = new Vector2(size, size * Random.Range(0.7f, 1.3f));
        speck.Velocity = new Vector2(Random.Range(-60f, 60f), -Random.Range(150f, 600f) * power);
        float k = Random.Range(0.06f, 0.22f);
        speck.Image.color = new Color(k * 1.2f, k * 0.85f, k * 0.5f, Random.Range(0.75f, 1f));
        _specks.Add(speck);
    }

    private Speck NewSpeck()
    {
        var rect = (RectTransform)new GameObject("Speck", typeof(RectTransform)).transform;
        rect.SetParent(_speckRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = UiTextures.Dot;
        image.raycastTarget = false;
        return new Speck { Rect = rect, Image = image };
    }

    private void UpdateSpecks(float dt)
    {
        for (int i = _specks.Count - 1; i >= 0; i--)
        {
            var speck = _specks[i];
            speck.Velocity.y -= 1400f * dt;
            speck.Rect.anchoredPosition += speck.Velocity * dt;
            if (speck.Rect.anchoredPosition.y < -HalfHeight - 40f)
            {
                _specks.RemoveAt(i);
                speck.Rect.gameObject.SetActive(false);
                _pool.Push(speck);
            }
        }
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        if (_black != null) _black.DOKill();
    }
}
