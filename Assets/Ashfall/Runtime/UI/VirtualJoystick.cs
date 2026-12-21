using UnityEngine;
using UnityEngine.EventSystems;

namespace AshfallSurvivors
{
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        public float Radius = 75f;
        public Vector2 Input { get; private set; }
        RectTransform root;
        int activePointerId;
        bool pointerCaptured;

        void Awake() { root = transform as RectTransform; }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerCaptured) return;
            pointerCaptured = true;
            activePointerId = eventData.pointerId;
            OnDrag(eventData);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (!pointerCaptured || eventData.pointerId != activePointerId) return;
            if (root == null) root = transform as RectTransform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                Vector2 offset = Vector2.ClampMagnitude(local, Radius);
                Input = offset / Radius;
                if (Knob != null) Knob.anchoredPosition = offset;
            }
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointerCaptured || eventData.pointerId != activePointerId) return;
            ReleasePointer();
        }

        void OnDisable() => ReleasePointer();

        void ReleasePointer()
        {
            pointerCaptured = false;
            Input = Vector2.zero;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
        }
    }
}
