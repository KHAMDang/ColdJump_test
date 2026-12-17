using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class HeightScoreManager : MonoBehaviour
{
    public const string HighScorePrefKey = "YetiClimb_HighScore";

    [Header("Tracking References")]
    [Tooltip("Kéo Player vào đây (để trống sẽ tự tìm PlayerMovement trong Scene).")]
    public Transform playerTransform;
    [Tooltip("Mốc tính độ cao 0m (tùy chọn). Để trống sẽ lấy đúng vị trí xuất phát của Player.")]
    public Transform startHeightReference;
    [Tooltip("Kéo PlayerHealth vào đây để tự lưu High Score xuống ổ đĩa ngay khi chết.")]
    public PlayerHealth playerHealth;

    [Header("Scoring Settings")]
    [Tooltip("Hệ số quy đổi từ Unity Unit sang điểm/mét (ví dụ 1 = 1m/unit, 2 = tăng nhanh gấp đôi).")]
    [Min(0.1f)]
    public float scoreMultiplier = 1f;
    [Tooltip("Đơn vị hiển thị sau con số (ví dụ \"m\" hoặc để trống nếu chỉ hiện số).")]
    public string scoreSuffix = "m";

    [Header("HUD UI (Khi đang chơi)")]
    public TMP_Text hudScoreText;
    [Tooltip("Tùy chọn: hiển thị kỷ lục ngay trên góc màn hình khi đang chơi.")]
    public TMP_Text hudHighScoreText;

    [Header("Game Over UI (Tùy chọn)")]
    public TMP_Text gameOverScoreText;
    public TMP_Text gameOverHighScoreText;
    [Tooltip("Object chữ/huy hiệu \"NEW BEST!\" chỉ bật khi người chơi phá kỷ lục.")]
    public GameObject newHighScoreBadge;

    [Header("Events")]
    public UnityEvent<int> OnScoreChanged;
    public UnityEvent<int> OnNewHighScore;

    public int CurrentScore { get; private set; }
    public int HighScore { get; private set; }
    public bool IsNewHighScore { get; private set; }

    private float startY;
    private float highestY;
    private bool highScoreDirty;

    private void Awake()
    {
        if (playerTransform == null)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
                playerTransform = player.transform;
        }

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        HighScore = PlayerPrefs.GetInt(HighScorePrefKey, 0);

        if (newHighScoreBadge != null)
            newHighScoreBadge.SetActive(false);
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDeath.AddListener(HandlePlayerDeath);
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDeath.RemoveListener(HandlePlayerDeath);

        FlushHighScoreToDisk();
    }

    private void Start()
    {
        if (startHeightReference != null)
            startY = startHeightReference.position.y;
        else if (playerTransform != null)
            startY = playerTransform.position.y;

        highestY = startY;
        CurrentScore = 0;

        RefreshHudUI();
        RefreshGameOverUI();
    }

    private void Update()
    {
        if (playerTransform == null) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        if (playerTransform.position.y > highestY)
        {
            highestY = playerTransform.position.y;
            int newScore = Mathf.FloorToInt((highestY - startY) * scoreMultiplier);

            if (newScore > CurrentScore)
            {
                CurrentScore = newScore;
                OnScoreChanged?.Invoke(CurrentScore);

                if (CurrentScore > HighScore)
                {
                    HighScore = CurrentScore;
                    IsNewHighScore = true;
                    highScoreDirty = true;
                    PlayerPrefs.SetInt(HighScorePrefKey, HighScore);
                    OnNewHighScore?.Invoke(HighScore);
                }

                RefreshHudUI();
            }
        }
    }

    private void HandlePlayerDeath()
    {
        FlushHighScoreToDisk();
        RefreshGameOverUI();
    }

    public void RefreshHudUI()
    {
        if (hudScoreText != null)
            hudScoreText.text = $"{CurrentScore}{scoreSuffix}";

        if (hudHighScoreText != null)
            hudHighScoreText.text = $"BEST: {HighScore}{scoreSuffix}";
    }

    public void RefreshGameOverUI()
    {
        if (gameOverScoreText != null)
            gameOverScoreText.text = $"{CurrentScore}{scoreSuffix}";

        if (gameOverHighScoreText != null)
            gameOverHighScoreText.text = $"{HighScore}{scoreSuffix}";

        if (newHighScoreBadge != null)
            newHighScoreBadge.SetActive(IsNewHighScore);
    }

    private void FlushHighScoreToDisk()
    {
        if (!highScoreDirty) return;
        PlayerPrefs.SetInt(HighScorePrefKey, HighScore);
        PlayerPrefs.Save();
        highScoreDirty = false;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            FlushHighScoreToDisk();
    }

    [ContextMenu("Reset High Score")]
    public void ResetHighScore()
    {
        PlayerPrefs.DeleteKey(HighScorePrefKey);
        PlayerPrefs.Save();
        HighScore = 0;
        IsNewHighScore = false;
        highScoreDirty = false;
        RefreshHudUI();
        RefreshGameOverUI();
    }
}