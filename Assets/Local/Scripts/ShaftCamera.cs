using UnityEngine;

[RequireComponent(typeof(Camera))]
public class ShaftCamera : MonoBehaviour
{
    [Header("Target & Framing")]
    public Transform target;
    public float shaftCenterX = 0f;
    public float verticalLookAhead = 2.2f;
    public float smoothTime = 0.14f;

    [Header("Mobile Portrait Scaling")]
    [Tooltip("Total world width visible from left wall to right wall.")]
    public float targetWorldWidth = 10f;
    [Tooltip("Y position of the bottom edge of your floor so it stays flush with the screen bottom.")]
    public float floorBottomY = -4.5f;
    public float maxCameraY = 45.0f;

    private Camera cam;
    private float velocityY;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        UpdateOrthographicSize();
    }

    private void LateUpdate()
    {
        // Recalculate if the user rotates the device or resizes the Game/Simulator window
        UpdateOrthographicSize();

        if (target == null) return;

        float dynamicMinY = floorBottomY + cam.orthographicSize;
        float desiredY = target.position.y + verticalLookAhead;
        float clampedY = Mathf.Clamp(desiredY, dynamicMinY, maxCameraY);
        float smoothedY = Mathf.SmoothDamp(transform.position.y, clampedY, ref velocityY, smoothTime);

        transform.position = new Vector3(shaftCenterX, smoothedY, transform.position.z);
    }

    private void UpdateOrthographicSize()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam.aspect <= 0f) return;

        cam.orthographicSize = targetWorldWidth / (2f * cam.aspect);
    }

    private void OnDrawGizmosSelected()
    {
        float halfW = targetWorldWidth * 0.5f;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(new Vector3(-halfW, floorBottomY, 0f), new Vector3(halfW, floorBottomY, 0f));
        Gizmos.DrawLine(new Vector3(-halfW, maxCameraY, 0f), new Vector3(-halfW, floorBottomY, 0f));
        Gizmos.DrawLine(new Vector3(halfW, maxCameraY, 0f), new Vector3(halfW, floorBottomY, 0f));
    }
}