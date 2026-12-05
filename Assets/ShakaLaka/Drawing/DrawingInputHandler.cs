using UnityEngine;
using UnityEngine.EventSystems;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// Turns UGUI pointer events (finger or mouse) on the drawing surface into canvas pixel
    /// coordinates. Using the event system rather than raw Input means the same code path works
    /// with touch, mouse, and multi-screen layouts without an Input System dependency.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrawingInputHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private DrawingCanvasController controller;
        [SerializeField] private RectTransform surface;

        public void Bind(DrawingCanvasController target, RectTransform drawSurface)
        {
            controller = target;
            surface = drawSurface;
        }

        private void Awake()
        {
            if (surface == null)
            {
                surface = transform as RectTransform;
            }

            if (controller == null)
            {
                controller = GetComponentInParent<DrawingCanvasController>();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (controller == null)
            {
                return;
            }

            Vector2 pixel;
            if (TryMapToCanvas(eventData, out pixel))
            {
                controller.BeginStroke(pixel);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (controller == null)
            {
                return;
            }

            Vector2 pixel;
            if (TryMapToCanvas(eventData, out pixel))
            {
                controller.ContinueStroke(pixel);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (controller != null)
            {
                controller.EndStroke();
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.CancelStroke();
            }
        }

        private bool TryMapToCanvas(PointerEventData eventData, out Vector2 canvasPixel)
        {
            canvasPixel = Vector2.zero;

            if (surface == null)
            {
                return false;
            }

            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    surface, eventData.position, eventData.pressEventCamera, out local))
            {
                return false;
            }

            Rect rect = surface.rect;
            if (rect.width <= 1f || rect.height <= 1f)
            {
                return false;
            }

            float u = (local.x - rect.xMin) / rect.width;
            float v = (local.y - rect.yMin) / rect.height;

            if (u < -0.02f || u > 1.02f || v < -0.02f || v > 1.02f)
            {
                return false;
            }

            canvasPixel = new Vector2(
                Mathf.Clamp01(u) * controller.CanvasWidth,
                Mathf.Clamp01(v) * controller.CanvasHeight);
            return true;
        }
    }
}
