using UnityEngine;

public enum EnemyKind { Scout, Rusher, Sniper, Spreader, Tank, Boss }

/// <summary>Stats and intro text for each enemy. New kinds join the fight at their unlock level.</summary>
public class EnemyType
{
    public EnemyKind kind;
    public string name, blurb, sprite;
    public float size, hp, speed, fireInterval;
    public int score, coins, unlockLevel;
    public Color color;

    public static readonly EnemyType[] All =
    {
        new EnemyType { kind = EnemyKind.Scout, name = "SCOUT", blurb = "", sprite = null,
            size = 0.82f, hp = 30, speed = 2.6f, fireInterval = 2f, score = 10, coins = 1, unlockLevel = 1,
            color = new Color(0.45f, 0.6f, 1f) },
        new EnemyType { kind = EnemyKind.Rusher, name = "RUSHER", blurb = "Rams straight into you. Keep moving!",
            sprite = "Enemies/enemy_rusher",
            size = 0.8f, hp = 20, speed = 3.6f, fireInterval = 0f, score = 15, coins = 1, unlockLevel = 2,
            color = new Color(1f, 0.45f, 0.15f) },
        new EnemyType { kind = EnemyKind.Sniper, name = "SNIPER", blurb = "Locks on with a laser, then fires fast. Sidestep!",
            sprite = "Enemies/enemy_sniper",
            size = 0.85f, hp = 30, speed = 1.8f, fireInterval = 3.4f, score = 20, coins = 2, unlockLevel = 4,
            color = new Color(1f, 0.2f, 0.35f) },
        new EnemyType { kind = EnemyKind.Spreader, name = "SPREADER", blurb = "Sprays a wide fan of bullets.",
            sprite = "Enemies/enemy_spreader",
            size = 0.95f, hp = 45, speed = 1.5f, fireInterval = 2.6f, score = 20, coins = 2, unlockLevel = 5,
            color = new Color(1f, 0.9f, 0.2f) },
        new EnemyType { kind = EnemyKind.Tank, name = "TANK", blurb = "Heavy armour, burst fire. Don't let it get close.",
            sprite = "Enemies/enemy_tank",
            size = 1.3f, hp = 110, speed = 0.8f, fireInterval = 3.4f, score = 40, coins = 4, unlockLevel = 7,
            color = new Color(1f, 0.55f, 0.1f) },
        new EnemyType { kind = EnemyKind.Boss, name = "MOTHERSHIP", blurb = "", sprite = "Enemies/boss_mothership",
            size = 3f, hp = 300, speed = 1f, fireInterval = 3.2f, score = 300, coins = 25, unlockLevel = 3,
            color = new Color(1f, 0.15f, 0.2f) },
    };

    public static EnemyType Get(EnemyKind kind) => All[(int)kind];
}
