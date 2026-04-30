using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSettings", menuName = "Configs/PlayerSettings")]
public class PlayerSettings : ScriptableObject
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float runSpeed = 7f;
    public float jumpForce = 6f;
    public float gravity = -9.81f;
    public bool canMove = true;

    [Header("Backward Movement")]
    [Range(0.3f, 0.9f)]
    public float backwardSpeedMultiplier = 0.6f;
    public float backwardCameraTiltAngle = 5f;
    public float backwardCameraTiltDuration = 0.25f;

    [Header("Look")]
    public float mouseSensitivity = 2f;

    [Header("Ground Detection")]
    public LayerMask groundMask;

    [Header("Footsteps")]
    public float walkStepRate = 1.5f;
    public float runStepRate = 3.0f;

    [Header("Camera Bob")]
    public float idleFrequency = 1.8f;
    public float idleAmplitude = 1.4f;
    public float walkFrequency = 15f;
    public float walkAmplitude = 2.5f;
    public float runFrequency = 30f;
    public float runAmplitude = 4f;

    [Header("Camera FOV")]
    public float defaultFov = 60f;
    public float sprintFov = 70f;
    public float fovTransitionDuration = 0.3f;

    [Header("Camera Tilt")]
    public float maxSideTilt = 10f;
    public float tiltSpeed = 5f;
}