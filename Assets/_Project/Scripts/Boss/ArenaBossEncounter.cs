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
    private readonly Dictionary<Health, UnityAction> deathCallbacks = new Dictionary<Health, UnityAction>();
    private Health bossHealth;
    private UnityAction bossDeathCallback;
    private EncounterState state;
    private bool released;
    private int projectileBarrierCollisionWasIgnored;
    private int barrierLayer = -1;
    private int projectileLayer = -1;

    public int RemainingSentinels => activeSentinels.Count;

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

        if (sentinels != null)
            foreach (GuardAI guard in sentinels)
                RegisterSentinel(guard);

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
        if (health == null || health.Current <= 0 || !health.gameObject.activeInHierarchy)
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
        if (guard != null)
            RemoverSentinela(guard.GetComponent<Health>());
    }

    private void IniciarArena()
    {
        if (state != EncounterState.WaitingForPlayer)
            return;
        if (activeSentinels.Count == 0)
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
            arenaHud.ShowLocked(activeSentinels.Count);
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
        RemoverSentinela(health);
        AtualizarContagem();
        if (state == EncounterState.ClearingSentinels && activeSentinels.Count == 0)
            LiberarBoss();
    }

    private void RemoverSentinela(Health health)
    {
        if (health == null || !activeSentinels.Remove(health))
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
            if (health == null || health.Current <= 0)
            {
                if (removed == null) removed = new List<Health>();
                removed.Add(health);
            }
        if (removed == null)
            return;
        foreach (Health health in removed)
        {
            if (health != null)
                RemoverSentinela(health);
            else
                activeSentinels.Remove(health);
        }
        if (removed.Count > 0)
        {
            AtualizarContagem();
            if (state == EncounterState.ClearingSentinels && activeSentinels.Count == 0)
                LiberarBoss();
        }
    }

    private void LiberarBoss()
    {
        if (released)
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
            arenaHud.UpdateRemaining(activeSentinels.Count);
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
