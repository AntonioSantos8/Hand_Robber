using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "Standalone_", menuName = "Narrative/Standalone Event")]
public class StandaloneEvent : ScriptableObject
{
    public UnityEvent OnTrigger;

    public void Trigger() => OnTrigger?.Invoke();
}
