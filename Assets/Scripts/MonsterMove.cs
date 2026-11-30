using UnityEngine;
using UnityEngine.AI;
using Unity.Cinemachine;

public class MonsterMove : MonoBehaviour
{
    public enum MonsterState
    {
        Patrol,
        Alert,
        Attack,
        Search
    }

    [Header("State")]
    public MonsterState CurrentState = MonsterState.Patrol;

    [Header("References")]
    public Transform Npc;
    public NavMeshAgent Agent;
    public Transform[] PatrolPoints;
    public Animator Animator;

    [Header("Movement Speeds")]
    [SerializeField] private float PatrolSpeed = 1.5f;
    [SerializeField] private float SearchSpeed = 2.5f;
    [SerializeField] private float AttackSpeed = 4.5f;

    [Header("Footsteps")]
    [SerializeField] private float footstepInterval = 0.4f;
    [SerializeField] private float minFootstepSpeed = 0.1f;

    private float footstepTimer;

    [Header("Detection")]
    [SerializeField] private float AlertDuration = 2f;
    [SerializeField] private float LostNpcDuration = 5f;
    [SerializeField] private float AlertTurnSpeed = 6f;
    [SerializeField] private float HearingRadius = 4f;

    [Header("Search")]
    [SerializeField] private float SearchDuration = 8f;
    [SerializeField] private float SearchRadius = 6f;
    [SerializeField] private float SearchPauseTime = 1f;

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

    // Hearing radius is multiplied by this while the player is crouching.
    [SerializeField] private float CrouchHearingMultiplier = 0.25f;
    private PlayerMovement playerMovement;

    //Press F1 in play mode to toggle.
    [SerializeField] private bool showStateLabel = true;

    private float shakeTimer;
    private float alertTimer;
    private float lostNpcTimer;
    private float searchTimer;
    private float searchWaitTimer;

    private int currentPatrolIndex;
    private bool monsterStopped;
    private bool seenDuringAlert;

    private Vector3 lastKnownPlayerPosition;
    private GUIStyle stateLabelStyle;

    void Start()
    {
        playerMovement = Npc.GetComponentInParent<PlayerMovement>();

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
        if (Input.GetKeyDown(KeyCode.F1))
            showStateLabel = !showStateLabel;

        if (Npc == null || Agent == null || monsterStopped)
            return;

        if (!Agent.isOnNavMesh)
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

            case MonsterState.Search:
                Search();
                break;
        }

        UpdateAnimation();
        UpdateChaseShake(distanceToNpc);
        UpdateFootsteps();
    }

    // Sensing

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

    bool CanHearPlayer()
    {
        if (Mathf.Abs(Npc.position.y - transform.position.y) > 3f)
            return false;

        float radius = HearingRadius;

        if (playerMovement != null && playerMovement.IsCrouching)
            radius *= CrouchHearingMultiplier;

        return GetPlayerDistance() <= radius;
    }

    bool HasArrived()
    {
        return !Agent.pathPending &&
               (!Agent.hasPath ||
                Agent.remainingDistance <= Agent.stoppingDistance + 0.2f);
    }

    // States

    void Patrol()
    {
        Agent.isStopped = false;
        Agent.speed = PatrolSpeed;

        if (PatrolPoints != null &&
            PatrolPoints.Length > 0 &&
            HasArrived())
        {
            currentPatrolIndex =
                (currentPatrolIndex + 1) % PatrolPoints.Length;

            GetToPoint();
        }

        bool sees = CanSeePlayer();

        if (sees || CanHearPlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            ChangeState(MonsterState.Alert);

            // Set after ChangeState, which resets the flag
            seenDuringAlert = sees;
        }
    }

    void Alert()
    {
        Agent.isStopped = true;

        FaceTowards(lastKnownPlayerPosition);

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            seenDuringAlert = true;
        }
        else if (CanHearPlayer())
        {
            // Keep turning toward the noise
            lastKnownPlayerPosition = Npc.position;
        }

        alertTimer += Time.deltaTime;

        if (alertTimer >= AlertDuration)
        {
            // Saw you at any point: chase. Only heard you: go and look.
            ChangeState(seenDuringAlert
                ? MonsterState.Attack
                : MonsterState.Search);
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

            Agent.SetDestination(lastKnownPlayerPosition);
            return;
        }

        // Lost sight: run to where the player was last seen, then search
        lostNpcTimer += Time.deltaTime;

        if (lostNpcTimer >= LostNpcDuration || HasArrived())
            ChangeState(MonsterState.Search);
    }

    void Search()
    {
        Agent.isStopped = false;
        Agent.speed = AttackSpeed;

        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            ChangeState(MonsterState.Attack);
            return;
        }

        // Hears you nearby: head toward the noise
        if (CanHearPlayer())
        {
            lastKnownPlayerPosition = Npc.position;
            Agent.SetDestination(lastKnownPlayerPosition);
        }

        searchTimer += Time.deltaTime;

        if (searchTimer >= SearchDuration)
        {
            ChangeState(MonsterState.Patrol);
            return;
        }

        if (!HasArrived())
            return;

        // Arrived: look around for a moment, then check somewhere nearby
        searchWaitTimer += Time.deltaTime;

        if (searchWaitTimer < SearchPauseTime)
            return;

        searchWaitTimer = 0f;
        PickSearchPoint();
    }

    void PickSearchPoint()
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 offset = Random.insideUnitCircle * SearchRadius;

            Vector3 candidate = lastKnownPlayerPosition +
                                new Vector3(offset.x, 0f, offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                Agent.SetDestination(hit.position);
                return;
            }
        }
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
            return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(direction),
            AlertTurnSpeed * Time.deltaTime
        );
    }

    void ChangeState(MonsterState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        alertTimer = 0f;
        lostNpcTimer = 0f;
        searchTimer = 0f;
        searchWaitTimer = 0f;
        shakeTimer = 0f;
        seenDuringAlert = false;

        switch (CurrentState)
        {
            case MonsterState.Patrol:

                Agent.speed = PatrolSpeed;
                Agent.isStopped = false;

                GetToPoint();

                break;

            case MonsterState.Alert:

                Agent.isStopped = true;
                Agent.ResetPath();

                break;

            case MonsterState.Attack:

                Agent.speed = AttackSpeed;
                Agent.isStopped = false;

                Agent.SetDestination(Npc.position);

                break;

            case MonsterState.Search:

                Agent.speed = AttackSpeed;
                Agent.isStopped = false;

                Agent.SetDestination(lastKnownPlayerPosition);

                break;
        }

        Debug.Log("Monster State: " + CurrentState);
    }

    // Public API

    public void HearNoise(Vector3 position, float hearingDistance = 20f)
    {
        Debug.Log("HearNoise called at " + position);

        if (monsterStopped || Agent == null || !Agent.isOnNavMesh)
        {
            Debug.Log("HearNoise ignored: monster stopped or not on the NavMesh");
            return;
        }

        if (CurrentState == MonsterState.Attack)
        {
            Debug.Log("HearNoise ignored: monster is already attacking");
            return;
        }

        Vector3 monsterPosition = transform.position;
        Vector3 noisePosition = position;

        monsterPosition.y = 0f;
        noisePosition.y = 0f;

        float distance = Vector3.Distance(monsterPosition, noisePosition);

        // 0 or less = the monster hears it from anywhere
        if (hearingDistance > 0f && distance > hearingDistance)
        {
            Debug.Log("HearNoise ignored: too far (" + distance.ToString("F1") +
                      "m, limit " + hearingDistance + "m)");
            return;
        }

        lastKnownPlayerPosition = position;

        if (CurrentState == MonsterState.Search)
        {
            searchTimer = 0f;
            Agent.SetDestination(position);
        }
        else
        {
            ChangeState(MonsterState.Search);
        }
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

    // Animation / camera shake / footsteps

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

    void UpdateFootsteps()
    {
        // Steps are heard while hunting (chasing or searching), not on patrol
        if (CurrentState != MonsterState.Attack &&
            CurrentState != MonsterState.Search)
        {
            footstepTimer = 0f;
            return;
        }

        if (Agent.velocity.magnitude < minFootstepSpeed)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= footstepInterval)
        {
            footstepTimer = 0f;

            SoundEffectManager.PlaySound("MonsterFootstep");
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

    // Debug visuals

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

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, HearingRadius);
    }
}