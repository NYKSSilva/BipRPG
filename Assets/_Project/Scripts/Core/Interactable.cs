using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Interactable : MonoBehaviour
{
    [Header("Interação")]
    public DialogueData dialogue;
    public Text prompt;

    private PlayerMovement player;
    private InputAction interactAction;
    private bool inRange;

    private void Awake() => interactAction = InputSystem.actions?.FindAction("Interact");
    private void OnEnable() => interactAction?.Enable();
    private void OnDisable() => interactAction?.Disable();

    private void Update()
    {
        bool showPrompt = inRange && (DialogueUI.Instance == null || !DialogueUI.Instance.Busy);
        if (prompt != null && prompt.gameObject.activeSelf != showPrompt)
            prompt.gameObject.SetActive(showPrompt);
        if (showPrompt && interactAction != null && interactAction.WasPressedThisFrame() && DialogueUI.Instance != null)
            DialogueUI.Instance.Open(dialogue, player);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerMovement found = other.GetComponentInParent<PlayerMovement>();
        if (found == null)
            return;
        player = found;
        inRange = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (player != null && other.GetComponentInParent<PlayerMovement>() == player)
        {
            inRange = false;
            player = null;
        }
    }
}
