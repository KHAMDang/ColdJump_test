using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class VerticalParallax : MonoBehaviour
{
    [Header("Camera Reference")]
    [Tooltip("Để trống sẽ tự động lấy Main Camera.")]
    public Camera targetCamera;

    [Header("Parallax Settings")]
    [Tooltip("0 = trôi đúng tốc độ thế giới (gần nhất) | 1 = đứng yên theo Camera (xa nhất như bầu trời).")]
    [Range(0f, 1f)]
    public float parallaxFactor = 0.5f;
    [Tooltip("Bật để tự lặp dọc vô hạn khi leo lên cao. Tắt nếu là nền bầu trời cố định (Factor = 1).")]
    public bool infiniteVerticalLoop = true;
    [Tooltip("Giữ lớp nền luôn căn giữa theo trục X của Camera.")]
    public bool lockXToCamera = true;

    private SpriteRenderer sr;
    private float spriteHeight;
    private float startY;
    private float startCamY;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void Start()
    {
        if (targetCamera == null || sr.sprite == null) return;

        startCamY = targetCamera.transform.position.y;
        startY = transform.position.y;
        spriteHeight = sr.sprite.bounds.size.y * Mathf.Abs(transform.localScale.y);

        if (infiniteVerticalLoop && spriteHeight > 0.01f)
        {
            SetupTiledHeight();
        }
    }

    private void SetupTiledHeight()
    {
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;

        float camHeight = targetCamera.orthographic ? targetCamera.orthographicSize * 2f : 20f;
        float unscaledSpriteHeight = sr.sprite.bounds.size.y;
        float scaleY = Mathf.Abs(transform.localScale.y);

        int tilesNeeded = Mathf.CeilToInt(camHeight / (unscaledSpriteHeight * scaleY)) + 2;
        if (tilesNeeded % 2 == 0)
            tilesNeeded++;

        float currentWidth = sr.size.x > 0f ? sr.size.x : sr.sprite.bounds.size.x;
        sr.size = new Vector2(currentWidth, unscaledSpriteHeight * tilesNeeded);
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        Vector3 camPos = targetCamera.transform.position;
        float deltaCamY = camPos.y - startCamY;
        float newY = startY + deltaCamY * parallaxFactor;

        if (infiniteVerticalLoop && spriteHeight > 0.01f)
        {
            float offsetFromCam = camPos.y - newY;

            while (offsetFromCam >= spriteHeight)
            {
                startY += spriteHeight;
                newY += spriteHeight;
                offsetFromCam -= spriteHeight;
            }

            while (offsetFromCam <= -spriteHeight)
            {
                startY -= spriteHeight;
                newY -= spriteHeight;
                offsetFromCam += spriteHeight;
            }
        }

        float newX = lockXToCamera ? camPos.x : transform.position.x;
        transform.position = new Vector3(newX, newY, transform.position.z);
    }
}