using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// PuzzleInteractable — requer um item do inventário para funcionar
// ─────────────────────────────────────────────────────────────────────────────
public class PuzzleInteractable : MonoBehaviour, IInteractable
{
    [Header("Puzzle")]
    [SerializeField] private string label = "Use";
    [SerializeField] private string requiredItemId;
    [SerializeField] private bool consumeItem = true;

    [Header("On Solve")]
    [SerializeField] private DialogueSO solveDialogue;
    [SerializeField] private bool advanceOnSolve = true;
    [SerializeField] private GameObject activateOnSolve;
    [SerializeField] private GameObject deactivateOnSolve;

    private bool _solved = false;
    public bool IsSolved => _solved;

    public string InteractionLabel
    {
        get
        {
            if (_solved) return "Já usado";
            return Inventory.Instance.HasItem(requiredItemId) ? label : "[Precisa de item]";
        }
    }
    public bool CanInteract => !_solved;

    public void Interact()
    {
        if (_solved) return;

        if (!Inventory.Instance.HasItem(requiredItemId))
        {
            Debug.Log($"[Puzzle] Precisa do item: {requiredItemId}");
            return;
        }

        _solved = true;
        if (consumeItem) Inventory.Instance.RemoveItemById(requiredItemId);

        if (activateOnSolve != null) activateOnSolve.SetActive(true);
        if (deactivateOnSolve != null) deactivateOnSolve.SetActive(false);

        if (solveDialogue != null)
            DialogueManager.Instance.StartDialogue(solveDialogue, OnSolveComplete);
        else
            OnSolveComplete();
    }

    private void OnSolveComplete()
    {
        if (advanceOnSolve) GameDirector.Instance.AdvanceEvent();
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }

    public void RestoreSolved(bool solved)
    {
        _solved = solved;
        if (!solved) return;
        if (activateOnSolve != null) activateOnSolve.SetActive(true);
        if (deactivateOnSolve != null) deactivateOnSolve.SetActive(false);
    }
}
