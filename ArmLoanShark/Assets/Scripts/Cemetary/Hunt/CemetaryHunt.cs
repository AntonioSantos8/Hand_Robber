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


    [Header("Sound Detection")]
    [SerializeField] private float runHearDistance = 1f;
    [SerializeField] private float walkHearDistance = 1f;
    [SerializeField] private float chaseMemory = 2f;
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

        HandleChaseDetection();

        if (chaseTimer > 0f)
        {
            chaseTimer -= Time.deltaTime;
        }

        bool isHiding = cemetaryManager != null && cemetaryManager.IsHiding;
        if (isHiding && !wasHiding)
            sawPlayerHide = state == BullyStates.Run && DistanceToPlayer() <= seeHideDistance;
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
        }
        else if (chaseTimer > 0f && !isHiding)
        {
            FollowPlayer();
        }
        else
        {
            if (state == BullyStates.Run)
            {
                currentPointIndex = GetNearestPointIndex();
                SetDestination(patrolPoints[currentPointIndex].position);
                ChangeState(BullyStates.Walk);
            }
            HandlePatrolLogic();
        }

        HandleRotation();
    }

    // Para o monstro no lugar. Com a espera zerada, ele retoma a patrulha assim que puder andar de novo.
    private void Halt()
    {
        chaseTimer = 0f;
        idleWaitTimer = 0f;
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

    private void HandleChaseDetection()
    {
        float distanceToPlayer = DistanceToPlayer();
        bool isPlayerRunning = IsPlayerRunning();

        if ((isPlayerRunning && distanceToPlayer <= runHearDistance) ||
            (!isPlayerRunning && distanceToPlayer <= walkHearDistance))
        {
            chaseTimer = chaseMemory;
        }
    }

    private bool IsPlayerRunning()
    {
        if (playerController == null && GameManager.Instance != null)
            playerController = GameManager.Instance.GetPlayerController();
        return playerController != null && playerController.IsRunning;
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
}
