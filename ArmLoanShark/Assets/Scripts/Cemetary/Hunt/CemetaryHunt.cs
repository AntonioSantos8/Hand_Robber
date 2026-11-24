using System.Collections;
using DG.Tweening;
using PixeLadder.EasyTransition;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;

public enum BullyStates { Idle, Walk, Run }

public class CemetaryHunt : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform playerT;
    [SerializeField] private ChangeSceneEvent resetSceneEvent;
    private NavMeshAgent agent;
    [SerializeField] private Transform[] patrolPoints;
    private Animator animator;
    private PlayerController playerController;

    [Header("Speeds")]
    [SerializeField] private RecepSO recepSo;
    private Coroutine stepRoutine;
    [SerializeField] private float stepIntervalWalk = 0.6f;
    [SerializeField] private float stepIntervalRun = 0.35f;


    [Header("Visão")]
    [Tooltip("Até onde ele enxerga.")]
    [SerializeField] private float viewDistance = 24f;
    [Tooltip("Abertura do cone de visão (graus). Fora dele (atrás e nos lados) ele só percebe pelo barulho.")]
    [SerializeField, Range(10f, 180f)] private float viewAngle = 110f;
    [Tooltip("Altura dos olhos acima do pé do monstro.")]
    [SerializeField] private float eyeHeight = 1.6f;
    [Tooltip("O que bloqueia a visão e abafa o som: muros, lápides, terreno. Triggers são ignorados.")]
    [SerializeField] private LayerMask sightBlockers = ~0;
    [Tooltip("Segundos pra ter certeza de que é o jogador quando ele está colado nele / no limite da visão.")]
    [SerializeField] private float noticeTimeNear = 0.25f;
    [SerializeField] private float noticeTimeFar = 2.2f;
    [Tooltip("Jogador parado demora mais pra ser notado (multiplica o tempo).")]
    [SerializeField] private float stillNoticeMultiplier = 1.8f;

    [Header("Audição (barulho do jogador)")]
    [Tooltip("Raio do barulho correndo.")]
    [SerializeField] private float runNoiseRadius = 14f;
    [Tooltip("Raio do barulho andando. Parado não faz barulho.")]
    [SerializeField] private float walkNoiseRadius = 4f;
    [Tooltip("Raio do barulho ao cair de um pulo.")]
    [SerializeField] private float landNoiseRadius = 8f;
    [Tooltip("Barulho atrás de muro/lápide chega mais fraco (multiplica o raio).")]
    [SerializeField, Range(0f, 1f)] private float muffledFactor = 0.55f;

    [Header("Comportamento")]
    [Tooltip("Suspeita (0..1) a partir da qual ele sai da patrulha pra investigar.")]
    [SerializeField, Range(0f, 1f)] private float investigateThreshold = 0.3f;
    [Tooltip("Quanto a suspeita cai por segundo sem ver nem ouvir nada.")]
    [SerializeField] private float suspicionDecay = 0.12f;
    [Tooltip("Velocidade investigando = patrulha × isto.")]
    [SerializeField] private float investigateSpeedMultiplier = 1.3f;
    [Tooltip("Segundos olhando em volta no ponto investigado.")]
    [SerializeField] private float investigateLookTime = 4f;
    [Tooltip("Perdeu o jogador de vista: por esse tempo ainda vai atrás de onde ele está (intuição).")]
    [SerializeField] private float chaseMemory = 2f;
    [Tooltip("Segundos procurando no último lugar onde viu o jogador antes de voltar à patrulha.")]
    [SerializeField] private float searchTime = 6f;
    [SerializeField] private AudioSource stepSound;
    [Tooltip("Respiração em loop. Vazio = respiração gerada por código.")]
    [SerializeField] private AudioClip breathClip;
    [SerializeField, Range(0f, 1f)] private float breathVolume = 0.8f;
    private AudioSource stepSource;
    private AudioSource breathSource;
    [SerializeField] private float rotationSpeed = 5f;
    [Tooltip("De quanto em quanto tempo o monstro recalcula o caminho até o jogador durante a perseguição.")]
    [SerializeField] private float chaseRepathInterval = 0.2f;

    [Header("Tension Audio")]
    [Tooltip("Batida do coração do jogador: começa a essa distância do monstro e acelera chegando perto.")]
    [SerializeField] private float heartbeatDistance = 22f;
    [SerializeField, Range(0f, 1f)] private float heartbeatVolume = 0.7f;
    [Tooltip("Tempo mínimo entre dois sustos de \"ele te viu\" (grito + acorde).")]
    [SerializeField] private float chaseStingerCooldown = 10f;
    private float heartbeatTimer;
    private float heartbeatLevel;
    private float nextChaseStingerTime;

    [Header("Patrol")]
    [SerializeField] private float patrolWaitTime = 2f;
    [Tooltip("Se ficar parado esse tempo sem chegar no ponto de patrulha, desiste e escolhe outro.")]
    [SerializeField] private float stuckTimeout = 2f;
    [SerializeField] private CemetaryManager cemetaryManager;

    [Header("Hiding")]
    [Tooltip("Se o monstro estiver perseguindo e a essa distância ou menos quando o jogador entra na cova, ele viu.")]
    [SerializeField] private float seeHideDistance = 15f;
    [Tooltip("Distância da cova em que o monstro arranca o jogador de dentro.")]
    [SerializeField] private float pullDistance = 2.5f;
    private bool wasHiding;
    private bool sawPlayerHide;

    private enum Mind { Patrol, Investigate, Chase, Search }
    private Mind mind = Mind.Patrol;
    private float suspicion;
    private Vector3 lastStimulus;          // último barulho/vulto (investigação)
    private Vector3 lastKnownPosition;     // último lugar onde viu o jogador (perseguição/busca)
    private float lastSeenTime = -999f;    // viu de verdade (decide se viu o jogador entrar na cova)
    private float lastTrackTime = -999f;   // localizou por visão ou barulho (decide se ainda vai direto nele)
    private float mindTimer;               // olhando em volta (investigação/busca)
    private float lookBaseYaw;
    private bool arrivedAtTarget;
    private bool playerVisible;
    private bool playerWasGrounded = true;
    private float senseTimer;
    private float nextAlertSoundTime;
    private const float SenseInterval = 0.1f;

    private float chaseTimer = 0f;
    private float idleWaitTimer = 0f;
    private float repathTimer = 0f;
    private float stuckTimer = 0f;
    private int currentPointIndex = 0;
    private BullyStates state;
    [Header("Movement Control")]
    public bool canMove = true;

    [Header("Animation")]
    [SerializeField] private string idleStateName = "Kneeling Idle";
    [SerializeField] private string walkStateName = "Walking";
    [SerializeField] private string runStateName = "Running Crawl";
    [SerializeField] private float animationBlendTime = 0.25f;

    [Header("Jumpscare")]
    [SerializeField] private PlayableDirector jumpscare;
    [SerializeField] private GameObject camToActive;
    [Tooltip("Tempo mínimo entre um jumpscare e outro.")]
    [SerializeField] private float jumpscareCooldown = 3f;
    private bool jumpscarePlaying;
    private bool lockedPlayer;
    private float nextJumpscareTime;
    private Vector3 startPosition;
    private Quaternion startRotation;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = FindBodyAnimator();
        startPosition = transform.position;
        startRotation = transform.rotation;

        // Quem move o monstro é o NavMeshAgent. Um Rigidbody com física ligada cai com a
        // gravidade e fica brigando com o agente pela posição.
        if (TryGetComponent(out Rigidbody body))
        {
            body.isKinematic = true;
            body.useGravity = false;
        }

        // Fontes de som 3D na altura da cabeça: passos e a respiração em loop.
        stepSource = CreateSource("StepAudio", loop: false, height: 0.3f);
        breathSource = CreateSource("BreathAudio", loop: true, height: 1.4f);
        breathSource.clip = breathClip != null ? breathClip : ProceduralSounds.MonsterBreath();
        breathSource.volume = breathVolume;
        breathSource.time = Random.Range(0f, breathSource.clip.length);
        breathSource.Play();

        UnnactiveCamera();
    }

    private AudioSource CreateSource(string name, bool loop, float height)
    {
        var holder = new GameObject(name).transform;
        holder.SetParent(transform, false);
        holder.localPosition = Vector3.up * height;

        var source = holder.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = 30f;
        source.dopplerLevel = 0f;
        return source;
    }

    private void PlayStep()
    {
        stepSource.pitch = Random.Range(0.85f, 1.05f);
        stepSource.PlayOneShot(ProceduralSounds.MonsterStep(), state == BullyStates.Run ? 1f : 0.7f);
    }

    // Respira mais rápido e mais alto correndo, mais devagar parado; para junto com o pause.
    private void UpdateBreath()
    {
        if (breathSource == null) return;

        if (Time.timeScale == 0f)
        {
            if (breathSource.isPlaying) breathSource.Pause();
            return;
        }
        if (!breathSource.isPlaying) breathSource.UnPause();

        float pitch = state == BullyStates.Run ? 1.2f : state == BullyStates.Idle ? 0.9f : 1f;
        float volume = breathVolume * (state == BullyStates.Run ? 1f : state == BullyStates.Idle ? 0.7f : 0.85f);
        breathSource.pitch = Mathf.MoveTowards(breathSource.pitch, pitch, Time.deltaTime * 0.5f);
        breathSource.volume = Mathf.MoveTowards(breathSource.volume, volume, Time.deltaTime * 0.5f);
    }

    // Coração do jogador: mais rápido e mais alto quanto mais perto o monstro (e no máximo na perseguição).
    // Some escondido longe dele e para junto com o pause/cutscene.
    private void UpdateHeartbeat()
    {
        if (Time.timeScale == 0f || playerT == null) return;

        float target = 0f;
        if (IsExploring() && !jumpscarePlaying)
        {
            float distance = DistanceToPlayer();
            target = Mathf.Clamp01(1f - distance / Mathf.Max(heartbeatDistance, 0.1f));
            if (state == BullyStates.Run) target = Mathf.Max(target, 0.85f);
            if (mind == Mind.Investigate || mind == Mind.Search) target = Mathf.Max(target, 0.55f);
        }
        heartbeatLevel = Mathf.MoveTowards(heartbeatLevel, target, Time.deltaTime * 0.6f);
        if (heartbeatLevel < 0.05f) { heartbeatTimer = 0f; return; }

        heartbeatTimer -= Time.deltaTime;
        if (heartbeatTimer > 0f) return;

        float bpm = Mathf.Lerp(62f, 150f, heartbeatLevel);
        heartbeatTimer = 60f / bpm;
        GameAudio.Play2D(Sfx.Heartbeat, heartbeatVolume * Mathf.Lerp(0.25f, 1f, heartbeatLevel), 0.02f);
    }

    // O objeto raiz tem um Animator vazio (usado só pela Timeline do jumpscare). O Animator
    // que tem as animações de andar/correr fica no modelo, em um objeto filho.
    private Animator FindBodyAnimator()
    {
        foreach (var candidate in GetComponentsInChildren<Animator>(true))
        {
            if (candidate.runtimeAnimatorController != null) return candidate;
        }
        return null;
    }

    private void OnEnable()
    {
        if (breathSource != null && !breathSource.isPlaying) breathSource.Play();
        if (jumpscare != null) jumpscare.stopped += OnJumpscareStopped;
    }

    private void OnDisable()
    {
        if (jumpscare != null) jumpscare.stopped -= OnJumpscareStopped;
        jumpscarePlaying = false;
        UnlockPlayer();
        UnnactiveCamera();

        // O agente perde o caminho e as corrotinas morrem quando o cemitério é desativado.
        // Volta pro Idle sem espera pra retomar a patrulha quando for reativado.
        state = BullyStates.Idle;
        stepRoutine = null;
        idleWaitTimer = 0f;
        chaseTimer = 0f;
        wasHiding = false;
        sawPlayerHide = false;
        ResetMind();
    }

    private void OnJumpscareStopped(PlayableDirector director)
    {
        if (director != jumpscare || !jumpscarePlaying) return;
        jumpscarePlaying = false;
        UnnactiveCamera();
        if (!gameObject.activeInHierarchy)
        {
            UnlockPlayer();
            return;
        }
        ResetHunt();
    }

    private void Start()
    {
        if (patrolPoints.Length == 0)
        {
            canMove = false;
            return;
        }

        agent.updateRotation = false;
        agent.speed = recepSo.patrolSpeed;
        currentPointIndex = Random.Range(0, patrolPoints.Length);
        SetDestination(patrolPoints[currentPointIndex].position);
        ChangeState(BullyStates.Walk);
    }
    public void VoltarPatrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        agent.speed = recepSo.patrolSpeed;
        SetDestination(patrolPoints[currentPointIndex].position);

        ChangeState(BullyStates.Walk, true);
    }
    private void OnTriggerEnter(Collider other) => TryJumpscare(other);
    private void OnTriggerStay(Collider other) => TryJumpscare(other);

    private void TryJumpscare(Collider other)
    {
        if (jumpscarePlaying || jumpscare == null || Time.time < nextJumpscareTime) return;
        if (!other.CompareTag("Player") || !IsExploring()) return;
        if (cemetaryManager != null && cemetaryManager.IsHiding) return;

        StartJumpscare();
    }

    private void StartJumpscare()
    {
        GameAudio.Play2D(Sfx.Jumpscare, 1f, 0f);
        jumpscarePlaying = true;
        Halt();
        LockPlayer();
        CameraActive();
        jumpscare.time = 0;
        jumpscare.Play();
    }

    /// <summary>O jogador morreu de outro jeito (ex.: enterrado na cova): mesmo reset do jumpscare.</summary>
    public void ResetAfterPlayerDeath()
    {
        jumpscarePlaying = false;
        UnnactiveCamera();
        wasHiding = false;
        sawPlayerHide = false;
        ResetHunt();
    }

    // Depois do susto: jogador volta pro spawn do cemitério e o monstro pro lugar onde começou.
    private void ResetHunt()
    {
        Transform spawn = resetSceneEvent != null ? SceneTransitionTarget.FindById(resetSceneEvent.destinationId) : null;
        if (spawn != null && SceneTransitioner.Instance != null)
            SceneTransitioner.Instance.TeleportPlayer(spawn);
        else
            Debug.LogWarning("[CemetaryHunt] Spawn de reset não encontrado; o jogador não foi reposicionado.");

        if (agent.isOnNavMesh) agent.Warp(startPosition);
        transform.rotation = startRotation;
        chaseTimer = 0f;
        ResetMind();
        nextJumpscareTime = Time.time + jumpscareCooldown;

        UnlockPlayer();
        VoltarPatrol();
    }

    private void LockPlayer()
    {
        if (GameDirector.Instance == null) return;
        GameDirector.Instance.SetState(GameState.Cutscene);
        lockedPlayer = true;
    }

    private void UnlockPlayer()
    {
        if (!lockedPlayer) return;
        lockedPlayer = false;
        if (GameDirector.Instance != null && GameDirector.Instance.CurrentState == GameState.Cutscene)
            GameDirector.Instance.SetState(GameState.Exploring);
    }

    // O monstro só caça enquanto o jogador está no controle (não em diálogo, cutscene, pause...).
    private bool IsExploring()
    {
        return GameDirector.Instance == null || GameDirector.Instance.CurrentState == GameState.Exploring;
    }

    private void Update()
    {
        UpdateBreath();
        UpdateHeartbeat();

        if (playerT == null || !canMove || patrolPoints.Length == 0 || jumpscarePlaying || !IsExploring())
        {
            Halt();
            return;
        }

        if (!agent.isOnNavMesh) return;

        senseTimer -= Time.deltaTime;
        if (senseTimer <= 0f)
        {
            senseTimer = SenseInterval;
            Sense(SenseInterval);
        }

        bool isHiding = cemetaryManager != null && cemetaryManager.IsHiding;
        // Só "viu entrar na cova" se estava perseguindo e com o jogador à vista naquele momento.
        if (isHiding && !wasHiding)
            sawPlayerHide = mind == Mind.Chase && Time.time - lastSeenTime < 0.75f && DistanceToPlayer() <= seeHideDistance;
        if (!isHiding) sawPlayerHide = false;
        wasHiding = isHiding;

        if (isHiding && sawPlayerHide)
        {
            // Viu o jogador entrar: vai até a cova e arranca ele de lá.
            FollowPlayer();
            if (ReachedHidingSpot())
            {
                sawPlayerHide = false;
                cemetaryManager.Leave();
                if (jumpscare != null) StartJumpscare();
                return;
            }
            HandleRotation();
            return;
        }

        switch (mind)
        {
            case Mind.Patrol: UpdatePatrol(); break;
            case Mind.Investigate: UpdateInvestigate(); break;
            case Mind.Chase: UpdateChase(isHiding); break;
            case Mind.Search: UpdateSearch(); break;
        }

        HandleRotation();
    }

    // ── Percepção ────────────────────────────────────────────────────────────

    // Olha e escuta (10x por segundo). Visão só no cone da frente e sem nada no meio;
    // audição em volta toda, pelo barulho que o jogador faz, abafada atrás de muros e lápides.
    private void Sense(float dt)
    {
        bool hiding = cemetaryManager != null && cemetaryManager.IsHiding;
        float distance = DistanceToPlayer();
        playerVisible = !hiding && CanSeePlayer(distance);

        bool stimulus = false;
        if (playerVisible)
        {
            stimulus = true;
            lastSeenTime = Time.time;
            lastTrackTime = Time.time;
            lastKnownPosition = playerT.position;
            lastStimulus = playerT.position;

            float near01 = Mathf.Clamp01(distance / Mathf.Max(viewDistance, 0.1f));
            float noticeTime = Mathf.Lerp(noticeTimeNear, noticeTimeFar, near01);
            if (!IsPlayerMoving()) noticeTime *= stillNoticeMultiplier;
            suspicion += dt / Mathf.Max(noticeTime, 0.01f);
        }

        float noise = hiding ? 0f : PlayerNoiseRadius();
        if (noise > 0f && distance <= noise)
        {
            if (!HasLineOfSight(EyePosition(), PlayerChest())) noise *= muffledFactor;
            if (distance <= noise)
            {
                stimulus = true;
                float strength = 1f - distance / noise;
                lastStimulus = playerT.position + Random.insideUnitSphere * Mathf.Lerp(3f, 0.5f, strength);
                lastStimulus.y = playerT.position.y;
                // Perseguindo, ouvir o jogador fugir mantém ele no rastro.
                if (mind == Mind.Chase)
                {
                    lastTrackTime = Time.time;
                    lastKnownPosition = playerT.position;
                }
                // Só pelo barulho ele investiga; só tem certeza (persegue) se for bem pertinho.
                float cap = strength > 0.75f ? 1f : 0.9f;
                suspicion = Mathf.Min(Mathf.Max(suspicion, cap * 0.35f) + strength * 1.5f * dt, Mathf.Max(cap, suspicion));
            }
        }

        if (!stimulus && mind != Mind.Chase) suspicion -= suspicionDecay * dt;
        suspicion = Mathf.Clamp01(suspicion);

        if (suspicion >= 1f && mind != Mind.Chase && (playerVisible || stimulus)) StartChase();
        else if (mind == Mind.Patrol && suspicion >= investigateThreshold) StartInvestigate();
        else if (mind == Mind.Investigate && stimulus) SetInvestigateTarget(lastStimulus);
        else if (mind == Mind.Search && stimulus) StartInvestigate();
    }

    private bool CanSeePlayer(float distance)
    {
        if (distance > viewDistance) return false;
        Vector3 eye = EyePosition();
        Vector3 head = PlayerHead();
        Vector3 toPlayer = head - eye;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;
        return HasLineOfSight(eye, head) || HasLineOfSight(eye, PlayerChest());
    }

    // Nada entre os dois pontos além do próprio jogador (muros, lápides e terreno bloqueiam; triggers não).
    private bool HasLineOfSight(Vector3 from, Vector3 to)
    {
        if (!Physics.Linecast(from, to, out RaycastHit hit, sightBlockers, QueryTriggerInteraction.Ignore)) return true;
        return hit.collider.GetComponentInParent<PlayerController>() != null;
    }

    private Vector3 EyePosition() => transform.position + Vector3.up * eyeHeight;
    private Vector3 PlayerChest() => playerT.position + Vector3.up * 0.9f;

    private Vector3 PlayerHead()
    {
        var cam = Camera.main;
        return cam != null && (cam.transform.position - playerT.position).sqrMagnitude < 9f
            ? cam.transform.position
            : playerT.position + Vector3.up * 1.6f;
    }

    // Raio do barulho que o jogador está fazendo agora.
    private float PlayerNoiseRadius()
    {
        if (playerController == null && GameManager.Instance != null)
            playerController = GameManager.Instance.GetPlayerController();
        if (playerController == null) return 0f;

        float radius = 0f;
        if (playerController.IsRunning) radius = runNoiseRadius;
        else if (playerController.IsMoving) radius = walkNoiseRadius;

        bool grounded = playerController.IsGrounded;
        if (grounded && !playerWasGrounded) radius = Mathf.Max(radius, landNoiseRadius);
        playerWasGrounded = grounded;
        return radius;
    }

    private bool IsPlayerMoving()
    {
        if (playerController == null && GameManager.Instance != null)
            playerController = GameManager.Instance.GetPlayerController();
        return playerController != null && playerController.IsMoving;
    }

    // ── Estados da mente ─────────────────────────────────────────────────────

    private void ResetMind()
    {
        mind = Mind.Patrol;
        suspicion = 0f;
        lastSeenTime = -999f;
        lastTrackTime = -999f;
        mindTimer = 0f;
        playerVisible = false;
    }

    private void UpdatePatrol()
    {
        if (state == BullyStates.Run)
        {
            currentPointIndex = GetNearestPointIndex();
            SetDestination(patrolPoints[currentPointIndex].position);
            ChangeState(BullyStates.Walk);
        }
        HandlePatrolLogic();
    }

    private void StartInvestigate()
    {
        bool fromPatrol = mind == Mind.Patrol;
        mind = Mind.Investigate;
        // Avisa o jogador que ele foi percebido (dá tempo de se esconder).
        if (fromPatrol && Time.time >= nextAlertSoundTime)
        {
            nextAlertSoundTime = Time.time + 8f;
            GameAudio.Play2D(Sfx.StingerLow, 0.45f, 0f);
        }
        SetInvestigateTarget(lastStimulus);
    }

    private void SetInvestigateTarget(Vector3 point)
    {
        arrivedAtTarget = false;
        mindTimer = investigateLookTime;
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)) point = hit.position;
        SetDestination(point);
        if (state != BullyStates.Walk) ChangeState(BullyStates.Walk);
        agent.speed = recepSo.patrolSpeed * investigateSpeedMultiplier;
    }

    private void UpdateInvestigate()
    {
        if (!arrivedAtTarget)
        {
            if (!ReachedDestination()) return;
            arrivedAtTarget = true;
            lookBaseYaw = transform.eulerAngles.y;
            ChangeState(BullyStates.Idle);
        }

        LookAround();
        mindTimer -= Time.deltaTime;
        if (mindTimer > 0f) return;

        mind = Mind.Patrol;
        suspicion = Mathf.Min(suspicion, investigateThreshold * 0.5f);
        idleWaitTimer = 0f;
    }

    private void StartChase()
    {
        mind = Mind.Chase;
        suspicion = 1f;
        chaseTimer = chaseMemory;
        lastTrackTime = Time.time;
        lastKnownPosition = playerT.position;
        FollowPlayer();
    }

    private void UpdateChase(bool isHiding)
    {
        // Vendo o jogador (ou logo depois de perder: intuição) vai direto nele; depois, no último lugar visto.
        bool tracking = !isHiding && (playerVisible || Time.time - lastTrackTime < chaseMemory);
        if (tracking)
        {
            FollowPlayer();
            return;
        }

        if (state != BullyStates.Run) ChangeState(BullyStates.Run);
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = chaseRepathInterval;
            SetDestination(lastKnownPosition);
        }
        if (!ReachedDestination()) return;

        // Chegou onde viu por último e não achou: procura em volta.
        mind = Mind.Search;
        mindTimer = searchTime;
        lookBaseYaw = transform.eulerAngles.y;
        suspicion = Mathf.Max(investigateThreshold, 0.6f);
        ChangeState(BullyStates.Idle);
    }

    private void UpdateSearch()
    {
        LookAround();
        mindTimer -= Time.deltaTime;
        if (mindTimer > 0f) return;

        mind = Mind.Patrol;
        suspicion = 0.2f;
        idleWaitTimer = 0f;
    }

    // Parado, vira o corpo de um lado pro outro procurando.
    private void LookAround()
    {
        float yaw = lookBaseYaw + Mathf.Sin(Time.time * 0.9f) * 75f;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 2.5f);
    }

    private bool ReachedDestination()
    {
        if (agent.pathPending) return false;
        if (!agent.hasPath) return true;
        bool moving = agent.velocity.sqrMagnitude > 0.01f;
        stuckTimer = moving ? 0f : stuckTimer + Time.deltaTime;
        if (stuckTimer > stuckTimeout) { stuckTimer = 0f; return true; }
        return agent.remainingDistance <= agent.stoppingDistance + 0.6f;
    }

    // Para o monstro no lugar. Com a espera zerada, ele retoma a patrulha assim que puder andar de novo.
    private void Halt()
    {
        chaseTimer = 0f;
        idleWaitTimer = 0f;
        if (mind != Mind.Patrol)
        {
            mind = Mind.Patrol;
            suspicion = Mathf.Min(suspicion, investigateThreshold * 0.5f);
        }
        if (state != BullyStates.Idle) ChangeState(BullyStates.Idle);
        else SetStopped(true);
    }

    private float DistanceToPlayer()
    {
        return Vector3.Distance(transform.position, playerT.position);
    }

    // Chegou na cova: perto o bastante, ou no ponto mais próximo que o NavMesh deixa chegar.
    private bool ReachedHidingSpot()
    {
        Vector3 toPlayer = playerT.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        if (distance <= pullDistance) return true;

        bool arrived = !agent.pathPending && agent.hasPath && agent.remainingDistance <= agent.stoppingDistance + 0.5f;
        return arrived && distance <= pullDistance * 3f;
    }

    private void HandlePatrolLogic()
    {
        if (state == BullyStates.Walk)
        {
            bool arrived = !agent.pathPending && agent.remainingDistance < 0.5f;

            bool moving = agent.pathPending || agent.velocity.sqrMagnitude > 0.01f;
            stuckTimer = moving ? 0f : stuckTimer + Time.deltaTime;

            if (arrived || stuckTimer > stuckTimeout)
            {
                stuckTimer = 0f;
                ChangeState(BullyStates.Idle);
                idleWaitTimer = patrolWaitTime;
            }
        }
        else if (state == BullyStates.Idle)
        {
            idleWaitTimer -= Time.deltaTime;
            if (idleWaitTimer <= 0f)
            {
                GoToNextPatrolPoint();
            }
        }
    }

    private void GoToNextPatrolPoint()
    {
        if (patrolPoints.Length <= 1)
        {
            if (patrolPoints.Length == 1)
                SetDestination(patrolPoints[0].position);
            ChangeState(BullyStates.Walk);
            return;
        }

        int newIndex;
        do
        {
            newIndex = Random.Range(0, patrolPoints.Length);
        } while (newIndex == currentPointIndex);

        currentPointIndex = newIndex;
        SetDestination(patrolPoints[currentPointIndex].position);
        ChangeState(BullyStates.Walk);
    }

    private void HandleRotation()
    {
        if (mind == Mind.Chase && playerVisible && DistanceToPlayer() < 6f)
        {
            RotateTowards(playerT.position);
            return;
        }
        if (state == BullyStates.Idle || !agent.hasPath) return;

        // Olha pra onde está andando (próxima curva do caminho), não através das paredes.
        RotateTowards(agent.steeringTarget);
    }

    private void FollowPlayer()
    {
        if (state != BullyStates.Run)
        {
            ChangeState(BullyStates.Run);
            repathTimer = 0f;
        }

        // Pedir um caminho novo todo frame cancela o cálculo anterior antes de terminar,
        // e o monstro trava quando o caminho é longo ou o jogador está num lugar inalcançável.
        repathTimer -= Time.deltaTime;
        if (repathTimer > 0f) return;
        repathTimer = chaseRepathInterval;
        SetDestination(playerT.position);
    }

    private void SetDestination(Vector3 position)
    {
        if (agent.isOnNavMesh) agent.SetDestination(position);
    }

    private void SetStopped(bool stopped)
    {
        if (agent.isOnNavMesh) agent.isStopped = stopped;
    }

    private void RotateTowards(Vector3 target)
    {
        Vector3 direction = (target - transform.position).normalized;
        direction.y = 0;
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            float currentRotationSpeed = state == BullyStates.Run ? rotationSpeed * 1.5f : rotationSpeed;
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * currentRotationSpeed);
        }
    }

    public void ChangeState(BullyStates newState, bool forceAnimation = false)
    {
        if (state == newState && !forceAnimation)
            return;

        state = newState;
        ManageStates();
    }

    private void ManageStates()
    {
        switch (state)
        {
            case BullyStates.Walk: StartWalk(); break;
            case BullyStates.Run: StartRun(); break;
            case BullyStates.Idle: StartIdle(); break;
        }
    }
    public void CameraActive()
    {
        if (camToActive != null) camToActive.SetActive(true);
    }
    public void UnnactiveCamera()
    {
        if (camToActive != null) camToActive.SetActive(false);
    }
    private void StartWalk()
    {
        PlayAnimation("Walk", walkStateName);
        agent.speed = recepSo.patrolSpeed;
        SetStopped(false);
        stuckTimer = 0f;

        if (stepRoutine != null) StopCoroutine(stepRoutine);
        stepRoutine = StartCoroutine(StepLoop(stepIntervalWalk));
    }


    private void StartRun()
    {
        // Começou a perseguir: grito do monstro + acorde de susto (não a cada repath, só quando "acha" o jogador).
        if (Time.time >= nextChaseStingerTime && IsExploring())
        {
            nextChaseStingerTime = Time.time + chaseStingerCooldown;
            GameAudio.PlayAt(Sfx.MonsterScreech, transform.position + Vector3.up * 1.2f, 1f, 3f, 40f);
            GameAudio.Play2D(Sfx.Stinger, 0.75f, 0f);
        }
        PlayAnimation("Run", runStateName);
        agent.speed = recepSo.runSpeed;
        SetStopped(false);

        if (stepRoutine != null) StopCoroutine(stepRoutine);
        stepRoutine = StartCoroutine(StepLoop(stepIntervalRun));
    }


    private void StartIdle()
    {
        PlayAnimation("Idle", idleStateName);
        SetStopped(true);
        if (agent.isOnNavMesh) agent.velocity = Vector3.zero;
        if (stepRoutine != null) StopCoroutine(stepRoutine);
    }

    // Vai direto pro estado da animação. O Animator Controller não tem transição de
    // Idle -> Run, então só com triggers o monstro perseguia na pose de parado.
    private void PlayAnimation(string trigger, string stateName)
    {
        if (animator == null) return;
        ResetTriggers();

        int stateHash = Animator.StringToHash(stateName);
        if (animator.HasState(0, stateHash))
            animator.CrossFadeInFixedTime(stateHash, animationBlendTime);
        else
            animator.SetTrigger(trigger);
    }

    private void ResetTriggers()
    {
        animator.ResetTrigger("Walk");
        animator.ResetTrigger("Run");
        animator.ResetTrigger("Idle");
    }
    private IEnumerator StepLoop(float interval)
    {
        while (state == BullyStates.Walk || state == BullyStates.Run)
        {
            if (stepSound != null && stepSound.clip != null) stepSound.Play();
            else PlayStep();
            yield return new WaitForSeconds(interval);
        }
    }

    private int GetNearestPointIndex()
    {
        int index = 0;
        float minDist = float.MaxValue;
        for (int j = 0; j < patrolPoints.Length; j++)
        {
            float d = Vector3.Distance(transform.position, patrolPoints[j].position);
            if (d < minDist)
            {
                minDist = d;
                index = j;
            }
        }
        return index;
    }

    // Cone de visão (amarelo) e raios de barulho correndo/andando (laranja/verde) com o monstro selecionado.
    private void OnDrawGizmosSelected()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.8f);
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(eye, eye + left * viewDistance);
        Gizmos.DrawLine(eye, eye + right * viewDistance);
        Vector3 previous = eye + left * viewDistance;
        for (int i = 1; i <= 16; i++)
        {
            Vector3 next = eye + Quaternion.Euler(0f, -viewAngle * 0.5f + viewAngle * i / 16f, 0f) * transform.forward * viewDistance;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, runNoiseRadius);
        Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, walkNoiseRadius);
    }
}
