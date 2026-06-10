using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Gerencia as páginas do browser do PC.
/// Cada página tem seu painel e sua lista de botões navegáveis.
/// Use NavigateTo("pageId") em botões no inspector para trocar de página.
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

    [Header("Navigation")]
    [SerializeField] private PcButtonNavigator _navigator;

    [Header("Cemetery Found")]
    [Tooltip("Disparado uma única vez quando o cemitério é selecionado.")]
    [SerializeField] private UnityEvent _onCemeteryFound;

    // ── State ─────────────────────────────────────────────────────────────────
    private BrowserPage _current;
    private bool _cemeteryFound;
    private bool _transitioning;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        foreach (var page in _pages)
            page.Panel.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Show()
    {
        _cemeteryFound = false;
        NavigateTo(_startPageId);
    }

    public void Hide()
    {
        if (_current != null)
        {
            _current.Panel.GetComponentInChildren<IPcPageBehaviour>()?.OnHide();
            _current.Panel.SetActive(false);
        }
        _navigator?.Clear();
        _current = null;
    }

    /// <summary>Navega para uma página pelo ID. Conecte em botões no inspector.</summary>
    public void NavigateTo(string pageId)
    {
        if (_transitioning) return;

        var next = _pages.Find(p => p.PageId == pageId);
        if (next == null)
        {
            Debug.LogWarning($"[PcBrowserUI] Página '{pageId}' não encontrada.");
            return;
        }

        if (_pageGroup != null)
        {
            _transitioning = true;
            _navigator?.Clear();

            _pageGroup.DOKill();
            _pageGroup.DOFade(0f, _transitionDuration).OnComplete(() =>
            {
                SwapPage(next);
                _pageGroup.DOFade(1f, _transitionDuration).OnComplete(() => _transitioning = false);
            });
        }
        else
        {
            SwapPage(next);
        }
    }

    /// <summary>
    /// Chame no onClick de um botão quando o jogador selecionar o cemitério.
    /// Navega para a página "cemetery" e dispara _onCemeteryFound uma única vez.
    /// </summary>
    public void SelectCemetery()
    {
        NavigateTo("cemetery");

        if (!_cemeteryFound)
        {
            _cemeteryFound = true;
            _onCemeteryFound?.Invoke();
        }
    }

    // ── Private ───────────────────────────────────────────────────────────────

    private void SwapPage(BrowserPage next)
    {
        if (_current != null)
        {
            // Notifica a página atual antes de ocultá-la
            _current.Panel.GetComponentInChildren<IPcPageBehaviour>()?.OnHide();
            _current.Panel.SetActive(false);
        }

        _current = next;
        _current.Panel.SetActive(true);

        var pageBehaviour = _current.Panel.GetComponentInChildren<IPcPageBehaviour>();
        if (pageBehaviour != null)
        {
            // A página assume o controle de input — navigator será pausado por ela
            pageBehaviour.OnShow();
        }
        else
        {
            // Página normal: navigator auto-coleta botões do painel
            var buttons = new List<Button>(_current.Panel.GetComponentsInChildren<Button>());
            _navigator?.SetButtons(buttons);
        }
    }
}
