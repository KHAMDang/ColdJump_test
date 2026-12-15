using UnityEngine;

public class ScreenBounds2D : MonoBehaviour
{
    [Header("Camera Reference")]
    [Tooltip("Để trống sẽ tự động lấy Main Camera.")]
    public Camera targetCamera;

    [Header("Boundary Padding")]
    [Tooltip("Tự động lấy nửa chiều rộng từ Collider2D/SpriteRenderer để thân Player nằm trọn trong màn hình.")]
    public bool autoDetectHalfWidth = true;
    [Tooltip("Khoảng đệm thêm tính từ mép màn hình vào trong (World Unit).")]
    public float extraPadding = 0.1f;

    [Header("Edge Behavior")]
    [Tooltip("0 = dừng sát mép màn hình; > 0 (ví dụ 0.4) = nảy nhẹ ngược vào trong khi va mép.")]
    [Range(0f, 1f)]
    public float edgeBounceFactor = 0f;
    [Tooltip("Bỏ qua kẹp vị trí khi đang đu xà để không làm méo quỹ đạo xoay quanh trục.")]
    public bool ignoreWhileSwinging = true;

    private Rigidbody2D rb;
    private PlayerMovement playerMovement;
    private float halfWidth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerMovement = GetComponent<PlayerMovement>();

        if (targetCamera == null)
            targetCamera = Camera.main;

        CalculateHalfWidth();
    }

    private void CalculateHalfWidth()
    {
        if (!autoDetectHalfWidth)
        {
            halfWidth = extraPadding;
            return;
        }

        if (TryGetComponent(out Collider2D col))
            halfWidth = col.bounds.extents.x + extraPadding;
        else if (TryGetComponent(out SpriteRenderer sr))
            halfWidth = sr.bounds.extents.x + extraPadding;
        else
            halfWidth = extraPadding;
    }

    private void FixedUpdate()
    {
        ClampToScreenHorizontal();
    }

    private void LateUpdate()
    {
        ClampToScreenHorizontal();
    }

    private void ClampToScreenHorizontal()
    {
        if (targetCamera == null || !targetCamera.orthographic) return;

        if (ignoreWhileSwinging && playerMovement != null &&
            playerMovement.CurrentState == PlayerMovement.State.Swinging)
        {
            return;
        }

        float camHalfWidth = targetCamera.orthographicSize * targetCamera.aspect;
        float camX = targetCamera.transform.position.x;

        float minX = camX - camHalfWidth + halfWidth;
        float maxX = camX + camHalfWidth - halfWidth;

        if (minX > maxX) return;

        Vector3 pos = transform.position;
        bool hitLeft = pos.x < minX;
        bool hitRight = pos.x > maxX;

        if (!hitLeft && !hitRight) return;

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        transform.position = pos;

        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)        
        {
            Vector2 vel = rb.linearVelocity;
            if ((hitLeft && vel.x < 0f) || (hitRight && vel.x > 0f))
            {
                vel.x = edgeBounceFactor > 0f ? -vel.x * edgeBounceFactor : 0f;
                rb.linearVelocity = vel;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null || !cam.orthographic) return;

        float camHalfWidth = cam.orthographicSize * cam.aspect;
        float camHalfHeight = cam.orthographicSize;
        Vector3 camPos = cam.transform.position;

        float pad = Application.isPlaying ? halfWidth : extraPadding;
        float leftX = camPos.x - camHalfWidth + pad;
        float rightX = camPos.x + camHalfWidth - pad;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(new Vector3(leftX, camPos.y - camHalfHeight, 0f), new Vector3(leftX, camPos.y + camHalfHeight, 0f));
        Gizmos.DrawLine(new Vector3(rightX, camPos.y - camHalfHeight, 0f), new Vector3(rightX, camPos.y + camHalfHeight, 0f));
    }
}