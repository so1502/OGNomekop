using UnityEngine;

public class Projectile : MonoBehaviour
{
    Transform target;
    float speed = 3f;
    public float maxLifetime = 5f;

    Vector3 travelDir;
    bool initialized;

    // how fast the projectile spins
    public Vector3 rotationSpeed = new Vector3(0f, 720f, 720f);

    // ------------------------------
    // ORIGINAL INIT (kept for safety)
    // ------------------------------
    public void Init(Transform targetCamera, float projectileSpeed)
    {
        target = targetCamera;
        speed = projectileSpeed;

        // fixed direction at spawn
        travelDir = (target.position - transform.position).normalized;
        initialized = true;

        var rb = GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        Destroy(gameObject, maxLifetime);
    }

    // -------------------------------------
    // NEW INIT — used by EnemyController
    // takes direction directly (needed for spread)
    // -------------------------------------
    public void Init(Vector3 direction, float projectileSpeed)
    {
        travelDir = direction.normalized;
        speed = projectileSpeed;
        initialized = true;

        var rb = GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = true;

        Destroy(gameObject, maxLifetime);
    }


    void Update()
    {
        if (!initialized) return;

        // movement
        transform.position += travelDir * speed * Time.deltaTime;

        // spin effect
        transform.Rotate(rotationSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        var hp = other.GetComponent<PlayerHealth>();
        if (hp != null)
        {
            hp.TakeHit();
            Destroy(gameObject);
        }
    }
}
