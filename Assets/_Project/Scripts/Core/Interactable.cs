using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Interactable : MonoBehaviour
{
    [Header("Interação")]
    public DialogueData dialogue;
    public Text prompt;

    [Header("Olhar para o Bip")]
    public Transform lookPivot;
    public float turnSpeed = 360f;
    public float lookYawOffset;

    private PlayerMovement player;
    private InputAction interactAction;
    private bool inRange;

    private void Awake() => interactAction = InputSystem.actions?.FindAction("Interact");
    private void OnEnable() => interactAction?.Enable();
    private void OnDisable() => interactAction?.Disable();

    private void Update()
    {
        if (inRange && player != null)
            OlharParaPlayer();

        bool showPrompt = inRange && (DialogueUI.Instance == null || !DialogueUI.Instance.Busy);
        if (prompt != null && prompt.gameObject.activeSelf != showPrompt)
            prompt.gameObject.SetActive(showPrompt);
        if (showPrompt && interactAction != null && interactAction.WasPressedThisFrame() && DialogueUI.Instance != null)
            DialogueUI.Instance.Open(dialogue, player);
    }

    private void OlharParaPlayer()
    {
        Transform pivot = lookPivot != null ? lookPivot : transform;
        Vector3 direction = player.transform.position - pivot.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up)
            * Quaternion.Euler(0f, lookYawOffset, 0f);
        pivot.rotation = Quaternion.RotateTowards(pivot.rotation, targetRotation, turnSpeed * Time.deltaTime);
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

    private void OnValidate()
    {
        turnSpeed = Mathf.Max(0f, turnSpeed);
    }
}
