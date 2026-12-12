using UnityEngine;
using UnityEngine.UI;

/// <summary>Hooks a UI toggle up to the saved music or sound-effects setting.</summary>
[RequireComponent(typeof(Toggle))]
public class AudioToggle : MonoBehaviour
{
    public enum Kind { Music, Sfx }
    public Kind kind;

    void Start()
    {
        var toggle = GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(kind == Kind.Music ? GameSettings.MusicOn : GameSettings.SfxOn);
        toggle.onValueChanged.AddListener(on =>
        {
            if (kind == Kind.Music) GameSettings.MusicOn = on;
            else GameSettings.SfxOn = on;
        });
    }
}
