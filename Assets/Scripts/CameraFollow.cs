using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    const float FollowSpeed = 12f;

    public Transform followTransform;
    public BoxCollider2D mapBounds;

    static float shake;

    private Camera mainCam;
    private Vector3 basePos;

    /// <summary>Kicks the camera; strength is in world units.</summary>
    public static void Shake(float strength) => shake = Mathf.Max(shake, strength);

    private void Start()
    {
        mainCam = GetComponent<Camera>();
        basePos = transform.position;
        shake = 0f;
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

        basePos = Vector3.Lerp(basePos, ClampToMap(followTransform.position), 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime));
        transform.position = ClampToMap(basePos + (Vector3)(Random.insideUnitCircle * shake));
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.6f);
    }

    // Centres the view when the screen is wider than the map
    static float ClampAxis(float value, float min, float max) =>
        min > max ? (min + max) / 2f : Mathf.Clamp(value, min, max);
}
