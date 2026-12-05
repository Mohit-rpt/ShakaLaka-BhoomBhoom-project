using System;
using ShakaLaka.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// A grown-up's screen: the address of the drawing-helper computer, with Save, a way back to
    /// the default, and two comfort options (bigger text, less movement). The keyboard covers the
    /// lower half of a phone, so the field and buttons sit above it and the layout is anchored
    /// rather than fixed in pixels.
    /// </summary>
    public sealed class SettingsScreen : IDisposable
    {
        private readonly InputField _url;
        private readonly Text _status;
        private readonly Text _textSizeLabel;
        private readonly Text _motionLabel;

        public SettingsScreen(
            RectTransform parent,
            string currentUrl,
            float textScale,
            bool reduceMotion,
            Action<string> onSave,
            Action onReset,
            Action<float> onTextScale,
            Action<bool> onReduceMotion,
            Action onBack)
        {
            RectTransform root = AppUi.CreatePanel(parent, "SettingsScreen", AppUi.Background);
            Root = root.gameObject;

            Text title = AppUi.CreateLabel(root, "Settings", 60, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.96f));

            Text label = AppUi.CreateLabel(
                root,
                "Drawing helper address",
                34,
                AppUi.TextColor,
                TextAnchor.MiddleCenter);
            AppUi.Place(label.rectTransform, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.86f));

            _url = AppUi.CreateInputField(root, currentUrl, "http://192.168.1.20:8080", 30);
            AppUi.Place(_url.GetComponent<RectTransform>(), new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.79f));

            Text hint = AppUi.CreateLabel(
                root,
                "This is the computer running the drawing helper.\nUse its local network address.",
                26,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(hint.rectTransform, new Vector2(0.06f, 0.64f), new Vector2(0.94f, 0.71f));

            _status = AppUi.CreateLabel(root, string.Empty, 27, AppUi.Accent, TextAnchor.MiddleCenter);
            AppUi.Place(_status.rectTransform, new Vector2(0.06f, 0.57f), new Vector2(0.94f, 0.63f));

            Button save = AppUi.CreateButton(
                root,
                "Save address",
                AppUi.Accent,
                AppUi.TextColor,
                36,
                delegate
                {
                    if (onSave != null)
                    {
                        onSave(_url.text);
                    }
                });
            AppUi.Place(save.GetComponent<RectTransform>(), new Vector2(0.08f, 0.47f), new Vector2(0.92f, 0.55f));

            Button reset = AppUi.CreateButton(
                root,
                "Use the default",
                AppUi.Surface,
                AppUi.TextColor,
                34,
                onReset);
            AppUi.Place(reset.GetComponent<RectTransform>(), new Vector2(0.08f, 0.39f), new Vector2(0.92f, 0.46f));

            Text comfort = AppUi.CreateLabel(
                root,
                "Comfort",
                28,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(comfort.rectTransform, new Vector2(0.06f, 0.325f), new Vector2(0.94f, 0.38f));

            Button textSize = AppUi.CreateButton(
                root,
                string.Empty,
                AppUi.Surface,
                AppUi.TextColor,
                30,
                delegate
                {
                    if (onTextScale != null)
                    {
                        onTextScale(textScale >= 1.2f ? 1f : AccessibilitySettings.LargeTextScale);
                    }
                });
            AppUi.Place(textSize.GetComponent<RectTransform>(), new Vector2(0.06f, 0.245f), new Vector2(0.47f, 0.315f));
            _textSizeLabel = textSize.GetComponentInChildren<Text>();
            SetTextSizeLabel(textScale);

            Button motion = AppUi.CreateButton(
                root,
                string.Empty,
                AppUi.Surface,
                AppUi.TextColor,
                30,
                delegate
                {
                    if (onReduceMotion != null)
                    {
                        onReduceMotion(!reduceMotion);
                    }
                });
            AppUi.Place(motion.GetComponent<RectTransform>(), new Vector2(0.53f, 0.245f), new Vector2(0.94f, 0.315f));
            _motionLabel = motion.GetComponentInChildren<Text>();
            SetMotionLabel(reduceMotion);

            Button back = AppUi.CreateButton(root, "Back", AppUi.Surface, AppUi.TextColor, 36, onBack);
            AppUi.Place(back.GetComponent<RectTransform>(), new Vector2(0.08f, 0.15f), new Vector2(0.92f, 0.22f));
        }

        public GameObject Root { get; private set; }

        public void SetStatus(string message)
        {
            if (_status != null)
            {
                _status.text = string.IsNullOrEmpty(message) ? string.Empty : message;
            }
        }

        public void SetValue(string url)
        {
            if (_url != null)
            {
                _url.text = url ?? string.Empty;
            }
        }

        public void SetTextSizeLabel(float scale)
        {
            if (_textSizeLabel != null)
            {
                _textSizeLabel.text = scale >= 1.2f ? "Text: large" : "Text: normal";
            }
        }

        public void SetMotionLabel(bool reduceMotion)
        {
            if (_motionLabel != null)
            {
                _motionLabel.text = reduceMotion ? "Motion: reduced" : "Motion: on";
            }
        }

        public void Dispose()
        {
        }
    }

}
