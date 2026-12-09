using UnityEngine;
using UnityEngine.AI;

public enum GuardState
{
    Patrol,
    Suspicious,
    Chase,
    Attack,
    Return
}

[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public class GuardAI : MonoBehaviour
{
    [Header("Patrulha")]
    public Transform[] waypoints;
    public Transform spawnPoint;
    public float patrolSpeed = 1.8f;
    public float stoppingDistance = 0.2f;
    public float destinationUpdateInterval = 0.25f;
    public float destinationChangeThreshold = 0.5f;
    public float engagementRadius = 1.25f;

    [Header("Limite da Arena")]
    public Bounds patrolBounds;
    public Bounds combatBounds;
    public bool limitToPatrolArea = true;
    public float arenaPadding = 3f;

    [Header("Visão")]
    public float viewDistance = 12f;
    public float viewAngle = 60f;
    public float eyeHeight = 1.5f;
    public float memoryDuration = 6f;
    public LayerMask obstacleMask;

    [Header("Combate")]
    public float chaseSpeed = 6.2f;
    public float attackRange = 2f;
    public float attackExitRange = 2.5f;
    public float attackCooldown = 1.5f;
    public int damage = 10;

    [Header("Referências")]
    public Animator animator;
    public string attackTrigger = "Attack";

    private NavMeshAgent agent;
    private Transform player;
    private Health playerHealth;
    private GuardState state;
    private bool hasState;
    private bool hasSpeedParameter;
    private bool hasAttackTrigger;
    private bool warnedMissingRoute;
    private int waypointIndex;
    private int speedParameter;
    private float stateTimer;
    private float lostSightTimer;
    private float nextAttackTime;
    private Vector3 lastSeenPosition;
    private Vector3 lastDestination;
    private float nextDestinationUpdate;
    private NavMeshPath candidatePath;
    private bool hasDestination;
    private bool arenaCombatAlert;
    private bool encounterLocked;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        NeutralizarMovimentadoresExtras();
        agent.updateRotation = false;
        agent.stoppingDistance = stoppingDistance;
        speedParameter = Animator.StringToHash("Speed");
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        obstacleMask &= ~(1 << LayerMask.NameToLayer("Player"));
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float)
                    hasSpeedParameter = true;
                if (parameter.name == attackTrigger && parameter.type == AnimatorControllerParameterType.Trigger)
                    hasAttackTrigger = true;
            }
        }
    }

    private void NeutralizarMovimentadoresExtras()
    {
        foreach (GuardAI otherAI in GetComponentsInChildren<GuardAI>(true))
        {
            if (otherAI == this)
                continue;
            otherAI.enabled = false;
            Debug.LogError($"{name}: GuardAI duplicado em {otherAI.name} foi desativado.", otherAI);
        }

        foreach (NavMeshAgent otherAgent in GetComponentsInChildren<NavMeshAgent>(true))
        {
            if (otherAgent == agent)
                continue;
            otherAgent.enabled = false;
            Debug.LogError($"{name}: NavMeshAgent extra em {otherAgent.name} foi desativado.", otherAgent);
        }

        foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>(true))
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
                body.useGravity = false;
                Debug.LogError($"{name}: Rigidbody dinâmico em {body.name} foi tornado cinemático para manter a navegação pela NavMesh.", body);
            }
        }

        foreach (CharacterController controller in GetComponentsInChildren<CharacterController>(true))
        {
            if (controller.enabled)
            {
                controller.enabled = false;
                Debug.LogError($"{name}: CharacterController extra em {controller.name} foi desativado.", controller);
            }
        }
    }

    private void Start()
    {
        if (!agent.isOnNavMesh)
        {
            Debug.LogError($"{name}: spawn fora da NavMesh. Corrija o SpawnPoint e rode BipRPG > Aula 3 > Auditar e Corrigir Sentinelas.", this);
            return;
        }

        if (encounterLocked)
        {
            PararAgente();
            return;
        }

        if (spawnPoint != null && Vector3.Distance(transform.position, spawnPoint.position) > 0.35f)
            Debug.LogError($"{name}: posição inicial difere do SpawnPoint em {Vector3.Distance(transform.position, spawnPoint.position):F2} m. A IA não reposicionará o personagem automaticamente.", this);

        candidatePath = new NavMeshPath();
        LocalizarJogador();
        if (arenaCombatAlert && player != null)
        {
            ChangeState(GuardState.Chase);
            return;
        }
        if (waypoints == null || waypoints.Length == 0)
        {
            if (!warnedMissingRoute)
            {
                Debug.LogWarning($"{name}: rota sem waypoints atribuídos.", this);
                warnedMissingRoute = true;
            }
            return;
        }

        waypointIndex = Mathf.Clamp(waypointIndex, 0, waypoints.Length - 1);
        ChangeState(GuardState.Patrol);
    }

    private void Update()
    {
        if (encounterLocked)
            return;

        LocalizarJogador();
        if (agent == null || !agent.isOnNavMesh)
            return;

        bool seesPlayer = CanSeePlayer();
        switch (state)
        {
            case GuardState.Patrol:
                UpdatePatrol(seesPlayer);
                break;
            case GuardState.Suspicious:
                UpdateSuspicious(seesPlayer);
                break;
            case GuardState.Chase:
                UpdateChase(seesPlayer);
                break;
            case GuardState.Attack:
                UpdateAttack(seesPlayer);
                break;
            case GuardState.Return:
                UpdateReturn(seesPlayer);
                break;
        }

        if (hasSpeedParameter)
            animator.SetFloat(speedParameter, Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(0.01f, chaseSpeed)), 0.12f, Time.deltaTime);
    }

    private void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastSeenPosition = player.position;
            ChangeState(GuardState.Chase);
            return;
        }

        if (!TemWaypoints())
            return;

        agent.isStopped = false;
        agent.speed = patrolSpeed;
        if (!AtualizarDestino(waypoints[waypointIndex].position))
            agent.isStopped = true;
        VirarPara(agent.steeringTarget);

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + stoppingDistance)
            waypointIndex = (waypointIndex + 1) % waypoints.Length;
    }

    private void UpdateSuspicious(bool seesPlayer)
    {
        stateTimer += Time.deltaTime;
        agent.isStopped = true;
        if (seesPlayer)
        {
            lastSeenPosition = player.position;
            lostSightTimer = 0f;
            VirarPara(lastSeenPosition);
            if (stateTimer >= 1f)
                ChangeState(GuardState.Chase);
        }
        else
        {
            lostSightTimer += Time.deltaTime;
            VirarPara(lastSeenPosition);
            if (lostSightTimer >= 2f)
                ChangeState(GuardState.Return);
        }
    }

    private void UpdateChase(bool seesPlayer)
    {
        if (playerHealth != null && playerHealth.Current <= 0)
        {
            ChangeState(GuardState.Return);
            return;
        }

        if (player != null && !DentroDaArea(player.position))
        {
            ChangeState(GuardState.Return);
            return;
        }

        if (seesPlayer)
        {
            lastSeenPosition = player.position;
            lostSightTimer = 0f;
            if (Vector3.Distance(transform.position, player.position) <= attackRange)
            {
                ChangeState(GuardState.Attack);
                return;
            }
        }
        else
        {
            lostSightTimer += Time.deltaTime;
            if (lostSightTimer >= memoryDuration && !arenaCombatAlert)
            {
                ChangeState(GuardState.Return);
                return;
            }
            if (arenaCombatAlert && lostSightTimer >= memoryDuration
                && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
            {
                agent.isStopped = true;
                VirarPara(lastSeenPosition);
                return;
            }
        }

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        Vector3 destination = lastSeenPosition;
        if (seesPlayer && player != null && Vector3.Distance(transform.position, player.position) <= attackRange + 2f)
            destination = CalcularPosicaoDeAproximacao();
        if (!AtualizarDestino(destination))
        {
            if (!seesPlayer || destination == lastSeenPosition || !AtualizarDestino(lastSeenPosition, true))
                agent.isStopped = true;
        }
        else
            agent.isStopped = false;
        VirarPara(agent.steeringTarget);
    }

    private void UpdateAttack(bool seesPlayer)
    {
        if (player == null || (playerHealth != null && playerHealth.Current <= 0))
        {
            ChangeState(GuardState.Return);
            return;
        }

        if (!DentroDaArea(player.position))
        {
            ChangeState(GuardState.Return);
            return;
        }

        if (!seesPlayer)
        {
            lostSightTimer += Time.deltaTime;
            if (lostSightTimer >= memoryDuration && !arenaCombatAlert)
            {
                ChangeState(GuardState.Return);
                return;
            }
            if (lostSightTimer >= memoryDuration && arenaCombatAlert)
            {
                ChangeState(GuardState.Chase);
                return;
            }

            agent.isStopped = false;
            agent.speed = chaseSpeed;
            if (!AtualizarDestino(lastSeenPosition))
                agent.isStopped = true;
            VirarPara(agent.steeringTarget);
            return;
        }

        lastSeenPosition = player.position;
        lostSightTimer = 0f;

        agent.isStopped = true;
        VirarPara(player.position);
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > attackExitRange)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        if (distance <= attackRange && Time.time >= nextAttackTime && playerHealth != null)
        {
            if (hasAttackTrigger && animator != null)
                animator.SetTrigger(attackTrigger);
            playerHealth.TakeDamage(damage);
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    private void UpdateReturn(bool seesPlayer)
    {
        if (seesPlayer)
        {
            lastSeenPosition = player.position;
            ChangeState(GuardState.Chase);
            return;
        }

        if (!TemWaypoints())
            return;

        agent.isStopped = false;
        agent.speed = patrolSpeed;
        if (!AtualizarDestino(waypoints[waypointIndex].position))
            agent.isStopped = true;
        VirarPara(agent.steeringTarget);
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + stoppingDistance)
            ChangeState(GuardState.Patrol);
    }

    private bool CanSeePlayer()
    {
        if (player == null || (playerHealth != null && playerHealth.Current <= 0) || !DentroDaAreaDeCombate(player.position))
            return false;

        Vector3 eyes = transform.position + Vector3.up * eyeHeight;
        Vector3 targetPoint = player.position + Vector3.up * 1f;
        Vector3 toPlayer = targetPoint - eyes;
        if (toPlayer.sqrMagnitude > viewDistance * viewDistance)
            return false;

        Vector3 flatDirection = Vector3.ProjectOnPlane(toPlayer, Vector3.up);
        if (flatDirection.sqrMagnitude > 0.001f && Vector3.Angle(transform.forward, flatDirection) > viewAngle * 0.5f)
            return false;

        return !Physics.Linecast(eyes, targetPoint, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private Vector3 CalcularPosicaoDeAproximacao()
    {
        Vector3 radial = transform.position - player.position;
        if (radial.sqrMagnitude < 0.001f)
            radial = transform.forward;
        radial = Vector3.ProjectOnPlane(radial, Vector3.up).normalized;
        return player.position + radial * engagementRadius;
    }

    private void ChangeState(GuardState next)
    {
        if (hasState && state == next)
            return;

        bool hadPreviousState = hasState;
        GuardState previous = state;
        state = next;
        hasState = true;
        stateTimer = 0f;
        lostSightTimer = 0f;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = next == GuardState.Suspicious || next == GuardState.Attack;
            agent.speed = next == GuardState.Chase ? chaseSpeed : patrolSpeed;
            hasDestination = false;
            if (next == GuardState.Patrol || next == GuardState.Return)
                DefinirDestinoDoWaypoint();
            else if (next == GuardState.Chase)
                AtualizarDestino(lastSeenPosition, true);
        }

        if (next == GuardState.Attack)
            nextAttackTime = Time.time;

        Debug.Log($"{name}: {(hadPreviousState ? previous.ToString() : "Inicial")} -> {next}", this);
    }

    private void DefinirDestinoDoWaypoint()
    {
        if (TemWaypoints())
            AtualizarDestino(waypoints[waypointIndex].position, true);
    }

    private bool AtualizarDestino(Vector3 destination, bool force = false)
    {
        if (agent == null || !agent.isOnNavMesh)
            return false;

        if (!force && !hasDestination && Time.time < nextDestinationUpdate)
            return false;

        if (!DentroDaArea(destination))
            return InvalidarDestino();

        bool targetMoved = !hasDestination
            || (destination - lastDestination).sqrMagnitude >= destinationChangeThreshold * destinationChangeThreshold;
        bool pathUnavailable = !agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete;
        if (!force && hasDestination)
        {
            if (Time.time < nextDestinationUpdate)
                return true;
            if (!targetMoved && !pathUnavailable)
                return true;
        }

        if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, 1f, agent.areaMask))
            return InvalidarDestino();
        if (!DentroDaArea(hit.position))
            return InvalidarDestino();

        if (candidatePath == null)
            candidatePath = new NavMeshPath();
        if (!NavMesh.CalculatePath(agent.nextPosition, hit.position, agent.areaMask, candidatePath)
            || candidatePath.status != NavMeshPathStatus.PathComplete)
            return InvalidarDestino();

        Vector3[] corners = candidatePath.corners;
        for (int i = 0; i < corners.Length; i++)
            if (!DentroDaArea(corners[i]))
                return InvalidarDestino();

        if (!agent.SetDestination(hit.position))
            return InvalidarDestino();

        lastDestination = destination;
        nextDestinationUpdate = Time.time + Mathf.Max(0.05f, destinationUpdateInterval);
        hasDestination = true;
        agent.isStopped = false;
        return true;
    }

    private bool InvalidarDestino()
    {
        hasDestination = false;
        nextDestinationUpdate = Time.time + Mathf.Max(0.05f, destinationUpdateInterval);
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        return false;
    }

    private bool TemWaypoints()
    {
        if (waypoints != null && waypoints.Length > 0)
            return true;
        if (!warnedMissingRoute)
        {
            Debug.LogWarning($"{name}: rota sem waypoints atribuídos.", this);
            warnedMissingRoute = true;
        }
        return false;
    }

    private void LocalizarJogador()
    {
        if (player != null)
            return;
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target == null)
            return;
        player = target.transform;
        playerHealth = target.GetComponent<Health>();
    }

    public void AlertPlayer(Transform target, bool maintainAlert)
    {
        if (target == null)
            return;
        player = target;
        playerHealth = target.GetComponent<Health>();
        arenaCombatAlert = maintainAlert;
        lastSeenPosition = target.position;
        lostSightTimer = 0f;
        if (agent != null && agent.isOnNavMesh)
            ChangeState(GuardState.Chase);
    }

    public void SetEncounterLocked(bool locked)
    {
        encounterLocked = locked;
        if (locked)
        {
            hasDestination = false;
            PararAgente();
        }
    }

    public void ClearArenaAlert()
    {
        arenaCombatAlert = false;
        if (state == GuardState.Chase || state == GuardState.Attack)
            ChangeState(GuardState.Return);
    }

    private bool DentroDaArea(Vector3 position)
    {
        if (!limitToPatrolArea || patrolBounds.size.x <= 0f || patrolBounds.size.z <= 0f)
            return true;
        Bounds bounds = (state == GuardState.Chase || state == GuardState.Attack || arenaCombatAlert)
            && combatBounds.size.x > 0f && combatBounds.size.z > 0f
            ? combatBounds
            : patrolBounds;
        return DentroDoRetangulo(bounds, position);
    }

    private bool DentroDaAreaDeCombate(Vector3 position)
    {
        if (!limitToPatrolArea)
            return true;
        Bounds bounds = combatBounds.size.x > 0f && combatBounds.size.z > 0f ? combatBounds : patrolBounds;
        if (bounds.size.x <= 0f || bounds.size.z <= 0f)
            return true;
        return DentroDoRetangulo(bounds, position);
    }

    private static bool DentroDoRetangulo(Bounds bounds, Vector3 position)
    {
        return position.x >= bounds.min.x && position.x <= bounds.max.x
            && position.z >= bounds.min.z && position.z <= bounds.max.z;
    }

    private void PararAgente()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        agent.isStopped = true;
        agent.ResetPath();
    }

    private void VirarPara(Vector3 targetPosition)
    {
        Vector3 direction = Vector3.ProjectOnPlane(targetPosition - transform.position, Vector3.up);
        if (direction.sqrMagnitude < 0.001f)
            return;
        Quaternion look = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, 8f * Time.deltaTime);
    }

    private void OnValidate()
    {
        obstacleMask &= ~(1 << LayerMask.NameToLayer("Player"));
        patrolSpeed = Mathf.Max(0f, patrolSpeed);
        chaseSpeed = Mathf.Max(0f, chaseSpeed);
        destinationUpdateInterval = Mathf.Max(0.05f, destinationUpdateInterval);
        destinationChangeThreshold = Mathf.Max(0.1f, destinationChangeThreshold);
        engagementRadius = Mathf.Max(0.5f, engagementRadius);
        arenaPadding = Mathf.Max(0f, arenaPadding);
        viewDistance = Mathf.Max(0f, viewDistance);
        viewAngle = Mathf.Clamp(viewAngle, 0f, 360f);
        memoryDuration = Mathf.Max(0.5f, memoryDuration);
        attackRange = Mathf.Max(0f, attackRange);
        attackExitRange = Mathf.Max(attackRange, attackExitRange);
        attackCooldown = Mathf.Max(0.1f, attackCooldown);
        damage = Mathf.Max(0, damage);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, viewDistance);
        float halfAngle = viewAngle * 0.5f;
        Vector3 left = Quaternion.Euler(0f, -halfAngle, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, halfAngle, 0f) * transform.forward;
        Gizmos.DrawLine(origin, origin + left * viewDistance);
        Gizmos.DrawLine(origin, origin + right * viewDistance);
        Vector3 previous = origin + left * viewDistance;
        const int segments = 24;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -halfAngle + viewAngle * i / segments;
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 next = origin + direction * viewDistance;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }

        if (limitToPatrolArea && patrolBounds.size.x > 0f && patrolBounds.size.z > 0f)
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.8f);
            Gizmos.DrawWireCube(patrolBounds.center, patrolBounds.size);
        }
        if (combatBounds.size.x > 0f && combatBounds.size.z > 0f)
        {
            Gizmos.color = new Color(1f, 0.35f, 0.12f, 0.7f);
            Gizmos.DrawWireCube(combatBounds.center, combatBounds.size);
        }
    }
}
