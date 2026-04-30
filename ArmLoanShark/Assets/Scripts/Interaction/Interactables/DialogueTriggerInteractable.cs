
using UnityEngine;
// ─────────────────────────────────────────────────────────────────────────────
// DialogueTriggerInteractable — inicia um diálogo ao interagir
// ─────────────────────────────────────────────────────────────────────────────
public class DialogueTriggerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string label = "Talk";
    [SerializeField] private DialogueSO dialogue;
    [SerializeField] private bool advanceAfterDialogue = true;
    [SerializeField] private bool disableAfterUse = true;

    private bool _used = false;

    public string InteractionLabel => label;
    public bool CanInteract => !_used;

    public void Interact()
    {
        if (_used || dialogue == null) return;
        if (disableAfterUse) _used = true;

        GameDirector.Instance.SetState(GameState.Dialogue);

        DialogueManager.Instance.StartDialogue(dialogue, () =>
        {
            GameDirector.Instance.SetState(GameState.Exploring);

            if (advanceAfterDialogue)
                GameDirector.Instance.AdvanceEvent();
        });
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }
}