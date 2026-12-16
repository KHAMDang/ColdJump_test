using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameManager _i;

    public void PlayGame()
    {
        _i.LoadLevel(1);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
