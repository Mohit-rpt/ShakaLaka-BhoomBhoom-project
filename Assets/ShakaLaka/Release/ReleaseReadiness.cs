using System.Collections.Generic;
using System.Text;

namespace ShakaLaka.Release
{
    public enum ReleaseIssueLevel
    {
        /// <summary>Must be fixed before a store upload.</summary>
        Error = 0,

        /// <summary>Worth fixing, or a deliberate decision to record.</summary>
        Warning = 1
    }

    public sealed class ReleaseIssue
    {
        public ReleaseIssue(ReleaseIssueLevel level, string message)
        {
            Level = level;
            Message = message;
        }

        public ReleaseIssueLevel Level { get; private set; }

        public string Message { get; private set; }

        public override string ToString()
        {
            return (Level == ReleaseIssueLevel.Error ? "ERROR: " : "warning: ") + Message;
        }
    }

    /// <summary>
    /// Everything the release check needs to know, gathered by the Editor script. Keeping it a
    /// plain value means the rules are testable in EditMode without a build target or a keystore.
    /// </summary>
    public sealed class ReleaseFacts
    {
        public string VersionName;
        public int VersionCode;
        public int PreviousVersionCode;
        public bool AppSceneExists;
        public bool AppSceneInBuildSettings;
        public bool AndroidBuildTargetInstalled;
        public bool DevelopmentBuild;
        public bool UsesIl2Cpp;
        public bool Arm64;
        public bool SupportsMinimumApi;
        public bool BuildsAppBundle;
        public bool UsesCustomKeystore;
        public bool KeystoreFileExists;
        public bool SigningDetailsComplete;
        public int CatalogCharacterCount;
        public string PrivacyPolicyUrl;
        public string ContactEmail;
        public bool UsesCleartextHttp;
    }

    /// <summary>
    /// The release gate. Every reason a store upload would be rejected, or would quietly behave
    /// differently from the tested configuration, becomes an explicit error with a fix. Warnings
    /// are things a person can choose to accept (an empty catalog, a plain-HTTP helper).
    /// </summary>
    public static class ReleaseReadiness
    {
        public static IReadOnlyList<ReleaseIssue> Evaluate(ReleaseFacts facts)
        {
            var issues = new List<ReleaseIssue>();
            if (facts == null)
            {
                issues.Add(Error("Release facts are missing."));
                return issues;
            }

            if (!ReleaseVersion.IsValidVersionName(facts.VersionName))
            {
                issues.Add(Error("Version name \"" + (facts.VersionName ?? string.Empty) +
                    "\" is not a store version. Use one to three numbers such as 1.0.0."));
            }

            if (!ReleaseVersion.IsValidVersionCode(facts.VersionCode, facts.PreviousVersionCode))
            {
                issues.Add(Error("Version code " + ReleaseVersion.Describe(facts.VersionCode) +
                    " must be between 1 and " + ReleaseVersion.MaximumVersionCode +
                    " and greater than the previous upload (" +
                    ReleaseVersion.Describe(facts.PreviousVersionCode) + ")."));
            }

            if (!facts.AppSceneExists)
            {
                issues.Add(Error("The App scene is missing. Create it with Shaka Laka > Scenes > Create App Scene."));
            }
            else if (!facts.AppSceneInBuildSettings)
            {
                issues.Add(Error("The App scene is not in Build Settings, so the built app would open empty."));
            }

            if (!facts.AndroidBuildTargetInstalled)
            {
                issues.Add(Error("The Android build module is not installed. Add it in Unity Hub."));
            }

            if (facts.DevelopmentBuild)
            {
                issues.Add(Error("Development Build is on. A store build must not include the profiler or debug symbols."));
            }

            if (!facts.UsesIl2Cpp)
            {
                issues.Add(Error("Scripting backend is Mono. Android release builds must use IL2CPP."));
            }

            if (!facts.Arm64)
            {
                issues.Add(Error("ARM64 is not enabled. Google Play requires a 64-bit build."));
            }

            if (!facts.SupportsMinimumApi)
            {
                issues.Add(Error("The minimum Android API is below " + ReleaseIdentity.MinimumAndroidApi + "."));
            }

            if (!facts.BuildsAppBundle)
            {
                issues.Add(Error("The build is not set to produce an Android App Bundle (.aab)."));
            }

            if (!facts.UsesCustomKeystore)
            {
                issues.Add(Error("The upload keystore is not configured. Set the signing variables before building."));
            }
            else if (!facts.KeystoreFileExists)
            {
                issues.Add(Error("The keystore file named by " + ReleaseSigning.KeystorePathVariable + " does not exist."));
            }

            if (!facts.SigningDetailsComplete)
            {
                issues.Add(Error("Signing details are incomplete. The keystore path, keystore " +
                    "password, key alias and key password must all be set (values are never printed)."));
            }

            if (!ReleaseSigning.IsPublicPolicyUrl(facts.PrivacyPolicyUrl))
            {
                issues.Add(Error("A public HTTPS privacy policy URL is required. Set " +
                    ReleaseSigning.PrivacyPolicyUrlVariable + "."));
            }

            if (PrivacyPolicy.IsPlaceholderContact(facts.ContactEmail))
            {
                issues.Add(Error("The privacy policy still uses a placeholder contact. Set " +
                    ReleaseSigning.ContactEmailVariable + "."));
            }

            if (facts.CatalogCharacterCount <= 0)
            {
                issues.Add(Warning("The catalog has no characters, so every recognition answers 422 and no creature can appear."));
            }

            if (facts.UsesCleartextHttp)
            {
                issues.Add(Warning("Recognition may use plain HTTP. Use an HTTPS helper address for a release so drawings are not sent in the clear."));
            }

            return issues;
        }

        public static bool CanBuild(ReleaseFacts facts)
        {
            foreach (ReleaseIssue issue in Evaluate(facts))
            {
                if (issue.Level == ReleaseIssueLevel.Error)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>A console-ready report: one line per issue, then a clear verdict.</summary>
        public static string Report(ReleaseFacts facts)
        {
            IReadOnlyList<ReleaseIssue> issues = Evaluate(facts);
            var text = new StringBuilder();
            text.Append("[Shaka Laka] Release check\n");

            if (issues.Count == 0)
            {
                text.Append("  [ok] all release checks passed\n");
            }
            else
            {
                foreach (ReleaseIssue issue in issues)
                {
                    text.Append(issue.Level == ReleaseIssueLevel.Error ? "  [!!] " : "  [??] ");
                    text.Append(issue.Message);
                    text.Append('\n');
                }
            }

            text.Append(CanBuild(facts)
                ? "Verdict: ready to build a signed bundle."
                : "Verdict: NOT ready. Fix the errors above.");
            return text.ToString();
        }

        private static ReleaseIssue Error(string message)
        {
            return new ReleaseIssue(ReleaseIssueLevel.Error, message);
        }

        private static ReleaseIssue Warning(string message)
        {
            return new ReleaseIssue(ReleaseIssueLevel.Warning, message);
        }
    }
}
