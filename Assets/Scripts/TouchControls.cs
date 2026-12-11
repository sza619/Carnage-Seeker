using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the on-screen phone controls: left stick moves, right stick aims and fires,
/// plus power-up, reload and pause buttons.
/// </summary>
public class TouchControls : MonoBehaviour
{
    static readonly Color Accent = new Color(0.1f, 1f, 0.8f);
    static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

    Canvas canvas;
    Sprite disc, ring;
    Image powerFill, reloadFill;
    TMP_Text ammoText;
    CanvasGroup powerGroup;
    Shooting shooting;

    void Awake()
    {
        GameInput.Clear();
        // "-touch" on the command line shows the phone controls in a desktop build
        GameInput.TouchMode = Application.isMobilePlatform
            || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-touch") >= 0;
        if (!GameInput.TouchMode)
        {
            enabled = false;
            return;
        }
        shooting = FindAnyObjectByType<Shooting>();
        Build();
    }

    void OnDestroy() => GameInput.Clear();

    void Update()
    {
        bool visible = !PauseMenus.GameIsPaused && !HPRemaining.IsDying;
        if (canvas.gameObject.activeSelf != visible) canvas.gameObject.SetActive(visible);
        if (!visible) return;

        ammoText.text = shooting.IsReloading ? "..." : shooting.AmmoLeft + "/" + shooting.ClipSize;
        reloadFill.fillAmount = shooting.IsReloading ? shooting.ReloadProgress : (float)shooting.AmmoLeft / shooting.ClipSize;
        powerFill.fillAmount = shooting.PowerProgress;
        powerGroup.alpha = shooting.CanPowerUp || shooting.IsPoweredUp ? 1f : 0.45f;
    }

    void Build()
    {
        disc = CircleSprite(0f);
        ring = CircleSprite(0.86f);

        var root = new GameObject("TouchControls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // under the HUD and the pause menu
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1333, 600);
        scaler.matchWidthOrHeight = 1f;

        BuildStick("Move", new Vector2(0f, 0f), new Vector2(0.45f, 0.85f), new Vector2(0f, 0f), new Vector2(170, 150), v => GameInput.MoveStick = v);
        BuildStick("Aim", new Vector2(0.5f, 0f), new Vector2(1f, 0.85f), new Vector2(1f, 0f), new Vector2(-170, 150), v => GameInput.AimStick = v);

        var power = BuildButton("Power", new Vector2(1f, 0f), new Vector2(-75, 340), 104, "POWER", 20, new Color(1f, 0.67f, 0f), GameInput.PressPower, out powerFill);
        powerGroup = power.gameObject.AddComponent<CanvasGroup>();
        var reload = BuildButton("Reload", new Vector2(1f, 0f), new Vector2(-195, 340), 92, "", 24, Accent, GameInput.PressReload, out reloadFill);
        ammoText = reload.GetComponentInChildren<TMP_Text>();
        var pause = BuildButton("Pause", new Vector2(1f, 1f), new Vector2(-50, -48), 72, "", 30, Color.white, FindAnyObjectByType<PauseMenus>().Pause, out _);
        PauseBar(pause, -8);
        PauseBar(pause, 8);
    }

    void BuildStick(string label, Vector2 areaMin, Vector2 areaMax, Vector2 anchor, Vector2 pos, System.Action<Vector2> changed)
    {
        // Invisible touch zone covering most of that half of the screen
        var area = NewImage(label + "Area", canvas.transform, null, Color.clear, true);
        area.rectTransform.anchorMin = areaMin;
        area.rectTransform.anchorMax = areaMax;
        area.rectTransform.offsetMin = area.rectTransform.offsetMax = Vector2.zero;

        var back = NewImage("Base", area.transform, disc, new Color(0f, 0f, 0f, 0.25f));
        Place(back, anchor, pos, 190);
        Place(NewImage("Rim", back.transform, ring, new Color(Accent.r, Accent.g, Accent.b, 0.55f)), Centre, Vector2.zero, 190);
        var knob = NewImage("Knob", back.transform, disc, new Color(Accent.r, Accent.g, Accent.b, 0.7f));
        Place(knob, Centre, Vector2.zero, 84);

        var stick = area.gameObject.AddComponent<VirtualStick>();
        stick.ring = back.rectTransform;
        stick.knob = knob.rectTransform;
        stick.onChanged = changed;
    }

    RectTransform BuildButton(string label, Vector2 anchor, Vector2 pos, float size, string text, float fontSize, Color color, UnityEngine.Events.UnityAction onPress, out Image fill)
    {
        var back = NewImage(label + "Button", canvas.transform, disc, new Color(0f, 0f, 0f, 0.45f), true);
        Place(back, anchor, pos, size);
        back.gameObject.AddComponent<PressButton>().onPress = onPress;

        fill = NewImage("Fill", back.transform, ring, color);
        Place(fill, Centre, Vector2.zero, size);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;

        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(back.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.rectTransform.sizeDelta = new Vector2(size, size);
        return back.rectTransform;
    }

    static void PauseBar(RectTransform parent, float x)
    {
        var bar = NewImage("Bar", parent, null, Color.white);
        bar.rectTransform.anchoredPosition = new Vector2(x, 0);
        bar.rectTransform.sizeDelta = new Vector2(7, 26);
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool touchable = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = touchable;
        return image;
    }

    static void Place(Image image, Vector2 anchor, Vector2 pos, float size)
    {
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
    }

    /// <summary>Anti-aliased white disc, or a ring when innerRadius (0-1) is above zero.</summary>
    static Sprite CircleSprite(float innerRadius)
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        float outer = size / 2f - 1f, inner = outer * innerRadius;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude;
            float a = Mathf.Clamp01(outer - d);
            if (innerRadius > 0f) a = Mathf.Min(a, Mathf.Clamp01(d - inner));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), Centre);
    }
}
