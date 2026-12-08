using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class LightPulse : MonoBehaviour
{
    [Header("Pulso")]
    public int damage = 15;
    public float lifetime = 5f;

    private void Awake()
    {
        Rigidbody body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Start() => Destroy(gameObject, lifetime);

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger || other.CompareTag("Player") || other.gameObject.layer == LayerMask.NameToLayer("Player"))
            return;

        Health health = other.GetComponentInParent<Health>();
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        bool isEnemy = health != null && (health.gameObject.layer == enemyLayer
            || other.gameObject.layer == enemyLayer
            || health.CompareTag("Enemy"));
        if (isEnemy)
            health.TakeDamage(damage);
        Destroy(gameObject);
    }
}
