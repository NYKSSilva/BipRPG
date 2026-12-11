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

    [Header("Dash")]
    public float dashDuration = 0.32f;
    public float dashSpeedMultiplier = 2.4f;
    public float dashCooldown = 1.7f;
    public string dashAnimationTrigger = "Dash";

    [Header("Queda")]
    [Tooltip("Altura global abaixo da qual o Bip é considerado fora da área jogável. No greybox atual, o topo dos pisos varia de Y=-0,45 a Y=0,1.")]
    public float fallDeathHeight = -5f;

    [Header("Referências")]
    public Camera cam;
    public PlayerCameraController cameraController;
    public Animator animator;
    public GameOverManager gameOverManager;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction dashAction;
    private float verticalSpeed;
    private Vector3 horizontalVelocity;
    private Vector3 dashDirection;
    private float dashRemaining;
    private float nextDashTime;
    private int speedParameter;
    private int dashTrigger;
    private bool hasDashTrigger;
    private bool fallDeathReported;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (gameOverManager == null)
            gameOverManager = FindAnyObjectByType<GameOverManager>();
        cam = cam != null ? cam : Camera.main;
        if (cameraController == null && cam != null)
            cameraController = cam.GetComponent<PlayerCameraController>();
        moveAction = InputSystem.actions?.FindAction("Move");
        jumpAction = InputSystem.actions?.FindAction("Jump");
        sprintAction = InputSystem.actions?.FindAction("Sprint");
        dashAction = InputSystem.actions?.FindAction("Dash");
        speedParameter = Animator.StringToHash("Speed");
        dashTrigger = Animator.StringToHash(dashAnimationTrigger);
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.name == dashAnimationTrigger && parameter.type == AnimatorControllerParameterType.Trigger)
                    hasDashTrigger = true;

        if (moveAction == null || jumpAction == null)
            Debug.LogWarning("Ações Move e Jump não foram encontradas no Input System.", this);
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();
        sprintAction?.Enable();
        dashAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
        sprintAction?.Disable();
        dashAction?.Disable();
        horizontalVelocity = Vector3.zero;
        dashRemaining = 0f;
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

        if (dashAction != null && dashAction.WasPressedThisFrame() && dashRemaining <= 0f && Time.time >= nextDashTime)
        {
            dashDirection = direction.sqrMagnitude > 0.001f
                ? direction.normalized
                : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (dashDirection.sqrMagnitude < 0.001f)
                dashDirection = Vector3.forward;
            dashRemaining = Mathf.Max(0.05f, dashDuration);
            nextDashTime = Time.time + Mathf.Max(0f, dashCooldown);
            if (hasDashTrigger && animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                animator.SetTrigger(dashTrigger);
        }

        float moveMultiplier = aiming ? aimMoveMultiplier : 1f;
        float movementSpeed = speed * (sprinting ? sprintMultiplier : 1f) * moveMultiplier;
        Vector3 targetVelocity = dashRemaining > 0f
            ? dashDirection * speed * sprintMultiplier * dashSpeedMultiplier
            : direction * movementSpeed;
        float changeRate = targetVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude ? acceleration : deceleration;
        if (dashRemaining > 0f)
            horizontalVelocity = targetVelocity;
        else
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
        if (!fallDeathReported && transform.position.y <= fallDeathHeight)
        {
            fallDeathReported = true;
            if (gameOverManager != null)
                gameOverManager.TriggerFallGameOver();
            else
                Debug.LogError("PlayerMovement atingiu a altura de queda sem referência a GameOverManager.", this);
            return;
        }

        if (dashRemaining > 0f)
        {
            dashRemaining = Mathf.Max(0f, dashRemaining - Time.deltaTime);
            if (dashRemaining <= 0f)
                horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, speed * sprintMultiplier);
        }

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            float animationSpeed = dashRemaining > 0f ? 1f : inputAmount <= 0.01f ? 0f : sprinting ? 1f : 0.5f;
            animator.SetFloat(speedParameter, animationSpeed, 0.12f, Time.deltaTime);
        }
    }

    private void OnValidate()
    {
        dashDuration = Mathf.Max(0.05f, dashDuration);
        dashSpeedMultiplier = Mathf.Max(1f, dashSpeedMultiplier);
        dashCooldown = Mathf.Max(0f, dashCooldown);
    }
}
