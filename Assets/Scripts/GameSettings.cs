using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Saved player settings, progress (coins, skins, records) and one-time app setup.</summary>
public static class GameSettings
{
    public enum Level { Easy, Normal, Hard }

    // ---- Audio ----
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("musicVolume", 1f);
        set { PlayerPrefs.SetFloat("musicVolume", value); GameMusic.ApplySettings(); }
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt("musicOn", 1) == 1;
        set { PlayerPrefs.SetInt("musicOn", value ? 1 : 0); GameMusic.ApplySettings(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("sfxVolume", 1f);
        set => PlayerPrefs.SetFloat("sfxVolume", value);
    }

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt("sfxOn", 1) == 1;
        set => PlayerPrefs.SetInt("sfxOn", value ? 1 : 0);
    }

    // ---- Controls ----
    public static bool Vibration
    {
        get => PlayerPrefs.GetInt("vibration", 1) == 1;
        set => PlayerPrefs.SetInt("vibration", value ? 1 : 0);
    }

    public static float StickSize
    {
        get => PlayerPrefs.GetFloat("stickSize", 1f);
        set => PlayerPrefs.SetFloat("stickSize", value);
    }

    public static bool LeftHanded
    {
        get => PlayerPrefs.GetInt("leftHanded", 0) == 1;
        set => PlayerPrefs.SetInt("leftHanded", value ? 1 : 0);
    }

    // ---- Game ----
    public static Level Difficulty
    {
        get => (Level)PlayerPrefs.GetInt("difficulty", (int)Level.Normal);
        set => PlayerPrefs.SetInt("difficulty", (int)value);
    }

    public static int Coins
    {
        get => PlayerPrefs.GetInt("coins", 0);
        set => PlayerPrefs.SetInt("coins", Mathf.Max(0, value));
    }

    public static int HighScore => Records.Count > 0 ? Records[0].score : PlayerPrefs.GetInt("highScore", 0);

    // ---- Robot colours ----
    public class Skin
    {
        public string id, name;
        public Color color;
        public int price;
    }

    public static readonly Skin[] Skins =
    {
        new Skin { id = "green", name = "Toxic Green", color = new Color(0.1f, 1f, 0.75f), price = 0 },
        new Skin { id = "yellow", name = "Volt Yellow", color = new Color(1f, 0.9f, 0.1f), price = 0 },
        new Skin { id = "red", name = "Rage Red", color = new Color(1f, 0.2f, 0.15f), price = 0 },
        new Skin { id = "cyan", name = "Ice Cyan", color = new Color(0.2f, 0.9f, 1f), price = 50 },
        new Skin { id = "blue", name = "Deep Blue", color = new Color(0.2f, 0.45f, 1f), price = 80 },
        new Skin { id = "orange", name = "Magma", color = new Color(1f, 0.5f, 0.1f), price = 120 },
        new Skin { id = "purple", name = "Void Purple", color = new Color(0.6f, 0.25f, 1f), price = 160 },
        new Skin { id = "pink", name = "Neon Pink", color = new Color(1f, 0.25f, 0.75f), price = 200 },
        new Skin { id = "white", name = "Ghost", color = new Color(0.95f, 0.95f, 1f), price = 300 },
    };

    public static Skin CurrentSkin
    {
        get
        {
            string id = PlayerPrefs.GetString("skin", "green");
            return Array.Find(Skins, s => s.id == id) ?? Skins[0];
        }
        set => PlayerPrefs.SetString("skin", value.id);
    }

    public static bool Owns(Skin skin) => skin.price == 0 || PlayerPrefs.GetInt("owns_" + skin.id, 0) == 1;

    public static bool Buy(Skin skin)
    {
        if (Owns(skin) || Coins < skin.price) return false;
        Coins -= skin.price;
        PlayerPrefs.SetInt("owns_" + skin.id, 1);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Robot sprite for a skin; the green original lives in the scene.</summary>
    public static Sprite SkinSprite(Skin skin, Sprite original) =>
        skin.id == "green" ? original : Art.Load("Player/robot_" + skin.id) ?? original;

    // ---- Leaderboard ----
    [Serializable]
    public class Record
    {
        public int score, level, seconds, difficulty;
        public string date, name;
    }

    [Serializable]
    class RecordList { public List<Record> items = new List<Record>(); }

    static RecordList records;

    public static List<Record> Records
    {
        get
        {
            if (records == null)
            {
                records = JsonUtility.FromJson<RecordList>(PlayerPrefs.GetString("records", "{}")) ?? new RecordList();
                records.items ??= new List<Record>();
            }
            return records.items;
        }
    }

    // ---- Last run, shown on the death screen ----
    public static Record LastRun { get; private set; }
    public static int LastCoins { get; private set; }
    public static int LastRank { get; private set; }
    public static bool LastWasRecord { get; private set; }
    /// <summary>The bot played part of the last run, so it was kept off the leaderboard.</summary>
    public static bool LastAssisted { get; private set; }

    public static string PlayerName
    {
        get => PlayerPrefs.GetString("playerName", "");
        set => PlayerPrefs.SetString("playerName", value);
    }

    public static void FinishRun(int score, float time, int level, int coinsEarned, bool assisted)
    {
        LastAssisted = assisted;
        LastWasRecord = !assisted && score > HighScore;
        LastCoins = coinsEarned;
        LastRun = new Record
        {
            score = score, level = level, seconds = Mathf.FloorToInt(time),
            difficulty = (int)Difficulty, date = DateTime.Now.ToString("d MMM"), name = PlayerName,
        };
        if (assisted)
        {
            LastRank = 0;
            return;
        }
        Records.Add(LastRun);
        Records.Sort((a, b) => b.score.CompareTo(a.score));
        LastRank = Records.IndexOf(LastRun) + 1;
        if (Records.Count > 10) Records.RemoveRange(10, Records.Count - 10);
        if (LastRank > 10) LastRank = 0;
        PlayerPrefs.SetString("records", JsonUtility.ToJson(records));
        PlayerPrefs.Save();
    }

    /// <summary>Puts the name typed on the death screen on the last run's leaderboard row.</summary>
    public static void NameLastRun(string name)
    {
        PlayerName = name;
        if (LastRun != null) LastRun.name = name;
        PlayerPrefs.SetString("records", JsonUtility.ToJson(records));
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        records = null;
        AudioListener.volume = 1f;
        Application.targetFrameRate = 60; // mobile defaults to 30
#if UNITY_ANDROID && !UNITY_EDITOR
        // A smaller audio buffer makes shots sound when they fire instead of a beat later
        var audio = AudioSettings.GetConfiguration();
        if (audio.dspBufferSize > 512)
        {
            audio.dspBufferSize = 512;
            AudioSettings.Reset(audio);
        }
#endif
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
