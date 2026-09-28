using DG.Tweening;
using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public class PcController : MonoBehaviour, IInteractable
{
    public enum PcState { Off, On, InSession }

    public PcState CurrentState { get; private set; } = PcState.Off;
    public bool IsPoweredOn => CurrentState != PcState.Off;

    public void RestorePoweredOn(bool poweredOn)
    {
        CurrentState = poweredOn ? PcState.On : PcState.Off;
        if (_screen != null) _screen.SetActive(poweredOn);
        if (_statusText != null) _statusText.text = "";
        if (_pcVirtualCamera != null) _pcVirtualCamera.Priority = 0;
        SetBrowserVisible(false, instant: true);
    }

    [Header("Screen")]
    [SerializeField] private GameObject _screen;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private float _bootDuration = 1f;

    [Header("Camera")]
    [SerializeField] private CinemachineCamera _pcVirtualCamera;
    [SerializeField] private int _pcCamActivePriority = 20;

    [Header("Browser UI")]
    [SerializeField] private PcBrowserUI _browserUI;
    [SerializeField] private CanvasGroup _browserCanvasGroup;
    [SerializeField] private float _uiFadeDuration = 0.4f;
    [SerializeField] private GameObject initialButtons;

    [Header("Player")]
    [SerializeField] private PlayerController _player;

    public string InteractionLabel => CurrentState == PcState.Off ? "Ligar PC" : "Desligar PC";
    public bool CanInteract => CurrentState != PcState.InSession;

    private void Start()
    {
        _screen.SetActive(false);
        SetBrowserVisible(false, instant: true);

        if (_pcVirtualCamera != null)
            _pcVirtualCamera.Priority = 0;
    }

    private void OnDisable()
    {
        if (_browserCanvasGroup != null) _browserCanvasGroup.DOKill();
    }

    private void Update()
    {
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Paused) return;
        if (CurrentState == PcState.InSession && Input.GetKeyDown(KeyCode.Space))
            ExitSession();
    }

    public void Interact()
    {
        if (!CanInteract) return;
        if (CurrentState == PcState.Off) TurnOn();
        else TurnOff();
    }

    public void OnFocus() { }
    public void OnLoseFocus() { }

    public void TurnOn()
    {
        if (CurrentState != PcState.Off) return;
        CurrentState = PcState.On;
        StartCoroutine(BootRoutine());
    }

    public void TurnOff()
    {
        if (CurrentState != PcState.On) return;
        CurrentState = PcState.Off;
        StartCoroutine(ShutdownRoutine());
    }

    public void EnterSession()
    {
        if (CurrentState == PcState.InSession) return;

        if (CurrentState == PcState.Off)
            TurnOn();

        CurrentState = PcState.InSession;

        GameDirector.Instance.SetState(GameState.Cutscene);
        _player.UnlockCursor();

        if (_pcVirtualCamera != null)
            _pcVirtualCamera.Priority = _pcCamActivePriority;

        SetBrowserVisible(true, instant: false);
        _browserUI?.Show();
    }

    public void ExitSession()
    {
        if (CurrentState != PcState.InSession) return;
        CurrentState = PcState.On;

        if (_pcVirtualCamera != null)
            _pcVirtualCamera.Priority = 0;

        SetBrowserVisible(false, instant: false);
        _browserUI?.Hide();

        GameDirector.Instance.SetState(GameState.Exploring);
    }

    private void SetBrowserVisible(bool visible, bool instant)
    {
        if (_browserCanvasGroup == null) return;

        _browserCanvasGroup.DOKill();

        float target = visible ? 1f : 0f;

        if (instant)
        {
            _browserCanvasGroup.alpha = target;
        }
        else
        {
            _browserCanvasGroup.DOFade(target, _uiFadeDuration)
                .SetEase(visible ? Ease.OutQuad : Ease.InQuad);
        }
        initialButtons.SetActive(visible);
        _browserCanvasGroup.interactable = visible;
        _browserCanvasGroup.blocksRaycasts = visible;
    }

    private IEnumerator BootRoutine()
    {
        _screen.SetActive(true);
        if (_statusText != null)
        {
            _statusText.text = "Iniciando...";
            yield return new WaitForSeconds(_bootDuration);
            _statusText.text = "";
        }
    }

    private IEnumerator ShutdownRoutine()
    {
        if (_statusText != null)
            _statusText.text = "Desligando...";
        yield return new WaitForSeconds(0.5f);
        _screen.SetActive(false);
        if (_statusText != null)
            _statusText.text = "";
    }
}
