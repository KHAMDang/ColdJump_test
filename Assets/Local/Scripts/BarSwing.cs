using UnityEngine;

public class BarSwing : MonoBehaviour
{
    public enum PoleType { Normal, Super, Ice, Rusty }
    private enum RustyState { Idle, Breaking, Falling, Respawning }

    [Header("Pole Type & Dimensions")]
    public PoleType poleType = PoleType.Normal;
    public float halfLength = 2f;
    [Tooltip("Chừa khoảng lề hai đầu nắp tròn để tay Yeti không trượt lố ra ngoài thanh xà.")]
    public float endCapMargin = 0.25f;

    [Header("Super Pole Settings")]
    public Color sweetSpotColor = Color.cyan;
    public AudioClip whooshClip;

    [Header("Ice Pole Settings")]
    public float iceSlideAcceleration = 8f;
    public float maxIceSlideSpeed = 7f;
    public bool dropOffAtIceEnd = true;

    [Header("Rusty Pole Settings")]
    [Tooltip("Số vòng xoay tối đa (n) trước khi thanh xà rỉ sét bị gãy.")]
    [Min(0.25f)]
    public float spinsBeforeBreak = 2f;
    [Tooltip("Thời gian chờ (giây) từ lúc gãy cho tới khi bắt đầu chạy animation Respawning.")]
    [Min(0.5f)]
    public float respawnDelay = 3f;
    public AudioClip breakClip;

    [Header("Rusty Pole Animator States")]
    [Tooltip("Tên các State trong Animator Controller (phải khớp chính xác chữ hoa/thường).")]
    public string idleStateName = "RustyPole_Idle";
    public string breakingStateName = "RustyPole_Breaking";
    public string fallingStateName = "RustyPole_Falling";
    public string respawningStateName = "RustyPole_Respawning";

    [Tooltip("Thời lượng (giây) của clip Respawning trước khi bật lại va chạm.")]
    [Min(0f)]
    public float respawnAnimDuration = 0.5f;
    [Tooltip("Tích chọn nếu bạn muốn tự gọi hàm FinishRespawn() bằng Animation Event ở frame cuối clip Respawning.")]
    public bool useRespawnAnimationEvent = false;

    [Header("Rusty Pole Fall & Fade Physics")]
    [Tooltip("Để code xử lý rơi theo trọng lực và mờ dần trong trạng thái Falling.")]
    public bool useScriptFallAndFade = true;
    public float breakInitialVelocityY = 0f;
    public float breakFallGravity = 14f;
    [Min(0.1f)]
    public float breakFadeDuration = 0.8f;

    public bool isSuperPole => poleType == PoleType.Super;
    public bool IsIcePole => poleType == PoleType.Ice;
    public bool IsRustyPole => poleType == PoleType.Rusty;
    public bool IsBroken { get; private set; }

    private SpriteRenderer sr;
    private BoxCollider2D col;
    private Animator animator;
    private Color baseColor;
    private Vector3 initialPosition;

    private RustyState rustyState = RustyState.Idle;
    private bool isFadingOut;
    private float fadeTimer;
    private float fallVelocityY;
    private float respawnTimer;
    private float respawnAnimTimer;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        baseColor = sr.color;
        initialPosition = transform.position;
    }

    private void Update()
    {
        if (!IsRustyPole) return;

        if (rustyState == RustyState.Falling)
        {
            UpdateFallingState();
        }
        else if (rustyState == RustyState.Respawning && !useRespawnAnimationEvent)
        {
            respawnAnimTimer -= Time.deltaTime;
            if (respawnAnimTimer <= 0f)
            {
                FinishRespawn();
            }
        }
    }

    public Vector2 GetWorldPoint(float offset)
    {
        return (Vector2)transform.position + (Vector2)transform.right * offset;
    }

    public float WorldToSlideOffset(Vector2 worldPos)
    {
        float raw = Vector2.Dot(worldPos - (Vector2)transform.position, transform.right);
        return Mathf.Clamp(raw, -halfLength, halfLength);
    }

    public void SetSweetSpotHighlight(bool active)
    {
        if (sr == null || IsBroken) return;
        sr.color = active ? sweetSpotColor : baseColor;
    }

    public void SetRustyWarning(float progress01)
    {
        if (!IsRustyPole || IsBroken) return;

        if (rustyState != RustyState.Breaking)
        {
            rustyState = RustyState.Breaking;
            PlayAnimatorState(breakingStateName);
        }
    }

    public void ResetVisualState()
    {
        if (IsBroken) return;

        if (sr != null)
            sr.color = baseColor;

        if (IsRustyPole && rustyState == RustyState.Breaking)
        {
            rustyState = RustyState.Idle;
            PlayAnimatorState(idleStateName);
        }
    }

    public void BreakPole()
    {
        if (IsBroken) return;

        IsBroken = true;
        rustyState = RustyState.Falling;
        isFadingOut = useScriptFallAndFade;
        fadeTimer = 0f;
        fallVelocityY = breakInitialVelocityY;
        respawnTimer = useScriptFallAndFade
            ? Mathf.Max(respawnDelay, breakFadeDuration)
            : respawnDelay;

        if (col != null)
            col.enabled = false;

        if (sr != null)
            sr.color = baseColor;

        PlayAnimatorState(fallingStateName);
    }

    private void UpdateFallingState()
    {
        if (isFadingOut)
        {
            fallVelocityY -= breakFallGravity * Time.deltaTime;
            transform.position += Vector3.up * (fallVelocityY * Time.deltaTime);

            fadeTimer += Time.deltaTime;
            float fadeT = breakFadeDuration > 0f ? Mathf.Clamp01(fadeTimer / breakFadeDuration) : 1f;
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, fadeT);
            sr.color = c;

            if (fadeT >= 1f)
            {
                isFadingOut = false;
                sr.enabled = false;
            }
        }

        respawnTimer -= Time.deltaTime;
        if (!isFadingOut && respawnTimer <= 0f)
        {
            StartRespawning();
        }
    }

    private void StartRespawning()
    {
        rustyState = RustyState.Respawning;
        transform.position = initialPosition;

        if (sr != null)
        {
            sr.color = baseColor;
            sr.enabled = true;
        }

        PlayAnimatorState(respawningStateName);

        if (!useRespawnAnimationEvent)
        {
            if (respawnAnimDuration <= 0f)
                FinishRespawn();
            else
                respawnAnimTimer = respawnAnimDuration;
        }
    }

    // Có thể gọi tự động theo respawnAnimDuration hoặc gắn làm Animation Event ở frame cuối clip Respawning
    public void FinishRespawn()
    {
        if (rustyState != RustyState.Respawning) return;

        IsBroken = false;
        rustyState = RustyState.Idle;

        if (sr != null)
        {
            sr.color = baseColor;
            sr.enabled = true;
        }

        if (col != null)
            col.enabled = true;

        PlayAnimatorState(idleStateName);
    }

    private void PlayAnimatorState(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName)) return;
        animator.Play(stateName, 0, 0f);
    }

    private void OnValidate()
    {
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        BoxCollider2D box = GetComponent<BoxCollider2D>();

        if (renderer != null && renderer.sprite != null)
        {
            Vector2 spriteSize = renderer.sprite.bounds.size;

            if (box != null && renderer.drawMode == SpriteDrawMode.Simple)
            {
                box.size = spriteSize;
                box.offset = renderer.sprite.bounds.center;
            }

            halfLength = Mathf.Max(0.1f, (spriteSize.x * 0.5f) - endCapMargin);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position;
        Vector3 right = transform.right;
        Vector3 up = transform.up;

        Vector3 leftLimit = center - right * halfLength;
        Vector3 rightLimit = center + right * halfLength;

        // 1. Vẽ đoạn trượt hợp lệ của tay Yeti (màu xanh lá)
        Gizmos.color = Color.green;
        Gizmos.DrawLine(leftLimit, rightLimit);

        // Vẽ 2 vạch chặn đứng ở hai đầu giới hạn trượt
        float tickHalfHeight = 0.25f;
        Gizmos.DrawLine(leftLimit - up * tickHalfHeight, leftLimit + up * tickHalfHeight);
        Gizmos.DrawLine(rightLimit - up * tickHalfHeight, rightLimit + up * tickHalfHeight);
        Gizmos.DrawSphere(leftLimit, 0.05f);
        Gizmos.DrawSphere(rightLimit, 0.05f);

        // 2. Vẽ phần lề endCapMargin bị cắt bỏ ở 2 đầu nắp tròn (màu đỏ)
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer != null && renderer.sprite != null)
        {
            float fullHalfWidth = renderer.sprite.bounds.size.x * 0.5f;
            Vector3 outerLeft = center - right * fullHalfWidth;
            Vector3 outerRight = center + right * fullHalfWidth;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(outerLeft, leftLimit);
            Gizmos.DrawLine(rightLimit, outerRight);
        }
    }
}