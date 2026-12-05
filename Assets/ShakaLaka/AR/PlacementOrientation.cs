using UnityEngine;

namespace ShakaLaka.AR
{
    /// <summary>
    /// Turns a plane hit into a standing pose. A floor hit only tells us which way is up, so the
    /// character is turned to face the child, with its feet on the surface. Pure maths, so it can
    /// be tested in EditMode without AR.
    /// </summary>
    public static class PlacementOrientation
    {
        /// <summary>Below this squared length the camera is treated as directly overhead.</summary>
        private const float MinimumDirectionSqrMagnitude = 0.0001f;

        /// <summary>
        /// Returns a rotation whose up axis follows the surface normal and whose forward axis
        /// (the character's front, local +Z) points towards the camera, flattened onto the surface.
        /// If the camera sits straight above the point, the surface rotation is kept unchanged.
        /// </summary>
        public static Quaternion FaceCamera(
            Quaternion surfaceRotation,
            Vector3 surfacePoint,
            Vector3 cameraPosition)
        {
            Vector3 up = surfaceRotation * Vector3.up;
            if (up.sqrMagnitude < MinimumDirectionSqrMagnitude)
            {
                return surfaceRotation;
            }

            up.Normalize();

            Vector3 forward = Vector3.ProjectOnPlane(cameraPosition - surfacePoint, up);
            if (forward.sqrMagnitude < MinimumDirectionSqrMagnitude)
            {
                // Straight above the spot: there is no meaningful "towards the child".
                return surfaceRotation;
            }

            forward.Normalize();
            return Quaternion.LookRotation(forward, up);
        }
    }
}
