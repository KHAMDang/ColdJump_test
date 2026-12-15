using UnityEngine;

public class ShatterableIce : MonoBehaviour
{
    [Header("Smash Settings (Khi đang SuperDash)")]
    [Tooltip("Tỷ lệ vận tốc còn lại sau khi húc vỡ băng (0.75 = giữ 75%, giảm 25% tốc độ).")]
    [Range(0.1f, 0.99f)]
    public float playerSpeedRetention = 0.75f;
    [Tooltip("Đặt > 0 để khối băng tự hồi lại sau số giây này. Đặt 0 nếu vỡ vĩnh viễn.")]
    public float respawnDelay = 0f;
    [Tooltip("Prefab hiệu ứng Particle mảnh băng vỡ (tùy chọn).")]
    public GameObject shatterVfxPrefab;
    public AudioClip shatterClip;

    [Header("Bounce Settings (Khi KHÔNG ở trạng thái SuperDash)")]
    [Tooltip("Lực bật tối thiểu khi Yeti chạm vào khối băng ở trạng thái thường.")]
    public float bounceForce = 14f;
    [Tooltip("Độ ưu tiên đẩy lên trên (0 = bật đúng theo góc va chạm, 1 = luôn bật thẳng lên).")]
    [Range(0f, 1f)]
    public float upwardBias = 0.45f;
    [Tooltip("Thời gian trễ giữa 2 lần nảy liên tiếp để tránh lỗi bật đúp.")]
    public float bounceCooldown = 0.12f;
    public AudioClip bounceClip;
    public float squashAmount = 0.2f;
    public float squashReturnSpeed = 12f;

    private SpriteRenderer sr;
    private Collider2D[] colliders;
    private AudioSource audioSource;
    private Vector3 baseScale;

    private bool isBroken;
    private float respawnTimer;
    private float lastBounceTime = -10f;



    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        colliders = GetComponents<Collider2D>();
        audioSource = GetComponent<AudioSource>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (isBroken)
        {
            if (respawnDelay <= 0f) return;

            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                RespawnIce();
            }
            return;
        }

        // Hồi lại tỷ lệ ban đầu sau hiệu ứng nhún khi bị va đập ở trạng thái thường
        if (transform.localScale != baseScale)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                baseScale,
                squashReturnSpeed * Time.deltaTime
            );
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBroken) return;
        if (!collision.collider.TryGetComponent(out PlayerMovement player)) return;

        if (player.CanBreakIce)
        {
            Shatter(player, fromCollision: true);
        }
        else
        {
            BouncePlayer(player, collision);
        }

    }

    // Nếu gắn thêm Trigger Collider lớn hơn viền băng 1 chút: chỉ dùng để phá băng mượt khi đang SuperDash
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isBroken) return;
        if (!other.TryGetComponent(out PlayerMovement player)) return;

        if (player.CanBreakIce)
        {
            Shatter(player, fromCollision: false);
        }
    }

    private void BouncePlayer(PlayerMovement player, Collision2D collision)
    {
        if (Time.time - lastBounceTime < bounceCooldown) return;
        lastBounceTime = Time.time;


        Vector2 surfaceNormal = collision.contactCount > 0
            ? -collision.GetContact(0).normal
            : ((Vector2)player.transform.position - (Vector2)transform.position).normalized;

        Vector2 bounceDir = Vector2.Lerp(surfaceNormal, Vector2.up, upwardBias).normalized;
        float finalSpeed = Mathf.Max(bounceForce, player.PreCollisionVelocity.magnitude);

        player.ApplyExternalBounce(bounceDir * finalSpeed, keepSuperDash: false);

        transform.localScale = new Vector3(
            baseScale.x * (1f + squashAmount),
            baseScale.y * (1f - squashAmount),
            baseScale.z
        );

        if (audioSource != null && bounceClip != null)
            audioSource.PlayOneShot(bounceClip);
    }

    private void Shatter(PlayerMovement player, bool fromCollision)
    {
        isBroken = true;
        respawnTimer = respawnDelay;



        if (sr != null) sr.enabled = false;
        foreach (Collider2D col in colliders)
            col.enabled = false;

        player.RestoreMomentumAfterSmash(playerSpeedRetention, fromCollision);

        if (shatterVfxPrefab != null)
            Instantiate(shatterVfxPrefab, transform.position, Quaternion.identity);

        if (shatterClip != null)
            AudioSource.PlayClipAtPoint(shatterClip, transform.position);


    }

    private void RespawnIce()
    {
        isBroken = false;
        transform.localScale = baseScale;

        if (sr != null) sr.enabled = true;
        foreach (Collider2D col in colliders)
            col.enabled = true;
    }
}