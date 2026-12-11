using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Death screen: shows the result of the run and restarts or goes home.</summary>
public class GameOver : MonoBehaviour
{
    public TMP_Text scoreText;
    public TMP_Text timeText;

    void Start()
    {
        var run = GameSettings.LastRun;
        if (run == null) return; // opened directly in the editor
        scoreText.text = "Score: " + run.score + (GameSettings.LastWasRecord
            ? "  <color=#FFAC00>NEW BEST!</color>"
            : "  <color=#AAAAAA>Best: " + GameSettings.HighScore + "</color>");
        timeText.enableAutoSizing = true;
        timeText.fontSizeMax = timeText.fontSize;
        timeText.text = $"Level {run.level}   <color=#AAAAAA>|</color>   {run.seconds / 60}:{run.seconds % 60:00}   "
            + $"<color=#AAAAAA>|</color>   <color=#FFD84D>+{GameSettings.LastCoins} coins</color>"
            + (GameSettings.LastRank > 0 && !GameSettings.LastWasRecord ? $"   <color=#AAAAAA>|</color>   #{GameSettings.LastRank}" : "");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Home(); // Android back button
    }

    public void Restart()
    {
        PlayerStats.reset();
        SceneManager.LoadScene("SampleScene");
    }

    public void Home()
    {
        SceneManager.LoadScene("Main Menu");
    }
}
