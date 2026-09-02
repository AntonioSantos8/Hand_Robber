using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;

    [Tooltip("Variação de pitch aplicada a cada SFX. (1, 1) = sem variação.")]
    [SerializeField] private Vector2 pitchRange = new Vector2(1f, 1f);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Arraste o GameObject que tem o AudioSource desejado como argumento fixo do UnityEvent.
    // O clipe tocado é o que já estiver atribuído no campo "AudioClip" daquele AudioSource.
    public void PlaySFX(AudioSource source)
    {
        if (source == null || source.clip == null) return;

        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        source.PlayOneShot(source.clip, sfxVolume);
    }
}
