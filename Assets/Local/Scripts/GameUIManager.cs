using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUIManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    [Tooltip("Panel chứa thanh máu (HealthBar) và nút Pause khi đang chơi.")]
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    [Tooltip("Để trống vì chưa làm màn hình Help (có thể gán sau).")]
    public GameObject helpPanel;

    [Header("Player References (Tự tìm nếu để trống)")]
    public PlayerHealth playerHealth;
    public PlayerMovement playerMovement;

    [Header("Scene Settings (Tùy chọn)")]
    [Tooltip("Để trống nếu MainMenu nằm chung Scene với màn chơi. Nhập tên Scene nếu tách riêng.")]
    public string gameplaySceneName = "";
    public string mainMenuSceneName = "";

    [Header("Shortcuts")]
    public bool allowEscapeToPause = true;

    private static bool skipMainMenuOnNextLoad = false;

    private bool isGameStarted;
    private bool isPaused;
    private bool isGameOver;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerMovement == null)
            playerMovement = FindFirstObjectByType<PlayerMovement>();
    }

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnDeath.AddListener(ShowGameOver);
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnDeath.RemoveListener(ShowGameOver);
    }

    private void Start()
    {
        if (mainMenuPanel != null && !skipMainMenuOnNextLoad)
        {
            ShowMainMenu();
        }
        else
        {
            skipMainMenuOnNextLoad = false;
            StartGameplayState();
        }
    }

    private void Update()
    {
        if (!allowEscapeToPause || !isGameStarted || isGameOver) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
                OnClickResume();
            else
                OnClickPause();
        }
    }

    // ==================== CÁC TRẠNG THÁI MÀN HÌNH ====================

    public void ShowMainMenu()
    {
        isGameStarted = false;
        isPaused = false;
        isGameOver = false;

        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(hudPanel, false);
        SetPanelActive(pausePanel, false);
        SetPanelActive(gameOverPanel, false);
        SetPanelActive(helpPanel, false);

        Time.timeScale = 0f;
        SetPlayerControlEnabled(false);
    }

    private void StartGameplayState()
    {
        isGameStarted = true;
        isPaused = false;
        isGameOver = false;

        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(hudPanel, true);
        SetPanelActive(pausePanel, false);
        SetPanelActive(gameOverPanel, false);
        SetPanelActive(helpPanel, false);

        Time.timeScale = 1f;
        SetPlayerControlEnabled(true);
    }

    public void ShowGameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        isPaused = false;

        SetPanelActive(hudPanel, false);
        SetPanelActive(pausePanel, false);
        SetPanelActive(gameOverPanel, true);
    }

    // ==================== SỰ KIỆN CHO CÁC NÚT BẤM ====================

    public void OnClickPlay()
    {
        if (!string.IsNullOrEmpty(gameplaySceneName)
            && SceneManager.GetActiveScene().name != gameplaySceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameplaySceneName);
            return;
        }

        StartGameplayState();
    }

    public void OnClickHelp()
    {
        if (helpPanel != null)
        {
            SetPanelActive(helpPanel, !helpPanel.activeSelf);
        }
    }

    public void OnClickPause()
    {
        if (!isGameStarted || isGameOver || isPaused) return;

        isPaused = true;
        SetPanelActive(hudPanel, false);
        SetPanelActive(pausePanel, true);

        Time.timeScale = 0f;
        SetPlayerControlEnabled(false);
    }

    public void OnClickResume()
    {
        if (!isPaused || isGameOver) return;

        isPaused = false;
        SetPanelActive(pausePanel, false);
        SetPanelActive(hudPanel, true);

        Time.timeScale = 1f;
        SetPlayerControlEnabled(true);
    }

    public void OnClickReplay()
    {
        Time.timeScale = 1f;
        skipMainMenuOnNextLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Dùng cho nút Quit trong PausePanel và GameOverPanel: reset màn chơi và quay về MainMenu
    public void OnClickQuitToMainMenu()
    {
        Time.timeScale = 1f;
        skipMainMenuOnNextLoad = false;

        if (!string.IsNullOrEmpty(mainMenuSceneName)
            && SceneManager.GetActiveScene().name != mainMenuSceneName)
        {
            SceneManager.LoadScene(mainMenuSceneName);
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Dùng cho nút Quit ở MainMenuPanel: thoát hẳn khỏi ứng dụng
    public void OnClickQuitGame()
    {
        Time.timeScale = 1f;
        skipMainMenuOnNextLoad = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ==================== HÀM HỖ TRỢ ====================

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null && panel.activeSelf != active)
            panel.SetActive(active);
    }

    private void SetPlayerControlEnabled(bool enabled)
    {
        if (playerMovement == null) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        playerMovement.enabled = enabled;
    }
}