using NUnit.Framework;
using ShakaLaka.App;
using ShakaLaka.AR;
using UnityEngine;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for the AR layer's decisions. These tests do not touch AR Foundation: no
    /// session, no camera, no device. They check the rules that would otherwise only surface as a
    /// bug on a phone in a child's hands.
    /// </summary>
    public class ArPlacementTests
    {
        // ---------------------------------------------------------------- placement rules

        [Test]
        public void ATapWithNoSurfaceDoesNothing()
        {
            var rules = new PlacementRules();

            Assert.IsFalse(rules.CanPlace(false));
            Assert.IsFalse(rules.TryRecordPlacement(false));
            Assert.IsFalse(rules.HasPlaced);
        }

        [Test]
        public void TheFirstSurfaceTapPlacesAndTheSecondIsIgnored()
        {
            var rules = new PlacementRules();

            Assert.IsTrue(rules.TryRecordPlacement(true));
            Assert.IsTrue(rules.HasPlaced);

            Assert.IsFalse(rules.CanPlace(true), "a second tap must not place a second creature");
            Assert.IsFalse(rules.TryRecordPlacement(true));
        }

        [Test]
        public void RePlacingIsPossibleWhenSinglePlacementIsOff()
        {
            var rules = new PlacementRules(singlePlacement: false);

            Assert.IsTrue(rules.TryRecordPlacement(true));
            Assert.IsTrue(rules.HasPlaced);
            Assert.IsTrue(rules.TryRecordPlacement(true));
        }

        [Test]
        public void ResetAllowsAFreshPlacement()
        {
            var rules = new PlacementRules();
            rules.TryRecordPlacement(true);

            rules.Reset();

            Assert.IsFalse(rules.HasPlaced);
            Assert.IsTrue(rules.CanPlace(true));
        }

        // ---------------------------------------------------------------- orientation

        [Test]
        public void ACharacterOnTheFloorFacesTheCamera()
        {
            Quaternion surface = Quaternion.identity; // floor plane: up is +Y
            var point = Vector3.zero;
            var camera = new Vector3(0f, 1.4f, -3f);

            Quaternion rotation = PlacementOrientation.FaceCamera(surface, point, camera);

            Vector3 forward = rotation * Vector3.forward;
            Vector3 expectedForward = Vector3.ProjectOnPlane(camera - point, Vector3.up).normalized;
            Assert.Greater(Vector3.Dot(forward, expectedForward), 0.99f);
            Assert.Greater(Vector3.Dot(rotation * Vector3.up, Vector3.up), 0.99f);
        }

        [Test]
        public void ACharacterKeepsTheSurfaceUpAxis()
        {
            // A tilted floor: the character must lean with it rather than stand through it.
            Quaternion surface = Quaternion.Euler(15f, 0f, 0f);
            var camera = new Vector3(2f, 1.5f, 1f);

            Quaternion rotation = PlacementOrientation.FaceCamera(surface, Vector3.zero, camera);

            Vector3 surfaceUp = surface * Vector3.up;
            Assert.Greater(Vector3.Dot(rotation * Vector3.up, surfaceUp), 0.99f);
        }

        [Test]
        public void ACameraDirectlyAboveKeepsTheSurfaceRotation()
        {
            Quaternion surface = Quaternion.Euler(0f, 35f, 0f);

            Quaternion rotation = PlacementOrientation.FaceCamera(
                surface,
                Vector3.zero,
                new Vector3(0f, 2f, 0f));

            Assert.Greater(Mathf.Abs(Quaternion.Dot(rotation, surface)), 0.9999f);
        }

        [Test]
        public void TheForwardDirectionStaysFlatOnTheSurface()
        {
            Quaternion surface = Quaternion.identity;
            var camera = new Vector3(3f, 4f, -2f);

            Quaternion rotation = PlacementOrientation.FaceCamera(surface, Vector3.zero, camera);

            Assert.AreEqual(0f, (rotation * Vector3.forward).y, 0.0001f, "a floor creature must not tilt up");
        }

        // ---------------------------------------------------------------- copy

        [Test]
        public void EveryStatusHasFriendlyWording()
        {
            foreach (ArStatus status in System.Enum.GetValues(typeof(ArStatus)))
            {
                string text = ArStatusText.For(status);
                Assert.IsFalse(string.IsNullOrWhiteSpace(text), status + " has no instruction");
                StringAssert.DoesNotContain("Exception", text);
                StringAssert.DoesNotContain("null", text);
            }
        }

        [Test]
        public void OnlyAReadySurfaceInvitesATap()
        {
            Assert.IsTrue(ArStatusText.CanPlace(ArStatus.ReadyToPlace));

            Assert.IsFalse(ArStatusText.CanPlace(ArStatus.Searching));
            Assert.IsFalse(ArStatusText.CanPlace(ArStatus.Starting));
            Assert.IsFalse(ArStatusText.CanPlace(ArStatus.Placed));
            Assert.IsFalse(ArStatusText.CanPlace(ArStatus.Unsupported));
        }

        [Test]
        public void AnUnsupportedPhoneIsToldToFindAGrownUp()
        {
            StringAssert.Contains("grown-up", ArStatusText.For(ArStatus.Unsupported));
            StringAssert.Contains("floor", ArStatusText.For(ArStatus.Searching));
        }

        // ---------------------------------------------------------------- flow

        [Test]
        public void PreviewCanOpenPlacementAndPlacementComesBack()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Preview, AppScreenId.Placement));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Placement, AppScreenId.Preview));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Placement, AppScreenId.Home));
        }

        [Test]
        public void PlacementCannotJumpIntoProcessingOrBeEnteredEarly()
        {
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Placement, AppScreenId.Processing));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Splash, AppScreenId.Placement));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Home, AppScreenId.Placement));

            var flow = new AppFlow(AppScreenId.Preview);
            Assert.IsTrue(flow.Go(AppScreenId.Placement));
            Assert.AreEqual(AppScreenId.Placement, flow.Current);
        }
    }
}
