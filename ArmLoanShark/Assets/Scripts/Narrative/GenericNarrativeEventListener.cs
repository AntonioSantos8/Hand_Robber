using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class GenericNarrativeEventListener : MonoBehaviour
{
    [Tooltip("Asset Event_Generic que este listener escuta.")]
    [SerializeField] private GenericNarrativeEvent narrativeEvent;

    [Header("Espera")]
    [Tooltip("Se true, espera 'Delay' segundos após o evento disparar antes de rodar Response.")]
    [SerializeField] private bool useDelay = false;

    [Tooltip("Segundos de espera. Só é usado se 'Use Delay' estiver marcado.")]
    [SerializeField, Min(0f)] private float delay = 1f;

    [Tooltip("Se true, a espera ignora Time.timeScale (continua contando mesmo com o jogo pausado).")]
    [SerializeField] private bool unscaledTime = false;

    [Header("Resposta")]
    [Tooltip("Roda qualquer função de qualquer objeto da cena.")]
    [SerializeField] private UnityEvent response;

    private Coroutine _pending;

    private void OnEnable()
    {
        if (narrativeEvent != null)
            narrativeEvent.OnExecute.AddListener(HandleExecute);
    }

    private void OnDisable()
    {
        if (narrativeEvent != null)
            narrativeEvent.OnExecute.RemoveListener(HandleExecute);

        if (_pending != null)
        {
            StopCoroutine(_pending);
            _pending = null;
        }
    }

    private void HandleExecute()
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
