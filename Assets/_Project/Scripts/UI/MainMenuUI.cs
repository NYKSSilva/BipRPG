using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MainMenuUI : MonoBehaviour
{
    [Header("Painéis")]
    public GameObject menuRoot;
    public GameObject mainPanel;
    public GameObject creditsPanel;
    public GameObject instructionsPanel;

    [Header("Navegação")]
    public Button playButton;
    public Button creditsButton;
    public Button instructionsButton;
    public Button exitButton;
    public Button creditsBackButton;
    public Button instructionsBackButton;

    [Header("Créditos")]
    public Text creditsText;
    public Text instructionsText;

    [Header("Gameplay")]
    public Behaviour[] gameplayBehaviours;

    private bool[] originalEnabledStates;
    private bool gameStarted;

    public static bool SkipMenuOnNextLoad { get; private set; }

    public static void StartGameOnNextLoad()
    {
        SkipMenuOnNextLoad = true;
    }

    private void Awake()
    {
        QuestFlags.Reset();
        if (SkipMenuOnNextLoad)
        {
            SkipMenuOnNextLoad = false;
            gameStarted = true;
            if (menuRoot != null) menuRoot.SetActive(false);
            Time.timeScale = 1f;
            return;
        }

        gameStarted = false;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GuardarEstadosEPararGameplay();
        MostrarPainel(mainPanel);
        ConectarBotoes();
    }

    private void Start()
    {
        if (gameStarted)
            MatchStatistics.Instance?.BeginMatch();
    }

    private void GuardarEstadosEPararGameplay()
    {
        if (gameplayBehaviours == null)
            return;

        originalEnabledStates = new bool[gameplayBehaviours.Length];
        for (int i = 0; i < gameplayBehaviours.Length; i++)
        {
            Behaviour behaviour = gameplayBehaviours[i];
            if (behaviour == null) continue;
            originalEnabledStates[i] = behaviour.enabled;
            if (behaviour.enabled)
                behaviour.enabled = false;
        }
    }

    private void ConectarBotoes()
    {
        Conectar(playButton, StartGame);
        Conectar(creditsButton, OpenCredits);
        Conectar(instructionsButton, OpenInstructions);
        Conectar(exitButton, ExitGame);
        Conectar(creditsBackButton, BackToMain);
        Conectar(instructionsBackButton, BackToMain);
    }

    private static void Conectar(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void StartGame()
    {
        if (gameStarted) return;
        gameStarted = true;
        if (menuRoot != null) menuRoot.SetActive(false);
        Time.timeScale = 1f;
        if (gameplayBehaviours != null && originalEnabledStates != null)
            for (int i = 0; i < gameplayBehaviours.Length; i++)
                if (gameplayBehaviours[i] != null)
                    gameplayBehaviours[i].enabled = originalEnabledStates[i];
        MatchStatistics.Instance?.BeginMatch();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OpenCredits() => MostrarPainel(creditsPanel);
    private void OpenInstructions() => MostrarPainel(instructionsPanel);
    private void BackToMain() => MostrarPainel(mainPanel);

    private void MostrarPainel(GameObject panel)
    {
        if (mainPanel != null) mainPanel.SetActive(panel == mainPanel);
        if (creditsPanel != null) creditsPanel.SetActive(panel == creditsPanel);
        if (instructionsPanel != null) instructionsPanel.SetActive(panel == instructionsPanel);
    }

    private void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (gameStarted) return;
        if (gameplayBehaviours != null && originalEnabledStates != null)
            for (int i = 0; i < gameplayBehaviours.Length; i++)
                if (gameplayBehaviours[i] != null)
                    gameplayBehaviours[i].enabled = originalEnabledStates[i];
        Time.timeScale = 1f;
    }
}
