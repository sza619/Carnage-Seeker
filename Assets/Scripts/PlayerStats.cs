using System;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    const float HitInvulnerability = 0.8f;

    public static int playerMaxHealth = 4;
    public static float playerDamage = 10f;
    public static float playerFireRate = 2.5f;   // shots per second
    public static int playerCritChance = 5;      // percent
    public static int playerClipSize = 6;
    public static float playerReloadTime = 1f;
    public static float playerMoveSpeed = 5f;
    public static float playerMagnet = 2.2f;     // coin pull radius
    public static int playerOverdriveKills = 10; // kills needed to charge the power button
    public static float playerLuck = 0f;         // extra drop chance
    public static float playerPowerBonus = 0f;   // extra power-up seconds
    public static int playerShield;              // hits the shield still blocks

    public static bool Invulnerable;             // test helper

    public static event Action ShieldHit;

    private static int _health = playerMaxHealth;
    private static float lastHitTime = -10f;

    public static int playerHealth
    {
        get { return _health; }
        set { _health = Mathf.Clamp(value, 0, playerMaxHealth); }
    }

    public static void reset()
    {
        playerMaxHealth = GameSettings.Difficulty switch
        {
            GameSettings.Level.Easy => 5,
            GameSettings.Level.Hard => 3,
            _ => 4,
        };
        playerHealth = playerMaxHealth;
        playerDamage = 10f;
        playerFireRate = 2.5f;
        playerCritChance = 5;
        playerClipSize = 6;
        playerReloadTime = 1f;
        playerMoveSpeed = 5f;
        playerMagnet = 2.2f;
        playerOverdriveKills = 10;
        playerLuck = 0f;
        playerPowerBonus = 0f;
        playerShield = 0;
        lastHitTime = -10f;
        PowerUps.Reset();
    }

    /// <summary>Damage from enemies; a short grace period stops several shots landing at once.</summary>
    public static void TakeHit()
    {
        if (Invulnerable || HPRemaining.IsDying || Time.time - lastHitTime < HitInvulnerability) return;
        lastHitTime = Time.time;
        if (playerShield > 0)
        {
            playerShield--;
            ShieldHit?.Invoke();
            return;
        }
        playerHealth--;
    }
}
