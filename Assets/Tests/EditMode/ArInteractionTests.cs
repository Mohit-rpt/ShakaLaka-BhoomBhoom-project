using NUnit.Framework;
using ShakaLaka.AR;
using UnityEngine;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for the Phase 6 interaction maths. No AR Foundation, no touch screen and no
    /// device: the tests feed in numbers a finger or two would produce and check the rules that
    /// would otherwise only be caught with a phone in a child's hands.
    /// </summary>
    public class ArInteractionTests
    {
        private static PlacedManipulation NewPlaced()
        {
            var state = new PlacedManipulation();
            state.SetBase(new Vector3(0.2f, 0f, 0.4f), Quaternion.Euler(0f, 30f, 0f), Vector3.one * 0.5f);
            return state;
        }

        // ---------------------------------------------------------------- limits

        [Test]
        public void APinchCannotShrinkOrGrowTheCreaturePastItsLimits()
        {
            ManipulationLimits limits = ManipulationLimits.Default;

            Assert.AreEqual(limits.MinScale, limits.Clamp(0.01f), 0.0001f);
            Assert.AreEqual(limits.MaxScale, limits.Clamp(50f), 0.0001f);
            Assert.AreEqual(1.25f, limits.Clamp(1.25f), 0.0001f);
        }

        [Test]
        public void ABrokenLimitFallsBackToSomethingUsable()
        {
            var limits = new ManipulationLimits(-1f, 0.2f);

            Assert.Greater(limits.MinScale, 0f);
            Assert.GreaterOrEqual(limits.MaxScale, limits.MinScale);
        }

        // ---------------------------------------------------------------- placement state

        [Test]
        public void APlacedCreatureStartsWhereItWasPut()
        {
            PlacedManipulation state = NewPlaced();

            Assert.IsTrue(state.HasBase);
            Assert.AreEqual(new Vector3(0.2f, 0f, 0.4f), state.Position);
            Assert.AreEqual(0f, state.YawDegrees, 0.0001f);
            Assert.AreEqual(1f, state.ScaleMultiplier, 0.0001f);
            Assert.IsFalse(state.HasChanged);
        }

        [Test]
        public void DraggingChangesOnlyThePosition()
        {
            PlacedManipulation state = NewPlaced();

            state.MoveTo(new Vector3(-1f, 0f, 2f));

            Assert.AreEqual(new Vector3(-1f, 0f, 2f), state.Position);
            Assert.AreEqual(0f, state.YawDegrees, 0.0001f);
            Assert.AreEqual(1f, state.ScaleMultiplier, 0.0001f);
            Assert.IsTrue(state.HasChanged);
        }

        [Test]
        public void TurningKeepsThePlacedFacingAsTheStart()
        {
            PlacedManipulation state = NewPlaced();

            state.RotateBy(90f);

            Assert.AreEqual(90f, state.YawDegrees, 0.0001f);
            Vector3 forward = state.Rotation * Vector3.forward;
            Vector3 expected = Quaternion.Euler(0f, 120f, 0f) * Vector3.forward;
            Assert.Greater(Vector3.Dot(forward, expected), 0.9999f);
        }

        [Test]
        public void ATurnWrapsInsteadOfGrowingForever()
        {
            PlacedManipulation state = NewPlaced();

            state.RotateBy(350f);

            Assert.LessOrEqual(Mathf.Abs(state.YawDegrees), 180f);
            Assert.AreEqual(-10f, state.YawDegrees, 0.0001f);
        }

        [Test]
        public void ResizingIsClampedAndRelativeToThePlacedSize()
        {
            PlacedManipulation state = NewPlaced();

            state.ScaleBy(1.5f);
            Assert.AreEqual(1.5f, state.ScaleMultiplier, 0.0001f);
            Assert.AreEqual(0.75f, state.LocalScale.x, 0.0001f);

            state.ScaleBy(100f);
            Assert.AreEqual(ManipulationLimits.Default.MaxScale, state.ScaleMultiplier, 0.0001f);

            state.ScaleBy(0.0001f);
            Assert.AreEqual(ManipulationLimits.Default.MinScale, state.ScaleMultiplier, 0.0001f);
        }

        [Test]
        public void ResetPutsItBackExactlyWhereItWasPlaced()
        {
            PlacedManipulation state = NewPlaced();
            state.MoveTo(new Vector3(3f, 0f, -1f));
            state.RotateBy(140f);
            state.ScaleBy(1.8f);

            state.Reset();

            Assert.AreEqual(new Vector3(0.2f, 0f, 0.4f), state.Position);
            Assert.AreEqual(0f, state.YawDegrees, 0.0001f);
            Assert.AreEqual(1f, state.ScaleMultiplier, 0.0001f);
            Assert.IsFalse(state.HasChanged);
        }

        [Test]
        public void ManipulationBeforePlacementIsIgnored()
        {
            var state = new PlacedManipulation();

            state.MoveTo(Vector3.one);
            state.RotateBy(30f);
            state.ScaleBy(2f);
            state.Reset();

            Assert.IsFalse(state.HasBase);
            Assert.AreEqual(Vector3.zero, state.Position);
            Assert.AreEqual(1f, state.ScaleMultiplier, 0.0001f);
        }

        // ---------------------------------------------------------------- gestures

        [Test]
        public void AWobbleIsNotADrag()
        {
            var start = new Vector2(100f, 100f);

            Assert.IsFalse(GestureMath.ShouldStartDrag(start, new Vector2(104f, 103f), GestureMath.DragStartPixels));
            Assert.IsTrue(GestureMath.ShouldStartDrag(start, new Vector2(130f, 100f), GestureMath.DragStartPixels));
        }

        [Test]
        public void APinchReportsHowMuchTheFingersSpread()
        {
            Assert.AreEqual(2f, GestureMath.PinchScale(100f, 200f), 0.0001f);
            Assert.AreEqual(0.5f, GestureMath.PinchScale(200f, 100f), 0.0001f);
        }

        [Test]
        public void AFingersTogetherPinchIsIgnored()
        {
            Assert.AreEqual(1f, GestureMath.PinchScale(4f, 200f), 0.0001f);
            Assert.AreEqual(1f, GestureMath.PinchScale(200f, 4f), 0.0001f);
        }

        [Test]
        public void AQuarterTurnIsNinetyDegrees()
        {
            float turn = GestureMath.TwistDegrees(new Vector2(1f, 0f), new Vector2(0f, 1f));

            Assert.AreEqual(90f, turn, 0.001f);
        }

        [Test]
        public void AShortFingerAxisHasNoDirection()
        {
            Assert.AreEqual(0f, GestureMath.TwistDegrees(new Vector2(0.01f, 0f), new Vector2(0f, 1f)), 0.0001f);
            Assert.AreEqual(0f, GestureMath.TwistDegrees(Vector2.zero, Vector2.zero), 0.0001f);
        }

        [Test]
        public void AnglesWrapIntoOneTurn()
        {
            Assert.AreEqual(-170f, GestureMath.NormaliseDegrees(190f), 0.001f);
            Assert.AreEqual(170f, GestureMath.NormaliseDegrees(-190f), 0.001f);
            Assert.AreEqual(0f, GestureMath.NormaliseDegrees(360f), 0.001f);
        }

        // ---------------------------------------------------------------- copy

        [Test]
        public void TheInteractionHintMentionsAllThreeGestures()
        {
            StringAssert.Contains("Drag", ArManipulationHints.Placed);
            StringAssert.Contains("Pinch", ArManipulationHints.Placed);
            StringAssert.Contains("Twist", ArManipulationHints.Placed);
            Assert.IsFalse(string.IsNullOrWhiteSpace(ArManipulationHints.ResetLabel));
            Assert.IsEmpty(ArManipulationHints.For(false));
        }
    }
}
