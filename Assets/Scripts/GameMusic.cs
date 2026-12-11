using UnityEngine;

/// <summary>Background music that keeps playing across scenes.</summary>
public class GameMusic : MonoBehaviour
{
    public static GameMusic instance;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        ApplySettings();
    }

    public static void ApplySettings()
    {
        if (instance != null)
            instance.GetComponent<AudioSource>().mute = !GameSettings.MusicOn;
    }
}
