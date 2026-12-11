using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum GameOverCause
{
    HealthDepleted,
    Fall
}

[DisallowMultipleComponent]
public class GameOverManager : MonoBehaviour
{
    [Header("Jogador")]
    public Health playerHealth;
    public PlayerMovement playerMovement;
    public PlayerCombat playerCombat;
    public PlayerCameraController playerCamera;
    [Range(0f, 0.95f)]
    public float playerDamageReduction = 0.15f;

    [Header("Partida")]
    public MatchStatistics statistics;
    public GameOverUI gameOverUI;
    public string mainMenuSceneName;

    public bool IsGameOver { get; private set; }
    public GameOverCause Cause { get; private set; }
    private bool subscribed;

    private void Awake()
    {
        if (statistics == null) statistics = MatchStatistics.Instance;
        if (gameOverUI != null) gameOverUI.Initialize(this);
    }

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            if (playerHealth == null) playerHealth = player.GetComponent<Health>();
            if (playerMovement == null) playerMovement = player.GetComponent<PlayerMovement>();
            if (playerCombat == null) playerCombat = player.GetComponentInChildren<PlayerCombat>(true);
        }
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.GetComponent<PlayerCameraController>();

        if (playerHealth == null)
        {
            Debug.LogError("GameOverManager não encontrou o componente Health do Bip.", this);
            enabled = false;
            return;
        }

        float existingResistance = Mathf.Clamp(playerHealth.damageResistance, 0f, 0.95f);
        float reduction = Mathf.Clamp(playerDamageReduction, 0f, 0.95f);
        playerHealth.damageResistance = Mathf.Min(0.95f, 1f - (1f - existingResistance) * (1f - reduction));

        if (playerMovement != null)
            playerMovement.gameOverManager = this;
        else
            Debug.LogError("GameOverManager não encontrou PlayerMovement; a queda não poderá acionar o Game Over.", this);

        playerHealth.OnDeath.AddListener(AoMorrerJogador);
        subscribed = true;
        if (playerHealth.Current <= 0)
            AoMorrerJogador();
    }

    private void AoMorrerJogador()
    {
        AcionarGameOver(GameOverCause.HealthDepleted);
    }

    public void TriggerFallGameOver()
    {
        AcionarGameOver(GameOverCause.Fall);
    }

    private void AcionarGameOver(GameOverCause cause)
    {
        if (IsGameOver) return;
        IsGameOver = true;
        Cause = cause;
        statistics = statistics != null ? statistics : MatchStatistics.Instance;
        statistics?.FinishMatch(cause == GameOverCause.Fall ? "Queda" : "Vida zerada");

        if (playerMovement != null) playerMovement.enabled = false;
        if (playerCombat != null) playerCombat.enabled = false;
        if (playerCamera != null) playerCamera.enabled = false;
        foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsInactive.Exclude))
        {
            PararAgente(guard.gameObject);
            guard.enabled = false;
        }
        foreach (ImperadorRubroAI boss in FindObjectsByType<ImperadorRubroAI>(FindObjectsInactive.Exclude))
        {
            PararAgente(boss.gameObject);
            boss.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        if (gameOverUI != null)
            gameOverUI.Show(statistics != null ? statistics.BuildSections() : new[] { "ESTATÍSTICAS\nIndisponíveis" });
        else
            Debug.LogError("GameOverUI não foi configurada. Rode BipRPG > Gameplay > Configurar Dash e Game Over.", this);
    }

    private static void PararAgente(GameObject actor)
    {
        NavMeshAgent agent = actor.GetComponent<NavMeshAgent>();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;
        agent.isStopped = true;
        agent.ResetPath();
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (FindAnyObjectByType<MainMenuUI>() != null)
            MainMenuUI.StartGameOnNextLoad();
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else if (!string.IsNullOrEmpty(activeScene.path))
            SceneManager.LoadScene(activeScene.name);
        else
            Debug.LogError("A cena atual não está configurada nas Build Settings.");
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
                return;
            }
            Debug.LogWarning($"Menu '{mainMenuSceneName}' não está disponível nas Build Settings. Encerrando o jogo.");
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (subscribed && playerHealth != null)
            playerHealth.OnDeath.RemoveListener(AoMorrerJogador);
        if (IsGameOver)
            Time.timeScale = 1f;
    }
}
