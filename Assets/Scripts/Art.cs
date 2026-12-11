using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared sprites: simple shapes drawn in code, plus art loaded from Resources/Sprites.</summary>
public static class Art
{
    static Sprite disc, ring, glow, roundedRect, white;
    static readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();

    public static Sprite Disc => disc ? disc : disc = Circle(0f, 0f);
    public static Sprite Ring => ring ? ring : ring = Circle(0.86f, 0f);
    public static Sprite Glow => glow ? glow : glow = Circle(0f, 1f);
    public static Sprite White => white ? white : white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
    public static Sprite RoundedRect => roundedRect ? roundedRect : roundedRect = MakeRoundedRect();

    /// <summary>Sprite from Assets/Resources/Sprites, e.g. "Enemies/enemy_tank".</summary>
    public static Sprite Load(string path)
    {
        if (!loaded.TryGetValue(path, out var sprite))
            loaded[path] = sprite = Resources.Load<Sprite>("Sprites/" + path);
        return sprite;
    }

    /// <summary>White disc, ring (innerRadius 0-1) or soft glow (softness 1), 256 px wide.</summary>
    static Sprite Circle(float innerRadius, float softness)
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        float outer = size / 2f - 1f, inner = outer * innerRadius;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
            float a = softness > 0f ? Mathf.Pow(Mathf.Clamp01(1f - d / outer), 2f) : Mathf.Clamp01(outer - d);
            if (innerRadius > 0f) a = Mathf.Min(a, Mathf.Clamp01(d - inner));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>White rounded rectangle with a 9-slice border, for UI panels and buttons.</summary>
    static Sprite MakeRoundedRect()
    {
        const int size = 64, radius = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
            float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
            float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - d) * 255));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100,
            0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
