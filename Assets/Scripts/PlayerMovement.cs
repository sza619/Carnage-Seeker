using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public Rigidbody2D rb;

    Camera cam;
    Vector2 movement;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        cam = Camera.main;
    }

    void Update()
    {
        movement = GameInput.Move;
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = movement * moveSpeed;

        if (GameInput.TryGetAimPoint(rb.position, cam, out Vector2 aim))
        {
            Vector2 lookDir = aim - rb.position;
            rb.rotation = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
        }
    }

    void OnDisable()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
