using UnityEngine;
using UnityEngine.UI;

/// <summary>Volume slider in the options menu.</summary>
public class SoundManager : MonoBehaviour
{
    [SerializeField] Slider volumeSlider;

    void Start()
    {
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
    }

    public void ChangeVolume()
    {
        GameSettings.Volume = volumeSlider.value;
    }
}
