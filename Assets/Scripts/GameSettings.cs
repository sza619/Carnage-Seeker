using UnityEngine;

/// <summary>Saved player settings and high score, plus one-time app setup.</summary>
public static class GameSettings
{
    public static float Volume
    {
        get => PlayerPrefs.GetFloat("musicVolume", 1f);
        set { PlayerPrefs.SetFloat("musicVolume", value); AudioListener.volume = value; }
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt("musicOn", 1) == 1;
        set { PlayerPrefs.SetInt("musicOn", value ? 1 : 0); GameMusic.ApplySettings(); }
    }

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt("sfxOn", 1) == 1;
        set => PlayerPrefs.SetInt("sfxOn", value ? 1 : 0);
    }

    public static int HighScore
    {
        get => PlayerPrefs.GetInt("highScore", 0);
        private set => PlayerPrefs.SetInt("highScore", value);
    }

    // Result of the last run, shown on the death screen
    public static int LastScore { get; private set; }
    public static float LastTime { get; private set; }
    public static bool LastWasRecord { get; private set; }

    public static void FinishRun(int score, float time)
    {
        LastScore = score;
        LastTime = time;
        LastWasRecord = score > HighScore;
        if (LastWasRecord) HighScore = score;
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        AudioListener.volume = Volume;
        Application.targetFrameRate = 60; // mobile defaults to 30
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
