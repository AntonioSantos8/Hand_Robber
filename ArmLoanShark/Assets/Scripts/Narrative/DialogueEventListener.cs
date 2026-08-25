using UnityEngine;
using UnityEngine.Events;

public class DialogueEventListener : MonoBehaviour
{
    [SerializeField] private DialogueEvent dialogueEvent;
    [SerializeField] private UnityEvent response;

    private void OnEnable()
    {
        if (dialogueEvent != null)
            dialogueEvent.OnDialogueEnd.AddListener(response.Invoke);
    }

    private void OnDisable()
    {
        if (dialogueEvent != null)
            dialogueEvent.OnDialogueEnd.RemoveListener(response.Invoke);
    }
}
