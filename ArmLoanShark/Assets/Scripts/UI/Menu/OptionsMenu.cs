using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Tela Options do menu principal. As mudanças valem na hora e ficam salvas (GameOptions).</summary>
public class OptionsMenu : MenuPanel
{
    private const float RowHeight = 84f;
    private const float RowGap = 12f;

    private class Row
    {
        public RectTransform Root;
        public Image Background;
        public Outline Border;
        public Image Marker;
        public TextMeshProUGUI Label, Value, Left, Right;
        public Func<string> Read;
        public Action<int> Change;
    }

    private readonly List<Row> _rows = new();
    private int _selected;

    protected override string Header => "OPTIONS";
    protected override string Footer => "[W/S] Select      [A/D] Change      [Esc] Back";

    protected override void BuildContent(RectTransform root)
    {
        AddRow(root, "Master Volume", () => $"{Mathf.RoundToInt(GameOptions.MasterVolume * 100f)}%",
            step => GameOptions.SetVolume(Mathf.Round((GameOptions.MasterVolume + step * 0.1f) * 10f) / 10f));
        AddRow(root, "Mouse Sensitivity", () => $"{GameOptions.MouseSensitivity:0.00}x",
            step => GameOptions.SetSensitivity(GameOptions.MouseSensitivity + step * 0.25f));
        AddRow(root, "Invert Mouse Y", () => OnOff(GameOptions.InvertY), _ => GameOptions.SetInvertY(!GameOptions.InvertY));
        AddRow(root, "Display Mode", () => GameOptions.Fullscreen ? "Fullscreen" : "Windowed",
            _ => GameOptions.SetFullscreen(!GameOptions.Fullscreen));
        AddRow(root, "Graphics Quality", () => QualitySettings.names[GameOptions.Quality],
            step => GameOptions.SetQuality((GameOptions.Quality + step + QualitySettings.names.Length) % QualitySettings.names.Length));
        AddRow(root, "V-Sync", () => OnOff(GameOptions.VSync), _ => GameOptions.SetVSync(!GameOptions.VSync));
        AddRow(root, "Reset to Default", null, _ => GameOptions.ResetToDefaults());
    }

    private static string OnOff(bool value) => value ? "On" : "Off";

    public override void Open()
    {
        if (IsOpen) return;
        EventSystem.current?.SetSelectedGameObject(null);
        RefreshValues();
        Select(0, instant: true);
        base.Open();
    }

    private void Update()
    {
        if (!IsOpen || JustOpened) return;

        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W)) Select((_selected + _rows.Count - 1) % _rows.Count);
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S)) Select((_selected + 1) % _rows.Count);
        else if (MenuStyle.Pressed(KeyCode.LeftArrow, KeyCode.A)) Change(_selected, -1);
        else if (MenuStyle.Pressed(KeyCode.RightArrow, KeyCode.D, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space)) Change(_selected, 1);
        else if (MenuStyle.Pressed(KeyCode.Escape, KeyCode.Backspace)) Close();
    }

    private void Change(int index, int step)
    {
        var row = _rows[index];
        row.Change(step);
        GameAudio.PlayUI(Sfx.UiClick, 0.5f);
        RefreshValues();

        var punched = row.Value.gameObject.activeSelf ? row.Value.rectTransform : row.Label.rectTransform;
        punched.DOKill(true);
        punched.DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.6f).SetUpdate(true);
    }

    private void RefreshValues()
    {
        foreach (var row in _rows)
        {
            if (row.Read != null) row.Value.text = row.Read();
        }
    }

    private void Select(int index, bool instant = false)
    {
        if (!instant && index != _selected) GameAudio.PlayUI(Sfx.UiHover, 0.35f);
        _selected = index;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            bool on = i == index;
            row.Background.color = on ? MenuStyle.TileSelected : MenuStyle.TileNormal;
            row.Border.effectColor = on ? MenuStyle.BorderSelected : Color.clear;
            row.Marker.enabled = on;
            row.Label.color = on ? MenuStyle.TextBright : MenuStyle.TextMenu;
            row.Value.color = on ? MenuStyle.TextBright : MenuStyle.TextMenu;
            row.Left.color = row.Right.color = on ? MenuStyle.Accent : new Color(0f, 0f, 0f, 0f);

            float x = MenuStyle.Left + (on ? 18f : 0f);
            row.Root.DOKill();
            if (instant) row.Root.anchoredPosition = new Vector2(x, row.Root.anchoredPosition.y);
            else row.Root.DOAnchorPosX(x, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
    }

    private void AddRow(RectTransform parent, string label, Func<string> read, Action<int> change)
    {
        int index = _rows.Count;
        var row = new Row { Read = read, Change = change };
        row.Root = MenuStyle.NewRect(label, parent);
        MenuStyle.TopLeft(row.Root, new Vector2(MenuStyle.Left, MenuStyle.ContentTop - index * (RowHeight + RowGap)),
            new Vector2(MenuStyle.ContentWidth, RowHeight));

        row.Background = MenuStyle.TileBackground(row.Root, out row.Border);
        var button = row.Background.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => { Select(index); Change(index, 1); });
        Hover(row.Background.gameObject, index);

        row.Marker = MenuStyle.TileMarker(row.Root);

        row.Label = MenuStyle.Body("Label", row.Root, label, 36f, MenuStyle.TextMenu, TextAlignmentOptions.Left);
        MenuStyle.MiddleLeft(row.Label.rectTransform, new Vector2(48f, 0f), new Vector2(800f, RowHeight));
        row.Label.characterSpacing = 3f;

        row.Value = MenuStyle.Body("Value", row.Root, "", 34f, MenuStyle.TextMenu, TextAlignmentOptions.Center);
        MenuStyle.MiddleRight(row.Value.rectTransform, new Vector2(-110f, 0f), new Vector2(360f, RowHeight));
        row.Value.gameObject.SetActive(read != null);

        row.Left = Arrow(row.Root, "<", new Vector2(-470f, 0f), () => { Select(index); Change(index, -1); });
        row.Right = Arrow(row.Root, ">", new Vector2(-40f, 0f), () => { Select(index); Change(index, 1); });
        row.Left.gameObject.SetActive(read != null);
        row.Right.gameObject.SetActive(read != null);

        _rows.Add(row);
    }

    private TextMeshProUGUI Arrow(RectTransform parent, string symbol, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        var arrow = MenuStyle.Body(symbol, parent, symbol, 40f, MenuStyle.Accent, TextAlignmentOptions.Center);
        MenuStyle.MiddleRight(arrow.rectTransform, position, new Vector2(70f, RowHeight));
        arrow.raycastTarget = true;
        var button = arrow.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        return arrow;
    }

    private void Hover(GameObject target, int index)
    {
        var trigger = target.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (IsOpen && _selected != index) Select(index); });
        trigger.triggers.Add(enter);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (var row in _rows) row.Root.DOKill();
    }
}
