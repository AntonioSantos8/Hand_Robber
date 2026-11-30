using UnityEngine;
using DG.Tweening;

// ─────────────────────────────────────────────────────────────────────────────
// CollectableInteractable — coleta um item e o adiciona ao inventário
// ─────────────────────────────────────────────────────────────────────────────
public class CollectableInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemSO item;
    [SerializeField] private string label = "Colect";
    [SerializeField] private bool destroyOnCollect = true;
    [SerializeField] private bool advanceOnCollect = true;

    public enum CollectSound { Item, Flesh, None }
    [Header("Audio")]
    [Tooltip("Som ao pegar. Flesh = som molhado (braços). Ignorado se Collect Clip estiver preenchido.")]
    [SerializeField] private CollectSound collectSound = CollectSound.Item;
    [SerializeField] private AudioClip collectClip;

    private bool _collected;
    private Vector3 _baseScale;
    public bool IsCollected => _collected;
    public ItemSO Item => item;

    private void Awake() => _baseScale = transform.localScale;

    public string InteractionLabel => $"{label} {item?.DisplayName}";
    public bool CanInteract => !_collected;

    public void Interact()
    {
        if (item == null || _collected || Inventory.Instance == null) return;

        _collected = true;
        PlayCollectSound();

        Inventory.Instance.AddItem(item);

        InteractionSystem.Instance?.ClearCurrentTarget();

        if (destroyOnCollect) gameObject.SetActive(false);

        if (advanceOnCollect)
            GameDirector.Instance.AdvanceEvent();
    }

    private void PlayCollectSound()
    {
        if (collectClip != null) { GameAudio.PlayAt(collectClip, transform.position, 1f, 1.5f, 15f); return; }
        if (collectSound == CollectSound.None) return;
        GameAudio.PlayAt(collectSound == CollectSound.Flesh ? Sfx.FleshPickup : Sfx.Pickup, transform.position, 0.9f, 1.5f, 15f);
    }

    public void OnFocus()
    {
        // Relativo à escala original: com Vector3.one, um objeto escalado encolhia ao ser focado.
        transform.DOScale(_baseScale * 1.05f, 0.15f).SetEase(Ease.OutBack);
    }

    public void OnLoseFocus()
    {
        transform.DOScale(_baseScale, 0.15f).SetEase(Ease.OutQuad);
    }

    public void RestoreCollected(bool collected)
    {
        _collected = collected;
        if (destroyOnCollect && collected) gameObject.SetActive(false);
    }

    /// <summary>Volta pro mundo como se nunca tivesse sido pego (ex.: braços perdidos ao morrer).</summary>
    public void ResetCollectable()
    {
        _collected = false;
        gameObject.SetActive(true); // antes da escala: se nunca esteve ativo, é aqui que o Awake guarda ela
        transform.DOKill();
        transform.localScale = _baseScale;
    }
}
