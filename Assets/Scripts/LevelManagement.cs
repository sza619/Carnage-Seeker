using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a game: levels with a kill target, a boss every third level, new enemy kinds
/// joining one at a time, loot, combos, and an upgrade pick between levels.
/// Lives on the LevelMap object, whose collider marks the playable area.
/// </summary>
public class LevelManagement : MonoBehaviour
{
    public const int BossEvery = 3;
    const float ComboWindow = 3f;

    public static int StartLevel = 1; // test helper
    public static LevelManagement I { get; private set; }

    // Worlds in order: ice, grass, purple rock, lava
    public Sprite[] sprites;
    public GameObject enemyPrefab;

    public static int Level { get; private set; }
    public static int Kills { get; private set; }
    public static int KillsNeeded { get; private set; }
    /// <summary>1 for the first Mothership (level 3), 2 for the next (level 6), and so on.</summary>
    public static int BossTier => Mathf.Max(1, Level / BossEvery);
    public static bool BossLevel => Level % BossEvery == 0;
    public static Enemy Boss { get; private set; }
    public static int Combo { get; private set; }
    public static int ComboMultiplier => Mathf.Min(4, 1 + Combo / 5);
    public static int RunCoins { get; private set; }
    public static float RunTime => I ? Time.time - I.runStart : 0f;
    public static Bounds Map { get; private set; }

    /// <summary>How long dropped power-ups last and stay active: 8 s early on, 5 s later.</summary>
    public static float PowerDuration => Level <= 3 ? 8f : Level <= 5 ? 7f : Level <= 7 ? 6f : 5f;

    Transform player;
    SpriteRenderer background;
    float runStart, lastKill;
    int dropPity;
    readonly List<EnemyKind> spawnBag = new List<EnemyKind>();

    // ---- difficulty ----
    static float DiffHp => Pick(0.8f, 1f, 1.25f);
    static float DiffFire => Pick(0.75f, 1f, 1.25f);
    static float DiffSpawn => Pick(1.25f, 1f, 0.8f);
    static float DiffScore => Pick(0.75f, 1f, 1.5f);

    static float Pick(float easy, float normal, float hard) => GameSettings.Difficulty switch
    {
        GameSettings.Level.Easy => easy,
        GameSettings.Level.Hard => hard,
        _ => normal,
    };

    void Awake()
    {
        I = this;
        UpgradeScreen.Reset();
        Map = GetComponent<Collider2D>().bounds;
        background = GetComponent<SpriteRenderer>();
        player = GameObject.FindGameObjectWithTag("Player").transform;
        Level = 1;
        Kills = KillsNeeded = Combo = RunCoins = BankedCoins = 0;
        Boss = null;
        BotPlayer.UsedThisRun = false;
        Started = false;
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    IEnumerator Start()
    {
        runStart = Time.time;
        Level = Mathf.Max(1, StartLevel);
        ShowWorld();
        yield return GameHud.Countdown();
        Started = true;
        if (Level == 1 && !Tutorial.Done && !BotPlayer.Enabled) StartCoroutine(Tutorial.Run());
        while (true)
        {
            yield return PlayLevel();
            if (HPRemaining.IsDying) yield break;
            yield return FinishLevel();
            Level++;
            ShowWorld();
            PlayerStats.playerHealth = PlayerStats.playerMaxHealth;
            SFX.Play(SFX.LevelUp, 0.7f);
            var newcomer = NewEnemy(Level);
            if (BossLevel) continue; // the boss warning is announcement enough
            if (newcomer != null)
                GameHud.Banner("LEVEL " + Level, "NEW ENEMY: " + newcomer.name + "\n<size=80%>" + newcomer.blurb + "</size>", newcomer.color, 3.2f);
            else
                GameHud.Banner("LEVEL " + Level, "HEALTH RESTORED", UIKit.Orange, 2f);
        }
    }

    void Update()
    {
        if (Combo > 0 && Time.time - lastKill > ComboWindow) Combo = 0;
    }

    void ShowWorld()
    {
        int world = (Level - 1) % sprites.Length;
        background.sprite = sprites[world];
        background.color = world == 3 ? new Color(0.78f, 0.78f, 0.78f) : Color.white; // calm the lava down
    }

    static EnemyType NewEnemy(int level)
    {
        foreach (var t in EnemyType.All)
            if (t.kind != EnemyKind.Boss && t.unlockLevel == level) return t;
        return null;
    }

    IEnumerator PlayLevel()
    {
        Kills = 0;
        if (BossLevel)
        {
            KillsNeeded = 1;
            int bossNumber = Level / BossEvery;
            GameHud.Banner("WARNING", "MOTHERSHIP INCOMING", new Color(1f, 0.25f, 0.25f), 2.5f);
            SFX.Play(SFX.Alarm, 0.8f);
            yield return new WaitForSeconds(2f);
            Boss = Spawn(EnemyKind.Boss, (1f + 0.75f * (bossNumber - 1)) * DiffHp);
            float nextEscort = Time.time + 10f;
            while (Boss != null && !HPRemaining.IsDying)
            {
                if (Time.time > nextEscort && Enemy.Alive.Count < 2)
                {
                    Spawn(EnemyKind.Scout, HpScale);
                    nextEscort = Time.time + 12f;
                }
                yield return null;
            }
            yield break;
        }

        KillsNeeded = Mathf.Min(6 + Mathf.RoundToInt(1.5f * (Level - 1)), 20 + Late);
        while (Tutorial.HoldSpawns) yield return null; // let a first-time player find the controls
        float interval = Mathf.Max(1f, 2.6f * Mathf.Pow(0.93f, Level - 1)) * DiffSpawn;
        int maxAlive = Mathf.Min(3 + (Level + 1) / 2 + Late / 3, 10);
        var newcomer = NewEnemy(Level);
        bool introduced = newcomer == null;
        float next = Time.time + 0.5f;
        while (Kills < KillsNeeded && !HPRemaining.IsDying)
        {
            int remaining = KillsNeeded - Kills;
            if (Time.time >= next && Enemy.Alive.Count < Mathf.Min(maxAlive, remaining))
            {
                bool debut = !introduced;
                var kind = introduced ? NextKind() : newcomer.kind;
                if (Enemy.Alive.Count(e => e.Type.kind == kind) >= MaxAliveOf(kind)) kind = EnemyKind.Scout;
                introduced = true;
                Spawn(kind, HpScale, debut); // a newcomer arrives where the player can see it
                next = Time.time + interval * Random.Range(0.8f, 1.2f);
            }
            yield return null;
        }
    }

    // Heavy hitters are capped so a level never turns into a wall of tanks.
    // On its debut level a newcomer appears one at a time.
    static int MaxAliveOf(EnemyKind kind)
    {
        bool debut = EnemyType.Get(kind).unlockLevel == Level;
        return kind switch
        {
            EnemyKind.Tank => debut ? 1 : Level < 12 ? 2 : 3,
            EnemyKind.Sniper or EnemyKind.Spreader => debut ? 1 : Level < 12 ? 2 : 3,
            _ => 99,
        };
    }

    // Gentle for the first nine levels, then it keeps climbing so upgrades can't make a run endless
    static int Late => Mathf.Max(0, Level - 9);
    static float HpScale => DiffHp * (1f + 0.07f * (Level - 1) + 0.12f * Late);
    static float FireScale => DiffFire * Mathf.Min(2.2f, 1f + 0.04f * (Level - 1) + 0.05f * Late);

    // Shuffled bag so the mix stays varied; common enemies appear more often
    EnemyKind NextKind()
    {
        if (spawnBag.Count == 0)
        {
            foreach (var t in EnemyType.All)
            {
                if (t.kind == EnemyKind.Boss || t.unlockLevel > Level) continue;
                int weight = t.kind switch { EnemyKind.Scout => 4, EnemyKind.Rusher => 3, EnemyKind.Tank => 1, _ => 2 };
                if (t.unlockLevel == Level) weight += 1; // show off the newcomer
                for (int i = 0; i < weight; i++) spawnBag.Add(t.kind);
            }
        }
        int pick = Random.Range(0, spawnBag.Count);
        var kind = spawnBag[pick];
        spawnBag.RemoveAt(pick);
        return kind;
    }

    IEnumerator FinishLevel()
    {
        spawnBag.Clear();
        Boss = null;
        yield return new WaitForSeconds(0.6f);
        // Sweep what is left so the next level starts clean
        foreach (var e in Enemy.Alive.ToArray()) e.Die(false);
        foreach (var p in Projectile.All.ToArray()) Destroy(p.gameObject);
        GameHud.Banner("LEVEL " + Level + " CLEAR", "", UIKit.Accent, 1.4f);
        yield return new WaitForSeconds(1.6f);
        if (HPRemaining.IsDying) yield break;
        yield return UpgradeScreen.Choose(Level);
    }

    Enemy Spawn(EnemyKind kind, float hpMultiplier, bool inView = false)
    {
        var type = EnemyType.Get(kind);
        var at = inView ? ViewSpawnPoint() : SpawnPoint(type.size);
        var enemy = Instantiate(enemyPrefab, at, Quaternion.identity).GetComponent<Enemy>();
        enemy.Setup(type, hpMultiplier, FireScale);
        return enemy;
    }

    public static void SummonEscort(Vector2 near)
    {
        if (I == null || Enemy.Alive.Count >= 3) return;
        for (int i = 0; i < 1; i++)
        {
            var e = Instantiate(I.enemyPrefab, ClampToMap(near + Random.insideUnitCircle.normalized * 2f, 1.5f), Quaternion.identity)
                .GetComponent<Enemy>();
            e.Setup(EnemyType.Get(EnemyKind.Scout), HpScale, FireScale);
        }
    }

    // Somewhere on the map, a fair distance from the player and not inside a rock
    // A point near the edge of what the camera shows, so the player sees it arrive
    Vector2 ViewSpawnPoint()
    {
        var cam = Camera.main;
        float x = Random.value < 0.5f ? 0.25f : 0.75f;
        Vector2 vp = new Vector2(x, Random.Range(0.3f, 0.7f));
        return ClampToMap(cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, 10f)), 1.5f);
    }

    Vector2 SpawnPoint(float size)
    {
        Vector2 best = ClampToMap((Vector2)player.position + Random.insideUnitCircle.normalized * 6f, 1.5f);
        for (int i = 0; i < 30; i++)
        {
            var p = new Vector2(Random.Range(Map.min.x + 1.5f, Map.max.x - 1.5f), Random.Range(Map.min.y + 1.5f, Map.max.y - 1.5f));
            float d = Vector2.Distance(p, player.position);
            if (d < 4.5f + size || d > 10f) continue;
            best = p;
            var hit = Physics2D.OverlapCircle(p, size * 0.5f);
            if (hit == null || hit.isTrigger) break;
        }
        return best;
    }

    public static void OnEnemyKilled(Enemy enemy, bool byPlayer)
    {
        if (I == null) return;
        if (enemy == Boss) Boss = null;
        Kills++;
        if (!byPlayer) return;

        var type = enemy.Type;
        Vector2 at = enemy.transform.position;
        Combo++;
        I.lastKill = Time.time;
        int points = Mathf.RoundToInt(type.score * ComboMultiplier * DiffScore);
        ScoreCounter.instance.AddPoints(points);
        if (ComboMultiplier > 1) Juice.Number(at + Vector2.up * 0.5f, "x" + ComboMultiplier, UIKit.Orange, 3f);
        PowerUps.OverdriveCharge++;
        Juice.HitStop(enemy.IsBoss ? 0.25f : type.kind == EnemyKind.Tank ? 0.08f : 0.035f);
        CameraFollow.Shake(enemy.IsBoss ? 0.5f : 0.08f);
        Haptics.Pulse(enemy.IsBoss ? 200 : 15);

        for (int i = 0; i < type.coins; i++) Pickup.Drop(PickupKind.Coin, at, 10f);
        if (enemy.IsBoss)
        {
            Pickup.Drop(PickupKind.Health, at, PowerDuration + 4f);
            Pickup.Drop(RandomPower(), at, PowerDuration + 4f);
            Pickup.Drop(RandomPower(), at, PowerDuration + 4f);
        }
        else if (Random.value < 0.12f + PlayerStats.playerLuck + I.dropPity * 0.03f)
        {
            I.dropPity = 0;
            Pickup.Drop(RandomPower(), at, PowerDuration);
        }
        else I.dropPity++;
    }

    static PickupKind RandomPower()
    {
        bool hurt = PlayerStats.playerHealth < PlayerStats.playerMaxHealth;
        float r = Random.value * 100f;
        if (r < (hurt ? 28f : 8f)) return PickupKind.Health;
        if (r < 52f) return PickupKind.Triple;
        if (r < 74f) return PickupKind.Rapid;
        if (r < 92f || Level < 2) return PickupKind.Shield;
        return PickupKind.Bomb;
    }

    /// <summary>Coins that reached the wallet. Ones the bot picks up don't count, or AUTO would farm the garage.</summary>
    public static int BankedCoins;
    /// <summary>The countdown is over and the run is live.</summary>
    public static bool Started { get; private set; }

    public static void AddCoins(int amount)
    {
        RunCoins += amount;
        if (GameInput.BotDriving) return;
        BankedCoins += amount;
        GameSettings.Coins += amount;
    }

    /// <summary>Screen-clearing bomb: wipes small enemies and their bullets, dents the boss.</summary>
    public static void Bomb(Vector2 at)
    {
        SFX.Play(SFX.BigExplode);
        CameraFollow.Shake(0.45f);
        Haptics.Pulse(120);
        Juice.Ring(at, Color.white, 0.5f, 14f, 0.6f);
        Juice.Flash(at, new Color(1f, 0.8f, 0.4f, 0.9f), 20f, 0.3f);
        foreach (var p in Projectile.All.ToArray()) Destroy(p.gameObject);
        var cam = Camera.main;
        foreach (var e in Enemy.Alive.ToArray())
        {
            Vector3 v = cam.WorldToViewportPoint(e.transform.position);
            if (v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f) continue;
            e.TakeHit(e.IsBoss ? 80f : 9999f, false);
        }
    }

    public static bool InMap(Vector2 p, float margin) =>
        p.x > Map.min.x - margin && p.x < Map.max.x + margin && p.y > Map.min.y - margin && p.y < Map.max.y + margin;

    public static Vector2 ClampToMap(Vector2 p, float inset) => new Vector2(
        Mathf.Clamp(p.x, Map.min.x + inset, Map.max.x - inset),
        Mathf.Clamp(p.y, Map.min.y + inset, Map.max.y - inset));
}
