using UnityEngine;
using UnityEngine.UI;

public class HealthBarEnemy : MonoBehaviour
{
    public Slider slider;
    public Color Low;
    public Color High;
    public Vector3 Offset;

    Camera cam;

    void Awake() => cam = Camera.main;

    public void SetHealth(float health, float maxHealth)
    {
        slider.gameObject.SetActive(health < maxHealth);
        slider.maxValue = maxHealth; // before value, which gets clamped to it
        slider.value = health;
        slider.fillRect.GetComponentInChildren<Image>().color = Color.Lerp(Low, High, slider.normalizedValue);
    }

    void LateUpdate()
    {
        // The parent may rotate, so follow its position rather than its transform
        slider.transform.position = cam.WorldToScreenPoint(transform.parent.position + Offset);
    }
}
