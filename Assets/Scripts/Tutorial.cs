using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// First-game walkthrough on level 1: move, aim and shoot, ammo, then POWER once it charges.
/// Enemies wait until the player has found both sticks. Can be switched back on in Options.
/// </summary>
public static class Tutorial
{
    public static bool HoldSpawns { get; private set; }

    public static bool Done
    {
        get => PlayerPrefs.GetInt("tutorialDone", 0) == 1;
        set { PlayerPrefs.SetInt("tutorialDone", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    static bool Touch => GameInput.TouchMode;
    static bool Abort => BotPlayer.Enabled || HPRemaining.IsDying;

    public static IEnumerator Run()
    {
        HoldSpawns = true;
        var player = GameObject.FindGameObjectWithTag("Player").transform;

        // 1. Move
        var ring = Highlight("Base", "MoveArea");
        GameHud.Hint(Touch ? "Drag the LEFT stick to move" : "Move with W A S D", "STEP 1 OF 3");
        float travelled = 0f;
        Vector2 last = player.position;
        while (travelled < 3f && !Abort)
        {
            travelled += ((Vector2)player.position - last).magnitude;
            last = player.position;
            yield return null;
        }
        Clear(ring);

        // 2. Aim and shoot
        ring = Highlight("Base", "AimArea");
        GameHud.Hint(Touch ? "Drag the RIGHT stick to aim. You fire while you hold it" : "Aim with the mouse. Hold LEFT CLICK to fire", "STEP 2 OF 3");
        float firing = 0f;
        while (firing < 1.2f && !Abort)
        {
            if (GameInput.Fire && !PauseMenus.GameIsPaused) firing += Time.deltaTime;
            yield return null;
        }
        Clear(ring);

        // 3. Ammo, then let the enemies in
        ring = Highlight("ReloadButton", null);
        GameHud.Hint(Touch ? "6 shots per clip. It reloads by itself, or tap here to reload early" : "6 shots per clip. It reloads by itself, or press R", "STEP 3 OF 3");
        HoldSpawns = false;
        if (!Abort) yield return new WaitForSeconds(3.5f);
        Clear(ring);
        GameHud.Hint("Destroy enemies to fill the bar and clear the level", "GOOD LUCK!");
        if (!Abort) yield return new WaitForSeconds(3.5f);
        GameHud.Hint(null, null);
        Done = true;
        HoldSpawns = false;

        // Bonus: explain POWER the first time it charges
        var shooting = player ? player.GetComponent<Shooting>() : null;
        while (shooting && !shooting.CanPowerUp && !Abort && LevelManagement.Level == 1) yield return null;
        if (!shooting || !shooting.CanPowerUp || Abort) yield break;
        ring = Highlight("PowerButton", null);
        GameHud.Hint(Touch ? "POWER is charged! Tap it for a burst of firepower" : "POWER is charged! RIGHT CLICK for a burst of firepower", "KILLS CHARGE IT");
        for (float t = 0f; t < 8f && shooting && shooting.CanPowerUp && !Abort; t += Time.deltaTime) yield return null;
        Clear(ring);
        GameHud.Hint(null, null);
    }

    // A pulsing ring around a touch control (phones only; PC has no on-screen controls)
    static Image Highlight(string name, string parent)
    {
        if (!Touch) return null;
        foreach (var rt in Object.FindObjectsByType<RectTransform>())
        {
            if (rt.name != name || (parent != null && (!rt.parent || rt.parent.name != parent))) continue;
            var ring = UIKit.Image("TutorialRing", rt, Art.Ring, UIKit.Orange);
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ring.rectTransform.sizeDelta = rt.rect.size * 1.25f;
            ring.gameObject.AddComponent<TutorialPulse>();
            return ring;
        }
        return null;
    }

    static void Clear(Image ring)
    {
        if (ring) Object.Destroy(ring.gameObject);
    }
}

public class TutorialPulse : MonoBehaviour
{
    void Update()
    {
        float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
