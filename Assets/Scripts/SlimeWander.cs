using UnityEngine;
using UnityEngine.AI;

public enum SlimeState
{
    Wander,
    Chase
}

public class SlimeWander : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;
    private EnemyHealth enemyHealth;
    private Transform player;
    private PlayerStats playerStats;

    [Header("Đi dạo (Wander)")]
    public float wanderRadius = 8f;      // Bán kính đi dạo xung quanh
    public float waitTime = 3f;          // Thời gian đứng chờ trước khi nhảy tiếp
    public float wanderSpeed = 2.2f;

    [Header("Truy đuổi & Tấn công (Chase)")]
    [Min(1f)]
    public float aggroRadius = 7f;       // Bán kính phát hiện người chơi để đuổi theo
    [Min(1f)]
    public float loseAggroRadius = 12f;  // Khoảng cách tối đa trước khi bỏ cuộc
    public float hitAggroDuration = 8f;  // Thời gian duy trì truy đuổi sau khi bị đánh
    public float chaseSpeed = 3.8f;
    [Min(0.5f)]
    public float attackRange = 1.65f;
    [Min(0f)]
    public float attackDamage = 10f;
    [Min(0.2f)]
    public float attackCooldown = 1.4f;
    public float groundHeightOffset = 0.45f;

    public SlimeState CurrentState { get; private set; } = SlimeState.Wander;
    public bool isKnockedBack { get; private set; } = false;

    private float timer;
    private float forcedChaseTimer;
    private float knockbackTimer;
    private float nextAttackTime;
    private Vector3 spawnOrigin;
    private Vector3 fallbackTarget;
    private bool hasFallbackTarget = false;

    void Awake()
    {
        EnsureCollider();
        enemyHealth = GetComponent<EnemyHealth>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        spawnOrigin = transform.position;
    }

    void OnEnable()
    {
        if (enemyHealth == null) enemyHealth = GetComponent<EnemyHealth>();
        if (enemyHealth != null)
            enemyHealth.OnDamaged += HandleDamaged;
    }

    void OnDisable()
    {
        if (enemyHealth != null)
            enemyHealth.OnDamaged -= HandleDamaged;
    }

    void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponent<Animator>();

        timer = waitTime;
        FindPlayer();
    }

    void Update()
    {
        if (enemyHealth != null && enemyHealth.IsDead)
        {
            StopMovement();
            return;
        }

        if (TimeManager.Instance != null && TimeManager.Instance.IsSleeping)
        {
            StopMovement();
            return;
        }

        if (player == null)
            FindPlayer();

        if (forcedChaseTimer > 0f)
            forcedChaseTimer -= Time.deltaTime;

        if (knockbackTimer > 0f || isKnockedBack)
        {
            knockbackTimer = Mathf.Max(0f, knockbackTimer - Time.deltaTime);
            isKnockedBack = knockbackTimer > 0f;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.isStopped = true;
            UpdateAnimator(false);
            return;
        }

        UpdateStateAndBehavior();
    }

    public void NotifyKnockback(float duration = 0.2f)
    {
        knockbackTimer = Mathf.Max(knockbackTimer, Mathf.Max(0.05f, duration));
        isKnockedBack = true;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            if (agent.hasPath)
                agent.ResetPath();
            agent.velocity = Vector3.zero;
        }
        hasFallbackTarget = false;
    }

    private void HandleDamaged(Transform attacker)
    {
        if (attacker != null)
        {
            player = attacker;
            if (playerStats == null)
                playerStats = attacker.GetComponent<PlayerStats>();
        }

        forcedChaseTimer = hitAggroDuration;
        CurrentState = SlimeState.Chase;
    }

    private void UpdateStateAndBehavior()
    {
        bool useNavMesh = agent != null && agent.enabled && agent.isOnNavMesh;
        float distToPlayer = player != null
            ? Vector3.Distance(FlattenXZ(transform.position), FlattenXZ(player.position))
            : float.MaxValue;

        if (player != null)
        {
            if (distToPlayer <= aggroRadius || forcedChaseTimer > 0f)
                CurrentState = SlimeState.Chase;
            else if (CurrentState == SlimeState.Chase && distToPlayer > Mathf.Max(aggroRadius, loseAggroRadius))
                CurrentState = SlimeState.Wander;
        }
        else
        {
            CurrentState = SlimeState.Wander;
        }

        bool isMoving = false;

        if (CurrentState == SlimeState.Chase && player != null)
        {
            FacePosition(player.position);

            if (distToPlayer <= attackRange)
                TryAttackPlayer();

            // Giữ khoảng dừng nhỏ hơn attackRange để Slime không khựng/trượt liên tục khi người chơi vừa chạy vừa đánh
            float holdDistance = Mathf.Max(0.95f, attackRange * 0.78f);
            if (distToPlayer <= holdDistance)
            {
                if (useNavMesh)
                {
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                isMoving = false;
            }
            else
            {
                if (useNavMesh)
                {
                    agent.speed = chaseSpeed;
                    agent.isStopped = false;
                    agent.SetDestination(player.position);
                    isMoving = agent.velocity.magnitude > 0.05f || distToPlayer > holdDistance;
                }
                else
                {
                    isMoving = MoveDirectlyToward(player.position, chaseSpeed);
                }
            }
        }
        else
        {
            timer += Time.deltaTime;
            if (timer >= waitTime)
            {
                if (useNavMesh)
                {
                    agent.speed = wanderSpeed;
                    agent.isStopped = false;
                    Vector3 newPos = RandomNavSphere(spawnOrigin, wanderRadius, -1);
                    agent.SetDestination(newPos);
                }
                else
                {
                    Vector2 rand = Random.insideUnitCircle * wanderRadius;
                    fallbackTarget = new Vector3(spawnOrigin.x + rand.x, transform.position.y, spawnOrigin.z + rand.y);
                    hasFallbackTarget = true;
                }
                timer = 0f;
            }

            if (useNavMesh)
            {
                isMoving = agent.velocity.magnitude > 0.1f;
            }
            else if (hasFallbackTarget)
            {
                isMoving = MoveDirectlyToward(fallbackTarget, wanderSpeed);
                if (!isMoving)
                    hasFallbackTarget = false;
            }
        }

        UpdateAnimator(isMoving);
    }

    private void TryAttackPlayer()
    {
        if (Time.time < nextAttackTime || attackDamage <= 0f) return;
        nextAttackTime = Time.time + attackCooldown;

        PlayerStats targetStats = ResolvePlayerStats();
        if (targetStats != null)
        {
            targetStats.TakeDamage(attackDamage, transform.position);
            Debug.Log($"{gameObject.name} tấn công người chơi gây {attackDamage:0.#} sát thương!");
        }
    }

    private bool MoveDirectlyToward(Vector3 targetPos, float speed)
    {
        Vector3 delta = FlattenXZ(targetPos) - FlattenXZ(transform.position);
        float sqrDist = delta.sqrMagnitude;
        if (sqrDist <= 0.15f * 0.15f)
            return false;

        Vector3 dir = delta.normalized;
        FaceDirection(dir);
        Vector3 nextPos = transform.position + dir * (speed * Time.deltaTime);

        if (Physics.Raycast(nextPos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                nextPos.y = hit.point.y + groundHeightOffset;
        }

        transform.position = nextPos;
        return true;
    }

    private void StopMovement()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        hasFallbackTarget = false;
        UpdateAnimator(false);
    }

    private void FacePosition(Vector3 targetPos)
    {
        Vector3 dir = FlattenXZ(targetPos) - FlattenXZ(transform.position);
        if (dir.sqrMagnitude > 0.001f)
            FaceDirection(dir.normalized);
    }

    private void FaceDirection(Vector3 dir)
    {
        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
    }

    private void UpdateAnimator(bool moving)
    {
        if (animator != null)
            animator.SetBool("isMoving", moving);
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerStats = playerObj.GetComponent<PlayerStats>();
        }
    }

    private PlayerStats ResolvePlayerStats()
    {
        if (playerStats == null && player != null)
            playerStats = player.GetComponent<PlayerStats>();
        if (playerStats == null)
            playerStats = PlayerStats.Instance != null ? PlayerStats.Instance : FindAnyObjectByType<PlayerStats>();
        return playerStats;
    }

    private void EnsureCollider()
    {
        if (GetComponentInChildren<Collider>(true) != null) return;

        SphereCollider col = gameObject.AddComponent<SphereCollider>();
        col.center = new Vector3(0f, 0.3f, 0f);
        col.radius = 0.85f;
    }

    private static Vector3 FlattenXZ(Vector3 v)
    {
        return new Vector3(v.x, 0f, v.z);
    }

    public static Vector3 RandomNavSphere(Vector3 origin, float dist, int layermask)
    {
        Vector3 randDirection = Random.insideUnitSphere * dist;
        randDirection += origin;
        if (NavMesh.SamplePosition(randDirection, out NavMeshHit navHit, dist, layermask))
            return navHit.position;
        return origin;
    }
}