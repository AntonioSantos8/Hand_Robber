using UnityEngine;

/// <summary>
/// Toca os efeitos do <see cref="SoundLibrary"/> sem precisar de AudioSource na cena.
/// - <see cref="Play2D(Sfx,float,float)"/>: som "na cabeça" do jogador (susto, coração, UI do jogo).
/// - <see cref="PlayAt(Sfx,Vector3,float,float,float,float)"/>: som 3D num ponto do mundo (porta, monstro).
/// - <see cref="PlayUI"/>: igual ao 2D, mas segue tocando com o jogo pausado (menus).
/// O volume geral vem do AudioListener (opção Volume do menu).
/// </summary>
public static class GameAudio
{
    /// <summary>Variação de pitch padrão, pra repetições não soarem iguais.</summary>
    public const float DefaultPitchJitter = 0.05f;

    public static AudioSource Play2D(Sfx id, float volume = 1f, float pitchJitter = DefaultPitchJitter)
        => Play2D(SoundLibrary.Get(id), volume, 1f + Random.Range(-pitchJitter, pitchJitter));

    public static AudioSource Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return null;
        var source = GameAudioHost.Instance.Next2D(ignorePause: false);
        return Start(source, clip, volume, pitch);
    }

    public static AudioSource PlayUI(Sfx id, float volume = 0.6f)
    {
        var source = GameAudioHost.Instance.Next2D(ignorePause: true);
        return Start(source, SoundLibrary.Get(id), volume, 1f + Random.Range(-0.03f, 0.03f));
    }

    public static AudioSource PlayAt(Sfx id, Vector3 position, float volume = 1f, float minDistance = 1.5f, float maxDistance = 25f,
                                     float pitchJitter = DefaultPitchJitter)
        => PlayAt(SoundLibrary.Get(id), position, volume, minDistance, maxDistance, 1f + Random.Range(-pitchJitter, pitchJitter));

    public static AudioSource PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float minDistance = 1.5f, float maxDistance = 25f,
                                     float pitch = 1f)
    {
        if (clip == null) return null;
        var source = GameAudioHost.Instance.Next3D();
        source.transform.position = position;
        source.minDistance = minDistance;
        source.maxDistance = Mathf.Max(maxDistance, minDistance + 0.1f);
        return Start(source, clip, volume, pitch);
    }

    /// <summary>Cria um AudioSource de loop preso a um objeto (respiração, serra...). Quem chama controla o Play/Stop.</summary>
    public static AudioSource CreateLoopSource(Transform parent, Sfx id, bool spatial, string name = null)
    {
        var holder = new GameObject(name ?? $"{id}Audio");
        holder.transform.SetParent(parent, false);
        var source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.clip = SoundLibrary.Get(id);
        source.spatialBlend = spatial ? 1f : 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 25f;
        source.dopplerLevel = 0f;
        return source;
    }

    private static AudioSource Start(AudioSource source, AudioClip clip, float volume, float pitch)
    {
        source.Stop();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = pitch;
        source.Play();
        return source;
    }
}
