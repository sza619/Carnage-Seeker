using System.Collections.Generic;
using UnityEngine;

/// <summary>Enemy bullet: flies straight and hurts the player on contact.</summary>
public class Projectile : MonoBehaviour
{
    public static readonly List<Projectile> All = new List<Projectile>();

    public float speed;

    Vector2 direction;
    float dies;

    /// <summary>Fires a copy of the prefab. A glow underneath keeps it readable on any background.</summary>
    public static Projectile Fire(GameObject prefab, Vector2 from, Vector2 direction, float speed, Color tint, float size = 1f)
    {
        var p = Instantiate(prefab, from, Quaternion.identity).GetComponent<Projectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.transform.localScale *= size;
        p.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        var sr = p.GetComponent<SpriteRenderer>();
        sr.color = tint;
        sr.sortingOrder = 6;

        var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(p.transform, false);
        glow.transform.localScale = Vector3.one * 9f; // the prefab itself is scaled way down
        glow.sprite = Art.Glow;
        glow.color = new Color(1f, 0.95f, 0.6f, 0.9f);
        glow.sortingOrder = 5;
        return p;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        dies = Time.time + 8f;
        if (direction == Vector2.zero) // fired by something that predates Fire()
            direction = ((Vector2)GameObject.FindGameObjectWithTag("Player").transform.position - (Vector2)transform.position).normalized;
    }

    void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        if (Time.time > dies || !LevelManagement.InMap(transform.position, 1f))
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerStats.TakeHit();
            Destroy(gameObject);
        }
    }
}
