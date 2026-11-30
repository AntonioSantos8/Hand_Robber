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
    private static BlinkText active;

    /// <summary>Para o texto que estiver piscando (troca de fala, fim do diálogo).</summary>
    public static void StopActive()
    {
        if (active != null) active.StopBlink();
        active = null;
    }

    private void Awake()
    {
        if (textMesh == null)
            textMesh = GetComponent<TMP_Text>();
    }

    // Um DialogueSO não consegue apontar pra objetos da cena, só pra cópia do prefab, que não existe no jogo.
    // Chamado nela, repassa pro BlinkText de verdade, que está na cena.
    private BlinkText SceneInstance()
    {
        return gameObject.scene.IsValid() ? this : FindAnyObjectByType<BlinkText>();
    }

    public void StartBlink()
    {
        var instance = SceneInstance();
        if (instance != this)
        {
            if (instance != null) instance.StartBlink();
            return;
        }
        if (textMesh == null || !isActiveAndEnabled) return;

        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);

        active = this;
        blinkCoroutine = StartCoroutine(BlinkRoutine());
    }
    public void StopBlink()
    {
        var instance = SceneInstance();
        if (instance != this)
        {
            if (instance != null) instance.StopBlink();
            return;
        }
        if (textMesh == null) return;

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