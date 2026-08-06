using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Gerencia a exibição de diálogos com typewriter estilo PSX.
/// Responsabilidade: exibir e controlar o fluxo de linhas de diálogo.
/// GameState é responsabilidade de quem chama StartDialogue (DialogueEvent etc.).
/// </summary>
public class DialogueManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────
    public static DialogueManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("UI References")]
    [SerializeField] private CanvasGroup        dialoguePanel;
    [SerializeField] private TextMeshProUGUI    speakerNameText;
    [SerializeField] private TextMeshProUGUI    dialogueText;
    [SerializeField] private GameObject         continueIndicator;
    [SerializeField] private Image              speakerNameBackground;

    [Header("Typewriter")]
    [SerializeField] private float  defaultTypingSpeed = 30f;
    [SerializeField] private float  punctuationPause   = 0.18f;
    [SerializeField] private AudioSource typingSource;
    [SerializeField] private AudioClip   typingLoop;

    [Header("Glitch")]
    [SerializeField] private bool  enableGlitchEffect = true;
    [SerializeField] private float glitchChance       = 0.06f;

    [Header("Panel Animation")]
    [SerializeField] private float panelFadeInDuration  = 0.28f;
    [SerializeField] private float panelFadeOutDuration = 0.22f;
    [SerializeField] private float panelSlideOffset     = 24f;

    [Header("Line Transition")]
    [SerializeField] private float lineCrossfadeDuration = 0.08f;

    [Header("Continue Indicator")]
    [SerializeField] private float continueBounceHeight = 7f;
    [SerializeField] private float continueBounceSpeed  = 0.42f;

    [Header("Input")]
    [SerializeField] private KeyCode advanceKey = KeyCode.Mouse0;
    [SerializeField] private KeyCode skipKey    = KeyCode.Space;

    // ── State ─────────────────────────────────────────────────────────────────
    public bool IsActive { get; private set; }

    private DialogueSO _currentDialogue;
    private Action     _onDialogueComplete;
    private int        _lineIndex;
    private bool       _isTyping;
    private bool       _skipTyping;
    private Coroutine  _typingCoroutine;
    private Coroutine  _lineCoroutine;
    private bool       _panelOpen;

    // ── Cached components ─────────────────────────────────────────────────────
    private RectTransform _panelRect;
    private Vector2       _panelHomePos;
    private CanvasGroup   _textGroup;
    private CanvasGroup   _speakerGroup;
    private RectTransform _continueRect;
    private Vector2       _continueHomePos;
    private CanvasGroup   _continueCanvasGroup;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        dialoguePanel.alpha          = 0f;
        dialoguePanel.interactable   = false;
        dialoguePanel.blocksRaycasts = false;
        continueIndicator.SetActive(false);

        _panelRect   = dialoguePanel.GetComponent<RectTransform>();
        _panelHomePos = _panelRect != null ? _panelRect.anchoredPosition : Vector2.zero;

        // Add CanvasGroup to dialogue text for per-line crossfade
        _textGroup = dialogueText.GetComponent<CanvasGroup>()
                     ?? dialogueText.gameObject.AddComponent<CanvasGroup>();

        // Add CanvasGroup to speaker name for reveal animation
        _speakerGroup = speakerNameText.GetComponent<CanvasGroup>()
                        ?? speakerNameText.gameObject.AddComponent<CanvasGroup>();

        _continueRect    = continueIndicator.GetComponent<RectTransform>();
        _continueHomePos = _continueRect != null ? _continueRect.anchoredPosition : Vector2.zero;

        _continueCanvasGroup = continueIndicator.GetComponent<CanvasGroup>();
        if (_continueCanvasGroup == null)
            _continueCanvasGroup = continueIndicator.AddComponent<CanvasGroup>();
    }

    void Update()
    {
        if (!IsActive || !_panelOpen) return;
        if (Input.GetKeyDown(advanceKey) || Input.GetKeyDown(skipKey))
            HandleInput();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void StartDialogue(DialogueSO dialogue, Action onComplete = null)
    {
        if (dialogue == null || dialogue.Lines.Count == 0) { onComplete?.Invoke(); return; }

        _currentDialogue    = dialogue;
        _onDialogueComplete = onComplete;
        _lineIndex          = 0;
        IsActive            = true;
        _panelOpen          = false;

        dialogueText.text    = "";
        speakerNameText.text = "";

        OpenPanel(() => ShowLine(0));
    }

    // ── Flow ──────────────────────────────────────────────────────────────────

    private void HandleInput()
    {
        if (_isTyping)
        {
            _skipTyping = true;
            StopTypingAudio();
        }
        else
        {
            FlashContinueIndicator();
            AdvanceLine();
        }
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
        if (_lineCoroutine != null) StopCoroutine(_lineCoroutine);
        _lineCoroutine = StartCoroutine(ShowLineRoutine(index));
    }

    private IEnumerator ShowLineRoutine(int index)
    {
        var line = _currentDialogue.Lines[index];

        // Kill any running continue animation
        KillContinueIndicator();
        continueIndicator.SetActive(false);

        // Cross-fade: briefly dim text before new line
        if (index > 0 && _textGroup != null)
            yield return _textGroup.DOFade(0f, lineCrossfadeDuration)
                                   .SetEase(Ease.InQuad).WaitForCompletion();

        // Speaker name
        bool hasSpeaker = !string.IsNullOrEmpty(line.SpeakerName);
        UpdateSpeakerName(line.SpeakerName, hasSpeaker);

        // Restore text opacity and begin typewriter
        if (_textGroup != null) _textGroup.DOFade(1f, lineCrossfadeDuration).SetEase(Ease.OutQuad);

        line.OnLineStart?.Invoke();

        if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
        _skipTyping      = false;
        _typingCoroutine = StartCoroutine(TypewriterRoutine(line));
    }

    private void UpdateSpeakerName(string name, bool visible)
    {
        if (!visible)
        {
            speakerNameText.text = "";
            if (speakerNameBackground != null) speakerNameBackground.gameObject.SetActive(false);
            return;
        }

        bool nameChanged = speakerNameText.text != name;
        speakerNameText.text = name;
        if (speakerNameBackground != null) speakerNameBackground.gameObject.SetActive(true);

        if (nameChanged && _speakerGroup != null)
        {
            _speakerGroup.DOKill();
            _speakerGroup.alpha = 0f;
            _speakerGroup.DOFade(1f, 0.22f).SetEase(Ease.OutQuad);
        }
    }

    private void EndDialogue()
    {
        IsActive = false;
        if (_typingCoroutine != null) { StopCoroutine(_typingCoroutine); _typingCoroutine = null; }
        if (_lineCoroutine   != null) { StopCoroutine(_lineCoroutine);   _lineCoroutine   = null; }
        ClosePanel(() => _onDialogueComplete?.Invoke());
    }

    // ── Typewriter ────────────────────────────────────────────────────────────

    private IEnumerator TypewriterRoutine(DialogueLine line)
    {
        _isTyping = true;
        dialogueText.text = "";

        string fullText = line.Text ?? string.Empty;
        if (fullText.Length == 0)
        {
            _isTyping = false;
            OnLineComplete(line);
            yield break;
        }

        float speed = _currentDialogue.TypingSpeedOverride > 0
                      ? _currentDialogue.TypingSpeedOverride
                      : defaultTypingSpeed;
        speed = Mathf.Max(speed, 1f);
        float delay = 1f / speed;

        var sb = new System.Text.StringBuilder(fullText.Length);
        StartTypingAudio();

        for (int i = 0; i < fullText.Length; i++)
        {
            if (_skipTyping)
            {
                dialogueText.text = fullText;
                StopTypingAudio();
                break;
            }

            char c = fullText[i];
            sb.Append(c);

            bool isPunctuation = c == '.' || c == '!' || c == '?' || c == ',';

            // Glitch: flicker current char before revealing the real one
            if (enableGlitchEffect && !isPunctuation && c != ' ' && i < fullText.Length - 1
                && UnityEngine.Random.value < glitchChance)
            {
                dialogueText.text = sb.ToString(0, sb.Length - 1)
                                    + (char)UnityEngine.Random.Range(33, 126);
            }
            else
            {
                dialogueText.text = sb.ToString();
            }

            if (isPunctuation)
            {
                StopTypingAudio();
                yield return new WaitForSecondsRealtime(punctuationPause);
                StartTypingAudio();
            }
            else
            {
                yield return new WaitForSecondsRealtime(delay);
            }
        }

        // Ensure the full clean text is always shown after typing finishes
        if (!_skipTyping) dialogueText.text = fullText;

        StopTypingAudio();
        _isTyping = false;
        yield return null;
        OnLineComplete(line);
    }

    private void OnLineComplete(DialogueLine line)
    {
        if (line.AutoAdvanceDelay > 0f)
        {
            DOVirtual.DelayedCall(line.AutoAdvanceDelay, AdvanceLine);
            return;
        }
        ShowContinueIndicator();
    }

    // ── Audio ─────────────────────────────────────────────────────────────────

    private void StartTypingAudio()
    {
        if (typingSource == null || typingLoop == null) return;
        if (typingSource.isPlaying) return;
        typingSource.pitch = UnityEngine.Random.Range(0.93f, 1.07f);
        typingSource.clip  = typingLoop;
        typingSource.loop  = true;
        typingSource.Play();
    }

    private void StopTypingAudio()
    {
        if (typingSource != null && typingSource.isPlaying)
            typingSource.Stop();
    }

    // ── Panel animations ──────────────────────────────────────────────────────

    private void OpenPanel(Action onComplete)
    {
        dialoguePanel.interactable   = true;
        dialoguePanel.blocksRaycasts = true;
        _panelOpen = false;

        if (_panelRect != null)
        {
            _panelRect.DOKill();
            _panelRect.anchoredPosition = _panelHomePos - new Vector2(0f, panelSlideOffset);
            _panelRect.DOAnchorPos(_panelHomePos, panelFadeInDuration).SetEase(Ease.OutBack);
        }

        dialoguePanel.DOKill();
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
        KillContinueIndicator();
        continueIndicator.SetActive(false);

        if (_panelRect != null)
        {
            _panelRect.DOKill();
            _panelRect.DOAnchorPos(_panelHomePos - new Vector2(0f, panelSlideOffset), panelFadeOutDuration)
                      .SetEase(Ease.InBack);
        }

        dialoguePanel.DOKill();
        dialoguePanel.DOFade(0f, panelFadeOutDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                dialoguePanel.interactable   = false;
                dialoguePanel.blocksRaycasts = false;
                if (_panelRect != null) _panelRect.anchoredPosition = _panelHomePos;
                onComplete?.Invoke();
            });
    }

    // ── Continue indicator ────────────────────────────────────────────────────

    private void ShowContinueIndicator()
    {
        continueIndicator.SetActive(true);

        if (_continueRect != null)
        {
            _continueRect.DOKill();
            _continueRect.anchoredPosition = _continueHomePos;
            _continueRect.DOAnchorPosY(_continueHomePos.y + continueBounceHeight, continueBounceSpeed)
                         .SetLoops(-1, LoopType.Yoyo)
                         .SetEase(Ease.InOutSine);
        }

        // Subtle opacity pulse
        _continueCanvasGroup.DOKill();
        _continueCanvasGroup.alpha = 1f;
        _continueCanvasGroup.DOFade(0.45f, continueBounceSpeed)
                            .SetLoops(-1, LoopType.Yoyo)
                            .SetEase(Ease.InOutSine);
    }

    private void KillContinueIndicator()
    {
        continueIndicator.transform.DOKill();
        if (_continueRect != null) _continueRect.DOKill();
        if (_continueCanvasGroup != null) { _continueCanvasGroup.DOKill(); _continueCanvasGroup.alpha = 1f; }
        if (_continueRect != null) _continueRect.anchoredPosition = _continueHomePos;
    }

    private void FlashContinueIndicator()
    {
        if (_continueCanvasGroup == null) return;
        _continueCanvasGroup.DOKill();
        _continueCanvasGroup.alpha = 0f;
        _continueCanvasGroup.DOFade(1f, 0.1f);
    }
}
