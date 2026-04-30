using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_Dialogue", menuName = "Narrative/Events/Dialogue")]
public class DialogueEvent : NarrativeEvent
{
    public DialogueSO Dialogue;

    public override void Execute(Action onComplete)
    {
        if (Dialogue == null) { Finish(onComplete); return; }

        GameDirector.Instance.SetState(GameState.Dialogue);

        DialogueManager.Instance.StartDialogue(Dialogue, () =>
        {
            GameDirector.Instance.SetState(GameState.Exploring);
            Finish(onComplete);
        });
    }
}
