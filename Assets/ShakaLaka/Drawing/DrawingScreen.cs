using System;
using System.Collections.Generic;
using ShakaLaka.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// Builds the whole drawing screen in code at runtime: a white page, the live canvas texture,
    /// a colour palette, three brushes, a size control and Undo / Clear / Save.
    /// Building in code keeps the UI out of hand-edited scene files, which is the only part of a
    /// Unity project that cannot be reviewed safely outside the editor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrawingScreen : MonoBehaviour
    {
        [SerializeField] private int canvasWidth = 1024;
        [SerializeField] private int canvasHeight = 1024;

        private static readonly Color ToolbarColor = new Color(0.13f, 0.14f, 0.18f, 1f);
        private static readonly Color ButtonColor = new Color(0.24f, 0.26f, 0.32f, 1f);
        private static readonly Color AccentColor = new Color(0.35f, 0.62f, 0.98f, 1f);
        private static readonly Color TextColor = new Color(0.96f, 0.97f, 1f, 1f);

        private static Font _font;

        private readonly Dictionary<BrushKind, Image> _brushBackgrounds = new Dictionary<BrushKind, Image>();

        private DrawingCanvasController _controller;
        private Text _status;
        private Text _brushLabel;
        private Button _undoButton;
        private Button _clearButton;
        private Button _saveButton;
        private Button _submitButton;
        private bool _built;

        /// <summary>
        /// Raised with the transparent PNG when the child taps "Use it". The Phase 4 flow
        /// subscribes to send the drawing to recognition; the standalone drawing scene can
        /// ignore it.
        /// </summary>
        public event Action<byte[]> Submitted;

        /// <summary>Raised when the child taps Back to return to Home.</summary>
        public event Action BackRequested;

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.CanvasChanged += RefreshState;
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.CanvasChanged -= RefreshState;
            }
        }

        public void Build()
        {
            if (_built)
            {
                return;
            }

            _built = true;

            _controller = GetComponent<DrawingCanvasController>();
            if (_controller == null)
            {
                _controller = gameObject.AddComponent<DrawingCanvasController>();
            }

            _controller.Initialise();
            _controller.SetBrush(BrushLibrary.Marker(BrushLibrary.DefaultColor));

            var canvasGo = new GameObject(
                "DrawingUI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = ScreenLayout.MatchWidthOrHeight(Screen.width, Screen.height);

            var canvasRect = canvasGo.GetComponent<RectTransform>();

            // The toolbar runs to the bottom edge, where gesture bars and rounded corners live.
            var safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasRect, false);
            var safeRect = safeGo.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            BuildHeader(safeRect);
            BuildBoard(safeRect);
            BuildToolbar(safeRect);
            RefreshState();
        }

        // ---------------------------------------------------------------- sections

        private void BuildHeader(RectTransform parent)
        {
            var headerGo = new GameObject("Header", typeof(RectTransform));
            headerGo.transform.SetParent(parent, false);
            var headerRect = headerGo.GetComponent<RectTransform>();
            Stretch(headerRect, new Vector2(0f, 0.92f), new Vector2(1f, 1f), 20f, 6f);

            AddButton(
                headerRect,
                "Back",
                0f,
                0.22f,
                0.05f,
                0.95f,
                ButtonColor,
                delegate { Back(); },
                36);

            var statusGo = new GameObject("StatusArea", typeof(RectTransform));
            statusGo.transform.SetParent(headerRect, false);
            var statusRect = statusGo.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.24f, 0f);
            statusRect.anchorMax = new Vector2(0.68f, 1f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;

            _status = CreateLabel(statusRect, "Draw with your finger", 36, TextColor, TextAnchor.MiddleLeft);
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;

            _submitButton = AddButton(
                headerRect,
                "Use it",
                0.70f,
                1f,
                0.05f,
                0.95f,
                AccentColor,
                delegate { Submit(); },
                36);
        }

        private void BuildBoard(RectTransform parent)
        {
            var areaGo = new GameObject("BoardArea", typeof(RectTransform));
            areaGo.transform.SetParent(parent, false);
            var areaRect = areaGo.GetComponent<RectTransform>();
            Stretch(areaRect, new Vector2(0.04f, 0.345f), new Vector2(0.96f, 0.915f), 12f, 12f);

            var paperGo = new GameObject("Paper", typeof(RectTransform), typeof(Image));
            paperGo.transform.SetParent(areaGo.transform, false);
            var paperRect = paperGo.GetComponent<RectTransform>();
            paperRect.anchorMin = Vector2.zero;
            paperRect.anchorMax = Vector2.one;
            paperRect.offsetMin = Vector2.zero;
            paperRect.offsetMax = Vector2.zero;

            var paper = paperGo.GetComponent<Image>();
            paper.color = Color.white;
            paper.raycastTarget = false;

            var aspect = paperGo.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = canvasWidth / (float)canvasHeight;

            var boardGo = new GameObject(
                "DrawingSurface",
                typeof(RectTransform),
                typeof(RawImage),
                typeof(DrawingInputHandler));
            boardGo.transform.SetParent(paperGo.transform, false);
            var boardRect = boardGo.GetComponent<RectTransform>();
            boardRect.anchorMin = Vector2.zero;
            boardRect.anchorMax = Vector2.one;
            boardRect.offsetMin = Vector2.zero;
            boardRect.offsetMax = Vector2.zero;

            var rawImage = boardGo.GetComponent<RawImage>();
            rawImage.texture = _controller.Texture;
            rawImage.color = Color.white;
            rawImage.raycastTarget = true;

            var input = boardGo.GetComponent<DrawingInputHandler>();
            input.Bind(_controller, boardRect);
        }

        private void BuildToolbar(RectTransform parent)
        {
            var barGo = new GameObject("Toolbar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(parent, false);
            var barRect = barGo.GetComponent<RectTransform>();
            Stretch(barRect, Vector2.zero, new Vector2(1f, 0.34f), 0f, 0f);

            var barImage = barGo.GetComponent<Image>();
            barImage.color = ToolbarColor;
            barImage.raycastTarget = false;

            BuildPaletteRow(barRect);
            BuildBrushRow(barRect);
            BuildActionRow(barRect);
        }

        private void BuildPaletteRow(RectTransform bar)
        {
            IReadOnlyList<Color32> palette = BrushLibrary.Palette;
            for (int i = 0; i < palette.Count; i++)
            {
                Color32 swatch = palette[i];
                float xMin = i / (float)palette.Count;
                float xMax = (i + 1) / (float)palette.Count;
                AddButton(bar, string.Empty, xMin, xMax, 0.76f, 0.98f, swatch, delegate { SelectColor(swatch); }, 0);
            }
        }

        private void BuildBrushRow(RectTransform bar)
        {
            AddBrushButton(bar, BrushKind.Pencil, "Pencil", 0.01f, 0.33f);
            AddBrushButton(bar, BrushKind.Marker, "Marker", 0.34f, 0.66f);
            AddBrushButton(bar, BrushKind.Crayon, "Crayon", 0.67f, 0.99f);

            AddButton(bar, "A-", 0.60f, 0.79f, 0.27f, 0.48f, ButtonColor, delegate { NudgeSize(1f / 1.35f); }, 36);
            AddButton(bar, "A+", 0.80f, 0.99f, 0.27f, 0.48f, ButtonColor, delegate { NudgeSize(1.35f); }, 36);

            var labelGo = new GameObject("BrushLabel", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(bar, false);
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.01f, 0.27f);
            labelRect.anchorMax = new Vector2(0.58f, 0.48f);
            labelRect.offsetMin = new Vector2(12f, 0f);
            labelRect.offsetMax = new Vector2(-12f, 0f);

            _brushLabel = labelGo.GetComponent<Text>();
            _brushLabel.font = GetFont();
            _brushLabel.fontSize = 30;
            _brushLabel.color = new Color(0.78f, 0.81f, 0.9f, 1f);
            _brushLabel.alignment = TextAnchor.MiddleLeft;
            _brushLabel.raycastTarget = false;
        }

        private void BuildActionRow(RectTransform bar)
        {
            _undoButton = AddButton(bar, "Undo", 0.01f, 0.32f, 0.02f, 0.24f, ButtonColor, delegate { Undo(); }, 38);
            _clearButton = AddButton(bar, "Clear", 0.345f, 0.655f, 0.02f, 0.24f, ButtonColor, delegate { Clear(); }, 38);
            _saveButton = AddButton(bar, "Save PNG", 0.68f, 0.99f, 0.02f, 0.24f, AccentColor, delegate { Save(); }, 38);
        }

        // ---------------------------------------------------------------- actions

        private void SelectColor(Color32 color)
        {
            _controller.SetColor(color);
            SetStatus(string.Format(
                "Colour #{0:X2}{1:X2}{2:X2} - {3}",
                color.r,
                color.g,
                color.b,
                BrushLibrary.DisplayName(_controller.Brush.Kind)));
        }

        private void SelectBrush(BrushKind kind)
        {
            _controller.SetBrushKind(kind);
        }

        private void NudgeSize(float factor)
        {
            _controller.NudgeBrushSize(factor);
        }

        private void Undo()
        {
            if (!_controller.Undo())
            {
                SetStatus("Nothing to undo");
            }
        }

        private void Clear()
        {
            if (!_controller.Clear())
            {
                SetStatus("The page is already empty");
                return;
            }

            SetStatus("Cleared - press Undo to bring it back");
        }

        /// <summary>
        /// Encodes the current drawing and hands it to the flow. Refuses an empty page so the
        /// child gets a hint instead of a blank recognition attempt.
        /// </summary>
        public void Submit()
        {
            if (_controller == null || !_controller.HasContent)
            {
                SetStatus("Draw something first");
                return;
            }

            Action<byte[]> handler = Submitted;
            if (handler == null)
            {
                SetStatus("Use Save PNG in this scene");
                return;
            }

            byte[] png = _controller.ExportPng();
            if (png == null || png.Length == 0)
            {
                SetStatus("The drawing could not be prepared");
                return;
            }

            handler(png);
        }

        private void Back()
        {
            Action handler = BackRequested;
            if (handler != null)
            {
                handler();
                return;
            }

            SetStatus("Use Save PNG in this scene");
        }

        private void Save()
        {
            try
            {
                string path = _controller.SaveSnapshot();
                SetStatus("Saved: " + path);
            }
            catch (Exception e)
            {
                SetStatus("Could not save: " + e.Message);
                Debug.LogError("[Shaka Laka] Drawing export failed: " + e);
            }
        }

        private void RefreshState()
        {
            if (_controller == null)
            {
                return;
            }

            if (_undoButton != null)
            {
                _undoButton.interactable = _controller.Model.CanUndo;
            }

            if (_clearButton != null)
            {
                _clearButton.interactable = _controller.Model.StrokeCount > 0;
            }

            if (_saveButton != null)
            {
                _saveButton.interactable = _controller.Model.StrokeCount > 0;
            }

            if (_submitButton != null)
            {
                _submitButton.interactable = _controller.Model.StrokeCount > 0;
            }

            if (_brushLabel != null)
            {
                BrushSettings brush = _controller.Brush;
                _brushLabel.text = string.Format(
                    "{0}  {1:0}px",
                    BrushLibrary.DisplayName(brush.Kind),
                    brush.Diameter);
            }

            foreach (KeyValuePair<BrushKind, Image> pair in _brushBackgrounds)
            {
                bool selected = _controller.Brush.Kind == pair.Key;
                pair.Value.color = selected ? AccentColor : ButtonColor;
            }
        }

        private void SetStatus(string message)
        {
            if (_status != null)
            {
                _status.text = message;
            }
        }

        // ---------------------------------------------------------------- ui helpers

        private void AddBrushButton(RectTransform bar, BrushKind kind, string label, float xMin, float xMax)
        {
            Button button = AddButton(
                bar,
                label,
                xMin,
                xMax,
                0.51f,
                0.73f,
                ButtonColor,
                delegate { SelectBrush(kind); },
                34);

            _brushBackgrounds[kind] = button.targetGraphic as Image;
        }

        private static Button AddButton(
            RectTransform parent,
            string label,
            float xMin,
            float xMax,
            float yMin,
            float yMax,
            Color background,
            Action onClick,
            int fontSize)
        {
            var go = new GameObject(
                string.IsNullOrEmpty(label) ? "Swatch" : label,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = new Vector2(6f, 6f);
            rect.offsetMax = new Vector2(-6f, -6f);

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
                CreateLabel(rect, label, fontSize, TextColor, TextAnchor.MiddleCenter);
            }

            // Expand the invisible hit area to at least 48 dp without altering visible bounds.
            // Swatches share a tight 8-column row, so only expand them vertically to avoid stealing
            // taps from adjacent colours.
            bool expandWidth = !string.IsNullOrEmpty(label);
            go.AddComponent<TouchPad>().Configure(rect, TouchTargets.MinimumReferenceUnits(1920f), expandWidth);

            return button;
        }

        [DisallowMultipleComponent]
        private sealed class TouchPad : MonoBehaviour
        {
            private RectTransform _target;
            private RectTransform _pad;
            private float _minimum;
            private bool _expandWidth;

            public void Configure(RectTransform target, float minimumReferenceUnits, bool expandWidth)
            {
                _target = target;
                _minimum = minimumReferenceUnits;
                _expandWidth = expandWidth;
            }

            private void LateUpdate()
            {
                if (_target == null)
                {
                    return;
                }

                if (_pad == null)
                {
                    var go = new GameObject("TouchPad", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(transform, false);

                    _pad = go.GetComponent<RectTransform>();
                    _pad.anchorMin = new Vector2(0.5f, 0.5f);
                    _pad.anchorMax = new Vector2(0.5f, 0.5f);
                    _pad.pivot = new Vector2(0.5f, 0.5f);
                    _pad.anchoredPosition = Vector2.zero;

                    var image = go.GetComponent<Image>();
                    image.color = new Color(1f, 1f, 1f, 0f);
                    image.raycastTarget = true;
                }

                Vector2 current = _target.rect.size;
                Vector2 size = new Vector2(
                    _expandWidth ? Mathf.Max(current.x, _minimum) : current.x,
                    Mathf.Max(current.y, _minimum));

                if ((_pad.sizeDelta - size).sqrMagnitude > 0.01f)
                {
                    _pad.sizeDelta = size;
                }
            }
        }

        private static Text CreateLabel(Transform parent, string value, int fontSize, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 6f);
            rect.offsetMax = new Vector2(-6f, -6f);

            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = GetFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, float horizontalPadding, float verticalPadding)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(horizontalPadding, verticalPadding);
            rect.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);
        }

        private static Font GetFont()
        {
            if (_font != null)
            {
                return _font;
            }

            // Unity 6 renamed the built-in UI font from Arial.ttf to LegacyRuntime.ttf.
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
