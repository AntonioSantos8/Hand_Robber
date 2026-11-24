using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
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
    [Tooltip("Só na hora em que o jogador acha o cemitério (ex.: avançar a narrativa). NÃO roda no load.")]
    [SerializeField] private UnityEvent _onCemeteryFound;
    [Tooltip("Estado do mundo com o cemitério já achado (ex.: ligar o colisor da porta). Roda ao achar E ao carregar um save " +
             "em que ele já foi achado, porque o save não guarda componentes ligados/desligados.")]
    [SerializeField] private UnityEvent _cemeteryFoundState;
    private BrowserPage _current;
    private bool _cemeteryFound;
    public bool IsCemeteryFound => _cemeteryFound;

    public void RestoreCemeteryFound(bool found)
    {
        _cemeteryFound = found;
        if (found) _cemeteryFoundState?.Invoke();
    }
    private bool _transitioning;

    public IReadOnlyList<BrowserPage> Pages => _pages;
    public string StartPageId => _startPageId;
    public string CurrentPageId => _current != null ? _current.PageId : null;
    public PcButtonNavigator Navigator => _navigator;

    /// <summary>Página que acabou de aparecer (null quando o navegador é escondido).</summary>
    public event Action<string> PageChanged;

    private void Awake()
    {
        foreach (var page in _pages)
            page.Panel.SetActive(false);

        // O visual da tela fica no PcScreenTheme; se ninguém colocou ele no Canvas, entra o padrão.
        if (GetComponent<PcScreenTheme>() == null)
            gameObject.AddComponent<PcScreenTheme>();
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
        PageChanged?.Invoke(null);
    }

    public void NavigateTo(string pageId)
    {
        Debug.Log($"[PC] {name} ({transform.parent?.name}): NavigateTo('{pageId}') transitioning={_transitioning} current='{CurrentPageId}'");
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
            _cemeteryFoundState?.Invoke();
            _onCemeteryFound?.Invoke();
        }
    }

    // O SelectButtonMang seleciona um botão no EventSystem da cena assim que a página aparece; com ele
    // selecionado, o Enter "apertava" esse botão (sempre o MAIL). O PC é navegado pelo PcButtonNavigator.
    private void ReleaseEventSystem()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return;
        if (eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
            eventSystem.SetSelectedGameObject(null);
    }

    private void SwapPage(BrowserPage next)
    {
        if (_current != null)
        {
            _current.Panel.GetComponentInChildren<IPcPageBehaviour>()?.OnHide();
            _current.Panel.SetActive(false);
        }

        // A página inicial também é a tela "ligada" do PcController, então pode estar acesa fora do navegador.
        foreach (var page in _pages)
        {
            if (page != next && page.Panel.activeSelf)
                page.Panel.SetActive(false);
        }

        _current = next;
        Debug.Log($"[PC] {name}: SwapPage -> '{next.PageId}' ({next.Panel.name})");
        _current.Panel.SetActive(true);
        ReleaseEventSystem();
        PageChanged?.Invoke(_current.PageId);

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
