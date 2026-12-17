using UnityEngine;

public class BouncyRock : MonoBehaviour
{
    [Header("Bounce Physics")]
    [Tooltip("Lực bật tối thiểu khi Yeti chạm vào đá.")]
    public float bounceForce;
    [Tooltip("Độ ưu tiên đẩy lên trên (0 = bật đúng theo góc va chạm, 1 = luôn bật thẳng lên).")]
    [Range(0f, 1f)]
    public float upwardBias;
    [Tooltip("Giữ trạng thái SuperDash nếu Yeti đang lướt siêu tốc đập vào đá.")]
    public bool preserveSuperDash = true;
    [Tooltip("Thời gian trễ giữa 2 lần nảy liên tiếp để tránh lỗi bật đúp.")]
    public float bounceCooldown = 0.12f;

    [Header("Feedback")]
    public AudioClip bounceClip;
    [Range(0f, 1f)] public float bounceVolume = 1f;
    public float squashAmount = 0.2f;
    public float squashReturnSpeed = 12f;

    private AudioSource audioSource;
    private Vector3 baseScale;
    private float lastBounceTime = -10f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        // Tự hồi lại tỷ lệ ban đầu sau khi nhún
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
        if (Time.time - lastBounceTime < bounceCooldown) return;
        if (!collision.collider.TryGetComponent(out PlayerMovement player)) return;

        lastBounceTime = Time.time;

        // Lấy hướng pháp tuyến đẩy ra khỏi bề mặt đá
        Vector2 surfaceNormal = collision.contactCount > 0
            ? -collision.GetContact(0).normal
            : ((Vector2)player.transform.position - (Vector2)transform.position).normalized;

        // Pha trộn hướng pháp tuyến với hướng thẳng đứng lên trên
        Vector2 bounceDir = Vector2.Lerp(surfaceNormal, Vector2.up, upwardBias).normalized;

        // Giữ tốc độ lớn hơn giữa lực nảy chuẩn và tốc độ lao tới của Yeti
        float finalSpeed = Mathf.Max(bounceForce, player.PreCollisionVelocity.magnitude);
        player.ApplyExternalBounce(bounceDir * finalSpeed, preserveSuperDash);

        // Hiệu ứng nhún dẹt theo hướng va chạm
        transform.localScale = new Vector3(
            baseScale.x * (1f + squashAmount),
            baseScale.y * (1f - squashAmount),
            baseScale.z
        );

        // Thay đoạn if (audioSource != null && bounceClip != null) ... thành:
        if (bounceClip != null)
            SFXManager.Play2D(bounceClip, bounceVolume);
    }
}