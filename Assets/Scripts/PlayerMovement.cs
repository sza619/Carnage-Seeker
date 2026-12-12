using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public Rigidbody2D rb;

    Camera cam;
    Vector2 movement;
    SpriteRenderer shield;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        cam = Camera.main;

        var sprite = GetComponent<SpriteRenderer>();
        sprite.sprite = GameSettings.SkinSprite(GameSettings.CurrentSkin, sprite.sprite);
        sprite.sortingOrder = Mathf.Max(sprite.sortingOrder, 2);
        shield = MakeShield();
    }

    void Update()
    {
        movement = GameInput.Move;

        // Shield bubble: brighter with more charges left, pulses gently
        int charges = PlayerStats.playerShield;
        shield.enabled = charges > 0;
        if (charges > 0)
        {
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 6f);
            shield.color = new Color(0.4f, 0.75f, 1f, (charges > 1 ? 0.75f : 0.4f) * pulse);
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = movement * PlayerStats.playerMoveSpeed;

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

    SpriteRenderer MakeShield()
    {
        var sr = new GameObject("Shield").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        // Ring sprite is 1 unit wide; undo the robot's own small scale to get ~1.3 units
        sr.transform.localScale = new Vector3(1.3f / transform.lossyScale.x, 1.3f / transform.lossyScale.y, 1f);
        sr.sprite = Art.Ring;
        sr.sortingOrder = 7;
        sr.enabled = false;
        return sr;
    }
}
