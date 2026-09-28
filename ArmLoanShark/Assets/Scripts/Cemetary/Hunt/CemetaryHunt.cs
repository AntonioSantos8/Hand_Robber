using System.Collections;
using DG.Tweening;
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
    [SerializeField] private float rotationSpeed = 5f;

    [Header("Patrol")]
    [SerializeField] private float patrolWaitTime = 2f;
    [SerializeField] private CemetaryManager cemetaryManager;
    private float chaseTimer = 0f;
    private float idleWaitTimer = 0f;
    private int currentPointIndex = 0;
    private BullyStates state;
    [Header("Movement Control")]
    public bool canMove = true;

    [Header("Jumpscare")]
    [SerializeField] private PlayableDirector jumpscare;
    [SerializeField] private GameObject camToActive;
    private bool jumpscarePlaying;

    private void Awake()
    {
        UnnactiveCamera();
    }

    private void OnEnable()
    {
        if (jumpscare != null) jumpscare.stopped += OnJumpscareStopped;
    }

    private void OnDisable()
    {
        if (jumpscare != null) jumpscare.stopped -= OnJumpscareStopped;
        jumpscarePlaying = false;
        UnnactiveCamera();
    }

    private void OnJumpscareStopped(PlayableDirector director)
    {
        if (director != jumpscare) return;
        jumpscarePlaying = false;
        UnnactiveCamera();
    }

    private void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (patrolPoints.Length == 0)
        {
            canMove = false;
            return;
        }

        agent.updateRotation = false;
        agent.speed = recepSo.patrolSpeed;
        currentPointIndex = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[currentPointIndex].position);
        ChangeState(BullyStates.Walk);
    }
    public void VoltarPatrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        agent.isStopped = false;
        agent.speed = recepSo.patrolSpeed;
        agent.SetDestination(patrolPoints[currentPointIndex].position);

        ChangeState(BullyStates.Walk, true);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !jumpscarePlaying && jumpscare != null)
        {
            jumpscarePlaying = true;
            CameraActive();
            jumpscare.time = 0;
            jumpscare.Play();
        }
    }
    private void Update()
    {
        if (playerT == null || !canMove || patrolPoints.Length == 0)
        {
            if (agent.hasPath) agent.isStopped = true;
            return;
        }

        HandleChaseDetection();

        if (chaseTimer > 0f)
        {
            chaseTimer -= Time.deltaTime;
        }

        if (chaseTimer > 0f && !cemetaryManager.IsHiding)
        {
            FollowPlayer(recepSo.runSpeed);
        }
        else
        {
            if (state == BullyStates.Run)
            {
                agent.speed = recepSo.patrolSpeed;
                currentPointIndex = GetNearestPointIndex();
                agent.SetDestination(patrolPoints[currentPointIndex].position);
                ChangeState(BullyStates.Walk);
            }
            HandlePatrolLogic();
        }

        HandleRotation();
    }

    private void HandleChaseDetection()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, playerT.position);
        bool isPlayerRunning = GameManager.Instance.GetPlayerController().IsRunning;

        if ((isPlayerRunning && distanceToPlayer <= runHearDistance) ||
            (!isPlayerRunning && distanceToPlayer <= walkHearDistance))
        {
            chaseTimer = chaseMemory;
        }
    }

    private void HandlePatrolLogic()
    {
        if (state == BullyStates.Walk)
        {
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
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
                agent.SetDestination(patrolPoints[0].position);
            ChangeState(BullyStates.Walk);
            return;
        }

        int newIndex;
        do
        {
            newIndex = Random.Range(0, patrolPoints.Length);
        } while (newIndex == currentPointIndex);

        currentPointIndex = newIndex;
        agent.SetDestination(patrolPoints[currentPointIndex].position);
        ChangeState(BullyStates.Walk);
    }

    private void HandleRotation()
    {
        if (state == BullyStates.Idle || !agent.hasPath || (agent.pathPending && state != BullyStates.Run)) return;

        Vector3 targetPosition = state == BullyStates.Run ? playerT.position : agent.steeringTarget;
        RotateTowards(targetPosition);
    }

    private void FollowPlayer(float speed)
    {
        if (!canMove) return;
        ChangeState(BullyStates.Run);
        agent.speed = speed;
        agent.isStopped = false;
        agent.SetDestination(playerT.position);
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
        ResetTriggers();
        animator.SetTrigger("Walk");
        agent.speed = recepSo.patrolSpeed;
        agent.isStopped = false;

        if (stepRoutine != null) StopCoroutine(stepRoutine);
        stepRoutine = StartCoroutine(StepLoop(stepIntervalWalk));
    }


    private void StartRun()
    {
        ResetTriggers();
        animator.SetTrigger("Run");
        agent.speed = recepSo.runSpeed;
        agent.isStopped = false;

        if (stepRoutine != null) StopCoroutine(stepRoutine);
        stepRoutine = StartCoroutine(StepLoop(stepIntervalRun));
    }


    private void StartIdle()
    {
        ResetTriggers();
        animator.SetTrigger("Idle");
        agent.isStopped = true;
        if (stepRoutine != null) StopCoroutine(stepRoutine);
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
            if (stepSound != null) stepSound.Play();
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
