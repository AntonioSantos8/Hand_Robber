using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Navegação de uma página "app" do PC (mail, banco): lista com seleção, leitor opcional e voltar.
/// Cima/baixo (ou W/S) escolhe, Enter (ou direita) abre, esquerda/Backspace volta. O mouse também
/// funciona (passar por cima escolhe, clicar abre/fecha). Montada e preenchida pelo PcScreenTheme.
/// </summary>
[DisallowMultipleComponent]
public class PcAppPage : MonoBehaviour, IPcPageBehaviour
{
    public class Item
    {
        public RectTransform Rect;
        public Image Background;
        public Image Marker;
    }

    public static readonly Color ItemNormal = new(0.11f, 0.11f, 0.12f, 1f);
    public static readonly Color ItemSelected = new(0.42f, 0.05f, 0.04f, 1f);

    private PcBrowserUI _browser;
    private PcButtonNavigator _navigator;
    private readonly List<Item> _items = new();
    private GameObject _list;
    private GameObject _reader;
    private Action<int> _fillReader;
    private string _listHint = "";
    private string _readerHint = "";

    private int _index;
    private bool _reading;
    private bool _active;
    private Vector2 _lastMouse;

    /// <summary>Texto da barra de teclas para o estado atual da página.</summary>
    public string Hint => _reading ? _readerHint : _listHint;

    public void Setup(PcBrowserUI browser, List<Item> items, GameObject list, GameObject reader,
                      Action<int> fillReader, string listHint, string readerHint)
    {
        _browser = browser;
        _navigator = browser != null ? browser.Navigator : null;
        _items.Clear();
        if (items != null) _items.AddRange(items);
        _list = list;
        _reader = reader;
        _fillReader = fillReader;
        _listHint = listHint;
        _readerHint = readerHint;
        CloseReader();
    }

    public void OnShow()
    {
        _active = true;
        _navigator?.Pause();
        CloseReader();
        Select(0);
    }

    public void OnHide()
    {
        _active = false;
        _navigator?.Resume();
    }

    private void Update()
    {
        if (!_active) return;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Paused) return;

        if (_reading)
        {
            if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.LeftArrow, KeyCode.A, KeyCode.Backspace)
                || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                CloseReader();
            return;
        }

        if (MenuStyle.Pressed(KeyCode.UpArrow, KeyCode.W)) Select(_index - 1);
        else if (MenuStyle.Pressed(KeyCode.DownArrow, KeyCode.S)) Select(_index + 1);
        else if (MenuStyle.Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.RightArrow, KeyCode.D)) Open();
        else if (MenuStyle.Pressed(KeyCode.LeftArrow, KeyCode.A, KeyCode.Backspace) || Input.GetMouseButtonDown(1)) Back();
        else UpdatePointer();
    }

    private void UpdatePointer()
    {
        bool click = Input.GetMouseButtonDown(0);
        Vector2 mouse = Input.mousePosition;
        bool moved = mouse != _lastMouse;
        _lastMouse = mouse;
        // Mouse parado não rouba a seleção de quem está usando o teclado.
        if (!moved && !click) return;

        for (int i = 0; i < _items.Count; i++)
        {
            if (!PcScreenTheme.PointerOver(_items[i].Rect)) continue;
            if (i != _index) Select(i);
            if (click) Open();
            return;
        }
    }

    private void Select(int index)
    {
        if (_items.Count == 0) return;
        _index = (index + _items.Count) % _items.Count;
        for (int i = 0; i < _items.Count; i++)
        {
            bool on = i == _index;
            if (_items[i].Background != null) _items[i].Background.color = on ? ItemSelected : ItemNormal;
            if (_items[i].Marker != null) _items[i].Marker.enabled = on;
        }
    }

    private void Open()
    {
        // Sem leitor (banco), Enter só volta pra área de trabalho.
        if (_reader == null || _items.Count == 0)
        {
            Back();
            return;
        }

        _fillReader?.Invoke(_index);
        _reading = true;
        if (_list != null) _list.SetActive(false);
        _reader.SetActive(true);
    }

    private void CloseReader()
    {
        _reading = false;
        if (_reader != null) _reader.SetActive(false);
        if (_list != null) _list.SetActive(true);
    }

    private void Back()
    {
        if (_browser != null) _browser.NavigateTo(_browser.StartPageId);
    }
}
