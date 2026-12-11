using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Between levels the game pauses and offers three upgrade cards; the player keeps one.</summary>
public static class UpgradeScreen
{
    public static bool IsOpen { get; private set; }

    public static void Reset() => IsOpen = false;

    class Upgrade
    {
        public string name, description;
        public Color color;
        public Func<string> now, next;
        public Func<bool> available = () => true;
        public Action apply;
    }

    static readonly Color Red = new Color(1f, 0.35f, 0.35f);
    static readonly Color Blue = new Color(0.35f, 0.7f, 1f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Green = new Color(0.35f, 1f, 0.6f);

    static readonly Upgrade[] All =
    {
        new Upgrade { name = "FIREPOWER", description = "Every bullet hits harder.", color = Red,
            now = () => $"{PlayerStats.playerDamage:0}", next = () => $"{PlayerStats.playerDamage + 4:0}",
            apply = () => PlayerStats.playerDamage += 4 },
        new Upgrade { name = "TRIGGER FINGER", description = "Shoot faster.", color = Red,
            now = () => $"{PlayerStats.playerFireRate:0.0}/s", next = () => $"{PlayerStats.playerFireRate * 1.2f:0.0}/s",
            available = () => PlayerStats.playerFireRate < 7f, apply = () => PlayerStats.playerFireRate *= 1.2f },
        new Upgrade { name = "BIG MAG", description = "More shots before reloading.", color = Blue,
            now = () => $"{PlayerStats.playerClipSize}", next = () => $"{PlayerStats.playerClipSize + 3}",
            available = () => PlayerStats.playerClipSize < 24, apply = () => PlayerStats.playerClipSize += 3 },
        new Upgrade { name = "QUICK HANDS", description = "Reload in less time.", color = Blue,
            now = () => $"{PlayerStats.playerReloadTime:0.00}s", next = () => $"{PlayerStats.playerReloadTime * 0.75f:0.00}s",
            available = () => PlayerStats.playerReloadTime > 0.35f, apply = () => PlayerStats.playerReloadTime *= 0.75f },
        new Upgrade { name = "ARMOUR", description = "One more heart, and heal up.", color = Green,
            now = () => $"{PlayerStats.playerMaxHealth}", next = () => $"{PlayerStats.playerMaxHealth + 1}",
            available = () => PlayerStats.playerMaxHealth < 9,
            apply = () => { PlayerStats.playerMaxHealth++; PlayerStats.playerHealth = PlayerStats.playerMaxHealth; } },
        new Upgrade { name = "SHARPSHOOTER", description = "More critical hits (2x+ damage).", color = Gold,
            now = () => $"{PlayerStats.playerCritChance}%", next = () => $"{PlayerStats.playerCritChance + 8}%",
            available = () => PlayerStats.playerCritChance < 45, apply = () => PlayerStats.playerCritChance += 8 },
        new Upgrade { name = "THRUSTERS", description = "Move faster.", color = Green,
            now = () => $"{PlayerStats.playerMoveSpeed:0.0}", next = () => $"{PlayerStats.playerMoveSpeed * 1.12f:0.0}",
            available = () => PlayerStats.playerMoveSpeed < 8f, apply = () => PlayerStats.playerMoveSpeed *= 1.12f },
        new Upgrade { name = "MAGNET", description = "Pull in coins and loot from further away.", color = Gold,
            now = () => $"{PlayerStats.playerMagnet:0.0}m", next = () => $"{PlayerStats.playerMagnet + 1.5f:0.0}m",
            available = () => PlayerStats.playerMagnet < 7f, apply = () => PlayerStats.playerMagnet += 1.5f },
        new Upgrade { name = "OVERCHARGE", description = "Overdrive needs fewer kills to charge.", color = Gold,
            now = () => $"{PlayerStats.playerOverdriveKills} kills", next = () => $"{PlayerStats.playerOverdriveKills - 2} kills",
            available = () => PlayerStats.playerOverdriveKills > 4, apply = () => PlayerStats.playerOverdriveKills -= 2 },
        new Upgrade { name = "LUCKY", description = "Enemies drop power-ups more often.", color = Green,
            now = () => $"{12 + PlayerStats.playerLuck * 100:0}%", next = () => $"{18 + PlayerStats.playerLuck * 100:0}%",
            available = () => PlayerStats.playerLuck < 0.3f, apply = () => PlayerStats.playerLuck += 0.06f },
        new Upgrade { name = "LONGER POWERS", description = "Power-ups last longer.", color = Blue,
            now = () => $"+{PlayerStats.playerPowerBonus:0}s", next = () => $"+{PlayerStats.playerPowerBonus + 2:0}s",
            available = () => PlayerStats.playerPowerBonus < 6f, apply = () => PlayerStats.playerPowerBonus += 2f },
    };

    public static IEnumerator Choose(int clearedLevel)
    {
        IsOpen = true;
        Time.timeScale = 0f;
        GameInput.Clear();

        var offers = All.Where(u => u.available()).OrderBy(_ => UnityEngine.Random.value).Take(3).ToList();
        Upgrade picked = null;

        var canvas = UIKit.NewCanvas("Upgrades", 20);
        var root = canvas.transform;
        UIKit.Dim(root, 0.75f);
        var title = UIKit.Text("Title", root, "LEVEL " + clearedLevel + " CLEAR!", 52, UIKit.Accent);
        title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(900, 70));
        var sub = UIKit.Text("Sub", root, "Pick an upgrade", 26, Color.white, TextAlignmentOptions.Center, false);
        sub.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -108), new Vector2(900, 40));

        var buttons = new List<Button>();
        for (int i = 0; i < offers.Count; i++)
        {
            var u = offers[i];
            float x = (i - (offers.Count - 1) / 2f) * 290f;
            var card = UIKit.Image(u.name, root, Art.RoundedRect, new Color(0.08f, 0.05f, 0.16f, 0.97f), true);
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, -40), new Vector2(260, 320));
            var stripe = UIKit.Image("Stripe", card.transform, Art.RoundedRect, u.color);
            stripe.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -8), new Vector2(244, 10));
            var n = UIKit.Text("Name", card.transform, u.name, 28, u.color);
            n.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(240, 40));
            var d = UIKit.Text("Desc", card.transform, u.description, 21, Color.white, TextAlignmentOptions.Top, false);
            d.textWrappingMode = TextWrappingModes.Normal;
            d.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -92), new Vector2(220, 110));
            var v = UIKit.Text("Value", card.transform, $"{u.now()}  <color=#FFFFFF88>→</color>  {u.next()}", 26, UIKit.Orange);
            v.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(240, 40));
            var take = UIKit.Text("Take", card.transform, "TAP TO TAKE", 16, new Color(1f, 1f, 1f, 0.5f));
            take.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(240, 24));

            var button = card.gameObject.AddComponent<Button>();
            button.interactable = false;
            button.onClick.AddListener(() => picked = u);
            buttons.Add(button);
        }

        // A short delay so a thumb still on the fire stick can't pick a card by accident
        yield return new WaitForSecondsRealtime(0.6f);
        foreach (var b in buttons) b.interactable = true;
        while (picked == null) yield return null;

        picked.apply();
        SFX.Play(SFX.PowerUp, 0.8f);
        UnityEngine.Object.Destroy(canvas.gameObject);
        IsOpen = false;
        if (!PauseMenus.GameIsPaused) Time.timeScale = 1f;
    }

    /// <summary>Lets automated tests pick a card.</summary>
    public static void PickFirstForTests()
    {
        var b = UnityEngine.Object.FindObjectsByType<Button>().FirstOrDefault(x => x.transform.parent?.name == "Upgrades");
        b?.onClick.Invoke();
    }
}
