using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed;
    private Vector2 target;

    void Start()
    {
        target = GameObject.FindGameObjectWithTag("Player").transform.position;
    }

    void Update()
    {
        transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
        if ((Vector2)transform.position == target)
        {
            Destroy(gameObject);
        }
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
