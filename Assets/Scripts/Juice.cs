using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Game feel: explosions, flashes, floating numbers and the brief freeze on kills.</summary>
public class Juice : MonoBehaviour
{
    const int FxOrder = 20;

    static Juice instance;
    static float freezeUntil;

    static Juice Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("Juice").AddComponent<Juice>();
            return instance;
        }
    }

    /// <summary>Freezes the action for a moment so hits land with weight.</summary>
    public static void HitStop(float seconds)
    {
        if (Time.timeScale == 0f) return; // paused or menu open
        freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + seconds);
        Instance.StartCoroutine(Instance.Freeze());
    }

    IEnumerator Freeze()
    {
        Time.timeScale = 0.02f;
        while (Time.unscaledTime < freezeUntil) yield return null;
        if (Time.timeScale > 0f && !PauseMenus.GameIsPaused && !UpgradeScreen.IsOpen) Time.timeScale = 1f;
    }

    public static void Explosion(Vector2 pos, Color color, float size)
    {
        Spawn(Art.Glow, pos, Color.Lerp(color, Color.white, 0.6f), size * 2.6f, size * 0.5f, 0.18f);
        Spawn(Art.Ring, pos, color, size * 0.4f, size * 2.4f, 0.35f);
        int sparks = Mathf.RoundToInt(10 + size * 6);
        for (int i = 0; i < sparks; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            var c = Color.Lerp(color, i % 3 == 0 ? Color.white : new Color(1f, 0.6f, 0.1f), Random.value * 0.6f);
            var fx = Spawn(Art.Disc, pos, c, Random.Range(0.06f, 0.16f) * Mathf.Sqrt(size), 0f, Random.Range(0.3f, 0.6f));
            fx.velocity = dir * Random.Range(2f, 6f) * Mathf.Sqrt(size);
        }
    }

    public static void Flash(Vector2 pos, Color color, float size, float life = 0.07f) =>
        Spawn(Art.Glow, pos, color, size, size * 0.6f, life);

    public static void Ring(Vector2 pos, Color color, float from, float to, float life) =>
        Spawn(Art.Ring, pos, color, from, to, life);

    public static void Number(Vector2 pos, string text, Color color, float size = 3.2f)
    {
        var go = new GameObject("Number");
        go.transform.position = pos + new Vector2(Random.Range(-0.15f, 0.15f), 0.25f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);
        tmp.sortingOrder = FxOrder + 10;
        tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);
        var anim = go.AddComponent<FxAnim>();
        anim.text = tmp;
        anim.velocity = new Vector2(0f, 1.4f);
        anim.drag = 2.5f;
        anim.life = 0.7f;
        anim.startScale = anim.endScale = 1f;
        anim.punch = true;
    }

    static FxAnim Spawn(Sprite sprite, Vector2 pos, Color color, float from, float to, float life)
    {
        var go = new GameObject("Fx");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = FxOrder;
        var anim = go.AddComponent<FxAnim>();
        anim.sprite = sr;
        anim.startScale = from;
        anim.endScale = to;
        anim.life = life;
        anim.drag = 4f;
        return anim;
    }
}

/// <summary>Moves, scales and fades a throwaway effect, then removes it.</summary>
public class FxAnim : MonoBehaviour
{
    public SpriteRenderer sprite;
    public TMP_Text text;
    public Vector2 velocity;
    public float drag, life, startScale, endScale;
    public bool punch;

    float age;
    Color baseColor;

    void Start()
    {
        baseColor = sprite ? sprite.color : text.color;
        Apply(0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity *= Mathf.Exp(-drag * Time.deltaTime);
        Apply(t);
    }

    void Apply(float t)
    {
        float scale = Mathf.Lerp(startScale, endScale, 1f - (1f - t) * (1f - t));
        if (punch) scale *= 1f + 0.6f * Mathf.Clamp01(1f - t * 6f);
        transform.localScale = Vector3.one * scale;
        var c = baseColor;
        c.a *= Mathf.Clamp01((1f - t) * 2.5f);
        if (sprite) sprite.color = c;
        else text.color = c;
    }
}
