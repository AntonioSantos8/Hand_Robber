using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Jogador ferido depois de cortar o próprio braço (indo e entregando os braços pros agiotas):
/// vinheta vermelha pulsando no ritmo do coração, sangue nos cantos de baixo da tela, gotas escorrendo,
/// a vista escurecendo de vez em quando, tremor leve contínuo com espasmos, batimento, gemidos de dor
/// e gotas de sangue pingando no chão por onde ele passa.
/// Monta a própria UI. O <see cref="ArmQuest"/> cria, liga/desliga com <see cref="SetActive"/> e destrói.
/// </summary>
public class WoundedFx : MonoBehaviour
{
    private const float HalfWidth = 960f;
    private const float HalfHeight = 540f;
    private const float BeatsPerMinute = 92f;
    private const float Tremor = 0.16f;        // tremor contínuo (ScreenShake usa o quadrado: é leve)
    private const int MaxFloorDrops = 90;
    private const float FloorDropEvery = 0.7f; // metros andados entre uma gota e outra no chão

    private Texture2D[] _splatTextures;
    private CanvasGroup _group;
    private RawImage _vignette;
    private Image _dim;
    private RectTransform _stainRoot;
    private RectTransform _dripRoot;

    private bool _active;
    private bool _allowGrunts;
    private float _beatTimer;
    private float _beatPulse;
    private float _gruntTimer;
    private float _spasmTimer;
    private float _dimTimer;
    private float _dripTimer;
    private float _standTimer;
    private Vector3 _lastDropPosition;
    private bool _hasLastDrop;
    private Transform _player;

    private Transform _floorRoot;
    private readonly Queue<GameObject> _floorDrops = new Queue<GameObject>();
    private readonly Dictionary<Texture2D, Material> _floorMaterials = new Dictionary<Texture2D, Material>();

    public static WoundedFx Create(Texture2D[] splatters)
    {
        var go = new GameObject("[WOUNDED FX]", typeof(RectTransform), typeof(ExcludeFromSave));
        var fx = go.AddComponent<WoundedFx>();
        fx._splatTextures = splatters;
        fx.Build();
        return fx;
    }

    /// <summary>
    /// Liga ou desliga os efeitos (some/aparece devagar). Sem gemidos quando <paramref name="allowGrunts"/>
    /// é false (ex.: durante um diálogo, pra não falar por cima das falas).
    /// </summary>
    public void SetActive(bool active, bool allowGrunts)
    {
        _allowGrunts = allowGrunts;
        if (active == _active) return;
        _active = active;

        _group.DOKill();
        _group.DOFade(active ? 1f : 0f, active ? 2.5f : 0.8f).SetEase(Ease.OutQuad);
        if (!active)
        {
            ScreenShake.SetSustained(this, 0f);
            _hasLastDrop = false;
        }
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 590; // logo abaixo do ArmCutFx (600), acima do HUD
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        _vignette = FullScreen("Vignette").gameObject.AddComponent<RawImage>();
        _vignette.texture = UiTextures.Vignette;
        _vignette.color = new Color(0.4f, 0f, 0f, 0f);
        _vignette.raycastTarget = false;

        // Manchas fixas nos cantos de baixo (onde o braço sangrou na lente) e gotas que escorrem.
        _stainRoot = FullScreen("Stains");
        for (int i = 0; i < 5; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            AddStain(new Vector2(side * Random.Range(620f, 900f), Random.Range(-HalfHeight + 20f, -260f)), Random.Range(260f, 520f), Random.Range(0.35f, 0.6f));
        }
        _dripRoot = FullScreen("Drips");

        _dim = FullScreen("Dim").gameObject.AddComponent<Image>();
        _dim.color = new Color(0f, 0f, 0f, 0f);
        _dim.raycastTarget = false;

        _floorRoot = new GameObject("[BLOOD TRAIL]", typeof(ExcludeFromSave)).transform;

        _gruntTimer = Random.Range(2f, 4f);
        _spasmTimer = Random.Range(1.5f, 3f);
        _dimTimer = Random.Range(8f, 14f);
        _dripTimer = Random.Range(1f, 3f);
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
        if (!_active || dt <= 0f) return;

        UpdateHeartbeat(dt);
        ScreenShake.SetSustained(this, Tremor);

        // Espasmo: um tranco curto, às vezes com um gemido abafado.
        _spasmTimer -= dt;
        if (_spasmTimer <= 0f)
        {
            _spasmTimer = Random.Range(2.5f, 6f);
            ScreenShake.Add(Random.Range(0.12f, 0.22f));
        }

        if (_allowGrunts)
        {
            _gruntTimer -= dt;
            if (_gruntTimer <= 0f)
            {
                _gruntTimer = Random.Range(4.5f, 9f);
                Grunt();
            }
        }

        // A vista escurece e volta, como quem está perdendo sangue demais.
        _dimTimer -= dt;
        if (_dimTimer <= 0f)
        {
            _dimTimer = Random.Range(10f, 18f);
            _dim.DOKill();
            DOTween.Sequence().SetTarget(_dim)
                .Append(_dim.DOFade(Random.Range(0.35f, 0.55f), 0.9f).SetEase(Ease.InSine))
                .AppendInterval(Random.Range(0.2f, 0.6f))
                .Append(_dim.DOFade(0f, 1.6f).SetEase(Ease.OutSine));
            ScreenShake.Add(0.15f);
        }

        _dripTimer -= dt;
        if (_dripTimer <= 0f)
        {
            _dripTimer = Random.Range(2f, 5f);
            AddScreenDrip();
        }

        UpdateFloorTrail(dt);
    }

    // Coração acelerado: som de batimento e a vinheta apertando a cada batida.
    private void UpdateHeartbeat(float dt)
    {
        _beatTimer -= dt;
        if (_beatTimer <= 0f)
        {
            _beatTimer += 60f / BeatsPerMinute;
            _beatPulse = 1f;
            GameAudio.Play2D(Sfx.Heartbeat, 0.32f, 0.02f);
        }
        _beatPulse = Mathf.MoveTowards(_beatPulse, 0f, dt * 3.2f);

        var color = _vignette.color;
        color.a = 0.42f + 0.28f * _beatPulse * _beatPulse;
        _vignette.color = color;
    }

    private void Grunt()
    {
        GameAudio.Play2D(Sfx.PainGrunt, Random.Range(0.5f, 0.8f), 0.05f);
        ScreenShake.Add(Random.Range(0.2f, 0.32f));
        _beatPulse = 1f;
        if (Random.value < 0.6f) AddScreenDrip();
    }

    // ── Sangue na tela ───────────────────────────────────────────────────────

    private Texture2D PickSplat()
    {
        if (_splatTextures != null && _splatTextures.Length > 0 && Random.value < 0.5f)
        {
            var texture = _splatTextures[Random.Range(0, _splatTextures.Length)];
            if (texture != null) return texture;
        }
        return UiTextures.Splat(Random.Range(0, 6));
    }

    private void AddStain(Vector2 position, float size, float alpha)
    {
        var texture = PickSplat();
        var rect = (RectTransform)new GameObject("Stain", typeof(RectTransform)).transform;
        rect.SetParent(_stainRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size * texture.height / Mathf.Max(1f, texture.width));
        rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        rect.anchoredPosition = position;
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.color = new Color(0.75f, 0.75f, 0.75f, alpha);
        image.raycastTarget = false;
    }

    // Uma gota que bate na lente perto da borda e escorre devagar até sumir.
    private void AddScreenDrip()
    {
        var rect = (RectTransform)new GameObject("Drip", typeof(RectTransform)).transform;
        rect.SetParent(_dripRoot, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        float size = Random.Range(18f, 42f);
        rect.sizeDelta = new Vector2(size, size * Random.Range(1.3f, 2.2f));
        float side = Random.value < 0.5f ? -1f : 1f;
        var start = new Vector2(side * Random.Range(520f, 900f), Random.Range(-120f, HalfHeight - 60f));
        rect.anchoredPosition = start;

        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = UiTextures.Dot;
        image.color = new Color(Random.Range(0.35f, 0.55f), 0f, 0f, 0f);
        image.raycastTarget = false;

        float duration = Random.Range(5f, 9f);
        DOTween.Sequence().SetTarget(this)
            .Append(image.DOFade(0.9f, 0.08f))
            .Join(rect.DOScale(Random.Range(1.2f, 1.8f), 0.15f).From(0.4f))
            .Append(rect.DOAnchorPosY(start.y - Random.Range(180f, 420f), duration).SetEase(Ease.InSine))
            .Join(image.DOFade(0f, duration).SetEase(Ease.InQuad))
            .OnComplete(() => { if (rect != null) Destroy(rect.gameObject); });
    }

    // ── Sangue no chão ───────────────────────────────────────────────────────

    private void UpdateFloorTrail(float dt)
    {
        if (_player == null)
        {
            var controller = GameManager.Instance != null ? GameManager.Instance.GetPlayerController() : null;
            if (controller == null) return;
            _player = controller.transform;
        }

        var position = _player.position;
        if (!_hasLastDrop)
        {
            _hasLastDrop = true;
            _lastDropPosition = position;
            DropOnFloor(position);
            return;
        }

        // Andando: uma gota a cada tanto de chão. Parado: ainda pinga devagar no mesmo lugar.
        Vector3 moved = position - _lastDropPosition;
        moved.y = 0f;
        _standTimer += dt;
        if (moved.sqrMagnitude >= FloorDropEvery * FloorDropEvery || _standTimer >= 2.5f)
        {
            _lastDropPosition = position;
            DropOnFloor(position);
        }
    }

    private void DropOnFloor(Vector3 playerPosition)
    {
        _standTimer = 0f;
        // Um pouco pro lado (do braço cortado) e aleatório, pra não virar uma linha reta.
        var offset = _player.right * Random.Range(0.15f, 0.4f) + _player.forward * Random.Range(-0.3f, 0.1f);
        var origin = playerPosition + offset + Vector3.up * 0.5f;
        if (!Physics.Raycast(origin, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (hit.collider.GetComponentInParent<PlayerController>() != null) return;

        var drop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        drop.name = "BloodDrop";
        Destroy(drop.GetComponent<Collider>());
        drop.transform.SetParent(_floorRoot, true);
        drop.transform.position = hit.point + hit.normal * 0.012f;
        drop.transform.rotation = Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        drop.transform.localScale = Vector3.one * Random.Range(0.12f, 0.32f);

        var renderer = drop.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = FloorMaterial(PickSplat());
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        _floorDrops.Enqueue(drop);
        while (_floorDrops.Count > MaxFloorDrops)
        {
            var old = _floorDrops.Dequeue();
            if (old != null) Destroy(old);
        }
    }

    private Material FloorMaterial(Texture2D texture)
    {
        if (_floorMaterials.TryGetValue(texture, out var material) && material != null) return material;
        var shader = Shader.Find("Sprites/Default");
        material = new Material(shader) { mainTexture = texture, color = new Color(0.55f, 0.05f, 0.05f, 0.95f) };
        _floorMaterials[texture] = material;
        return material;
    }

    private void OnDisable()
    {
        ScreenShake.SetSustained(this, 0f);
    }

    private void OnDestroy()
    {
        ScreenShake.SetSustained(this, 0f);
        DOTween.Kill(this);
        if (_group != null) _group.DOKill();
        if (_dim != null) DOTween.Kill(_dim);
        if (_dripRoot != null)
        {
            foreach (Transform child in _dripRoot)
            {
                child.DOKill();
                var image = child.GetComponent<RawImage>();
                if (image != null) image.DOKill();
            }
        }
        if (_floorRoot != null) Destroy(_floorRoot.gameObject);
        foreach (var material in _floorMaterials.Values) if (material != null) Destroy(material);
    }
}
