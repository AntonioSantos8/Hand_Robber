/// <summary>
/// Implemente esta interface em qualquer componente de página do PC que precise
/// reagir a eventos de exibição/ocultação (ex: NexoLockUI, PcBrowserUI pages).
/// PcBrowserUI chama OnShow/OnHide automaticamente ao trocar de página.
/// </summary>
public interface IPcPageBehaviour
{
    /// <summary>Chamado quando esta página se torna ativa.</summary>
    void OnShow();

    /// <summary>Chamado quando esta página é ocultada ou o PC é fechado.</summary>
    void OnHide();
}
