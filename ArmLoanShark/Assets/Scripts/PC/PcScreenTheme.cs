using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual da tela do PC no estilo do jogo: fundo quase preto, texto de máquina de escrever,
/// seleção em vermelho-sangue e um leve ar de monitor CRT (vinheta, faixa de luz, tremor).
/// Monta a moldura (barra de título e barra de teclas) e reestiliza as páginas que já existem na
/// cena. A lógica continua no PcBrowserUI, NexoLockUI, WordSelector e PcAppPage.
///
/// O jogo é desenhado numa RenderTexture de 900x480 com filtro PSX (paleta e dithering), então
/// tudo aqui é GRANDE e com muito contraste: texto menor que ~44 no Canvas de 1920x1080 some.
///
/// O PcBrowserUI adiciona este componente sozinho se ele não estiver no Canvas; coloque à mão só
/// pra editar os textos no Inspector. Objetos novos entram sempre como últimos filhos, pra não
/// mudar os IDs (caminho na hierarquia) que o save usa nos objetos que já existiam.
/// Os textos são só ASCII: as fontes do jogo têm atlas estático com 96 caracteres.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PcBrowserUI))]
public class PcScreenTheme : MonoBehaviour
{
    public enum PageKind { Desktop, Mail, Lock, Bank, DeepWeb }

    [Serializable]
    public class PageStyle
    {
        public string PageId;
        public PageKind Kind;
        public string Title;
        [Tooltip("Teclas mostradas na barra de baixo.")]
        public string Hint;
    }

    [Serializable]
    public class MailEntry
    {
        public string From;
        public string Subject;
        public string Time;
        public bool Unread;
        [TextArea(2, 8)] public string Body;
    }

    [Serializable]
    public class BankEntry
    {
        public string Date;
        public string Description;
        public string Amount;
    }

    [Header("Janela")]
    [SerializeField] private string systemName = "NEXO OS";
    [Tooltip("Hora parada no relógio da tela (o jogo começa às 3:17).")]
    [SerializeField] private string clock = "03:17 AM";
    [SerializeField] private string date = "FRIDAY, THE 13TH";
    [SerializeField] private string idleHint = "SIT DOWN TO USE";

    [Header("Páginas (PageId do PcBrowserUI)")]
    [SerializeField] private List<PageStyle> pages = new()
    {
        new PageStyle { PageId = "Home", Kind = PageKind.Desktop, Title = "DESKTOP", Hint = "[ARROWS] SELECT   [ENTER] OPEN   [SPACE] STAND UP" },
        new PageStyle { PageId = "1", Kind = PageKind.Mail, Title = "MAIL", Hint = "[UP/DOWN] SELECT   [ENTER] READ   [<] BACK" },
        new PageStyle { PageId = "NEXO", Kind = PageKind.Lock, Title = "NEXO GATE", Hint = "[UP/DOWN] WORD   [ENTER] CONFIRM   [<] BACK" },
        new PageStyle { PageId = "3", Kind = PageKind.Bank, Title = "BANK", Hint = "[<] BACK   [SPACE] STAND UP" },
        new PageStyle { PageId = "DeepWeb", Kind = PageKind.DeepWeb, Title = "???", Hint = "[SPACE] STAND UP" },
    };
    [SerializeField] private string mailReaderHint = "[ENTER] / [<] BACK TO INBOX";

    [Header("Área de trabalho (botões de Home > Buttons, na ordem)")]
    [SerializeField] private string[] iconGlyphs = { "@", "#", "$" };
    [SerializeField] private string[] iconLabels = { "MAIL", "NEXO", "BANK" };
    [SerializeField] private string[] iconCaptions = { "2 UNREAD", "RESTRICTED", "OVERDUE" };

    [Header("Mail")]
    [SerializeField] private List<MailEntry> mail = new()
    {
        new MailEntry { From = "UNKNOWN", Subject = "THE GATE", Time = "03:16", Unread = true,
                        Body = "Three words open the NEXO gate.\n\nWhat they want from you.\nWhat you will have to do.\nWhat waits at the end." },
        new MailEntry { From = "J.J.L.", Subject = "TONIGHT", Time = "02:58", Unread = true,
                        Body = "Perez,\nwe don't want your money anymore.\nYou know what we want.\n\n- J." },
        new MailEntry { From = "BANK OF SAO JOSE", Subject = "FINAL NOTICE", Time = "YESTERDAY",
                        Body = "Your account is 94 days overdue.\nAll services are suspended." },
        new MailEntry { From = "MOM", Subject = "CALL ME BACK", Time = "MON",
                        Body = "Honey, are you eating?\nThe flight school brochure is still on the fridge.\nYour father would be proud.\n\nLove you." },
    };

    [Header("Banco")]
    [SerializeField] private string bankName = "BANK OF SAO JOSE";
    [SerializeField] private string bankHolder = "DAVID PEREZ - ACC 0047-31";
    [SerializeField] private string bankBalance = "-$ 47,000.00";
    [SerializeField] private List<BankEntry> bankEntries = new()
    {
        new BankEntry { Date = "11/12", Description = "PRIVATE LOAN - J.J.L.", Amount = "-$ 40,000" },
        new BankEntry { Date = "11/12", Description = "LATE FEES", Amount = "-$ 5,400" },
        new BankEntry { Date = "10/30", Description = "SKYLINE FLIGHT SCHOOL", Amount = "-$ 2,800" },
        new BankEntry { Date = "10/05", Description = "SALARY", Amount = "+$ 1,200" },
    };
    [SerializeField] private string bankNotice = "ACCOUNT FROZEN. DEBT SOLD TO A PRIVATE COLLECTOR.";

    [Header("NEXO")]
    [SerializeField] private string lockTitle = "NEXO // GATE";
    [SerializeField] private string connectLabel = "CONNECT";

    [Header("Deep web")]
    [SerializeField] private string deepTitle = "SAO JOSE MUNICIPAL CEMETERY";
    [SerializeField] private string deepSubtitle = "OLD GRAVES - NORTH SIDE";
    [SerializeField, TextArea(2, 6)] private string deepBody = "NO GUARD AT NIGHT\nNO VISITORS IN YEARS\nNORTH GATE: CHAINED";
    [SerializeField] private string deepWarning = "THE DEAD DON'T COMPLAIN.";

    [Header("CRT")]
    [SerializeField, Range(0f, 1f)] private float vignette = 0.55f;
    [SerializeField, Range(0f, 0.2f)] private float flicker = 0.03f;

    // ── Cores: poucas e bem separadas, senão a paleta PSX junta tudo ─────────
    private static readonly Color ScreenBg = new(0.03f, 0.03f, 0.035f, 1f);
    private static readonly Color DeepBg = new(0.05f, 0.01f, 0.01f, 1f);
    private static readonly Color BarBg = new(0.1f, 0.1f, 0.11f, 1f);
    private static readonly Color TextMain = new(0.9f, 0.9f, 0.88f, 1f);
    private static readonly Color TextSoft = new(0.66f, 0.66f, 0.64f, 1f);
    private static readonly Color Red = new(0.86f, 0.12f, 0.08f, 1f);
    private static readonly Color DarkRed = new(0.55f, 0.03f, 0.02f, 1f);
    private static readonly Color Ok = new(0.55f, 0.85f, 0.5f, 1f);
    private static readonly Color OkBg = new(0.1f, 0.22f, 0.1f, 1f);

    private const float TopBar = 110f;
    private const float BottomBar = 100f;
    private const float Margin = 90f;
    private const float ContentTop = TopBar + 40f;
    private const float Width = 1920f;
    private const float Height = 1080f;

    private class ThemedButton
    {
        public Image Background;
        public Image Marker;
        public TMP_Text[] Texts;
    }

    private class LockLine
    {
        public WordSelector Selector;
        public Image Background;
    }

    private PcBrowserUI _browser;
    private PcController _pc;
    private PcButtonNavigator _navigator;
    private NexoLockUI _nexo;
    private readonly Dictionary<Button, ThemedButton> _buttons = new();
    private readonly List<Button> _tiles = new();
    private readonly List<LockLine> _lockLines = new();
    private readonly Dictionary<string, PcAppPage> _appPages = new();

    private TMP_Text _title;
    private TMP_Text _hint;
    private Image _flicker;
    private Image _flash;
    private Tween _flashTween;

    private PageStyle _style;
    private string _pageId;
    private float _noiseTimer;
    private Vector2 _lastMouse;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    private void Awake()
    {
        _browser = GetComponent<PcBrowserUI>();
        _pc = GetComponentInParent<PcController>();
        _navigator = _browser.Navigator;
        MenuStyle.EnsureFonts();

        // O mouse do PC é tratado aqui (UpdatePointer), com a posição convertida pra RenderTexture PSX.
        // O raycaster do Canvas deixaria o EventSystem da cena clicar nos botões com a posição errada.
        foreach (var raycaster in GetComponentsInParent<UnityEngine.UI.GraphicRaycaster>(true))
            raycaster.enabled = false;

        foreach (var page in _browser.Pages)
        {
            if (page?.Panel != null) StylePage(page, FindStyle(page.PageId));
        }
        if (_pc != null && _pc.StatusText != null) StyleBootText(_pc.StatusText);

        BuildChrome();
        BuildCrt();

        _browser.PageChanged += OnPageChanged;
        if (_navigator != null) _navigator.HighlightChanged += OnHighlightChanged;
        OnPageChanged(null);
    }

    private void OnDestroy()
    {
        if (_browser != null) _browser.PageChanged -= OnPageChanged;
        if (_navigator != null) _navigator.HighlightChanged -= OnHighlightChanged;
        DOTween.Kill(this);
    }

    private void Update()
    {
        _noiseTimer -= Time.deltaTime;
        if (_noiseTimer <= 0f && _flicker != null)
        {
            _noiseTimer = 0.07f;
            _flicker.color = new Color(0f, 0f, 0f, UnityEngine.Random.Range(0f, flicker));
        }

        bool inSession = _pc == null || _pc.CurrentState == PcController.PcState.InSession;
        if (_hint != null)
        {
            string hint = idleHint;
            if (inSession)
            {
                hint = _style != null ? _style.Hint : "";
                if (_pageId != null && _appPages.TryGetValue(_pageId, out var app)) hint = app.Hint;
            }
            if (_hint.text != hint) _hint.text = hint;
        }

        UpdateLockLines();
        if (!inSession || (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Paused)) return;
        UpdatePointer();
    }

    // Mouse: passar por cima destaca, clicar confirma (a cena não tem EventSystem).
    private void UpdatePointer()
    {
        bool click = Input.GetMouseButtonDown(0);
        Vector2 mouse = Input.mousePosition;
        bool moved = mouse != _lastMouse;
        _lastMouse = mouse;
        // Mouse parado não rouba a seleção de quem está usando o teclado.
        if (!moved && !click) return;

        if (_navigator != null)
        {
            foreach (var tile in _tiles)
            {
                if (tile == null || !PointerOver((RectTransform)tile.transform)) continue;
                if (_navigator.Select(tile) && click) _navigator.ConfirmCurrent();
                return;
            }
        }

        if (click && _nexo != null && _nexo.ConnectButton != null && PointerOver((RectTransform)_nexo.ConnectButton.transform))
            _nexo.SubmitConnect();
    }

    private void UpdateLockLines()
    {
        foreach (var line in _lockLines)
        {
            if (line.Selector == null || line.Background == null) continue;
            var focus = line.Selector.FocusIndicator;
            Color target = line.Selector.IsConfirmed ? OkBg
                         : focus != null && focus.activeSelf ? DarkRed
                         : PcAppPage.ItemNormal;
            if (line.Background.color != target) line.Background.color = target;
        }
    }

    /// <summary>
    /// Se o mouse está em cima do retângulo. A câmera desenha numa RenderTexture pequena (PSX) que é
    /// esticada na tela, então a posição do mouse é convertida pra resolução da câmera.
    /// </summary>
    public static bool PointerOver(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy || !Cursor.visible) return false;
        var cam = Camera.main;
        if (cam == null || Screen.width <= 0 || Screen.height <= 0) return false;

        Vector2 mouse = Input.mousePosition;
        var point = new Vector2(mouse.x / Screen.width * cam.pixelWidth, mouse.y / Screen.height * cam.pixelHeight);
        return RectTransformUtility.RectangleContainsScreenPoint(rect, point, cam);
    }

    // ── Páginas ───────────────────────────────────────────────────────────────

    private PageStyle FindStyle(string pageId)
    {
        foreach (var style in pages)
        {
            if (style != null && style.PageId == pageId) return style;
        }
        return null;
    }

    private void StylePage(PcBrowserUI.BrowserPage page, PageStyle style)
    {
        if (style == null) return;

        var rect = Fill(page.Panel.transform);
        // Containers vazios entre o Canvas e a página (ex.: "Pages") vinham com escalas tortas.
        for (var parent = rect.parent; parent != null && parent != transform; parent = parent.parent)
            Fill(parent);

        var background = page.Panel.GetComponent<Image>();
        if (background != null) SetFlat(background, style.Kind == PageKind.DeepWeb ? DeepBg : ScreenBg);

        // Botões que não fazem nada (sobras do protótipo) e o "X" de voltar somem: voltar é pelo teclado.
        // O Connect do NEXO também começa escondido; o próprio NexoLockUI mostra ele na hora certa.
        if (style.Kind != PageKind.Desktop)
        {
            foreach (var button in rect.GetComponentsInChildren<Button>(true))
                button.gameObject.SetActive(false);
        }

        switch (style.Kind)
        {
            case PageKind.Desktop: StyleDesktop(rect); break;
            case PageKind.Mail: BuildMail(rect, page.PageId, style); break;
            case PageKind.Bank: BuildBank(rect, page.PageId, style); break;
            case PageKind.Lock: StyleLock(rect); break;
            case PageKind.DeepWeb: StyleDeepWeb(rect); break;
        }
    }

    private void StyleDesktop(RectTransform page)
    {
        var header = Container("DesktopHeader", page);
        var time = Text("Clock", header, clock, 190f, TextMain, TextAlignmentOptions.Center);
        Place(time.transform, new Vector2(0.5f, 1f), new Vector2(0f, -ContentTop), new Vector2(1600f, 210f));
        var day = Text("Date", header, date, 52f, TextSoft, TextAlignmentOptions.Center);
        Place(day.transform, new Vector2(0.5f, 1f), new Vector2(0f, -ContentTop - 215f), new Vector2(1600f, 64f));

        var buttons = page.GetComponentsInChildren<Button>(true);
        if (buttons.Length > 0)
        {
            for (var parent = buttons[0].transform.parent; parent != null && parent != page; parent = parent.parent)
                Fill(parent);
        }

        const float spacing = 580f;
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            var tile = Place(button.transform, new Vector2(0.5f, 0.5f), new Vector2((i - (buttons.Length - 1) * 0.5f) * spacing, -175f), new Vector2(520f, 400f));

            var glyph = Text("Glyph", tile, Pick(iconGlyphs, i), 150f, TextSoft, TextAlignmentOptions.Center);
            Place(glyph.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(480f, 170f));
            var label = Text("Label", tile, Pick(iconLabels, i), 80f, TextMain, TextAlignmentOptions.Center);
            Place(label.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(480f, 96f));
            var caption = Text("Caption", tile, Pick(iconCaptions, i), 44f, TextSoft, TextAlignmentOptions.Center);
            Place(caption.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(480f, 56f));

            ThemeButton(button, glyph, label, caption);
            _tiles.Add(button);
        }
    }

    private void BuildMail(RectTransform page, string pageId, PageStyle style)
    {
        var root = Container("Inbox", page);
        float width = Width - Margin * 2f;

        var list = Container("List", root);
        var heading = Text("Heading", list, $"INBOX ({CountUnread()} NEW)", 64f, TextMain, TextAlignmentOptions.Left);
        Place(heading.transform, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop), new Vector2(width, 80f));

        var items = new List<PcAppPage.Item>();
        const float rowHeight = 150f;
        for (int i = 0; i < mail.Count; i++)
        {
            var entry = mail[i];
            var row = MenuStyle.NewRect("Mail " + i, list);
            Place(row, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop - 100f - i * (rowHeight + 14f)), new Vector2(width, rowHeight));
            var background = row.gameObject.AddComponent<Image>();
            SetFlat(background, PcAppPage.ItemNormal);
            var marker = Marker(row);

            var from = Text("From", row, (entry.Unread ? "* " : "  ") + entry.From, 60f, entry.Unread ? TextMain : TextSoft, TextAlignmentOptions.Left);
            Place(from.transform, new Vector2(0f, 1f), new Vector2(40f, -14f), new Vector2(width - 480f, 70f));
            var time = Text("Time", row, entry.Time, 44f, TextSoft, TextAlignmentOptions.Right);
            Place(time.transform, new Vector2(1f, 1f), new Vector2(-40f, -20f), new Vector2(420f, 56f));
            var subject = Text("Subject", row, "  " + entry.Subject, 44f, TextSoft, TextAlignmentOptions.Left);
            Place(subject.transform, new Vector2(0f, 1f), new Vector2(40f, -84f), new Vector2(width - 80f, 56f));

            items.Add(new PcAppPage.Item { Rect = row, Background = background, Marker = marker });
        }

        var reader = Container("Reader", root);
        var readerFrom = Text("From", reader, "", 64f, TextMain, TextAlignmentOptions.Left);
        Place(readerFrom.transform, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop), new Vector2(width, 80f));
        var readerSubject = Text("Subject", reader, "", 48f, TextSoft, TextAlignmentOptions.Left);
        Place(readerSubject.transform, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop - 84f), new Vector2(width, 60f));
        var divider = MenuStyle.AddImage(MenuStyle.NewRect("Divider", reader), Red);
        Place(divider.transform, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop - 160f), new Vector2(width, 6f));
        var body = Paragraph("Body", reader, "", 52f, TextMain);
        Place(body.transform, new Vector2(0f, 1f), new Vector2(Margin, -ContentTop - 196f), new Vector2(width, Height - ContentTop - 196f - BottomBar - 30f));

        var app = page.gameObject.AddComponent<PcAppPage>();
        app.Setup(_browser, items, list.gameObject, reader.gameObject, index =>
        {
            var entry = mail[index];
            readerFrom.text = "FROM: " + entry.From;
            readerSubject.text = entry.Subject + "   -   " + entry.Time;
            body.text = entry.Body;
        }, style.Hint, mailReaderHint);
        _appPages[pageId] = app;
    }

    private void BuildBank(RectTransform page, string pageId, PageStyle style)
    {
        var root = Container("Account", page);
        float width = Width - Margin * 2f;
        float top = ContentTop;

        var name = Text("Bank", root, bankName, 72f, TextMain, TextAlignmentOptions.Left);
        Place(name.transform, new Vector2(0f, 1f), new Vector2(Margin, -top), new Vector2(width, 86f));
        var holder = Text("Holder", root, bankHolder, 44f, TextSoft, TextAlignmentOptions.Left);
        Place(holder.transform, new Vector2(0f, 1f), new Vector2(Margin, -top - 90f), new Vector2(width, 56f));

        var balance = Text("Balance", root, bankBalance, 140f, Red, TextAlignmentOptions.Left);
        Place(balance.transform, new Vector2(0f, 1f), new Vector2(Margin, -top - 160f), new Vector2(width, 160f));

        float rowTop = top + 340f;
        for (int i = 0; i < bankEntries.Count; i++)
        {
            var entry = bankEntries[i];
            float y = -rowTop - i * 70f;
            var line = MenuStyle.AddImage(MenuStyle.NewRect("Divider " + i, root), BarBg);
            Place(line.transform, new Vector2(0f, 1f), new Vector2(Margin, y), new Vector2(width, 3f));

            var when = Text("Date", root, entry.Date, 46f, TextSoft, TextAlignmentOptions.Left);
            Place(when.transform, new Vector2(0f, 1f), new Vector2(Margin, y - 8f), new Vector2(200f, 60f));
            var description = Text("Description", root, entry.Description, 46f, TextMain, TextAlignmentOptions.Left);
            Place(description.transform, new Vector2(0f, 1f), new Vector2(Margin + 220f, y - 8f), new Vector2(1000f, 60f));
            bool credit = !string.IsNullOrEmpty(entry.Amount) && entry.Amount.StartsWith("+");
            var amount = Text("Amount", root, entry.Amount, 46f, credit ? Ok : TextMain, TextAlignmentOptions.Right);
            Place(amount.transform, new Vector2(1f, 1f), new Vector2(-Margin, y - 8f), new Vector2(500f, 60f));
        }

        var notice = MenuStyle.NewRect("Notice", root);
        Place(notice, new Vector2(0f, 0f), new Vector2(Margin, BottomBar + 30f), new Vector2(width, 96f));
        SetFlat(notice.gameObject.AddComponent<Image>(), DarkRed);
        var noticeText = Text("Text", notice, bankNotice, 42f, TextMain, TextAlignmentOptions.Center);
        Fill(noticeText.transform);

        var app = page.gameObject.AddComponent<PcAppPage>();
        app.Setup(_browser, null, null, null, null, style.Hint, style.Hint);
        _appPages[pageId] = app;
    }

    private void StyleLock(RectTransform page)
    {
        _nexo = page.GetComponentInChildren<NexoLockUI>(true);
        if (_nexo == null) return;

        // O Connect foi escondido junto com os outros botões; ele volta a aparecer pelo próprio NexoLockUI.
        var root = Fill(_nexo.transform);
        for (int i = 0; i < root.childCount; i++)
        {
            var child = Fill(root.GetChild(i));
            var image = child.GetComponent<Image>();
            if (image != null) SetFlat(image, Color.clear);
        }
        var panel = root.childCount > 0 ? root.GetChild(0) : root;

        var header = Container("LockHeader", panel);
        var title = Text("Title", header, lockTitle, 100f, TextMain, TextAlignmentOptions.Center);
        Place(title.transform, new Vector2(0.5f, 1f), new Vector2(0f, -ContentTop + 10f), new Vector2(1600f, 116f));

        RectTransform lines = null;
        for (int i = 0; i < _nexo.Entries.Count; i++)
        {
            var selector = _nexo.Entries[i]?.Selector;
            if (selector == null) continue;
            lines ??= selector.transform.parent as RectTransform;
            StyleSelector(selector, i);
        }

        if (lines != null)
        {
            Place(lines, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1000f, 500f));
            var layout = lines.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
            {
                layout.padding = new RectOffset();
                layout.spacing = 24f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
                layout.childScaleWidth = false;
                layout.childScaleHeight = false;
            }
        }

        _nexo.SetStatusColors(TextSoft, Red);
        if (_nexo.StatusText != null)
        {
            Restyle(_nexo.StatusText, 50f, TextSoft, TextAlignmentOptions.Center);
            Place(_nexo.StatusText.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(1700f, 64f));
        }

        if (_nexo.ConnectButton != null)
        {
            var connect = _nexo.ConnectButton;
            Place(connect.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -375f), new Vector2(620f, 96f));
            var label = connect.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                Restyle(label, 60f, TextMain, TextAlignmentOptions.Center);
                label.text = connectLabel;
                Fill(label.transform);
            }
            // O NexoLockUI só mostra o botão quando ele é o foco, então ele já nasce destacado.
            var themed = ThemeButton(connect, label);
            themed.Background.color = PcAppPage.ItemSelected;
            themed.Marker.enabled = true;
        }
    }

    private void StyleSelector(WordSelector selector, int index)
    {
        var line = (RectTransform)selector.transform;
        line.localScale = Vector3.one;
        line.localRotation = Quaternion.identity;

        var layout = line.GetComponent<LayoutElement>();
        if (layout == null) layout = line.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 150f;
        layout.minHeight = 150f;

        // Fundo do slot direto no objeto da linha, pra não criar irmãos novos.
        var slot = line.GetComponent<Image>();
        if (slot == null) slot = line.gameObject.AddComponent<Image>();
        SetFlat(slot, PcAppPage.ItemNormal);
        _lockLines.Add(new LockLine { Selector = selector, Background = slot });

        var number = Text("Number", line, (index + 1).ToString("00"), 48f, TextSoft, TextAlignmentOptions.Left);
        Place(number.transform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(100f, 60f));

        selector.SetColors(TextSoft, TextMain, Ok);
        if (selector.OptionText != null)
        {
            Restyle(selector.OptionText, 96f, TextSoft, TextAlignmentOptions.Center);
            selector.OptionText.fontStyle = FontStyles.UpperCase;
            selector.OptionText.characterSpacing = 10f;
            Fill(selector.OptionText.transform);
        }

        if (selector.FocusIndicator != null)
        {
            var focus = Fill(selector.FocusIndicator.transform);
            var glow = focus.GetComponent<Image>();
            if (glow != null) SetFlat(glow, Color.clear);
            Marker(focus).enabled = true;

            var up = Text("Up", focus, "^", 56f, TextMain, TextAlignmentOptions.Center);
            Place(up.transform, new Vector2(1f, 0.5f), new Vector2(-70f, 32f), new Vector2(80f, 64f));
            var down = Text("Down", focus, "v", 56f, TextMain, TextAlignmentOptions.Center);
            Place(down.transform, new Vector2(1f, 0.5f), new Vector2(-70f, -30f), new Vector2(80f, 64f));
        }

        if (selector.ConfirmedIndicator != null)
        {
            var check = Place(selector.ConfirmedIndicator.transform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(160f, 80f));
            var image = check.GetComponent<Image>();
            if (image != null) SetFlat(image, Color.clear);
            var ok = Text("Ok", check, "OK", 56f, Ok, TextAlignmentOptions.Right);
            Fill(ok.transform);
        }
    }

    private void StyleDeepWeb(RectTransform page)
    {
        // A foto é a imagem com a maior textura; o resto (ex.: "Panel" com o sprite padrão do Unity) vira fundo.
        // Antes a "foto" era a primeira imagem com sprite, que era o fundo: virava uma barra branca, e a foto
        // de verdade ficava com a escala torta da cena, cobrindo a tela.
        TMP_Text heading = null;
        Image photo = null;
        float photoArea = 0f;
        for (int i = 0; i < page.childCount; i++)
        {
            var child = page.GetChild(i);
            if (heading == null) heading = child.GetComponent<TMP_Text>();
            var image = child.GetComponent<Image>();
            if (image == null || image.sprite == null) continue;
            float area = image.sprite.rect.width * image.sprite.rect.height;
            if (area > photoArea) { photo = image; photoArea = area; }
        }
        for (int i = 0; i < page.childCount; i++)
        {
            var image = page.GetChild(i).GetComponent<Image>();
            if (image == null || image == photo) continue;
            Fill(image.transform);
            SetFlat(image, DeepBg);
        }

        float top = ContentTop;
        float bottom = Height - BottomBar - 40f;
        const float photoWidth = 900f;
        if (photo != null)
        {
            Place(photo.transform, new Vector2(0f, 1f), new Vector2(Margin, -top), new Vector2(photoWidth, bottom - top));
            photo.preserveAspect = true;
            photo.color = new Color(0.85f, 0.85f, 0.85f, 1f);
            var frame = photo.GetComponent<Outline>();
            if (frame == null) frame = photo.gameObject.AddComponent<Outline>();
            frame.effectColor = DarkRed;
            frame.effectDistance = new Vector2(5f, -5f);
        }

        // Coluna de texto à direita da foto.
        float x = Margin + photoWidth + 70f;
        float width = Width - x - Margin;
        float y = top + 10f;
        if (heading != null)
        {
            Restyle(heading, 76f, Red, TextAlignmentOptions.TopLeft, horror: true);
            heading.text = deepTitle;
            heading.textWrappingMode = TextWrappingModes.Normal;
            heading.overflowMode = TextOverflowModes.Overflow;
            Place(heading.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, 260f));
        }
        y += 280f;

        var root = Container("DeepWebText", page);
        var rule = MenuStyle.AddImage(MenuStyle.NewRect("Rule", root), DarkRed);
        Place(rule.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, 4f));
        y += 30f;

        var subtitle = Text("Subtitle", root, deepSubtitle, 48f, TextMain, TextAlignmentOptions.Left);
        Place(subtitle.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, 64f));
        y += 90f;

        var body = Paragraph("Body", root, deepBody, 44f, TextSoft);
        Place(body.transform, new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, 190f));

        var warning = Text("Warning", root, deepWarning, 56f, Red, TextAlignmentOptions.BottomLeft);
        warning.textWrappingMode = TextWrappingModes.Normal;
        Place(warning.transform, new Vector2(0f, 1f), new Vector2(x, -(bottom - 150f)), new Vector2(width, 150f));
        warning.DOFade(0.4f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetTarget(this);
    }

    private void StyleBootText(TMP_Text status)
    {
        Restyle(status, 90f, TextMain, TextAlignmentOptions.Center);
        status.characterSpacing = 8f;
        Place(status.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(1700f, 120f));
    }

    // ── Moldura e CRT ─────────────────────────────────────────────────────────

    private void BuildChrome()
    {
        var chrome = Container("PcTheme_Chrome", transform);

        var titleBar = MenuStyle.NewRect("TitleBar", chrome);
        Strip(titleBar, top: true, TopBar);
        SetFlat(titleBar.gameObject.AddComponent<Image>(), BarBg);
        _title = Text("Title", titleBar, "", 54f, TextMain, TextAlignmentOptions.Left);
        Place(_title.transform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(1300f, TopBar));
        var time = Text("Clock", titleBar, clock, 54f, TextMain, TextAlignmentOptions.Right);
        Place(time.transform, new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(500f, TopBar));

        var accent = MenuStyle.AddImage(MenuStyle.NewRect("Accent", chrome), Red);
        Strip(accent.rectTransform, top: true, 6f);
        accent.rectTransform.anchoredPosition = new Vector2(0f, -TopBar);

        var statusBar = MenuStyle.NewRect("StatusBar", chrome);
        Strip(statusBar, top: false, BottomBar);
        SetFlat(statusBar.gameObject.AddComponent<Image>(), BarBg);
        _hint = Text("Hint", statusBar, "", 44f, TextMain, TextAlignmentOptions.Center);
        Fill(_hint.transform);
    }

    private void BuildCrt()
    {
        var crt = Container("PcTheme_Crt", transform);

        var band = MenuStyle.NewRect("Band", crt);
        var bandImage = band.gameObject.AddComponent<RawImage>();
        bandImage.texture = BandTexture();
        bandImage.color = new Color(1f, 1f, 1f, 0.05f);
        bandImage.raycastTarget = false;
        band.anchorMin = new Vector2(0f, 1f);
        band.anchorMax = new Vector2(1f, 1f);
        band.pivot = new Vector2(0.5f, 0f);
        band.sizeDelta = new Vector2(0f, 300f);
        band.anchoredPosition = Vector2.zero;
        band.DOAnchorPosY(-Height - 300f, 7f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetTarget(this);

        var corners = Overlay<RawImage>("Vignette", crt);
        corners.texture = VignetteTexture();
        corners.color = new Color(0f, 0f, 0f, vignette);

        _flicker = Overlay<Image>("Flicker", crt);
        _flicker.color = Color.clear;

        _flash = Overlay<Image>("Flash", crt);
        _flash.color = Color.clear;
    }

    private void OnPageChanged(string pageId)
    {
        _pageId = pageId;
        _style = FindStyle(pageId) ?? FindStyle(_browser.StartPageId);
        if (_title != null)
        {
            string pageTitle = _style != null ? _style.Title : "";
            _title.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Red)}>{systemName}</color>  //  {pageTitle}";
        }

        // Troca de página "redesenha" o monitor.
        if (_flash != null && pageId != null)
        {
            _flashTween?.Kill();
            _flash.color = new Color(0.8f, 0.8f, 0.8f, 0.15f);
            _flashTween = _flash.DOFade(0f, 0.25f).SetEase(Ease.OutQuad).SetTarget(this);
        }
    }

    private void OnHighlightChanged(Button button, bool on)
    {
        if (button == null || !_buttons.TryGetValue(button, out var themed)) return;

        if (themed.Background != null) themed.Background.color = on ? PcAppPage.ItemSelected : PcAppPage.ItemNormal;
        if (themed.Marker != null) themed.Marker.enabled = on;
        if (themed.Texts == null) return;
        foreach (var text in themed.Texts)
        {
            if (text != null) text.color = on ? Color.white : (text.name == "Label" ? TextMain : TextSoft);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private ThemedButton ThemeButton(Button button, params TMP_Text[] texts)
    {
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        var background = button.GetComponent<Image>();
        if (background == null) background = button.gameObject.AddComponent<Image>();
        SetFlat(background, PcAppPage.ItemNormal);
        background.raycastTarget = true;

        var themed = new ThemedButton
        {
            Background = background,
            Marker = Marker((RectTransform)button.transform),
            Texts = texts,
        };
        _buttons[button] = themed;
        return themed;
    }

    /// <summary>Barra vermelha grossa na esquerda do item selecionado.</summary>
    private static Image Marker(RectTransform parent)
    {
        var marker = MenuStyle.TileMarker(parent);
        marker.color = Red;
        marker.rectTransform.sizeDelta = new Vector2(16f, 0f);
        return marker;
    }

    private static RectTransform Container(string name, Transform parent)
    {
        var rect = MenuStyle.Stretch(MenuStyle.NewRect(name, parent));
        rect.gameObject.AddComponent<ExcludeFromSave>();
        return rect;
    }

    private static T Overlay<T>(string name, Transform parent) where T : Graphic
    {
        var graphic = MenuStyle.Stretch(MenuStyle.NewRect(name, parent)).gameObject.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    // A fonte de "título" do menu é a máquina de escrever monoespaçada; combina com um terminal.
    private static TextMeshProUGUI Text(string name, Transform parent, string content, float size, Color color, TextAlignmentOptions alignment)
        => MenuStyle.Title(name, parent, content, size, color, alignment);

    private static TextMeshProUGUI Paragraph(string name, Transform parent, string content, float size, Color color)
    {
        var text = Text(name, parent, content, size, color, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.lineSpacing = 10f;
        return text;
    }

    private static void Restyle(TMP_Text text, float size, Color color, TextAlignmentOptions alignment, bool horror = false)
    {
        var font = horror ? MenuStyle.BodyFont : MenuStyle.TitleFont;
        var material = horror ? MenuStyle.BodyMaterial : MenuStyle.TitleMaterial;
        if (font != null) text.font = font;
        if (material != null) text.fontSharedMaterial = material;
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
    }

    private static void SetFlat(Image image, Color color)
    {
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = color;
    }

    private static RectTransform Fill(Transform transform)
    {
        var rect = MenuStyle.Stretch((RectTransform)transform);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition3D = Vector3.zero;
        return rect;
    }

    /// <summary>Âncora e pivô no mesmo ponto: (0,1) = topo-esquerda, (0.5,0.5) = centro, etc.</summary>
    private static RectTransform Place(Transform transform, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition3D = new Vector3(position.x, position.y, 0f);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        return rect;
    }

    private static void Strip(RectTransform rect, bool top, float height)
    {
        float y = top ? 1f : 0f;
        rect.anchorMin = new Vector2(0f, y);
        rect.anchorMax = new Vector2(1f, y);
        rect.pivot = new Vector2(0.5f, y);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
    }

    private int CountUnread()
    {
        int count = 0;
        foreach (var entry in mail) if (entry != null && entry.Unread) count++;
        return count;
    }

    private static string Pick(string[] values, int index)
        => values != null && index < values.Length ? values[index] : "";

    // ── Texturas geradas por código (compartilhadas entre os PCs) ────────────

    private static Texture2D _vignetteTexture, _bandTexture;

    private static Texture2D NewTexture(int width, int height)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
    }

    private static Texture2D VignetteTexture()
    {
        if (_vignetteTexture != null) return _vignetteTexture;
        const int size = 128;
        _vignetteTexture = NewTexture(size, size);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                // Cantos mais escuros que as bordas, como a curvatura de um tubo.
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy) / 1.34f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, d));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        _vignetteTexture.SetPixels(pixels);
        _vignetteTexture.Apply();
        return _vignetteTexture;
    }

    private static Texture2D BandTexture()
    {
        if (_bandTexture != null) return _bandTexture;
        const int height = 64;
        _bandTexture = NewTexture(1, height);
        var pixels = new Color[height];
        for (int y = 0; y < height; y++)
            pixels[y] = new Color(1f, 1f, 1f, Mathf.Sin((y + 0.5f) / height * Mathf.PI));
        _bandTexture.SetPixels(pixels);
        _bandTexture.Apply();
        return _bandTexture;
    }
}
