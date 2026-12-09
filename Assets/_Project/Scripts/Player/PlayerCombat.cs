using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Combate corpo a corpo")]
    public Animator animator;
    public Transform hitPoint;
    public float meleeRadius = 0.8f;
    public int meleeDamage = 20;
    public LayerMask enemyMask;

    [Header("Pulso de Luz")]
    public Transform firePoint;
    public LightPulse pulsePrefab;
    public float pulseSpeed = 18f;
    public float pulseCooldown = 0.45f;
    public float aimRange = 80f;

    [Header("Mira")]
    public Transform playerRoot;
    public Camera aimCamera;
    public PlayerCameraController cameraController;

    private InputAction attackAction;
    private InputAction pulseAction;
    private InputAction aimAction;
    private InputAction shootAction;
    private float nextPulseTime;
    private readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int AimHash = Animator.StringToHash("Aim");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");
    private bool hasAimParameter;
    private bool hasShootParameter;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        PlayerMovement movement = GetComponentInParent<PlayerMovement>();
        if (playerRoot == null && movement != null)
            playerRoot = movement.transform;
        aimCamera = aimCamera != null ? aimCamera : Camera.main;
        if (cameraController == null && aimCamera != null)
            cameraController = aimCamera.GetComponent<PlayerCameraController>();

        attackAction = InputSystem.actions?.FindAction("Attack");
        pulseAction = InputSystem.actions?.FindAction("Pulse");
        aimAction = InputSystem.actions?.FindAction("Aim");
        shootAction = InputSystem.actions?.FindAction("Shoot");
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == "Aim" && parameter.type == AnimatorControllerParameterType.Bool)
                    hasAimParameter = true;
                if (parameter.name == "Shoot" && parameter.type == AnimatorControllerParameterType.Trigger)
                    hasShootParameter = true;
            }
        }
    }

    private void OnEnable()
    {
        attackAction?.Enable();
        pulseAction?.Enable();
        aimAction?.Enable();
        shootAction?.Enable();
    }

    private void OnDisable()
    {
        attackAction?.Disable();
        pulseAction?.Disable();
        aimAction?.Disable();
        shootAction?.Disable();
        cameraController?.SetAiming(false);
        if (hasAimParameter && AnimatorDisponivel())
            animator.SetBool(AimHash, false);
    }

    private void Update()
    {
        bool aiming = aimAction != null && aimAction.IsPressed();
        cameraController?.SetAiming(aiming);
        if (hasAimParameter && AnimatorDisponivel())
            animator.SetBool(AimHash, aiming);

        if (DialogueUI.Instance != null && DialogueUI.Instance.Busy)
        {
            cameraController?.SetAiming(false);
            if (hasAimParameter && AnimatorDisponivel())
                animator.SetBool(AimHash, false);
            return;
        }

        if (shootAction != null && shootAction.WasPressedThisFrame())
            FirePulse(aiming);

        if (attackAction != null && attackAction.WasPressedThisFrame())
            IniciarAtaqueCorpoACorpo();

        if (pulseAction != null && pulseAction.WasPressedThisFrame())
            FirePulse(aiming);
    }

    private void IniciarAtaqueCorpoACorpo()
    {
        hitThisSwing.Clear();
        if (AnimatorDisponivel())
            animator.SetTrigger(AttackHash);
        else
            DealMeleeDamage();
    }

    public void DealMeleeDamage()
    {
        if (hitPoint == null)
            return;
        foreach (Collider target in Physics.OverlapSphere(hitPoint.position, meleeRadius, enemyMask, QueryTriggerInteraction.Ignore))
        {
            Health health = target.GetComponentInParent<Health>();
            if (health != null && !hitThisSwing.Contains(health) && health.TryTakeDamage(meleeDamage))
                hitThisSwing.Add(health);
        }
    }

    private void FirePulse(bool useCameraAim)
    {
        if (!QuestFlags.HasLightPulse || pulsePrefab == null || firePoint == null || Time.time < nextPulseTime)
            return;

        nextPulseTime = Time.time + pulseCooldown;
        Vector3 direction = CalcularDirecaoDoDisparo(useCameraAim);
        LightPulse pulse = Instantiate(pulsePrefab, firePoint.position, Quaternion.LookRotation(direction, Vector3.up));
        Collider[] pulseColliders = pulse.GetComponentsInChildren<Collider>();
        if (playerRoot != null)
        {
            foreach (Collider playerCollider in playerRoot.GetComponentsInChildren<Collider>(true))
                foreach (Collider pulseCollider in pulseColliders)
                    Physics.IgnoreCollision(playerCollider, pulseCollider, true);
        }

        Rigidbody body = pulse.GetComponent<Rigidbody>();
        if (body != null)
            body.linearVelocity = direction * pulseSpeed;
        MatchStatistics.Instance?.RegisterShotFired();
        if (hasShootParameter && AnimatorDisponivel())
            animator.SetTrigger(ShootHash);
    }

    private Vector3 CalcularDirecaoDoDisparo(bool useCameraAim)
    {
        if (!useCameraAim || aimCamera == null)
            return firePoint.forward.normalized;

        Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int playerLayer = LayerMask.NameToLayer("Player");
        int mask = playerLayer >= 0 ? ~(1 << playerLayer) : Physics.DefaultRaycastLayers;
        int barrierLayer = LayerMask.NameToLayer("ArenaBarrier");
        if (barrierLayer >= 0)
            mask &= ~(1 << barrierLayer);
        int projectileLayer = LayerMask.NameToLayer("Projectile");
        if (projectileLayer >= 0)
            mask &= ~(1 << projectileLayer);
        Vector3 aimPoint = ray.GetPoint(aimRange);
        if (Physics.Raycast(ray, out RaycastHit hit, aimRange, mask, QueryTriggerInteraction.Ignore))
            aimPoint = hit.point;

        Vector3 direction = aimPoint - firePoint.position;
        return direction.sqrMagnitude > 0.001f ? direction.normalized : firePoint.forward.normalized;
    }

    private bool AnimatorDisponivel()
    {
        return animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;
    }
}
