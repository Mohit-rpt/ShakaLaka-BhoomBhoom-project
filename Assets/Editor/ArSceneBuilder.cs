using System;
using ShakaLaka.AR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

namespace ShakaLaka.Editor
{
    /// <summary>
    /// Builds the Phase 5 AR rig from code so the committed scene stays tiny, and turns on the
    /// ARCore XR loader for Android. Both are needed before placement can work on a phone.
    /// None of this can be verified without a real ARCore device.
    /// </summary>
    public static class ArSceneBuilder
    {
        public const string RigName = "AR Rig";
        private const string ArCoreLoaderType = "UnityEngine.XR.ARCore.ARCoreLoader";

        [MenuItem("Shaka Laka/AR/Add AR Rig to Open Scene")]
        public static void AddRigToOpenScene()
        {
            if (FindRig() != null)
            {
                Debug.Log("[Shaka Laka] This scene already has an AR rig.");
                return;
            }

            BuildRig(null);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Shaka Laka] Added an AR rig. The app switches it on when the child taps \"Put it in your room\".");
        }

        [MenuItem("Shaka Laka/AR/Enable ARCore Loader")]
        public static void EnableArCoreLoader()
        {
            try
            {
                XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
                if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out buildTargetSettings) ||
                    buildTargetSettings == null)
                {
                    Debug.LogWarning(
                        "[Shaka Laka] XR Plug-in Management settings do not exist yet. Open " +
                        "Project Settings > XR Plug-in Management and enable ARCore for Android.");
                    return;
                }

                XRGeneralSettings android = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
                if (android == null || android.Manager == null)
                {
                    Debug.LogWarning(
                        "[Shaka Laka] No Android XR settings found. Enable ARCore for Android in " +
                        "Project Settings > XR Plug-in Management.");
                    return;
                }

                if (XRPackageMetadataStore.AssignLoader(android.Manager, ArCoreLoaderType, BuildTargetGroup.Android))
                {
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Shaka Laka] ARCore loader enabled for Android.");
                }
                else
                {
                    Debug.LogWarning(
                        "[Shaka Laka] Could not enable the ARCore loader automatically. Enable it by hand in " +
                        "Project Settings > XR Plug-in Management > Android.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Shaka Laka] Enabling the ARCore loader failed (" + exception.Message +
                    "). Enable it by hand in Project Settings > XR Plug-in Management > Android.");
            }
        }

        /// <summary>
        /// Creates the inactive rig: AR session, XR origin with the AR camera, plane tracking,
        /// raycasts and anchors, plus the placement and interaction controllers. Inactive on
        /// purpose: ARCore must not hold the camera while the child is drawing.
        /// </summary>
        public static GameObject BuildRig(Transform parent)
        {
            ArPlacementController existing = FindRig();
            if (existing != null)
            {
                return existing.gameObject;
            }

            var rig = new GameObject(RigName);
            if (parent != null)
            {
                rig.transform.SetParent(parent, false);
            }

            var controller = rig.AddComponent<ArPlacementController>();

            // Phase 6: gestures on the placed creature. Added here so the rig stays one object and
            // the app does not have to build the interaction layer itself.
            var interaction = rig.AddComponent<ArManipulationController>();

            var session = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            session.transform.SetParent(rig.transform, false);

            var originGo = new GameObject(
                "XR Origin",
                typeof(ARRaycastManager),
                typeof(ARPlaneManager),
                typeof(ARAnchorManager));
            originGo.transform.SetParent(rig.transform, false);

            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);

            var cameraGo = new GameObject("AR Camera");
            cameraGo.transform.SetParent(offset.transform, false);
            cameraGo.tag = "MainCamera";

            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 25f;

            cameraGo.AddComponent<AudioListener>();
            cameraGo.AddComponent<ARCameraManager>();
            cameraGo.AddComponent<ARCameraBackground>();

            // Added after the camera exists so XROrigin never wakes up without one.
            var origin = originGo.AddComponent<XROrigin>();
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = offset;

            EnableArCoreLoader();

            rig.SetActive(false);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(interaction);
            return rig;
        }

        /// <summary>Finds the rig even while it is switched off, which is its normal state.</summary>
        public static ArPlacementController FindRig()
        {
            return UnityEngine.Object.FindFirstObjectByType<ArPlacementController>(FindObjectsInactive.Include);
        }
    }
}
