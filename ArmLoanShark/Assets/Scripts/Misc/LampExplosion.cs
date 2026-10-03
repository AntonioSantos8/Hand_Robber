using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Lâmpada que estoura: pisca zunindo, estala com um clarão, solta faíscas, cacos de vidro e um pouco
/// de fumaça, e apaga de vez (com umas faíscas morrendo depois). Chame Explode() por um UnityEvent.
/// As partículas são montadas por código, só precisam de um material de partícula.
/// </summary>
public class LampExplosion : MonoBehaviour
{
    [Header("Lâmpada")]
    [SerializeField] private Light lampLight;
    [Tooltip("Partes que brilham (o bulbo). Somem quando a lâmpada estoura.")]
    [SerializeField] private Renderer[] bulbRenderers;
    [Tooltip("Animator antigo da luz, desligado pra não brigar com este script.")]
    [SerializeField] private Animator lightAnimator;

    [Header("Tempo")]
    [SerializeField] private float flickerTime = 0.85f;

    [Header("Som")]
    [Tooltip("Estouro do vidro.")]
    [SerializeField] private AudioClip breakClip;
    [Tooltip("Som de energia caindo, logo depois do estouro (opcional).")]
    [SerializeField] private AudioSource powerDownSource;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    [Header("Partículas")]
    [SerializeField] private Material particleMaterial;

    private ParticleSystem _sparks, _glass, _smoke, _flash;
    private AudioSource _audio;
    private bool _exploded;

    private Vector3 Origin => bulbRenderers != null && bulbRenderers.Length > 0 && bulbRenderers[0] != null
        ? bulbRenderers[0].bounds.center
        : (lampLight != null ? lampLight.transform.position : transform.position);

    private void Awake()
    {
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f;
        _audio.minDistance = 3f;
        _audio.maxDistance = 40f;
        _audio.rolloffMode = AudioRolloffMode.Linear;

        _sparks = BuildSparks();
        _glass = BuildGlass();
        _smoke = BuildSmoke();
        _flash = BuildFlash();
    }

    public void Explode()
    {
        // Já estourou (inclusive num save carregado): não repete.
        if (_exploded || (lampLight != null && !lampLight.gameObject.activeInHierarchy)) return;
        _exploded = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        if (lightAnimator != null) lightAnimator.enabled = false;
        float baseIntensity = lampLight != null ? Mathf.Max(lampLight.intensity, 0.3f) : 1f;

        // 1. Pisca, falhando, com o zumbido elétrico.
        _audio.clip = ProceduralSounds.ElectricBuzz();
        _audio.loop = true;
        _audio.volume = volume * 0.6f;
        _audio.Play();

        float time = 0f;
        while (time < flickerTime)
        {
            bool on = Random.value > 0.45f;
            SetLight(on ? baseIntensity * Random.Range(0.7f, 1.8f) : baseIntensity * 0.05f);
            SetBulbVisible(on);
            _audio.volume = volume * (on ? 0.6f : 0.15f);

            float wait = Random.Range(0.025f, 0.11f) * Mathf.Lerp(1.4f, 0.6f, time / flickerTime);
            time += wait;
            yield return new WaitForSeconds(wait);
        }

        // 2. Estouro: clarão, vidro, faíscas.
        _audio.Stop();
        _audio.loop = false;
        if (breakClip != null) _audio.PlayOneShot(breakClip, volume);
        else _audio.PlayOneShot(ProceduralSounds.ElectricBuzz(), volume);

        SetBulbVisible(true);
        if (lampLight != null) lampLight.color = new Color(1f, 0.92f, 0.78f);
        SetLight(baseIntensity * 70f);
        Burst();
        FlashLight();
        ScreenFlash();

        // Segura o clarão um instante antes de apagar, senão o olho nem percebe.
        yield return new WaitForSeconds(0.1f);
        SetBulbVisible(false);

        if (lampLight != null)
            DOTween.To(() => lampLight.intensity, v => lampLight.intensity = v, 0f, 0.5f).SetEase(Ease.OutCubic).SetTarget(this);

        if (powerDownSource != null) powerDownSource.PlayDelayed(0.15f);

        // 3. Faíscas morrendo depois.
        yield return new WaitForSeconds(0.55f);
        DyingSpark(baseIntensity, 14);
        yield return new WaitForSeconds(0.7f);
        DyingSpark(baseIntensity, 6);

        // Desliga de vez (objetos desligados ficam gravados no save).
        yield return new WaitForSeconds(0.2f);
        if (lampLight != null) lampLight.gameObject.SetActive(false);
        if (bulbRenderers != null)
            foreach (var renderer in bulbRenderers) if (renderer != null) renderer.gameObject.SetActive(false);
    }

    private void Burst()
    {
        Vector3 origin = Origin;
        foreach (var system in new[] { _sparks, _glass, _smoke, _flash })
        {
            system.transform.position = origin;
            system.Play();
        }
    }

    // Luz extra quente no bulbo, forte e curta, que ilumina o corredor no estouro.
    private void FlashLight()
    {
        var go = new GameObject("FlashLight");
        go.transform.position = Origin;
        var flash = go.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.85f, 0.6f);
        flash.range = 24f;
        flash.intensity = 65f;
        flash.shadows = LightShadows.None;
        DOTween.To(() => flash.intensity, v => flash.intensity = v, 0f, 0.65f).SetEase(Ease.OutCubic).SetDelay(0.1f)
            .SetTarget(this).OnComplete(() => Destroy(go));
    }

    // Clarão na tela, mais forte quanto mais perto o jogador estiver.
    private void ScreenFlash()
    {
        var camera = Camera.main;
        if (camera == null) return;
        float strength = Mathf.Clamp01(1f - Vector3.Distance(camera.transform.position, Origin) / 26f) * 0.85f;
        if (strength <= 0.02f) return;

        var canvasObject = new GameObject("LampFlash", typeof(ExcludeFromSave));
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        var imageObject = new GameObject("Flash", typeof(RectTransform));
        imageObject.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var image = imageObject.AddComponent<UnityEngine.UI.Image>();
        image.raycastTarget = false;
        image.color = new Color(1f, 0.93f, 0.8f, strength);
        image.DOFade(0f, 0.7f).SetEase(Ease.OutQuad).SetDelay(0.08f).SetTarget(this).OnComplete(() => Destroy(canvasObject));
    }

    private void DyingSpark(float baseIntensity, int count)
    {
        _sparks.transform.position = Origin;
        _sparks.Emit(count);
        _audio.PlayOneShot(ProceduralSounds.ElectricBuzz(), volume * 0.25f);
        if (lampLight == null) return;
        lampLight.intensity = baseIntensity * 2.5f;
        DOTween.To(() => lampLight.intensity, v => lampLight.intensity = v, 0f, 0.08f).SetTarget(this);
    }

    private void SetLight(float intensity)
    {
        if (lampLight != null) lampLight.intensity = intensity;
    }

    private void SetBulbVisible(bool visible)
    {
        if (bulbRenderers == null) return;
        foreach (var renderer in bulbRenderers) if (renderer != null) renderer.enabled = visible;
    }

    private void OnDestroy() => DOTween.Kill(this);

    // ── Partículas ───────────────────────────────────────────────────────────

    private ParticleSystem NewSystem(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return system;
    }

    private static void Burst(ParticleSystem system, int count)
    {
        var emission = system.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
    }

    private static void Collide(ParticleSystem system, float bounce, float dampen)
    {
        var collision = system.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.Low;
        collision.bounce = bounce;
        collision.dampen = dampen;
        collision.lifetimeLoss = 0.15f;
    }

    // Faíscas: pontinhos quentes esticados pela velocidade, que caem e quicam.
    private ParticleSystem BuildSparks()
    {
        var system = NewSystem("Sparks");
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.75f), new Color(1f, 0.6f, 0.2f));
        main.gravityModifier = 1.3f;
        main.maxParticles = 300;
        Burst(system, 85);

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.04f;

        var color = system.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.4f), new GradientColorKey(new Color(0.6f, 0.08f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        Collide(system, 0.45f, 0.3f);

        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = 0.05f;
        renderer.lengthScale = 2f;
        return system;
    }

    // Cacos de vidro: pedacinhos claros que caem girando e ficam um tempo no chão.
    private ParticleSystem BuildGlass()
    {
        var system = NewSystem("Glass");
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.9f, 0.95f, 0.9f), new Color(0.6f, 0.65f, 0.7f, 0.7f));
        main.gravityModifier = 1.6f;
        main.maxParticles = 80;
        Burst(system, 32);

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

        var color = system.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        Collide(system, 0.15f, 0.6f);
        return system;
    }

    // Fumacinha cinza que sobe devagar e some.
    private ParticleSystem BuildSmoke()
    {
        var system = NewSystem("Smoke");
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.35f, 0.35f, 0.35f, 0.35f);
        main.gravityModifier = -0.04f;
        main.maxParticles = 30;
        Burst(system, 9);

        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.1f;

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

        var color = system.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        return system;
    }

    // Clarão: um brilho grande e rápido no próprio bulbo na hora do estouro.
    private ParticleSystem BuildFlash()
    {
        var system = NewSystem("Flash");
        var main = system.main;
        main.startLifetime = 0.45f;
        main.startSpeed = 0f;
        main.startSize = 4f;
        main.startColor = new Color(1f, 0.9f, 0.7f, 0.9f);
        main.maxParticles = 2;
        Burst(system, 1);

        var shape = system.shape;
        shape.enabled = false;

        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));

        var color = system.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.3f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        return system;
    }
}
