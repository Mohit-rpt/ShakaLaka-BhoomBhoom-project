using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShakaLaka.Drawing
{
    /// <summary>
    /// The source of truth for what has been drawn. Contains no Unity objects other than value types,
    /// so it can be unit tested in edit mode and replayed to rebuild the canvas texture after an undo.
    /// </summary>
    public sealed class StrokeCanvasModel
    {
        private sealed class UndoEntry
        {
            public bool IsClear;
            public Stroke Stroke;
            public List<Stroke> Snapshot;

            public static UndoEntry ForStroke(Stroke stroke)
            {
                return new UndoEntry { IsClear = false, Stroke = stroke };
            }

            public static UndoEntry ForClear(List<Stroke> snapshot)
            {
                return new UndoEntry { IsClear = true, Snapshot = snapshot };
            }
        }

        private readonly List<Stroke> _strokes = new List<Stroke>();
        private readonly List<UndoEntry> _undo = new List<UndoEntry>();
        private readonly List<UndoEntry> _redo = new List<UndoEntry>();
        private Stroke _active;

        /// <summary>Raised after any change to the strokes, so views can refresh.</summary>
        public event Action Changed;

        public IReadOnlyList<Stroke> Strokes
        {
            get { return _strokes; }
        }

        public Stroke ActiveStroke
        {
            get { return _active; }
        }

        public bool HasActiveStroke
        {
            get { return _active != null; }
        }

        public int StrokeCount
        {
            get { return _strokes.Count; }
        }

        public bool IsEmpty
        {
            get { return _strokes.Count == 0 && _active == null; }
        }

        public bool CanUndo
        {
            get { return _active != null || _undo.Count > 0; }
        }

        public bool CanRedo
        {
            get { return _redo.Count > 0; }
        }

        public Stroke BeginStroke(BrushSettings brush, Vector2 position, float time = 0f)
        {
            if (_active != null)
            {
                EndStroke();
            }

            _active = new Stroke(brush);
            _active.ForceAppend(position, time);
            RaiseChanged();
            return _active;
        }

        public bool ExtendStroke(Vector2 position, float time = 0f)
        {
            if (_active == null)
            {
                return false;
            }

            bool appended = _active.TryAppend(position, time);
            if (appended)
            {
                RaiseChanged();
            }

            return appended;
        }

        /// <summary>Commits the active stroke. Returns false when there was nothing to commit.</summary>
        public bool EndStroke()
        {
            if (_active == null)
            {
                return false;
            }

            Stroke finished = _active;
            _active = null;

            if (finished.IsEmpty)
            {
                RaiseChanged();
                return false;
            }

            _strokes.Add(finished);
            _undo.Add(UndoEntry.ForStroke(finished));
            _redo.Clear();
            RaiseChanged();
            return true;
        }

        /// <summary>Throws away the stroke currently being drawn.</summary>
        public bool CancelStroke()
        {
            if (_active == null)
            {
                return false;
            }

            _active = null;
            RaiseChanged();
            return true;
        }

        public bool Undo()
        {
            if (_active != null)
            {
                CancelStroke();
                return true;
            }

            if (_undo.Count == 0)
            {
                return false;
            }

            int last = _undo.Count - 1;
            UndoEntry entry = _undo[last];
            _undo.RemoveAt(last);

            if (entry.IsClear)
            {
                _strokes.Clear();
                _strokes.AddRange(entry.Snapshot);
            }
            else if (_strokes.Count > 0)
            {
                _strokes.RemoveAt(_strokes.Count - 1);
            }

            _redo.Add(entry);
            RaiseChanged();
            return true;
        }

        public bool Redo()
        {
            if (_redo.Count == 0)
            {
                return false;
            }

            int last = _redo.Count - 1;
            UndoEntry entry = _redo[last];
            _redo.RemoveAt(last);

            if (entry.IsClear)
            {
                _strokes.Clear();
            }
            else if (entry.Stroke != null)
            {
                _strokes.Add(entry.Stroke);
            }

            _undo.Add(entry);
            RaiseChanged();
            return true;
        }

        /// <summary>Removes every stroke. The clear itself can be undone in one step.</summary>
        public bool Clear()
        {
            CancelStroke();

            if (_strokes.Count == 0)
            {
                return false;
            }

            var snapshot = new List<Stroke>(_strokes);
            _strokes.Clear();
            _undo.Add(UndoEntry.ForClear(snapshot));
            _redo.Clear();
            RaiseChanged();
            return true;
        }

        /// <summary>Wipes strokes and history (used when loading a different creation).</summary>
        public void Reset()
        {
            _active = null;
            _strokes.Clear();
            _undo.Clear();
            _redo.Clear();
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null)
            {
                handler();
            }
        }
    }
}
