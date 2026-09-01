using System;
using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "Event_Dialogue", menuName = "Narrative/Events/Dialogue")]
public class DialogueEvent : NarrativeEvent
{
    public DialogueSO Dialogue;
    [SerializeField] private UnityEvent OnTrigger;
    public UnityEvent OnDialogueEnd;
    public override void Execute(Action onComplete)
    {
        if (Dialogue == null) { Fail(onComplete, "campo Dialogue está vazio."); return; }
        OnTrigger?.Invoke();
        GameDirector.Instance.SetState(GameState.Dialogue);

        DialogueManager.Instance.StartDialogue(Dialogue, () =>
        {
            GameDirector.Instance.SetState(GameState.Exploring);
            OnDialogueEnd?.Invoke();
            Finish(onComplete);
        });
    }
}
