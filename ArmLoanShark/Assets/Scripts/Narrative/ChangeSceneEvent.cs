using System;
using PixeLadder.EasyTransition;
using PixeLadder.EasyTransition.Effects;
using UnityEngine;

[CreateAssetMenu(fileName = "Event_ChangeScene", menuName = "Narrative/Events/Change Scene")]
public class ChangeSceneEvent : NarrativeEvent
{
    public string sceneTag;
    public FadeEffect fadeEffect;
    public float newDuration;
    public override void Execute(Action onComplete)
    {
        var obj = GameObject.FindWithTag(sceneTag);
        fadeEffect.duration = newDuration;
        if (obj == null)
        {
            Debug.LogWarning($"[ChangeSceneEvent] Objeto com tag '{sceneTag}' não encontrado.");
            Finish(onComplete);
            return;
        }

        SceneTransitioner.Instance.LoadScene(obj.transform, null, () => Finish(onComplete));
    }
}
