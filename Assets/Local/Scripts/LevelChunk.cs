using UnityEngine;

public class LevelChunk : MonoBehaviour
{
    public enum ConnectionZone
    {
        Any,    // Khớp được với mọi hướng (ví dụ có xà nằm ở giữa hoặc 2 xà trải rộng)
        Left,   // Nằm lệch bên trái màn hình
        Center, // Nằm khu vực giữa màn hình
        Right   // Nằm lệch bên phải màn hình
    }

    [Header("Dimensions (Kích thước khối)")]
    [Tooltip("Chiều cao của đoạn màn chơi này tính từ đáy (Y = 0 cục bộ) lên tới điểm nối tiếp theo.")]
    [Min(2f)]
    public float chunkHeight = 14f;
    [Tooltip("Chỉ dùng để vẽ khung tham chiếu trong Scene View (đặt bằng chiều rộng khung hình Camera).")]
    public float previewWidth = 10f;

    [Header("Flow Connection Rules (Luật khớp nối)")]
    [Tooltip("Vị trí thanh xà đầu tiên ở ĐÁY khối này (cần khớp với Exit Zone của khối bên dưới).")]
    public ConnectionZone entryZone = ConnectionZone.Any;
    [Tooltip("Vị trí thanh xà cuối cùng ở ĐỈNH khối này (sẽ quyết định Entry Zone của khối tiếp theo).")]
    public ConnectionZone exitZone = ConnectionZone.Any;

    [Header("Difficulty & Spawning Rules (Luật độ khó & tỉ lệ)")]
    [Tooltip("Độ cao Y tối thiểu để khối này bắt đầu được phép xuất hiện.")]
    public float minSpawnHeight = 0f;
    [Tooltip("Độ cao Y tối đa (đặt -1 nếu muốn xuất hiện mãi mãi từ Min Height trở lên).")]
    public float maxSpawnHeight = -1f;
    [Tooltip("Trọng số tỉ lệ xuất hiện (số càng lớn càng dễ gặp, số nhỏ dành cho đoạn hiếm/thưởng).")]
    [Min(1)]
    public int spawnWeight = 10;
    [Tooltip("Bỏ tích để tránh hệ thống chọn trùng khối này 2 lần liên tiếp.")]
    public bool canRepeatConsecutively = false;

    public float TopWorldY => transform.position.y + chunkHeight;

    public bool CanConnectAfter(ConnectionZone previousExit)
    {
        if (previousExit == ConnectionZone.Any || entryZone == ConnectionZone.Any)
            return true;

        return entryZone == previousExit;
    }

    public bool IsValidAtHeight(float currentY)
    {
        if (currentY < minSpawnHeight) return false;
        if (maxSpawnHeight >= 0f && currentY > maxSpawnHeight) return false;
        return true;
    }

    private void OnDrawGizmos()
    {
        Vector3 bottomCenter = transform.position;
        Vector3 boxCenter = bottomCenter + new Vector3(0f, chunkHeight * 0.5f, 0f);
        Vector3 boxSize = new Vector3(previewWidth, chunkHeight, 0.1f);

        // Khung ranh giới khối màn chơi
        Gizmos.color = new Color(0f, 0.85f, 1f, 0.7f);
        Gizmos.DrawWireCube(boxCenter, boxSize);

        // Chấm xanh lá ở đáy biểu thị Entry Zone
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(bottomCenter + new Vector3(GetZonePreviewOffsetX(entryZone), 0f, 0f), 0.35f);

        // Chấm vàng ở đỉnh biểu thị Exit Zone
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(bottomCenter + new Vector3(GetZonePreviewOffsetX(exitZone), chunkHeight, 0f), 0.35f);
    }

    private float GetZonePreviewOffsetX(ConnectionZone zone)
    {
        float third = previewWidth * 0.3f;
        return zone switch
        {
            ConnectionZone.Left => -third,
            ConnectionZone.Right => third,
            _ => 0f
        };
    }
}