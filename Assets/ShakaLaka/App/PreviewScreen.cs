using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// The result screen. The 3D character sits behind this UI, so the root is transparent. When
    /// there is no character to show, the child's drawing is framed instead and the copy explains
    /// what happened. This is the friendly fallback card, and the place where a creation is kept.
    /// </summary>
    public sealed class PreviewScreen : IDisposable
    {
        private readonly Text _notice;
        private readonly Button _place;
        private readonly Button _keep;
        private readonly Button _retry;
        private bool _saved;
        private Texture2D _texture;
        private Sprite _sprite;

        public PreviewScreen(
            RectTransform parent,
            PreviewCardContent content,
            byte[] drawingPng,
            Action onDrawAgain,
            Action onHome,
            Action onPlace,
            Action onSave,
            Action onRetry)
        {
            RectTransform root = AppUi.CreatePanel(parent, "PreviewScreen", new Color(0f, 0f, 0f, 0f));
            Root = root.gameObject;

            // Swallow taps that miss a button so they cannot reach anything behind the screen.
            root.GetComponent<Image>().raycastTarget = true;

            Text title = AppUi.CreateLabel(root, content.Title, 52, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.93f));

            Text message = AppUi.CreateLabel(root, content.Message, 34, AppUi.Muted, TextAnchor.UpperCenter);
            AppUi.Place(message.rectTransform, new Vector2(0.07f, 0.73f), new Vector2(0.93f, 0.84f));

            if (!content.ShowCharacter)
            {
                RectTransform frame = AppUi.CreateDrawingFrame(root, drawingPng, out _texture, out _sprite);
                AppUi.Place(frame, new Vector2(0.24f, 0.50f), new Vector2(0.76f, 0.72f));
            }

            _notice = AppUi.CreateLabel(root, string.Empty, 28, AppUi.Accent, TextAnchor.MiddleCenter);
            AppUi.Place(_notice.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.49f));

            // Offered only when the helper did not answer. It resends the same drawing, so an
            // offline moment does not cost the child the picture they just made.
            _retry = AppUi.CreateButton(root, "Try again", AppUi.Surface, AppUi.TextColor, 34, onRetry);
            AppUi.Place(_retry.GetComponent<RectTransform>(), new Vector2(0.28f, 0.355f), new Vector2(0.72f, 0.425f));
            _retry.gameObject.SetActive(false);

            // Hidden until a character has actually loaded and the scene has an AR rig. A button
            // that leads nowhere is worse than no button.
            _place = AppUi.CreateButton(root, "Put it in your room", AppUi.Accent, AppUi.TextColor, 36, onPlace);
            AppUi.Place(_place.GetComponent<RectTransform>(), new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.16f));
            _place.gameObject.SetActive(false);

            // Hidden until there is a loaded creature and a drawing worth keeping.
            _keep = AppUi.CreateButton(root, "Keep it", AppUi.Accent, AppUi.TextColor, 36, onSave);
            AppUi.Place(_keep.GetComponent<RectTransform>(), new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.25f));
            _keep.gameObject.SetActive(false);

            Button drawAgain = AppUi.CreateButton(root, "Draw another", AppUi.Surface, AppUi.TextColor, 36, onDrawAgain);
            AppUi.Place(drawAgain.GetComponent<RectTransform>(), new Vector2(0.06f, 0.26f), new Vector2(0.48f, 0.34f));

            Button home = AppUi.CreateButton(root, "Home", AppUi.Surface, AppUi.TextColor, 36, onHome);
            AppUi.Place(home.GetComponent<RectTransform>(), new Vector2(0.52f, 0.26f), new Vector2(0.94f, 0.34f));
        }

        public GameObject Root { get; private set; }

        /// <summary>Shows or hides "Put it in your room".</summary>
        public void SetPlaceEnabled(bool enabled)
        {
            if (_place != null)
            {
                _place.gameObject.SetActive(enabled);
            }
        }

        /// <summary>Shows or hides "Try again" after a recognition that got no answer.</summary>
        public void SetRetryEnabled(bool enabled)
        {
            if (_retry == null)
            {
                return;
            }

            _retry.gameObject.SetActive(enabled);
            _retry.interactable = enabled;
        }

        /// <summary>Shows or hides "Keep it". A saved creation never offers to save twice.</summary>
        public void SetSaveEnabled(bool enabled)
        {
            if (_keep == null)
            {
                return;
            }

            _keep.gameObject.SetActive(enabled && !_saved);
            _keep.interactable = enabled && !_saved;
        }

        /// <summary>Locks the save button and says it worked, instead of letting a double tap save twice.</summary>
        public void SetSaved(bool saved)
        {
            _saved = saved;

            if (_keep == null)
            {
                return;
            }

            Text label = _keep.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = saved ? "Saved!" : "Keep it";
            }

            _keep.interactable = !saved;
            if (saved)
            {
                _keep.gameObject.SetActive(true);
            }
        }

        /// <summary>A short extra line, e.g. that the character file could not be loaded.</summary>
        public void SetNotice(string value)
        {
            if (_notice != null)
            {
                _notice.text = string.IsNullOrEmpty(value) ? string.Empty : value;
            }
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
