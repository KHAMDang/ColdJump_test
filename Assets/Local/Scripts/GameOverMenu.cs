using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverMenu : MonoBehaviour
{
    public GameManager _i;

    public void Restart()
    {
        _i.LoadLevel(SceneManager.GetActiveScene().buildIndex);
    }

    public void Home()
    {
        _i.LoadLevel(0);
    }


}
