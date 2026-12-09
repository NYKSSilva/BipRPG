using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GameOverUI : MonoBehaviour
{
    [Header("Elementos")]
    public GameObject panel;
    public Text statsText;
    public Text[] sectionTexts;
    public Text[] sectionTitleTexts;
    public Button restartButton;
    public Button exitButton;

    private GameOverManager manager;

    public void Initialize(GameOverManager gameOverManager)
    {
        manager = gameOverManager;
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(Reiniciar);
            restartButton.onClick.AddListener(Reiniciar);
        }
        if (exitButton != null)
        {
            exitButton.onClick.RemoveListener(Sair);
            exitButton.onClick.AddListener(Sair);
        }
        if (panel != null)
            panel.SetActive(false);
    }

    public void Show(string report)
    {
        if (panel == null) return;
        if (sectionTexts != null)
            foreach (Text section in sectionTexts)
                if (section != null) section.gameObject.SetActive(false);
        if (sectionTitleTexts != null)
            foreach (Text title in sectionTitleTexts)
                if (title != null) title.gameObject.SetActive(false);
        if (statsText != null) statsText.text = report;
        if (statsText != null) statsText.gameObject.SetActive(true);
        panel.SetActive(true);
        if (restartButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    public void Show(string[] sections)
    {
        if (panel == null) return;
        bool useCards = sectionTexts != null && sectionTexts.Length > 0;
        if (sectionTexts != null)
        {
            for (int i = 0; i < sectionTexts.Length; i++)
            {
                Text text = sectionTexts[i];
                Text titleText = sectionTitleTexts != null && i < sectionTitleTexts.Length ? sectionTitleTexts[i] : null;
                bool active = useCards && sections != null && i < sections.Length;
                if (text == null && titleText == null) continue;
                string section = sections != null && i < sections.Length ? sections[i] : string.Empty;
                int lineBreak = section.IndexOf('\n');
                string category = lineBreak >= 0 ? section.Substring(0, lineBreak) : section;
                string content = lineBreak >= 0 ? section.Substring(lineBreak + 1) : string.Empty;
                if (titleText != null)
                {
                    titleText.gameObject.SetActive(active);
                    titleText.text = category;
                }
                if (text != null)
                {
                    text.gameObject.SetActive(active);
                    text.text = content;
                }
            }
        }
        if (statsText != null)
        {
            statsText.gameObject.SetActive(!useCards);
            if (!useCards)
                statsText.text = sections != null ? string.Join("\n\n", sections) : "Estatísticas indisponíveis.";
        }
        panel.SetActive(true);
        if (restartButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private void Reiniciar()
    {
        if (manager != null)
            manager.RestartMatch();
    }

    private void Sair()
    {
        if (manager != null)
            manager.ExitGame();
    }
}
