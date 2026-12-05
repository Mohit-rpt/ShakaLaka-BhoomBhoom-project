using System.IO;
using System.Linq;
using ShakaLaka.App;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShakaLaka.Editor
{
    /// <summary>
    /// Creates the Phase 4 scene from code: a camera, a light, an EventSystem and one GameObject
    /// with <see cref="AppRoot"/>. Every screen is built at runtime, so the scene file stays tiny
    /// and reviewable.
    /// </summary>
    public static class AppSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/App.unity";

        [MenuItem("Shaka Laka/Scenes/Create App Scene")]
        public static void CreateAppScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = AppUi.Background;
                camera.transform.position = new Vector3(0f, 0f, -10f);
            }

            var light = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            }

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var app = new GameObject("App");
            app.AddComponent<AppRoot>();

            // The AR rig ships switched off and is only started from the preview screen, so the
            // camera is never held while the child draws.
            ArSceneBuilder.BuildRig(app.transform);

            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[Shaka Laka] Created app scene at " + ScenePath);
        }

        [MenuItem("Shaka Laka/Scenes/Open App Scene")]
        public static void OpenAppScene()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogWarning("[Shaka Laka] No app scene yet. Use Shaka Laka > Scenes > Create App Scene.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(scene => scene.path == scenePath))
            {
                return;
            }

            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
