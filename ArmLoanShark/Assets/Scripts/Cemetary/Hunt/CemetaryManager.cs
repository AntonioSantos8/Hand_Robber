using UnityEngine;

public class CemetaryManager : MonoBehaviour
{
    [Header("Hiding")]
    [SerializeField] private KeyCode leaveKey = KeyCode.Mouse0;
    [Tooltip("Opcional: objeto de UI que fica ligado enquanto o jogador está escondido (ex.: texto \"Clique para sair\").")]
    [SerializeField] private GameObject hidingPrompt;

    private HidingSpot currentSpot;
    private Transform player;
    private CharacterController playerCollider;
    private PlayerMotor playerMotor;
    private Vector3 exitPosition;
    private int lastToggleFrame = -1;

    public bool IsHiding { get { return currentSpot != null; } }

    /// <summary>Onde o jogador vai reaparecer ao sair do esconderijo atual.</summary>
    public Vector3 ExitPosition { get { return exitPosition; } }

    private void Awake()
    {
        if (hidingPrompt != null) hidingPrompt.SetActive(false);
    }

    private void Update()
    {
        if (!IsHiding || Time.frameCount == lastToggleFrame) return;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState != GameState.Exploring) return;

        if (Input.GetKeyDown(leaveKey)) Leave();
    }

    public void Hide(HidingSpot spot)
    {
        if (spot == null || IsHiding || Time.frameCount == lastToggleFrame) return;
        if (!FindPlayer()) return;

        currentSpot = spot;
        lastToggleFrame = Time.frameCount;
        exitPosition = spot.ExitPoint != null ? spot.ExitPoint.position : player.position;

        // Com o CharacterController desligado o jogador não anda e o monstro não encosta nele.
        playerMotor.LockMove();
        playerCollider.enabled = false;
        player.position = spot.HidePoint.position;

        InteractionSystem.Instance?.ClearCurrentTarget();
        if (hidingPrompt != null) hidingPrompt.SetActive(true);
        GameAudio.Play2D(Sfx.DirtRustle, 0.8f);
    }

    public void Leave()
    {
        if (!IsHiding) return;

        player.position = exitPosition;
        GameAudio.Play2D(Sfx.DirtRustle, 0.7f);
        Release();
    }

    private void Release()
    {
        currentSpot = null;
        lastToggleFrame = Time.frameCount;
        if (hidingPrompt != null) hidingPrompt.SetActive(false);
        if (player == null) return;

        playerCollider.enabled = true;
        if (GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring)
            playerMotor.UnlockMove();
    }

    private bool FindPlayer()
    {
        if (player != null) return true;

        var controller = GameManager.Instance != null ? GameManager.Instance.GetPlayerController() : null;
        if (controller == null) return false;

        playerCollider = controller.GetComponent<CharacterController>();
        playerMotor = controller.GetComponent<PlayerMotor>();
        if (playerCollider == null || playerMotor == null) return false;

        player = controller.transform;
        return true;
    }

    // Cemitério desligado (troca de cena, load): solta o jogador sem mexer na posição,
    // porque quem desligou a cena já vai reposicionar ele.
    private void OnDisable()
    {
        if (IsHiding) Release();
    }
}
