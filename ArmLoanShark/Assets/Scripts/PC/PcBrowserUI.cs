using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Gerencia as páginas do browser do PC.
/// Cada página é um GameObject filho — o navegador faz fade entre elas.
/// Chame NavigateTo("pageId") por botões no inspector ou por código.
/// </summary>
public class PcBrowserUI : MonoBehaviour
{
    // ── Nested types ──────────────────────────────────────────────────────────
    [Serializable]
    public class BrowserPage
    {
        public string PageId;
        public GameObject Panel;
    }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Pages")]
    [SerializeField] private List<BrowserPage> _pages = new();
    [SerializeField] private string _startPageId = "home";

    [Header("Transition")]
    [SerializeField] private CanvasGroup _pageGroup;
    [SerializeField] private float _transitionDuration = 0.2f;

    [Header("Cemetery Found")]
    [Tooltip("Disparado uma única vez quando o cemitério é selecionado.")]
    [SerializeField] private UnityEvent _onCemeteryFound;

    // ── State ─────────────────────────────────────────────────────────────────
    private BrowserPage _current;
    private bool _cemeteryFound;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        foreach (var page in _pages)
            page.Panel.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Show()
    {
        NavigateTo(_startPageId);
    }

    public void Hide()
    {
        if (_current != null)
            _current.Panel.SetActive(false);
        _current = null;
    }

    /// <summary>Navega para uma página pelo ID. Use em botões no inspector.</summary>
    public void NavigateTo(string pageId)
    {
        var next = _pages.Find(p => p.PageId == pageId);
        if (next == null)
        {
            Debug.LogWarning($"[PcBrowserUI] Página '{pageId}' não encontrada.");
            return;
        }

        if (_pageGroup != null)
        {
            _pageGroup.DOKill();
            _pageGroup.DOFade(0f, _transitionDuration).OnComplete(() =>
            {
                SwapPage(next);
                _pageGroup.DOFade(1f, _transitionDuration);
            });
        }
        else
        {
            SwapPage(next);
        }
    }

    /// <summary>
    /// Chame este método pelo onClick de um botão quando o jogador selecionar o cemitério.
    /// Dispara _onCemeteryFound uma única vez e navega para a página de detalhes.
    /// </summary>
    public void SelectCemetery()
    {
        if (!_cemeteryFound)
        {
            _cemeteryFound = true;
            _onCemeteryFound?.Invoke();
        }

        NavigateTo("cemetery");
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void SwapPage(BrowserPage next)
    {
        if (_current != null)
            _current.Panel.SetActive(false);

        _current = next;
        _current.Panel.SetActive(true);
    }
}
