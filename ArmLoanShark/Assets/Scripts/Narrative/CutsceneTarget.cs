using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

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

    [Header("Load")]
    [Tooltip("Ao carregar um save em que esta cutscene já passou, estes objetos (Animators ligados a tracks da Timeline) " +
             "voltam pra pose do fim dela. Ex.: o portão do cemitério aberto. Câmera e jogador ficam de fora.")]
    [SerializeField] private Animator[] keepEndPoseOnLoad;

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

    /// <summary>Coloca os objetos de <see cref="keepEndPoseOnLoad"/> na pose do fim da Timeline.</summary>
    public void ApplyEndPose()
    {
        if (keepEndPoseOnLoad == null || keepEndPoseOnLoad.Length == 0) return;
        if (!(Director.playableAsset is TimelineAsset timeline)) return;

        foreach (var track in timeline.GetOutputTracks())
        {
            if (!(track is AnimationTrack animationTrack)) continue;
            var animator = Director.GetGenericBinding(track) as Animator;
            if (animator == null || Array.IndexOf(keepEndPoseOnLoad, animator) < 0) continue;

            // Track gravada direto (infinite clip) e/ou clips: aplica o último quadro de cada, em ordem.
            if (animationTrack.infiniteClip != null)
                animationTrack.infiniteClip.SampleAnimation(animator.gameObject, animationTrack.infiniteClip.length);
            foreach (var clip in animationTrack.GetClips())
            {
                if (clip.animationClip != null)
                    clip.animationClip.SampleAnimation(animator.gameObject, clip.animationClip.length);
            }
        }
    }

    /// <summary>
    /// Load: para cada PlayCutsceneEvent que vem antes da posição carregada (capítulo/evento), reaplica o fim
    /// da cutscene nos objetos marcados. A cutscene do evento atual não conta: ela vai tocar de novo.
    /// </summary>
    public static void ApplyPlayedCutscenes(IList<SceneChapter> chapters, int chapterIndex, int eventIndex)
    {
        if (chapters == null) return;
        for (int c = 0; c < chapters.Count && c <= chapterIndex; c++)
        {
            var events = chapters[c] != null ? chapters[c].Events : null;
            if (events == null) continue;
            int end = c < chapterIndex ? events.Count : Mathf.Min(eventIndex, events.Count);
            for (int e = 0; e < end; e++)
            {
                if (!(events[e] is PlayCutsceneEvent cutscene)) continue;
                var director = FindById(cutscene.directorId);
                if (director != null && director.TryGetComponent(out CutsceneTarget target)) target.ApplyEndPose();
            }
        }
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
