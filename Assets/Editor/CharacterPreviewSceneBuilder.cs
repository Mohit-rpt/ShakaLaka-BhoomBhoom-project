using System.IO;
using ShakaLaka.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShakaLaka.Editor
{
    /// <summary>
    /// Creates the Phase 2 preview scene from code: a camera framed for a small character, one
    /// directional light and a pivot that loads the first catalog entry and spins it.
    /// With an empty catalog the scene still runs and reports the empty state in the Console.
    /// </summary>
    public static class CharacterPreviewSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/CharacterPreview.unity";

        [MenuItem("Shaka Laka/Scenes/Create Character Preview Scene")]
        public static void CreatePreviewScene()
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
                camera.backgroundColor = new Color(0.10f, 0.11f, 0.15f, 1f);
                camera.fieldOfView = 40f;
                camera.transform.position = new Vector3(0f, 0.35f, -1.4f);
                camera.transform.LookAt(new Vector3(0f, 0.25f, 0f));
            }

            var light = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            }

            var pivot = new GameObject("CharacterPivot");
            pivot.transform.position = Vector3.zero;
            pivot.AddComponent<CharacterPreviewController>();

            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log("[Shaka Laka] Created character preview scene at " + ScenePath);
        }

        [MenuItem("Shaka Laka/Scenes/Open Character Preview Scene")]
        public static void OpenPreviewScene()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogWarning(
                    "[Shaka Laka] No preview scene yet. Use Shaka Laka > Scenes > Create Character Preview Scene.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }
    }
}
