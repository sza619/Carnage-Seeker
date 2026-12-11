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
        int seconds = Mathf.FloorToInt(GameSettings.LastTime);
        scoreText.text = "Score: " + GameSettings.LastScore + (GameSettings.LastWasRecord
            ? "  <color=#FFAC00>NEW BEST!</color>"
            : "  <color=#AAAAAA>Best: " + GameSettings.HighScore + "</color>");
        timeText.text = $"Survival Time: {seconds / 60}:{seconds % 60:00}";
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
