using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sangue na tela enquanto o jogador corta o próprio braço: vinheta vermelha pulsando, jatos de gotas
/// subindo de baixo (de onde está o braço), respingos grudando na "lente" e, no corte, um clarão vermelho,
/// uma explosão de sangue e o sangue escorrendo do topo (shader Resources/BloodScreen, o mesmo do game over).
/// Monta a própria UI. Depois do corte vai sumindo sozinho e se destrói.
/// </summary>
public class ArmCutFx : MonoBehaviour
{
    private const float HalfWidth = 960f;
    private const float HalfHeight = 540f;
    private const int MaxDrops = 420;
    private const float Gravity = 2600f;

    private class Drop
    {
        public RectTransform Rect;
        public RawImage Image;
        public Vector2 Velocity;
        public float StickAt;      // segundos até "bater na lente" (<0 = não gruda)
        public bool Stuck;
        public float Age;
        public float FadeTime;
    }

    private Texture2D[] _splatTextures;
    private CanvasGroup _group;
    private RawImage _vignette;
    private Image _flash;
    private RectTransform _splatRoot;
    private RectTransform _dropRoot;
    private Material _dripMaterial;
    private RawImage _drips;
    private readonly List<Drop> _drops = new List<Drop>();
    private readonly Stack<Drop> _pool = new Stack<Drop>();

    private bool _cutting;
    private float _progress;
    private float _dropBudget;
    private float _splatTimer;
    private float _vignetteLevel;
    private bool _finished;

    public static ArmCutFx Create(Texture2D[] splatters)
    {
        var go = new GameObject("[ARM CUT FX]", typeof(RectTransform), typeof(ExcludeFromSave));
        var fx = go.AddComponent<ArmCutFx>();
        fx._splatTextures = splatters;
        fx.Build();
        return fx;
    }

    /// <summary>Chamado todo frame enquanto o corte está acontecendo.</summary>
    public void SetCutting(bool cutting, float progress)
    {
        _cutting = cutting;
        _progress = Mathf.Clamp01(progress);
    }

    /// <summary>Jorro de sangue (ex.: num gemido de dor).</summary>
    public void Spurt(int count, float power)
    {
        for (int i = 0; i < count; i++) SpawnDrop(power);
    }

    /// <summary>O braço saiu: clarão, explosão de sangue, respingos grandes e o sangue escorrendo.</summary>
    public void PlayCut()
    {
        _cutting = false;
        _finished = true;
        _vignetteLevel = 1f;

        _flash.DOKill();
        _flash.color = new Color(0.75f, 0f, 0f, 0.9f);
        _flash.DOFade(0.18f, 0.9f).SetEase(Ease.OutQuad).OnComplete(() => _flash.DOFade(0f, 4f));

        Spurt(160, 1.5f);
        for (int i = 0; i < 9; i++) AddSplat(Random.Range(380f, 900f), anywhere: true, delay: i * Random.Range(0.03f, 0.08f));

        if (_dripMaterial != null)
        {
            _drips.enabled = true;
            DOTween.To(() => _dripMaterial.GetFloat("_Progress"), v => _dripMaterial.SetFloat("_Progress", v), 0.45f, 4f)
                .SetEase(Ease.OutSine).SetTarget(this);
        }

        // Fica na tela durante o choque e a transição, e some antes do jogador ter que entregar os braços.
        _group.DOFade(0f, 4f).SetDelay(4.5f).SetEase(Ease.InQuad).SetTarget(this).OnComplete(() => Destroy(gameObject));
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // acima do HUD, abaixo da transição (999) e do game over (1000)
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        _vignette = FullScreen("Vignette").gameObject.AddComponent<RawImage>();
        _vignette.texture = UiTextures.Vignette;
        _vignette.color = new Color(0.45f, 0f, 0f, 0f);
        _vignette.raycastTarget = false;

        _splatRoot = FullScreen("Splats");
        _dropRoot = FullScreen("Drops");

        var shader = Resources.Load<Shader>("BloodScreen");
        if (shader != null)
        {
            _dripMaterial = new Material(shader);
            _dripMaterial.SetFloat("_Progress", 0f);
            _dripMaterial.SetFloat("_Seed", Random.Range(0f, 100f));
            _dripMaterial.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
            _drips = FullScreen("Drips").gameObject.AddComponent<RawImage>();
            _drips.material = _dripMaterial;
            _drips.raycastTarget = false;
            _drips.enabled = false; // o shader mostra uma faixa no topo mesmo em 0: só liga no golpe final
        }

        _flash = FullScreen("Flash").gameObject.AddComponent<Image>();
        _flash.color = new Color(0.75f, 0f, 0f, 0f);
        _flash.raycastTarget = false;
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

        // Vinheta: fecha conforme o corte avança e pulsa como um coração acelerado.
        float target = _finished ? 0.6f : _cutting ? 0.25f + 0.6f * _progress : _progress * 0.4f;
        _vignetteLevel = Mathf.MoveTowards(_vignetteLevel, target, dt * (_finished ? 0.08f : 0.8f));
        float bpm = Mathf.Lerp(80f, 160f, _progress);
        float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * bpm / 60f)), 8f);
        var color = _vignette.color;
        color.a = Mathf.Clamp01(_vignetteLevel * (0.85f + 0.25f * beat));
        _vignette.color = color;

        if (_cutting)
        {
            // Jato contínuo, cada vez mais forte.
            _dropBudget += dt * Mathf.Lerp(10f, 75f, _progress);
            while (_dropBudget >= 1f)
            {
                _dropBudget -= 1f;
                SpawnDrop(Mathf.Lerp(0.6f, 1.15f, _progress));
            }

            _splatTimer -= dt;
            if (_splatTimer <= 0f)
            {
                _splatTimer = Mathf.Lerp(1.1f, 0.3f, _progress) * Random.Range(0.7f, 1.3f);
                AddSplat(Mathf.Lerp(160f, 420f, _progress), anywhere: false, delay: 0f);
            }
        }

        UpdateDrops(dt);
    }

    // ── Gotas ────────────────────────────────────────────────────────────────

    private void SpawnDrop(float power)
    {
        if (_drops.Count >= MaxDrops) return;

        var drop = _pool.Count > 0 ? _pool.Pop() : NewDrop();
        drop.Rect.gameObject.SetActive(true);
        drop.Age = 0f;
        drop.Stuck = false;
        drop.FadeTime = Random.Range(4f, 9f);

        // Sai de baixo (o braço está abaixo da visão), mais concentrado no meio.
        float x = Random.Range(-1f, 1f);
        x = x * Mathf.Abs(x) * 650f;
        drop.Rect.anchoredPosition = new Vector2(x, -HalfHeight - 30f);
        drop.Velocity = new Vector2(Random.Range(-450f, 450f) - x * 0.4f, Random.Range(900f, 1900f)) * power;

        float size = Random.Range(7f, 30f) * Mathf.Lerp(0.8f, 1.3f, power - 0.5f);
        drop.Rect.sizeDelta = new Vector2(size, size * Random.Range(1f, 1.6f));
        drop.Rect.localScale = Vector3.one;
        drop.Image.color = new Color(Random.Range(0.35f, 0.62f), 0f, 0f, 0.95f);
        drop.StickAt = Random.value < 0.22f ? Random.Range(0.15f, 0.7f) : -1f;
        _drops.Add(drop);
    }

    private Drop NewDrop()
    {
        var rect = (RectTransform)new GameObject("Drop", typeof(RectTransform)).transform;
        rect.SetParent(_dropRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = UiTextures.Dot;
        image.raycastTarget = false;
        return new Drop { Rect = rect, Image = image };
    }

    private void UpdateDrops(float dt)
    {
        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var drop = _drops[i];
            drop.Age += dt;

            if (!drop.Stuck)
            {
                if (drop.StickAt > 0f && drop.Age >= drop.StickAt)
                {
                    // Bateu na lente: vira uma mancha que escorre devagar e some.
                    drop.Stuck = true;
                    drop.Age = 0f;
                    drop.Rect.localScale = Vector3.one * Random.Range(1.6f, 2.6f);
                    drop.Velocity = new Vector2(0f, -Random.Range(8f, 30f));
                }
                else
                {
                    drop.Velocity.y -= Gravity * dt;
                    drop.Rect.anchoredPosition += drop.Velocity * dt;
                    drop.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(drop.Velocity.y, drop.Velocity.x) * Mathf.Rad2Deg - 90f);
                    if (drop.Rect.anchoredPosition.y < -HalfHeight - 80f && drop.Velocity.y < 0f) { Recycle(i); continue; }
                }
            }
            else
            {
                drop.Rect.anchoredPosition += drop.Velocity * dt;
                var c = drop.Image.color;
                c.a = 0.95f * Mathf.Clamp01(1f - drop.Age / drop.FadeTime);
                drop.Image.color = c;
                if (drop.Age >= drop.FadeTime) { Recycle(i); continue; }
            }
        }
    }

    private void Recycle(int index)
    {
        var drop = _drops[index];
        _drops.RemoveAt(index);
        drop.Rect.gameObject.SetActive(false);
        _pool.Push(drop);
    }

    // ── Respingos ────────────────────────────────────────────────────────────

    private void AddSplat(float size, bool anywhere, float delay)
    {
        Texture2D texture = null;
        if (_splatTextures != null && _splatTextures.Length > 0 && Random.value < 0.5f)
            texture = _splatTextures[Random.Range(0, _splatTextures.Length)];
        if (texture == null) texture = UiTextures.Splat(Random.Range(0, 6));

        var rect = (RectTransform)new GameObject("Splat", typeof(RectTransform)).transform;
        rect.SetParent(_splatRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size * texture.height / Mathf.Max(1f, texture.width));
        rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        // Durante o corte: nas bordas e embaixo. No golpe final: em qualquer lugar.
        Vector2 position;
        if (anywhere)
            position = new Vector2(Random.Range(-1f, 1f) * 760f, Random.Range(-1f, 1f) * 420f);
        else
        {
            float side = Random.value;
            position = side < 0.5f
                ? new Vector2(Random.Range(-1f, 1f) * 820f, Random.Range(-HalfHeight, -150f))
                : new Vector2((Random.value < 0.5f ? -1f : 1f) * Random.Range(600f, 900f), Random.Range(-HalfHeight, HalfHeight * 0.6f));
        }
        rect.anchoredPosition = position;

        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0f);

        rect.localScale = Vector3.one * 0.4f;
        var seq = DOTween.Sequence().SetTarget(this).SetDelay(delay);
        seq.Append(image.DOFade(0.92f, 0.05f));
        seq.Join(rect.DOScale(1f, 0.16f).SetEase(Ease.OutBack));
        // Escorre um pouco pra baixo e vai apagando.
        seq.Append(rect.DOAnchorPosY(position.y - Random.Range(20f, 90f), Random.Range(5f, 9f)).SetEase(Ease.InSine));
        seq.Join(image.DOFade(0f, Random.Range(6f, 11f)).SetEase(Ease.InQuad));
        seq.OnComplete(() => { if (rect != null) Destroy(rect.gameObject); });
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        if (_flash != null) _flash.DOKill();
        if (_group != null) _group.DOKill();
        if (_dripMaterial != null) Destroy(_dripMaterial);
        foreach (Transform child in _splatRoot != null ? _splatRoot : transform)
        {
            var image = child.GetComponent<RawImage>();
            if (image != null) image.DOKill();
            child.DOKill();
        }
    }
}
