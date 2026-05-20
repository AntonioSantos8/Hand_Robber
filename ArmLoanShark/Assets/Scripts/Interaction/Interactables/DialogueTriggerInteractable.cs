using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// DialogueTriggerInteractable — inicia um diálogo ao interagir
// Integra com NPCCameraFocus (mesmo GameObject) para zoom no rosto do NPC.
// ─────────────────────────────────────────────────────────────────────────────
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

    // ── State ─────────────────────────────────────────────────────────────────
    private bool _used = false;

    // ── IInteractable ─────────────────────────────────────────────────────────
    public string InteractionLabel => label;
    public bool CanInteract => !_used;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Tenta resolver automaticamente se não foi atribuído no Inspector
        if (cameraFocus == null)
            cameraFocus = GetComponent<NPCCameraFocus>();
    }

    // ── Interact ──────────────────────────────────────────────────────────────
    public void Interact()
    {
        if (_used || dialogue == null) return;
        if (disableAfterUse) _used = true;

        GameDirector.Instance.SetState(GameState.Dialogue);

        if (cameraFocus != null && waitForZoomBeforeDialogue)
        {
            // Zoom in → abre diálogo → diálogo encerra → zoom out → volta ao jogo
            cameraFocus.FocusOnNPC(() =>
            {
                OpenDialogue();
            });
        }
        else if (cameraFocus != null)
        {
            // Zoom e diálogo em paralelo
            cameraFocus.FocusOnNPC();
            OpenDialogue();
        }
        else
        {
            // Sem câmera configurada: comportamento original
            OpenDialogue();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void OpenDialogue()
    {
        DialogueManager.Instance.StartDialogue(dialogue, OnDialogueComplete);
    }

    private void OnDialogueComplete()
    {
        if (cameraFocus != null)
        {
            // Zoom out → depois restaura estado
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

    // ── IInteractable stubs ───────────────────────────────────────────────────
    public void OnFocus() { }
    public void OnLoseFocus() { }
}