using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bot mode: plays the game so the person can sit back and watch. Touching a stick (or using
/// keys/mouse on PC) takes over at once; let go for a moment and the bot carries on.
/// Any run the bot played part of is kept off the leaderboard.
/// </summary>
[DefaultExecutionOrder(-50)] // decide the input before the player scripts read it
public class BotPlayer : MonoBehaviour
{
    const float HandBackDelay = 1.5f;
    const float PreferredRange = 4.5f;

    /// <summary>The AUTO switch. Stays on between runs until turned off.</summary>
    public static bool Enabled;
    /// <summary>Set once the bot has driven at all this run.</summary>
    public static bool UsedThisRun;
    /// <summary>AUTO is on but the person has taken the controls.</summary>
    public static bool PersonInControl { get; private set; }

    Transform player;
    Shooting shooting;
    float humanUntil = -1f;
    float circle = 1f, nextFlip;
    float upgradeShownAt = -1f;
    Vector3 lastMouse;

    public static void Toggle()
    {
        Enabled = !Enabled;
        SFX.Play(SFX.Click, 0.6f);
    }

    void OnDestroy()
    {
        GameInput.BotDriving = false;
    }

    void Update()
    {
        if (!GameInput.TouchMode && Input.GetKeyDown(KeyCode.B)) Toggle();

        bool human = GameInput.HumanActive;
        if (!GameInput.TouchMode && (Input.mousePosition - lastMouse).sqrMagnitude > 9f) human = true;
        lastMouse = Input.mousePosition;
        if (human) humanUntil = Time.unscaledTime + HandBackDelay;

        PersonInControl = Enabled && Time.unscaledTime < humanUntil;
        bool drive = Enabled && !PersonInControl && LevelManagement.Started && !HPRemaining.IsDying && !PauseMenus.GameIsPaused;

        if (UpgradeScreen.IsOpen)
        {
            GameInput.BotDriving = false;
            if (drive) PickUpgrade();
            else upgradeShownAt = -1f;
            return;
        }
        upgradeShownAt = -1f;

        GameInput.BotDriving = drive;
        if (!drive) return;
        UsedThisRun = true;
        Think();
    }

    // Waits a beat so watchers can read the cards, then takes one at random
    void PickUpgrade()
    {
        if (upgradeShownAt < 0f) upgradeShownAt = Time.unscaledTime;
        if (Time.unscaledTime - upgradeShownAt < 1.6f) return;
        var cards = FindObjectsByType<Button>().Where(b => b.transform.parent && b.transform.parent.name == "Upgrades").ToArray();
        if (cards.Length == 0) return;
        cards[Random.Range(0, cards.Length)].onClick.Invoke();
        upgradeShownAt = -1f;
    }

    void Think()
    {
        if (!player)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (!go) return;
            player = go.transform;
            shooting = go.GetComponent<Shooting>();
        }
        Vector2 pos = player.position;

        Enemy target = LevelManagement.Boss != null ? LevelManagement.Boss : null;
        Enemy nearest = Enemy.Alive.OrderBy(e => ((Vector2)e.transform.position - pos).sqrMagnitude).FirstOrDefault();
        if (target == null || (nearest && ((Vector2)nearest.transform.position - pos).magnitude < 3f)) target = nearest;

        // Movement: circle the nearest enemy at mid range, switching direction now and then
        Vector2 move;
        if (nearest)
        {
            Vector2 to = (Vector2)nearest.transform.position - pos;
            move = new Vector2(-to.y, to.x).normalized * circle + to.normalized * Mathf.Clamp(to.magnitude - PreferredRange, -1f, 1f);
        }
        else
        {
            float a = Time.time * 0.8f;
            move = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * 0.6f;
        }
        if (Time.time > nextFlip)
        {
            nextFlip = Time.time + Random.Range(2f, 5f);
            circle = -circle;
        }

        // Stay off the walls
        var map = LevelManagement.Map;
        const float margin = 2.5f;
        if (pos.x < map.min.x + margin) move.x += 1.5f;
        if (pos.x > map.max.x - margin) move.x -= 1.5f;
        if (pos.y < map.min.y + margin) move.y += 1.5f;
        if (pos.y > map.max.y - margin) move.y -= 1.5f;

        // Grab nearby pickups, hearts first when hurt
        Pickup best = null;
        float bestScore = 5f;
        foreach (var p in FindObjectsByType<Pickup>())
        {
            float d = ((Vector2)p.transform.position - pos).magnitude;
            float score = d - (p.Kind == PickupKind.Health && PlayerStats.playerHealth < PlayerStats.playerMaxHealth ? 3f : 0f);
            if (score < bestScore) { bestScore = score; best = p; }
        }
        if (best) move += ((Vector2)best.transform.position - pos).normalized * 1.2f;

        // Sidestep bullets heading this way
        foreach (var p in Projectile.All)
        {
            if (!p) continue;
            Vector2 rel = pos - (Vector2)p.transform.position;
            float d = rel.magnitude;
            if (d > 3.5f || Vector2.Dot(p.Direction, rel) < 0f) continue;
            Vector2 side = rel - Vector2.Dot(rel, p.Direction) * p.Direction;
            if (side.sqrMagnitude < 1e-4f) side = new Vector2(-p.Direction.y, p.Direction.x);
            move += side.normalized * (2.5f / Mathf.Max(d, 0.4f));
        }

        // Keep clear of rammers and big bodies
        foreach (var e in Enemy.Alive)
        {
            Vector2 rel = pos - (Vector2)e.transform.position;
            float d = rel.magnitude, r = e.transform.lossyScale.x + 2f;
            if (d < r) move += rel.normalized * (r - d) * 1.5f;
        }

        GameInput.BotMove = move.sqrMagnitude > 0.0025f ? move.normalized : Vector2.zero;

        if (target)
        {
            Vector2 aim = (Vector2)target.transform.position - pos;
            GameInput.BotAim = aim.normalized;
            GameInput.BotFire = aim.magnitude < 11f;
        }
        else
        {
            GameInput.BotAim = Vector2.zero;
            GameInput.BotFire = false;
        }

        if (shooting && shooting.CanPowerUp && (LevelManagement.Boss != null || Enemy.Alive.Count >= 3))
            GameInput.BotPressPower();
    }
}
