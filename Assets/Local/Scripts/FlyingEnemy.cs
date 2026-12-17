using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class FlyingEnemy : MonoBehaviour
{
    [Header("Patrol Movement")]
    [Tooltip("Vector quãng đường tuần tra tính từ vị trí đặt ban đầu (ví dụ X=4, Y=0 là bay ngang 4 đơn vị).")]
    public Vector2 patrolOffset = new Vector2(4f, 0f);
    public float moveSpeed = 3f;
    [Tooltip("Biên độ nhấp nhô lên xuống nhẹ khi bay.")]
    public float hoverAmplitude = 0.25f;
    public float hoverFrequency = 3f;
    [Tooltip("Tích chọn nếu sprite gốc của quái đang nhìn sang BÊN PHẢI.")]
    public bool spriteFacesRight = true;

    [Header("Combat")]
    [Min(1)]
    public int damage = 1;
    [Tooltip("Quái bay tự biến mất sau khi va chạm với người chơi.")]
    public bool disappearOnContact = true;
    [Tooltip("Tích chọn: Yeti đang SuperDash húc vào sẽ tiêu diệt quái mà không mất máu.")]
    public bool canBeSmashedBySuperDash = true;
    [Range(0.5f, 1.1f)]
    public float smashSpeedRetention = 0.9f;
    public GameObject defeatVfxPrefab;

    [Header("Audio")]
    [Tooltip("Âm thanh khi quái va chạm gây sát thương cho Player.")]
    public AudioClip hitPlayerClip;
    [Range(0f, 1f)] public float hitPlayerVolume = 1f;
    [Tooltip("Âm thanh khi quái bị tiêu diệt (SuperDash húc hoặc tự biến mất khi chưa gán Hit Player Clip).")]
    public AudioClip defeatClip;
    [Range(0f, 1f)] public float defeatVolume = 1f;

    private SpriteRenderer sr;
    private Vector2 startPos;
    private Vector2 endPos;
    private bool movingToEnd = true;
    private bool isDefeated;
    private float hoverSeed;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        startPos = transform.position;
        endPos = startPos + patrolOffset;
        hoverSeed = Random.Range(0f, Mathf.PI * 2f);

        SFXManager.Prewarm(hitPlayerClip);
        SFXManager.Prewarm(defeatClip);
    }

    private void Update()
    {
        if (isDefeated) return;

        Vector2 targetPoint = movingToEnd ? endPos : startPos;
        Vector2 currentBasePos = new Vector2(transform.position.x, transform.position.y);

        // Bỏ qua lệch sóng sin khi tính tiến độ tuần tra
        float step = moveSpeed * Time.deltaTime;
        Vector2 toTarget = targetPoint - currentBasePos;
        toTarget.y -= Mathf.Sin((Time.time * hoverFrequency) + hoverSeed) * hoverAmplitude;

        if (toTarget.magnitude <= step)
        {
            currentBasePos = targetPoint;
            movingToEnd = !movingToEnd;
        }
        else
        {
            currentBasePos += toTarget.normalized * step;
        }

        // Lật hướng sprite theo chiều di chuyển ngang
        float dirX = targetPoint.x - currentBasePos.x;
        if (Mathf.Abs(dirX) > 0.01f)
        {
            bool goingRight = dirX > 0f;
            sr.flipX = spriteFacesRight ? !goingRight : goingRight;
        }

        float hoverY = Mathf.Sin((Time.time * hoverFrequency) + hoverSeed) * hoverAmplitude;
        transform.position = new Vector3(currentBasePos.x, currentBasePos.y + hoverY, transform.position.z);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandlePlayerContact(collision.collider);
    }

    private void HandlePlayerContact(Collider2D targetCollider)
    {
        if (isDefeated) return;

        if (canBeSmashedBySuperDash
            && targetCollider.TryGetComponent(out PlayerMovement player)
            && player.CurrentState == PlayerMovement.State.SuperDash)
        {
            player.RestoreMomentumAfterSmash(smashSpeedRetention, fromCollision: false);
            Defeat(playDefeatSfx: true);
            return;
        }

        if (targetCollider.TryGetComponent(out PlayerHealth health) && !health.IsDead)
        {
            // Bỏ qua nếu đang bất tử để không spam SFX va chạm
            if (health.IsInvulnerable) return;

            if (hitPlayerClip != null)
                SFXManager.Play2D(hitPlayerClip, hitPlayerVolume);

            health.TakeDamage(damage, transform.position);

            if (disappearOnContact)
            {
                // Nếu đã phát hitPlayerClip thì không phát đè defeatClip
                Defeat(playDefeatSfx: hitPlayerClip == null);
            }
        }
    }

    private void Defeat(bool playDefeatSfx = true)
    {
        if (isDefeated) return;
        isDefeated = true;

        if (defeatVfxPrefab != null)
            Instantiate(defeatVfxPrefab, transform.position, Quaternion.identity);

        if (playDefeatSfx && defeatClip != null)
            SFXManager.Play2D(defeatClip, defeatVolume);

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? (Vector3)startPos : transform.position;
        Vector3 b = a + (Vector3)patrolOffset;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawSphere(a, 0.1f);
        Gizmos.DrawSphere(b, 0.1f);
    }
}