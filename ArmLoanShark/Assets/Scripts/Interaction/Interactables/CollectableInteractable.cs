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

    private bool _collected;
    private Vector3 _baseScale;
    public bool IsCollected => _collected;

    private void Awake() => _baseScale = transform.localScale;

    public string InteractionLabel => $"{label} {item?.DisplayName}";
    public bool CanInteract => !_collected;

    public void Interact()
    {
        if (item == null || _collected || Inventory.Instance == null) return;

        _collected = true;

        Inventory.Instance.AddItem(item);

        InteractionSystem.Instance?.ClearCurrentTarget();

        if (destroyOnCollect) gameObject.SetActive(false);

        if (advanceOnCollect)
            GameDirector.Instance.AdvanceEvent();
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
}
