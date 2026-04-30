using UnityEngine;
using UnityEngine.Events;

public class CollideAndAct : MonoBehaviour
{
    public NarrativeEvent eventToTrigger;
    [SerializeField] private bool disableAfterTrigger = false;
    private bool alreadyTriggered = false;
    [SerializeField] private UnityEvent OnTrigger;
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        print("Collided with player, triggering event");
        if (disableAfterTrigger)
        {
            if (alreadyTriggered) return;
            alreadyTriggered = true;
        }

        eventToTrigger?.Execute(() => { });
        OnTrigger?.Invoke();
    }
}
