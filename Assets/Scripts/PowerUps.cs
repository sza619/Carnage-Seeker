using UnityEngine;

public enum PickupKind { Health, Triple, Rapid, Shield, Bomb, Coin }

/// <summary>Timed power-ups and the overdrive charge the player is carrying right now.</summary>
public static class PowerUps
{
    public static float TripleUntil, RapidUntil;
    public static int OverdriveCharge;

    public static bool Triple => Time.time < TripleUntil;
    public static bool Rapid => Time.time < RapidUntil;

    public static void Reset()
    {
        TripleUntil = RapidUntil = 0f;
        OverdriveCharge = 0;
    }

    public static string Sprite(PickupKind kind) => kind switch
    {
        PickupKind.Health => "Pickups/pickup_health",
        PickupKind.Triple => "Pickups/pickup_triple",
        PickupKind.Rapid => "Pickups/pickup_rapid",
        PickupKind.Shield => "Pickups/pickup_shield",
        PickupKind.Bomb => "Pickups/pickup_bomb",
        _ => "Pickups/coin",
    };

    public static void Apply(PickupKind kind, Vector2 at)
    {
        float duration = LevelManagement.PowerDuration + PlayerStats.playerPowerBonus;
        switch (kind)
        {
            case PickupKind.Coin:
                LevelManagement.AddCoins(1);
                SFX.Play(SFX.Coin, 0.5f);
                return;
            case PickupKind.Health:
                PlayerStats.playerHealth++;
                Label(at, "+1 HEALTH", new Color(1f, 0.35f, 0.4f));
                break;
            case PickupKind.Triple:
                TripleUntil = Time.time + duration;
                Label(at, "TRIPLE SHOT", new Color(0.3f, 0.9f, 1f));
                break;
            case PickupKind.Rapid:
                RapidUntil = Time.time + duration;
                Label(at, "RAPID FIRE", new Color(1f, 0.9f, 0.2f));
                break;
            case PickupKind.Shield:
                PlayerStats.playerShield = 2;
                Label(at, "SHIELD", new Color(0.4f, 0.7f, 1f));
                break;
            case PickupKind.Bomb:
                LevelManagement.Bomb(at);
                break;
        }
        SFX.Play(SFX.Pickup, 0.8f);
        Haptics.Pulse(25);
    }

    static void Label(Vector2 at, string text, Color color) => Juice.Number(at + Vector2.up * 0.4f, text, color, 3.4f);
}
