using UnityEngine;

/// <summary>
/// Sound effects. The original recorded clips live in Resources; the extra blips for
/// pickups, explosions and UI are synthesised at startup so no audio files are needed.
/// </summary>
public class SFX : MonoBehaviour
{
    public static AudioClip firing, enemyDeath, playerDeath;
    public static AudioClip Click, Pickup, Coin, PowerUp, Explode, BigExplode, Alarm, LevelUp, Shield, Hurt;

    static AudioSource audioSrc;

    // Kept for the scene object that used to own the audio source
    void Awake() => Ensure();

    static void Ensure()
    {
        if (audioSrc != null) return;
        var go = new GameObject("SFX");
        DontDestroyOnLoad(go);
        audioSrc = go.AddComponent<AudioSource>();
        audioSrc.playOnAwake = false;

        firing = Resources.Load<AudioClip>("player_shoot");
        enemyDeath = Resources.Load<AudioClip>("enemy_death");
        playerDeath = Resources.Load<AudioClip>("player_death");

        Click = Tone("click", 0.05f, t => Square(t, 900f) * Decay(t, 0.05f) * 0.4f);
        Pickup = Tone("pickup", 0.3f, t => Square(t, Step(t, 0.07f, 660f, 880f, 1100f, 1320f)) * Decay(t, 0.3f) * 0.35f);
        Coin = Tone("coin", 0.18f, t => Square(t, t < 0.06f ? 988f : 1319f) * Decay(t, 0.18f) * 0.3f);
        PowerUp = Tone("powerup", 0.6f, t => Square(t, 220f + 900f * t) * Decay(t, 0.6f) * 0.3f);
        Explode = Tone("explode", 0.35f, t => Noise() * Decay(t, 0.35f) * 0.6f);
        BigExplode = Tone("bigexplode", 1.2f, t => (Noise() * 0.7f + Mathf.Sin(t * 2 * Mathf.PI * (60f - 30f * t)) * 0.5f) * Decay(t, 1.2f));
        Alarm = Tone("alarm", 1.2f, t => Square(t, (int)(t * 5) % 2 == 0 ? 520f : 390f) * 0.25f * Mathf.Clamp01((1.2f - t) * 5f));
        LevelUp = Tone("levelup", 0.7f, t => Square(t, Step(t, 0.12f, 523f, 659f, 784f, 1047f)) * Decay(t, 0.7f) * 0.3f);
        Shield = Tone("shield", 0.25f, t => Mathf.Sin(t * 2 * Mathf.PI * (1200f - 2400f * t)) * Decay(t, 0.25f) * 0.5f);
        Hurt = Tone("hurt", 0.25f, t => Square(t, 180f - 300f * t) * Decay(t, 0.25f) * 0.35f);
    }

    public static void PlaySound(string clip)
    {
        Ensure();
        switch (clip)
        {
            case "firing": Play(firing, 0.6f); break;
            case "enemyDeath": Play(enemyDeath); break;
            case "playerDeath": Play(playerDeath); break;
        }
    }

    public static void Play(AudioClip clip, float volume = 1f)
    {
        Ensure();
        if (clip == null || !GameSettings.SfxOn) return;
        audioSrc.PlayOneShot(clip, volume * GameSettings.SfxVolume);
    }

    // ---- tiny synthesiser ----
    const int Rate = 22050;
    static uint seed = 12345;

    static AudioClip Tone(string name, float seconds, System.Func<float, float> wave)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Square(float t, float freq) => Mathf.Repeat(t * freq, 1f) < 0.5f ? 1f : -1f;
    static float Decay(float t, float length) => Mathf.Pow(Mathf.Clamp01(1f - t / length), 2f);
    static float Step(float t, float each, params float[] notes) => notes[Mathf.Min(notes.Length - 1, (int)(t / each))];

    static float Noise()
    {
        seed = seed * 1664525u + 1013904223u;
        return (seed >> 8) / 8388608f - 1f;
    }
}
