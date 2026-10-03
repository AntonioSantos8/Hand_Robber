using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual compartilhado das telas do menu (slots, options, credits): cores, fontes e helpers pra
/// montar UI por código. As fontes são copiadas dos textos que já existem na cena do menu
/// (título "A debt to pay" e botão Play), então tudo fica com a mesma cara.
/// </summary>
public static class MenuStyle
{
    public const float Left = 160f;
    public const float ContentWidth = 1600f;
    public const float ContentTop = -235f;

    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.82f);
    public static readonly Color TileNormal = new Color(0f, 0f, 0f, 0.55f);
    public static readonly Color TileSelected = new Color(0.16f, 0.16f, 0.16f, 0.88f);
    public static readonly Color BorderSelected = new Color(0.7f, 0.7f, 0.7f, 0.55f);
    public static readonly Color TextBright = new Color(0.85f, 0.85f, 0.85f, 1f);
    public static readonly Color TextMenu = new Color(0.67f, 0.67f, 0.67f, 1f);
    public static readonly Color TextDim = new Color(0.45f, 0.45f, 0.45f, 1f);
    public static readonly Color HeaderColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    public static readonly Color Accent = new Color(0.55f, 0.02f, 0.02f, 1f);
    /// <summary>Linha que cresce na frente do botão no hover.</summary>
    public static readonly Color HoverLine = new Color(0.62f, 0.62f, 0.62f, 0.9f);

    public static TMP_FontAsset BodyFont;
    public static Material BodyMaterial;
    public static TMP_FontAsset TitleFont;
    public static Material TitleMaterial;

    public static void UseFonts(TMP_Text body, TMP_Text title)
    {
        EnsureFonts();
        if (body != null) { BodyFont = body.font; BodyMaterial = body.fontSharedMaterial; }
        if (title != null) { TitleFont = title.font; TitleMaterial = title.fontSharedMaterial; }
    }

    /// <summary>Carrega as fontes do menu de Resources/MenuFonts (ex.: menu de pause dentro do jogo).</summary>
    public static void EnsureFonts()
    {
        if (BodyFont != null && TitleFont != null) return;

        var fonts = Resources.Load<MenuFonts>("MenuFonts");
        if (BodyFont == null)
        {
            BodyFont = fonts != null && fonts.Body != null ? fonts.Body : TMP_Settings.defaultFontAsset;
            BodyMaterial = BodyFont != null ? BodyFont.material : null;
        }
        if (TitleFont == null)
        {
            TitleFont = fonts != null && fonts.Title != null ? fonts.Title : BodyFont;
            TitleMaterial = TitleFont != null ? TitleFont.material : BodyMaterial;
        }
    }

    public static bool Pressed(params KeyCode[] keys)
    {
        foreach (var key in keys) if (Input.GetKeyDown(key)) return true;
        return false;
    }

    // ── Construção ───────────────────────────────────────────────────────────

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static void TopLeft(RectTransform rect, Vector2 position, Vector2 size) => Anchor(rect, new Vector2(0f, 1f), position, size);
    public static void TopRight(RectTransform rect, Vector2 position, Vector2 size) => Anchor(rect, new Vector2(1f, 1f), position, size);
    public static void TopCenter(RectTransform rect, Vector2 position, Vector2 size) => Anchor(rect, new Vector2(0.5f, 1f), position, size);
    /// <summary>Ancorado na esquerda, centralizado na altura.</summary>
    public static void MiddleLeft(RectTransform rect, Vector2 position, Vector2 size) => Anchor(rect, new Vector2(0f, 0.5f), position, size);
    public static void MiddleRight(RectTransform rect, Vector2 position, Vector2 size) => Anchor(rect, new Vector2(1f, 0.5f), position, size);

    private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static Image AddImage(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static TextMeshProUGUI Body(string name, Transform parent, string content, float size, Color color, TextAlignmentOptions alignment)
        => Text(name, parent, content, BodyFont, BodyMaterial, size, color, alignment);

    public static TextMeshProUGUI Title(string name, Transform parent, string content, float size, Color color, TextAlignmentOptions alignment)
        => Text(name, parent, content, TitleFont, TitleMaterial, size, color, alignment);

    private static TextMeshProUGUI Text(string name, Transform parent, string content, TMP_FontAsset font, Material material,
                                        float size, Color color, TextAlignmentOptions alignment)
    {
        var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        if (material != null) text.fontSharedMaterial = material;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>Fundo de linha/slot: imagem clicável com borda (a borda só aparece quando selecionado).</summary>
    public static Image TileBackground(RectTransform tile, out Outline border)
    {
        var background = AddImage(Stretch(NewRect("Background", tile)), TileNormal, raycast: true);
        border = background.gameObject.AddComponent<Outline>();
        border.effectDistance = new Vector2(1.5f, -1.5f);
        border.effectColor = Color.clear;
        return background;
    }

    /// <summary>Barrinha vermelha na esquerda do item selecionado.</summary>
    public static Image TileMarker(RectTransform tile)
    {
        var marker = AddImage(NewRect("Marker", tile), Accent);
        var rect = marker.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(6f, 0f);
        marker.enabled = false;
        return marker;
    }
}
