using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class WallShooterEnemy : MonoBehaviour
{
    public enum WallSide { LeftWall, RightWall }

    [Header("Wall Placement & Direction")]
    [Tooltip("Chọn LeftWall nếu gắn sát tường trái (bắn sang phải), RightWall nếu gắn tường phải (bắn sang trái).")]
    public WallSide wallSide = WallSide.LeftWall;
    [Tooltip("Tích chọn nếu sprite gốc của quái đang hướng sang BÊN PHẢI.")]
    public bool spriteFacesRight = true;
    [Tooltip("Điểm xuất phát của đạn (tùy chọn). Nếu để trống sẽ tự lấy theo Muzzle Offset.")]
    public Transform firePoint;
    [Tooltip("Độ lệch vị trí xuất phát đạn so với tâm quái (X tự lật theo tường trái/phải, Y chỉnh độ cao nòng súng).")]
    public Vector2 muzzleOffset = new Vector2(0.5f, 0f);

    [Header("Shooting Pattern")]
    public GameObject projectilePrefab;
    [Tooltip("Khoảng thời gian giữa các lần bắt đầu đòn bắn (giây).")]
    [Min(0.3f)]
    public float fireInterval = 2.2f;
    [Tooltip("Độ trễ phát bắn đầu tiên (dùng để đặt các con quái bắn so le nhịp nhau).")]
    [Min(0f)]
    public float initialDelay = 0.5f;

    [Header("Animation & Shot Sync")]
    [Tooltip("Tên State đứng chờ trong Animator.")]
    public string idleStateName = "WallShooter_Idle";
    [Tooltip("Tên State bắn đạn trong Animator.")]
    public string shootStateName = "WallShooter_Shoot";
    [Tooltip("Thời điểm nhả đạn tính theo tiến độ animation (0 = ngay frame đầu, 0.5 = giữa clip, 1 = cuối clip).")]
    [Range(0f, 1f)]
    public float fireAtAnimProgress = 0.5f;
    [Tooltip("Tốc độ phát animation bắn (1 = tốc độ gốc của clip).")]
    [Min(0.1f)]
    public float shootAnimSpeed = 1f;
    [Tooltip("Thời lượng dự phòng (giây) nếu không tìm thấy clip trong Animator.")]
    [Min(0.05f)]
    public float fallbackShootDuration = 0.45f;
    [Tooltip("Tích chọn nếu bạn muốn tự gắn Animation Event gọi hàm Shoot() trực tiếp trên timeline.")]
    public bool useAnimationEvent = false;

    [Header("Player Detection")]
    [Tooltip("Chỉ bắn khi người chơi ở trong tầm dọc gần quái.")]
    public bool onlyFireWhenPlayerNear = true;
    public float verticalDetectionRange = 9f;

    [Header("Contact & Combat")]
    [Min(1)]
    public int contactDamage = 1;
    public bool canBeSmashedBySuperDash = true;
    [Range(0.5f, 1.1f)]
    public float smashSpeedRetention = 0.9f;
    public GameObject defeatVfxPrefab;
    public AudioClip shootClip;
    public AudioClip defeatClip;

    private SpriteRenderer sr;
    private Animator animator;
    private AudioSource audioSource;
    private Transform playerTransform;

    private float cooldownTimer;
    private float attackElapsed;
    private float currentClipDuration;
    private float fireTriggerTime;
    private bool isAttacking;
    private bool hasFiredInCurrentAnim;

    public Vector2 FireDirection => wallSide == WallSide.LeftWall ? Vector2.right : Vector2.left;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();
        cooldownTimer = initialDelay;
        ApplyFacingDirection();

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null)
            playerTransform = player.transform;
    }

    private void Start()
    {
        PlayAnimatorState(idleStateName, 1f);
    }

    private void Update()
    {
        // 1. Nếu đang trong chuỗi động tác bắn: chạy trọn vẹn clip để không bị khựng giữa chừng
        if (isAttacking)
        {
            attackElapsed += Time.deltaTime;

            if (!useAnimationEvent && !hasFiredInCurrentAnim && attackElapsed >= fireTriggerTime)
            {
                hasFiredInCurrentAnim = true;
                Shoot();
            }

            if (attackElapsed >= currentClipDuration)
            {
                isAttacking = false;
                PlayAnimatorState(idleStateName, 1f);
            }
            return;
        }

        if (projectilePrefab == null) return;

        // 2. Kiểm tra khoảng cách người chơi trước khi đếm ngược phát bắn mới
        if (onlyFireWhenPlayerNear && playerTransform != null)
        {
            if (Mathf.Abs(playerTransform.position.y - transform.position.y) > verticalDetectionRange)
                return;
        }

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer <= 0f)
        {
            BeginAttackSequence();
            cooldownTimer = Mathf.Max(fireInterval, currentClipDuration);
        }
    }

    private void BeginAttackSequence()
    {
        isAttacking = true;
        attackElapsed = 0f;
        hasFiredInCurrentAnim = false;

        currentClipDuration = GetShootClipDuration();
        fireTriggerTime = currentClipDuration * fireAtAnimProgress;

        PlayAnimatorState(shootStateName, shootAnimSpeed);

        // Nếu đặt Fire At Anim Progress = 0 thì bắn ngay lập tức ở frame đầu tiên
        if (!useAnimationEvent && fireTriggerTime <= 0f)
        {
            hasFiredInCurrentAnim = true;
            Shoot();
        }
    }

    private float GetShootClipDuration()
    {
        float rawLength = fallbackShootDuration;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name == shootStateName)
                {
                    rawLength = clip.length;
                    break;
                }
            }
        }

        return rawLength / Mathf.Max(0.1f, shootAnimSpeed);
    }

    private void PlayAnimatorState(string stateName, float animSpeed)
    {
        if (animator == null || string.IsNullOrEmpty(stateName)) return;
        animator.speed = animSpeed;
        animator.Play(stateName, 0, 0f);
    }

    private Vector3 GetMuzzleWorldPosition()
    {
        if (firePoint != null)
            return firePoint.position;

        float dirSign = wallSide == WallSide.LeftWall ? 1f : -1f;
        return transform.position + new Vector3(muzzleOffset.x * dirSign, muzzleOffset.y, 0f);
    }

    // Hàm public: tự được gọi theo mốc Fire At Anim Progress hoặc gắn trực tiếp vào Animation Event
    public void Shoot()
    {
        if (projectilePrefab == null) return;

        GameObject projObj = Instantiate(projectilePrefab, GetMuzzleWorldPosition(), Quaternion.identity);
        if (projObj.TryGetComponent(out EnemyProjectile projectile))
        {
            projectile.Initialize(FireDirection);
        }

        if (audioSource != null && shootClip != null)
            audioSource.PlayOneShot(shootClip);
    }

    private void ApplyFacingDirection()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        bool shootRight = wallSide == WallSide.LeftWall;
        sr.flipX = spriteFacesRight ? !shootRight : shootRight;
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
        if (canBeSmashedBySuperDash
            && targetCollider.TryGetComponent(out PlayerMovement player)
            && player.CurrentState == PlayerMovement.State.SuperDash)
        {
            player.RestoreMomentumAfterSmash(smashSpeedRetention, fromCollision: false);
            Defeat();
            return;
        }

        if (targetCollider.TryGetComponent(out PlayerHealth health))
        {
            health.TakeDamage(contactDamage, transform.position);
        }
    }

    private void Defeat()
    {
        if (defeatVfxPrefab != null)
            Instantiate(defeatVfxPrefab, transform.position, Quaternion.identity);

        if (defeatClip != null)
            AudioSource.PlayClipAtPoint(defeatClip, transform.position);

        Destroy(gameObject);
    }

    private void OnValidate()
    {
        ApplyFacingDirection();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = GetMuzzleWorldPosition();

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + (Vector3)(FireDirection * 2.5f));
        Gizmos.DrawSphere(origin, 0.08f);
    }
}