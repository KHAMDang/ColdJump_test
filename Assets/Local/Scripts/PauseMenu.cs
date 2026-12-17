using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static bool GameIsPaused = false;
    public GameObject pauseMenuUI;
    public GameManager _i;

    public void Resume()
    {
        if(GameIsPaused == true)
        {
            Time.timeScale = 1f;
            pauseMenuUI.SetActive(false);
            GameIsPaused = false;
        }
    }

    public void Pause()
    {
        if(GameIsPaused == false)
        {
            Time.timeScale = 0f;
            pauseMenuUI.SetActive(true);
            GameIsPaused = true;
        }
    }

    public void Quit()
    {
        GameIsPaused = false;
        Time.timeScale = 1f;
        _i.LoadLevel(0);
    }
}
