using UnityEngine;
using DG.Tweening;

public class PlayerLook : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────────────────
    [SerializeField] private Transform playerBody;
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private PlayerSettings settings;

    // ── Public state ─────────────────────────────────────────────────────────
    public bool CanLook { get; set; } = true;

    // ── Private state ────────────────────────────────────────────────────────
    private float _xRotation = 0f;
    private float _backwardTiltTarget = 0f;
    private Tweener _backwardTiltTween;

    void OnDestroy() => _backwardTiltTween?.Kill();

    // ── Public API ───────────────────────────────────────────────────────────

    public void LockLook() => CanLook = false;
    public void UnlockLook() => CanLook = true;
    /// <summary>Rotates the camera based on mouse input.</summary>
    public void Look(Vector2 input)
    {
        if (!CanLook) return;

        float sensitivity = settings.mouseSensitivity * GameOptions.MouseSensitivity;
        float mouseX = input.x * sensitivity;
        float mouseY = input.y * sensitivity * (GameOptions.InvertY ? -1f : 1f);

        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -10f, 90f);

        cameraHolder.localRotation = Quaternion.Euler(_xRotation + _backwardTiltTarget, 0f, 0f);
        playerBody.Rotate(Vector3.up * mouseX);
    }

    /// <summary>
    /// Smoothly tilts the camera up when walking backward, and resets when not.
    /// Call this from PlayerMotor whenever the backward state changes.
    /// </summary>
    public void SetBackwardTilt(bool isBackward)
    {
        float targetAngle = isBackward ? settings.backwardCameraTiltAngle : 0f;

        if (Mathf.Approximately(_backwardTiltTarget, targetAngle)) return;

        _backwardTiltTween?.Kill();
        _backwardTiltTween = DOTween
            .To(() => _backwardTiltTarget, x => _backwardTiltTarget = x, targetAngle, settings.backwardCameraTiltDuration)
            .SetEase(Ease.InOutSine);
    }
}
