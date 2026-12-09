using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class LightPulse : MonoBehaviour
{
    [Header("Pulso")]
    public int damage = 15;
    public float lifetime = 5f;

    private bool shotResolved;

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
        bool damagedEnemy = false;
        if (isEnemy && damage > 0 && health.CanReceiveDamage)
        {
            MonoBehaviour[] components = health.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour component in components)
                if (component is IStunnable stunnable)
                {
                    stunnable.TryStun();
                    break;
                }
            damagedEnemy = health.TryTakeDamage(damage);
        }
        ResolverDisparo(damagedEnemy);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        ResolverDisparo(false);
    }

    private void ResolverDisparo(bool acertouInimigo)
    {
        if (shotResolved) return;
        shotResolved = true;
        MatchStatistics.Instance?.RegisterShotResult(acertouInimigo);
    }
}
