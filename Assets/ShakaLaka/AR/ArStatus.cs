using System;

namespace ShakaLaka.AR
{
    /// <summary>
    /// What the placement layer is doing right now, in terms a child can act on. The enum is kept
    /// free of AR Foundation types so the wording can be unit tested without a device.
    /// </summary>
    public enum ArStatus
    {
        /// <summary>The camera has not started yet.</summary>
        NotStarted = 0,

        /// <summary>ARCore is starting the camera or the session is initialising.</summary>
        Starting = 1,

        /// <summary>The session is tracking, but no floor has been found under the aim point.</summary>
        Searching = 2,

        /// <summary>A surface is under the aim point and a tap will place the creature.</summary>
        ReadyToPlace = 3,

        /// <summary>The creature is placed and anchored.</summary>
        Placed = 4,

        /// <summary>The session is running but has lost tracking of the room.</summary>
        TrackingLost = 5,

        /// <summary>This device or build cannot run AR (unsupported, or ARCore needs installing).</summary>
        Unsupported = 6,

        /// <summary>The AR components are not present, so nothing can be placed.</summary>
        Unavailable = 7
    }

    /// <summary>
    /// One short, friendly sentence per status. Kept separate from the controller so the copy is
    /// reviewable and testable, and so no screen has to invent its own wording.
    /// </summary>
    public static class ArStatusText
    {
        public static string For(ArStatus status)
        {
            switch (status)
            {
                case ArStatus.NotStarted:
                    return "Getting the camera ready.";

                case ArStatus.Starting:
                    return "Starting the camera. Hold still for a moment.";

                case ArStatus.Searching:
                    return "Move your phone slowly so we can find the floor.";

                case ArStatus.ReadyToPlace:
                    return "Tap the floor where your creature should stand.";

                case ArStatus.Placed:
                    return "There it is! Walk around to see it from every side.";

                case ArStatus.TrackingLost:
                    return "I lost track of the room. Point the phone at the floor again.";

                case ArStatus.Unsupported:
                    return "This phone cannot show things in the room. Ask a grown-up to check the AR setup.";

                case ArStatus.Unavailable:
                    return "The AR camera is not set up in this scene. Ask a grown-up to rebuild the scene.";

                default:
                    return "Move your phone slowly over the floor.";
            }
        }

        /// <summary>True when a tap can actually place the creature right now.</summary>
        public static bool CanPlace(ArStatus status)
        {
            return status == ArStatus.ReadyToPlace;
        }

        public static string Describe(ArStatus status)
        {
            return Enum.IsDefined(typeof(ArStatus), status) ? For(status) : For(ArStatus.Searching);
        }
    }
}
