using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Alive = new List<Enemy>();

    const float SpawnTime = 0.6f;

    // Set on the prefab; the scout uses them as they are
    public float speed;
    public float stoppingDistance;
    public float goBackDistance;
    public float Hitpoints;
    public float MaxHitpoints = 3;
    public HealthBarEnemy healthBar;
    public float startShot;
    public GameObject projectile;

    public EnemyType Type { get; private set; }
    bool droppedHalfway;
    public bool IsBoss => Type.kind == EnemyKind.Boss;

    Transform player;
    SpriteRenderer sprite;
    Rigidbody2D rb;
    Camera cam;
    LineRenderer laser;
    Vector2 velocity;
    float fireTimer, fireInterval, born, orbitSign, spin;
    int pattern;
    bool busy, dead;

    void OnEnable() => Alive.Add(this);
    void OnDisable() => Alive.Remove(this);

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        Type = EnemyType.Get(EnemyKind.Scout);
    }

    /// <summary>Turns the prefab into the given kind of enemy.</summary>
    public void Setup(EnemyType type, float hpMultiplier, float fireMultiplier)
    {
        Type = type;
        speed = type.speed;
        MaxHitpoints = Hitpoints = Mathf.Round(type.hp * hpMultiplier);
        fireInterval = type.fireInterval / fireMultiplier;
        orbitSign = Random.value < 0.5f ? -1f : 1f;

        if (type.sprite != null)
        {
            sprite.sprite = Art.Load(type.sprite);
            float scale = type.size / sprite.sprite.bounds.size.x;
            transform.localScale = new Vector3(scale, scale, 1f);
            GetComponent<CircleCollider2D>().radius = sprite.sprite.bounds.extents.x * 0.78f;
        }
        if (type.kind == EnemyKind.Tank || IsBoss) rb.mass = 50f;
        healthBar.Offset = new Vector3(0f, type.size * 0.55f + 0.15f, 0f);
        if (IsBoss) healthBar.gameObject.SetActive(false); // the boss gets a bar across the top
        if (type.kind == EnemyKind.Sniper) laser = MakeLaser();
    }

    void Start()
    {
        if (fireInterval <= 0f && Type.kind == EnemyKind.Scout) fireInterval = startShot; // placed by hand
        if (MaxHitpoints <= 0) MaxHitpoints = Hitpoints = Type.hp;
        healthBar.SetHealth(Hitpoints, MaxHitpoints);
        fireTimer = fireInterval * Random.Range(0.6f, 1.1f) + SpawnTime;
        born = Time.time;
        Juice.Ring(transform.position, Type.color, Type.size * 2f, Type.size * 0.6f, SpawnTime);
    }

    public void TakeHit(float damage, bool crit)
    {
        if (dead || Time.time - born < SpawnTime * 0.5f) return;
        Hitpoints -= damage;
        healthBar.SetHealth(Hitpoints, MaxHitpoints);
        Juice.Number(transform.position, Mathf.RoundToInt(damage) + (crit ? "!" : ""),
            crit ? new Color(1f, 0.85f, 0.1f) : Color.white, crit ? 4.5f : 3.2f);
        if (Hitpoints <= 0)
        {
            Die(true);
            return;
        }
        if (IsBoss && !droppedHalfway && Hitpoints < MaxHitpoints * 0.5f)
        {
            droppedHalfway = true; // a breather halfway through the fight
            Pickup.Drop(PickupKind.Health, transform.position, 12f);
        }
        StartCoroutine(Flash());
    }

    /// <summary>Removes the enemy. Only kills by the player score points and drop loot.</summary>
    public void Die(bool byPlayer)
    {
        if (dead) return;
        dead = true;
        Juice.Explosion(transform.position, Type.color, Type.size);
        if (IsBoss)
        {
            SFX.Play(SFX.BigExplode);
            for (int i = 0; i < 6; i++)
                Juice.Explosion((Vector2)transform.position + Random.insideUnitCircle * Type.size * 0.5f, Type.color, 1.2f);
        }
        else SFX.Play(SFX.Explode, 0.6f);
        SFX.PlaySound("enemyDeath");
        LevelManagement.OnEnemyKilled(this, byPlayer);
        Destroy(gameObject);
    }

    IEnumerator Flash()
    {
        sprite.color = new Color(1f, 0.45f, 0.45f);
        yield return new WaitForSeconds(0.08f);
        sprite.color = Color.white;
    }

    void Update()
    {
        rb.linearVelocity = Vector2.zero; // only scripts move enemies, never collisions
        if (HPRemaining.IsDying || dead) return;

        float age = Time.time - born;
        if (age < SpawnTime)
        {
            float s = Mathf.SmoothStep(0.2f, 1f, age / SpawnTime);
            sprite.color = new Color(1f, 1f, 1f, s);
            return;
        }

        Vector2 pos = transform.position;
        Vector2 toPlayer = (Vector2)player.position - pos;
        float distance = toPlayer.magnitude;
        Vector2 dir = toPlayer / Mathf.Max(distance, 0.01f);

        switch (Type.kind)
        {
            case EnemyKind.Scout:
                if (distance > stoppingDistance) Move(dir * speed);
                else if (distance < goBackDistance) Move(-dir * speed);
                if (Ready()) Shoot(dir, 4f, Color.white);
                break;

            case EnemyKind.Rusher:
                // Steers like a missile: it can be dodged by moving sideways at the last moment
                if (velocity == Vector2.zero) velocity = dir * speed;
                velocity = Vector3.RotateTowards(velocity, dir * speed, 2.2f * Time.deltaTime, 0f);
                Move(velocity);
                transform.rotation = Quaternion.Euler(0, 0, Angle(velocity));
                break;

            case EnemyKind.Sniper:
                Face(dir, 6f);
                if (!busy) Hover(dir, distance, 4.5f, 0.5f);
                if (Ready()) StartCoroutine(SniperShot());
                break;

            case EnemyKind.Spreader:
                spin += 40f * Time.deltaTime;
                transform.rotation = Quaternion.Euler(0, 0, spin);
                Hover(dir, distance, 3.5f, 1f);
                if (Ready()) Fan(dir, 5, 60f, 3.2f, new Color(1f, 0.95f, 0.4f));
                break;

            case EnemyKind.Tank:
                Face(dir, 1.5f);
                if (distance > 2.2f) Move(dir * speed);
                if (Ready()) StartCoroutine(Burst(3, 0.22f, 3.6f, new Color(1f, 0.6f, 0.2f)));
                break;

            case EnemyKind.Boss:
                spin += 15f * Time.deltaTime;
                transform.rotation = Quaternion.Euler(0, 0, spin);
                Hover(dir, distance, Mathf.Max(4.5f, 5.8f - 0.3f * LevelManagement.BossTier), 0.6f); // keeps its distance so its patterns can be read and dodged
                if (Ready()) StartCoroutine(BossAttack());
                break;
        }
    }

    bool Ready()
    {
        if (fireInterval <= 0f || busy) return false;
        fireTimer -= Time.deltaTime;
        if (fireTimer > 0f || !OnScreen()) return false;
        fireTimer = fireInterval;
        if (IsBoss && Hitpoints < MaxHitpoints * 0.5f) fireTimer *= 0.8f; // angrier when hurt
        return true;
    }

    // Shooting from off screen is unfair, so enemies only fire once the player can see them
    bool OnScreen()
    {
        Vector3 v = cam.WorldToViewportPoint(transform.position);
        return v.x > -0.02f && v.x < 1.02f && v.y > -0.02f && v.y < 1.02f;
    }

    void Move(Vector2 v)
    {
        Vector2 next = (Vector2)transform.position + v * Time.deltaTime;
        transform.position = LevelManagement.ClampToMap(next, 0.6f);
    }

    // Keeps a preferred distance from the player while slowly circling them
    void Hover(Vector2 dir, float distance, float preferred, float orbit)
    {
        Vector2 radial = dir * Mathf.Clamp(distance - preferred, -1f, 1f);
        Vector2 tangent = new Vector2(-dir.y, dir.x) * orbitSign * orbit;
        Move((radial + tangent) * speed);
    }

    void Face(Vector2 dir, float turnSpeed)
    {
        float z = Mathf.LerpAngle(transform.eulerAngles.z, Angle(dir), turnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0, 0, z);
    }

    // The art points up, so "facing" a direction means rotating up onto it
    static float Angle(Vector2 dir) => Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

    Vector2 AimDirection() => ((Vector2)player.position - (Vector2)transform.position).normalized;

    void Shoot(Vector2 dir, float bulletSpeed, Color tint, float size = 1f)
    {
        Projectile.Fire(projectile, (Vector2)transform.position + dir * Type.size * 0.4f, dir, bulletSpeed, tint, size);
    }

    void Fan(Vector2 dir, int count, float spread, float bulletSpeed, Color tint)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f : Mathf.Lerp(-spread / 2f, spread / 2f, i / (count - 1f));
            Shoot(Quaternion.Euler(0, 0, angle) * dir, bulletSpeed, tint);
        }
    }

    IEnumerator Burst(int shots, float gap, float bulletSpeed, Color tint)
    {
        busy = true;
        for (int i = 0; i < shots && !dead; i++)
        {
            Shoot(AimDirection(), bulletSpeed, tint);
            yield return new WaitForSeconds(gap);
        }
        busy = false;
    }

    IEnumerator SniperShot()
    {
        busy = true;
        laser.enabled = true;
        for (float t = 0f; t < 1.1f && !dead; t += Time.deltaTime)
        {
            bool locked = t > 0.8f; // stops tracking just before firing, so it can be dodged
            if (!locked) laser.SetPosition(1, player.position);
            laser.SetPosition(0, transform.position);
            float a = locked ? (Mathf.Repeat(t * 20f, 1f) < 0.5f ? 0.9f : 0.2f) : 0.35f;
            laser.startColor = laser.endColor = new Color(1f, 0.1f, 0.15f, a);
            yield return null;
        }
        laser.enabled = false;
        if (!dead)
        {
            Vector2 dir = ((Vector2)laser.GetPosition(1) - (Vector2)transform.position).normalized;
            Shoot(dir, 10f, new Color(1f, 0.4f, 0.4f), 0.8f);
        }
        busy = false;
    }

    IEnumerator BossAttack()
    {
        busy = true;
        Color red = new Color(1f, 0.3f, 0.3f);
        int tier = LevelManagement.BossTier - 1; // each later Mothership fires more, and faster
        switch (pattern++ % 4)
        {
            case 0: // ring
                int ring = Mathf.Min(14 + 3 * tier, 26);
                for (int i = 0; i < ring; i++)
                    Shoot(Quaternion.Euler(0, 0, i * 360f / ring + spin) * Vector2.up, 2.5f + 0.25f * tier, red);
                break;
            case 1: // aimed spreads
                for (int k = 0; k < Mathf.Min(3 + tier, 5) && !dead; k++)
                {
                    Fan(AimDirection(), tier >= 2 ? 5 : 3, tier >= 2 ? 50f : 30f, 4f + 0.3f * tier, new Color(1f, 0.6f, 0.2f));
                    yield return new WaitForSeconds(0.35f);
                }
                break;
            case 2: // spiral
                int arms = tier >= 1 ? 2 : 1; // a second spiral arm from the second Mothership on
                for (int i = 0; i < Mathf.Min(18 + 4 * tier, 32) && !dead; i++)
                {
                    for (int a = 0; a < arms; a++)
                        Shoot(Quaternion.Euler(0, 0, i * 37f + a * 180f) * Vector2.up, 2.9f + 0.2f * tier, new Color(1f, 0.4f, 0.9f));
                    yield return new WaitForSeconds(0.07f);
                }
                break;
            case 3: // calls for backup
                LevelManagement.SummonEscort(transform.position);
                break;
        }
        busy = false;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (dead || !collision.collider.CompareTag("Player")) return;
        switch (Type.kind)
        {
            case EnemyKind.Rusher:
                PlayerStats.TakeHit();
                Die(false);
                break;
            case EnemyKind.Tank:
            case EnemyKind.Boss:
                PlayerStats.TakeHit();
                break;
        }
    }

    LineRenderer MakeLaser()
    {
        var line = new GameObject("Laser").AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.widthMultiplier = 0.05f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.sortingOrder = 4;
        line.enabled = false;
        return line;
    }
}
