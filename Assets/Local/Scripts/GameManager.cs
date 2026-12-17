using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public Animator transition;
    public float transitionTime = 1f;


    public void LoadLevel(int levelIndex)
    {
        Time.timeScale = 1f;
        PauseMenu.GameIsPaused = false;
        StartCoroutine(TransitionAndLoad(levelIndex));
    }

    IEnumerator TransitionAndLoad(int levelIndex)
    {
        transition.SetTrigger("Start");

        yield return new WaitForSecondsRealtime(transitionTime);

        SceneManager.LoadScene(levelIndex);
    }
}
