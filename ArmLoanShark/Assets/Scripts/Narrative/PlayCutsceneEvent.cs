using System;
using UnityEngine;
using UnityEngine.Playables;

[CreateAssetMenu(fileName = "Event_Cutscene", menuName = "Narrative/Events/Play Cutscene")]
public class PlayCutsceneEvent : NarrativeEvent
{
    [Tooltip("ID do CutsceneTarget (PlayableDirector) na cena. Use este valor em vez de referências diretas.")]
    public string directorId;

    private Action<PlayableDirector> _onStopped;
    private PlayableDirector _activeDirector;

    public override void Cancel()
    {
        if (_activeDirector != null && _onStopped != null)
            _activeDirector.stopped -= _onStopped;
        _activeDirector = null;
        _onStopped = null;
    }

    public override void Execute(Action onComplete)
    {
        var director = CutsceneTarget.FindById(directorId);
        if (director == null)
        {
            Fail(onComplete, $"nenhum CutsceneTarget encontrado com id '{directorId}'.");
            return;
        }

        Cancel();

        GameDirector.Instance.SetState(GameState.Cutscene);

        _activeDirector = director;
        _onStopped = stoppedDirector =>
        {
            if (_activeDirector != stoppedDirector) return;
            Cancel();
            if (GameDirector.Instance == null) return;
            GameDirector.Instance.SetState(GameState.Exploring);
            Finish(onComplete);
        };

        director.stopped += _onStopped;
        director.time = 0;
        director.Evaluate();
        director.Play();
    }
}
