namespace ShakaLaka.AR
{
    /// <summary>
    /// The two lines a child reads after the creature is on the floor. Kept beside the status
    /// wording so the copy can be reviewed and tested without a screen.
    /// </summary>
    public static class ArManipulationHints
    {
        /// <summary>Shown once the creature is placed and can be touched.</summary>
        public const string Placed =
            "Drag it with one finger. Pinch to make it bigger or smaller. Twist to turn it.";

        /// <summary>The button that undoes every move and puts the creature back.</summary>
        public const string ResetLabel = "Put it back";

        /// <summary>The hint for the current state, or an empty string before placing.</summary>
        public static string For(bool hasPlaced)
        {
            return hasPlaced ? Placed : string.Empty;
        }
    }
}
