using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Tremor de tela. O Cinemachine reescreve a câmera todo frame, então o tremor é aplicado só na hora
/// de renderizar a câmera principal e desfeito logo depois (não acumula nem briga com o Brain).
/// - <see cref="Add"/>: pancada (decai sozinha).
/// - <see cref="SetSustained"/>: tremor contínuo enquanto algo acontece (zere quando acabar).
/// </summary>
public class ScreenShake : MonoBehaviour
{
    private const float MaxAngle = 6f;       // graus no tremor máximo
    private const float MaxOffset = 0.12f;   // metros no tremor máximo
    private const float Frequency = 22f;
    private const float TraumaDecay = 0.9f;  // por segundo

    private static ScreenShake _instance;

    private float _trauma;
    private readonly System.Collections.Generic.Dictionary<object, float> _sustained = new System.Collections.Generic.Dictionary<object, float>();
    private float _seed;
    private Camera _shaken;
    private Vector3 _savedPosition;
    private Quaternion _savedRotation;

    /// <summary>Soma uma pancada (0..1). O tremor usa o quadrado, então 0.3 é leve e 1 é violento.</summary>
    public static void Add(float amount)
    {
        var shake = Ensure();
        shake._trauma = Mathf.Clamp01(shake._trauma + amount);
    }

    /// <summary>
    /// Tremor contínuo (0..1) de um dono (ex.: corte do braço, cova). Fica até ser mudado de novo; 0 remove.
    /// Com vários donos ao mesmo tempo vale o maior.
    /// </summary>
    public static void SetSustained(object owner, float amount)
    {
        if (owner == null) return;
        if (amount <= 0f)
        {
            if (_instance != null) _instance._sustained.Remove(owner);
            return;
        }
        Ensure()._sustained[owner] = Mathf.Clamp01(amount);
    }

    private float Sustained
    {
        get
        {
            float max = 0f;
            foreach (var value in _sustained.Values) max = Mathf.Max(max, value);
            return max;
        }
    }

    private static ScreenShake Ensure()
    {
        if (_instance == null)
        {
            var go = new GameObject("[ScreenShake]", typeof(ExcludeFromSave));
            _instance = go.AddComponent<ScreenShake>();
        }
        return _instance;
    }

    private void Awake() => _seed = Random.Range(0f, 100f);

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        RenderPipelineManager.endCameraRendering += OnEndCamera;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        RenderPipelineManager.endCameraRendering -= OnEndCamera;
        Restore();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        _trauma = Mathf.MoveTowards(_trauma, 0f, TraumaDecay * Time.deltaTime);
    }

    private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (_shaken != null || camera != Camera.main) return;

        float shake = Mathf.Max(_trauma, Sustained);
        float amount = shake * shake;
        if (amount <= 0.0001f || Time.timeScale == 0f) return;

        float t = Time.time * Frequency;
        float Noise(float offset) => Mathf.PerlinNoise(_seed + offset, t) * 2f - 1f;

        var transform = camera.transform;
        _shaken = camera;
        _savedPosition = transform.position;
        _savedRotation = transform.rotation;

        var euler = new Vector3(Noise(0f), Noise(10f), Noise(20f) * 1.4f) * (MaxAngle * amount);
        var offset = new Vector3(Noise(30f), Noise(40f), 0f) * (MaxOffset * amount);
        transform.rotation = _savedRotation * Quaternion.Euler(euler);
        transform.position = _savedPosition + _savedRotation * offset;
    }

    private void OnEndCamera(ScriptableRenderContext context, Camera camera)
    {
        if (camera == _shaken) Restore();
    }

    private void Restore()
    {
        if (_shaken == null) return;
        _shaken.transform.SetPositionAndRotation(_savedPosition, _savedRotation);
        _shaken = null;
    }
}
