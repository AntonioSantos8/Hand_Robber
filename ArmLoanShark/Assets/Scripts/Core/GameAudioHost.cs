using UnityEngine;

/// <summary>Objeto escondido (sobrevive à troca de cena) com um punhado de AudioSources reaproveitados.</summary>
public sealed class GameAudioHost : MonoBehaviour
{
    private const int Count2D = 12;
    private const int Count3D = 16;

    private static GameAudioHost _instance;
    private AudioSource[] _sources2D;
    private AudioSource[] _sources3D;
    private int _next2D, _next3D;

    public static GameAudioHost Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("[GameAudio]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<GameAudioHost>();
                _instance.Build();
            }
            return _instance;
        }
    }

    private void Build()
    {
        _sources2D = new AudioSource[Count2D];
        for (int i = 0; i < Count2D; i++)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            _sources2D[i] = source;
        }

        _sources3D = new AudioSource[Count3D];
        for (int i = 0; i < Count3D; i++)
        {
            var child = new GameObject($"Source3D_{i}");
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            _sources3D[i] = source;
        }
    }

    public AudioSource Next2D(bool ignorePause)
    {
        var source = Pick(_sources2D, ref _next2D);
        source.ignoreListenerPause = ignorePause;
        return source;
    }

    public AudioSource Next3D() => Pick(_sources3D, ref _next3D);

    // Prefere uma fonte livre; se todas estão tocando, rouba a mais antiga.
    private static AudioSource Pick(AudioSource[] pool, ref int next)
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int index = (next + i) % pool.Length;
            if (!pool[index].isPlaying)
            {
                next = (index + 1) % pool.Length;
                return pool[index];
            }
        }
        var stolen = pool[next];
        next = (next + 1) % pool.Length;
        return stolen;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
