using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// Shown while the drawing is being recognised. It always gives the child something to look
    /// at (their own drawing) and a way out, so a slow or dead backend never looks like a freeze.
    /// </summary>
    public sealed class ProcessingScreen : IDisposable
    {
        private readonly Text _title;
        private Texture2D _texture;
        private Sprite _sprite;

        public ProcessingScreen(RectTransform parent, byte[] drawingPng, Action onCancel)
        {
            RectTransform root = AppUi.CreatePanel(parent, "ProcessingScreen", AppUi.Background);
            Root = root.gameObject;

            RectTransform frame = AppUi.CreateDrawingFrame(root, drawingPng, out _texture, out _sprite);
            AppUi.Place(frame, new Vector2(0.22f, 0.42f), new Vector2(0.78f, 0.82f));

            _title = AppUi.CreateLabel(
                root,
                "Looking at your drawing",
                44,
                AppUi.TextColor,
                TextAnchor.MiddleCenter);
            AppUi.Place(_title.rectTransform, new Vector2(0.05f, 0.31f), new Vector2(0.95f, 0.39f));

            Text hint = AppUi.CreateLabel(
                root,
                "This can take a few seconds.",
                30,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(hint.rectTransform, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.31f));

            Button cancel = AppUi.CreateButton(root, "Stop waiting", AppUi.Surface, AppUi.TextColor, 34, onCancel);
            AppUi.Place(cancel.GetComponent<RectTransform>(), new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.17f));
        }

        public GameObject Root { get; private set; }

        /// <summary>
        /// Animates the dots. Called from the host's Update; no coroutine needed. When the child has
        /// asked for less movement the dots stay still, and the words alone say it is working.
        /// </summary>
        public void Tick(float time, bool animate)
        {
            if (_title == null)
            {
                return;
            }

            if (!animate)
            {
                _title.text = "Looking at your drawing...";
                return;
            }

            int dots = 1 + Mathf.FloorToInt(time * 2f) % 3;
            _title.text = "Looking at your drawing" + new string('.', dots);
        }

        public void Dispose()
        {
            if (_sprite != null)
            {
                AppUi.DestroyObject(_sprite);
                _sprite = null;
            }

            if (_texture != null)
            {
                AppUi.DestroyObject(_texture);
                _texture = null;
            }
        }
    }
}
