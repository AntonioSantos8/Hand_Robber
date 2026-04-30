using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Gerencia a exibição de diálogos com efeito typewriter estilo PSX (Fears to Fathom).
/// Requer um Canvas com os elementos configurados no Inspector.
///
/// RESPONSABILIDADE: exibir e controlar o fluxo de linhas de diálogo.
/// Mudanças de GameState são responsabilidade de quem chama StartDialogue
/// (DialogueEvent, DialogueTriggerInteractable, etc.) — não deste manager.
/// </summary>
public class DialogueManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────
    public static DialogueManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("UI References")]
    [SerializeField] private CanvasGroup dialoguePanel;
    [SerializeField] private TextMeshProUGUI speakerNameText;
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private GameObject continueIndicator;
    [SerializeField] private Image speakerNameBackground;

    [Header("Typewriter Settings")]
    [SerializeField] private float defaultTypingSpeed = 30f;
    [SerializeField] private float punctuationPause = 0.15f;
    [SerializeField] private AudioSource typingSource;
    [SerializeField] private AudioClip typingLoop;

    [Header("PSX / Glitch")]
    [Tooltip("Ativa efeito de glitch leve no texto durante a digitação")]
    [SerializeField] private bool enableGlitchEffect = true;
    [SerializeField] private float glitchChance = 0.05f;

    [Header("Transitions")]
    [SerializeField] private float panelFadeInDuration = 0.3f;
    [SerializeField] private float panelFadeOutDuration = 0.25f;

    [Header("Input")]
    [SerializeField] private KeyCode advanceKey = KeyCode.Mouse0;
    [SerializeField] private KeyCode skipKey = KeyCode.Space;

    // ── State ─────────────────────────────────────────────────────────────────
    public bool IsActive { get; private set; }

    private DialogueSO _currentDialogue;
    private Action _onDialogueComplete;
    private int _lineIndex;
    private bool _isTyping;
    private bool _skipTyping;
    private Coroutine _typingCoroutine;

    private bool _panelOpen;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        dialoguePanel.alpha = 0f;
        dialoguePanel.interactable = false;
        dialoguePanel.blocksRaycasts = false;
        continueIndicator.SetActive(false);
    }

    void Update()
    {
        if (!IsActive) return;

        if (!_panelOpen) return;

        if (Input.GetKeyDown(advanceKey) || Input.GetKeyDown(skipKey))
            HandleInput();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void StartDialogue(DialogueSO dialogue, Action onComplete = null)
    {
        ResetText();
        if (dialogue == null || dialogue.Lines.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        _currentDialogue = dialogue;
        _onDialogueComplete = onComplete;
        _lineIndex = 0;
        IsActive = true;
        _panelOpen = false;

        OpenPanel(() => ShowLine(_lineIndex));
    }

    // ── Private: flow ─────────────────────────────────────────────────────────

    private void HandleInput()
    {
        if (_isTyping)
        {
            _skipTyping = true;
            StopTypingAudio();
        }
        else
        {
            AdvanceLine();
        }
    }
    private void ResetText()
    {
        if (dialogueText == null || speakerNameText == null) return;
        dialogueText.text = "...";
        speakerNameText.text = "???";
    }
    private void AdvanceLine()
    {
        _lineIndex++;

        if (_lineIndex >= _currentDialogue.Lines.Count)
            EndDialogue();
        else
            ShowLine(_lineIndex);
    }

    private void ShowLine(int index)
    {
        var line = _currentDialogue.Lines[index];

        bool hasSpeaker = !string.IsNullOrEmpty(line.SpeakerName);
        speakerNameText.text = hasSpeaker ? line.SpeakerName : "";
        if (speakerNameBackground != null)
            speakerNameBackground.gameObject.SetActive(hasSpeaker);

        continueIndicator.SetActive(false);
        line.OnLineStart?.Invoke();

        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _skipTyping = false;
        _typingCoroutine = StartCoroutine(TypewriterRoutine(line));
    }

    private void EndDialogue()
    {
        IsActive = false;

        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
            _typingCoroutine = null;
        }

        ClosePanel(() =>
        {
            _onDialogueComplete?.Invoke();
        });
    }

    private void StartTypingAudio()
    {
        if (typingSource == null || typingLoop == null) return;
        if (typingSource.isPlaying) return;
        typingSource.clip = typingLoop;
        typingSource.loop = true;
        typingSource.Play();
    }

    private void StopTypingAudio()
    {
        if (typingSource == null || !typingSource.isPlaying) return;
        typingSource.Stop();
    }

    // ── Private: typewriter ───────────────────────────────────────────────────

    private IEnumerator TypewriterRoutine(DialogueLine line)
    {
        _isTyping = true;
        dialogueText.text = "";

        string fullText = line.Text ?? string.Empty;
        if (fullText.Length == 0)
        {
            _isTyping = false;
            OnLineTypingComplete(line);
            yield break;
        }

        float speed = _currentDialogue.TypingSpeedOverride > 0
                      ? _currentDialogue.TypingSpeedOverride
                      : defaultTypingSpeed;

        speed = Mathf.Max(speed, 1f);
        float timeBetweenChars = 1f / speed;

        var sb = new System.Text.StringBuilder(fullText.Length);
        int charCount = 0;

        StartTypingAudio();

        for (int i = 0; i < fullText.Length; i++)
        {
            if (_skipTyping)
            {
                dialogueText.text = fullText;
                StopTypingAudio();
            }

            char c = fullText[i];
            sb.Append(c);
            charCount++;

            dialogueText.text = sb.ToString();

            if (enableGlitchEffect && c != ' ' && i < fullText.Length - 1 && UnityEngine.Random.value < glitchChance)
            {
                dialogueText.text = sb.ToString(0, sb.Length - 1) + (char)UnityEngine.Random.Range(33, 126);
            }

            if (c == '.' || c == '!' || c == '?' || c == ',')
            {
                StopTypingAudio();
                yield return new WaitForSecondsRealtime(punctuationPause);
                StartTypingAudio();
            }
            else
            {
                yield return new WaitForSecondsRealtime(timeBetweenChars);
            }
        }

        StopTypingAudio();
        _isTyping = false;

        yield return null;

        OnLineTypingComplete(line);
    }

    private void OnLineTypingComplete(DialogueLine line)
    {
        if (line.AutoAdvanceDelay > 0f)
        {
            DOVirtual.DelayedCall(line.AutoAdvanceDelay, AdvanceLine);
            return;
        }

        ShowContinueIndicator();
    }

    // ── Private: UI transitions ───────────────────────────────────────────────

    private void OpenPanel(Action onComplete)
    {
        dialoguePanel.interactable = true;
        dialoguePanel.blocksRaycasts = true;
        _panelOpen = false;

        dialoguePanel.DOFade(1f, panelFadeInDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                _panelOpen = true;
                onComplete?.Invoke();
            });
    }

    private void ClosePanel(Action onComplete)
    {
        continueIndicator.SetActive(false);

        continueIndicator.transform.DOKill();

        dialoguePanel.DOFade(0f, panelFadeOutDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                dialoguePanel.interactable = false;
                dialoguePanel.blocksRaycasts = false;
                onComplete?.Invoke();
            });
    }

    private void ShowContinueIndicator()
    {
        continueIndicator.SetActive(true);

        continueIndicator.transform
            .DOScale(Vector3.one * 1.15f, 0.6f)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }
}