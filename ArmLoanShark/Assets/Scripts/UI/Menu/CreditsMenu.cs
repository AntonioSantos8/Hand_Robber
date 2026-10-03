using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tela Credits do menu principal: os créditos sobem devagar, como no fim de um filme.</summary>
public class CreditsMenu : MenuPanel
{
    // Edite à vontade: (tipo, texto). Tipos: T = título, S = seção, N = nome, L = linha pequena, _ = espaço.
    private static readonly (char kind, string text)[] Entries =
    {
        ('T', "A DEBT TO PAY"),
        ('L', "A psychological horror game"),
        ('_', ""),
        ('S', "DEVELOPED BY"),
        ('N', "Antonio Santos"),
        ('N', "Arthur Lostada"),
        ('_', ""),
        ('S', "CHARACTERS"),
        ('N', "David Perez"),
        ('L', "The one who owes"),
        ('N', "James  ·  Jonas  ·  Leandro"),
        ('L', "JJL, collectors of arms"),
        ('_', ""),
        ('S', "THIRD-PARTY ASSETS"),
        ('N', "DOTween"),
        ('L', "Demigiant"),
        ('N', "Easy Transition"),
        ('L', "PixeLadder"),
        ('N', "Animated Text Reveal"),
        ('L', "Bitwave Labs"),
        ('N', "Blood Splatter Decal Package"),
        ('L', "Saturn Entertainment"),
        ('N', "Characters and animations"),
        ('L', "Mixamo"),
        ('N', "AllSky Free"),
        ('N', "URP Volumetric Light"),
        ('_', ""),
        ('S', "MADE WITH"),
        ('N', "Unity  ·  Universal Render Pipeline"),
        ('_', ""),
        ('_', ""),
        ('T', "THANK YOU FOR PLAYING"),
    };

    private const float ScrollSpeed = 45f;
    private const float StartDelay = 1.2f;

    private RectTransform _viewport;
    private RectTransform _content;
    private float _contentHeight;
    private float _wait;

    protected override string Header => "CREDITS";
    protected override string Footer => "[W/S] Scroll      [Esc] Back";

    protected override void BuildContent(RectTransform root)
    {
        _viewport = MenuStyle.NewRect("Viewport", root);
        MenuStyle.TopLeft(_viewport, new Vector2(MenuStyle.Left, -225f), new Vector2(MenuStyle.ContentWidth, 700f));
        _viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 60);

        _content = MenuStyle.NewRect("Content", _viewport);
        MenuStyle.TopCenter(_content, Vector2.zero, new Vector2(MenuStyle.ContentWidth, 0f));

        float y = -20f;
        foreach (var (kind, text) in Entries)
        {
            switch (kind)
            {
                case 'T': y = Line(MenuStyle.Title("Title", _content, text, 84f, MenuStyle.HeaderColor, TextAlignmentOptions.Center), y, 110f, 6f); break;
                case 'S': y = Line(MenuStyle.Body("Section", _content, text, 26f, MenuStyle.Accent, TextAlignmentOptions.Center), y, 52f, 10f); break;
                case 'N': y = Line(MenuStyle.Body("Name", _content, text, 40f, MenuStyle.TextBright, TextAlignmentOptions.Center), y, 52f, 2f); break;
                case 'L': y = Line(MenuStyle.Body("Line", _content, text, 26f, MenuStyle.TextDim, TextAlignmentOptions.Center), y, 40f, 2f); break;
                default: y -= 60f; break;
            }
        }
        _contentHeight = -y;
        _content.sizeDelta = new Vector2(MenuStyle.ContentWidth, _contentHeight);
    }

    private static float Line(TextMeshProUGUI text, float y, float height, float spacing)
    {
        MenuStyle.TopCenter(text.rectTransform, new Vector2(0f, y), new Vector2(MenuStyle.ContentWidth, height));
        text.characterSpacing = spacing;
        return y - height;
    }

    public override void Open()
    {
        if (IsOpen) return;
        _content.anchoredPosition = Vector2.zero;
        _wait = StartDelay;
        base.Open();
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (!JustOpened && MenuStyle.Pressed(KeyCode.Escape, KeyCode.Backspace))
        {
            Close();
            return;
        }

        float speed = ScrollSpeed;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) { speed = ScrollSpeed * 6f; _wait = 0f; }
        else if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) { speed = -ScrollSpeed * 6f; _wait = 0f; }

        if (_wait > 0f)
        {
            _wait -= Time.unscaledDeltaTime;
            return;
        }

        // Quando tudo passou, recomeça entrando por baixo.
        float viewport = _viewport.rect.height;
        float next = _content.anchoredPosition.y + speed * Time.unscaledDeltaTime;
        if (next > _contentHeight) next = -viewport;
        else if (next < -viewport) next = -viewport;
        _content.anchoredPosition = new Vector2(0f, next);
    }
}
