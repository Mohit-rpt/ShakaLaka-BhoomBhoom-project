using NUnit.Framework;
using ShakaLaka.Drawing;
using UnityEngine;

namespace ShakaLaka.Tests
{
    public class StrokeCanvasModelTests
    {
        private static BrushSettings Marker()
        {
            return new BrushSettings(BrushKind.Marker, new Color32(10, 20, 30, 255), 16f, 1f, 0f, 0f);
        }

        private static StrokeCanvasModel WithStroke(Vector2 start, Vector2 end)
        {
            var model = new StrokeCanvasModel();
            model.BeginStroke(Marker(), start);
            model.ExtendStroke(end);
            model.EndStroke();
            return model;
        }

        [Test]
        public void BeginExtendEndAddsOneStroke()
        {
            var model = new StrokeCanvasModel();

            model.BeginStroke(Marker(), new Vector2(0f, 0f));
            model.ExtendStroke(new Vector2(50f, 0f));
            Assert.IsTrue(model.HasActiveStroke);

            Assert.IsTrue(model.EndStroke());
            Assert.AreEqual(1, model.StrokeCount);
            Assert.IsFalse(model.HasActiveStroke);
            Assert.AreEqual(2, model.Strokes[0].PointCount);
        }

        [Test]
        public void EndStrokeWithoutActiveStrokeReturnsFalse()
        {
            var model = new StrokeCanvasModel();

            Assert.IsFalse(model.EndStroke());
            Assert.AreEqual(0, model.StrokeCount);
        }

        [Test]
        public void UndoRemovesTheLastStrokeAndRedoRestoresIt()
        {
            StrokeCanvasModel model = WithStroke(Vector2.zero, new Vector2(10f, 0f));

            Assert.IsTrue(model.CanUndo);
            Assert.IsTrue(model.Undo());
            Assert.AreEqual(0, model.StrokeCount);
            Assert.IsTrue(model.CanRedo);

            Assert.IsTrue(model.Redo());
            Assert.AreEqual(1, model.StrokeCount);
            Assert.IsFalse(model.CanRedo);
        }

        [Test]
        public void DrawingAfterUndoClearsTheRedoStack()
        {
            StrokeCanvasModel model = WithStroke(Vector2.zero, new Vector2(10f, 0f));
            model.Undo();

            model.BeginStroke(Marker(), new Vector2(5f, 5f));
            model.EndStroke();

            Assert.IsFalse(model.CanRedo);
        }

        [Test]
        public void ClearRemovesEverythingAndUndoBringsItBack()
        {
            var model = new StrokeCanvasModel();
            model.BeginStroke(Marker(), Vector2.zero);
            model.EndStroke();
            model.BeginStroke(Marker(), new Vector2(20f, 20f));
            model.EndStroke();

            Assert.AreEqual(2, model.StrokeCount);
            Assert.IsTrue(model.Clear());
            Assert.AreEqual(0, model.StrokeCount);
            Assert.IsFalse(model.Clear());

            Assert.IsTrue(model.Undo());
            Assert.AreEqual(2, model.StrokeCount);
        }

        [Test]
        public void CancelStrokeDropsTheWorkInProgress()
        {
            var model = new StrokeCanvasModel();
            model.BeginStroke(Marker(), Vector2.zero);
            model.ExtendStroke(new Vector2(10f, 0f));

            Assert.IsTrue(model.CancelStroke());
            Assert.AreEqual(0, model.StrokeCount);
            Assert.IsFalse(model.HasActiveStroke);
        }

        [Test]
        public void UndoCancelsAnActiveStrokeBeforeEarlierHistory()
        {
            StrokeCanvasModel model = WithStroke(Vector2.zero, new Vector2(10f, 0f));
            model.BeginStroke(Marker(), new Vector2(30f, 30f));

            Assert.IsTrue(model.Undo());
            Assert.IsFalse(model.HasActiveStroke);
            Assert.AreEqual(1, model.StrokeCount);
        }

        [Test]
        public void UndoWithNoHistoryReturnsFalse()
        {
            var model = new StrokeCanvasModel();

            Assert.IsFalse(model.CanUndo);
            Assert.IsFalse(model.Undo());
            Assert.IsFalse(model.Redo());
        }

        [Test]
        public void ChangedEventFiresOnMutation()
        {
            var model = new StrokeCanvasModel();
            int changes = 0;
            model.Changed += delegate { changes++; };

            model.BeginStroke(Marker(), Vector2.zero);
            model.ExtendStroke(new Vector2(5f, 0f));
            model.EndStroke();
            model.Undo();

            Assert.GreaterOrEqual(changes, 4);
        }
    }
}
