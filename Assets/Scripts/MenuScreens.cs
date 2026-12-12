using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Main menu screens built from code: options, the garage (robot colours) and high scores.</summary>
public class MenuScreens : MonoBehaviour
{
    static readonly string[] Modes = { "EASY", "NORMAL", "HARD" };

    public Sprite robot; // the original green robot

    Canvas canvas;
    GameObject open;

    void Start()
    {
        canvas = UIKit.NewCanvas("MenuScreens", 5);
        BotPlayer.Enabled = false; // AUTO carries over restarts, not trips back to the menu
        Hook("OptionButton", ShowOptions);
        Hook("GarageButton", ShowGarage);
        Hook("ScoresButton", ShowScores);
    }

    void Hook(string name, UnityEngine.Events.UnityAction action)
    {
        foreach (var b in FindObjectsByType<Button>())
            if (b.name == name) b.onClick.AddListener(action);
    }

    void Update()
    {
        if (open != null && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void Close()
    {
        if (open != null) Destroy(open);
        open = null;
        PlayerPrefs.Save();
    }

    Transform NewScreen(string title, Vector2 size)
    {
        Close();
        var dim = UIKit.Dim(canvas.transform, 0.6f);
        open = dim.gameObject;
        var panel = UIKit.Panel(title, dim.transform, size).transform;
        UIKit.Text("Title", panel, title, 36, UIKit.Orange).rectTransform
            .Place(new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(size.x, 50));
        UIKit.Button("Back", panel, "BACK", Vector2.zero, new Vector2(160, 46), Close)
            .GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(160, 46));
        return panel;
    }

    void ShowOptions()
    {
        var p = NewScreen("OPTIONS", new Vector2(620, 560));
        UIKit.Slider(p, "MUSIC", 150, GameSettings.MusicOn ? GameSettings.MusicVolume : 0f, v =>
        {
            GameSettings.MusicVolume = v;
            GameSettings.MusicOn = v > 0f;
        });
        UIKit.Slider(p, "SOUND FX", 100, GameSettings.SfxOn ? GameSettings.SfxVolume : 0f, v =>
        {
            GameSettings.SfxVolume = v;
            GameSettings.SfxOn = v > 0f;
        });
        UIKit.Toggle(p, "VIBRATION", 50, GameSettings.Vibration, on =>
        {
            GameSettings.Vibration = on;
            if (on) Haptics.Pulse(40);
        });
        UIKit.Choice(p, "DIFFICULTY", 0, Modes, (int)GameSettings.Difficulty, i => GameSettings.Difficulty = (GameSettings.Level)i);
        UIKit.Slider(p, "STICK SIZE", -50, GameSettings.StickSize, v => GameSettings.StickSize = v, 0.75f, 1.35f);
        UIKit.Choice(p, "AIM STICK", -100, new[] { "LEFT", "RIGHT" }, GameSettings.LeftHanded ? 0 : 1,
            i => GameSettings.LeftHanded = i == 0);
        UIKit.Choice(p, "TUTORIAL", -150, new[] { "OFF", "ON" }, Tutorial.Done ? 0 : 1, i => Tutorial.Done = i == 0);
        var note = UIKit.Text("Note", p, "Difficulty and tutorial apply from your next game", 16, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Center, false);
        note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(560, 24));
    }

    void ShowGarage()
    {
        var p = NewScreen("GARAGE", new Vector2(720, 500));
        var preview = UIKit.Image("Preview", p, null, Color.white);
        preview.preserveAspect = true;
        preview.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(40, 20), new Vector2(260, 230));
        var skinName = UIKit.Text("SkinName", p, "", 26, Color.white);
        skinName.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(40, -125), new Vector2(260, 34));

        var coins = UIKit.Text("Coins", p, "", 24, new Color(1f, 0.85f, 0.3f), TextAlignmentOptions.Right);
        coins.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24, -26), new Vector2(70, 34));
        var coinIcon = UIKit.Image("CoinIcon", coins.transform, Art.Load("Pickups/coin"), Color.white);
        coinIcon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(-10, 0), new Vector2(26, 28));
        var info = UIKit.Text("Info", p, "", 18, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.Center, false);
        info.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-30, 62), new Vector2(360, 26));

        var swatches = new List<(GameSettings.Skin skin, Image ring, TMP_Text price)>();
        void Refresh()
        {
            var current = GameSettings.CurrentSkin;
            preview.sprite = GameSettings.SkinSprite(current, robot);
            skinName.text = current.name;
            skinName.color = current.color;
            coins.text = GameSettings.Coins.ToString();
            foreach (var (skin, ring, price) in swatches)
            {
                ring.enabled = skin == current;
                price.text = GameSettings.Owns(skin) ? "" : skin.price.ToString();
            }
        }

        for (int i = 0; i < GameSettings.Skins.Length; i++)
        {
            var skin = GameSettings.Skins[i];
            Vector2 pos = new Vector2(-300 + (i % 3) * 110, 118 - (i / 3) * 98);
            var swatch = UIKit.Image(skin.id, p, Art.Disc, skin.color, true);
            swatch.rectTransform.Place(new Vector2(1f, 0.5f), pos, new Vector2(70, 70));
            var ring = UIKit.Image("Selected", swatch.transform, Art.Ring, Color.white);
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
            var price = UIKit.Text("Price", swatch.transform, "", 18, Color.white);
            price.outlineWidth = 0.25f;
            price.outlineColor = new Color32(0, 0, 0, 255);
            price.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, -24), new Vector2(90, 24));
            swatches.Add((skin, ring, price));

            var button = swatch.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() =>
            {
                bool bought = !GameSettings.Owns(skin) && GameSettings.Buy(skin);
                if (GameSettings.Owns(skin))
                {
                    GameSettings.CurrentSkin = skin;
                    SFX.Play(bought ? SFX.LevelUp : SFX.Pickup, 0.6f);
                    info.text = bought ? "Unlocked " + skin.name + "!" : "";
                }
                else
                {
                    info.text = $"Need {skin.price - GameSettings.Coins} more coins. Enemies drop them!";
                    SFX.Play(SFX.Hurt, 0.5f);
                }
                Refresh();
            });
        }
        info.text = "Tap a colour. Locked ones cost coins.";
        Refresh();
    }

    void ShowScores()
    {
        var p = NewScreen("HIGH SCORES", new Vector2(800, 500));
        var records = GameSettings.Records;
        string[] heads = { "#", "NAME", "SCORE", "LEVEL", "TIME", "MODE", "DATE" };
        float[] xs = { -350, -240, -100, 0, 90, 190, 300 };
        for (int c = 0; c < heads.Length; c++)
            Cell(p, heads[c], xs[c], 140, UIKit.Orange, 18, c == 1 ? 180 : 120);
        if (records.Count == 0)
            Cell(p, "No games yet. Go blow something up!", 0, 40, Color.white, 22, 600);
        for (int i = 0; i < records.Count; i++)
        {
            var r = records[i];
            bool last = r == GameSettings.LastRun;
            var color = last ? UIKit.Accent : i == 0 ? new Color(1f, 0.85f, 0.3f) : Color.white;
            float y = 106 - i * 28;
            Cell(p, (i + 1).ToString(), xs[0], y, color);
            Cell(p, string.IsNullOrEmpty(r.name) ? "-" : r.name, xs[1], y, color, 20, 180);
            Cell(p, r.score.ToString(), xs[2], y, color);
            Cell(p, r.level.ToString(), xs[3], y, color);
            Cell(p, $"{r.seconds / 60}:{r.seconds % 60:00}", xs[4], y, color);
            Cell(p, Modes[Mathf.Clamp(r.difficulty, 0, 2)], xs[5], y, color);
            Cell(p, r.date, xs[6], y, color);
        }
    }

    static void Cell(Transform parent, string text, float x, float y, Color color, float size = 20, float width = 120)
    {
        UIKit.Text("Cell", parent, text, size, color, TextAlignmentOptions.Center, size < 20 || color != Color.white)
            .rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, 26));
    }
}
