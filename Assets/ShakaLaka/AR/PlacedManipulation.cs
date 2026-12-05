using UnityEngine;

namespace ShakaLaka.AR
{
    /// <summary>
    /// Where a placed creature is now, expressed relative to the anchored stage it was placed on.
    /// This is the whole state of dragging, turning and resizing: a position, a turn and a scale
    /// multiplier, plus the pose to go back to. Pure C#, so "reset really resets" and "a pinch
    /// cannot shrink the creature past the limit" are testable without AR or a phone.
    ///
    /// The stage itself is never moved here. ARCore's anchor owns the stage; manipulation only
    /// changes the creature inside it, so the two never fight over the transform.
    /// </summary>
    public sealed class PlacedManipulation
    {
        private const float PositionEpsilonSqr = 0.00000001f;

        private readonly ManipulationLimits _limits;

        public PlacedManipulation()
            : this(ManipulationLimits.Default)
        {
        }

        public PlacedManipulation(ManipulationLimits limits)
        {
            _limits = limits;
        }

        /// <summary>False until <see cref="SetBase"/> has seen a placed creature.</summary>
        public bool HasBase { get; private set; }

        public Vector3 BasePosition { get; private set; }

        public Quaternion BaseRotation { get; private set; }

        public Vector3 BaseScale { get; private set; }

        /// <summary>Current position, in the anchored stage's local space.</summary>
        public Vector3 Position { get; private set; }

        /// <summary>Current turn away from the placed facing, in degrees (-180..180).</summary>
        public float YawDegrees { get; private set; }

        /// <summary>Current size as a multiple of the placed size (1 means unchanged).</summary>
        public float ScaleMultiplier { get; private set; }

        public Quaternion Rotation
        {
            get { return BaseRotation * Quaternion.Euler(0f, YawDegrees, 0f); }
        }

        public Vector3 LocalScale
        {
            get { return BaseScale * ScaleMultiplier; }
        }

        /// <summary>True when the creature is no longer exactly where it was placed.</summary>
        public bool HasChanged
        {
            get
            {
                return (Position - BasePosition).sqrMagnitude > PositionEpsilonSqr
                    || Mathf.Abs(YawDegrees) > 0.01f
                    || Mathf.Abs(ScaleMultiplier - 1f) > 0.001f;
            }
        }

        /// <summary>Remembers the pose the creature was placed in and clears every adjustment.</summary>
        public void SetBase(Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
        {
            BasePosition = localPosition;
            BaseRotation = localRotation;
            BaseScale = localScale;
            HasBase = true;
            Reset();
        }

        public void MoveTo(Vector3 localPosition)
        {
            if (!HasBase)
            {
                return;
            }

            Position = localPosition;
        }

        public void RotateTo(float yawDegrees)
        {
            if (!HasBase)
            {
                return;
            }

            YawDegrees = GestureMath.NormaliseDegrees(yawDegrees);
        }

        public void RotateBy(float degrees)
        {
            RotateTo(YawDegrees + degrees);
        }

        public void ScaleTo(float multiplier)
        {
            if (!HasBase)
            {
                return;
            }

            ScaleMultiplier = _limits.Clamp(multiplier);
        }

        public void ScaleBy(float factor)
        {
            if (!HasBase || factor <= 0f)
            {
                return;
            }

            ScaleTo(ScaleMultiplier * factor);
        }

        /// <summary>Puts the creature back exactly where and how it was placed.</summary>
        public void Reset()
        {
            Position = BasePosition;
            YawDegrees = 0f;
            ScaleMultiplier = 1f;
        }
    }
}
