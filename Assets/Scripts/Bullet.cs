
using UnityEngine;

public class Bullet : MonoBehaviour, IPoolable
{
    [Header("Settings")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 5f;
    [Header("Collide")]
    [SerializeField] private float raycastRange;
    [SerializeField] private LayerMask raycastMask;

    private Vector3 direction;
    private int damage;
    private float lifeTimer;
    private bool initialized;

    public void Initialize(int damage, Vector3 dir)
    {
        this.damage = damage;
        direction = dir.normalized;

        lifeTimer = lifetime;
        initialized = direction.sqrMagnitude > 0f;

        transform.rotation = Quaternion.LookRotation(direction);
        if (initialized)
            transform.forward = direction;
    }

    private void Update()
    {
        if (!initialized)
            return;

        transform.position += direction * speed * Time.deltaTime;

        lifeTimer -= Time.deltaTime;

        if (lifeTimer <= 0f)
            Despawn();
        
        if(Physics.Raycast(transform.position, transform.forward, out RaycastHit hitInfo, raycastRange, raycastMask, QueryTriggerInteraction.Collide))
        {
            Detect(hitInfo.collider);
        }
        
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!initialized)
            return;

        Detect(other);
    }

    private void Detect(Collider col)
    {
        Zombie enemy = col.GetComponentInParent<Zombie>();

        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            Despawn();
            return;
        }

        if (col.CompareTag("Environment"))
        {
            Despawn();
        }
    }

    private void Despawn()
    {
        if (!initialized)
            return;

        initialized = false;

        if (ObjectPoolManager.Instance != null)
            ObjectPoolManager.Instance.Despawn(gameObject);
    }

    public void OnPoolSpawn()
    {
        initialized = false;
        lifeTimer = lifetime;
        damage = 0;
        direction = Vector3.zero;
    }

    public void OnPoolDespawn()
    {
        initialized = false;
        lifeTimer = lifetime;
        damage = 0;
        direction = Vector3.zero;
    }
}
