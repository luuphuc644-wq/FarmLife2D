using UnityEngine;
using UnityEngine.EventSystems;

public sealed class FarmVirtualJoystick : MonoBehaviour, IPointerDownHandler,
    IDragHandler, IPointerUpHandler
{
    private RectTransform _bounds;
    private RectTransform _knob;
    private float _radius;

    public Vector2 Value { get; private set; }

    public void Initialize(RectTransform bounds, RectTransform knob)
    {
        _bounds = bounds;
        _knob = knob;
        _radius = Mathf.Min(bounds.rect.width, bounds.rect.height) * 0.34f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _bounds, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            return;
        }

        Vector2 center = _bounds.rect.center;
        Value = Vector2.ClampMagnitude((local - center) / _radius, 1f);
        _knob.anchoredPosition = Value * _radius;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        _knob.anchoredPosition = Vector2.zero;
    }
}
