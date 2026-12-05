using ShakaLaka.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// Gives a button an invisible finger target at least 48 dp across without changing how it
    /// looks. Layout anchors decide a button's visible size, and on a short screen some of them
    /// come out under a child's finger size. The pad is a transparent child that is enlarged at
    /// runtime; a tap on it bubbles to the parent button, so nothing else has to change.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchTargetPad : MonoBehaviour
    {
        private RectTransform _target;
        private RectTransform _pad;
        private float _minimum;

        public void Configure(RectTransform target, float minimumReferenceUnits)
        {
            _target = target;
            _minimum = minimumReferenceUnits;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            if (_pad == null)
            {
                _pad = ResolvePad();
            }

            if (_pad == null)
            {
                return;
            }

            Vector2 current = _target.rect.size;
            Vector2 size = new Vector2(
                Mathf.Max(current.x, _minimum),
                Mathf.Max(current.y, _minimum));

            if ((_pad.sizeDelta - size).sqrMagnitude > 0.01f)
            {
                _pad.sizeDelta = size;
            }
        }

        private RectTransform ResolvePad()
        {
            Transform existing = transform.Find("TouchPad");
            if (existing != null)
            {
                return existing as RectTransform;
            }

            var go = new GameObject("TouchPad", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = true;

            return rect;
        }
    }
}
