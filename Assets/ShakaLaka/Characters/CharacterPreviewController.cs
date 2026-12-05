using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShakaLaka.Characters
{
    /// <summary>
    /// Loads one character into the scene and optionally rotates it on a turntable. Reports progress
    /// through <see cref="Status"/> and <see cref="StatusChanged"/> so a UI can show what happened,
    /// including the expected "no characters installed" state while the catalog is empty.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterPreviewController : MonoBehaviour
    {
        [SerializeField] private string characterId = string.Empty;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private bool turntable = true;
        [SerializeField] private float turntableDegreesPerSecond = 25f;

        private CancellationTokenSource _cancellation;
        private CharacterInstance _instance;
        private string _status = "Not loaded";

        public event Action<string> StatusChanged;

        public string Status
        {
            get { return _status; }
            private set
            {
                _status = value;
                Action<string> handler = StatusChanged;
                if (handler != null)
                {
                    handler(value);
                }
            }
        }

        public CharacterInstance Instance
        {
            get { return _instance; }
        }

        private async void Start()
        {
            await LoadAsync();
        }

        private void Update()
        {
            if (!turntable || _instance == null || _instance.Root == null)
            {
                return;
            }

            _instance.Root.transform.Rotate(0f, turntableDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }

        private void OnDestroy()
        {
            if (_cancellation != null)
            {
                _cancellation.Cancel();
                _cancellation.Dispose();
                _cancellation = null;
            }

            if (_instance != null)
            {
                _instance.Dispose();
                _instance = null;
            }
        }

        public async Task LoadAsync()
        {
            if (_cancellation != null)
            {
                _cancellation.Cancel();
                _cancellation.Dispose();
            }

            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;

            Status = "Reading character catalog...";
            CharacterCatalog catalog = await CharacterCatalogLoader.LoadAsync(token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            if (catalog.IsEmpty)
            {
                Status = catalog.Errors.Count > 0
                    ? catalog.Errors[0]
                    : "No characters installed yet.";
                return;
            }

            var loader = new CharacterLoader(catalog);
            string id = ResolveCharacterId(catalog);

            Status = "Loading " + id + "...";
            CharacterLoadResult result = await loader.LoadAsync(id, ResolveSpawnPoint(), token);

            if (token.IsCancellationRequested)
            {
                return;
            }

            if (!result.Success)
            {
                Status = result.Error;
                Debug.LogWarning("[Shaka Laka] Preview: " + result.Error);
                return;
            }

            if (_instance != null)
            {
                _instance.Dispose();
            }

            _instance = result.Instance;
            _instance.PlayIdle();

            Status = "Showing " + _instance.Definition.DisplayNameOrId +
                     (_instance.HasAnimation ? " (animated)" : " (no animation)");
            Debug.Log("[Shaka Laka] Preview: " + Status);
        }

        private string ResolveCharacterId(CharacterCatalog catalog)
        {
            if (!string.IsNullOrEmpty(characterId))
            {
                return characterId;
            }

            CharacterDefinition first = catalog.FirstOrDefault();
            return first != null ? first.Id : string.Empty;
        }

        private Transform ResolveSpawnPoint()
        {
            return spawnPoint != null ? spawnPoint : transform;
        }
    }
}
