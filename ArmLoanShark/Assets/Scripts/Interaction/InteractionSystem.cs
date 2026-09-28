using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// Sistema de interação via Raycast.
/// Detecta objetos na layer "Interactable" que implementam IInteractable.
/// Attach na câmera ou no PlayerController.
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────
    public static InteractionSystem Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Raycast")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask interactionLayer;   // Layer "Interactable"
    [SerializeField] private LayerMask obstructionLayer;   // Layers que bloqueiam (paredes, etc.)

    [Header("Input")]
    [SerializeField] private KeyCode interactKey = KeyCode.Mouse0;

    [Header("UI Prompt")]
    [SerializeField] private CanvasGroup promptGroup;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private float promptFadeDuration = 0.15f;

    [Header("Crosshair (opcional)")]
    [SerializeField] private UnityEngine.UI.Image crosshair;
    [SerializeField] private Color crosshairDefault = Color.white;
    [SerializeField] private Color crosshairFocused = Color.yellow;

    // ── State ─────────────────────────────────────────────────────────────────
    private IInteractable _currentTarget;
    private bool _promptVisible;

    // ── Unity lifecycle ───────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (playerCamera == null)
            playerCamera = Camera.main;

        HidePromptImmediate();
    }

    void Update()
    {
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState != GameState.Exploring)
        {
            ClearTarget();
            return;
        }

        DetectTarget();

        if (IsTargetAlive(_currentTarget) && _currentTarget.CanInteract && Input.GetKeyDown(interactKey))
            _currentTarget.Interact();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Limpa o alvo atual imediatamente, escondendo o prompt e resetando o crosshair.
    /// Deve ser chamado por interagíveis que se destroem após a interação
    /// (ex: CollectableInteractable) para evitar MissingReferenceException.
    /// </summary>
    public void ClearCurrentTarget() => ClearTarget();

    // ── Private: detection ────────────────────────────────────────────────────

    private void DetectTarget()
    {
        if (playerCamera == null) { ClearTarget(); return; }
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        // The nearest collider decides visibility; a wall behind the item must not block it.
        if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactionLayer | obstructionLayer)
            && (interactionLayer.value & (1 << hit.collider.gameObject.layer)) != 0)
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();

            if (interactable == null)
            {
                ClearTarget();
                return;
            }

            if (ReferenceEquals(interactable, _currentTarget))
            {
                UpdatePrompt(_currentTarget);
                return;
            }

            if (IsTargetAlive(_currentTarget)) _currentTarget.OnLoseFocus();
            _currentTarget = interactable;
            _currentTarget.OnFocus();

            ShowPrompt(_currentTarget.InteractionLabel);
            UpdatePrompt(_currentTarget);
            SetCrosshairFocused(true);
        }
        else
        {
            ClearTarget();
        }
    }

    private void ClearTarget()
    {
        if (_currentTarget == null) return;
        if (IsTargetAlive(_currentTarget)) _currentTarget.OnLoseFocus();
        _currentTarget = null;
        HidePrompt();
        SetCrosshairFocused(false);
    }

    private static bool IsTargetAlive(IInteractable target)
        => target != null && (!(target is UnityEngine.Object obj) || obj != null);

    // ── Private: UI ───────────────────────────────────────────────────────────

    private void UpdatePrompt(IInteractable target)
    {
        if (promptText == null) return;
        promptText.text = target.CanInteract ? target.InteractionLabel : "[Bloqueado]";
    }

    private void ShowPrompt(string label)
    {
        if (promptGroup == null) return;
        if (promptText != null) promptText.text = label;

        if (_promptVisible) return;
        _promptVisible = true;

        promptGroup.DOKill();
        promptGroup.DOFade(1f, promptFadeDuration).SetEase(Ease.OutQuad);
    }

    private void HidePrompt()
    {
        if (!_promptVisible || promptGroup == null) return;
        _promptVisible = false;

        promptGroup.DOKill();
        promptGroup.DOFade(0f, promptFadeDuration).SetEase(Ease.InQuad);
    }

    private void HidePromptImmediate()
    {
        if (promptGroup == null) return;
        promptGroup.alpha = 0f;
        promptGroup.interactable = false;
        promptGroup.blocksRaycasts = false;
        _promptVisible = false;
    }

    private void SetCrosshairFocused(bool focused)
    {
        if (crosshair == null) return;
        crosshair.DOKill();
        crosshair.DOColor(focused ? crosshairFocused : crosshairDefault, 0.1f);
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        if (playerCamera == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(playerCamera.transform.position,
                       playerCamera.transform.forward * interactionRange);
    }
}
