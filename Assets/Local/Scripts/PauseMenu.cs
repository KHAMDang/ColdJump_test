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
            pauseMenuUI.SetActive(false);
            Time.timeScale = 1f;
            GameIsPaused = false;
        }
    }

    public void Pause()
    {
        if(GameIsPaused == false)
        {
            pauseMenuUI.SetActive(true);
            Time.timeScale = 0f;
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
