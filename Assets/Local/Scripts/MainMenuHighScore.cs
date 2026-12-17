using TMPro;
using UnityEngine;

public class MainMenuHighScore : MonoBehaviour
{
    public TMP_Text highScoreText;
    public string prefix = "BEST: ";
    public string suffix = "m";

    private void Start()
    {
        if (highScoreText == null) return;
        int best = PlayerPrefs.GetInt(HeightScoreManager.HighScorePrefKey, 0);
        highScoreText.text = $"{prefix}{best}{suffix}";
    }
}