using UnityEngine;

/// <summary>
/// Adicione em qualquer interagível da cena. Chame Trigger() pelo UnityEvent do interagível
/// para disparar AdvanceEvent no GameDirector. Chama apenas uma vez (desativa após o uso).
/// </summary>
public class AdvanceEventTrigger : MonoBehaviour
{
    [Tooltip("Se true, só dispara quando o capítulo/evento ativo bate com os índices abaixo.")]
    [SerializeField] private bool filterByIndex = false;
    [SerializeField] private int requiredChapter = 0;
    [SerializeField] private int requiredEvent   = 0;

    private bool _used = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Trigger();
    }

    public void Trigger()
    {
        if (_used) return;

        var gd = GameDirector.Instance;
        if (gd == null) return;

        if (filterByIndex &&
            (gd.ChapterIndex != requiredChapter || gd.EventIndex != requiredEvent))
            return;

        _used = true;
        gd.AdvanceEvent();
    }

    /// <summary>Reseta o trigger para poder ser usado novamente (ex.: ao reiniciar o capítulo).</summary>
    public void Reset() => _used = false;
}
