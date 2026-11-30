using UnityEngine;
using Unity.Cinemachine;
using DG.Tweening;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────────────────
    [SerializeField] private PlayerSettings settings;
    [SerializeField] private PlayerLook playerLook;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.4f;

    [Header("Camera")]
    [SerializeField] private CinemachineCamera cam;
    [SerializeField] private CinemachineBasicMultiChannelPerlin noise;
    [SerializeField] private Transform cameraTiltTransform;

    [Header("Audio")]
    [SerializeField] private AudioClip footstepClip;
    [SerializeField] private AudioSource footstepSource;

    [Header("Ferido (perda de sangue)")]
    [Tooltip("Velocidade ferido = andar normal × isto (sem correr).")]
    [SerializeField, Range(0.1f, 1f)] private float woundedSpeedMultiplier = 0.42f;
    [Tooltip("Passadas por segundo mancando.")]
    [SerializeField] private float woundedLimpRate = 1.1f;
    [Tooltip("Inclinação lateral da câmera a cada passada mancando (graus).")]
    [SerializeField] private float woundedLimpTilt = 3.5f;

    // ── IPlayer state (public get, private set) ──────────────────────────────
    public bool CanMove { get; set; } = true;
    public bool IsGrounded { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsWalkingBackward { get; private set; }

    // ── Private state ────────────────────────────────────────────────────────
    private CharacterController _controller;
    private Vector3 _velocity;

    // Chão
    private const string GroundTag = "Ground";
    private readonly Collider[] _groundHits = new Collider[16];
    private bool _touchedGround; // o último movimento pra baixo encostou em alguma coisa

    // Footsteps
    private float _stepTimer = 0f;
    private AudioSource _feetSource;
    private bool _leftFoot;

    // Camera tilt (side)
    private float _currentSideTilt = 0f;
    private float _inputX = 0f;

    // Camera FOV
    private Tweener _fovTween;
    private bool _wasRunning = false;

    // Backward state tracking
    private bool _wasWalkingBackward = false;

    // Ferido: entra/sai aos poucos (0..1) e manca no ritmo da fase.
    private bool _wounded;
    private float _woundBlend;
    private float _limpPhase;

    /// <summary>
    /// Jogador sangrando: anda devagar, mancando, sem correr nem pular. Entra e sai aos poucos.
    /// </summary>
    public void SetWounded(bool wounded) => _wounded = wounded;
    public void LockMove() { CanMove = false; ResetMovementState(); if (noise != null) noise.enabled = false; }
    public void UnlockMove() { CanMove = true; if (noise != null) noise.enabled = true; }

    private void ResetMovementState()
    {
        IsMoving = false;
        IsRunning = false;
        _inputX = 0f;
        HandleBackward(Vector2.zero);
    }

    void OnDestroy() => _fovTween?.Kill();
    // ── Unity lifecycle ──────────────────────────────────────────────────────
    void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _feetSource = CreateFeetSource();
    }

    // Fonte de som nos pés (3D, abafada), pra o passo soar vindo de baixo e alternar entre os pés.
    private AudioSource CreateFeetSource()
    {
        var feet = new GameObject("FootstepAudio").transform;
        feet.SetParent(groundCheck != null ? groundCheck : transform, false);
        feet.localPosition = Vector3.zero;

        var source = feet.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0.85f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 1.5f;
        source.maxDistance = 15f;
        source.dopplerLevel = 0f;
        if (footstepSource != null) source.outputAudioMixerGroup = footstepSource.outputAudioMixerGroup;

        var lowPass = feet.gameObject.AddComponent<AudioLowPassFilter>();
        lowPass.cutoffFrequency = 4500f;
        return source;
    }

    void Update()
    {
        _woundBlend = Mathf.MoveTowards(_woundBlend, _wounded ? 1f : 0f, Time.deltaTime * 0.6f);
        if (!CanMove) ResetMovementState();
        HandleHeadBob();
        HandleSideTilt();
        HandleFootsteps();
    }

    // ── Public API ───────────────────────────────────────────────────────────

    public void Move(Vector2 input, bool jump, bool run)
    {
        if (!CanMove || !_controller.enabled) return;

        input = Vector2.ClampMagnitude(input, 1f);
        if (_wounded)
        {
            run = false;
            jump = false;
        }

        CheckGround();
        ApplyGravity(jump);
        ApplyMovement(input, run);

        _inputX = input.x;
    }

    // ── Private: movement ────────────────────────────────────────────────────

    private void CheckGround()
    {
        // Pisos de dentro: layer Floor (groundMask). Terreno do cemitério: tag Ground. Outros chãos: se o
        // movimento pra baixo encostou em algo. Não use o _controller.isGrounded: ele vale pro último Move,
        // que é só pro lado, e no terreno ficava trocando chão/ar várias vezes por segundo (passos disparando).
        IsGrounded = _touchedGround
                     || Physics.CheckSphere(groundCheck.position, groundDistance, settings.groundMask)
                     || IsOnTaggedGround();
        if (IsGrounded && _velocity.y < 0f)
            _velocity.y = -2f;
    }

    private bool IsOnTaggedGround()
    {
        int count = Physics.OverlapSphereNonAlloc(groundCheck.position, groundDistance, _groundHits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (_groundHits[i].CompareTag(GroundTag)) return true;
        return false;
    }

    private void ApplyGravity(bool jump)
    {
        if (jump && IsGrounded)
            _velocity.y = Mathf.Sqrt(settings.jumpForce * -2f * settings.gravity);

        _velocity.y += settings.gravity * Time.deltaTime;
        _touchedGround = (_controller.Move(_velocity * Time.deltaTime) & CollisionFlags.Below) != 0;
    }

    private void ApplyMovement(Vector2 input, bool run)
    {
        Vector3 direction = transform.right * input.x + transform.forward * input.y;

        IsMoving = IsGrounded && direction.magnitude > 0.1f;
        HandleBackward(input);
        IsRunning = IsMoving && run && !IsWalkingBackward;

        float speed = GetCurrentSpeed(input, run) * WoundedSpeedFactor();
        _controller.Move(direction * speed * Time.deltaTime);
    }

    /// <summary>
    /// Returns the effective speed, reducing it when walking backward.
    /// </summary>
    private float GetCurrentSpeed(Vector2 input, bool run)
    {
        float baseSpeed = run && !IsWalkingBackward ? settings.runSpeed : settings.moveSpeed;

        if (IsWalkingBackward)
            baseSpeed *= settings.backwardSpeedMultiplier;

        return baseSpeed;
    }

    // Ferido: bem mais lento e "arrastando" — a velocidade cai no meio de cada passada (o pé que não aguenta).
    private float WoundedSpeedFactor()
    {
        if (_woundBlend <= 0f) return 1f;
        if (IsMoving) _limpPhase += Time.deltaTime * woundedLimpRate * Mathf.PI;
        float limp = Mathf.Lerp(0.55f, 1.2f, Mathf.Abs(Mathf.Sin(_limpPhase)));
        return Mathf.Lerp(1f, woundedSpeedMultiplier * limp, _woundBlend);
    }

    /// <summary>
    /// Detects backward movement and notifies PlayerLook for the camera tilt.
    /// </summary>
    private void HandleBackward(Vector2 input)
    {
        bool backwardNow = IsMoving && input.y < -0.1f;

        if (backwardNow == _wasWalkingBackward)
        {
            IsWalkingBackward = backwardNow;
            return;
        }

        IsWalkingBackward = backwardNow;
        _wasWalkingBackward = backwardNow;
        playerLook?.SetBackwardTilt(backwardNow);
    }

    // ── Private: head bob ────────────────────────────────────────────────────

    private void HandleHeadBob()
    {
        if (noise == null) return;

        if (IsRunning)
        {
            noise.FrequencyGain = settings.runFrequency;
            noise.AmplitudeGain = settings.runAmplitude;
            TrySetFov(settings.sprintFov);
        }
        else if (IsMoving)
        {
            noise.FrequencyGain = settings.walkFrequency;
            noise.AmplitudeGain = settings.walkAmplitude;
            TrySetFov(settings.defaultFov);
        }
        else
        {
            noise.FrequencyGain = settings.idleFrequency;
            noise.AmplitudeGain = settings.idleAmplitude;
            TrySetFov(settings.defaultFov);
        }
    }

    /// <summary>
    /// Tweens the FOV only when the target actually changes — no per-frame restarts.
    /// </summary>
    private void TrySetFov(float target)
    {
        if (cam == null) return;
        bool shouldBeRunning = Mathf.Approximately(target, settings.sprintFov);
        if (shouldBeRunning == _wasRunning) return;

        _wasRunning = shouldBeRunning;
        _fovTween?.Kill();
        _fovTween = DOTween
            .To(() => cam.Lens.FieldOfView,
                x => cam.Lens.FieldOfView = x,
                target,
                settings.fovTransitionDuration)
            .SetEase(Ease.InOutSine);
    }

    // ── Private: side tilt ───────────────────────────────────────────────────

    private void HandleSideTilt()
    {
        if (cameraTiltTransform == null) return;
        float targetTilt = -_inputX * settings.maxSideTilt;
        if (IsMoving && _woundBlend > 0f)
            targetTilt += Mathf.Sin(_limpPhase) * woundedLimpTilt * _woundBlend;
        _currentSideTilt = Mathf.Lerp(_currentSideTilt, targetTilt, Time.deltaTime * settings.tiltSpeed);

        Vector3 euler = cameraTiltTransform.localRotation.eulerAngles;
        cameraTiltTransform.localRotation = Quaternion.Euler(euler.x, euler.y, _currentSideTilt);
    }

    // ── Private: footsteps ───────────────────────────────────────────────────

    private void HandleFootsteps()
    {
        // O tempo até o próximo passo corre sempre e nunca é zerado: parar ou sair do chão por um instante
        // não pode adiantar o passo.
        _stepTimer = Mathf.Max(0f, _stepTimer - Time.deltaTime);
        if (!CanMove || Time.timeScale == 0f || !IsMoving || !IsGrounded) return;

        float stepRate = IsRunning ? settings.runStepRate : settings.walkStepRate;
        stepRate = Mathf.Lerp(stepRate, woundedLimpRate, _woundBlend);

        if (_stepTimer <= 0f)
        {
            // Sem clip no Inspector, usa um passo gerado por código (algumas variações).
            var clip = footstepClip != null ? footstepClip : ProceduralSounds.PlayerStep();
            _leftFoot = !_leftFoot;
            Vector3 feet = groundCheck != null ? groundCheck.position : transform.position;
            _feetSource.transform.position = feet + transform.right * (_leftFoot ? -0.15f : 0.15f);
            _feetSource.pitch = (IsRunning ? 1.1f : 1.0f) * Random.Range(0.94f, 1.06f);
            // Ferido: um pé pisa firme e o outro arrasta (mais grave e mais fraco).
            float volume = IsRunning ? 0.85f : 0.6f;
            if (_woundBlend > 0.5f && _leftFoot)
            {
                _feetSource.pitch *= 0.8f;
                volume *= 0.55f;
            }
            _feetSource.PlayOneShot(clip, volume);
            _stepTimer = 1f / stepRate;
        }
    }
}
