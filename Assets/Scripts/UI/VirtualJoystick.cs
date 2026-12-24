using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSurvivor
{
    /// <summary>
    /// On-screen virtual thumbstick for mobile touchscreen movement in WebGL builds.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static VirtualJoystick Instance { get; private set; }

        public Vector2 InputVector { get; private set; }
        public bool IsDragging { get; private set; }

        public RectTransform Background;
        public RectTransform Handle;
        public float MaxRadius = 58f;

        private void Awake()
        {
            Instance = this;
        }

        public void Configure(RectTransform background, RectTransform handle)
        {
            Background = background;
            Handle = handle;
            ResetStick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsDragging = true;
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (Background == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                Vector2 clamped = localPoint / Mathf.Max(1f, MaxRadius);
                if (clamped.sqrMagnitude > 1f)
                {
                    clamped.Normalize();
                }

                InputVector = clamped;
                if (Handle != null)
                {
                    Handle.anchoredPosition = clamped * MaxRadius;
                }
            }
        }

        private void ResetStick()
        {
            IsDragging = false;
            InputVector = Vector2.zero;
            if (Handle != null)
            {
                Handle.anchoredPosition = Vector2.zero;
            }
        }
    }
}
