using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float speed = 5.8f;
    public float sprintMultiplier = 1.4f;
    public float aimMoveMultiplier = 0.8f;
    public float acceleration = 24f;
    public float deceleration = 30f;
    public float turnSpeed = 720f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Referências")]
    public Camera cam;
    public PlayerCameraController cameraController;
    public Animator animator;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private float verticalSpeed;
    private Vector3 horizontalVelocity;
    private int speedParameter;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cam = cam != null ? cam : Camera.main;
        if (cameraController == null && cam != null)
            cameraController = cam.GetComponent<PlayerCameraController>();
        moveAction = InputSystem.actions?.FindAction("Move");
        jumpAction = InputSystem.actions?.FindAction("Jump");
        sprintAction = InputSystem.actions?.FindAction("Sprint");
        speedParameter = Animator.StringToHash("Speed");

        if (moveAction == null || jumpAction == null)
            Debug.LogWarning("Ações Move e Jump não foram encontradas no Input System.", this);
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
        sprintAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
        sprintAction?.Disable();
        horizontalVelocity = Vector3.zero;
    }

    private void Update()
    {
        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        float inputAmount = Mathf.Clamp01(input.magnitude);
        bool aiming = cameraController != null && cameraController.IsAiming;
        bool sprinting = !aiming && inputAmount > 0.01f && sprintAction != null && sprintAction.IsPressed();
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        if (cam != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            direction = forward * input.y + right * input.x;
        }
        direction = Vector3.ClampMagnitude(direction, 1f);

        float moveMultiplier = aiming ? aimMoveMultiplier : 1f;
        float movementSpeed = speed * (sprinting ? sprintMultiplier : 1f) * moveMultiplier;
        Vector3 targetVelocity = direction * movementSpeed;
        float changeRate = targetVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, changeRate * Time.deltaTime);

        Vector3 facing = aiming && cam != null
            ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up)
            : direction;
        if (facing.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded)
        {
            if (verticalSpeed < 0f)
                verticalSpeed = -2f;
            if (jumpAction != null && jumpAction.WasPressedThisFrame())
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalSpeed += gravity * Time.deltaTime;
        Vector3 velocity = horizontalVelocity;
        velocity.y = verticalSpeed;
        controller.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            float animationSpeed = inputAmount <= 0.01f ? 0f : sprinting ? 1f : 0.5f;
            animator.SetFloat(speedParameter, animationSpeed, 0.12f, Time.deltaTime);
        }
    }
}
