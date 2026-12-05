using UnityEngine;

namespace ShakaLaka.AR
{
    /// <summary>
    /// The arithmetic behind one-finger dragging, two-finger pinching and twisting. Kept free of
    /// AR Foundation, touch input and MonoBehaviour so every rule can be tested in EditMode:
    /// "a tiny pinch is ignored", "a quarter turn is 90 degrees", "a wobble is not a drag".
    /// </summary>
    public static class GestureMath
    {
        /// <summary>How far a finger must travel before it counts as a drag, in screen pixels.</summary>
        public const float DragStartPixels = 16f;

        /// <summary>Below this finger separation a pinch ratio is meaningless, so it is ignored.</summary>
        public const float MinimumPinchDistance = 24f;

        private const float MinimumAxisSqrMagnitude = 0.0001f;

        /// <summary>
        /// True once a finger has moved far enough from where it landed. Without this, every tap
        /// nudges the creature a few pixels.
        /// </summary>
        public static bool ShouldStartDrag(Vector2 start, Vector2 current, float thresholdPixels)
        {
            if (thresholdPixels < 0f)
            {
                thresholdPixels = 0f;
            }

            return (current - start).sqrMagnitude >= thresholdPixels * thresholdPixels;
        }

        /// <summary>
        /// How much a pinch has grown since it started (1 means unchanged). Returns 1 when either
        /// measurement is too small to trust, so two fingers landing together cannot jump the scale.
        /// </summary>
        public static float PinchScale(float startDistance, float currentDistance)
        {
            if (startDistance < MinimumPinchDistance || currentDistance < MinimumPinchDistance)
            {
                return 1f;
            }

            return currentDistance / startDistance;
        }

        /// <summary>
        /// The signed turn between two two-finger axis vectors, in degrees: positive is clockwise
        /// on screen. Returns 0 when either axis is too short to have a direction.
        /// </summary>
        public static float TwistDegrees(Vector2 startAxis, Vector2 currentAxis)
        {
            if (startAxis.sqrMagnitude <= MinimumAxisSqrMagnitude ||
                currentAxis.sqrMagnitude <= MinimumAxisSqrMagnitude)
            {
                return 0f;
            }

            return NormaliseDegrees(Vector2.SignedAngle(startAxis, currentAxis));
        }

        /// <summary>Wraps any angle into -180..180 so the stored turn never grows without bound.</summary>
        public static float NormaliseDegrees(float degrees)
        {
            return Mathf.Repeat(degrees + 180f, 360f) - 180f;
        }
    }
}
