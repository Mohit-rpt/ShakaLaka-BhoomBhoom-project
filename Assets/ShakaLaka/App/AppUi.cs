using System;
using ShakaLaka.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// Runtime UGUI construction shared by the flow screens. Like the drawing screen, every
    /// screen is built in code so no hand-written scene YAML is needed for review.
    /// </summary>
    public static class AppUi
    {
        public static readonly Color Background = new Color(0.09f, 0.10f, 0.13f, 1f);
        public static readonly Color Card = new Color(0.16f, 0.18f, 0.24f, 1f);
        public static readonly Color Surface = new Color(0.24f, 0.26f, 0.32f, 1f);
        public static readonly Color Accent = new Color(0.35f, 0.62f, 0.98f, 1f);
        public static readonly Color TextColor = new Color(0.96f, 0.97f, 1f, 1f);
        public static readonly Color Muted = new Color(0.72f, 0.76f, 0.86f, 1f);

        /// <summary>The canvas reference height, matching CreateCanvas.</summary>
        public const float ReferenceHeight = 1920f;

        private static Font _font;

        private static float _textScale = 1f;

        /// <summary>
        /// The child's text-size setting. Every label and button is built through CreateLabel, so
        /// scaling here grows the whole UI consistently instead of in a dozen places.
        /// </summary>
        public static float TextScale
        {
            get { return _textScale; }
            set { _textScale = Mathf.Clamp(value, 1f, 1.6f); }
        }

        /// <summary>Font size after the text-size setting, never smaller than the design size.</summary>
        public static int ScaledFontSize(int fontSize)
        {
            if (fontSize <= 0)
            {
                return fontSize;
            }

            return Mathf.Max(fontSize, Mathf.RoundToInt(fontSize * _textScale));
        }

        public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            // Tall phones scale by width so nothing is cut off sideways; wide screens scale by
            // height so the bottom rows stay on screen. The choice itself is tested.
            scaler.matchWidthOrHeight = ScreenLayout.MatchWidthOrHeight(Screen.width, Screen.height);

            return canvas;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = color;

            var rect = go.GetComponent<RectTransform>();
            Fill(rect);
            return rect;
        }

        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Text CreateLabel(Transform parent, string value, int fontSize, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            Fill(rect);

            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = GetFont();
            text.fontSize = ScaledFontSize(fontSize);
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(
            Transform parent,
            string label,
            Color background,
            Color textColor,
            int fontSize,
            Action onClick)
        {
            var go = new GameObject(
                string.IsNullOrEmpty(label) ? "Button" : label,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            Fill(rect);

            var image = go.GetComponent<Image>();
            image.color = background;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            if (onClick != null)
            {
                button.onClick.AddListener(delegate { onClick(); });
            }

            if (!string.IsNullOrEmpty(label) && fontSize > 0)
            {
                // White ink is unreadable on the bright accent blue (about 2.7:1). Rather than
                // leaving a whole class of buttons hard to read, pick whichever ink actually
                // reaches the body-text contrast on the chosen background.
                CreateLabel(go.transform, label, fontSize, LegibleText(background, textColor), TextAnchor.MiddleCenter);
            }

            // Invisible finger target: layout anchors can make a button shorter than 48 dp on a
            // short screen, and a child should not have to aim.
            TouchTargetPad pad = go.AddComponent<TouchTargetPad>();
            pad.Configure(rect, TouchTargets.MinimumReferenceUnits(ReferenceHeight));

            return button;
        }

        /// <summary>
        /// The ink to draw on a background: the caller's preferred colour when it is readable,
        /// otherwise the background itself or white, whichever contrasts more. Buttons use it so
        /// a new colour cannot quietly produce text a child cannot read.
        /// </summary>
        public static Color LegibleText(Color background, Color preferred)
        {
            if (ContrastRatio.MeetsBodyText(ContrastRatio.Between(background, preferred)))
            {
                return preferred;
            }

            float onDark = ContrastRatio.Between(background, Background);
            float onLight = ContrastRatio.Between(background, TextColor);
            return onDark >= onLight ? Background : TextColor;
        }

        /// <summary>
        /// One-line text entry for the settings screen. Uses the legacy InputField the project
        /// already relies on (there is no Input System package), with a hint shown when empty.
        /// </summary>
        public static InputField CreateInputField(
            Transform parent,
            string value,
            string placeholder,
            int fontSize)
        {
            var go = new GameObject(
                "InputField",
                typeof(RectTransform),
                typeof(Image),
                typeof(InputField));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = Card;

            Text text = CreateLabel(go.transform, value, fontSize, TextColor, TextAnchor.MiddleLeft);
            text.rectTransform.offsetMin = new Vector2(18f, 6f);
            text.rectTransform.offsetMax = new Vector2(-18f, -6f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;

            Text hint = CreateLabel(go.transform, placeholder, fontSize, Muted, TextAnchor.MiddleLeft);
            hint.rectTransform.offsetMin = new Vector2(18f, 6f);
            hint.rectTransform.offsetMax = new Vector2(-18f, -6f);
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            hint.verticalOverflow = VerticalWrapMode.Truncate;

            var input = go.GetComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = text;
            input.placeholder = hint;
            input.text = value ?? string.Empty;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            input.caretColor = TextColor;
            input.selectionColor = new Color(0.35f, 0.62f, 0.98f, 0.6f);
            return input;
        }

        /// <summary>
        /// A white frame around the child's drawing. The drawing is transparent, so the white
        /// frame is what makes it readable on the dark preview background.
        /// </summary>
        public static RectTransform CreateDrawingFrame(
            Transform parent,
            byte[] png,
            out Texture2D texture,
            out Sprite sprite)
        {
            texture = null;
            sprite = null;

            RectTransform frame = CreatePanel(parent, "DrawingFrame", Color.white);

            if (png == null || png.Length == 0)
            {
                return frame;
            }

            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.name = "ShakaLakaDrawingThumbnail";
            if (!texture.LoadImage(png))
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
                return frame;
            }

            sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));

            var imageGo = new GameObject("Drawing", typeof(RectTransform), typeof(Image));
            imageGo.transform.SetParent(frame, false);

            var rect = imageGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 12f);
            rect.offsetMax = new Vector2(-12f, -12f);

            var image = imageGo.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            return frame;
        }

        public static void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static Font GetFont()
        {
            if (_font != null)
            {
                return _font;
            }

            // Unity 6 renamed the built-in UI font; keep the old name as a fallback.
            try
            {
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (Exception)
            {
                _font = null;
            }

            if (_font == null)
            {
                try
                {
                    _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch (Exception)
                {
                    _font = null;
                }
            }

            return _font;
        }
    }
}
