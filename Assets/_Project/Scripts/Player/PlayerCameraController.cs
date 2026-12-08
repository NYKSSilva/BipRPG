using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class PlayerCameraController : MonoBehaviour
{
    [Header("Alvo e órbita")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 0.7f, 0f);
    public float distance = 5f;
    public float minDistance = 2f;
    public float maxDistance = 8f;
    public float sensitivity = 0.12f;
    public float minPitch = -25f;
    public float maxPitch = 70f;

    [Header("Mira")]
    public float aimDistance = 3.2f;
    public Vector3 aimTargetOffset = new Vector3(0.35f, 1.1f, 0f);
    public float aimTransitionTime = 0.18f;
    public GameObject aimReticle;
    public bool IsAiming { get; private set; }

    [Header("Suavização e colisão")]
    public float followSmoothTime = 0.08f;
    public float zoomSensitivity = 0.5f;
    public float collisionRadius = 0.2f;
    public LayerMask obstacleMask = ~0;

    private InputAction lookAction;
    private Vector2 lookInput;
    private float yaw;
    private float pitch = 15f;
    private float distanceVelocity;
    private float aimBlend;
    private float aimBlendVelocity;
    private Vector3 positionVelocity;

    private void Awake()
    {
        lookAction = InputSystem.actions?.FindAction("Look");
        yaw = transform.eulerAngles.y;
        pitch = Mathf.Clamp(transform.eulerAngles.x, minPitch, maxPitch);
        obstacleMask &= ~(1 << gameObject.layer);
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0)
            obstacleMask &= ~(1 << playerLayer);
        AtualizarReticulo();
    }

    private void OnEnable()
    {
        lookAction?.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        lookAction?.Disable();
        IsAiming = false;
        AtualizarReticulo();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        lookInput = lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        yaw += lookInput.x * sensitivity;
        pitch = Mathf.Clamp(pitch - lookInput.y * sensitivity, minPitch, maxPitch);

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.scroll.ReadValue().y != 0f)
            distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * zoomSensitivity * 0.01f, minDistance, maxDistance);

        aimBlend = Mathf.SmoothDamp(aimBlend, IsAiming ? 1f : 0f, ref aimBlendVelocity, Mathf.Max(0.01f, aimTransitionTime));
        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 normalFocus = target.position + targetOffset;
        Vector3 aimFocus = target.TransformPoint(aimTargetOffset);
        Vector3 focus = Vector3.Lerp(normalFocus, aimFocus, aimBlend);
        float desiredDistance = Mathf.Lerp(distance, aimDistance, aimBlend);
        float allowedDistance = desiredDistance;
        Vector3 direction = orbit * Vector3.back;
        if (Physics.SphereCast(focus, collisionRadius, direction, out RaycastHit hit, desiredDistance, obstacleMask, QueryTriggerInteraction.Ignore))
            allowedDistance = Mathf.Max(0.05f, hit.distance - collisionRadius);

        Vector3 desiredPosition = focus + direction * allowedDistance;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref positionVelocity, followSmoothTime);
        Vector3 currentOffset = transform.position - focus;
        float currentDistance = currentOffset.magnitude;
        if (currentDistance > 0.001f
            && Physics.SphereCast(focus, collisionRadius, currentOffset / currentDistance, out hit, currentDistance, obstacleMask, QueryTriggerInteraction.Ignore))
            transform.position = focus + currentOffset.normalized * Mathf.Max(0.05f, hit.distance - collisionRadius);
        transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
    }

    public void SetAiming(bool aiming)
    {
        if (IsAiming == aiming)
            return;
        IsAiming = aiming;
        AtualizarReticulo();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            yaw = target.eulerAngles.y;
            Vector3 focus = target.position + targetOffset;
            transform.position = focus + Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * distance;
            transform.LookAt(focus);
        }
    }

    private void AtualizarReticulo()
    {
        if (aimReticle != null)
            aimReticle.SetActive(IsAiming);
    }
}
