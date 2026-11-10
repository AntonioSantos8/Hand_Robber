using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animações de um botão de texto do menu: no hover clareia, anda pra direita, espaça as letras e
/// uma linha cinza cresce na frente; no clique dá um "aperto"; entra e sai deslizando.
/// Usado pelo menu inicial e pelo menu de pause, então os dois se comportam igual.
/// </summary>
public class MenuButtonFx
{
    private const float HoverShift = 22f;
    private const float LineWidth = 36f;

    public readonly RectTransform Rect;
    public readonly CanvasGroup Group;
    public readonly TMP_Text Label;
    public Vector2 BasePosition;

    private readonly Image _line;
    private readonly RectTransform _labelRect;
    private readonly float _baseSpacing;
    private readonly Color _baseColor;
    private bool _highlighted;

    public MenuButtonFx(RectTransform rect, TMP_Text label)
    {
        Rect = rect;
        Label = label;
        _labelRect = label.rectTransform;
        Group = rect.GetComponent<CanvasGroup>();
        if (Group == null) Group = rect.gameObject.AddComponent<CanvasGroup>();

        BasePosition = rect.anchoredPosition;
        _baseSpacing = label.characterSpacing;
        _baseColor = label.color;

        _line = MenuStyle.AddImage(MenuStyle.NewRect("HoverLine", rect), MenuStyle.HoverLine);
        var line = _line.rectTransform;
        line.anchorMin = line.anchorMax = new Vector2(0f, 0.5f);
        line.pivot = new Vector2(1f, 0.5f);
        line.anchoredPosition = new Vector2(-16f, 0f);
        line.sizeDelta = new Vector2(0f, 3f);
    }

    public void SetHighlighted(bool on)
    {
        // Som só quando o destaque muda (os menus chamam isso pra todos os botões a cada troca).
        if (on && !_highlighted) GameAudio.PlayUI(Sfx.UiHover, 0.35f);
        _highlighted = on;

        Rect.DOKill();
        Rect.DOAnchorPosX(BasePosition.x + (on ? HoverShift : 0f), 0.35f).SetEase(Ease.OutCubic).SetUpdate(true);

        Label.DOKill();
        Label.DOColor(on ? MenuStyle.TextBright : _baseColor, 0.3f).SetEase(Ease.OutQuad).SetUpdate(true);
        var label = Label;
        DOTween.To(() => label.characterSpacing, v => label.characterSpacing = v, _baseSpacing + (on ? 4f : 0f), 0.35f)
            .SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(label);

        _line.rectTransform.DOKill();
        _line.rectTransform.DOSizeDelta(new Vector2(on ? LineWidth : 0f, 3f), 0.35f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    /// <summary>Volta pro normal na hora, sem mexer na posição.</summary>
    public void ResetHighlight()
    {
        _highlighted = false;
        Label.DOKill();
        Label.color = _baseColor;
        Label.characterSpacing = _baseSpacing;
        _line.rectTransform.DOKill();
        _line.rectTransform.sizeDelta = new Vector2(0f, 3f);
    }

    public void Press()
    {
        GameAudio.PlayUI(Sfx.UiClick, 0.6f);
        _labelRect.DOKill(true);
        _labelRect.DOPunchScale(Vector3.one * -0.08f, 0.22f, 8, 0.6f).SetUpdate(true);
    }

    /// <summary>Entra deslizando da esquerda e aparecendo.</summary>
    public void Enter(float delay)
    {
        Group.DOKill();
        Rect.DOKill();
        ResetHighlight();
        Group.alpha = 0f;
        Group.blocksRaycasts = true;
        Rect.anchoredPosition = BasePosition - new Vector2(40f, 0f);
        Group.DOFade(1f, 0.45f).SetDelay(delay).SetEase(Ease.OutQuad).SetUpdate(true);
        Rect.DOAnchorPos(BasePosition, 0.55f).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    public void Exit()
    {
        Group.DOKill();
        Rect.DOKill();
        Group.blocksRaycasts = false;
        Group.DOFade(0f, 0.2f).SetUpdate(true);
        Rect.DOAnchorPosX(BasePosition.x - 30f, 0.25f).SetEase(Ease.InQuad).SetUpdate(true);
    }

    // Só mata as animações; não toca nos objetos, que podem já ter sido destruídos na troca de cena.
    public void Kill()
    {
        DOTween.Kill(Rect);
        DOTween.Kill(Group);
        DOTween.Kill(Label);
        DOTween.Kill(_labelRect);
        if (_line != null) DOTween.Kill(_line.rectTransform);
    }
}
