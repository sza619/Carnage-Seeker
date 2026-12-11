using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Small helpers for building UI from code in the game's style.</summary>
public static class UIKit
{
    public static readonly Color Orange = new Color(1f, 0.6745f, 0f);
    public static readonly Color Accent = new Color(0.1f, 1f, 0.8f);
    public static readonly Color PanelColor = new Color(0.07f, 0.03f, 0.13f, 0.92f);
    public static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.1f);

    /// <summary>Screen-space canvas scaled to a reference height, landscape.</summary>
    public static Canvas NewCanvas(string name, int sortingOrder, float referenceHeight = 600f)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(referenceHeight * 20f / 9f, referenceHeight);
        scaler.matchWidthOrHeight = 1f;
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(this RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool touchable = false)
    {
        var image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = touchable;
        if (sprite == Art.RoundedRect) image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }

    public static Image Panel(string name, Transform parent, Vector2 size, Color? color = null)
    {
        var panel = Image(name, parent, Art.RoundedRect, color ?? PanelColor, true);
        panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return panel;
    }

    /// <summary>Full-screen dark overlay that also blocks touches to what is behind it.</summary>
    public static Image Dim(Transform parent, float alpha = 0.7f)
    {
        var dim = Image("Dim", parent, null, new Color(0f, 0f, 0f, alpha), true);
        dim.rectTransform.Stretch();
        return dim;
    }

    public static TMP_Text Text(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true)
    {
        var tmp = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button Button(string name, Transform parent, string label, Vector2 pos, Vector2 size,
        UnityAction onClick, Color? textColor = null, float fontSize = 26)
    {
        var bg = Image(name, parent, Art.RoundedRect, ButtonColor, true);
        bg.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, size);
        var button = bg.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() => SFX.Play(SFX.Click, 0.5f));
        button.onClick.AddListener(onClick);
        Text("Label", bg.transform, label, fontSize, textColor ?? Orange).rectTransform.Stretch();
        return button;
    }

    /// <summary>Labelled 0-1 slider row.</summary>
    public static Slider Slider(Transform parent, string label, float y, float value, Action<float> changed,
        float min = 0f, float max = 1f)
    {
        var row = Rect(label + "Row", parent).Place(new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(480, 40));
        Text("Label", row, label, 22, Orange, TextAlignmentOptions.Left).rectTransform
            .Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(170, 40));

        var area = Rect("Slider", row).Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(290, 40));
        var track = Image("Track", area, Art.RoundedRect, new Color(1f, 1f, 1f, 0.15f), true);
        track.rectTransform.anchorMin = new Vector2(0f, 0.35f);
        track.rectTransform.anchorMax = new Vector2(1f, 0.65f);
        track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;

        var fillArea = Rect("FillArea", area);
        fillArea.anchorMin = new Vector2(0f, 0.35f);
        fillArea.anchorMax = new Vector2(1f, 0.65f);
        fillArea.offsetMin = new Vector2(0, 0);
        fillArea.offsetMax = new Vector2(-14, 0);
        var fill = Image("Fill", fillArea, Art.RoundedRect, Orange);
        fill.rectTransform.Stretch();
        fill.rectTransform.offsetMax = new Vector2(14, 0);

        var handleArea = Rect("HandleArea", area).Stretch();
        handleArea.offsetMin = new Vector2(14, 0);
        handleArea.offsetMax = new Vector2(-14, 0);
        var handle = Image("Handle", handleArea, Art.Disc, Color.white, true);
        handle.rectTransform.sizeDelta = new Vector2(30, 0);
        handle.rectTransform.anchorMin = new Vector2(0f, 0f);
        handle.rectTransform.anchorMax = new Vector2(0f, 1f);

        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = min;
        slider.maxValue = max;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v => changed(v));
        return slider;
    }

    /// <summary>Row of options where one is selected, e.g. Easy / Normal / Hard.</summary>
    public static void Choice(Transform parent, string label, float y, string[] options, int selected, Action<int> chosen)
    {
        var row = Rect(label + "Row", parent).Place(new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(480, 40));
        Text("Label", row, label, 22, Orange, TextAlignmentOptions.Left).rectTransform
            .Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(170, 40));
        var buttons = new Image[options.Length];
        float width = 290f / options.Length;
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            var b = Button(options[i], row, options[i], Vector2.zero, new Vector2(width - 6, 36), () =>
            {
                for (int k = 0; k < buttons.Length; k++) Highlight(buttons[k], k == index);
                chosen(index);
            }, Color.white, 19);
            b.GetComponent<RectTransform>().Place(new Vector2(1f, 0.5f), new Vector2(-(options.Length - 1 - i) * width, 0), new Vector2(width - 6, 36));
            buttons[i] = b.GetComponent<Image>();
            Highlight(buttons[i], i == selected);
        }
    }

    static void Highlight(Image button, bool on)
    {
        button.color = on ? new Color(Orange.r, Orange.g, Orange.b, 0.55f) : ButtonColor;
    }

    /// <summary>On/off row; returns a setter so the caller can refresh it.</summary>
    public static void Toggle(Transform parent, string label, float y, bool value, Action<bool> changed)
    {
        Choice(parent, label, y, new[] { "OFF", "ON" }, value ? 1 : 0, i => changed(i == 1));
    }
}
