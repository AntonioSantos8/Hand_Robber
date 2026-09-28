using UnityEngine;
using DG.Tweening;

public class TextBlinker : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float minAlpha = 0.15f;
    [SerializeField] private float blinkDuration = 0.6f;
    [SerializeField] private float stopFadeDuration = 0.25f;
    [SerializeField] private bool autoStart = true;

    private Tween _blinkTween;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        _blinkTween?.Kill();
        _blinkTween = null;
        if (canvasGroup != null) canvasGroup.DOKill();
    }

    private void Start()
    {
        if (autoStart) StartBlinking();
    }

    public void StartBlinking()
    {
        if (canvasGroup == null) return;

        canvasGroup.DOKill();
        canvasGroup.alpha = 1f;
        _blinkTween = canvasGroup.DOFade(minAlpha, blinkDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    public void StopBlinking()
    {
        if (canvasGroup == null) return;

        canvasGroup.DOKill();
        _blinkTween = canvasGroup.DOFade(1f, stopFadeDuration).SetEase(Ease.OutQuad);
    }
}
