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

    public string InteractionLabel => $"{label} {item?.DisplayName}";
    public bool CanInteract => true;

    public void Interact()
    {
        if (item == null) return;

        Inventory.Instance.AddItem(item);

        InteractionSystem.Instance?.ClearCurrentTarget();

        if (destroyOnCollect)
            Destroy(gameObject);

        if (advanceOnCollect)
            GameDirector.Instance.AdvanceEvent();
    }

    public void OnFocus()
    {
        transform.DOScale(Vector3.one * 1.05f, 0.15f).SetEase(Ease.OutBack);
    }

    public void OnLoseFocus()
    {
        transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.OutQuad);
    }
}
