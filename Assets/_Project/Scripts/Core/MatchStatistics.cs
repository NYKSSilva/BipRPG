using System.Collections.Generic;
using System.Text;
using UnityEngine;

[DisallowMultipleComponent]
public class MatchStatistics : MonoBehaviour
{
    public static MatchStatistics Instance { get; private set; }

    public int ShotsFired { get; private set; }
    public int ShotsHit { get; private set; }
    public int ShotsMissed => Mathf.Max(0, ShotsFired - ShotsHit);
    public int DamageDealt { get; private set; }
    public int DamageToSentinels { get; private set; }
    public int DamageToBosses { get; private set; }
    public int DamageReceived { get; private set; }
    public int TimesHit { get; private set; }
    public int SentinelsDefeated { get; private set; }
    public int OtherEnemiesDefeated { get; private set; }
    public int BossesDefeated { get; private set; }
    public string DefeatCause { get; private set; }
    public float SurvivalSeconds { get; private set; }
    public float CombatSeconds { get; private set; }

    private readonly HashSet<Health> countedDeaths = new HashSet<Health>();
    private float matchStartTime;
    private float combatStartTime = -1f;
    private bool finished;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("MatchStatistics duplicado; removendo a cópia.", this);
            Destroy(this);
            return;
        }
        Instance = this;
        matchStartTime = Time.realtimeSinceStartup;
    }

    public void BeginMatch()
    {
        ShotsFired = 0;
        ShotsHit = 0;
        DamageDealt = 0;
        DamageToSentinels = 0;
        DamageToBosses = 0;
        DamageReceived = 0;
        TimesHit = 0;
        SentinelsDefeated = 0;
        OtherEnemiesDefeated = 0;
        BossesDefeated = 0;
        SurvivalSeconds = 0f;
        CombatSeconds = 0f;
        DefeatCause = string.Empty;
        countedDeaths.Clear();
        matchStartTime = Time.realtimeSinceStartup;
        combatStartTime = -1f;
        finished = false;
    }

    public void RegisterShotFired()
    {
        if (!finished) ShotsFired++;
    }

    public void RegisterShotResult(bool hitEnemy)
    {
        if (finished) return;
        if (hitEnemy) ShotsHit = Mathf.Min(ShotsFired, ShotsHit + 1);
    }

    public void RegisterDamage(Health target, int appliedDamage)
    {
        if (finished || target == null || appliedDamage <= 0) return;
        MarcarInicioDeCombate();
        if (EhJogador(target))
        {
            DamageReceived += appliedDamage;
            TimesHit++;
            return;
        }

        DamageDealt += appliedDamage;
        if (target.GetComponent<ImperadorRubroAI>() != null)
            DamageToBosses += appliedDamage;
        else if (target.GetComponent<GuardAI>() != null)
            DamageToSentinels += appliedDamage;
    }

    public void RegisterDeath(Health target)
    {
        if (finished || target == null || EhJogador(target) || !countedDeaths.Add(target)) return;
        MarcarInicioDeCombate();
        if (target.GetComponent<ImperadorRubroAI>() != null)
            BossesDefeated++;
        else if (target.GetComponent<GuardAI>() != null)
            SentinelsDefeated++;
        else
            OtherEnemiesDefeated++;
    }

    public void FinishMatch()
    {
        FinishMatch("Vida zerada");
    }

    public void FinishMatch(string defeatCause)
    {
        if (finished) return;
        SurvivalSeconds = Mathf.Max(0f, Time.realtimeSinceStartup - matchStartTime);
        CombatSeconds = combatStartTime < 0f ? 0f : Mathf.Max(0f, Time.realtimeSinceStartup - combatStartTime);
        DefeatCause = defeatCause;
        finished = true;
    }

    public string BuildReport()
    {
        float accuracy = ShotsFired == 0 ? 0f : ShotsHit * 100f / ShotsFired;
        StringBuilder report = new StringBuilder();
        report.AppendLine("ESTATÍSTICAS DA PARTIDA");
        report.AppendLine($"Derrota: {DefeatCause}");
        report.AppendLine($"Duração total: {FormatarTempo(SurvivalSeconds)}   |   Sobrevivência: {FormatarTempo(SurvivalSeconds)}   |   Combate: {FormatarTempo(CombatSeconds)}");
        report.AppendLine($"Disparos: {ShotsFired}   |   Acertos: {ShotsHit}   |   Erros: {ShotsMissed}   |   Precisão: {accuracy:0}%");
        report.AppendLine($"Dano causado: {DamageDealt:N0}   |   Sentinelas: {DamageToSentinels:N0}   |   Boss: {DamageToBosses:N0}");
        report.AppendLine($"Dano recebido: {DamageReceived:N0} em {TimesHit} acerto(s)");
        report.Append($"Sentinelas derrotados: {SentinelsDefeated}   |   Outros inimigos: {OtherEnemiesDefeated}   |   Bosses: {BossesDefeated}");
        return report.ToString();
    }

    public string[] BuildSections()
    {
        float accuracy = ShotsFired == 0 ? 0f : ShotsHit * 100f / ShotsFired;
        return new[]
        {
            $"DESEMPENHO\nDerrota: {DefeatCause}\nPartida: {FormatarTempo(SurvivalSeconds)}\nSobrevivência: {FormatarTempo(SurvivalSeconds)}\nCombate: {FormatarTempo(CombatSeconds)}\nPrecisão: {accuracy:0}%",
            $"DISPAROS\nDisparados: {ShotsFired}\nAcertados: {ShotsHit}\nErrados: {ShotsMissed}",
            $"DANO\nTotal causado: {DamageDealt:N0}\nAos Sentinelas: {DamageToSentinels:N0}\nAo Imperador Rubro: {DamageToBosses:N0}\nRecebido pelo Bip: {DamageReceived:N0} em {TimesHit} acerto(s)",
            $"ELIMINAÇÕES\nSentinelas: {SentinelsDefeated}\nOutros inimigos: {OtherEnemiesDefeated}\nBosses: {BossesDefeated}"
        };
    }

    private void MarcarInicioDeCombate()
    {
        if (combatStartTime < 0f)
            combatStartTime = Time.realtimeSinceStartup;
    }

    private static bool EhJogador(Health health)
    {
        return health.CompareTag("Player") || health.transform.root.CompareTag("Player")
            || health.GetComponentInParent<PlayerMovement>() != null;
    }

    private static string FormatarTempo(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(seconds);
        int totalMinutes = totalSeconds / 60;
        if (totalMinutes >= 60)
            return $"{totalMinutes / 60:00}:{totalMinutes % 60:00}:{totalSeconds % 60:00}";
        return $"{totalMinutes:00}:{totalSeconds % 60:00}";
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
