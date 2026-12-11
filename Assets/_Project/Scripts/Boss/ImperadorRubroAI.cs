using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
[DisallowMultipleComponent]
public class ImperadorRubroAI : MonoBehaviour, IStunnable
{
    private enum State { Dormant, Awakening, Chase, Shield, ChargeWindup, Charging, Recovery, Stunned, Roar, Spikes, Summon, Dead }

    [Header("Encontro")]
    public string bossName = "Imperador_Rubro";
    public float activationDistance = 18f;
    public float memoryDuration = 8f;
    public bool encounterUnlocked = true;
    public bool wakeUp;
    public float awakenTime = 2f;
    public Transform spawnPoint;
    public BossHUD hud;
    public ArenaBossEncounter arenaEncounter;

    [Header("Navegação")]
    public float movementSpeed = 3.5f;
    public float acceleration = 6f;
    public float angularSpeed = 180f;
    public float destinationUpdateInterval = 0.25f;
    public float destinationChangeThreshold = 0.6f;
    public float stoppingDistance = 0.8f;
    public LayerMask obstacleMask;

    [Header("Fase 1 — Golpe e investida")]
    public float shieldRange = 4f;
    public int shieldDamage = 20;
    public float shieldHitDelay = 0.6f;
    public float shieldHitRange = 4.5f;
    public float shieldCooldown = 2.6f;
    public float chargeRange = 10f;
    public float chargeSpeed = 14f;
    public float chargeCooldown = 6f;
    public int chargeDamage = 30;
    public float chargeHitRadius = 1.8f;
    public float chargeDuration = 1.8f;
    public float recoverDuration = 1.5f;
    public float stunDuration = 3f;

    [Header("Fase 2 — Poderes rubros")]
    [Range(0.1f, 0.9f)] public float phaseTwoHealth = 0.5f;
    public float spikeCooldown = 8f;
    public float spikeRadius = 4f;
    public float spikeDamageRadius = 1.2f;
    public int spikeDamage = 15;
    public float spikeWarning = 1f;
    public Transform[] summonPoints;
    public GameObject sentinelPrefab;
    public SpikeMarker spikeMarkerPrefab;
    public GameObject corePrefab;
    public Light furyLight;

    [Header("Animações")]
    public Animator animator;
    public string awakenTrigger = "Awaken";
    public string shieldTrigger = "Strike";
    public string chargeTrigger = "Charge";
    public string stunTrigger = "Stunned";
    public string roarTrigger = "Roar";
    public string spikeTrigger = "Slam";
    public string summonTrigger = "Summon";
    public string deathTrigger = "Death";

    [Header("Compatibilidade com prefabs anteriores")]
    public float attackCooldown = 3.5f;
    public int heavyDamage = 36;
    public int energyDamage = 20;
    public float energyRange = 24f;
    public BossProjectile energyProjectilePrefab;
    public Transform projectilePoint;
    public float deathDelay = 2f;

    public int Phase { get; private set; } = 1;
    public bool CanBeStunned { get; private set; }
    public bool Summoned { get; private set; }

    private NavMeshAgent agent;
    private Health health;
    private Transform player;
    private Health playerHealth;
    private State state = State.Dormant;
    private NavMeshPath path;
    private Vector3 lastKnownPosition;
    private Vector3 lastDestination;
    private float stateTimer;
    private float lostSightTimer;
    private float nextDestinationTime;
    private float nextChargeTime;
    private float nextShieldTime;
    private float nextSpikesTime;
    private float activeRecoveryDuration = 1.5f;
    private bool hasDestination;
    private bool roarPlayed;
    private bool chargeHit;
    private bool shieldHit;
    private int chargesRemaining;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        path = new NavMeshPath();
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) obstacleMask &= ~(1 << playerLayer);
        if (furyLight != null) furyLight.enabled = false;
        if (health != null) health.OnDeath.AddListener(AoMorrer);
    }

    private void Start()
    {
        LocalizarJogador();
        if (agent == null || !agent.enabled)
        {
            Debug.LogError($"{name}: NavMeshAgent ausente ou desativado.", this);
            enabled = false;
            return;
        }
        if (!agent.isOnNavMesh)
        {
            Vector3 desired = spawnPoint != null ? spawnPoint.position : transform.position;
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 5f, agent.areaMask))
            {
                agent.Warp(hit.position);
                Debug.LogWarning($"{name}: ajustado ao ponto navegável próximo do spawn.", this);
            }
            if (!agent.isOnNavMesh)
            {
                Debug.LogError($"{name}: sem NavMesh próxima ao BossSpawnPoint; IA pausada.", this);
                enabled = false;
                return;
            }
        }
        AlinharVisualAoPiso(agent.nextPosition.y);
        agent.updateRotation = false;
        agent.speed = movementSpeed;
        agent.acceleration = acceleration;
        agent.angularSpeed = angularSpeed;
        agent.stoppingDistance = stoppingDistance;
        agent.autoRepath = true;
        if (!encounterUnlocked) Trancar();
        else if (wakeUp && player != null && PodeVerJogador()) IniciarDespertar();
    }

    public void AlinharVisualAoPiso(float alturaDoPiso)
    {
        Transform visual = transform.Find("Visual_Imperador_Rubro");
        if (visual == null)
            return;

        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        float menorY = float.PositiveInfinity;
        foreach (Renderer item in renderers)
        {
            if (item != null && item.enabled)
                menorY = Mathf.Min(menorY, item.bounds.min.y);
        }
        if (float.IsPositiveInfinity(menorY))
            return;

        float ajuste = alturaDoPiso + 0.03f - menorY;
        if (Mathf.Abs(ajuste) > 0.005f)
            visual.position += Vector3.up * ajuste;
    }

    private void Update()
    {
#if UNITY_EDITOR
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f1Key.wasPressedThisFrame && encounterUnlocked)
        {
            wakeUp = true;
            if (state == State.Dormant) IniciarDespertar();
        }
        if (keyboard != null && keyboard.f2Key.wasPressedThisFrame && health != null) health.TakeDamage(50);
        if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) TryStun();
#endif
        if (state == State.Dead || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        LocalizarJogador();
        if (health == null || health.Current <= 0) return;
        if (!encounterUnlocked)
        {
            Trancar();
            if (player != null)
                VirarPara(player.position);
            return;
        }
        if (player == null || (playerHealth != null && playerHealth.Current <= 0)) { PararAgente(); return; }

        bool seesPlayer = PodeVerJogador();
        if (seesPlayer) { lastKnownPosition = player.position; lostSightTimer = 0f; }
        else if (state != State.Dormant && state != State.Awakening) lostSightTimer += Time.deltaTime;
        VerificarFase();
        if (state == State.Dormant)
        {
            if (wakeUp && seesPlayer && Vector3.Distance(transform.position, player.position) <= activationDistance) IniciarDespertar();
            return;
        }
        stateTimer += Time.deltaTime;
        switch (state)
        {
            case State.Awakening: AtualizarDespertar(); break;
            case State.Chase: AtualizarPerseguicao(seesPlayer); break;
            case State.Shield: AtualizarGolpeEscudo(); break;
            case State.ChargeWindup: AtualizarPreparacaoInvestida(); break;
            case State.Charging: AtualizarInvestida(); break;
            case State.Recovery: AtualizarRecuperacao(); break;
            case State.Stunned: AtualizarAtordoamento(); break;
            case State.Roar: AtualizarRugido(); break;
            case State.Spikes: AtualizarChuvaEspinhos(); break;
            case State.Summon: AtualizarInvocacao(); break;
        }
    }

    public void SetEncounterUnlocked(bool unlocked)
    {
        encounterUnlocked = unlocked;
        if (!unlocked) { wakeUp = false; Trancar(); }
        else
        {
            wakeUp = true;
            if (state == State.Dead)
                return;
            if (state == State.Dormant)
            {
                if (player == null)
                    LocalizarJogador();
                if (player != null)
                {
                    lastKnownPosition = player.position;
                    lostSightTimer = 0f;
                    IniciarDespertar();
                }
            }
            if (health != null && state != State.Roar && state != State.Awakening) health.invulnerable = false;
        }
    }

    public void TryStun()
    {
        if (!CanBeStunned || state != State.Recovery || health == null || health.Current <= 0) return;
        CanBeStunned = false;
        health.damageMultiplier = 2f;
        state = State.Stunned;
        stateTimer = 0f;
        PararAgente();
        AcionarGatilho(stunTrigger);
        Aviso("ATORDOADO — SEUS DISPAROS CAUSAM DANO EXTRA");
        LogEstado(state);
    }

    private void IniciarDespertar()
    {
        if (!encounterUnlocked || state == State.Dead) return;
        wakeUp = true;
        state = State.Awakening;
        stateTimer = 0f;
        CanBeStunned = false;
        health.invulnerable = true;
        PararAgente();
        hud?.Show(health, bossName);
        AcionarGatilho(awakenTrigger);
        Aviso("O IMPERADOR RUBRO DESPERTA");
        LogEstado(state);
    }

    private void AtualizarDespertar()
    {
        if (stateTimer < awakenTime) return;
        health.invulnerable = false;
        if (Phase == 2 && !roarPlayed) IniciarRugido();
        else MudarEstado(State.Chase);
    }

    private void VerificarFase()
    {
        if (Phase != 1 || health.Current > health.maxHealth * phaseTwoHealth) return;
        Phase = 2;
        if (furyLight != null) furyLight.enabled = true;
        Debug.Log("Imperador_Rubro entrou na Fase 2: Fúria Rubra.", this);
        if (state != State.Dormant && state != State.Awakening) IniciarRugido();
    }

    private void IniciarRugido()
    {
        if (roarPlayed || state == State.Dead) return;
        roarPlayed = true;
        state = State.Roar;
        stateTimer = 0f;
        CanBeStunned = false;
        health.invulnerable = true;
        PararAgente();
        AcionarGatilho(roarTrigger);
        Aviso("RUGIDO RUBRO — FASE 2");
        LogEstado(state);
    }

    private void AtualizarRugido()
    {
        if (stateTimer < 2f) return;
        health.invulnerable = false;
        nextSpikesTime = Time.time + 1f;
        if (!Summoned && summonPoints != null && summonPoints.Length > 0) IniciarInvocacao();
        else MudarEstado(State.Chase);
    }

    private void AtualizarPerseguicao(bool seesPlayer)
    {
        if (player == null) return;
        float distance = Vector3.Distance(transform.position, player.position);
        if (seesPlayer)
        {
            if (Phase == 2 && !Summoned && summonPoints != null && summonPoints.Length > 0) { IniciarInvocacao(); return; }
            if (Phase == 2 && distance <= activationDistance && Time.time >= nextSpikesTime) { IniciarChuvaEspinhos(); return; }
            if (distance <= shieldRange && Time.time >= nextShieldTime) { IniciarGolpeEscudo(); return; }
            if (distance >= chargeRange && Time.time >= nextChargeTime) { IniciarInvestidaComAviso(); return; }
        }
        if (!seesPlayer && lostSightTimer >= memoryDuration)
        {
            PararAgente();
            MudarEstado(State.Dormant);
            if (hud != null) hud.SetWarning("O IMPERADOR PROCURA O JOGADOR");
            return;
        }
        Vector3 destination = seesPlayer ? player.position : lastKnownPosition;
        if (AtualizarDestino(destination))
        {
            agent.isStopped = false;
            agent.speed = movementSpeed * (Phase == 2 ? 1.18f : 1f);
            VirarPara(agent.steeringTarget);
        }
        else
        {
            agent.isStopped = false;
            agent.speed = movementSpeed;
            if (agent.hasPath) VirarPara(agent.steeringTarget);
        }
    }

    private void IniciarGolpeEscudo()
    {
        state = State.Shield;
        stateTimer = 0f;
        shieldHit = false;
        nextShieldTime = Time.time + shieldCooldown;
        PararAgente();
        AcionarGatilho(shieldTrigger);
        Aviso("GOLPE DE ESCUDO — DESVIE!");
        LogEstado(state);
    }

    private void AtualizarGolpeEscudo()
    {
        VirarPara(player.position);
        if (!shieldHit && stateTimer >= shieldHitDelay)
        {
            shieldHit = true;
            if (Vector3.Distance(transform.position, player.position) <= shieldHitRange && PodeVerJogador()) playerHealth?.TakeDamage(shieldDamage);
            IniciarRecuperacao(recoverDuration);
        }
    }

    private void IniciarInvestidaComAviso()
    {
        state = State.ChargeWindup;
        stateTimer = 0f;
        chargesRemaining = Phase == 2 ? 2 : 1;
        nextChargeTime = Time.time + chargeCooldown;
        PararAgente();
        AcionarGatilho(chargeTrigger);
        Aviso("INVESTIDA — DESVIE DA LINHA DE ATAQUE!");
        LogEstado(state);
    }

    private void AtualizarPreparacaoInvestida()
    {
        VirarPara(player.position);
        if (stateTimer >= 1f) IniciarTrechoInvestida();
    }

    private void IniciarTrechoInvestida()
    {
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit hit, 3f, agent.areaMask)
            || !NavMesh.CalculatePath(agent.nextPosition, hit.position, agent.areaMask, path)
            || path.status != NavMeshPathStatus.PathComplete)
        {
            IniciarRecuperacao(recoverDuration);
            return;
        }
        chargeHit = false;
        stateTimer = 0f;
        agent.autoBraking = false;
        agent.speed = chargeSpeed;
        agent.isStopped = false;
        if (!agent.SetDestination(hit.position)) { agent.autoBraking = true; IniciarRecuperacao(recoverDuration); return; }
        MudarEstado(State.Charging);
    }

    private void AtualizarInvestida()
    {
        VirarPara(agent.steeringTarget);
        if (!chargeHit && Vector3.Distance(transform.position, player.position) <= chargeHitRadius && PodeVerJogador())
        {
            playerHealth?.TakeDamage(chargeDamage);
            chargeHit = true;
            EncerrarTrechoInvestida();
            return;
        }
        if (stateTimer < chargeDuration && (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.2f)) return;
        EncerrarTrechoInvestida();
    }

    private void EncerrarTrechoInvestida()
    {
        agent.autoBraking = true;
        agent.speed = movementSpeed;
        if (chargesRemaining > 1)
        {
            chargesRemaining--;
            stateTimer = 0f;
            state = State.ChargeWindup;
            agent.isStopped = true;
            AcionarGatilho(chargeTrigger);
            Aviso("SEGUNDA INVESTIDA — DESVIE!");
            LogEstado(state);
        }
        else IniciarRecuperacao(recoverDuration);
    }

    private void IniciarChuvaEspinhos()
    {
        state = State.Spikes;
        stateTimer = 0f;
        nextSpikesTime = Time.time + spikeCooldown;
        PararAgente();
        AcionarGatilho(spikeTrigger);
        Aviso("ESPINHOS RUBROS — SAIA DAS MARCAS!");
        CriarMarcasDeEspinhos();
        LogEstado(state);
    }

    private void AtualizarChuvaEspinhos()
    {
        if (stateTimer >= spikeWarning + 0.25f) IniciarRecuperacao(1.2f);
    }

    private void CriarMarcasDeEspinhos()
    {
        if (player == null) return;
        for (int i = 0; i < 5; i++)
        {
            Vector2 offset = Random.insideUnitCircle * spikeRadius;
            Vector3 desired = player.position + new Vector3(offset.x, 0f, offset.y);
            if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 2f, agent.areaMask)) continue;
            SpikeMarker marker;
            if (spikeMarkerPrefab != null) marker = Instantiate(spikeMarkerPrefab, hit.position, Quaternion.identity);
            else
            {
                GameObject markerObject = new GameObject("SpikeMarker_Rubro");
                markerObject.transform.position = hit.position;
                marker = markerObject.AddComponent<SpikeMarker>();
            }
            marker.warningDuration = spikeWarning;
            marker.Initialize(player, spikeDamage, spikeDamageRadius);
        }
    }

    private void IniciarInvocacao()
    {
        state = State.Summon;
        stateTimer = 0f;
        PararAgente();
        AcionarGatilho(summonTrigger);
        Aviso("O IMPERADOR INVOCA SENTINELAS!");
        LogEstado(state);
    }

    private void AtualizarInvocacao()
    {
        if (stateTimer < 0.8f) return;
        Summoned = true;
        if (sentinelPrefab == null || summonPoints == null)
        {
            Debug.LogWarning("Imperador_Rubro: prefab de Sentinela ou pontos de invocação não configurados.", this);
            IniciarRecuperacao(recoverDuration);
            return;
        }
        NavMeshAgent prefabAgent = sentinelPrefab.GetComponent<NavMeshAgent>();
        int areaMask = prefabAgent != null ? prefabAgent.areaMask : NavMesh.AllAreas;
        foreach (Transform point in summonPoints)
        {
            if (point == null || !NavMesh.SamplePosition(point.position, out NavMeshHit hit, 3f, areaMask)) continue;
            GameObject summoned = Instantiate(sentinelPrefab, hit.position, point.rotation);
            summoned.name = "Sentinela_Invocado";
            GuardAI guard = summoned.GetComponent<GuardAI>();
            if (guard == null) continue;
            guard.waypoints = summonPoints;
            guard.spawnPoint = point;
            guard.limitToPatrolArea = true;
            if (arenaEncounter != null && arenaEncounter.arenaCenter != null)
                guard.patrolBounds = new Bounds(arenaEncounter.arenaCenter.position, new Vector3(arenaEncounter.arenaRadius * 2f, 8f, arenaEncounter.arenaRadius * 2f));
            guard.AlertPlayer(player, true);
            arenaEncounter?.RegisterSentinel(guard);
        }
        IniciarRecuperacao(recoverDuration);
    }

    private void IniciarRecuperacao(float duration)
    {
        state = State.Recovery;
        stateTimer = 0f;
        CanBeStunned = true;
        health.damageMultiplier = 1f;
        agent.autoBraking = true;
        agent.speed = movementSpeed;
        PararAgente();
        activeRecoveryDuration = Mathf.Max(0.2f, duration);
        Aviso("RECUPERAÇÃO — USE O PULSO PARA ATORDOAR");
        LogEstado(state);
    }

    private void AtualizarRecuperacao()
    {
        if (stateTimer < activeRecoveryDuration) return;
        CanBeStunned = false;
        health.damageMultiplier = 1f;
        if (hud != null) hud.SetWarning(string.Empty);
        MudarEstado(State.Chase);
    }

    private void AtualizarAtordoamento()
    {
        if (stateTimer < stunDuration) return;
        health.damageMultiplier = 1f;
        if (hud != null) hud.SetWarning(string.Empty);
        MudarEstado(State.Chase);
    }

    private void MudarEstado(State next)
    {
        if (state == next) return;
        State previous = state;
        state = next;
        stateTimer = 0f;
        Debug.Log($"{name}: {previous} -> {next} (Fase {Phase}).", this);
    }

    private bool AtualizarDestino(Vector3 destination)
    {
        if (agent == null || !agent.isOnNavMesh) return false;
        bool moved = !hasDestination || (destination - lastDestination).sqrMagnitude >= destinationChangeThreshold * destinationChangeThreshold;
        bool pathValid = agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete;
        if (hasDestination && pathValid && Time.time < nextDestinationTime) return true;
        if (hasDestination && !moved && pathValid)
        {
            nextDestinationTime = Time.time + Mathf.Max(0.05f, destinationUpdateInterval);
            return true;
        }
        if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, 2f, agent.areaMask)) return false;
        if (!NavMesh.CalculatePath(agent.nextPosition, hit.position, agent.areaMask, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        if (!agent.SetDestination(hit.position)) return false;
        lastDestination = destination;
        hasDestination = true;
        nextDestinationTime = Time.time + Mathf.Max(0.05f, destinationUpdateInterval);
        return true;
    }

    private bool PodeVerJogador()
    {
        if (player == null) return false;
        Vector3 origin = transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up;
        Vector3 direction = target - origin;
        float distance = direction.magnitude;
        if (distance < 0.01f) return true;
        return !Physics.Raycast(origin, direction / distance, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private void LocalizarJogador()
    {
        if (player != null) return;
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target == null) return;
        player = target.transform;
        playerHealth = target.GetComponent<Health>();
    }

    private void VirarPara(Vector3 targetPosition)
    {
        Vector3 direction = Vector3.ProjectOnPlane(targetPosition - transform.position, Vector3.up);
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction.normalized, Vector3.up), angularSpeed * Time.deltaTime);
    }

    private void PararAgente()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.ResetPath();
        hasDestination = false;
    }

    private void Trancar()
    {
        if (health != null) health.invulnerable = true;
        CanBeStunned = false;
        if (state != State.Dead) state = State.Dormant;
        PararAgente();
        if (hud != null) hud.HideEncounter();
    }

    private void CriarNucleo()
    {
        if (corePrefab != null) { Instantiate(corePrefab, transform.position + Vector3.up, Quaternion.identity); return; }
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Nucleo_Rubro";
        core.transform.position = transform.position + Vector3.up;
        core.transform.localScale = Vector3.one * 0.55f;
        Collider collider = core.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = core.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader != null)
        {
            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.1f, 0.9f, 1f));
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.1f, 0.9f, 1f));
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(0.05f, 0.8f, 1f) * 2f);
            }
            renderer.sharedMaterial = material;
        }
    }

    private void AoMorrer()
    {
        if (state == State.Dead) return;
        MudarEstado(State.Dead);
        health.damageMultiplier = 1f;
        health.invulnerable = true;
        CanBeStunned = false;
        PararAgente();
        if (agent != null) agent.enabled = false;
        AcionarGatilho(deathTrigger);
        QuestFlags.BossDefeated = true;
        CriarNucleo();
        if (hud != null) hud.ShowVictory();
    }

    private void Aviso(string message) { if (hud != null) hud.SetWarning(message); }

    private void AcionarGatilho(string trigger)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(trigger)) return;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == trigger)
            {
                animator.SetTrigger(trigger);
                return;
            }
    }

    private void LogEstado(State newState) { Debug.Log($"{name}: entrou em {newState} (Fase {Phase}).", this); }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDeath.RemoveListener(AoMorrer);
            health.damageMultiplier = 1f;
        }
    }

    private void OnValidate()
    {
        activationDistance = Mathf.Max(1f, activationDistance);
        memoryDuration = Mathf.Max(0.5f, memoryDuration);
        movementSpeed = Mathf.Max(0.5f, movementSpeed);
        acceleration = Mathf.Max(0.1f, acceleration);
        angularSpeed = Mathf.Max(1f, angularSpeed);
        destinationUpdateInterval = Mathf.Max(0.05f, destinationUpdateInterval);
        shieldRange = Mathf.Max(0.5f, shieldRange);
        chargeRange = Mathf.Max(shieldRange, chargeRange);
        chargeSpeed = Mathf.Max(movementSpeed, chargeSpeed);
        chargeCooldown = Mathf.Max(0.5f, chargeCooldown);
        spikeCooldown = Mathf.Max(1f, spikeCooldown);
        spikeRadius = Mathf.Max(1f, spikeRadius);
        spikeDamageRadius = Mathf.Max(0.2f, spikeDamageRadius);
        awakenTime = Mathf.Max(0f, awakenTime);
        stunDuration = Mathf.Max(0.1f, stunDuration);
    }
}
