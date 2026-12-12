using UnityEngine;

/// <summary>Loot dropped by enemies. Bobs, blinks before it expires, and coins fly to the player.</summary>
public class Pickup : MonoBehaviour
{
    PickupKind kind;
    public PickupKind Kind => kind;
    float born, life;
    Vector2 home, velocity;
    SpriteRenderer sprite;
    Transform player;

    public static void Drop(PickupKind kind, Vector2 at, float life)
    {
        var go = new GameObject("Pickup " + kind);
        go.transform.position = at;
        var p = go.AddComponent<Pickup>();
        p.kind = kind;
        p.life = life;
        p.sprite = go.AddComponent<SpriteRenderer>();
        p.sprite.sprite = Art.Load(PowerUps.Sprite(kind));
        p.sprite.sortingOrder = 3;
        float size = kind == PickupKind.Coin ? 0.32f : 0.6f;
        go.transform.localScale = Vector3.one * (size / p.sprite.sprite.bounds.size.x);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = p.sprite.sprite.bounds.extents.x * (kind == PickupKind.Coin ? 1.6f : 1.1f);
        // Pop out from the explosion a little
        p.velocity = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.5f);
    }

    void Start()
    {
        born = Time.time;
        home = transform.position;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        if (kind != PickupKind.Coin)
            Juice.Ring(transform.position, Color.white, 0.2f, 1.2f, 0.4f);
    }

    void Update()
    {
        float age = Time.time - born;
        if (age > life)
        {
            Destroy(gameObject);
            return;
        }

        home += velocity * Time.deltaTime;
        velocity *= Mathf.Exp(-5f * Time.deltaTime);
        home = LevelManagement.ClampToMap(home, 1f);

        Vector2 toPlayer = (Vector2)player.position - home;
        float magnet = PlayerStats.playerMagnet * (kind == PickupKind.Coin ? 1f : 0.5f);
        if (toPlayer.magnitude < magnet && !HPRemaining.IsDying)
            home += toPlayer.normalized * Mathf.Min(toPlayer.magnitude, (10f - toPlayer.magnitude * 2f) * Time.deltaTime);

        transform.position = home + Vector2.up * Mathf.Sin(age * 4f) * 0.06f;
        // Blink for the last two seconds
        bool visible = age < life - 2f || Mathf.Repeat(age * 8f, 1f) < 0.6f;
        sprite.enabled = visible;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || HPRemaining.IsDying) return;
        PowerUps.Apply(kind, transform.position);
        Destroy(gameObject);
    }
}
