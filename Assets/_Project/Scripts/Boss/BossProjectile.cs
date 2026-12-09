using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class BossProjectile : MonoBehaviour
{
    [Header("Projétil do chefe")]
    public int damage = 18;
    public float speed = 14f;
    public float lifetime = 5f;

    private GameObject owner;
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void Start()
    {
        Destroy(gameObject, Mathf.Max(0.1f, lifetime));
    }

    public void Launch(GameObject projectileOwner, Vector3 direction)
    {
        owner = projectileOwner;
        if (owner != null)
        {
            Collider[] ownerColliders = owner.GetComponentsInChildren<Collider>(true);
            Collider[] projectileColliders = GetComponentsInChildren<Collider>(true);
            foreach (Collider source in ownerColliders)
                foreach (Collider projectile in projectileColliders)
                    if (source != null && projectile != null)
                        Physics.IgnoreCollision(source, projectile, true);
        }

        if (body == null)
            body = GetComponent<Rigidbody>();
        body.linearVelocity = direction.normalized * speed;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || other.isTrigger)
            return;
        if (owner != null && (other.transform == owner.transform || other.transform.IsChildOf(owner.transform)))
            return;

        Health health = other.GetComponentInParent<Health>();
        int playerLayer = LayerMask.NameToLayer("Player");
        bool isPlayer = health != null && (health.CompareTag("Player")
            || (playerLayer >= 0 && health.gameObject.layer == playerLayer)
            || (playerLayer >= 0 && other.gameObject.layer == playerLayer));
        if (isPlayer)
            health.TakeDamage(damage);

        Destroy(gameObject);
    }
}
