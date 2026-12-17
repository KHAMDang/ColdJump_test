using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(PlayerMovement), typeof(SpriteRenderer))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Min(1)]
    public int maxHealth = 3;
    [Tooltip("Thời gian bất tử (giây) sau khi trúng đòn để tránh mất nhiều máu liên tiếp.")]
    [Min(0f)]
    public float invulnerabilityDuration = 1.2f;
    [Tooltip("Tốc độ nhấp nháy sprite trong thời gian bất tử.")]
    public float blinkInterval = 0.08f;

    [Header("Knockback Settings")]
    public float knockbackHorizontalSpeed = 7f;
    public float knockbackVerticalSpeed = 9f;

    [Header("Death Animation & Feedback")]
    [Tooltip("Tên State animation chết trong Animator (nếu Player có gắn Animator).")]
    public string deathAnimStateName = "Player_Death";
    [Tooltip("Dự phòng: Kéo các frame sprite chết vào đây nếu Player không dùng Animator.")]
    public Sprite[] deathSprites;
    [Min(1f)]
    public float deathAnimFps = 10f;
    public bool loopDeathSprites = false;

    [Header("Death Physics & Timing")]
    [Tooltip("Lực bật nảy lên khi hết máu.")]
    public float deathJumpForce = 10f;
    public float deathHorizontalForce = 3f;
    [Tooltip("Tắt va chạm khi chết để nhân vật rơi xuyên qua xà/sàn kiểu arcade và không bám lại vào xà.")]
    public bool disableCollidersOnDeath = true;
    [Tooltip("Thời gian chờ (giây) để chạy hết animation chết trước khi kích hoạt sự kiện OnDeath (Game Over).")]
    [Min(0f)]
    public float onDeathEventDelay = 1.1f;

    [Header("Audio")]
    public AudioClip hurtClip;
    [Range(0f, 1f)] public float hurtVolume = 1f;
    public AudioClip deathClip;
    [Range(0f, 1f)] public float deathVolume = 1f;

    [Header("Events")]
    public UnityEvent<int, int> OnHealthChanged;
    public UnityEvent OnDamaged;
    public UnityEvent OnDeath;

    public int CurrentHealth { get; private set; }
    public bool IsInvulnerable => invulnerabilityTimer > 0f;
    public bool IsDead { get; private set; }

    private PlayerMovement playerMovement;
    private SpriteRenderer sr;
    private Animator animator;
    private AudioSource audioSource;

    private float invulnerabilityTimer;
    private float blinkTimer;

    private float deathEventTimer;
    private bool deathEventInvoked;
    private float deathSpriteTimer;
    private int deathSpriteIndex;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        sr = GetComponent<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Update()
    {
        if (IsDead)
        {
            UpdateDeathSequence();
            return;
        }

        if (invulnerabilityTimer > 0f)
        {
            invulnerabilityTimer -= Time.deltaTime;
            blinkTimer -= Time.deltaTime;

            if (blinkTimer <= 0f)
            {
                blinkTimer = blinkInterval;
                sr.enabled = !sr.enabled;
            }

            if (invulnerabilityTimer <= 0f)
            {
                sr.enabled = true;
            }
        }
    }

    /// <summary>
    /// Trừ máu và đẩy lùi nhân vật ra xa nguồn sát thương
    /// </summary>
    public void TakeDamage(int damage, Vector2 damageSourcePos, Vector2? customKnockbackDir = null, bool ignoreInvulnerability = false)
    {
        if (IsDead) return;
        if (!ignoreInvulnerability && IsInvulnerable) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Max(1, damage));
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        OnDamaged?.Invoke();

        if (CurrentHealth <= 0)
        {
            Die(damageSourcePos);
            return;
        }

        invulnerabilityTimer = invulnerabilityDuration;
        blinkTimer = blinkInterval;

        if (hurtClip != null)
            SFXManager.Play2D(hurtClip, hurtVolume);

        Vector2 pushDir;
        if (customKnockbackDir.HasValue && customKnockbackDir.Value.sqrMagnitude > 0.001f)
        {
            pushDir = customKnockbackDir.Value.normalized;
        }
        else
        {
            float dirX = transform.position.x >= damageSourcePos.x ? 1f : -1f;
            pushDir = new Vector2(dirX, 0f);
        }

        Vector2 knockbackVelocity = new Vector2(
            pushDir.x * knockbackHorizontalSpeed,
            Mathf.Max(knockbackVerticalSpeed, pushDir.y * knockbackVerticalSpeed)
        );

        playerMovement.ApplyDamageKnockback(knockbackVelocity);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    private void Die(Vector2 damageSourcePos)
    {
        IsDead = true;
        invulnerabilityTimer = 0f;
        sr.enabled = true;
        sr.sortingOrder = 10;

        if (deathClip != null)
            SFXManager.Play2D(deathClip, deathVolume);

        // Hất văng nhân vật và khóa điều khiển di chuyển
        float dirX = transform.position.x >= damageSourcePos.x ? 1f : -1f;
        playerMovement.ApplyDamageKnockback(new Vector2(dirX * deathHorizontalForce, deathJumpForce));
        playerMovement.enabled = false;

        if (disableCollidersOnDeath)
        {
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.enabled = false;
            }
        }

        PlayDeathAnimation();

        deathEventTimer = onDeathEventDelay;
        deathEventInvoked = false;
        if (deathEventTimer <= 0f)
        {
            deathEventInvoked = true;
            OnDeath?.Invoke();
        }
    }

    private void PlayDeathAnimation()
    {
        // Ưu tiên Animator nếu Player có gắn Animator và tồn tại State tương ứng
        if (animator != null && !string.IsNullOrEmpty(deathAnimStateName))
        {
            int stateHash = Animator.StringToHash(deathAnimStateName);
            if (animator.HasState(0, stateHash))
            {
                animator.enabled = true;
                animator.Play(stateHash, 0, 0f);
                return;
            }
        }

        // Nếu không dùng Animator, chạy trực tiếp danh sách Death Sprites
        if (deathSprites != null && deathSprites.Length > 0)
        {
            deathSpriteIndex = 0;
            deathSpriteTimer = 0f;
            sr.sprite = deathSprites[0];
        }
    }

    private void UpdateDeathSequence()
    {
        // Cập nhật từng frame nếu dùng mảng Death Sprites
        if ((animator == null || !animator.enabled) && deathSprites != null && deathSprites.Length > 1)
        {
            deathSpriteTimer += Time.deltaTime;
            float frameDuration = 1f / deathAnimFps;

            if (deathSpriteTimer >= frameDuration)
            {
                deathSpriteTimer -= frameDuration;
                deathSpriteIndex++;

                if (deathSpriteIndex >= deathSprites.Length)
                {
                    deathSpriteIndex = loopDeathSprites ? 0 : deathSprites.Length - 1;
                }

                sr.sprite = deathSprites[deathSpriteIndex];
            }
        }

        // Đếm ngược trước khi bắn sự kiện OnDeath để mở UI Game Over
        if (!deathEventInvoked)
        {
            deathEventTimer -= Time.deltaTime;
            if (deathEventTimer <= 0f)
            {
                deathEventInvoked = true;
                OnDeath?.Invoke();
            }
        }
    }
}