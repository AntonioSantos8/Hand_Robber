using UnityEngine;

public class DialogueTriggerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string label = "Talk";
    [SerializeField] private DialogueSO dialogue;
    [SerializeField] private bool advanceAfterDialogue = true;
    [SerializeField] private bool disableAfterUse = true;

    [Header("Camera Focus (opcional)")]
    [Tooltip("Se não atribuído, tenta buscar no mesmo GameObject automaticamente")]
    [SerializeField] private NPCCameraFocus cameraFocus;

    [Tooltip("Se verdadeiro, aguarda o zoom terminar antes de abrir o diálogo")]
    [SerializeField] private bool waitForZoomBeforeDialogue = true;

    private bool _used = false;
    public bool IsUsed => _used;
    public void RestoreUsed(bool used) => _used = disableAfterUse && used;

    public string InteractionLabel => label;
    public bool CanInteract => !_used;

    private void Awake()
    {
        if (cameraFocus == null)
            cameraFocus = GetComponent<NPCCameraFocus>();
    }

    public void Interact()
    {
        if (_used || dialogue == null) return;
        if (disableAfterUse) _used = true;

        GameDirector.Instance.SetState(GameState.Dialogue);

        if (cameraFocus != null && waitForZoomBeforeDialogue)
        {
            cameraFocus.FocusOnNPC(() =>
            {
                OpenDialogue();
            });
        }
        else if (cameraFocus != null)
        {
            cameraFocus.FocusOnNPC();
            OpenDialogue();
        }
        else
        {
            OpenDialogue();
        }
    }

    private void OpenDialogue()
    {
        DialogueManager.Instance.StartDialogue(dialogue, OnDialogueComplete);
    }

    private void OnDialogueComplete()
    {
        if (cameraFocus != null)
        {
            cameraFocus.ReleaseFocus(() => RestoreGameState());
        }
        else
        {
            RestoreGameState();
        }
    }

    private void RestoreGameState()
    {
        GameDirector.Instance.SetState(GameState.Exploring);

        if (advanceAfterDialogue)
            GameDirector.Instance.AdvanceEvent();
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }
}
