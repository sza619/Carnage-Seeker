using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Floating thumbstick: appears wherever the thumb lands inside its touch zone.</summary>
public class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    public RectTransform ring;
    public RectTransform knob;
    public float radius = 80f;
    public Action<Vector2> onChanged;

    RectTransform area;
    Vector3 restPosition;
    int pointer = int.MinValue;

    void Awake() => area = (RectTransform)transform;
    void OnDisable() => Release();

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (pointer != int.MinValue) return; // already held by another finger
        pointer = e.pointerId;
        restPosition = ring.localPosition;
        ring.localPosition = LocalPoint(e);
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != pointer) return;
        Vector2 offset = LocalPoint(e) - (Vector2)ring.localPosition;
        // Drag the ring along when the thumb slides past the edge, so reversing is instant
        if (offset.magnitude > radius)
            ring.localPosition += (Vector3)(offset - offset.normalized * radius);
        offset = Vector2.ClampMagnitude(offset, radius);
        knob.anchoredPosition = offset;
        onChanged?.Invoke(offset / radius);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == pointer) Release();
    }

    void Release()
    {
        if (pointer == int.MinValue) return;
        pointer = int.MinValue;
        ring.localPosition = restPosition;
        knob.anchoredPosition = Vector2.zero;
        onChanged?.Invoke(Vector2.zero);
    }

    Vector2 LocalPoint(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var p);
        return p;
    }
}
