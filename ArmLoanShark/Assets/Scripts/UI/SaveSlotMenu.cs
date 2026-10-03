using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tela de slots de save do menu (no estilo do "Load Game" do Resident Evil 4 Remake), aberta pelo
/// botão Play. Usa as fontes e cores do próprio menu. Se instala sozinha quando a cena "Menu" carrega
/// e liga os botões Play e Exit que já existem lá, então não precisa de nada na cena.
///
/// Slot vazio = jogo novo nele. Slot com save = continua. Del apaga (com confirmação).
/// </summary>
public class SaveSlotMenu : MonoBehaviour
{
    private const string MenuScene = "Menu";
    private const string GameScene = "Main";

    private const float TileHeight = 150f;
    private const float TileGap = 18f;
    private const float TileWidth = 1600f;
    private const float Left = 160f;

    private static readonly Color Dim = new Color(0f, 0f, 0f, 0.82f);
    private static readonly Color TileNormal = new Color(0f, 0f, 0f, 0.55f);
    private static readonly Color TileSelected = new Color(0.16f, 0.16f, 0.16f, 0.88f);
    private static readonly Color TextBright = new Color(0.85f, 0.85f, 0.85f, 1f);
    private static readonly Color TextMenu = new Color(0.67f, 0.67f, 0.67f, 1f);
    private static readonly Color TextDim = new Color(0.45f, 0.45f, 0.45f, 1f);
    private static readonly Color Accent = new Color(0.55f, 0.02f, 0.02f, 1f);

    private class Tile
    {
        public RectTransform Root;
        public Image Background;
        public Outline Border;
        public Image Marker;
        public RawImage Thumbnail;
        public TextMeshProUGUI Number, Chapter, Title, Location, PlayTime, Date, Empty;
        public bool HasSave;
    }

    private readonly List<Tile> _tiles = new();
    private readonly List<Texture2D> _thumbnails = new();

    private TMP_FontAsset _bodyFont, _titleFont;
    private Material _bodyMaterial, _titleMaterial;
    private readonly List<GameObject> _menuObjects = new();

    private CanvasGroup _panel;
    private CanvasGroup _confirm;
    private TextMeshProUGUI _confirmText;
    private Image _fade;
    private int _selected;
    private bool _open, _confirming, _leaving;

    // ── Instalação automática na cena do menu ────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach(scene);

    private static void Attach(Scene scene)
    {
        if (scene.name != MenuScene || FindAnyObjectByType<SaveSlotMenu>() != null) return;
        new GameObject("[SAVE SLOTS]").AddComponent<SaveSlotMenu>();
    }

    // ── Ciclo de vida ────────────────────────────────────────────────────────

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        HookMenuButtons();
        BuildUI();
    }

    private void OnDestroy()
    {
        foreach (var texture in _thumbnails) Destroy(texture);
        DOTween.Kill(this);
    }

    private void Update()
    {
        if (!_open || _leaving) return;

        if (_confirming)
        {
            if (Pressed(KeyCode.Return, KeyCode.KeypadEnter)) DeleteSelected();
            else if (Pressed(KeyCode.Escape, KeyCode.Backspace)) CloseConfirm();
            return;
        }

        if (Pressed(KeyCode.UpArrow, KeyCode.W)) Select((_selected + _tiles.Count - 1) % _tiles.Count);
        else if (Pressed(KeyCode.DownArrow, KeyCode.S)) Select((_selected + 1) % _tiles.Count);
        else if (Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space)) Confirm();
        else if (Pressed(KeyCode.Delete, KeyCode.X)) AskDelete();
        else if (Pressed(KeyCode.Escape, KeyCode.Backspace)) Close();
    }

    private static bool Pressed(params KeyCode[] keys)
    {
        foreach (var key in keys) if (Input.GetKeyDown(key)) return true;
        return false;
    }

    // ── Botões do menu original ──────────────────────────────────────────────

    private void HookMenuButtons()
    {
        TMP_Text playLabel = null;
        foreach (var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null) continue;
            string text = label.text.Trim().Trim('\'').Trim().ToLowerInvariant();

            if (text == "play")
            {
                playLabel = label;
                button.onClick.AddListener(Open);
                if (!_menuObjects.Contains(button.transform.parent.gameObject))
                    _menuObjects.Add(button.transform.parent.gameObject);
            }
            else if (text == "exit")
            {
                button.onClick.AddListener(Quit);
            }
        }

        TMP_Text title = null;
        foreach (var text in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
        {
            if (text.text.ToLowerInvariant().Contains("debt")) { title = text; break; }
        }
        if (title != null) _menuObjects.Add(title.gameObject);

        _bodyFont = playLabel != null ? playLabel.font : TMP_Settings.defaultFontAsset;
        _bodyMaterial = playLabel != null ? playLabel.fontSharedMaterial : null;
        _titleFont = title != null ? title.font : _bodyFont;
        _titleMaterial = title != null ? title.fontSharedMaterial : _bodyMaterial;

        if (playLabel == null) Debug.LogWarning("[SaveSlotMenu] Botão \"Play\" não encontrado no menu.");
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ── Abrir / fechar ───────────────────────────────────────────────────────

    public void Open()
    {
        if (_open || _leaving) return;
        _open = true;
        EventSystem.current?.SetSelectedGameObject(null);
        foreach (var go in _menuObjects) go.SetActive(false);

        Refresh();
        Select(FirstSelection(), instant: true);

        _panel.gameObject.SetActive(true);
        _panel.alpha = 0f;
        _panel.DOFade(1f, 0.25f).SetUpdate(true).SetId(this);
    }

    private void Close()
    {
        _open = false;
        _panel.DOFade(0f, 0.2f).SetUpdate(true).SetId(this).OnComplete(() =>
        {
            _panel.gameObject.SetActive(false);
            foreach (var go in _menuObjects) go.SetActive(true);
        });
    }

    // Começa no último slot usado, se tiver save; senão no primeiro com save; senão no 1.
    private int FirstSelection()
    {
        int current = Mathf.Clamp(SaveSlots.Current, 1, SaveSlots.Count) - 1;
        if (_tiles[current].HasSave) return current;
        for (int i = 0; i < _tiles.Count; i++) if (_tiles[i].HasSave) return i;
        return 0;
    }

    private void Confirm()
    {
        _leaving = true;
        SaveSlots.Current = _selected + 1;

        _fade.gameObject.SetActive(true);
        _fade.DOFade(1f, 0.6f).SetUpdate(true).SetId(this).OnComplete(() => SceneManager.LoadScene(GameScene));
    }

    // ── Apagar ───────────────────────────────────────────────────────────────

    private void AskDelete()
    {
        if (!_tiles[_selected].HasSave) return;
        _confirming = true;
        _confirmText.text = $"Delete the save in slot {_selected + 1:00}?";
        _confirm.gameObject.SetActive(true);
        _confirm.alpha = 0f;
        _confirm.DOFade(1f, 0.15f).SetUpdate(true).SetId(this);
    }

    private void CloseConfirm()
    {
        _confirming = false;
        _confirm.gameObject.SetActive(false);
    }

    private void DeleteSelected()
    {
        SaveSlots.Delete(_selected + 1);
        CloseConfirm();
        Refresh();
        Select(_selected, instant: true);
    }

    // ── Seleção ──────────────────────────────────────────────────────────────

    private void Select(int index, bool instant = false)
    {
        _selected = index;
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            bool on = i == index;

            tile.Background.color = on ? TileSelected : TileNormal;
            tile.Border.effectColor = on ? new Color(0.7f, 0.7f, 0.7f, 0.55f) : Color.clear;
            tile.Marker.enabled = on;
            tile.Number.color = on ? TextBright : TextDim;
            tile.Title.color = on ? TextBright : TextMenu;
            tile.Empty.color = on ? TextMenu : TextDim;

            // O selecionado anda um pouco pra direita, como no RE4.
            float x = Left + (on ? 18f : 0f);
            tile.Root.DOKill();
            if (instant) tile.Root.anchoredPosition = new Vector2(x, tile.Root.anchoredPosition.y);
            else tile.Root.DOAnchorPosX(x, 0.15f).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }

    // ── Conteúdo dos slots ───────────────────────────────────────────────────

    private void Refresh()
    {
        foreach (var texture in _thumbnails) Destroy(texture);
        _thumbnails.Clear();

        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            var data = SaveSlots.Read(i + 1);
            tile.HasSave = data != null;

            tile.Chapter.gameObject.SetActive(tile.HasSave);
            tile.Title.gameObject.SetActive(tile.HasSave);
            tile.Location.gameObject.SetActive(tile.HasSave);
            tile.PlayTime.gameObject.SetActive(tile.HasSave);
            tile.Date.gameObject.SetActive(tile.HasSave);
            tile.Empty.gameObject.SetActive(!tile.HasSave);
            tile.Thumbnail.texture = null;
            tile.Thumbnail.color = new Color(1f, 1f, 1f, 0f);

            if (!tile.HasSave) continue;

            SplitChapter(data, out string chapter, out string title);
            tile.Chapter.text = chapter;
            tile.Title.text = title;
            tile.Location.text = !string.IsNullOrEmpty(data.locationName) ? data.locationName : LocationFromTarget(data.lastTargetId);
            tile.PlayTime.text = "PLAY TIME   " + FormatTime(data.playTimeSeconds);
            tile.Date.text = data.savedAt.Length >= 16 ? data.savedAt.Substring(0, 16).Replace(" ", "   ") : data.savedAt;

            var thumbnail = LoadThumbnail(i + 1);
            if (thumbnail != null)
            {
                tile.Thumbnail.texture = thumbnail;
                tile.Thumbnail.color = Color.white;
            }
        }
    }

    private Texture2D LoadThumbnail(int slot)
    {
        string path = SaveSlots.ThumbnailFor(slot);
        if (!File.Exists(path)) return null;
        var texture = new Texture2D(2, 2);
        if (!texture.LoadImage(File.ReadAllBytes(path)))
        {
            Destroy(texture);
            return null;
        }
        _thumbnails.Add(texture);
        return texture;
    }

    // "5 - Find Cemetery" vira "CHAPTER 5" + "Find Cemetery".
    private static void SplitChapter(GameSaveData data, out string chapter, out string title)
    {
        string name = data.chapterName;
        if (string.IsNullOrEmpty(name))
        {
            chapter = $"CHAPTER {data.chapterIndex + 1}";
            title = "";
            return;
        }

        var match = Regex.Match(name, @"^\s*(\d+)\s*-\s*(.+)$");
        chapter = match.Success ? $"CHAPTER {match.Groups[1].Value}" : "";
        title = match.Success ? match.Groups[2].Value : name;
    }

    // Saves antigos não guardam o nome do lugar; o id do último ponto de chegada resolve.
    private static string LocationFromTarget(string targetId)
    {
        switch (targetId)
        {
            case "0": return "Corridor";
            case "1": return "Meeting Room";
            case "2": return "Bedroom";
            case "3": return "Cemetery";
            default: return "";
        }
    }

    private static string FormatTime(float seconds)
    {
        if (seconds <= 0f) return "--:--:--";
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
    }

    // ── Construção da UI ─────────────────────────────────────────────────────

    private void BuildUI()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var panel = Stretch(NewRect("Panel", transform));
        _panel = panel.gameObject.AddComponent<CanvasGroup>();
        AddImage(Stretch(NewRect("Dim", panel)), Dim, raycast: true);

        var header = Text("Header", panel, "LOAD GAME", _titleFont, _titleMaterial, 84f, new Color(0.62f, 0.62f, 0.62f, 1f), TextAlignmentOptions.BottomLeft);
        TopLeft(header.rectTransform, new Vector2(Left, -80f), new Vector2(1200f, 120f));
        header.characterSpacing = 6f;

        var rule = AddImage(NewRect("Rule", panel), new Color(0.45f, 0.45f, 0.45f, 0.6f));
        TopLeft(rule.rectTransform, new Vector2(Left, -208f), new Vector2(TileWidth, 2f));

        for (int i = 0; i < SaveSlots.Count; i++) _tiles.Add(BuildTile(panel, i));

        var footer = Text("Footer", panel, "[W/S] Select      [Enter] Confirm      [Del] Delete      [Esc] Back",
            _bodyFont, _bodyMaterial, 26f, TextDim, TextAlignmentOptions.Right);
        var footerRect = footer.rectTransform;
        footerRect.anchorMin = footerRect.anchorMax = footerRect.pivot = new Vector2(1f, 0f);
        footerRect.anchoredPosition = new Vector2(-Left, 60f);
        footerRect.sizeDelta = new Vector2(1600f, 40f);

        BuildConfirm(panel);

        _fade = AddImage(Stretch(NewRect("Fade", transform)), new Color(0f, 0f, 0f, 0f), raycast: true);
        _fade.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);
    }

    private Tile BuildTile(RectTransform parent, int index)
    {
        var tile = new Tile();
        tile.Root = NewRect($"Slot_{index + 1}", parent);
        TopLeft(tile.Root, new Vector2(Left, -235f - index * (TileHeight + TileGap)), new Vector2(TileWidth, TileHeight));

        tile.Background = AddImage(Stretch(NewRect("Background", tile.Root)), TileNormal, raycast: true);
        tile.Border = tile.Background.gameObject.AddComponent<Outline>();
        tile.Border.effectDistance = new Vector2(1.5f, -1.5f);

        // Clicar escolhe o slot, passar o mouse seleciona.
        var button = tile.Background.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => { if (!_confirming && !_leaving) { Select(index); Confirm(); } });
        var hover = tile.Background.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (!_confirming && !_leaving && _selected != index) Select(index); });
        hover.triggers.Add(enter);

        tile.Marker = AddImage(NewRect("Marker", tile.Root), Accent);
        var marker = tile.Marker.rectTransform;
        marker.anchorMin = new Vector2(0f, 0f);
        marker.anchorMax = new Vector2(0f, 1f);
        marker.pivot = new Vector2(0f, 0.5f);
        marker.sizeDelta = new Vector2(6f, 0f);

        tile.Number = Text("Number", tile.Root, $"{index + 1:00}", _bodyFont, _bodyMaterial, 46f, TextDim, TextAlignmentOptions.Center);
        Place(tile.Number.rectTransform, new Vector2(24f, 0f), new Vector2(80f, TileHeight));

        var frame = AddImage(NewRect("ThumbnailFrame", tile.Root), new Color(0.06f, 0.06f, 0.06f, 1f));
        Place(frame.rectTransform, new Vector2(120f, 0f), new Vector2(240f, 135f));
        tile.Thumbnail = NewRect("Thumbnail", frame.rectTransform).gameObject.AddComponent<RawImage>();
        Stretch(tile.Thumbnail.rectTransform);
        tile.Thumbnail.raycastTarget = false;

        tile.Chapter = Text("Chapter", tile.Root, "", _bodyFont, _bodyMaterial, 24f, TextDim, TextAlignmentOptions.Left);
        TopLeft(tile.Chapter.rectTransform, new Vector2(400f, -16f), new Vector2(600f, 34f));
        tile.Chapter.characterSpacing = 4f;

        tile.Title = Text("Title", tile.Root, "", _bodyFont, _bodyMaterial, 42f, TextMenu, TextAlignmentOptions.Left);
        TopLeft(tile.Title.rectTransform, new Vector2(400f, -48f), new Vector2(600f, 54f));

        tile.Location = Text("Location", tile.Root, "", _bodyFont, _bodyMaterial, 26f, TextDim, TextAlignmentOptions.Left);
        TopLeft(tile.Location.rectTransform, new Vector2(400f, -104f), new Vector2(600f, 34f));

        tile.PlayTime = Text("PlayTime", tile.Root, "", _bodyFont, _bodyMaterial, 26f, TextMenu, TextAlignmentOptions.Right);
        TopRight(tile.PlayTime.rectTransform, new Vector2(-36f, -38f), new Vector2(560f, 36f));

        tile.Date = Text("Date", tile.Root, "", _bodyFont, _bodyMaterial, 26f, TextDim, TextAlignmentOptions.Right);
        TopRight(tile.Date.rectTransform, new Vector2(-36f, -80f), new Vector2(560f, 36f));

        tile.Empty = Text("Empty", tile.Root, "NO DATA", _bodyFont, _bodyMaterial, 40f, TextDim, TextAlignmentOptions.Left);
        Place(tile.Empty.rectTransform, new Vector2(400f, 0f), new Vector2(800f, TileHeight));
        tile.Empty.characterSpacing = 8f;

        return tile;
    }

    private void BuildConfirm(RectTransform parent)
    {
        var root = Stretch(NewRect("Confirm", parent));
        _confirm = root.gameObject.AddComponent<CanvasGroup>();
        AddImage(Stretch(NewRect("Block", root)), new Color(0f, 0f, 0f, 0.6f), raycast: true);

        var box = AddImage(NewRect("Box", root), new Color(0.05f, 0.05f, 0.05f, 0.97f));
        box.rectTransform.sizeDelta = new Vector2(820f, 260f);
        box.gameObject.AddComponent<Outline>().effectColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);

        _confirmText = Text("Question", box.rectTransform, "", _bodyFont, _bodyMaterial, 34f, TextBright, TextAlignmentOptions.Center);
        _confirmText.rectTransform.anchoredPosition = new Vector2(0f, 40f);
        _confirmText.rectTransform.sizeDelta = new Vector2(760f, 60f);

        ConfirmButton(box.rectTransform, "DELETE", new Vector2(-150f, -60f), DeleteSelected, Accent);
        ConfirmButton(box.rectTransform, "CANCEL", new Vector2(150f, -60f), CloseConfirm, TextMenu);

        root.gameObject.SetActive(false);
    }

    private void ConfirmButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action, Color color)
    {
        var text = Text(label, parent, label, _bodyFont, _bodyMaterial, 32f, color, TextAlignmentOptions.Center);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = new Vector2(240f, 56f);
        text.raycastTarget = true;
        text.characterSpacing = 6f;
        var button = text.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void TopRight(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // Ancorado na esquerda, centralizado na altura.
    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Image AddImage(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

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
}
