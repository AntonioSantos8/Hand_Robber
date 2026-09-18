using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class TextShake : MonoBehaviour
{
    [System.Serializable]
    public class ShakeSettings
    {
        [Min(0.01f)]
        public float duration = 0.4f;

        [Min(0f)]
        public float intensity = 8f;

        [Min(1f)]
        public float frequency = 30f;

        public bool reduceIntensityOverTime = true;
        public bool ignoreTimeScale = true;
        public bool startOnAwake = false;
    }

    [Header("Configuração do tremor")]
    [SerializeField] private ShakeSettings settings = new();

    private TMP_Text tmpText;
    private RectTransform rectTransform;
    private Vector2 originalPosition;
    private Coroutine shakeCoroutine;

    private void Awake()
    {
        tmpText = GetComponent<TMP_Text>();
        rectTransform = GetComponent<RectTransform>();

        if (tmpText == null || rectTransform == null)
        {
            Debug.LogError(
                $"O objeto '{name}' precisa ter um componente TextMeshPro.",
                this
            );

            enabled = false;
        }
    }

    private void Start()
    {
        if (settings.startOnAwake)
            Shake();
    }

    public void Shake()
    {
        Shake(settings.duration, settings.intensity);
    }

    public void Shake(float duration, float intensity)
    {
        // Só interrompe se já estiver tremendo.
        if (shakeCoroutine != null)
            StopShake();

        // Salva a posição atual antes do tremor.
        originalPosition = rectTransform.anchoredPosition;

        shakeCoroutine = StartCoroutine(
            ShakeRoutine(duration, intensity)
        );
    }

    public void StopShake()
    {
        // Se não estiver tremendo, não altera a posição.
        if (shakeCoroutine == null)
            return;

        StopCoroutine(shakeCoroutine);
        shakeCoroutine = null;

        RestoreOriginalPosition();
    }

    private IEnumerator ShakeRoutine(float duration, float intensity)
    {
        duration = Mathf.Max(0.01f, duration);

        float elapsedTime = 0f;
        float interval = 1f / Mathf.Max(1f, settings.frequency);
        float nextMovementTime = 0f;

        while (elapsedTime < duration)
        {
            float deltaTime = settings.ignoreTimeScale
                ? Time.unscaledDeltaTime
                : Time.deltaTime;

            elapsedTime += deltaTime;
            nextMovementTime -= deltaTime;

            if (nextMovementTime <= 0f)
            {
                float multiplier = 1f;

                if (settings.reduceIntensityOverTime)
                {
                    multiplier = 1f - Mathf.Clamp01(
                        elapsedTime / duration
                    );
                }

                Vector2 offset =
                    Random.insideUnitCircle * intensity * multiplier;

                rectTransform.anchoredPosition =
                    originalPosition + offset;

                nextMovementTime = interval;
            }

            yield return null;
        }

        RestoreOriginalPosition();
        shakeCoroutine = null;
    }

    private void RestoreOriginalPosition()
    {
        if (rectTransform != null)
            rectTransform.anchoredPosition = originalPosition;
    }

    private void OnDisable()
    {
        // Só restaura se o tremor estiver acontecendo.
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
            RestoreOriginalPosition();
        }
    }
}