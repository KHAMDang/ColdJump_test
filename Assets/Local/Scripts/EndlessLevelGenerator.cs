using System.Collections.Generic;
using UnityEngine;

public class EndlessLevelGenerator : MonoBehaviour
{
    [Header("Tracking & Start Anchor")]
    [Tooltip("Kéo Main Camera (hoặc Player) vào đây. Để trống sẽ tự lấy Main Camera.")]
    public Transform trackingTarget;
    [Tooltip("Điểm mốc Y nơi bắt đầu ghép Chunk đầu tiên (đặt ngay phía trên sàn xuất phát).")]
    public Transform firstChunkStartPoint;
    [Tooltip("Object rỗng để chứa các Chunk sinh ra cho gọn cửa sổ Hierarchy (tùy chọn).")]
    public Transform chunksContainer;

    [Header("Chunk Library")]
    [Tooltip("Chunk mở đầu luôn sinh đầu tiên mỗi ván chơi. Không kéo Prefab này vào Chunk Prefabs bên dưới để tránh lặp lại trên cao.")]
    public LevelChunk starterChunkPrefab;
    [Tooltip("Kéo các Prefab ngẫu nhiên có gắn LevelChunk vào danh sách này.")]
    public List<LevelChunk> chunkPrefabs = new List<LevelChunk>();

    [Header("Spawn & Cleanup Distance")]
    [Tooltip("Luôn tạo sẵn màn chơi cao hơn vị trí Camera ít nhất chừng này đơn vị.")]
    [Min(5f)]
    public float spawnAheadDistance = 25f;
    [Tooltip("Xóa các khối có đỉnh nằm thấp hơn vị trí Camera quá khoảng cách này.")]
    [Min(5f)]
    public float despawnBelowDistance = 20f;

    [Header("Connection Settings")]
    [Tooltip("Bật để ép hệ thống chỉ chọn các khối có Entry Zone khớp với Exit Zone trước đó.")]
    public bool enforceConnectionZones = true;
    [Tooltip("Vùng xuất phát của người chơi từ khu vực khởi đầu trước khi vào Chunk đầu tiên.")]
    public LevelChunk.ConnectionZone initialExitZone = LevelChunk.ConnectionZone.Any;

    private readonly Queue<LevelChunk> activeChunks = new Queue<LevelChunk>();
    private readonly List<LevelChunk> candidateBuffer = new List<LevelChunk>();

    private float spawnX;
    private float nextSpawnY;
    private LevelChunk.ConnectionZone lastExitZone;
    private LevelChunk lastSpawnedPrefab;
    private Camera trackingCamera;

    private void Start()
    {
        if (trackingTarget == null && Camera.main != null)
            trackingTarget = Camera.main.transform;

        if (trackingTarget != null)
            trackingCamera = trackingTarget.GetComponent<Camera>();

        if (firstChunkStartPoint != null)
        {
            spawnX = firstChunkStartPoint.position.x;
            nextSpawnY = firstChunkStartPoint.position.y;
        }
        else
        {
            spawnX = transform.position.x;
            nextSpawnY = transform.position.y;
        }

        lastExitZone = initialExitZone;

        if (starterChunkPrefab != null)
            SpawnChunk(starterChunkPrefab);

        EnsureChunksAhead();
    }

    private void Update()
    {
        if (trackingTarget == null || chunkPrefabs.Count == 0) return;

        EnsureChunksAhead();
        CleanupOldChunks();
    }

    private void EnsureChunksAhead()
    {
        if (trackingTarget == null || chunkPrefabs.Count == 0) return;

        float targetTopY = trackingTarget.position.y + spawnAheadDistance;
        int safetyLimit = 20;

        while (nextSpawnY < targetTopY && safetyLimit > 0)
        {
            SpawnNextChunk();
            safetyLimit--;
        }
    }

    private void SpawnNextChunk()
    {
        LevelChunk chosenPrefab = PickNextChunkPrefab();
        SpawnChunk(chosenPrefab);
    }

    private void SpawnChunk(LevelChunk prefab)
    {
        if (prefab == null) return;

        Vector3 spawnPos = new Vector3(spawnX, nextSpawnY, 0f);
        LevelChunk instance = Instantiate(prefab, spawnPos, Quaternion.identity, chunksContainer);

        activeChunks.Enqueue(instance);
        nextSpawnY += instance.chunkHeight;
        lastExitZone = prefab.exitZone;
        lastSpawnedPrefab = prefab;
    }

    private LevelChunk PickNextChunkPrefab()
    {
        // Tầng 1: Đủ toàn bộ quy luật (độ cao + khớp luồng + không lặp liên tiếp)
        CollectCandidates(checkHeight: true, checkZone: enforceConnectionZones, avoidRepeat: true);

        // Tầng 2 (dự phòng): Cho phép lặp lại nếu ở độ cao này chỉ có 1 mẫu phù hợp
        if (candidateBuffer.Count == 0)
            CollectCandidates(checkHeight: true, checkZone: enforceConnectionZones, avoidRepeat: false);

        // Tầng 3 (dự phòng): Nới lỏng luật vùng nối nếu chưa kịp thiết kế đủ mẫu Trái/Phải
        if (candidateBuffer.Count == 0)
            CollectCandidates(checkHeight: true, checkZone: false, avoidRepeat: false);

        // Tầng 4 (dự phòng cuối): Chọn từ toàn bộ danh sách để game không bao giờ bị đứt màn
        if (candidateBuffer.Count == 0)
            CollectCandidates(checkHeight: false, checkZone: false, avoidRepeat: false);

        if (candidateBuffer.Count == 0) return null;

        int totalWeight = 0;
        for (int i = 0; i < candidateBuffer.Count; i++)
            totalWeight += Mathf.Max(1, candidateBuffer[i].spawnWeight);

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;

        for (int i = 0; i < candidateBuffer.Count; i++)
        {
            cumulative += Mathf.Max(1, candidateBuffer[i].spawnWeight);
            if (roll < cumulative)
                return candidateBuffer[i];
        }

        return candidateBuffer[candidateBuffer.Count - 1];
    }

    private void CollectCandidates(bool checkHeight, bool checkZone, bool avoidRepeat)
    {
        candidateBuffer.Clear();

        for (int i = 0; i < chunkPrefabs.Count; i++)
        {
            LevelChunk prefab = chunkPrefabs[i];
            if (prefab == null) continue;

            if (checkHeight && !prefab.IsValidAtHeight(nextSpawnY))
                continue;

            if (checkZone && !prefab.CanConnectAfter(lastExitZone))
                continue;

            if (avoidRepeat && prefab == lastSpawnedPrefab && !prefab.canRepeatConsecutively)
                continue;

            candidateBuffer.Add(prefab);
        }
    }

    private void CleanupOldChunks()
    {
        // Lấy đúng tọa độ mép dưới của màn hình Camera
        float bottomEdgeY = (trackingCamera != null && trackingCamera.orthographic)
            ? trackingCamera.transform.position.y - trackingCamera.orthographicSize
            : trackingTarget.position.y;

        float despawnLimitY = bottomEdgeY - despawnBelowDistance;

        while (activeChunks.Count > 0)
        {
            LevelChunk oldest = activeChunks.Peek();
            if (oldest == null)
            {
                activeChunks.Dequeue();
                continue;
            }

            // Chỉ Destroy khi ĐỈNH của chunk cũ đã nằm dưới mép dưới Camera một khoảng despawnBelowDistance
            if (oldest.TopWorldY < despawnLimitY)
            {
                activeChunks.Dequeue();
                Destroy(oldest.gameObject);
            }
            else
            {
                break;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (firstChunkStartPoint == null) return;

        Gizmos.color = Color.magenta;
        Vector3 p = firstChunkStartPoint.position;
        Gizmos.DrawLine(p + Vector3.left * 6f, p + Vector3.right * 6f);
        Gizmos.DrawSphere(p, 0.25f);
    }
}