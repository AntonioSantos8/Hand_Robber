/// <summary>
/// Interface que todo objeto interagível deve implementar.
/// Garante que o InteractionSystem não precisa conhecer o tipo concreto.
/// </summary>
public interface IInteractable
{
    /// <summary>Texto exibido no prompt de interação (ex: "Pegar Braço").</summary>
    string InteractionLabel { get; }

    /// <summary>Se false, o objeto existe mas não pode ser interagido no momento.</summary>
    bool CanInteract { get; }

    /// <summary>Chamado quando o jogador interage com o objeto.</summary>
    void Interact();

    /// <summary>Chamado quando o raycast entra no objeto (hover).</summary>
    void OnFocus();

    /// <summary>Chamado quando o raycast sai do objeto.</summary>
    void OnLoseFocus();
}
