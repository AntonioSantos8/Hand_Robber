using PixeLadder.EasyTransition;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fundo sonoro de cada área (vento e grilos no cemitério, zumbido no corredor, tom de sala no quarto
/// e na reunião, drone no menu) e uns sons soltos de vez em quando (corvo, coruja, galho, rangido...).
/// Se instala sozinho e descobre a área pela "cena" ativa do <see cref="SceneTransitioner"/>.
/// </summary>
public class AmbienceController : MonoBehaviour
{
    private const float CrossfadeSeconds = 2.5f;
    private const float CheckInterval = 0.5f;
    /// <summary>Depois da tela de morte, o primeiro som solto (corvo, galho...) vem logo, pra área não voltar muda.</summary>
    private const float EventDelayAfterDeath = 3f;
    /// <summary>Volume geral do ambiente (loops e sons soltos). Ajuste aqui se ficar alto/baixo demais.</summary>
    public const float Level = 0.35f;

    private static AmbienceController _instance;

    private AudioSource _a, _b;            // dois loops pra fazer crossfade
    private AudioSource _current;
    private Ambience _area = Ambience.None;
    private float _checkTimer;
    private float _eventTimer = 8f;
    private float _duck = 1f;
    private AudioListener _listener;
    private SceneTransitionTarget[] _targets;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (_instance != null) return;
        var go = new GameObject("[Ambience]");
        DontDestroyOnLoad(go);
        go.AddComponent<AmbienceController>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        _a = CreateLoop("LoopA");
        _b = CreateLoop("LoopB");
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(WarmupLater());
    }

    // Gera os sons um por frame logo depois de abrir o jogo, em vez de na hora do susto.
    private System.Collections.IEnumerator WarmupLater()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        yield return SoundLibrary.Warmup();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_instance == this) _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _targets = null;
        _listener = null;
        _checkTimer = 0f;
        // Chegou numa cena nova (menu -> jogo, voltar pro menu, recarregar).
        GameAudio.PlayUI(Sfx.TransitionIn, 0.5f);
    }

    private AudioSource CreateLoop(string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.ignoreListenerPause = true;
        return source;
    }

    private void Update()
    {
        _checkTimer -= Time.unscaledDeltaTime;
        if (_checkTimer <= 0f)
        {
            _checkTimer = CheckInterval;
            var area = DetectArea();
            if (area != _area) SwitchTo(area);
        }

        UpdateDuck();
        float target = AreaVolume(_area) * _duck * Level;
        float step = Time.unscaledDeltaTime / CrossfadeSeconds;
        Fade(_a, _a == _current ? target : 0f, step);
        Fade(_b, _b == _current ? target : 0f, step);

        UpdateEvents();
    }

    private static void Fade(AudioSource source, float target, float step)
    {
        // O loop para quando some de vez (ex.: tela de morte). Se a área continua a mesma, é aqui que ele volta.
        if (target > 0f && !source.isPlaying && source.clip != null) source.Play();
        source.volume = Mathf.MoveTowards(source.volume, target, step);
        if (source.volume <= 0f && source.isPlaying && target <= 0f) source.Stop();
    }

    private void SwitchTo(Ambience area)
    {
        _area = area;
        _eventTimer = Random.Range(4f, 10f);
        var clip = SoundLibrary.Loop(area);
        if (clip == null) { _current = null; return; }

        var next = _current == _a ? _b : _a;
        next.clip = clip;
        next.time = Random.Range(0f, clip.length * 0.9f);
        next.volume = 0f;
        next.Play();
        _current = next;
    }

    // Abaixa no pause e some no game over (a tela de morte tem o próprio som).
    private void UpdateDuck()
    {
        float target = 1f;
        var director = GameDirector.Instance;
        if (director != null)
        {
            if (director.CurrentState == GameState.GameOver) target = 0f;
            else if (director.CurrentState == GameState.Paused) target = 0.45f;
        }
        _duck = Mathf.MoveTowards(_duck, target, Time.unscaledDeltaTime * 0.8f);
    }

    private static float AreaVolume(Ambience area)
    {
        switch (area)
        {
            case Ambience.Cemetery: return 0.55f;
            case Ambience.Corridor: return 0.4f;
            case Ambience.Menu: return 0.45f;
            case Ambience.None: return 0f;
            default: return 0.3f;
        }
    }

    private Ambience DetectArea()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name == "Menu") return Ambience.Menu;

        GameObject root = SceneTransitioner.Instance != null ? SceneTransitioner.Instance.ActiveSceneRoot : null;
        if (root == null || !root.activeInHierarchy)
        {
            // Antes da primeira transição o SceneTransitioner ainda não sabe a área (e várias podem estar
            // ligadas): usa a área ligada cujo ponto de chegada está mais perto de quem escuta.
            if (_targets == null) _targets = FindObjectsByType<SceneTransitionTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (_listener == null) _listener = FindAnyObjectByType<AudioListener>();
            Vector3 here = _listener != null ? _listener.transform.position : Vector3.zero;
            float best = float.MaxValue;
            root = null;
            foreach (var target in _targets)
            {
                if (target == null || target.SceneRoot == null || !target.SceneRoot.activeInHierarchy) continue;
                float distance = (target.transform.position - here).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    root = target.SceneRoot;
                }
            }
        }
        return root != null ? Classify(root.name) : Ambience.Room;
    }

    private static Ambience Classify(string rootName)
    {
        string name = rootName.ToLowerInvariant();
        if (name.Contains("cemit")) return Ambience.Cemetery;
        if (name.Contains("corr")) return Ambience.Corridor;
        if (name.Contains("reuni")) return Ambience.Meeting;
        return Ambience.Room;
    }

    // ── Sons soltos ──────────────────────────────────────────────────────────

    private void UpdateEvents()
    {
        if (Time.timeScale == 0f || _area == Ambience.None || _area == Ambience.Menu) return;
        var director = GameDirector.Instance;
        if (director != null && director.CurrentState == GameState.GameOver)
        {
            _eventTimer = EventDelayAfterDeath;
            return;
        }

        _eventTimer -= Time.deltaTime;
        if (_eventTimer > 0f) return;

        if (_listener == null) _listener = FindAnyObjectByType<AudioListener>();
        if (_listener == null) { _eventTimer = 5f; return; }

        Vector3 center = _listener.transform.position;
        switch (_area)
        {
            case Ambience.Cemetery:
            {
                _eventTimer = Random.Range(7f, 16f);
                float roll = Random.value;
                if (roll < 0.3f) PlayAround(center, Sfx.Crow, 18f, 35f, 0.7f);
                else if (roll < 0.5f) PlayAround(center, Sfx.Owl, 20f, 35f, 0.55f);
                else if (roll < 0.75f) PlayAround(center, Sfx.TwigSnap, 6f, 14f, 0.6f);
                else if (roll < 0.88f) PlayAround(center, Sfx.DistantHowl, 30f, 45f, 0.6f);
                else PlayAround(center, Sfx.WoodCreak, 8f, 16f, 0.45f);
                break;
            }
            case Ambience.Corridor:
                _eventTimer = Random.Range(12f, 26f);
                PlayAround(center, Random.value < 0.5f ? Sfx.WoodCreak : Sfx.DistantKnock, 8f, 18f, 0.45f);
                break;
            default:
                _eventTimer = Random.Range(16f, 34f);
                PlayAround(center, Random.value < 0.7f ? Sfx.WoodCreak : Sfx.DistantKnock, 5f, 12f, 0.35f);
                break;
        }
    }

    private static void PlayAround(Vector3 center, Sfx id, float minDistance, float maxDistance, float volume)
    {
        Vector2 dir = Random.insideUnitCircle.normalized;
        float distance = Random.Range(minDistance, maxDistance);
        Vector3 position = center + new Vector3(dir.x, Random.Range(0f, 2f), dir.y) * distance;
        GameAudio.PlayAt(id, position, volume * Level * 1.5f, minDistance * 0.5f, maxDistance * 1.6f, 0.08f);
    }
}
