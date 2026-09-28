using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PcBrowserUI : MonoBehaviour
{
    [Serializable]
    public class BrowserPage
    {
        public string PageId;
        public GameObject Panel;
    }

    [Header("Pages")]
    [SerializeField] private List<BrowserPage> _pages = new();
    [SerializeField] private string _startPageId = "home";

    [Header("Transition")]
    [SerializeField] private CanvasGroup _pageGroup;
    [SerializeField] private float _transitionDuration = 0.2f;

    [Header("Navigation")]
    [SerializeField] private PcButtonNavigator _navigator;

    [Header("Cemetery Found")]
    [SerializeField] private UnityEvent _onCemeteryFound;
    private BrowserPage _current;
    private bool _cemeteryFound;
    public bool IsCemeteryFound => _cemeteryFound;
    public void RestoreCemeteryFound(bool found) => _cemeteryFound = found;
    private bool _transitioning;

    private void Awake()
    {
        foreach (var page in _pages)
            page.Panel.SetActive(false);
    }

    private void OnDisable()
    {
        if (_pageGroup != null) _pageGroup.DOKill();
        _transitioning = false;
    }

    public void Show()
    {
        NavigateTo(_cemeteryFound ? "DeepWeb" : _startPageId);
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

    public void SelectCemetery()
    {
        NavigateTo("DeepWeb");

        if (!_cemeteryFound)
        {
            _cemeteryFound = true;
            _onCemeteryFound?.Invoke();
        }
    }

    private void SwapPage(BrowserPage next)
    {
        if (_current != null)
        {
            _current.Panel.GetComponentInChildren<IPcPageBehaviour>()?.OnHide();
            _current.Panel.SetActive(false);
        }

        _current = next;
        _current.Panel.SetActive(true);

        var pageBehaviour = _current.Panel.GetComponentInChildren<IPcPageBehaviour>();
        if (pageBehaviour != null)
        {
            pageBehaviour.OnShow();
        }
        else
        {
            var buttons = new List<Button>(_current.Panel.GetComponentsInChildren<Button>());
            _navigator?.SetButtons(buttons);
        }
    }
}
