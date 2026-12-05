using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ShakaLaka.Characters
{
    /// <summary>Where the curated characters live on device.</summary>
    public static class CharacterAssetPaths
    {
        public const string CharactersFolderName = "Characters";
        public const string CatalogFileName = "catalog.json";

        public static string CharactersFolder
        {
            get { return Path.Combine(Application.streamingAssetsPath, CharactersFolderName); }
        }

        public static string CatalogPath
        {
            get { return Path.Combine(CharactersFolder, CatalogFileName); }
        }

        public static string ModelPath(string fileName)
        {
            return Path.Combine(CharactersFolder, fileName);
        }
    }

    /// <summary>
    /// Reads catalog and model bytes. On Android StreamingAssets is inside the APK jar, so a plain
    /// File.ReadAllBytes cannot see it; UnityWebRequest can read both the jar path and file paths.
    /// </summary>
    public static class CharacterAssetReader
    {
        public static async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
        {
            byte[] bytes = await ReadBytesAsync(path, cancellationToken);
            if (bytes == null)
            {
                return null;
            }

            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        public static async Task<byte[]> ReadBytesAsync(string path, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[Shaka Laka] Empty character asset path.");
                return null;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return null;
            }

            if (RequiresWebRequest)
            {
                return await ReadViaWebRequest(path);
            }

            try
            {
                return await Task.Run(delegate { return File.ReadAllBytes(path); }, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Shaka Laka] Could not read character asset " + path + ": " + e.Message);
                return null;
            }
        }

        private static bool RequiresWebRequest
        {
            get
            {
                return Application.platform == RuntimePlatform.Android ||
                       Application.platform == RuntimePlatform.WebGLPlayer;
            }
        }

        private static async Task<byte[]> ReadViaWebRequest(string path)
        {
            string url = path.Contains("://") ? path : "file://" + path;

            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 30;
                await request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("[Shaka Laka] Could not read " + path + ": " + request.error);
                    return null;
                }

                byte[] payload = request.downloadHandler.data;
                if (payload == null)
                {
                    return null;
                }

                // Copy before the request (and its native buffer) is disposed.
                var copy = new byte[payload.Length];
                Array.Copy(payload, copy, payload.Length);
                return copy;
            }
        }
    }
}
