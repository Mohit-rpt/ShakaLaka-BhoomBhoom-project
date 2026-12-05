using System;
using ShakaLaka.AR;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// The Phase 5 placement overlay, extended in Phase 6: the camera feed fills the screen, with
    /// a short instruction and two ways out. The root panel is transparent and non-raycastable so
    /// a tap on the floor reaches the placement controller; only the buttons take touches.
    /// After placement the instruction becomes the drag/pinch/twist hint and a reset button
    /// appears.
    /// </summary>
    public sealed class ArPlacementScreen : IDisposable
    {
        private readonly Text _status;
        private readonly Button _reset;
        private bool _manipulationShown;

        public ArPlacementScreen(RectTransform parent, Action onBack, Action onHome, Action onReset)
        {
            RectTransform root = AppUi.CreatePanel(parent, "ArPlacementScreen", new Color(0f, 0f, 0f, 0f));
            Root = root.gameObject;

            // Let world taps through; the reticle and the AR camera live behind this layer.
            Image background = root.GetComponent<Image>();
            if (background != null)
            {
                background.raycastTarget = false;
            }

            RectTransform banner = AppUi.CreatePanel(root, "Banner", new Color(0.05f, 0.06f, 0.09f, 0.72f));
            AppUi.Place(banner, new Vector2(0f, 0.86f), new Vector2(1f, 1f));
            Image bannerImage = banner.GetComponent<Image>();
            if (bannerImage != null)
            {
                bannerImage.raycastTarget = false;
            }

            Text title = AppUi.CreateLabel(
                banner,
                "Put it in your room",
                44,
                AppUi.TextColor,
                TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.9f));

            _status = AppUi.CreateLabel(root, string.Empty, 34, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(_status.rectTransform, new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.81f));
            AddOutline(_status);

            // Only meaningful once something is standing on the floor, so it starts hidden.
            _reset = AppUi.CreateButton(
                root,
                ArManipulationHints.ResetLabel,
                AppUi.Accent,
                AppUi.TextColor,
                34,
                onReset);
            AppUi.Place(_reset.GetComponent<RectTransform>(), new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.23f));
            _reset.gameObject.SetActive(false);

            Button back = AppUi.CreateButton(root, "Take it back", AppUi.Surface, AppUi.TextColor, 34, onBack);
            AppUi.Place(back.GetComponent<RectTransform>(), new Vector2(0.06f, 0.05f), new Vector2(0.48f, 0.13f));

            Button home = AppUi.CreateButton(root, "Home", AppUi.Surface, AppUi.TextColor, 34, onHome);
            AppUi.Place(home.GetComponent<RectTransform>(), new Vector2(0.52f, 0.05f), new Vector2(0.94f, 0.13f));
        }

        public GameObject Root { get; private set; }

        /// <summary>Shows the instruction for the current AR status.</summary>
        public void SetStatus(ArStatus status)
        {
            if (_status == null)
            {
                return;
            }

            // Once the creature is placed the hint matters more than ARCore's own wording, but a
            // lost session or an unsupported phone must still be able to interrupt it.
            if (_manipulationShown &&
                (status == ArStatus.Searching ||
                 status == ArStatus.ReadyToPlace ||
                 status == ArStatus.Placed))
            {
                return;
            }

            _status.text = ArStatusText.For(status);
        }

        /// <summary>Switches to the drag/pinch/twist hint and reveals "Put it back".</summary>
        public void ShowManipulation()
        {
            _manipulationShown = true;

            if (_status != null)
            {
                _status.text = ArManipulationHints.Placed;
            }

            if (_reset != null)
            {
                _reset.gameObject.SetActive(true);
            }
        }

        public void Dispose()
        {
        }

        private static void AddOutline(Text label)
        {
            if (label == null)
            {
                return;
            }

            // Plain text is unreadable over a camera picture.
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
    }
}
