// Shaka Laka Bhoom Bhoom - release build.
//
// IMPORTANT: this file has NOT been compiled or executed. There is no Unity
// Editor or Android toolchain in the environment where it was written.
//
// Signing secrets are read from environment variables and are never logged,
// written into this file or put on a command line:
//
//   SHAKALAKA_KEYSTORE_PATH        absolute path to the upload .keystore/.jks
//   SHAKALAKA_KEYSTORE_PASSWORD    keystore password
//   SHAKALAKA_KEY_ALIAS            key alias inside the keystore
//   SHAKALAKA_KEY_PASSWORD         password for that alias
//   SHAKALAKA_VERSION_NAME         e.g. 1.0.0
//   SHAKALAKA_VERSION_CODE         positive integer, greater than the last upload
//   SHAKALAKA_PREVIOUS_VERSION_CODE the last code uploaded (optional)
//   SHAKALAKA_PRIVACY_POLICY_URL   public HTTPS policy page
//   SHAKALAKA_CONTACT_EMAIL        real contact shown in the policy
//
// Unity keeps the keystore path and passwords in ProjectSettings while a build
// runs. This script clears them again in a finally block and saves, so they do
// not remain on disk. Always run `git diff ProjectSettings` before committing
// after a release build; nothing secret should appear.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShakaLaka.Characters;
using ShakaLaka.Release;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShakaLaka.Editor
{
    public static class ReleaseBuild
    {
        private const string Menu = "Shaka Laka/Release/";
        private const string CatalogPath = "Assets/StreamingAssets/Characters/catalog.json";

        // ---------------------------------------------------------------- settings

        [MenuItem(Menu + "Apply Release Player Settings")]
        public static void ApplyReleasePlayerSettings()
        {
            string versionName = Env(ReleaseSigning.VersionNameVariable, CurrentVersionName());
            string versionCodeText = Env(ReleaseSigning.VersionCodeVariable, string.Empty);
            int versionCode = ReleaseVersion.ParseVersionCode(versionCodeText);
            if (versionCode < 1)
            {
                versionCode = PlayerSettings.Android.bundleVersionCode > 0
                    ? PlayerSettings.Android.bundleVersionCode
                    : ReleaseIdentity.DefaultVersionCode;
            }

            int previous = ReleaseVersion.ParseVersionCode(
                Env(ReleaseSigning.PreviousVersionCodeVariable, string.Empty));
            previous = previous < 1 ? 0 : previous;

            if (!ReleaseVersion.IsValidVersionName(versionName))
            {
                Debug.LogError("[Shaka Laka] Refusing to apply settings: version name \"" +
                    versionName + "\" is not valid.");
                return;
            }

            if (!ReleaseVersion.IsValidVersionCode(versionCode, previous))
            {
                Debug.LogError("[Shaka Laka] Refusing to apply settings: version code " +
                    versionCode + " is not greater than the previous " + previous + ".");
                return;
            }

            PlayerSettings.companyName = ReleaseIdentity.CompanyName;
            PlayerSettings.productName = ReleaseIdentity.ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ReleaseIdentity.ApplicationId);
            PlayerSettings.bundleVersion = versionName.Trim();
            PlayerSettings.Android.bundleVersionCode = versionCode;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3,
            });
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            // A store build is never a development build and is always an app bundle.
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.buildAppBundle = true;

            // The path and alias are not secrets. Passwords stay in the environment until the
            // build itself, and are cleared afterwards.
            string keystore = Env(ReleaseSigning.KeystorePathVariable, string.Empty);
            string alias = Env(ReleaseSigning.KeyAliasVariable, string.Empty);
            if (!string.IsNullOrWhiteSpace(keystore) && !string.IsNullOrWhiteSpace(alias))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore.Trim();
                PlayerSettings.Android.keyaliasName = alias.Trim();
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[Shaka Laka] No keystore path/alias in the environment: settings " +
                    "were applied without signing. Set the signing variables before building.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Shaka Laka] Release player settings applied for " + versionName +
                " (" + versionCode + ").");
        }

        // ---------------------------------------------------------------- validation

        [MenuItem(Menu + "Validate Release Setup")]
        public static void ValidateReleaseSetup()
        {
            ReleaseFacts facts = GatherFacts();
            string report = ReleaseReadiness.Report(facts);

            IReadOnlyList<string> listingProblems = StoreListing.Validate();
            if (listingProblems.Count > 0)
            {
                report += "\nStore listing problems:\n";
                foreach (string problem in listingProblems)
                {
                    report += "  [!!] " + problem + "\n";
                }
            }

            if (File.Exists(ReleaseIdentity.PrivacyPolicyPath))
            {
                string policy = File.ReadAllText(ReleaseIdentity.PrivacyPolicyPath);
                IReadOnlyList<string> missing = PrivacyPolicy.MissingDisclosures(policy);
                if (missing.Count > 0)
                {
                    report += "\nThe privacy policy is missing topics: " +
                        string.Join(", ", missing) + "\n";
                }
            }

            if (ReleaseReadiness.CanBuild(facts) && listingProblems.Count == 0)
            {
                Debug.Log(report);
            }
            else
            {
                Debug.LogError(report);
            }
        }

        // ---------------------------------------------------------------- build

        [MenuItem(Menu + "Build Signed App Bundle")]
        public static void BuildSignedAppBundle()
        {
            ReleaseFacts facts = GatherFacts();
            if (!ReleaseReadiness.CanBuild(facts))
            {
                Debug.LogError(ReleaseReadiness.Report(facts));
                return;
            }

            string keystore = Env(ReleaseSigning.KeystorePathVariable, string.Empty);
            string keystorePassword = Env(ReleaseSigning.KeystorePasswordVariable, string.Empty);
            string alias = Env(ReleaseSigning.KeyAliasVariable, string.Empty);
            string keyPassword = Env(ReleaseSigning.KeyPasswordVariable, string.Empty);

            string output = Path.Combine(
                ReleaseIdentity.BuildFolder,
                ReleaseIdentity.BundleFileName(PlayerSettings.bundleVersion));
            Directory.CreateDirectory(ReleaseIdentity.BuildFolder);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            bool succeeded = false;
            try
            {
                ApplySigningForBuild(keystore, keystorePassword, alias, keyPassword);

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report != null ? report.summary : default(BuildSummary);

                if (report != null && summary.result == BuildResult.Succeeded)
                {
                    succeeded = true;
                    Debug.Log("[Shaka Laka] Signed bundle written to " + output + " (" +
                        (summary.totalSize / (1024 * 1024)) + " MB, " +
                        summary.totalErrors + " errors). Upload with Play App Signing enabled.");
                }
                else
                {
                    Debug.LogError("[Shaka Laka] Build did not succeed: " +
                        (report != null ? summary.result.ToString() : "no build report") +
                        ", " + (report != null ? summary.totalErrors : 0) + " errors. See the log above.");
                }
            }
            catch (Exception exception)
            {
                // Never include paths or secret values in the message beyond the exception type.
                Debug.LogError("[Shaka Laka] Build failed before it started: " +
                    exception.GetType().Name + ": " + exception.Message);
            }
            finally
            {
                ClearSigningSecrets();
            }

            if (!succeeded)
            {
                Debug.LogError("[Shaka Laka] No uploadable bundle was produced.");
            }
        }

        private static void ApplySigningForBuild(
            string keystore,
            string keystorePassword,
            string alias,
            string keyPassword)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore.Trim();
            PlayerSettings.Android.keystorePass = keystorePassword;
            PlayerSettings.Android.keyaliasName = alias.Trim();
            PlayerSettings.Android.keyaliasPass = keyPassword;
        }

        /// <summary>
        /// Removes the passwords (and the path and alias) from PlayerSettings as soon as the build
        /// ends, so they are not left in a generated settings file on disk.
        /// </summary>
        private static void ClearSigningSecrets()
        {
            PlayerSettings.Android.keystorePass = string.Empty;
            PlayerSettings.Android.keyaliasPass = string.Empty;
            PlayerSettings.Android.keystoreName = string.Empty;
            PlayerSettings.Android.keyaliasName = string.Empty;
            PlayerSettings.Android.useCustomKeystore = false;
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- documents

        [MenuItem(Menu + "Export Privacy Policy and Store Listing")]
        public static void ExportDocuments()
        {
            string contact = Env(ReleaseSigning.ContactEmailVariable, PrivacyPolicy.ContactPlaceholder);
            string url = Env(ReleaseSigning.PrivacyPolicyUrlVariable, PrivacyPolicy.PolicyUrlPlaceholder);
            string date = DateTime.UtcNow.ToString("yyyy-MM-dd");

            Directory.CreateDirectory(Path.GetDirectoryName(ReleaseIdentity.PrivacyPolicyPath));
            File.WriteAllText(
                ReleaseIdentity.PrivacyPolicyPath,
                PrivacyPolicy.Build(contact, date, url));
            File.WriteAllText(ReleaseIdentity.StoreListingPath, StoreListing.ToMarkdown());
            AssetDatabase.Refresh();

            Debug.Log("[Shaka Laka] Exported " + ReleaseIdentity.PrivacyPolicyPath + " and " +
                ReleaseIdentity.StoreListingPath + ". Host the policy at a public HTTPS address " +
                "before submitting.");
        }

        // ---------------------------------------------------------------- facts

        private static ReleaseFacts GatherFacts()
        {
            string keystore = Env(ReleaseSigning.KeystorePathVariable, string.Empty);
            string keystorePassword = Env(ReleaseSigning.KeystorePasswordVariable, string.Empty);
            string alias = Env(ReleaseSigning.KeyAliasVariable, string.Empty);
            string keyPassword = Env(ReleaseSigning.KeyPasswordVariable, string.Empty);

            return new ReleaseFacts
            {
                VersionName = PlayerSettings.bundleVersion,
                VersionCode = PlayerSettings.Android.bundleVersionCode,
                PreviousVersionCode = ReleaseVersion.ParseVersionCode(
                    Env(ReleaseSigning.PreviousVersionCodeVariable, string.Empty)),
                AppSceneExists = File.Exists(ReleaseIdentity.AppScenePath),
                AppSceneInBuildSettings = EditorBuildSettings.scenes.Any(
                    scene => scene.enabled && scene.path == ReleaseIdentity.AppScenePath),
                AndroidBuildTargetInstalled = BuildPipeline.IsBuildTargetSupported(
                    BuildTargetGroup.Android, BuildTarget.Android),
                DevelopmentBuild = EditorUserBuildSettings.development,
                UsesIl2Cpp = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)
                    == ScriptingImplementation.IL2CPP,
                Arm64 = (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64)
                    == AndroidArchitecture.ARM64,
                SupportsMinimumApi = (int)PlayerSettings.Android.minSdkVersion
                    >= ReleaseIdentity.MinimumAndroidApi,
                BuildsAppBundle = EditorUserBuildSettings.buildAppBundle,
                UsesCustomKeystore = PlayerSettings.Android.useCustomKeystore,
                KeystoreFileExists = !string.IsNullOrWhiteSpace(keystore) && File.Exists(keystore),
                SigningDetailsComplete = ReleaseSigning.IsComplete(
                    keystore, keystorePassword, alias, keyPassword),
                CatalogCharacterCount = CountCatalogCharacters(),
                PrivacyPolicyUrl = Env(ReleaseSigning.PrivacyPolicyUrlVariable, string.Empty),
                ContactEmail = Env(ReleaseSigning.ContactEmailVariable, string.Empty),

                // The shipped default helper address is plain HTTP, so a release can send a
                // drawing in the clear until a grown-up sets an HTTPS address. This stays a
                // warning so the decision is visible rather than silent.
                UsesCleartextHttp = true,
            };
        }

        private static int CountCatalogCharacters()
        {
            try
            {
                if (!File.Exists(CatalogPath))
                {
                    return 0;
                }

                CharacterCatalog catalog = CharacterCatalog.Parse(File.ReadAllText(CatalogPath));
                return catalog.Count;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static string CurrentVersionName()
        {
            return ReleaseVersion.IsValidVersionName(PlayerSettings.bundleVersion)
                ? PlayerSettings.bundleVersion
                : ReleaseIdentity.DefaultVersionName;
        }

        private static string Env(string name, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}
