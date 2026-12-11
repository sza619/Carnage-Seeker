using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    const int MaxEnemies = 10;
    const float MinPlayerDistance = 5f;

    [SerializeField]
    private GameObject shooterPrefab;
    [SerializeField]
    private float shooterInterval = 5f;

    Bounds map;
    Transform player;

    IEnumerator Start()
    {
        map = FindAnyObjectByType<LevelManagement>().GetComponent<Collider2D>().bounds;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        while (true)
        {
            // Every kill speeds spawning up a little, down to 35% of the starting interval
            float ramp = Mathf.Max(0.35f, Mathf.Pow(0.96f, ScoreCounter.instance.score));
            yield return new WaitForSeconds(shooterInterval * ramp);
            if (!HPRemaining.IsDying && Enemy.Alive.Count < MaxEnemies)
                Instantiate(shooterPrefab, PickSpawnPoint(), Quaternion.identity);
        }
    }

    // Somewhere on the map, away from the player and not inside a rock
    Vector2 PickSpawnPoint()
    {
        Vector2 best = transform.position;
        for (int i = 0; i < 20; i++)
        {
            var p = new Vector2(
                Random.Range(map.min.x + 2f, map.max.x - 2f),
                Random.Range(map.min.y + 2f, map.max.y - 2f));
            if (Vector2.Distance(p, player.position) < MinPlayerDistance) continue;
            best = p;
            var hit = Physics2D.OverlapCircle(p, 0.5f);
            if (hit == null || hit.isTrigger) break;
        }
        return best;
    }
}
