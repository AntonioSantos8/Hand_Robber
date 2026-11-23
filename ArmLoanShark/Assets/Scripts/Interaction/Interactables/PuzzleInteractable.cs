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

    [Header("Audio")]
    [Tooltip("Som ao usar o item. Vazio = batida gerada por código (FleshThud se Fleshy).")]
    [SerializeField] private AudioClip solveClip;
    [SerializeField] private bool fleshy;

    private bool _solved = false;
    public bool IsSolved => _solved;

    public string InteractionLabel
    {
        get
        {
            if (_solved) return "Already used";
            return Inventory.Instance.HasItem(requiredItemId) ? label : "[Item needed]";
        }
    }
    public bool CanInteract => !_solved;

    public void Interact()
    {
        if (_solved) return;

        if (!Inventory.Instance.HasItem(requiredItemId))
        {
            Debug.Log($"[Puzzle] Precisa do item: {requiredItemId}");
            GameAudio.Play2D(Sfx.Denied, 0.5f);
            return;
        }

        _solved = true;
        if (solveClip != null) GameAudio.PlayAt(solveClip, transform.position, 1f, 1.5f, 15f);
        else GameAudio.PlayAt(fleshy ? Sfx.FleshThud : Sfx.ItemUse, transform.position, 0.9f, 1.5f, 15f);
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
