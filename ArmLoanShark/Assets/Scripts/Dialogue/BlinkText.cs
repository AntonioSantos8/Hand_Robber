using System.Collections;
using TMPro;
using UnityEngine;

public class BlinkText : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private TMP_Text textMesh;

    [Header("Configuração")]
    [SerializeField] private float blinkSpeed = 2f;
    [SerializeField] private float minAlpha = 0f;
    [SerializeField] private float maxAlpha = 1f;

    private Coroutine blinkCoroutine;

    private void Awake()
    {
        if (textMesh == null)
            textMesh = GetComponent<TMP_Text>();
    }
    public void StartBlink()
    {
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);

        blinkCoroutine = StartCoroutine(BlinkRoutine());
    }
    public void StopBlink()
    {
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);

        blinkCoroutine = null;

        SetAlpha(maxAlpha);
    }

    private IEnumerator BlinkRoutine()
    {
        while (true)
        {
            float alpha = Mathf.Lerp(minAlpha, maxAlpha,
                Mathf.PingPong(Time.time * blinkSpeed, 1f));

            SetAlpha(alpha);

            yield return null;
        }
    }
    private void SetAlpha(float alpha)
    {
        Color32 color = textMesh.color;
        color.a = (byte)(alpha * 255);
        textMesh.color = color;
    }
}