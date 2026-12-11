using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Alive = new List<Enemy>();

    public float speed;
    public float stoppingDistance;
    public float goBackDistance;

    public float Hitpoints;
    public float MaxHitpoints = 3;
    public HealthBarEnemy healthBar;

    private float timedShots;
    public float startShot;
    public GameObject projectile;
    private Transform player;
    private SpriteRenderer sprite;

    void OnEnable() => Alive.Add(this);
    void OnDisable() => Alive.Remove(this);

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        sprite = GetComponent<SpriteRenderer>();
        timedShots = startShot;
        Hitpoints = MaxHitpoints;
        healthBar.SetHealth(Hitpoints, MaxHitpoints);
    }

    public void TakeHit(float damage)
    {
        if (Hitpoints <= 0) return; // two bullets in the same step must not score twice
        Hitpoints -= damage;
        healthBar.SetHealth(Hitpoints, MaxHitpoints);
        if (Hitpoints <= 0)
        {
            ScoreCounter.instance.AddPoint();
            CameraFollow.Shake(0.08f);
            SFX.PlaySound("enemyDeath");
            Destroy(gameObject);
            return;
        }
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        sprite.color = new Color(1f, 0.4f, 0.4f);
        yield return new WaitForSeconds(0.08f);
        sprite.color = Color.white;
    }

    void Update()
    {
        if (HPRemaining.IsDying) return;

        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > stoppingDistance)
            transform.position = Vector2.MoveTowards(transform.position, player.position, speed * Time.deltaTime);
        else if (distance < goBackDistance)
            transform.position = Vector2.MoveTowards(transform.position, player.position, -speed * Time.deltaTime);

        timedShots -= Time.deltaTime;
        if (timedShots <= 0)
        {
            Instantiate(projectile, transform.position, Quaternion.identity);
            timedShots = startShot;
        }
    }
}
