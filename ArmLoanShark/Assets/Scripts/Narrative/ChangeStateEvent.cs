using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_ChangeState", menuName = "Narrative/Events/Change State")]
public class ChangeStateEvent : NarrativeEvent
{
    public GameState TargetState = GameState.Exploring;

    public override void Execute(Action onComplete)
    {
        GameDirector.Instance.SetState(TargetState);
        Finish(onComplete);
    }
}
