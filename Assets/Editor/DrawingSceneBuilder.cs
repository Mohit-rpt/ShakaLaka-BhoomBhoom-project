using System.IO;
using System.Linq;
using ShakaLaka.Drawing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShakaLaka.Editor
{
    /// <summary>
    /// Creates the Phase 1 scene from code instead of committing hand-written .unity YAML.
    /// The scene holds a camera and one GameObject; the drawing screen builds its UI at runtime.
    /// </summary>
    public static class DrawingSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/Drawing.unity";

        [MenuItem("Shaka Laka/Scenes/Create Drawing Scene")]
        public static void CreateDrawingScene()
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
                camera.backgroundColor = new Color(0.09f, 0.10f, 0.13f, 1f);
                camera.orthographic = true;
                camera.transform.position = new Vector3(0f, 0f, -10f);
            }

            // UGUI pointer events need an EventSystem; without it the drawing surface never
            // receives a finger. AppSceneBuilder creates the same thing for the full flow.
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var app = new GameObject("DrawingApp");
            app.AddComponent<DrawingCanvasController>();
            app.AddComponent<DrawingScreen>();

            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[Shaka Laka] Created drawing scene at " + ScenePath);
        }

        [MenuItem("Shaka Laka/Scenes/Open Drawing Scene")]
        public static void OpenDrawingScene()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogWarning("[Shaka Laka] No drawing scene yet. Use Shaka Laka > Scenes > Create Drawing Scene.");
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
