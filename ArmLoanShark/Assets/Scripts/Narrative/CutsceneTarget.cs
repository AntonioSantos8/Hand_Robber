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

    [Tooltip("Roda quando a timeline começa, não importa quem deu Play.")]
    [SerializeField] private UnityEvent onStarted;

    private PlayableDirector _director;
    public PlayableDirector Director => _director != null ? _director : (_director = GetComponent<PlayableDirector>());

    private void Reset()
    {
        if (string.IsNullOrWhiteSpace(TargetId))
            TargetId = gameObject.name;
    }

    private void OnEnable()
    {
        Director.played += HandlePlayed;
        Director.stopped += HandleStopped;
    }

    private void OnDisable()
    {
        Director.played -= HandlePlayed;
        Director.stopped -= HandleStopped;
    }

    private void HandlePlayed(PlayableDirector _)
    {
        onStarted?.Invoke();
    }

    private void HandleStopped(PlayableDirector _)
    {
        onFinished?.Invoke();
    }

    public static PlayableDirector FindById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        PlayableDirector match = null;
        foreach (var target in FindObjectsByType<CutsceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (string.Equals(target.TargetId, id, StringComparison.OrdinalIgnoreCase))
            {
                if (match != null)
                {
                    Debug.LogError($"[CutsceneTarget] ID duplicado '{id}' na cena. A cutscene não será executada até cada alvo ter um ID único.");
                    return null;
                }
                match = target.Director;
            }
        }

        return match;
    }
}
