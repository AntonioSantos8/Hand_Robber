using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Toca sons do <see cref="SoundLibrary"/> em momentos de uma Timeline (PlayableDirector), sem precisar
/// de Audio Track nem arquivo de áudio. Coloque no mesmo objeto do PlayableDirector.
/// </summary>
public class DirectorAudioCue : MonoBehaviour
{
    [Serializable]
    public class Cue
    {
        [Tooltip("Segundos desde o começo da Timeline.")]
        public float time;
        public Sfx sound;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Vazio = som 2D (na cabeça do jogador). Preenchido = som 3D saindo deste objeto.")]
        public Transform at;
    }

    [SerializeField] private PlayableDirector director;
    [SerializeField] private List<Cue> cues = new List<Cue>();

    private double _lastTime = -1;

    public void SetCues(PlayableDirector target, List<Cue> list)
    {
        director = target;
        cues = list;
    }

    private void Awake()
    {
        if (director == null) director = GetComponent<PlayableDirector>();
    }

    private void Update()
    {
        if (director == null || director.state != PlayState.Playing)
        {
            _lastTime = -1;
            return;
        }

        double now = director.time;
        if (now < _lastTime) _lastTime = -1; // reiniciou
        foreach (var cue in cues)
        {
            if (cue.time > _lastTime && cue.time <= now) Play(cue);
        }
        _lastTime = now;
    }

    private static void Play(Cue cue)
    {
        if (cue.at != null) GameAudio.PlayAt(cue.sound, cue.at.position, cue.volume, 2f, 35f);
        else GameAudio.Play2D(cue.sound, cue.volume);
    }
}
