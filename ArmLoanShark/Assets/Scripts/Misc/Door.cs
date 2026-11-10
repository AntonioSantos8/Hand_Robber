using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;

public class Door : MonoBehaviour, IInteractable
{
    [SerializeField] bool isOpen;
    public bool IsOpen => isOpen;
    public void RestoreOpen(bool open)
    {
        currentTween?.Kill();
        currentTween = null;
        isOpen = open;
        if (pivot != null) pivot.localEulerAngles = open ? openRotation : closeRotation;
        label = SetInteractionText();
    }
    [SerializeField] private string label = "Colect";
    public bool CanInteract => newCanInteract;

    public string InteractionLabel => label;

    [SerializeField] Vector3 openRotation;
    [SerializeField] float time = 1;
    Vector3 closeRotation;
    [SerializeField] Transform pivot;
    public UnityEvent onOpen, onClose;
    [SerializeField] bool newCanInteract = true;
    [SerializeField] private float interactCooldown = 1f;
    private float _lastInteractTime = -Mathf.Infinity;

    [Header("Override Normal Sound")]
    [SerializeField] AudioClip openOverride, closeOverride;
    [SerializeField] private SoundManager soundManager;
    AudioSource audioSource;
    Tween currentTween;

    public void Interact()
    {
        if (!CanInteract) return;
        if (Time.time < _lastInteractTime + interactCooldown) return;
        _lastInteractTime = Time.time;
        if (isOpen) CloseDoor();
        else OpenDoor();
        label = SetInteractionText();
    }

    public string SetInteractionText()
    {
        return isOpen ? "Fechar Porta" : "Abrir Porta";
    }

    void Start()
    {
        if (isOpen) pivot.localEulerAngles = openRotation;
        label = SetInteractionText();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = false;
        audioSource.volume = .8f;
        audioSource.spatialBlend = 1;
        audioSource.playOnAwake = false;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 1.5f;
        audioSource.maxDistance = 20f;
    }

    public void OpenDoor(bool useLimitation = false)
    {
        bool isTweening = currentTween != null && currentTween.IsActive() && currentTween.IsPlaying();
        if (!useLimitation || !isTweening)
        {
            PlaySound(openOverride, soundManager != null ? soundManager.OpenDoor : null, Sfx.DoorOpen);
        }
        label = SetInteractionText();
        currentTween = pivot.DOLocalRotate(openRotation, time).OnComplete(() => currentTween = null);
        onOpen?.Invoke();
        isOpen = true;
    }

    public void CloseDoor(bool useLimitation = false)
    {
        bool isTweening = currentTween != null && currentTween.IsActive() && currentTween.IsPlaying();
        if (!useLimitation || !isTweening)
        {
            PlaySound(closeOverride, soundManager != null ? soundManager.CloseDoor : null, Sfx.DoorClose);
        }
        label = SetInteractionText();
        currentTween = pivot.DOLocalRotate(closeRotation, time).OnComplete(() => currentTween = null);
        onClose?.Invoke();
        isOpen = false;
    }

    // Sem clip no Inspector (o SoundManager não serializa os dele), usa o rangido gerado por código.
    void PlaySound(AudioClip overrideClip, AudioClip defaultClip, Sfx fallback)
    {
        if (audioSource == null) return;
        var clip = overrideClip != null ? overrideClip : defaultClip;
        if (clip == null)
        {
            clip = SoundLibrary.Get(fallback);
            audioSource.pitch = Random.Range(0.93f, 1.07f);
        }
        audioSource.PlayOneShot(clip);
    }

    public void OnFocus()
    {
    }

    public void OnLoseFocus()
    {
    }
}
