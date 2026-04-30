using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class SimpleInteraction : MonoBehaviour, IInteractable
{
    [SerializeField] private string label = "Interact";
    [SerializeField] private bool advanceEvent = false;
    [SerializeField] private UnityEvent onInteract;
    [SerializeField] private bool waitToAdvance = false;
    [SerializeField] private float advanceDelay = 1f;
    public string InteractionLabel => label;
    public bool CanInteract => true;


    public void Interact()
    {
        onInteract?.Invoke();
        if (advanceEvent)
        {
            if (waitToAdvance)
                StartCoroutine(WaitAndAdvance(advanceDelay));
            else
                GameDirector.Instance.AdvanceEvent();
        }
    }

    private IEnumerator WaitAndAdvance(float time)
    {
        yield return new WaitForSeconds(time);
        GameDirector.Instance.AdvanceEvent();
    }
    public void OnFocus() { }
    public void OnLoseFocus() { }
}
