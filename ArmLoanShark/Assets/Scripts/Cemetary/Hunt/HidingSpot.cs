using UnityEngine;

/// <summary>
/// Esconderijo (cova). Coloque em um objeto com Collider na layer "Interactable".
/// </summary>
public class HidingSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private string label = "Hide";
    [Tooltip("Se vazio, procura o CemetaryManager nos objetos pais.")]
    [SerializeField] private CemetaryManager cemetaryManager;

    [Tooltip("Onde os pés do jogador ficam enquanto ele está escondido (fundo da cova). Se vazio, usa este objeto.")]
    [SerializeField] private Transform hidePoint;

    [Tooltip("Opcional: onde o jogador reaparece ao sair. Se vazio, volta pro lugar de onde entrou.")]
    [SerializeField] private Transform exitPoint;

    public Transform HidePoint => hidePoint != null ? hidePoint : transform;
    public Transform ExitPoint => exitPoint;

    public string InteractionLabel => label;
    public bool CanInteract => cemetaryManager != null && !cemetaryManager.IsHiding;

    private void Awake()
    {
        if (cemetaryManager == null)
            cemetaryManager = GetComponentInParent<CemetaryManager>();
    }

    public void Interact()
    {
        if (CanInteract) cemetaryManager.Hide(this);
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }
}
