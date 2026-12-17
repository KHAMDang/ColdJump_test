using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [Header("Movement & Lifetime")]
    public float speed = 7f;
    [Tooltip("Thời gian tồn tại tối đa (giây) trước khi đạn tự hủy để giải phóng bộ nhớ.")]
    [Min(0.2f)]
    public float lifeTime = 4f;
    [Tooltip("Tích chọn nếu sprite gốc của viên đạn đang hướng sang BÊN PHẢI.")]
    public bool spriteFacesRight = true;

    [Header("Combat & Collision")]
    [Min(1)]
    public int damage = 1;
    [Tooltip("Các Layer vật cản khiến đạn vỡ ngay lập tức (chọn Ground và Wall).")]
    public LayerMask obstacleLayers;
    [Tooltip("Yeti đang SuperDash có thể phá hủy đạn mà không mất máu.")]
    public bool destroyedBySuperDash = true;

    [Header("Impact Feedback")]
    public GameObject hitVfxPrefab;
    [Tooltip("Thời gian tự xóa hiệu ứng vỡ đạn (giây) để tránh rác Hierarchy.")]
    public float hitVfxLifetime = 1.5f;
    public AudioClip hitClip;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 moveDirection = Vector2.right;
    private float lifeTimer;
    private bool hasImpacted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();

        // Đảm bảo Rigidbody2D không rơi tự do và bắt được Trigger với tường tĩnh
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        lifeTimer = lifeTime;
    }

    public void Initialize(Vector2 direction)
    {
        moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        lifeTimer = lifeTime;

        if (sr != null && Mathf.Abs(moveDirection.x) > 0.01f)
        {
            bool goingRight = moveDirection.x > 0f;
            sr.flipX = spriteFacesRight ? !goingRight : goingRight;
        }
    }

    private void Update()
    {
        if (hasImpacted) return;

        transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D targetCollider)
    {
        if (hasImpacted) return;

        // 1. Va chạm với Yeti đang SuperDash -> phá đạn không mất máu
        if (destroyedBySuperDash
            && targetCollider.TryGetComponent(out PlayerMovement player)
            && player.CurrentState == PlayerMovement.State.SuperDash)
        {
            Impact();
            return;
        }

        // 2. Va chạm với Player -> trừ máu và hủy đạn
        if (targetCollider.TryGetComponent(out PlayerHealth health))
        {
            if (!health.IsDead)
            {
                health.TakeDamage(damage, transform.position);
                Impact();
            }
            return;
        }

        // 3. Va chạm với tường hoặc mặt đất -> hủy đạn
        int otherLayerMask = 1 << targetCollider.gameObject.layer;
        if ((obstacleLayers.value & otherLayerMask) != 0)
        {
            Impact();
        }
    }

    private void Impact()
    {
        if (hasImpacted) return;
        hasImpacted = true;

        if (hitVfxPrefab != null)
        {
            GameObject vfx = Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);
            if (hitVfxLifetime > 0f)
                Destroy(vfx, hitVfxLifetime);
        }

        // Thay AudioSource.PlayClipAtPoint(hitClip, transform.position); thành:
        if (hitClip != null)
            SFXManager.Play2D(hitClip);

        Destroy(gameObject);
    }
}