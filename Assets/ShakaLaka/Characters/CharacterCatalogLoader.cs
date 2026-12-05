using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>
    /// Reads StreamingAssets/Characters/catalog.json. A missing catalog is not an exception:
    /// the app is expected to run before any characters are installed.
    /// </summary>
    public static class CharacterCatalogLoader
    {
        public static async Task<CharacterCatalog> LoadAsync(CancellationToken cancellationToken)
        {
            string path = CharacterAssetPaths.CatalogPath;
            string json = await CharacterAssetReader.ReadTextAsync(path, cancellationToken);

            if (json == null)
            {
                string reason =
                    "No character catalog found at " + path +
                    ". Add licensed .glb files plus catalog.json (see docs/ASSET_POLICY.md).";
                Debug.LogWarning("[Shaka Laka] " + reason);
                return CharacterCatalog.CreateEmpty(reason);
            }

            CharacterCatalog catalog = CharacterCatalog.Parse(json);

            for (int i = 0; i < catalog.Errors.Count; i++)
            {
                Debug.LogWarning("[Shaka Laka] Catalog: " + catalog.Errors[i]);
            }

            if (catalog.IsEmpty)
            {
                Debug.Log(
                    "[Shaka Laka] The character catalog is valid but empty. Add licensed .glb files to " +
                    CharacterAssetPaths.CharactersFolder + ".");
            }

            return catalog;
        }
    }
}
