using UnityEngine;

[DisallowMultipleComponent]
public class ChairInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private PcController _pc;

    public string InteractionLabel => "Sit down";
    public bool CanInteract => _pc != null && _pc.CurrentState != PcController.PcState.InSession;

    public void Interact()
    {
        if (!CanInteract) return;
        _pc.EnterSession();
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }
}
