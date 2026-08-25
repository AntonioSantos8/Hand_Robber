using System;
using UnityEngine;
using UnityEngine.Playables;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayableDirector))]
public class CutsceneTarget : MonoBehaviour
{
    [Tooltip("ID único usado pelo PlayCutsceneEvent para achar este PlayableDirector.")]
    public string TargetId;

    private PlayableDirector _director;
    public PlayableDirector Director => _director != null ? _director : (_director = GetComponent<PlayableDirector>());

    private void Reset()
    {
        if (string.IsNullOrWhiteSpace(TargetId))
            TargetId = gameObject.name;
    }

    public static PlayableDirector FindById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        foreach (var target in FindObjectsByType<CutsceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (string.Equals(target.TargetId, id, StringComparison.OrdinalIgnoreCase))
                return target.Director;
        }

        return null;
    }
}
