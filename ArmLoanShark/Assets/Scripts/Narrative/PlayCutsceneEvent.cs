using System;
using UnityEngine;
using UnityEngine.Playables;

[CreateAssetMenu(fileName = "Event_Cutscene", menuName = "Narrative/Events/Play Cutscene")]
public class PlayCutsceneEvent : NarrativeEvent
{
    [Tooltip("ID do CutsceneTarget (PlayableDirector) na cena. Use este valor em vez de referências diretas.")]
    public string directorId;

    private Action<PlayableDirector> _onStopped;

    public override void Execute(Action onComplete)
    {
        var director = CutsceneTarget.FindById(directorId);
        if (director == null)
        {
            Debug.LogWarning($"[PlayCutsceneEvent] Nenhum CutsceneTarget encontrado com id '{directorId}'.");
            Finish(onComplete);
            return;
        }

        if (_onStopped != null)
        {
            director.stopped -= _onStopped;
            _onStopped = null;
        }

        GameDirector.Instance.SetState(GameState.Cutscene);

        _onStopped = stoppedDirector =>
        {
            director.stopped -= _onStopped;
            _onStopped = null;
            GameDirector.Instance.SetState(GameState.Exploring);
            Finish(onComplete);
        };

        director.stopped += _onStopped;
        director.time = 0;
        director.Evaluate();
        director.Play();
    }
}
