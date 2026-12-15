using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float speed = 7f;
    [Min(1)]
    public int damage = 1;
    public float lifeTime = 5f;
    [Tooltip("Chọn các Layer tường/mặt đất để đạn tự vỡ khi chạm vào (bỏ chọn Layer Player và Enemy).")]
    public LayerMask obstacleLayers;
    public GameObject hitVfxPrefab;

    private Vector2 moveDirection = Vector2.right;

    public void Initialize(Vector2 direction)
    {
        moveDirection = direction.normalized;

        if (moveDirection.x < 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = -Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerHealth health))
        {
            health.TakeDamage(damage, transform.position, moveDirection);
            DestroyProjectile();
            return;
        }

        // Va chạm với tường hoặc chướng ngại vật rắn (bỏ qua Trigger khác như SwingPole)
        if (!other.isTrigger && ((1 << other.gameObject.layer) & obstacleLayers) != 0)
        {
            DestroyProjectile();
        }
    }

    private void DestroyProjectile()
    {
        if (hitVfxPrefab != null)
            Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}