using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// Base das telas do menu principal (Load Game, Options, Credits): fundo escurecido, título grande
/// com linha embaixo, rodapé com os comandos e fade de abrir/fechar.
/// </summary>
public abstract class MenuPanel : MonoBehaviour
{
    protected RectTransform Root;
    private CanvasGroup _group;
    private int _openedFrame = -1;

    public bool IsOpen { get; private set; }
    public event Action Closed;

    protected abstract string Header { get; }
    protected abstract string Footer { get; }
    protected abstract void BuildContent(RectTransform root);

    /// <summary>True no frame em que a tela abriu (a tecla que abriu não deve acionar nada aqui dentro).</summary>
    protected bool JustOpened => Time.frameCount == _openedFrame;

    public void Build(RectTransform canvas)
    {
        Root = MenuStyle.Stretch(MenuStyle.NewRect(GetType().Name, canvas));
        _group = Root.gameObject.AddComponent<CanvasGroup>();
        MenuStyle.AddImage(MenuStyle.Stretch(MenuStyle.NewRect("Dim", Root)), MenuStyle.Dim, raycast: true);

        var header = MenuStyle.Title("Header", Root, Header, 84f, MenuStyle.HeaderColor, TextAlignmentOptions.BottomLeft);
        MenuStyle.TopLeft(header.rectTransform, new Vector2(MenuStyle.Left, -80f), new Vector2(1200f, 120f));
        header.characterSpacing = 6f;

        var rule = MenuStyle.AddImage(MenuStyle.NewRect("Rule", Root), new Color(0.45f, 0.45f, 0.45f, 0.6f));
        MenuStyle.TopLeft(rule.rectTransform, new Vector2(MenuStyle.Left, -208f), new Vector2(MenuStyle.ContentWidth, 2f));

        var footer = MenuStyle.Body("Footer", Root, Footer, 26f, MenuStyle.TextDim, TextAlignmentOptions.Right);
        var footerRect = footer.rectTransform;
        footerRect.anchorMin = footerRect.anchorMax = footerRect.pivot = new Vector2(1f, 0f);
        footerRect.anchoredPosition = new Vector2(-MenuStyle.Left, 60f);
        footerRect.sizeDelta = new Vector2(MenuStyle.ContentWidth, 40f);

        BuildContent(Root);
        Root.gameObject.SetActive(false);
    }

    public virtual void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        _openedFrame = Time.frameCount;
        GameAudio.PlayUI(Sfx.UiOpen, 0.45f);

        Root.gameObject.SetActive(true);
        _group.DOKill();
        _group.alpha = 0f;
        _group.DOFade(1f, 0.3f).SetEase(Ease.OutQuad).SetUpdate(true);
        Root.anchoredPosition = new Vector2(0f, -12f);
        Root.DOAnchorPosY(0f, 0.35f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    public virtual void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        GameAudio.PlayUI(Sfx.UiBack, 0.5f);

        _group.DOKill();
        _group.DOFade(0f, 0.22f).SetEase(Ease.InQuad).SetUpdate(true).OnComplete(() =>
        {
            Root.gameObject.SetActive(false);
            Closed?.Invoke();
        });
    }

    protected virtual void OnDestroy()
    {
        if (_group != null) _group.DOKill();
        if (Root != null) Root.DOKill();
    }
}
