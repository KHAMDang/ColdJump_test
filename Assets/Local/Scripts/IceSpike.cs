using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class IceSpike : MonoBehaviour
{
    [Header("Spike Settings")]
    [Min(1)]
    public int damage = 1;
    [Tooltip("Tích chọn nếu muốn gai băng tiêu diệt ngay lập tức (dùng cho hố gai đáy vực).")]
    public bool instantKill = false;
    [Tooltip("Tích chọn để đẩy người chơi theo hướng mũi gai (trục Y xanh lá của object).")]
    public bool pushAlongSpikeUp = true;

    [Header("Break on Contact")]
    [Tooltip("Gai băng tự vỡ và biến mất sau khi va chạm với người chơi.")]
    public bool breakOnContact = true;
    [Tooltip("Kéo Prefab IceShatterVFX vào đây để tạo mảnh băng văng khi gai vỡ (tùy chọn).")]
    public GameObject shatterVfxPrefab;
    public AudioClip shatterClip;

    private bool isBroken;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void TryDamagePlayer(Collider2D targetCollider)
    {
        if (isBroken) return;
        if (!targetCollider.TryGetComponent(out PlayerHealth health) || health.IsDead) return;

        int finalDamage = instantKill ? health.maxHealth : damage;
        Vector2? pushDir = pushAlongSpikeUp ? (Vector2)transform.up : null;

        health.TakeDamage(finalDamage, transform.position, pushDir, ignoreInvulnerability: instantKill);

        if (breakOnContact)
        {
            BreakSpike();
        }
    }

    private void BreakSpike()
    {
        isBroken = true;

        if (shatterVfxPrefab != null)
            Instantiate(shatterVfxPrefab, transform.position, Quaternion.identity);

        if (shatterClip != null)
            AudioSource.PlayClipAtPoint(shatterClip, transform.position);

        Destroy(gameObject);
    }
}