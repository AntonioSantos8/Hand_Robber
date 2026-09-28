using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class ChangeSceneEventListener : MonoBehaviour
{
    [Tooltip("Asset Change Scene que este listener escuta.")]
    [SerializeField] private ChangeSceneEvent changeSceneEvent;

    [Header("Espera")]
    [SerializeField] private bool useDelay = false;
    [SerializeField, Min(0f)] private float delay = 1f;
    [SerializeField] private bool unscaledTime = false;

    [Header("Resposta")]
    [Tooltip("Roda qualquer função de qualquer objeto da cena após a troca de cena.")]
    [SerializeField] private UnityEvent response;

    private Coroutine _pending;

    private void OnEnable()
    {
        if (changeSceneEvent != null)
            changeSceneEvent.OnSceneChanged.AddListener(HandleSceneChanged);
    }

    private void OnDisable()
    {
        if (changeSceneEvent != null)
            changeSceneEvent.OnSceneChanged.RemoveListener(HandleSceneChanged);

        if (_pending != null)
        {
            StopCoroutine(_pending);
            _pending = null;
        }
    }

    private void HandleSceneChanged()
    {
        if (!useDelay || delay <= 0f)
        {
            response.Invoke();
            return;
        }

        if (_pending != null)
            StopCoroutine(_pending);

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
