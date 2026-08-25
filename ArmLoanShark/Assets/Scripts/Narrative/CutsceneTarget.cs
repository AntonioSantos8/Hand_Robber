using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayableDirector))]
public class CutsceneTarget : MonoBehaviour
{
    [Tooltip("ID único usado pelo PlayCutsceneEvent para achar este PlayableDirector.")]
    public string TargetId;

    [Tooltip("Roda quando a timeline deste PlayableDirector termina, não importa quem deu Play.")]
    [SerializeField] private UnityEvent onFinished;

    private PlayableDirector _director;
    public PlayableDirector Director => _director != null ? _director : (_director = GetComponent<PlayableDirector>());

    private void Reset()
    {
        if (string.IsNullOrWhiteSpace(TargetId))
            TargetId = gameObject.name;
    }

    private void OnEnable()
    {
        Director.stopped += HandleStopped;
    }

    private void OnDisable()
    {
        Director.stopped -= HandleStopped;
    }

    private void HandleStopped(PlayableDirector _)
    {
        onFinished?.Invoke();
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
