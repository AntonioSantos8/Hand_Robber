using TMPro;
using UnityEngine;

/// <summary>
/// Fontes do menu (Resources/MenuFonts). Usado quando a cena aberta não tem os textos do menu
/// pra copiar a fonte, como no menu de pause dentro do jogo.
/// </summary>
[CreateAssetMenu(fileName = "MenuFonts", menuName = "UI/Menu Fonts")]
public class MenuFonts : ScriptableObject
{
    public TMP_FontAsset Body;
    public TMP_FontAsset Title;
}
