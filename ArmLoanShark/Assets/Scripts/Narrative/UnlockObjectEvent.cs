using System;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_Unlock", menuName = "Narrative/Events/Unlock Object")]
public class UnlockObjectEvent : NarrativeEvent
{
    [Tooltip("Tag do objeto a buscar na cena")]
    public string ObjectTag;

    [Tooltip("Ativar ou desativar o objeto")]
    public bool SetActive = true;

    public override void Execute(Action onComplete)
    {
        var obj = GameObject.FindWithTag(ObjectTag);
        if (obj == null)
        {
            Fail(onComplete, $"objeto com tag '{ObjectTag}' não encontrado.");
            return;
        }

        obj.SetActive(SetActive);
        Finish(onComplete);
    }
}
