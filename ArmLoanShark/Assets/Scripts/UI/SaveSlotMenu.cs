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
/// Tela "Load Game" (no estilo do Resident Evil 4 Remake), aberta pelo Play do menu principal.
/// Slot vazio = jogo novo nele. Slot com save = continua. Del apaga (com confirmação).
/// </summary>
public class SaveSlotMenu : MenuPanel
{
    private const string GameScene = "Main";
    private const float TileHeight = 150f;
    private const float TileGap = 18f;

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

    private CanvasGroup _confirm;
    private TextMeshProUGUI _confirmText;
    private Image _fade;
    private int _selected;
    private bool _confirming, _leaving;

    protected override string Header => "LOAD GAME";
    protected override string Footer => "[W/S] Select      [Enter] Confirm      [Del] Delete      [Esc] Back";

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (var texture in _thumbnails) Destroy(texture);
        foreach (var tile in _tiles) tile.Root.DOKill();
    }

    private void Update()
    {
        if (!IsOpen || _leaving || JustOpened) return;

        if (_confirming)
        {
            if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter)) DeleteSelected();
            else if (MenuStyle.Pressed(KeyCode.Escape, KeyCode.Backspace)) CloseConfirm();
            return;
        }

        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W)) Select((_selected + _tiles.Count - 1) % _tiles.Count);
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S)) Select((_selected + 1) % _tiles.Count);
        else if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space)) Confirm();
        else if (MenuStyle.Pressed(KeyCode.Delete, KeyCode.X)) AskDelete();
        else if (MenuStyle.Pressed(KeyCode.Escape, KeyCode.Backspace)) Close();
    }

    public override void Open()
    {
        if (IsOpen) return;
        EventSystem.current?.SetSelectedGameObject(null);
        Refresh();
        Select(FirstSelection(), instant: true);
        base.Open();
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
        GameAudio.PlayUI(Sfx.UiClick, 0.7f);
        GameAudio.PlayUI(Sfx.TransitionOut, 0.55f);

        _fade.gameObject.SetActive(true);
        _fade.DOFade(1f, 0.6f).SetUpdate(true).OnComplete(() => SceneManager.LoadScene(GameScene));
    }

    // ── Apagar ───────────────────────────────────────────────────────────────

    private void AskDelete()
    {
        if (!_tiles[_selected].HasSave) return;
        _confirming = true;
        GameAudio.PlayUI(Sfx.Denied, 0.5f);
        _confirmText.text = $"Delete the save in slot {_selected + 1:00}?";
        _confirm.gameObject.SetActive(true);
        _confirm.alpha = 0f;
        _confirm.DOFade(1f, 0.15f).SetUpdate(true);
    }

    private void CloseConfirm()
    {
        _confirming = false;
        _confirm.gameObject.SetActive(false);
    }

    private void DeleteSelected()
    {
        SaveSlots.Delete(_selected + 1);
        GameAudio.PlayUI(Sfx.DirtRustle, 0.5f);
        CloseConfirm();
        Refresh();
        Select(_selected, instant: true);
    }

    // ── Seleção ──────────────────────────────────────────────────────────────

    private void Select(int index, bool instant = false)
    {
        if (!instant && index != _selected) GameAudio.PlayUI(Sfx.UiHover, 0.35f);
        _selected = index;
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            bool on = i == index;

            tile.Background.color = on ? MenuStyle.TileSelected : MenuStyle.TileNormal;
            tile.Border.effectColor = on ? MenuStyle.BorderSelected : Color.clear;
            tile.Marker.enabled = on;
            tile.Number.color = on ? MenuStyle.TextBright : MenuStyle.TextDim;
            tile.Title.color = on ? MenuStyle.TextBright : MenuStyle.TextMenu;
            tile.Empty.color = on ? MenuStyle.TextMenu : MenuStyle.TextDim;

            // O selecionado anda um pouco pra direita, como no RE4.
            float x = MenuStyle.Left + (on ? 18f : 0f);
            tile.Root.DOKill();
            if (instant) tile.Root.anchoredPosition = new Vector2(x, tile.Root.anchoredPosition.y);
            else tile.Root.DOAnchorPosX(x, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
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
        title = EnglishTitle(match.Success ? match.Groups[2].Value : name);
    }

    // Saves antigos guardaram o nome do capítulo em português (antes da tradução dos assets).
    private static string EnglishTitle(string title)
    {
        switch (title.Trim())
        {
            case "Acordando": return "Waking Up";
            case "A Porta Estranha": return "The Strange Door";
            default: return title;
        }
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

    protected override void BuildContent(RectTransform root)
    {
        for (int i = 0; i < SaveSlots.Count; i++) _tiles.Add(BuildTile(root, i));
        BuildConfirm(root);

        // Fica fora do Root pra não sumir junto quando a tela fecha.
        _fade = MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Fade", root.parent)), new Color(0f, 0f, 0f, 0f), raycast: true);
        _fade.gameObject.SetActive(false);
    }

    private Tile BuildTile(RectTransform parent, int index)
    {
        var tile = new Tile();
        tile.Root = MenuStyle.NewRect($"Slot_{index + 1}", parent);
        MenuStyle.TopLeft(tile.Root, new Vector2(MenuStyle.Left, MenuStyle.ContentTop - index * (TileHeight + TileGap)),
            new Vector2(MenuStyle.ContentWidth, TileHeight));

        tile.Background = MenuStyle.TileBackground(tile.Root, out tile.Border);

        // Clicar escolhe o slot, passar o mouse seleciona.
        var button = tile.Background.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => { if (!_confirming && !_leaving) { Select(index); Confirm(); } });
        var hover = tile.Background.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (!_confirming && !_leaving && _selected != index) Select(index); });
        hover.triggers.Add(enter);

        tile.Marker = MenuStyle.TileMarker(tile.Root);

        tile.Number = MenuStyle.Body("Number", tile.Root, $"{index + 1:00}", 46f, MenuStyle.TextDim, TextAlignmentOptions.Center);
        MenuStyle.MiddleLeft(tile.Number.rectTransform, new Vector2(24f, 0f), new Vector2(80f, TileHeight));

        var frame = MenuStyle.AddImage(MenuStyle.NewRect("ThumbnailFrame", tile.Root), new Color(0.06f, 0.06f, 0.06f, 1f));
        MenuStyle.MiddleLeft(frame.rectTransform, new Vector2(120f, 0f), new Vector2(240f, 135f));
        tile.Thumbnail = MenuStyle.NewRect("Thumbnail", frame.rectTransform).gameObject.AddComponent<RawImage>();
        MenuStyle.Stretch(tile.Thumbnail.rectTransform);
        tile.Thumbnail.raycastTarget = false;

        tile.Chapter = MenuStyle.Body("Chapter", tile.Root, "", 24f, MenuStyle.TextDim, TextAlignmentOptions.Left);
        MenuStyle.TopLeft(tile.Chapter.rectTransform, new Vector2(400f, -16f), new Vector2(600f, 34f));
        tile.Chapter.characterSpacing = 4f;

        tile.Title = MenuStyle.Body("Title", tile.Root, "", 42f, MenuStyle.TextMenu, TextAlignmentOptions.Left);
        MenuStyle.TopLeft(tile.Title.rectTransform, new Vector2(400f, -48f), new Vector2(600f, 54f));

        tile.Location = MenuStyle.Body("Location", tile.Root, "", 26f, MenuStyle.TextDim, TextAlignmentOptions.Left);
        MenuStyle.TopLeft(tile.Location.rectTransform, new Vector2(400f, -104f), new Vector2(600f, 34f));

        tile.PlayTime = MenuStyle.Body("PlayTime", tile.Root, "", 26f, MenuStyle.TextMenu, TextAlignmentOptions.Right);
        MenuStyle.TopRight(tile.PlayTime.rectTransform, new Vector2(-36f, -38f), new Vector2(560f, 36f));

        tile.Date = MenuStyle.Body("Date", tile.Root, "", 26f, MenuStyle.TextDim, TextAlignmentOptions.Right);
        MenuStyle.TopRight(tile.Date.rectTransform, new Vector2(-36f, -80f), new Vector2(560f, 36f));

        tile.Empty = MenuStyle.Body("Empty", tile.Root, "NO DATA", 40f, MenuStyle.TextDim, TextAlignmentOptions.Left);
        MenuStyle.MiddleLeft(tile.Empty.rectTransform, new Vector2(400f, 0f), new Vector2(800f, TileHeight));
        tile.Empty.characterSpacing = 8f;

        return tile;
    }

    private void BuildConfirm(RectTransform parent)
    {
        var root = MenuStyle.Stretch(MenuStyle.NewRect("Confirm", parent));
        _confirm = root.gameObject.AddComponent<CanvasGroup>();
        MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Block", root)), new Color(0f, 0f, 0f, 0.6f), raycast: true);

        var box = MenuStyle.AddImage(MenuStyle.NewRect("Box", root), new Color(0.05f, 0.05f, 0.05f, 0.97f));
        box.rectTransform.sizeDelta = new Vector2(820f, 260f);
        box.gameObject.AddComponent<Outline>().effectColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);

        _confirmText = MenuStyle.Body("Question", box.rectTransform, "", 34f, MenuStyle.TextBright, TextAlignmentOptions.Center);
        _confirmText.rectTransform.anchoredPosition = new Vector2(0f, 40f);
        _confirmText.rectTransform.sizeDelta = new Vector2(760f, 60f);

        ConfirmButton(box.rectTransform, "DELETE", new Vector2(-150f, -60f), DeleteSelected, MenuStyle.Accent);
        ConfirmButton(box.rectTransform, "CANCEL", new Vector2(150f, -60f), CloseConfirm, MenuStyle.TextMenu);

        root.gameObject.SetActive(false);
    }

    private static void ConfirmButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action, Color color)
    {
        var text = MenuStyle.Body(label, parent, label, 32f, color, TextAlignmentOptions.Center);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = new Vector2(240f, 56f);
        text.raycastTarget = true;
        text.characterSpacing = 6f;
        var button = text.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
    }
}
