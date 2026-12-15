using UnityEngine;

[DefaultExecutionOrder(50)]
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Target & Ground")]
    [Tooltip("Kéo object Player vào đây.")]
    public Transform target;
    [Tooltip("Kéo object Ground ở đáy màn chơi vào đây để khóa mép dưới Camera.")]
    public Transform ground;

    [Header("Vertical Follow")]
    [Tooltip("Độ lệch dọc của Player so với tâm Camera (số dương = đẩy Player xuống thấp hơn tâm để nhìn rõ phía trên).")]
    public float verticalOffset = 2f;
    [Tooltip("Thời gian làm mượt chuyển động dọc của Camera (càng nhỏ càng bám sát).")]
    [Min(0.01f)]
    public float smoothTime = 0.15f;
    [Tooltip("Bật: Camera chỉ leo lên theo độ cao cao nhất, không tụt xuống khi Player rơi.")]
    public bool oneWayClimb = false;

    [Header("Horizontal Lock")]
    [Tooltip("Giữ cố định trục X của Camera ở giữa màn hình.")]
    public bool lockHorizontal = true;
    public float fixedX = 0f;

    private Camera cam;
    private Collider2D groundCol;
    private SpriteRenderer groundSr;

    private float velocityY;
    private float highestTargetY;
    private bool initialized;

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (target == null)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
                target = player.transform;
        }

        CacheGroundComponents();
    }

    private void CacheGroundComponents()
    {
        if (ground == null) return;
        groundCol = ground.GetComponent<Collider2D>();
        groundSr = ground.GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (target != null)
        {
            highestTargetY = target.position.y;
            initialized = true;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        if (!initialized)
        {
            highestTargetY = target.position.y;
            initialized = true;
        }

        if (target.position.y > highestTargetY)
            highestTargetY = target.position.y;

        float trackedY = oneWayClimb ? highestTargetY : target.position.y;
        float desiredY = trackedY + verticalOffset;

        // Chỉ chặn đáy theo Ground (không chặn trần để leo vô hạn)
        float minCameraY = GetMinGroundCameraY() - 0.5f;
        desiredY = Mathf.Max(desiredY, minCameraY);

        float nextY = Mathf.SmoothDamp(transform.position.y, desiredY, ref velocityY, smoothTime);
        nextY = Mathf.Max(nextY, minCameraY);

        float nextX = lockHorizontal ? fixedX : transform.position.x;
        transform.position = new Vector3(nextX, nextY, transform.position.z);
    }

    private float GetMinGroundCameraY()
    {
        if (ground == null || !cam.orthographic)
            return float.NegativeInfinity;

        float groundTopY = ground.position.y;
        if (groundCol != null)
            groundTopY = groundCol.bounds.max.y;
        else if (groundSr != null)
            groundTopY = groundSr.bounds.max.y;

        return groundTopY + cam.orthographicSize;
    }
}