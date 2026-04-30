using System;
using PixeLadder.EasyTransition;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_ChangeScene", menuName = "Narrative/Events/Change Scene")]
public class ChangeSceneEvent : NarrativeEvent
{
    public string sceneTag;

    public override void Execute(Action onComplete)
    {
        var obj = GameObject.FindWithTag(sceneTag);
        if (obj == null)
        {
            Debug.LogWarning($"[ChangeSceneEvent] Objeto com tag '{sceneTag}' não encontrado.");
            Finish(onComplete);
            return;
        }

        SceneTransitioner.Instance.LoadScene(obj.transform, null, () => Finish(onComplete));
    }
}
