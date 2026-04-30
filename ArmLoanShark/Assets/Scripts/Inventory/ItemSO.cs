using UnityEngine;

/// <summary>
/// Dados de um item coletável/de puzzle.
/// Crie via: Assets > Create > Inventory > Item
/// </summary>
[CreateAssetMenu(fileName = "Item_", menuName = "Inventory/Item")]
public class ItemSO : ScriptableObject
{
    [Header("Identificação")]
    public string ItemId;
    public string DisplayName;
    [TextArea] public string Description;

    [Header("Visual")]
    public Sprite Icon;

    [Header("Flags")]
    [Tooltip("Se true, pode ser usado/combinado com outros objetos na cena")]
    public bool IsUsable = false;

    [Tooltip("Tag do objeto da cena com o qual este item interage")]
    public string UsableOnTag = "";
}
