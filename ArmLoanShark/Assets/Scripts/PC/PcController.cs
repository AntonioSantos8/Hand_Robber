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
    public TMP_Text StatusText => _statusText;

    public void RestorePoweredOn(bool poweredOn)
    {
        StopPowerRoutine();
        CurrentState = poweredOn ? PcState.On : PcState.Off;
        if (_screen != null) _screen.SetActive(poweredOn);
        if (_statusText != null) _statusText.text = "";
        if (_pcVirtualCamera != null) _pcVirtualCamera.Priority = 0;
        RefreshScreen(instant: true);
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

    private Coroutine _powerRoutine;

    public string InteractionLabel => CurrentState == PcState.Off ? "Turn on PC" : "Turn off PC";
    public bool CanInteract => CurrentState != PcState.InSession;

    private void Start()
    {
        _screen.SetActive(false);
        RefreshScreen(instant: true);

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

    private Vector3 SoundPosition => _screen != null ? _screen.transform.position : transform.position;

    public void TurnOn()
    {
        if (CurrentState != PcState.Off) return;
        CurrentState = PcState.On;
        GameAudio.PlayAt(Sfx.PcBoot, SoundPosition, 0.8f, 1f, 12f, 0f);
        StartPowerRoutine(BootRoutine());
    }

    public void TurnOff()
    {
        if (CurrentState != PcState.On) return;
        CurrentState = PcState.Off;
        GameAudio.PlayAt(Sfx.PcShutdown, SoundPosition, 0.8f, 1f, 12f, 0f);
        StartPowerRoutine(ShutdownRoutine());
    }

    public void EnterSession()
    {
        if (CurrentState == PcState.InSession) return;

        if (CurrentState == PcState.Off)
            TurnOn();

        CurrentState = PcState.InSession;
        GameAudio.Play2D(Sfx.ChairCreak, 0.6f);

        GameDirector.Instance.SetState(GameState.Cutscene);
        _player.UnlockCursor();

        if (_pcVirtualCamera != null)
            _pcVirtualCamera.Priority = _pcCamActivePriority;

        RefreshScreen(instant: false);
        _browserUI?.Show();
    }

    public void ExitSession()
    {
        if (CurrentState != PcState.InSession) return;
        CurrentState = PcState.On;
        GameAudio.Play2D(Sfx.ChairCreak, 0.5f);

        if (_pcVirtualCamera != null)
            _pcVirtualCamera.Priority = 0;

        _browserUI?.Hide();
        // O PC continua ligado: a tela volta pra área de trabalho em vez de ficar vazia.
        _screen.SetActive(true);
        RefreshScreen(instant: false);

        GameDirector.Instance.SetState(GameState.Exploring);
    }

    // Desligado = tela apagada. Ligado = área de trabalho acesa, mas só dá pra mexer sentado.
    private void RefreshScreen(bool instant)
    {
        bool inSession = CurrentState == PcState.InSession;
        if (initialButtons != null) initialButtons.SetActive(inSession);
        if (_browserCanvasGroup == null) return;

        _browserCanvasGroup.DOKill();

        float target = IsPoweredOn ? 1f : 0f;

        if (instant)
        {
            _browserCanvasGroup.alpha = target;
        }
        else
        {
            _browserCanvasGroup.DOFade(target, _uiFadeDuration)
                .SetEase(target > 0f ? Ease.OutQuad : Ease.InQuad);
        }
        _browserCanvasGroup.interactable = inSession;
        _browserCanvasGroup.blocksRaycasts = inSession;
    }

    private void StartPowerRoutine(IEnumerator routine)
    {
        StopPowerRoutine();
        _powerRoutine = StartCoroutine(routine);
    }

    private void StopPowerRoutine()
    {
        if (_powerRoutine != null) StopCoroutine(_powerRoutine);
        _powerRoutine = null;
    }

    private IEnumerator BootRoutine()
    {
        _screen.SetActive(true);
        RefreshScreen(instant: false);
        if (_statusText != null)
        {
            _statusText.text = "BOOTING...";
            yield return new WaitForSeconds(_bootDuration);
            _statusText.text = "";
        }
        _powerRoutine = null;
    }

    private IEnumerator ShutdownRoutine()
    {
        if (_statusText != null)
            _statusText.text = "SHUTTING DOWN...";
        yield return new WaitForSeconds(0.5f);
        if (_statusText != null)
            _statusText.text = "";
        RefreshScreen(instant: false);
        yield return new WaitForSeconds(_uiFadeDuration);
        _screen.SetActive(false);
        _powerRoutine = null;
    }
}
