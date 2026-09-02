using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class StandaloneEventListener : MonoBehaviour
{
    [Tooltip("Asset Standalone Event que este listener escuta.")]
    [SerializeField] private StandaloneEvent standaloneEvent;

    [Header("Espera")]
    [SerializeField] private bool useDelay = false;
    [SerializeField, Min(0f)] private float delay = 1f;
    [SerializeField] private bool unscaledTime = false;

    [Header("Resposta")]
    [Tooltip("Roda qualquer função de qualquer objeto da cena.")]
    [SerializeField] private UnityEvent response;

    private Coroutine _pending;

    private void OnEnable()
    {
        if (standaloneEvent != null)
            standaloneEvent.OnTrigger.AddListener(HandleTrigger);
    }

    private void OnDisable()
    {
        if (standaloneEvent != null)
            standaloneEvent.OnTrigger.RemoveListener(HandleTrigger);

        if (_pending != null)
        {
            StopCoroutine(_pending);
            _pending = null;
        }
    }

    private void HandleTrigger()
    {
        if (!useDelay || delay <= 0f)
        {
            response.Invoke();
            return;
        }

        if (_pending != null) StopCoroutine(_pending);
        _pending = StartCoroutine(RunDelayed());
    }

    private IEnumerator RunDelayed()
    {
        if (unscaledTime)
            yield return new WaitForSecondsRealtime(delay);
        else
            yield return new WaitForSeconds(delay);

        _pending = null;
        response.Invoke();
    }
}
