using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    const float FollowSpeed = 12f;

    public Transform followTransform;
    public BoxCollider2D mapBounds;

    static float shake;
    static Vector2 kick;

    private Camera mainCam;
    private Vector3 basePos;

    /// <summary>Random shake; strength is in world units.</summary>
    public static void Shake(float strength) => shake = Mathf.Max(shake, strength);

    /// <summary>Small push in one direction, e.g. recoil.</summary>
    public static void Kick(Vector2 offset) => kick += offset;

    private void Start()
    {
        mainCam = GetComponent<Camera>();
        basePos = transform.position;
        shake = 0f;
        kick = Vector2.zero;
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        Bounds map = mapBounds.bounds;
        float halfHeight = mainCam.orthographicSize;
        float halfWidth = halfHeight * mainCam.aspect;
        Vector3 ClampToMap(Vector3 p) => new Vector3(
            ClampAxis(p.x, map.min.x + halfWidth, map.max.x - halfWidth),
            ClampAxis(p.y, map.min.y + halfHeight, map.max.y - halfHeight),
            basePos.z);

        float dt = Time.unscaledDeltaTime;
        basePos = Vector3.Lerp(basePos, ClampToMap(followTransform.position), 1f - Mathf.Exp(-FollowSpeed * dt));
        transform.position = ClampToMap(basePos + (Vector3)(Random.insideUnitCircle * shake + kick));
        shake = Mathf.MoveTowards(shake, 0f, dt * 0.6f);
        kick = Vector2.Lerp(kick, Vector2.zero, 1f - Mathf.Exp(-20f * dt));
    }

    // Centres the view when the screen is wider than the map
    static float ClampAxis(float value, float min, float max) =>
        min > max ? (min + max) / 2f : Mathf.Clamp(value, min, max);
}
