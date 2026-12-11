using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance { get; private set; }

    [Header("Interface")]
    public GameObject panel;
    public Text nameText;
    public Text lineText;
    public PlayerMovement playerMovement;

    [Header("Objetivo inicial")]
    public GameObject objectivePrompt;

    public bool Busy => isOpen || Time.frameCount <= busyThroughFrame;
    private DialogueData currentDialogue;
    private int lineIndex;
    private bool isOpen;
    private int openedFrame;
    private int busyThroughFrame = -1;
    private InputAction interactAction;

    private void Awake()
    {
        Instance = this;
        interactAction = InputSystem.actions?.FindAction("Interact");
        if (panel != null)
            panel.SetActive(false);
    }

    private void OnEnable() => interactAction?.Enable();
    private void OnDisable() => interactAction?.Disable();

    private void Update()
    {
        if (isOpen && Time.frameCount > openedFrame && interactAction != null && interactAction.WasPressedThisFrame())
            Avancar();
    }

    public void Open(DialogueData dialogue, PlayerMovement movement)
    {
        if (dialogue == null || dialogue.lines.Count == 0)
            return;

        currentDialogue = dialogue;
        lineIndex = 0;
        playerMovement = movement;
        isOpen = true;
        openedFrame = Time.frameCount;
        busyThroughFrame = Time.frameCount + 1;
        if (playerMovement != null)
            playerMovement.enabled = false;
        if (panel != null)
            panel.SetActive(true);
        MostrarLinha();
    }

    private void Avancar()
    {
        lineIndex++;
        if (lineIndex >= currentDialogue.lines.Count)
        {
            if (currentDialogue.unlocksLightPulse)
                QuestFlags.HasLightPulse = true;
            if (objectivePrompt != null)
                objectivePrompt.SetActive(false);
            Fechar();
            return;
        }
        MostrarLinha();
    }

    private void MostrarLinha()
    {
        if (nameText != null)
            nameText.text = currentDialogue.speakerName;
        if (lineText != null)
            lineText.text = currentDialogue.lines[lineIndex].text;
    }

    private void Fechar()
    {
        isOpen = false;
        busyThroughFrame = Time.frameCount + 1;
        if (panel != null)
            panel.SetActive(false);
        if (playerMovement != null)
            playerMovement.enabled = true;
    }
}
