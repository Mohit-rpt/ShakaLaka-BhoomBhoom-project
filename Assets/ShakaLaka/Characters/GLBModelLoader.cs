using System;
using System.Threading;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>An instantiated glTF model plus the import that owns its meshes and materials.</summary>
    public sealed class LoadedModel : IDisposable
    {
        private GltfImport _import;

        internal LoadedModel(GameObject root, GltfImport import, string sourceName)
        {
            Root = root;
            _import = import;
            SourceName = sourceName;
        }

        public GameObject Root { get; private set; }

        public string SourceName { get; private set; }

        /// <summary>
        /// Destroys the instance first, then releases the imported meshes, textures and materials,
        /// which is the order glTFast documents.
        /// </summary>
        public void Dispose()
        {
            if (Root != null)
            {
                DestroySafely(Root);
                Root = null;
            }

            if (_import != null)
            {
                _import.Dispose();
                _import = null;
            }
        }

        internal static void DestroySafely(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }
    }

    public readonly struct GlbLoadResult
    {
        public readonly LoadedModel Model;
        public readonly string Error;

        private GlbLoadResult(LoadedModel model, string error)
        {
            Model = model;
            Error = error;
        }

        public bool Success
        {
            get { return Model != null; }
        }

        public static GlbLoadResult Ok(LoadedModel model)
        {
            return new GlbLoadResult(model, null);
        }

        public static GlbLoadResult Failed(string error)
        {
            return new GlbLoadResult(
                null,
                string.IsNullOrEmpty(error) ? "Unknown glTF error." : error);
        }
    }

    /// <summary>
    /// Loads a curve .glb from bytes and instantiates it under a parent. Everything is awaited so the
    /// main thread is not blocked while meshes and textures are imported.
    /// </summary>
    public static class GLBModelLoader
    {
        /// <summary>
        /// Legacy animation is selected deliberately: Mecanim(Animator) needs an AnimatorController
        /// asset for clips, which cannot be generated at runtime, while the legacy Animation
        /// component can play imported clips directly.
        /// </summary>
        public static ImportSettings CreateDefaultSettings()
        {
            return new ImportSettings
            {
                AnimationMethod = AnimationMethod.Legacy,
                GenerateMipMaps = true
            };
        }

        public static async Task<GlbLoadResult> LoadAsync(
            byte[] glbBytes,
            string displayName,
            Transform parent,
            CancellationToken cancellationToken)
        {
            if (glbBytes == null || glbBytes.Length == 0)
            {
                return GlbLoadResult.Failed("The .glb file is empty.");
            }

            if (parent == null)
            {
                return GlbLoadResult.Failed("No parent transform was supplied for the character.");
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return GlbLoadResult.Failed("Loading was cancelled.");
            }

            var import = new GltfImport();
            GameObject container = null;

            try
            {
                ImportSettings settings = CreateDefaultSettings();
                bool loaded = await import.LoadGltfBinary(glbBytes, null, settings, cancellationToken);
                if (!loaded)
                {
                    import.Dispose();
                    return GlbLoadResult.Failed(
                        "glTFast could not read this .glb. It may be corrupt or use unsupported features.");
                }

                string objectName = string.IsNullOrEmpty(displayName) ? "Character" : displayName;
                container = new GameObject(objectName);
                container.transform.SetParent(parent, false);

                bool instantiated = await import.InstantiateMainSceneAsync(container.transform);
                if (!instantiated)
                {
                    LoadedModel.DestroySafely(container);
                    import.Dispose();
                    return GlbLoadResult.Failed(
                        "The .glb loaded but its scene could not be instantiated.");
                }

                return GlbLoadResult.Ok(new LoadedModel(container, import, displayName));
            }
            catch (OperationCanceledException)
            {
                if (container != null)
                {
                    LoadedModel.DestroySafely(container);
                }

                import.Dispose();
                return GlbLoadResult.Failed("Loading was cancelled.");
            }
            catch (Exception e)
            {
                Debug.LogError("[Shaka Laka] glTF load failed: " + e);
                if (container != null)
                {
                    LoadedModel.DestroySafely(container);
                }

                import.Dispose();
                return GlbLoadResult.Failed("glTF load failed: " + e.Message);
            }
        }
    }
}
