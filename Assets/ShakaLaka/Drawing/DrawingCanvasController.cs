using System;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// Owns the drawing surface: the stroke model (source of truth), the RGBA32 pixel buffer and
    /// the texture the UI displays. Painting is done on the CPU by <see cref="CanvasRasterizer"/>;
    /// only the rectangle that changed is uploaded to the GPU each frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrawingCanvasController : MonoBehaviour
    {
        [SerializeField] private int canvasWidth = 1024;
        [SerializeField] private int canvasHeight = 1024;
        [SerializeField] private Color32 initialColor = new Color32(35, 35, 42, 255);
        [SerializeField] private BrushKind initialBrushKind = BrushKind.Marker;

        private readonly StrokeCanvasModel _model = new StrokeCanvasModel();
        private Color32[] _buffer;
        private Texture2D _texture;
        private bool _hasDirty;
        private Rect _dirty;
        private int _width;
        private int _height;
        private BrushSettings _brush;

        /// <summary>Raised whenever the visible drawing or the undo state changes.</summary>
        public event Action CanvasChanged;

        /// <summary>Raised when the selected brush or colour changes.</summary>
        public event Action BrushChanged;

        public StrokeCanvasModel Model
        {
            get { return _model; }
        }

        public Texture2D Texture
        {
            get { return _texture; }
        }

        public int CanvasWidth
        {
            get { return _width > 0 ? _width : Mathf.Clamp(canvasWidth, 64, 2048); }
        }

        public int CanvasHeight
        {
            get { return _height > 0 ? _height : Mathf.Clamp(canvasHeight, 64, 2048); }
        }

        public BrushSettings Brush
        {
            get { return _brush; }
        }

        public bool HasContent
        {
            get { return _model.StrokeCount > 0; }
        }

        private void Awake()
        {
            Initialise();
        }

        private void LateUpdate()
        {
            FlushDirty();
        }

        private void OnDestroy()
        {
            _model.Changed -= HandleModelChanged;

            if (_texture != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(_texture);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(_texture);
                }

                _texture = null;
            }
        }

        /// <summary>Idempotent: creates the buffer and texture the first time it is called.</summary>
        public void Initialise()
        {
            if (_texture != null)
            {
                return;
            }

            _width = Mathf.Clamp(canvasWidth, 64, 2048);
            _height = Mathf.Clamp(canvasHeight, 64, 2048);
            _buffer = new Color32[_width * _height];
            CanvasRasterizer.Clear(_buffer);

            _texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
            _texture.name = "ShakaLakaDrawing";
            _texture.filterMode = FilterMode.Bilinear;
            _texture.wrapMode = TextureWrapMode.Clamp;
            _texture.SetPixels32(_buffer);
            _texture.Apply(false, false);

            _brush = BrushLibrary.ForKind(initialBrushKind, initialColor);
            _model.Changed += HandleModelChanged;
            MarkDirty(new Rect(0f, 0f, _width, _height));
        }

        // ---------------------------------------------------------------- brush

        public void SetBrush(BrushSettings brush)
        {
            _brush = brush;
            RaiseBrushChanged();
        }

        public void SetColor(Color32 color)
        {
            _brush = _brush.WithColor(color);
            RaiseBrushChanged();
        }

        public void SetBrushKind(BrushKind kind)
        {
            _brush = BrushLibrary.ForKind(kind, _brush.Color);
            RaiseBrushChanged();
        }

        public void SetBrushSize(float diameter)
        {
            _brush = _brush.WithDiameter(Mathf.Clamp(diameter, 2f, 120f));
            RaiseBrushChanged();
        }

        public void NudgeBrushSize(float factor)
        {
            SetBrushSize(_brush.Diameter * factor);
        }

        // ---------------------------------------------------------------- drawing

        public void BeginStroke(Vector2 canvasPixel)
        {
            Initialise();
            _model.BeginStroke(_brush, ClampToCanvas(canvasPixel));
            StampActiveStroke();
            RaiseCanvasChanged();
        }

        /// <summary>Extends the active stroke. Returns false when the point was closer than the filter threshold.</summary>
        public bool ContinueStroke(Vector2 canvasPixel)
        {
            Initialise();

            Stroke active = _model.ActiveStroke;
            if (active == null)
            {
                return false;
            }

            if (!_model.ExtendStroke(ClampToCanvas(canvasPixel)))
            {
                return false;
            }

            var points = active.Points;
            Rect area;
            if (points.Count < 2)
            {
                area = CanvasRasterizer.DrawStroke(_buffer, _width, _height, active);
            }
            else
            {
                Vector2 from = points[points.Count - 2].Position;
                Vector2 to = points[points.Count - 1].Position;
                area = CanvasRasterizer.DrawSegment(_buffer, _width, _height, from, to, active.Brush);
            }

            MarkDirty(area);
            RaiseCanvasChanged();
            return true;
        }

        public bool EndStroke()
        {
            bool committed = _model.EndStroke();
            if (committed)
            {
                RaiseCanvasChanged();
            }

            return committed;
        }

        /// <summary>Drops the stroke in progress and repaints without it.</summary>
        public bool CancelStroke()
        {
            if (!_model.CancelStroke())
            {
                return false;
            }

            RepaintAll();
            RaiseCanvasChanged();
            return true;
        }

        public bool Undo()
        {
            if (!_model.Undo())
            {
                return false;
            }

            RepaintAll();
            RaiseCanvasChanged();
            return true;
        }

        public bool Redo()
        {
            if (!_model.Redo())
            {
                return false;
            }

            RepaintAll();
            RaiseCanvasChanged();
            return true;
        }

        public bool Clear()
        {
            if (!_model.Clear())
            {
                return false;
            }

            RepaintAll();
            RaiseCanvasChanged();
            return true;
        }

        // ---------------------------------------------------------------- export

        /// <summary>PNG bytes with the transparent background intact.</summary>
        public byte[] ExportPng()
        {
            Initialise();
            return DrawingExporter.EncodePng(_buffer, _width, _height);
        }

        /// <summary>Saves a transparent PNG under persistentDataPath/creations/drawings and returns its path.</summary>
        public string SaveSnapshot(string fileNamePrefix = "drawing")
        {
            Initialise();
            string fileName = fileNamePrefix + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".png";
            return DrawingExporter.SaveToPersistentStorage(fileName, _buffer, _width, _height);
        }

        /// <summary>A copy of the raw RGBA32 pixels, safe to hand to another system.</summary>
        public Color32[] CopyPixels()
        {
            Initialise();
            var copy = new Color32[_buffer.Length];
            Array.Copy(_buffer, copy, _buffer.Length);
            return copy;
        }

        // ---------------------------------------------------------------- internals

        private void HandleModelChanged()
        {
            // Painting is driven explicitly above; this keeps the event useful for external listeners
            // without forcing a full repaint on every sampled point.
        }

        private void StampActiveStroke()
        {
            if (_model.ActiveStroke == null)
            {
                return;
            }

            Rect area = CanvasRasterizer.DrawStroke(_buffer, _width, _height, _model.ActiveStroke);
            MarkDirty(area);
        }

        private void RepaintAll()
        {
            CanvasRasterizer.Clear(_buffer);

            var strokes = _model.Strokes;
            for (int i = 0; i < strokes.Count; i++)
            {
                CanvasRasterizer.DrawStroke(_buffer, _width, _height, strokes[i]);
            }

            if (_model.ActiveStroke != null)
            {
                CanvasRasterizer.DrawStroke(_buffer, _width, _height, _model.ActiveStroke);
            }

            MarkDirty(new Rect(0f, 0f, _width, _height));
        }

        private Vector2 ClampToCanvas(Vector2 pixel)
        {
            return new Vector2(
                Mathf.Clamp(pixel.x, 0f, _width),
                Mathf.Clamp(pixel.y, 0f, _height));
        }

        private void MarkDirty(Rect area)
        {
            if (area.width <= 0f || area.height <= 0f)
            {
                return;
            }

            if (!_hasDirty)
            {
                _dirty = area;
                _hasDirty = true;
                return;
            }

            _dirty = Rect.MinMaxRect(
                Mathf.Min(_dirty.xMin, area.xMin),
                Mathf.Min(_dirty.yMin, area.yMin),
                Mathf.Max(_dirty.xMax, area.xMax),
                Mathf.Max(_dirty.yMax, area.yMax));
        }

        private void FlushDirty()
        {
            if (!_hasDirty || _texture == null || _buffer == null)
            {
                return;
            }

            int x0 = Mathf.Clamp(Mathf.FloorToInt(_dirty.xMin), 0, _width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(_dirty.yMin), 0, _height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(_dirty.xMax) - 1, 0, _width - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(_dirty.yMax) - 1, 0, _height - 1);

            _hasDirty = false;
            int blockWidth = x1 - x0 + 1;
            int blockHeight = y1 - y0 + 1;
            if (blockWidth <= 0 || blockHeight <= 0)
            {
                return;
            }

            var block = new Color32[blockWidth * blockHeight];
            for (int y = 0; y < blockHeight; y++)
            {
                int sourceRow = (y0 + y) * _width + x0;
                Array.Copy(_buffer, sourceRow, block, y * blockWidth, blockWidth);
            }

            _texture.SetPixels32(x0, y0, blockWidth, blockHeight, block);
            _texture.Apply(false);
        }

        private void RaiseCanvasChanged()
        {
            Action handler = CanvasChanged;
            if (handler != null)
            {
                handler();
            }
        }

        private void RaiseBrushChanged()
        {
            Action handler = BrushChanged;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
