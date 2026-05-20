using System;
using UnityEngine;
using DG.Tweening;
using Unity.Cinemachine;

#if UNITY_CINEMACHINE
using Cinemachine;
#endif

/// <summary>
/// Responsável exclusivamente pelo efeito de zoom/câmera no rosto do NPC
/// durante um diálogo — estilo Fears to Fathom.
///
/// DUAS ESTRATÉGIAS (escolha no Inspector):
///   • Cinemachine  → usa uma CinemachineVirtualCamera dedicada ao NPC.
///   • DOTween Only → anima diretamente a Main Camera (sem Cinemachine).
///
/// Este script NÃO conhece DialogueManager: ele expõe
///   FocusOnNPC() / ReleaseFocus()
/// para ser chamado por quem inicia o diálogo (DialogueEvent, Interactable…).
/// </summary>
public class NPCCameraFocus : MonoBehaviour
{
    // ── Estratégia ────────────────────────────────────────────────────────────
    public enum FocusStrategy { DOTweenOnly, Cinemachine }

    [Header("Strategy")]
    [SerializeField] private FocusStrategy strategy = FocusStrategy.DOTweenOnly;

    // ── DOTween Only ──────────────────────────────────────────────────────────
    [Header("DOTween — Camera Target")]
    [Tooltip("Ponto de destino da câmera (ex: transform na altura do rosto do NPC)")]
    [SerializeField] private Transform faceTarget;

    [Tooltip("Distância da câmera ao rosto do NPC durante o foco")]
    [SerializeField] private float focusDistance = 1.2f;

    [Tooltip("Offset vertical para enquadrar melhor o rosto")]
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.1f, 0f);

    [Header("DOTween — Timing")]
    [SerializeField] private float focusInDuration = 0.6f;
    [SerializeField] private float focusOutDuration = 0.5f;
    [SerializeField] private Ease focusInEase = Ease.OutCubic;
    [SerializeField] private Ease focusOutEase = Ease.InOutQuad;

    [Header("DOTween — FOV")]
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float focusFOV = 40f;

    // ── Cinemachine ───────────────────────────────────────────────────────────
#if UNITY_CINEMACHINE
    [Header("Cinemachine")]
    [Tooltip("Virtual Camera de gameplay (câmera padrão)")]
    [SerializeField] private CinemachineVirtualCamera gameplayCam;

    [Tooltip("Virtual Camera dedicada ao rosto do NPC")]
    [SerializeField] private CinemachineVirtualCamera npcFaceCam;

    [Tooltip("Prioridade da npcFaceCam quando ativa")]
    [SerializeField] private int focusPriority = 20;

    [Tooltip("Prioridade padrão da gameplayCam")]
    [SerializeField] private int gameplayPriority = 10;
#endif

    // ── State ─────────────────────────────────────────────────────────────────
    [SerializeField] private CinemachineCamera _mainCam;
    private Vector3 _originalCamPos;
    private Quaternion _originalCamRot;
    private float _originalFOV;
    private bool _isFocused;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        // fallback: usa o próprio transform como faceTarget
        if (faceTarget == null) faceTarget = transform;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Chame ao INICIAR o diálogo com este NPC.</summary>
    public void FocusOnNPC(Action onComplete = null)
    {
        Debug.Log($"[NPCCameraFocus] FocusOnNPC chamado | cam={_mainCam} | faceTarget={faceTarget} | isFocused={_isFocused}");
        if (_isFocused) return;
        _isFocused = true;

        switch (strategy)
        {
            case FocusStrategy.DOTweenOnly:
                DoTweenFocusIn(onComplete);
                break;
            case FocusStrategy.Cinemachine:
                CinemachineFocusIn(onComplete);
                break;
        }
    }

    /// <summary>Chame ao ENCERRAR o diálogo.</summary>
    public void ReleaseFocus(Action onComplete = null)
    {
        if (!_isFocused) return;
        _isFocused = false;

        switch (strategy)
        {
            case FocusStrategy.DOTweenOnly:
                DoTweenFocusOut(onComplete);
                break;
            case FocusStrategy.Cinemachine:
                CinemachineFocusOut(onComplete);
                break;
        }
    }

    // ── DOTween implementation ────────────────────────────────────────────────

    private void DoTweenFocusIn(Action onComplete)
    {
        if (_mainCam == null) { onComplete?.Invoke(); return; }
        _originalCamPos = _mainCam.transform.position;
        _originalCamRot = _mainCam.transform.rotation;
        _originalFOV = _mainCam.Lens.FieldOfView;

        Vector3 targetPos = CalculateFocusPosition();
        Quaternion targetRot = Quaternion.LookRotation(
            (faceTarget.position + focusOffset) - targetPos);

        _mainCam.transform.DOKill();
        DOTween.Kill(_mainCam);

        Sequence seq = DOTween.Sequence();
        seq.Append(_mainCam.transform.DOMove(targetPos, focusInDuration).SetEase(focusInEase));
        seq.Join(_mainCam.transform.DORotateQuaternion(targetRot, focusInDuration).SetEase(focusInEase));
        seq.Join(DOTween.To(() => _mainCam.Lens.FieldOfView,
                            v => _mainCam.Lens.FieldOfView = v,
                            focusFOV, focusInDuration).SetEase(focusInEase));
        seq.SetUpdate(true);
        seq.OnComplete(() => onComplete?.Invoke());
    }

    private void DoTweenFocusOut(Action onComplete)
    {
        if (_mainCam == null) { onComplete?.Invoke(); return; }

        _mainCam.transform.DOKill();
        DOTween.Kill(_mainCam);

        Sequence seq = DOTween.Sequence();
        seq.Append(_mainCam.transform.DOMove(_originalCamPos, focusOutDuration).SetEase(focusOutEase));
        seq.Join(_mainCam.transform.DORotateQuaternion(_originalCamRot, focusOutDuration).SetEase(focusOutEase));
        seq.Join(DOTween.To(() => _mainCam.Lens.FieldOfView,
                            v => _mainCam.Lens.FieldOfView = v,
                            _originalFOV, focusOutDuration).SetEase(focusOutEase));
        seq.SetUpdate(true);
        seq.OnComplete(() => onComplete?.Invoke());
    }

    private Vector3 CalculateFocusPosition()
    {
        Vector3 facePos = faceTarget.position + focusOffset;
        Vector3 dir = (_mainCam.transform.position - facePos).normalized;

        if (dir == Vector3.zero) dir = -faceTarget.forward;

        return facePos + dir * focusDistance;
    }

    // ── Cinemachine implementation ────────────────────────────────────────────

#if UNITY_CINEMACHINE
    private void CinemachineFocusIn(Action onComplete)
    {
        if (npcFaceCam == null)
        {
            Debug.LogWarning("[NPCCameraFocus] npcFaceCam não atribuída. Usando DOTween como fallback.");
            DoTweenFocusIn(onComplete);
            return;
        }

        npcFaceCam.Priority  = focusPriority;
        if (gameplayCam != null) gameplayCam.Priority = gameplayPriority - 5;

        // Cinemachine já faz o blend suave — apenas aguarda a duração do blend
        float blendTime = GetCinemachineBlendTime();
        DOVirtual.DelayedCall(blendTime, () => onComplete?.Invoke()).SetUpdate(true);
    }

    private void CinemachineFocusOut(Action onComplete)
    {
        if (gameplayCam != null) gameplayCam.Priority = focusPriority + 1; // assume controle
        if (npcFaceCam  != null) npcFaceCam.Priority  = gameplayPriority - 10;

        float blendTime = GetCinemachineBlendTime();
        DOVirtual.DelayedCall(blendTime, () =>
        {
            if (gameplayCam != null) gameplayCam.Priority = gameplayPriority;
            onComplete?.Invoke();
        }).SetUpdate(true);
    }

    private float GetCinemachineBlendTime()
    {
        var brain = CinemachineBrain.SoloCamera as CinemachineBrain
                    ?? FindObjectOfType<CinemachineBrain>();
        if (brain == null) return 0.5f;
        return brain.m_DefaultBlend.BlendTime > 0f ? brain.m_DefaultBlend.BlendTime : 0.5f;
    }
#else
    // Stubs quando Cinemachine não está no projeto
    private void CinemachineFocusIn(Action onComplete) => DoTweenFocusIn(onComplete);
    private void CinemachineFocusOut(Action onComplete) => DoTweenFocusOut(onComplete);
#endif
}