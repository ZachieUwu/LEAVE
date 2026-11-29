
using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

public class MonsterMove : MonoBehaviour
{
    public enum MonsterState
    {
        Patrol,
        Alert,
        Attack
    }

    [Header("State")]
    public MonsterState CurrentState = MonsterState.Patrol;

    [Header("References")]
    public Transform Npc;
    public NavMeshAgent Agent;
    public Transform[] PatrolPoints;
    public Animator Animator;

    [SerializeField] private Chase chase;

    [Header("Movement Speeds")]
    [SerializeField] private float PatrolSpeed = 1.5f;
    [SerializeField] private float AttackSpeed = 4.5f;

    [Header("Detection")]
    [SerializeField] private float AlertDuration = 2f;
    [SerializeField] private float LostNpcDuration = 5f;

    [Header("Field Of View")]
    [SerializeField] private float FieldOfView = 120f;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private float playerEyeHeight = 1f;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private LayerMask obstacleLayer;

    [Header("Animation")]
    [SerializeField] private float AnimationDamp = 0.1f;

    [Header("Alert Camera Shake")]
    [SerializeField] private float alertShakeInterval = 1f;
    [SerializeField] private float alertShakeForce = 0.08f;

    [Header("Chase Camera Shake")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField] private float shakeInterval = 0.3f;
    [SerializeField] private float maxShakeDistance = 10f;
    [SerializeField] private float minShakeDistance = 2f;
    [SerializeField] private float minShakeForce = 0.05f;
    [SerializeField] private float maxShakeForce = 0.4f;

    private float shakeTimer;
    private float alertTimer;
    private float lostNpcTimer;

    private int currentPatrolIndex;
    private bool monsterStopped;

    private Vector3 lastKnownPlayerPosition;

    void Start()
    {
        if (chase == null)
            chase = FindAnyObjectByType<Chase>();

        if (Agent == null)
            Agent = GetComponent<NavMeshAgent>();

        if (Animator == null)
            Animator = GetComponentInChildren<Animator>();

        if (Agent == null)
        {
            Debug.LogError("MonsterMove: NavMeshAgent is missing!");
            enabled = false;
            return;
        }

        if (Npc == null)
        {
            Debug.LogError("MonsterMove: Player reference is missing!");
            enabled = false;
            return;
        }

        Agent.isStopped = false;
        Agent.speed = PatrolSpeed;

        lastKnownPlayerPosition = Npc.position;

        GetToPoint();
    }

    void Update()
    {
        if (Npc == null || Agent == null || monsterStopped)
            return;

        float distanceToNpc = GetPlayerDistance();

        switch (CurrentState)
        {
            case MonsterState.Patrol:
                Patrol();
                break;

            case MonsterState.Alert:
                Alert();
                break;

            case MonsterState.Attack:
                Attack();
                break;
        }

        UpdateAnimation();
        UpdateChaseShake(distanceToNpc);
    }

    float GetPlayerDistance()
    {
        Vector3 monsterPosition = transform.position;
        Vector3 playerPosition = Npc.position;

        monsterPosition.y = 0f;
        playerPosition.y = 0f;

        return Vector3.Distance(monsterPosition, playerPosition);
    }

    bool CanSeePlayer()
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPosition = Npc.position + Vector3.up * playerEyeHeight;

        Vector3 directionToPlayer = targetPosition - eyePosition;

        Vector3 flatDirection = directionToPlayer;
        flatDirection.y = 0f;

        if (flatDirection.sqrMagnitude < 0.001f)
            return true;

        float angle = Vector3.Angle(transform.forward, flatDirection);

        if (angle > FieldOfView * 0.5f)
            return false;

        int detectionMask = playerLayer.value | obstacleLayer.value;

        bool hitSomething = Physics.Raycast(
            eyePosition,
            directionToPlayer.normalized,
            out RaycastHit hit,
            50f,
            detectionMask,
            QueryTriggerInteraction.Ignore
        );

        Debug.DrawRay(
            eyePosition,
            directionToPlayer.normalized * 100f,
            hitSomething ? Color.green : Color.red
        );

        if (!hitSomething)
            return false;

        // Check whether the first object hit is the player
        return hit.transform == Npc ||
               hit.transform.IsChildOf(Npc);
    }

    void Patrol()
    {
        Agent.isStopped = false;
        Agent.speed = PatrolSpeed;

        if (PatrolPoints != null &&
            PatrolPoints.Length > 0 &&
            !Agent.pathPending &&
            Agent.remainingDistance <= Agent.stoppingDistance + 0.1f)
        {
            currentPatrolIndex =
                (currentPatrolIndex + 1) % PatrolPoints.Length;

            GetToPoint();
        }

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            ChangeState(MonsterState.Alert);
        }
    }

    void Alert()
    {
        Agent.isStopped = true;

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            lostNpcTimer = 0f;

            alertTimer += Time.deltaTime;

            if (alertTimer >= AlertDuration)
            {
                ChangeState(MonsterState.Attack);
            }
        }
        else
        {
            lostNpcTimer += Time.deltaTime;

            if (lostNpcTimer >= LostNpcDuration)
            {
                ChangeState(MonsterState.Patrol);
            }
        }
    }

    void Attack()
    {
        Agent.isStopped = false;
        Agent.speed = AttackSpeed;

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            lostNpcTimer = 0f;
        }
        else
        {
            lostNpcTimer += Time.deltaTime;

            if (lostNpcTimer >= LostNpcDuration)
            {
                ChangeState(MonsterState.Patrol);
                return;
            }
        }

        Agent.SetDestination(lastKnownPlayerPosition);
    }

    void ChangeState(MonsterState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        alertTimer = 0f;
        lostNpcTimer = 0f;
        shakeTimer = 0f;

        switch (CurrentState)
        {
            case MonsterState.Patrol:

                Agent.speed = PatrolSpeed;
                Agent.isStopped = false;

                if (chase != null)
                    chase.FadeOutAmbience();

                GetToPoint();

                break;

            case MonsterState.Alert:

                Agent.isStopped = true;
                Agent.ResetPath();

                SoundEffectManager.PlaySound("Alert");

                if (chase != null)
                    chase.FadeOutAmbience();

                break;

            case MonsterState.Attack:

                Agent.speed = AttackSpeed;
                Agent.isStopped = false;

                SoundEffectManager.PlaySound("MonsterScream");

                if (chase != null)
                    chase.FadeInAmbience();
                else
                    Debug.LogWarning(
                        "MonsterMove: Chase reference is missing!"
                    );

                Agent.SetDestination(Npc.position);

                break;
        }

        Debug.Log("Monster State: " + CurrentState);
    }

    void UpdateAnimation()
    {
        if (Animator == null)
            return;

        float movementSpeed = Agent.velocity.magnitude;

        Animator.SetFloat(
            "Speed",
            movementSpeed,
            AnimationDamp,
            Time.deltaTime
        );
    }

    void UpdateChaseShake(float distance)
    {
        if (impulseSource == null)
            return;

        shakeTimer += Time.deltaTime;

        switch (CurrentState)
        {
            case MonsterState.Alert:

                if (shakeTimer >= alertShakeInterval)
                {
                    shakeTimer = 0f;

                    impulseSource.GenerateImpulseWithForce(
                        alertShakeForce
                    );
                }

                break;

            case MonsterState.Attack:

                if (shakeTimer >= shakeInterval)
                {
                    shakeTimer = 0f;

                    float intensity = Mathf.InverseLerp(
                        maxShakeDistance,
                        minShakeDistance,
                        distance
                    );

                    float force = Mathf.Lerp(
                        minShakeForce,
                        maxShakeForce,
                        intensity
                    );

                    impulseSource.GenerateImpulseWithForce(force);
                }

                break;

            default:

                shakeTimer = 0f;
                break;
        }
    }

    void GetToPoint()
    {
        if (PatrolPoints == null || PatrolPoints.Length == 0)
            return;

        if (PatrolPoints[currentPatrolIndex] == null)
            return;

        Agent.SetDestination(
            PatrolPoints[currentPatrolIndex].position
        );
    }

    public void StopMonster()
    {
        monsterStopped = true;

        if (Agent != null)
        {
            Agent.isStopped = true;
            Agent.ResetPath();
        }

        if (Animator != null)
            Animator.speed = 0f;

        enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 leftBoundary =
            Quaternion.Euler(0f, -FieldOfView / 2f, 0f)
            * transform.forward;

        Vector3 rightBoundary =
            Quaternion.Euler(0f, FieldOfView / 2f, 0f)
            * transform.forward;

        Gizmos.color = Color.cyan;

        Gizmos.DrawRay(
            transform.position + Vector3.up * eyeHeight,
            leftBoundary * 10f
        );

        Gizmos.DrawRay(
            transform.position + Vector3.up * eyeHeight,
            rightBoundary * 10f
        );
    }
}
