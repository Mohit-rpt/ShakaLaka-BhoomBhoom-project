namespace ShakaLaka.Core
{
    /// <summary>
    /// The one place the drawing-helper address defaults live. Recognition and the settings
    /// screen both read these, so changing a default cannot leave the two disagreeing.
    /// </summary>
    public static class BackendDefaults
    {
        public const string PlayerPrefsKey = "shakalaka.ai.backend-url";

        /// <summary>The Android emulator's alias for the host machine.</summary>
        public const string BaseUrl = "http://10.0.2.2:8080";
    }
}
