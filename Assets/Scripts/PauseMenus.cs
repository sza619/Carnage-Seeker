using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenus : MonoBehaviour
{
    public static bool GameIsPaused = false;

    public GameObject pauseMenuUI;

    private void Start()
    {
        Resume();
    }

    void Update()
    {
        // Escape is also the Android back button
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (GameIsPaused) Resume();
            else Pause();
        }
    }

    // Phone call, home button, app switcher...
    void OnApplicationPause(bool paused)
    {
        if (paused && !GameIsPaused) Pause();
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        GameIsPaused = false;
    }

    public void Pause()
    {
        if (HPRemaining.IsDying) return;
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
    }

    public void Home()
    {
        Resume();
        SceneManager.LoadScene("Main Menu");
    }
}
