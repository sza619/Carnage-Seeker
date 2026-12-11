using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On-screen phone controls: one stick moves, the other aims and fires, plus overdrive,
/// reload and pause buttons. Size and left/right layout come from the options menu.
/// </summary>
public class TouchControls : MonoBehaviour
{
    static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

    Canvas canvas;
    Image powerFill, reloadFill;
    TMP_Text ammoText, powerText;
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
        bool visible = !PauseMenus.GameIsPaused && !HPRemaining.IsDying && !UpgradeScreen.IsOpen;
        if (canvas.gameObject.activeSelf != visible)
        {
            canvas.gameObject.SetActive(visible);
            if (!visible) GameInput.Clear();
        }
        if (!visible) return;

        ammoText.text = shooting.IsReloading ? "..." : shooting.AmmoLeft + "/" + shooting.ClipSize;
        reloadFill.fillAmount = shooting.IsReloading ? shooting.ReloadProgress : (float)shooting.AmmoLeft / shooting.ClipSize;
        powerFill.fillAmount = shooting.PowerProgress;
        bool ready = shooting.CanPowerUp || shooting.IsPoweredUp;
        powerGroup.alpha = ready ? 1f : 0.5f;
        powerText.text = shooting.CanPowerUp ? "GO!" : "POWER";
        float pulse = shooting.CanPowerUp ? 1f + 0.08f * Mathf.Sin(Time.time * 8f) : 1f;
        powerGroup.transform.localScale = Vector3.one * pulse;
    }

    void Build()
    {
        canvas = UIKit.NewCanvas("TouchControls", -1); // under the HUD and the pause menu
        float s = GameSettings.StickSize;
        bool left = GameSettings.LeftHanded;
        // Side the aim stick and buttons sit on: right normally, left for left-handed players
        float side = left ? 0f : 1f;
        float sign = left ? 1f : -1f;

        BuildStick("Move", new Vector2(1f - side, 0f), s, v => GameInput.MoveStick = v);
        BuildStick("Aim", new Vector2(side, 0f), s, v => GameInput.AimStick = v);

        var power = BuildButton("Power", new Vector2(side, 0f), new Vector2(sign * 75, 150 + 190 * s), 104,
            "POWER", 20, UIKit.Orange, GameInput.PressPower, out powerFill);
        powerText = power.GetComponentInChildren<TMP_Text>();
        powerGroup = power.gameObject.AddComponent<CanvasGroup>();
        var reload = BuildButton("Reload", new Vector2(side, 0f), new Vector2(sign * 195, 150 + 190 * s), 92,
            "", 24, UIKit.Accent, GameInput.PressReload, out reloadFill);
        ammoText = reload.GetComponentInChildren<TMP_Text>();
        var pause = BuildButton("Pause", new Vector2(1f, 1f), new Vector2(-50, -48), 72, "", 30, Color.white,
            FindAnyObjectByType<PauseMenus>().Pause, out _);
        PauseBar(pause, -8);
        PauseBar(pause, 8);
    }

    void BuildStick(string label, Vector2 corner, float scale, System.Action<Vector2> changed)
    {
        // Invisible touch zone covering most of that half of the screen
        var area = UIKit.Image(label + "Area", canvas.transform, null, Color.clear, true);
        bool onLeft = corner.x == 0f;
        area.rectTransform.anchorMin = new Vector2(onLeft ? 0f : 0.5f, 0f);
        area.rectTransform.anchorMax = new Vector2(onLeft ? 0.45f : 1f, 0.85f);
        area.rectTransform.offsetMin = area.rectTransform.offsetMax = Vector2.zero;

        float size = 190f * scale;
        var back = UIKit.Image("Base", area.transform, Art.Disc, new Color(0f, 0f, 0f, 0.25f));
        back.rectTransform.anchorMin = back.rectTransform.anchorMax = corner;
        back.rectTransform.anchoredPosition = new Vector2(onLeft ? 170 : -170, 150);
        back.rectTransform.sizeDelta = new Vector2(size, size);
        var a = UIKit.Accent;
        Place(UIKit.Image("Rim", back.transform, Art.Ring, new Color(a.r, a.g, a.b, 0.55f)), Centre, Vector2.zero, size);
        var knob = UIKit.Image("Knob", back.transform, Art.Disc, new Color(a.r, a.g, a.b, 0.7f));
        Place(knob, Centre, Vector2.zero, 84 * scale);

        var stick = area.gameObject.AddComponent<VirtualStick>();
        stick.ring = back.rectTransform;
        stick.knob = knob.rectTransform;
        stick.radius = 80f * scale;
        stick.onChanged = changed;
    }

    RectTransform BuildButton(string label, Vector2 anchor, Vector2 pos, float size, string text, float fontSize, Color color, UnityEngine.Events.UnityAction onPress, out Image fill)
    {
        var back = UIKit.Image(label + "Button", canvas.transform, Art.Disc, new Color(0f, 0f, 0f, 0.45f), true);
        Place(back, anchor, pos, size);
        back.gameObject.AddComponent<PressButton>().onPress = onPress;

        fill = UIKit.Image("Fill", back.transform, Art.Ring, color);
        Place(fill, Centre, Vector2.zero, size);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;

        var tmp = UIKit.Text("Label", back.transform, text, fontSize, Color.white);
        tmp.rectTransform.sizeDelta = new Vector2(size, size);
        return back.rectTransform;
    }

    static void PauseBar(RectTransform parent, float x)
    {
        var bar = UIKit.Image("Bar", parent, null, Color.white);
        bar.rectTransform.anchoredPosition = new Vector2(x, 0);
        bar.rectTransform.sizeDelta = new Vector2(7, 26);
    }

    static void Place(Image image, Vector2 anchor, Vector2 pos, float size)
    {
        var rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
    }
}
