using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    // Live player bullets. They spawn at the same barrel, so without this the three
    // bullets of a triple shot collide with each other on the first frame and vanish.
    static readonly List<Collider2D> live = new List<Collider2D>();

    public GameObject hitEffect;
    public float damage = 10f;
    public bool crit;
    Collider2D own;

    void Awake()
    {
        own = GetComponent<Collider2D>();
        if (!own) return;
        live.RemoveAll(c => c == null);
        foreach (var other in live) Physics2D.IgnoreCollision(own, other);
        live.Add(own);
    }

    void OnDestroy() => live.Remove(own);

    void Start()
    {
        Destroy(gameObject, 3f);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.GetComponent<Bullet>()) return;
        var enemy = collision.collider.GetComponent<Enemy>();
        if (enemy)
        {
            enemy.TakeHit(damage, crit);
        }
        GameObject effect = Instantiate(hitEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
        Destroy(effect, 1f);
    }
}
