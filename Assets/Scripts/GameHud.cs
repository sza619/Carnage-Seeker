using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>In-game HUD built from code: level progress, boss bar, coins, combo, active power-ups,
/// announcements, and on desktop the ammo and overdrive readouts that phones show on buttons.</summary>
public class GameHud : MonoBehaviour
{
    static GameHud instance;

    TMP_Text bannerTitle, bannerSub, coinsText, levelText, comboText, ammoText, overdriveText;
    Image progressFill, bossFill, ammoFill, overdriveFill;
    RectTransform progress, bossBar, ammoPanel;
    CanvasGroup banner;
    Image[] powerIcons, powerTimers;
    Shooting shooting;
    Coroutine bannerRoutine;
    float comboShown;
    RectTransform markerLayer;
    TMP_Text hintText, hintStep, autoLabel, botStatus;
    Image autoBack, hintBack, botBack;
    CanvasGroup hint;
    readonly List<Image> markers = new List<Image>();

    static GameHud Instance => instance ? instance : instance = Build();

    public static IEnumerator Countdown()
    {
        var hud = Instance;
        foreach (var step in new[] { "3", "2", "1", "GO!" })
        {
            hud.ShowBanner(step, step == "GO!" ? "" : "GET READY", step == "GO!" ? UIKit.Accent : UIKit.Orange, 0.75f);
            SFX.Play(SFX.Click, step == "GO!" ? 1f : 0.6f);
            yield return new WaitForSeconds(0.75f);
        }
    }

    /// <summary>Tutorial prompt under the level bar; null hides it.</summary>
    public static void Hint(string text, string step)
    {
        var hud = Instance;
        hud.hint.alpha = text == null ? 0f : 1f;
        hud.hintText.text = text ?? "";
        hud.hintStep.text = step ?? "";
        if (text != null)
            hud.hintBack.rectTransform.sizeDelta = new Vector2(hud.hintText.GetPreferredValues(text).x + 60f, 84f);
        if (text != null) SFX.Play(SFX.Click, 0.5f);
    }

    public static void Banner(string title, string sub, Color color, float seconds) =>
        Instance.ShowBanner(title, sub, color, seconds);

    void ShowBanner(string title, string sub, Color color, float seconds)
    {
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(PlayBanner(title, sub, color, seconds));
    }

    IEnumerator PlayBanner(string title, string sub, Color color, float seconds)
    {
        bannerTitle.text = title;
        bannerTitle.color = color;
        bannerSub.text = sub;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            banner.alpha = Mathf.Clamp01(Mathf.Min(t * 6f, (seconds - t) * 3f));
            bannerTitle.transform.localScale = Vector3.one * (1f + 0.4f * Mathf.Clamp01(1f - t * 5f));
            yield return null;
        }
        banner.alpha = 0f;
    }

    void Update()
    {
        coinsText.text = LevelManagement.RunCoins.ToString();
        UpdateMarkers();
        UpdateBot();

        bool boss = LevelManagement.Boss != null;
        bossBar.gameObject.SetActive(boss);
        progress.gameObject.SetActive(!boss);
        if (boss)
        {
            var b = LevelManagement.Boss;
            bossFill.fillAmount = Mathf.Clamp01(b.Hitpoints / b.MaxHitpoints);
        }
        else
        {
            levelText.text = "LEVEL " + LevelManagement.Level;
            progressFill.fillAmount = LevelManagement.KillsNeeded > 0
                ? Mathf.Clamp01(LevelManagement.Kills / (float)LevelManagement.KillsNeeded) : 0f;
        }

        int combo = LevelManagement.Combo;
        if (combo >= 2)
        {
            comboShown = 1f;
            comboText.text = "COMBO " + combo + (LevelManagement.ComboMultiplier > 1 ? "  <color=#FFAC00>x" + LevelManagement.ComboMultiplier + "</color>" : "");
        }
        comboShown = Mathf.MoveTowards(comboShown, 0f, Time.deltaTime * (combo >= 2 ? 0f : 2f));
        comboText.alpha = comboShown * (1f - banner.alpha); // make way for level banners

        float duration = LevelManagement.PowerDuration + PlayerStats.playerPowerBonus;
        ShowPower(0, PowerUps.TripleUntil - Time.time, duration);
        ShowPower(1, PowerUps.RapidUntil - Time.time, duration);
        ShowPower(2, PlayerStats.playerShield, 2f);

        if (ammoPanel != null && shooting != null)
        {
            ammoText.text = shooting.IsReloading ? "RELOADING" : "AMMO " + shooting.AmmoLeft + " / " + shooting.ClipSize;
            ammoFill.fillAmount = shooting.IsReloading ? shooting.ReloadProgress : shooting.AmmoLeft / (float)shooting.ClipSize;
            overdriveFill.fillAmount = shooting.PowerProgress;
            overdriveText.text = shooting.IsPoweredUp ? "OVERDRIVE!" : shooting.CanPowerUp ? "OVERDRIVE READY  [RIGHT CLICK]" : "OVERDRIVE";
            overdriveText.color = shooting.CanPowerUp || shooting.IsPoweredUp ? UIKit.Orange : new Color(0.85f, 0.85f, 0.85f);
        }
    }

    void ShowPower(int slot, float left, float total)
    {
        bool on = left > 0f;
        powerIcons[slot].gameObject.SetActive(on);
        if (on) powerTimers[slot].fillAmount = Mathf.Clamp01(left / total);
    }

    void UpdateBot()
    {
        bool on = BotPlayer.Enabled;
        autoBack.color = on ? new Color(UIKit.Accent.r, UIKit.Accent.g, UIKit.Accent.b, 0.85f) : new Color(0f, 0f, 0f, 0.45f);
        autoLabel.color = on ? Color.black : Color.white;
        bool show = on && !UpgradeScreen.IsOpen && !HPRemaining.IsDying;
        botBack.enabled = show;
        if (!show)
        {
            botStatus.text = "";
            return;
        }
        string status = BotPlayer.PersonInControl
            ? "<color=#FFAC00>YOU HAVE CONTROL</color>   " + (GameInput.TouchMode ? "let go to hand back" : "stop for a moment to hand back")
            : "<color=#3CF2C8>BOT PLAYING</color>   " + (GameInput.TouchMode ? "touch a stick to take over" : "move or click to take over  |  B to stop")
              + "   <color=#AAAAAA>(score won't be saved)</color>";
        if (status != botStatus.text)
        {
            botStatus.text = status;
            botBack.rectTransform.sizeDelta = new Vector2(botStatus.GetPreferredValues(status).x + 40f, 34f);
        }
    }

    // Dots on the screen edge point at enemies you can't see yet, in each enemy's colour
    void UpdateMarkers()
    {
        var cam = Camera.main;
        int used = 0;
        if (cam != null && !UpgradeScreen.IsOpen)
        {
            foreach (var e in Enemy.Alive)
            {
                Vector2 vp = cam.WorldToViewportPoint(e.transform.position);
                if (vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f) continue;
                // Pull the point back along the line from the screen centre until it sits on the edge
                Vector2 d = vp - new Vector2(0.5f, 0.5f);
                float k = Mathf.Min(0.46f / Mathf.Max(Mathf.Abs(d.x), 1e-4f), 0.44f / Mathf.Max(Mathf.Abs(d.y), 1e-4f));
                Vector2 edge = new Vector2(0.5f, 0.5f) + d * Mathf.Min(1f, k);
                if (used == markers.Count)
                    markers.Add(UIKit.Image("Marker", markerLayer, Art.Disc, Color.white));
                var m = markers[used++];
                m.gameObject.SetActive(true);
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = edge;
                m.rectTransform.anchoredPosition = Vector2.zero;
                float size = e.IsBoss ? 34f : e.Type.kind == EnemyKind.Tank ? 28f : 20f;
                float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 8f);
                m.rectTransform.sizeDelta = Vector2.one * size * pulse;
                var c = e.Type.color;
                m.color = new Color(c.r, c.g, c.b, 0.9f);
            }
        }
        for (int i = used; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
    }

    static GameHud Build()
    {
        var canvas = UIKit.NewCanvas("GameHud", 1);
        var hud = canvas.gameObject.AddComponent<GameHud>();
        var root = canvas.transform;
        hud.shooting = FindAnyObjectByType<Shooting>();
        hud.markerLayer = UIKit.Rect("Markers", root).Stretch();

        // Banner in the middle of the screen
        var b = UIKit.Rect("Banner", root).Place(new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(900, 200));
        hud.banner = b.gameObject.AddComponent<CanvasGroup>();
        hud.banner.alpha = 0f;
        hud.banner.blocksRaycasts = false;
        hud.bannerTitle = Outlined(UIKit.Text("Title", b, "", 72, UIKit.Orange));
        hud.bannerTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(900, 90));
        hud.bannerSub = Outlined(UIKit.Text("Sub", b, "", 28, Color.white));
        hud.bannerSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -45), new Vector2(900, 80));

        // Coins, under the lives counter
        var coin = UIKit.Image("Coin", root, Art.Load("Pickups/coin"), Color.white);
        coin.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22, -64), new Vector2(30, 32));
        hud.coinsText = Outlined(UIKit.Text("Coins", root, "0", 28, new Color(1f, 0.85f, 0.3f), TextAlignmentOptions.Left));
        hud.coinsText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(60, -62), new Vector2(200, 36));

        // Active power-ups, under the coins
        hud.powerIcons = new Image[3];
        hud.powerTimers = new Image[3];
        string[] icons = { "Pickups/pickup_triple", "Pickups/pickup_rapid", "Pickups/pickup_shield" };
        for (int i = 0; i < 3; i++)
        {
            var icon = UIKit.Image("Power" + i, root, Art.Load(icons[i]), Color.white);
            icon.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18 + i * 52, -104), new Vector2(46, 46));
            var timer = UIKit.Image("Timer", icon.transform, Art.Ring, Color.white);
            timer.rectTransform.Stretch();
            timer.type = Image.Type.Filled;
            timer.fillMethod = Image.FillMethod.Radial360;
            timer.fillOrigin = (int)Image.Origin360.Top;
            hud.powerIcons[i] = icon;
            hud.powerTimers[i] = timer;
            icon.gameObject.SetActive(false);
        }

        // Level progress under the score
        hud.progress = UIKit.Rect("Progress", root).Place(new Vector2(0.5f, 1f), new Vector2(0, -58), new Vector2(240, 40));
        hud.levelText = Outlined(UIKit.Text("Level", hud.progress, "LEVEL 1", 20, UIKit.Orange));
        hud.levelText.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(240, 24));
        hud.progressFill = Bar(hud.progress, new Vector2(0, -28), new Vector2(200, 9), UIKit.Accent);

        // Boss health across the top
        hud.bossBar = UIKit.Rect("BossBar", root).Place(new Vector2(0.5f, 1f), new Vector2(0, -58), new Vector2(560, 44));
        var bossName = Outlined(UIKit.Text("Name", hud.bossBar, "MOTHERSHIP", 20, new Color(1f, 0.4f, 0.4f)));
        bossName.rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(560, 22));
        hud.bossFill = Bar(hud.bossBar, new Vector2(0, -26), new Vector2(520, 16), new Color(1f, 0.2f, 0.25f));
        hud.bossBar.gameObject.SetActive(false);

        // Combo
        hud.comboText = Outlined(UIKit.Text("Combo", root, "", 24, Color.white));
        hud.comboText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -112), new Vector2(400, 30));
        hud.comboText.alpha = 0f;

        // Tutorial hint, under the level bar
        var h = UIKit.Rect("Hint", root).Place(new Vector2(0.5f, 1f), new Vector2(0, -146), new Vector2(900, 84));
        hud.hint = h.gameObject.AddComponent<CanvasGroup>();
        hud.hintBack = UIKit.Image("Back", h, Art.RoundedRect, new Color(0f, 0f, 0f, 0.55f));
        hud.hintBack.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 84));
        hud.hint.alpha = 0f;
        hud.hint.blocksRaycasts = false;
        hud.hintStep = Outlined(UIKit.Text("Step", h, "", 18, UIKit.Orange));
        hud.hintStep.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(900, 24));
        hud.hintText = Outlined(UIKit.Text("Text", h, "", 28, Color.white));
        hud.hintText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -34), new Vector2(900, 40));

        // AUTO switch for bot mode: next to the pause button on phones, top right on PC (or press B)
        bool touch = GameInput.TouchMode;
        hud.autoBack = UIKit.Image("AutoButton", root, Art.RoundedRect, Color.black, true);
        hud.autoBack.rectTransform.Place(new Vector2(1f, 1f), touch ? new Vector2(-104, -27) : new Vector2(-16, -14), new Vector2(96, 42));
        hud.autoBack.gameObject.AddComponent<Button>().onClick.AddListener(BotPlayer.Toggle);
        hud.autoLabel = UIKit.Text("Label", hud.autoBack.transform, "AUTO", 20, Color.white);
        hud.autoLabel.rectTransform.Stretch();
        hud.botBack = UIKit.Image("BotStatusBack", root, Art.RoundedRect, new Color(0f, 0f, 0f, 0.6f));
        hud.botBack.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(600, 34));
        hud.botBack.enabled = false;
        hud.botStatus = Outlined(UIKit.Text("BotStatus", hud.botBack.transform, "", 19, Color.white));
        hud.botStatus.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 34));
        canvas.gameObject.AddComponent<BotPlayer>();

        // Desktop only: phones show these on the touch buttons
        if (!GameInput.TouchMode)
        {
            hud.ammoPanel = UIKit.Rect("Ammo", root).Place(new Vector2(1f, 0f), new Vector2(-24, 20), new Vector2(320, 90));
            hud.overdriveText = Outlined(UIKit.Text("OverdriveText", hud.ammoPanel, "", 18, UIKit.Orange, TextAlignmentOptions.Right));
            hud.overdriveText.rectTransform.Place(new Vector2(1f, 1f), Vector2.zero, new Vector2(320, 22));
            hud.overdriveFill = Bar(hud.ammoPanel, new Vector2(0, -26), new Vector2(200, 8), UIKit.Orange, new Vector2(1f, 1f));
            hud.ammoText = Outlined(UIKit.Text("AmmoText", hud.ammoPanel, "", 22, Color.white, TextAlignmentOptions.Right));
            hud.ammoText.rectTransform.Place(new Vector2(1f, 1f), new Vector2(0, -44), new Vector2(320, 26));
            hud.ammoFill = Bar(hud.ammoPanel, new Vector2(0, -74), new Vector2(200, 8), UIKit.Accent, new Vector2(1f, 1f));
        }
        return hud;
    }

    public static TMP_Text Outlined(TMP_Text text)
    {
        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(0, 0, 0, 200);
        return text;
    }

    static Image Bar(Transform parent, Vector2 pos, Vector2 size, Color color, Vector2? anchor = null)
    {
        var a = anchor ?? new Vector2(0.5f, 1f);
        var back = UIKit.Image("Bar", parent, Art.RoundedRect, new Color(0f, 0f, 0f, 0.55f));
        back.rectTransform.Place(a, pos, size + new Vector2(4, 4));
        var fill = UIKit.Image("Fill", back.transform, Art.White, color);
        fill.rectTransform.Stretch();
        fill.rectTransform.offsetMin = new Vector2(2, 2);
        fill.rectTransform.offsetMax = new Vector2(-2, -2);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        return fill;
    }
}
