using UnityEngine;

/// <summary>Background music that keeps playing across scenes.</summary>
public class GameMusic : MonoBehaviour
{
    public static GameMusic instance;

    AudioSource source;
    float baseVolume;

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
        baseVolume = source.volume;
        ApplySettings();
    }

    public static void ApplySettings()
    {
        if (instance == null) return;
        instance.source.mute = !GameSettings.MusicOn;
        instance.source.volume = instance.baseVolume * GameSettings.MusicVolume;
    }
}
