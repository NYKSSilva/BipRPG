using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public class ArenaBossEncounter : MonoBehaviour
{
    private enum EncounterState { WaitingForPlayer, ClearingSentinels, BossUnlocked, BossDefeated }

    [Header("Arena")]
    public Transform arenaCenter;
    public float arenaRadius = 20f;
    public float entryRadius = 18f;
    public float entryHeightTolerance = 3f;

    [Header("Encontro")]
    public Transform player;
    public GuardAI[] sentinels;
    public ImperadorRubroAI boss;
    public GameObject barrierRoot;
    public ArenaEncounterHUD arenaHud;

    private readonly HashSet<Health> activeSentinels = new HashSet<Health>();
    private readonly HashSet<Health> initialSentinels = new HashSet<Health>();
    private readonly Dictionary<Health, UnityAction> deathCallbacks = new Dictionary<Health, UnityAction>();
    private Health bossHealth;
    private UnityAction bossDeathCallback;
    private EncounterState state;
    private bool released;
    private bool missingSentinelReported;
    private int unresolvedInitialSentinels;
    private int projectileBarrierCollisionWasIgnored;
    private int barrierLayer = -1;
    private int projectileLayer = -1;

    public int RemainingSentinels => activeSentinels.Count + unresolvedInitialSentinels;

    private void Awake()
    {
        if (arenaCenter == null)
            arenaCenter = transform;
        barrierLayer = LayerMask.NameToLayer("ArenaBarrier");
        projectileLayer = LayerMask.NameToLayer("Projectile");
        if (barrierLayer >= 0 && projectileLayer >= 0)
        {
            projectileBarrierCollisionWasIgnored = Physics.GetIgnoreLayerCollision(barrierLayer, projectileLayer) ? 1 : 0;
            Physics.IgnoreLayerCollision(barrierLayer, projectileLayer, true);
        }
        if (sentinels != null)
            foreach (GuardAI guard in sentinels)
                PrepararSentinelaProtegido(guard);
        DefinirBarreira(false);
        TrancarBoss();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (sentinels == null)
        {
            unresolvedInitialSentinels = 1;
            Debug.LogError("A lista de Sentinelas do encontro não foi configurada. A barreira permanecerá ativa até corrigir as referências.", this);
        }
        else
            foreach (GuardAI guard in sentinels)
            {
                if (guard == null)
                {
                    unresolvedInitialSentinels++;
                    continue;
                }

                Health health = guard.GetComponent<Health>();
                if (health == null)
                {
                    unresolvedInitialSentinels++;
                    continue;
                }
                if (health.Current <= 0)
                    continue;

                initialSentinels.Add(health);
                RegisterSentinel(guard);
            }
        if (unresolvedInitialSentinels > 0 && sentinels != null)
            Debug.LogError($"O encontro tem {unresolvedInitialSentinels} referência(s) de Sentinela sem GuardAI/Health. A barreira não será liberada até a configuração ser corrigida.", this);

        if (boss != null)
        {
            bossHealth = boss.GetComponent<Health>();
            if (bossHealth != null)
            {
                bossDeathCallback = AoMorrerBoss;
                bossHealth.OnDeath.AddListener(bossDeathCallback);
            }
            TrancarBoss();
        }

        state = EncounterState.WaitingForPlayer;
    }

    private void Update()
    {
        LimparSentinelasRemovidos();
        if (state == EncounterState.WaitingForPlayer && player != null && DentroDaEntrada(player.position))
            IniciarArena();
    }

    public void RegisterSentinel(GuardAI guard)
    {
        if (guard == null)
            return;
        Health health = guard.GetComponent<Health>();
        if (health == null || health.Current <= 0)
            return;
        bool protegido = state == EncounterState.WaitingForPlayer;
        health.invulnerable = protegido;
        guard.SetEncounterLocked(protegido);
        if (!activeSentinels.Add(health))
            return;

        UnityAction callback = () => AoMorrerSentinela(health);
        deathCallbacks[health] = callback;
        health.OnDeath.AddListener(callback);
        if (state == EncounterState.ClearingSentinels && player != null)
            guard.AlertPlayer(player, true);
        AtualizarContagem();
    }

    public void UnregisterSentinel(GuardAI guard)
    {
        if (guard == null)
            return;
        Health health = guard.GetComponent<Health>();
        if (health != null && health.Current <= 0)
            AoMorrerSentinela(health);
        else
            Debug.LogWarning($"{guard.name} não foi removida da contagem: sua vida ainda não confirmou a morte.", guard);
    }

    private bool TodosSentinelasIniciaisDerrotados()
    {
        return initialSentinels.Count == 0 && unresolvedInitialSentinels == 0;
    }

    private void ReportarSentinelaSemReferencia()
    {
        if (missingSentinelReported)
            return;
        missingSentinelReported = true;
        Debug.LogError("Um Sentinela foi removido/desativado sem a vida confirmar a morte. Ele continua contado e a barreira permanecerá ativa.", this);
    }

    private void IniciarArena()
    {
        if (state != EncounterState.WaitingForPlayer)
            return;
        if (TodosSentinelasIniciaisDerrotados())
        {
            LiberarBoss();
            return;
        }

        state = EncounterState.ClearingSentinels;
        DefinirBarreira(true);
        if (sentinels != null)
            foreach (GuardAI guard in sentinels)
                if (guard != null)
                {
                    Health health = guard.GetComponent<Health>();
                    if (health != null)
                        health.invulnerable = false;
                    guard.SetEncounterLocked(false);
                    guard.AlertPlayer(player, true);
                }
        if (arenaHud != null)
            arenaHud.ShowLocked(RemainingSentinels);
    }

    private void PrepararSentinelaProtegido(GuardAI guard)
    {
        if (guard == null)
            return;
        Health health = guard.GetComponent<Health>();
        if (health != null)
            health.invulnerable = true;
        guard.SetEncounterLocked(true);
    }

    private void AoMorrerSentinela(Health health)
    {
        if (health == null || health.Current > 0)
            return;

        initialSentinels.Remove(health);
        RemoverSentinela(health);
        AtualizarContagem();
        if (state == EncounterState.ClearingSentinels && TodosSentinelasIniciaisDerrotados())
            LiberarBoss();
    }

    private void RemoverSentinela(Health health)
    {
        if (health == null || health.Current > 0 || !activeSentinels.Remove(health))
            return;
        if (deathCallbacks.TryGetValue(health, out UnityAction callback))
        {
            health.OnDeath.RemoveListener(callback);
            deathCallbacks.Remove(health);
        }
    }

    private void LimparSentinelasRemovidos()
    {
        if (activeSentinels.Count == 0)
            return;
        List<Health> removed = null;
        foreach (Health health in activeSentinels)
        {
            if (health == null)
            {
                ReportarSentinelaSemReferencia();
                continue;
            }
            if (!health.gameObject.activeInHierarchy && health.Current > 0)
                ReportarSentinelaSemReferencia();
            if (health.Current <= 0)
            {
                if (removed == null) removed = new List<Health>();
                removed.Add(health);
            }
        }
        if (removed == null)
            return;
        foreach (Health health in removed)
            AoMorrerSentinela(health);
        if (removed.Count > 0)
            AtualizarContagem();
    }

    private void LiberarBoss()
    {
        if (released || !TodosSentinelasIniciaisDerrotados())
            return;
        released = true;
        state = EncounterState.BossUnlocked;
        DefinirBarreira(false);
        if (sentinels != null)
            foreach (GuardAI guard in sentinels)
                if (guard != null)
                    guard.ClearArenaAlert();

        if (bossHealth != null)
            bossHealth.invulnerable = false;
        if (boss != null)
            boss.SetEncounterUnlocked(true);
        if (arenaHud != null)
            arenaHud.ShowUnlocked();
    }

    private void TrancarBoss()
    {
        if (boss == null)
            return;
        boss.SetEncounterUnlocked(false);
        Health health = boss.GetComponent<Health>();
        if (health != null)
            health.invulnerable = true;
    }

    private void AoMorrerBoss()
    {
        state = EncounterState.BossDefeated;
        if (arenaHud != null)
            arenaHud.ShowBossVictory();
    }

    private void AtualizarContagem()
    {
        if (state == EncounterState.ClearingSentinels && arenaHud != null)
            arenaHud.UpdateRemaining(RemainingSentinels);
    }

    private bool DentroDaEntrada(Vector3 position)
    {
        Vector3 center = arenaCenter != null ? arenaCenter.position : transform.position;
        if (Mathf.Abs(position.y - center.y) > entryHeightTolerance)
            return false;
        Vector2 offset = new Vector2(position.x - center.x, position.z - center.z);
        return offset.sqrMagnitude <= entryRadius * entryRadius;
    }

    private void DefinirBarreira(bool active)
    {
        if (barrierRoot == null)
            return;
        ArenaBarrierEffect effect = barrierRoot.GetComponent<ArenaBarrierEffect>();
        if (active)
        {
            if (!barrierRoot.activeSelf)
                barrierRoot.SetActive(true);
            if (effect != null)
                effect.SetVisible(true);
            return;
        }
        if (effect != null && barrierRoot.activeSelf)
        {
            effect.SetVisible(false);
            return;
        }
        barrierRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<Health, UnityAction> pair in deathCallbacks)
            if (pair.Key != null)
                pair.Key.OnDeath.RemoveListener(pair.Value);
        if (bossHealth != null && bossDeathCallback != null)
            bossHealth.OnDeath.RemoveListener(bossDeathCallback);
        if (barrierLayer >= 0 && projectileLayer >= 0)
            Physics.IgnoreLayerCollision(barrierLayer, projectileLayer, projectileBarrierCollisionWasIgnored != 0);
    }

    private void OnValidate()
    {
        arenaRadius = Mathf.Max(2f, arenaRadius);
        entryRadius = Mathf.Clamp(entryRadius, 1f, arenaRadius);
        entryHeightTolerance = Mathf.Max(0.5f, entryHeightTolerance);
    }
}
