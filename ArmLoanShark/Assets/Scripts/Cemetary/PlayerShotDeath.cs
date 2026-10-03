using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Morte do jogador por tiro: o atirador levanta o braço com uma pistola e aponta pra cabeça do
/// jogador, dispara (estampido, clarão) e o jogador cai pra trás.
///
/// Não há animação de tiro no projeto, então a mira é feita por código: depois do Animator, o braço
/// direito (rig Mixamo) é girado pra apontar pro jogador. Só o braço é mexido; a cabeça continua
/// com o NpcLook, que fica olhando pro jogador enquanto ele cai.
/// </summary>
public class PlayerShotDeath : MonoBehaviour
{
    private const float AimTime = 0.6f;
    private const float HoldBeforeShot = 0.35f;
    private const float FallDelay = 0.08f;
    private const float FallTime = 0.55f;
    private const float FallAngle = 78f;
    private const float AfterFall = 0.9f;

    private Transform _shooter;
    private Transform _upperArm, _foreArm, _hand;
    private Transform _gun, _muzzle;
    private Transform _player;
    private Transform _eyes;
    private AudioClip _gunshot;
    private Action _onFinished;
    private float _aimWeight;

    /// <param name="shooter">Raiz do NPC que atira (precisa do rig mixamorig).</param>
    /// <param name="gunshot">Som do tiro. Se vazio, usa um estampido gerado por código.</param>
    public static void Play(Transform shooter, AudioClip gunshot, Action onFinished)
    {
        var go = new GameObject("[PLAYER SHOT]");
        go.SetActive(false);
        var death = go.AddComponent<PlayerShotDeath>();
        death._shooter = shooter;
        death._gunshot = gunshot;
        death._onFinished = onFinished;
        go.SetActive(true);
    }

    private void Awake()
    {
        GameDirector.Instance?.SetState(GameState.GameOver);

        var player = GameManager.Instance != null ? GameManager.Instance.GetPlayerController() : null;
        _player = player != null ? player.transform : null;
        _eyes = Camera.main != null ? Camera.main.transform : _player;

        if (_shooter != null)
        {
            _upperArm = FindDeep(_shooter, "mixamorig:RightArm");
            _foreArm = FindDeep(_shooter, "mixamorig:RightForeArm");
            _hand = FindDeep(_shooter, "mixamorig:RightHand");
        }
        if (_hand != null) BuildGun();

        StartCoroutine(Run());
    }

    private void OnDestroy()
    {
        if (_gun != null) Destroy(_gun.gameObject);
    }

    private IEnumerator Run()
    {
        // Levanta o braço e mira.
        yield return DOTween.To(() => _aimWeight, w => _aimWeight = w, 1f, AimTime)
            .SetEase(Ease.OutCubic).WaitForCompletion();
        yield return new WaitForSeconds(HoldBeforeShot);

        Fire();
        yield return new WaitForSeconds(FallDelay);
        yield return Fall();
        yield return new WaitForSeconds(AfterFall);

        _onFinished?.Invoke();
    }

    // Roda depois do Animator: o braço termina apontando pros olhos do jogador.
    private void LateUpdate()
    {
        if (_hand == null || _eyes == null) return;

        Vector3 target = _eyes.position;
        if (_aimWeight > 0f)
        {
            AimBone(_upperArm, _foreArm, target);
            AimBone(_foreArm, _hand, target);
        }

        Vector3 direction = (target - _hand.position).normalized;
        _gun.SetPositionAndRotation(_hand.position + direction * 0.07f, Quaternion.LookRotation(direction, Vector3.up));
        _gun.gameObject.SetActive(_aimWeight > 0.05f);
    }

    private void AimBone(Transform bone, Transform child, Vector3 target)
    {
        if (bone == null || child == null) return;
        Vector3 current = child.position - bone.position;
        Vector3 desired = target - bone.position;
        Quaternion delta = Quaternion.FromToRotation(current, desired);
        bone.rotation = Quaternion.Slerp(Quaternion.identity, delta, _aimWeight) * bone.rotation;
    }

    private void Fire()
    {
        Vector3 muzzle = _muzzle != null ? _muzzle.position
            : (_shooter != null ? _shooter.position + Vector3.up * 1.2f : _eyes.position);

        // Estampido.
        var audioObject = new GameObject("Gunshot");
        audioObject.transform.position = muzzle;
        var source = audioObject.AddComponent<AudioSource>();
        source.spatialBlend = 0.5f;
        source.PlayOneShot(_gunshot != null ? _gunshot : CreateGunshotClip());
        Destroy(audioObject, 3f);

        // Clarão no cano, iluminando a sala por um instante.
        var lightObject = new GameObject("MuzzleFlash");
        lightObject.transform.position = muzzle;
        var flash = lightObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(1f, 0.8f, 0.45f);
        flash.range = 8f;
        flash.intensity = 12f;
        DOTween.To(() => flash.intensity, v => flash.intensity = v, 0f, 0.09f).OnComplete(() => Destroy(lightObject));

        // A tela estoura de branco/vermelho por um instante.
        FlashScreen();
    }

    private IEnumerator Fall()
    {
        if (_player == null) yield break;

        var controller = _player.GetComponent<CharacterController>();
        Vector3 pivot = _player.position;
        if (controller != null)
        {
            pivot = _player.TransformPoint(controller.center) - Vector3.up * controller.height * 0.5f;
            controller.enabled = false;
        }

        // Cai pra trás girando em volta dos pés, acelerando, e quica de leve no chão.
        Vector3 forward = Vector3.ProjectOnPlane(_eyes.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f) forward = _player.forward;
        Vector3 axis = Vector3.Cross(Vector3.up, forward);

        float applied = 0f;
        void RotateTo(float angle)
        {
            _player.RotateAround(pivot, axis, -(angle - applied));
            applied = angle;
        }

        float time = 0f;
        while (time < FallTime)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / FallTime);
            RotateTo(FallAngle * t * t);
            yield return null;
        }

        yield return DOTween.To(() => applied, RotateTo, FallAngle - 6f, 0.12f).SetEase(Ease.OutQuad).WaitForCompletion();
        yield return DOTween.To(() => applied, RotateTo, FallAngle, 0.18f).SetEase(Ease.InQuad).WaitForCompletion();
    }

    private void FlashScreen()
    {
        var canvasObject = new GameObject("ShotFlash");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var imageObject = new GameObject("Flash", typeof(RectTransform));
        imageObject.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)imageObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = new Color(1f, 0.92f, 0.85f, 0.85f);
        DOTween.Sequence()
            .Append(image.DOColor(new Color(0.6f, 0f, 0f, 0.55f), 0.07f))
            .Append(image.DOFade(0f, 0.45f))
            .OnComplete(() => Destroy(canvasObject));
    }

    // Pistola simples de blocos (combina com o visual PSX). Fica na mão, apontando pro jogador.
    private void BuildGun()
    {
        _gun = new GameObject("Pistol").transform;
        var dark = new Color(0.06f, 0.06f, 0.07f);
        MakeBlock("Slide", new Vector3(0f, 0.02f, 0.05f), new Vector3(0.032f, 0.035f, 0.19f), Quaternion.identity, dark);
        MakeBlock("Grip", new Vector3(0f, -0.035f, -0.025f), new Vector3(0.03f, 0.1f, 0.045f), Quaternion.Euler(15f, 0f, 0f), dark);
        MakeBlock("Trigger", new Vector3(0f, -0.012f, 0.015f), new Vector3(0.012f, 0.025f, 0.03f), Quaternion.identity, dark);

        _muzzle = new GameObject("Muzzle").transform;
        _muzzle.SetParent(_gun, false);
        _muzzle.localPosition = new Vector3(0f, 0.02f, 0.16f);
        _gun.gameObject.SetActive(false);
    }

    private void MakeBlock(string name, Vector3 position, Vector3 size, Quaternion rotation, Color color)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        Destroy(block.GetComponent<Collider>());
        block.transform.SetParent(_gun, false);
        block.transform.localPosition = position;
        block.transform.localRotation = rotation;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().material.color = color;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    // Estampido sintético: estalo de ruído + soco grave + cauda, caso não haja um som de tiro.
    private static AudioClip CreateGunshotClip()
    {
        const int rate = 44100;
        int length = (int)(rate * 1.4f);
        var data = new float[length];
        var random = new System.Random(7);
        float low = 0f, tail = 0f, peak = 0f;

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.18f;
            tail += (noise - tail) * 0.04f;

            float crack = noise * Mathf.Exp(-t * 60f);
            float body = low * Mathf.Exp(-t * 14f) * 2.2f;
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 40f, Mathf.Clamp01(t * 6f)) * t) * Mathf.Exp(-t * 10f);
            float echo = tail * Mathf.Exp(-t * 3.2f) * 1.6f;
            float attack = Mathf.Clamp01(t / 0.0015f);

            data[i] = (crack + body + thump + echo) * attack;
            peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        }

        float gain = peak > 0f ? 0.95f / peak : 1f;
        for (int i = 0; i < length; i++) data[i] *= gain;

        var clip = AudioClip.Create("Gunshot", length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
