using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>
    /// Resolves a character id against the catalog, reads its .glb and returns a live instance.
    /// One instance owns its own glTF import, so disposing an instance never breaks another one.
    /// </summary>
    public sealed class CharacterLoader
    {
        private readonly CharacterCatalog _catalog;

        public CharacterLoader(CharacterCatalog catalog)
        {
            _catalog = catalog ?? CharacterCatalog.CreateEmpty("No catalog was supplied.");
        }

        public CharacterCatalog Catalog
        {
            get { return _catalog; }
        }

        public async Task<CharacterLoadResult> LoadAsync(
            string characterId,
            Transform parent,
            CancellationToken cancellationToken)
        {
            if (_catalog.IsEmpty)
            {
                return CharacterLoadResult.Failed(
                    "No characters are installed yet. Add a licensed .glb and list it in catalog.json " +
                    "(see docs/ASSET_POLICY.md).");
            }

            CharacterDefinition definition;
            if (!_catalog.TryGet(characterId, out definition))
            {
                return CharacterLoadResult.Failed(
                    "Character '" + (characterId ?? string.Empty) + "' is not in the catalog.");
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return CharacterLoadResult.Failed("Loading was cancelled.");
            }

            string path = CharacterAssetPaths.ModelPath(definition.FileName);
            byte[] bytes = await CharacterAssetReader.ReadBytesAsync(path, cancellationToken);
            if (bytes == null || bytes.Length == 0)
            {
                return CharacterLoadResult.Failed(
                    "Could not read " + definition.FileName + " from " + CharacterAssetPaths.CharactersFolder +
                    ". Is the file committed to StreamingAssets/Characters?");
            }

            GlbLoadResult loaded = await GLBModelLoader.LoadAsync(
                bytes,
                definition.DisplayNameOrId,
                parent,
                cancellationToken);

            if (!loaded.Success)
            {
                return CharacterLoadResult.Failed(loaded.Error);
            }

            return CharacterLoadResult.Ok(new CharacterInstance(definition, loaded.Model));
        }
    }
}
