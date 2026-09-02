using UnityEngine;

public class StandaloneEventTrigger : MonoBehaviour
{
    [SerializeField] private StandaloneEvent eventToTrigger;
    [SerializeField] private bool disableAfterTrigger = true;

    private bool _alreadyTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (disableAfterTrigger)
        {
            if (_alreadyTriggered) return;
            _alreadyTriggered = true;
        }

        eventToTrigger?.Trigger();
    }
}
