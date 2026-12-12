using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>Minimal button that reacts the moment it is touched, not on release.</summary>
public class PressButton : MonoBehaviour, IPointerDownHandler
{
    public UnityAction onPress;

    public void OnPointerDown(PointerEventData e) => onPress?.Invoke();
}
