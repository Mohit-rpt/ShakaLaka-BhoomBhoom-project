namespace ShakaLaka.Release
{
    /// <summary>
    /// The constant identity of the shipped app. Keeping it in one place means the build script,
    /// the store listing and the privacy policy cannot disagree about what is being released.
    /// </summary>
    public static class ReleaseIdentity
    {
        public const string ApplicationId = "com.shakalaka.bhoombhoom";
        public const string CompanyName = "Shaka Laka";
        public const string ProductName = "Shaka Laka Bhoom Bhoom";

        public const string DefaultVersionName = "1.0.0";

        /// <summary>Google Play refuses a version code that is not greater than the last upload.</summary>
        public const int DefaultVersionCode = 1;

        public const int MinimumAndroidApi = 25;

        public const string AppScenePath = "Assets/Scenes/App.unity";
        public const string BuildFolder = "Builds/Android";
        public const string PrivacyPolicyPath = "docs/PRIVACY_POLICY.md";
        public const string StoreListingPath = "docs/STORE_LISTING.md";

        /// <summary>The file name in the build folder. Never a signed artefact that already exists.</summary>
        public static string BundleFileName(string versionName)
        {
            string safe = string.IsNullOrWhiteSpace(versionName)
                ? DefaultVersionName
                : versionName.Trim();
            return "ShakaLaka-BhoomBhoom-" + safe + ".aab";
        }
    }
}
