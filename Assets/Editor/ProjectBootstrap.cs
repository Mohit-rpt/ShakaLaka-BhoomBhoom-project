// Shaka Laka Bhoom Bhoom - Editor bootstrap.
//
// IMPORTANT: this file has NOT been compiled or executed. There is no Unity
// Editor in the environment where it was written. It is verified by inspection
// only. Open the project in Unity 6000.3.29f1 (Unity 6.3 LTS) and check the
// Console for errors before relying on it.
//
// What it does:
//   * On first open, applies the Android player settings the project needs
//     (bundle identifier, IL2CPP + ARM64/ARMv7, min SDK 25, Vulkan/GLES3,
//     linear color space, portrait, internet permission).
//   * Exposes "Shaka Laka > Apply Android Player Settings" to re-apply them.
//   * Exposes "Shaka Laka > Validate Environment" which reports whether the
//     Android build target and the Android SDK/NDK/JDK paths are present.
//
// It deliberately does NOT try to guess or download an SDK/NDK/JDK, and it does
// not switch the active build target automatically (that can trigger a long
// asset reimport on first open); use the menu item when you are ready.

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShakaLaka.Editor
{
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        private const string CompanyName = "Shaka Laka";
        private const string ProductName = "Shaka Laka Bhoom Bhoom";
        private const string AndroidApplicationId = "com.shakalaka.bhoombhoom";
        private const string ConfiguredOnceKey = "ShakaLaka.ProjectBootstrap.ConfiguredOnce";

        private static readonly GraphicsDeviceType[] AndroidGraphicsApis =
        {
            GraphicsDeviceType.Vulkan,
            GraphicsDeviceType.OpenGLES3
        };

        static ProjectBootstrap()
        {
            // Delay so the editor is fully initialised before touching settings.
            EditorApplication.delayCall += ConfigureOnceOnFirstOpen;
        }

        private static void ConfigureOnceOnFirstOpen()
        {
            bool alreadyConfigured = EditorPrefs.GetBool(ConfiguredOnceKey, false);
            if (alreadyConfigured)
            {
                return;
            }

            // Only act when the project still carries Unity's default identity,
            // so we never stomp settings the user has already customised.
            bool looksUntouched =
                string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)) ||
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == "com.DefaultCompany.ShakaLaka";

            if (!looksUntouched && string.Equals(PlayerSettings.companyName, CompanyName, StringComparison.Ordinal))
            {
                EditorPrefs.SetBool(ConfiguredOnceKey, true);
                return;
            }

            ApplyAndroidPlayerSettings();
            EditorPrefs.SetBool(ConfiguredOnceKey, true);
        }

        [MenuItem("Shaka Laka/Apply Android Player Settings")]
        public static void ApplyAndroidPlayerSettings()
        {
            try
            {
                PlayerSettings.companyName = CompanyName;
                PlayerSettings.productName = ProductName;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidApplicationId);

                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures =
                    AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

                PlayerSettings.colorSpace = ColorSpace.Linear;

                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, AndroidGraphicsApis);

                PlayerSettings.Android.forceInternetPermission = true;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

                AssetDatabase.SaveAssets();
                Debug.Log("[Shaka Laka] Android player settings applied.");
            }
            catch (Exception e)
            {
                Debug.LogError("[Shaka Laka] Failed to apply Android player settings: " + e);
            }
        }

        [MenuItem("Shaka Laka/Validate Environment")]
        public static void ValidateEnvironment()
        {
            var lines = new List<string>();
            bool ok = true;

            bool androidSupported = BuildPipeline.IsBuildTargetSupported(
                BuildTargetGroup.Android, BuildTarget.Android);
            lines.Add(Step(
                "Android build target installed (SDK/NDK/JDK module)",
                androidSupported,
                androidSupported ? "supported" : "NOT supported - install the Android module via Unity Hub"));
            ok &= androidSupported;

            string sdkRoot = EditorPrefs.GetString("AndroidSdkRoot", string.Empty);
            bool sdkOk = !string.IsNullOrEmpty(sdkRoot) && System.IO.Directory.Exists(sdkRoot);
            lines.Add(Step("Android SDK root", sdkOk, Compact(sdkRoot)));
            ok &= sdkOk;

            string ndkRoot = EditorPrefs.GetString("AndroidNdkRoot", string.Empty);
            bool ndkOk = !string.IsNullOrEmpty(ndkRoot) && System.IO.Directory.Exists(ndkRoot);
            lines.Add(Step("Android NDK root", ndkOk, Compact(ndkRoot)));
            ok &= ndkOk;

            string jdkPath = EditorPrefs.GetString("JdkPath", string.Empty);
            bool jdkOk = !string.IsNullOrEmpty(jdkPath) && System.IO.Directory.Exists(jdkPath);
            lines.Add(Step("JDK path", jdkOk, Compact(jdkPath)));
            ok &= jdkOk;

#if !UNITY_6000_3_OR_NEWER
            lines.Add(Step("Unity 6000.3 (6.3 LTS)", false, Application.unityVersion));
            ok = false;
#else
            lines.Add(Step("Unity 6000.3 (6.3 LTS)", true, Application.unityVersion));
#endif

            var report = "[Shaka Laka] Environment check\n" + string.Join("\n", lines);
            if (ok)
            {
                Debug.Log(report);
            }
            else
            {
                Debug.LogWarning(report);
            }
        }

        private static string Compact(string path)
        {
            return string.IsNullOrEmpty(path) ? "(not set)" : path;
        }

        private static string Step(string label, bool passes, string detail)
        {
            return ((passes ? "  [ok]  " : "  [??]  ") + label + ": " + detail);
        }
    }
}
