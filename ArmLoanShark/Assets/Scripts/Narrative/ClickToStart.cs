using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class ClickToStart : MonoBehaviour
{
    [Header("Tela Preta")]
    [SerializeField] private CanvasGroup blackScreen;
    [SerializeField] private float fadeOutDuration = 1f;

    [Header("Clique")]
    [Tooltip("Se true, só responde ao primeiro clique e depois se desliga.")]
    [SerializeField] private bool triggerOnce = true;

    [Tooltip("Evento de narrativa (Generic, Dialogue, Cutscene, etc.) rodado no clique. Opcional.")]
    [SerializeField] private NarrativeEvent eventToExecute;

    [Tooltip("Roda qualquer função da cena no clique (ex: GameDirector.Instance.StartGame).")]
    [SerializeField] private UnityEvent onLeftClick;

    private bool _triggered;

    private void Awake()
    {
        if (blackScreen == null) return;
        blackScreen.alpha = 1f;
        blackScreen.blocksRaycasts = true;
        blackScreen.interactable = true;
    }

    private void OnDisable()
    {
        if (blackScreen != null) blackScreen.DOKill();
    }

    private void Update()
    {
        if (_triggered) return;
        if (!Input.GetMouseButtonDown(0)) return;

        if (triggerOnce) _triggered = true;

        onLeftClick?.Invoke();
        eventToExecute?.Execute(() => { });
    }

    public void ResetForReplay()
    {
        _triggered = false;

        if (blackScreen == null) return;
        blackScreen.DOKill();
        blackScreen.alpha = 1f;
        blackScreen.blocksRaycasts = true;
        blackScreen.interactable = true;
    }

    public void FadeOut()
    {
        if (blackScreen == null) return;

        blackScreen.DOKill();
        blackScreen.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad).OnComplete(() =>
        {
            blackScreen.blocksRaycasts = false;
            blackScreen.interactable = false;
        });
    }
}
