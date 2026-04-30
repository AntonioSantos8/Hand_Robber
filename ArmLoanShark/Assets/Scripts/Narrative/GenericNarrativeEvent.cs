using System;
using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "Event_Generic", menuName = "Narrative/Events/Generic (UnityEvent)")]
public class GenericNarrativeEvent : NarrativeEvent
{
    public UnityEvent OnExecute;

    public override void Execute(Action onComplete)
    {
        OnExecute?.Invoke();
        Finish(onComplete);
    }
}
