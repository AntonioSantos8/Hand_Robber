using UnityEngine;

[RequireComponent(typeof(PlayerInput), typeof(PlayerMotor), typeof(PlayerLook))]
public class PlayerController : MonoBehaviour, IPlayer
{
    // ── IPlayer contract ────────────────────────────────────────────────────
    public bool CanMove
    {
        get => _motor.CanMove;
        set => _motor.CanMove = value;
    }
    public bool CanLook
    {
        get => _look.CanLook;
        set => _look.CanLook = value;
    }
    public bool IsGrounded => _motor.IsGrounded;
    public bool IsMoving => _motor.IsMoving;
    public bool IsRunning => _motor.IsRunning;
    public bool IsWalkingBackward => _motor.IsWalkingBackward;

    // ── Private references ───────────────────────────────────────────────────
    private PlayerInput _input;
    private PlayerMotor _motor;
    private PlayerLook _look;

    // ── Unity lifecycle ──────────────────────────────────────────────────────
    void Awake()
    {
        _input = GetComponent<PlayerInput>();
        _motor = GetComponent<PlayerMotor>();
        _look = GetComponent<PlayerLook>();
    }

    void Start()
    {
        LockCursor();
    }

    void Update()
    {
        _motor.Move(_input.MoveInput, _input.JumpPressed, _input.RunPressed);
        _look.Look(_input.LookInput);
    }

    // ── Public API ───────────────────────────────────────────────────────────
    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}