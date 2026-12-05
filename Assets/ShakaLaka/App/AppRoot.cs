using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ShakaLaka.AI;
using ShakaLaka.AR;
using ShakaLaka.Characters;
using ShakaLaka.Creations;
using ShakaLaka.Device;
using ShakaLaka.Drawing;
using ShakaLaka.Layout;
using ShakaLaka.Quality;
using ShakaLaka.Settings;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ShakaLaka.App
{
    /// <summary>
    /// Owns the flow. One scene, one canvas, screens built at runtime:
    /// Splash -> Home -> Drawing -> Processing -> Preview -> Placement. The catalog is loaded
    /// once at startup; recognition, character loading and AR are only ever started from a screen
    /// that is actually showing, and every failure ends on a friendly card instead of an error.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppRoot : MonoBehaviour
    {
        private const float SplashSeconds = 1.8f;
        private const float CatalogTimeoutSeconds = 5f;
        private const float TurntableDegreesPerSecond = 25f;

        private readonly AppFlow _flow = new AppFlow();
        private readonly CreationStore _creations = new CreationStore();
        private readonly AppSettingsStore _settings = new AppSettingsStore();
        private readonly AccessibilitySettings _accessibility = new AccessibilitySettings();
        private readonly ConnectionMonitor _connection = new ConnectionMonitor();
        private readonly RetryBudget _retry = new RetryBudget();

        private PerformanceProfile _performance;

        private Camera _camera;
        private RectTransform _screenRoot;
        private CharacterCatalog _catalog;
        private RecognitionService _recognition;
        private RecognitionOptions _options;

        private GameObject _screenObject;
        private GameObject _drawingObject;
        private ProcessingScreen _processing;
        private PreviewScreen _preview;
        private GameObject _stageObject;
        private CharacterInstance _character;
        private GameObject _arRig;
        private ArPlacementController _arPlacement;
        private ArManipulationController _arManipulation;
        private ArPlacementScreen _placementScreen;
        private CreationListScreen _creationsScreen;
        private SettingsScreen _settingsScreen;
        private CameraPermissionGate _cameraPermission;
        private CameraPermissionScreen _cameraPermissionScreen;
        private bool _arStarted;
        private List<CreationCard> _creationCards;
        private CreationRecord _openedCreation;
        private bool _savedCurrentDrawing;
        private bool _saving;
        private CancellationTokenSource _creationsCancellation;
        private CancellationTokenSource _loadCancellation;
        private Coroutine _splashRoutine;
        private Coroutine _recognitionRoutine;

        private byte[] _lastDrawing;
        private RecognitionOutcome _lastOutcome;
        private bool _skipSplash;
        private bool _ready;
        private bool _leaving;

        // ---------------------------------------------------------------- lifecycle

        private void Awake()
        {
            // Phase 9: one profile decides the frame cap and how much picture decoding the phone
            // is asked to do. The child's comfort setting can only remove motion, never a feature.
            _performance = PerformanceProfile
                .ForDevice(SystemInfo.systemMemorySize, SystemInfo.processorCount)
                .WithMotion(!_accessibility.ReduceMotion);
            Application.targetFrameRate = _performance.TargetFrameRate;
            AppUi.TextScale = _accessibility.TextScale;
            Debug.Log("[Shaka Laka] " + _performance + ", text scale " + AppUi.TextScale);

            _cameraPermission = new CameraPermissionGate(new CameraPermissionBackend());
            _camera = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
            _arPlacement = UnityEngine.Object.FindFirstObjectByType<ArPlacementController>(FindObjectsInactive.Include);
            if (_arPlacement != null)
            {
                _arRig = _arPlacement.gameObject;
            }

            _arManipulation =
                UnityEngine.Object.FindFirstObjectByType<ArManipulationController>(FindObjectsInactive.Include);

            EnsureEventSystem();
            BuildCanvas();
        }

        private void Start()
        {
            ConfigureMenuCamera();
            _splashRoutine = StartCoroutine(Bootstrap());
        }

        private void Update()
        {
            if (_processing != null)
            {
                _processing.Tick(Time.time, !_accessibility.ReduceMotion);
            }

            if (_flow.Current == AppScreenId.Preview && _character != null && _character.Root != null
                && _performance != null && _performance.AnimateTurntable)
            {
                _character.Root.transform.Rotate(
                    0f,
                    TurntableDegreesPerSecond * Time.deltaTime,
                    0f,
                    Space.World);
            }

            if (_creationsScreen != null)
            {
                _creationsScreen.Tick(Time.unscaledTime);
            }

            if (_cameraPermission != null)
            {
                _cameraPermission.Poll();
            }
        }

        /// <summary>
        /// Android can call this when memory is short, before it decides to kill the app. Saved
        /// pictures are the only thing that can be rebuilt on demand, so drop them and tell the
        /// child their drawings are safe instead of risking the whole app being closed.
        /// </summary>
        private void OnLowMemory()
        {
            DisposeCreationCards();

            if (_creationsScreen != null && _flow.Current == AppScreenId.Creations)
            {
                _creationsScreen.SetItems(new List<CreationCard>());
                _creationsScreen.SetNotice("Your drawings are safe. Tap My creations again to see them.");
            }

            Resources.UnloadUnusedAssets();
        }

        private void OnDestroy()
        {
            _leaving = true;
            StopRoutine(ref _splashRoutine);
            StopRoutine(ref _recognitionRoutine);
            CancelCharacterLoad();
            CancelCreationList();
            DisposeCreationCards();
            ReleaseAr();
            DisposeScreens();
            DestroyStage();

            if (_drawingObject != null)
            {
                AppUi.DestroyObject(_drawingObject);
                _drawingObject = null;
            }
        }

        // ---------------------------------------------------------------- startup

        private IEnumerator Bootstrap()
        {
            BuildSplash();

            // A local file read normally finishes in a frame or two, but a device that is slow to
            // mount StreamingAssets must never leave the child stuck on the splash screen.
            Task<CharacterCatalog> load = CharacterCatalogLoader.LoadAsync(CancellationToken.None);
            float waited = 0f;
            while (!load.IsCompleted && waited < CatalogTimeoutSeconds)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            if (load.Status == TaskStatus.RanToCompletion && load.Result != null)
            {
                _catalog = load.Result;
            }
            else
            {
                if (load.IsFaulted)
                {
                    Debug.LogWarning("[Shaka Laka] Catalog load failed: " + load.Exception);
                }
                else if (!load.IsCompleted)
                {
                    Debug.LogWarning("[Shaka Laka] Catalog load timed out; starting without characters.");
                }

                _catalog = CharacterCatalog.CreateEmpty("The character catalog could not be loaded.");
            }

            _options = new RecognitionOptions { BaseUrl = _settings.BackendUrl };
            _recognition = new RecognitionService(new HttpRecognitionClient(_options), _catalog, _options);
            _ready = true;

            // Give the splash a moment to be read, unless the child already tapped.
            float elapsed = 0f;
            while (elapsed < SplashSeconds && !_skipSplash)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _splashRoutine = null;
            if (_leaving)
            {
                yield break;
            }

            GoHome();
        }

        private void SkipSplash()
        {
            _skipSplash = true;
            if (_ready)
            {
                GoHome();
            }
        }

        // ---------------------------------------------------------------- navigation

        private void GoHome()
        {
            StopRoutine(ref _recognitionRoutine);
            _lastOutcome = null;
            _openedCreation = null;
            Navigate(AppScreenId.Home);
        }

        private void StartDrawing()
        {
            StopRoutine(ref _recognitionRoutine);
            _lastOutcome = null;
            _openedCreation = null;
            Navigate(AppScreenId.Drawing);
        }

        private void OpenCreations()
        {
            Navigate(AppScreenId.Creations);
        }

        private void OpenSettings()
        {
            Navigate(AppScreenId.Settings);
        }

        private void Navigate(AppScreenId next)
        {
            AppScreenId previous = _flow.Current;
            if (!_flow.Go(next))
            {
                return;
            }

            bool preserveStage = previous == AppScreenId.Preview && next == AppScreenId.Placement;
            ClearScreen(preserveStage);

            // Thumbnails are the app's biggest transient allocation. Leaving the creations list
            // releases them, and this asks Unity to do the same before the next screen allocates.
            if (previous == AppScreenId.Creations)
            {
                Resources.UnloadUnusedAssets();
            }

            Render();
        }

        private void ClearScreen(bool preserveStage = false)
        {
            StopRoutine(ref _recognitionRoutine);
            CancelCharacterLoad();
            CancelCreationList();
            DisposeCreationCards();

            if (_creationsScreen != null)
            {
                _creationsScreen.Dispose();
                _creationsScreen = null;
            }

            if (_settingsScreen != null)
            {
                _settingsScreen.Dispose();
                _settingsScreen = null;
            }

            ReleaseAr();
            if (!preserveStage)
            {
                DestroyStage();
            }

            if (_processing != null)
            {
                _processing.Dispose();
                _processing = null;
            }

            if (_preview != null)
            {
                _preview.Dispose();
                _preview = null;
            }

            if (_drawingObject != null)
            {
                AppUi.DestroyObject(_drawingObject);
                _drawingObject = null;
            }

            if (_screenObject != null)
            {
                AppUi.DestroyObject(_screenObject);
                _screenObject = null;
            }

            ConfigureMenuCamera();
        }

        private void Render()
        {
            switch (_flow.Current)
            {
                case AppScreenId.Home:
                    RenderHome();
                    break;

                case AppScreenId.Drawing:
                    RenderDrawing();
                    break;

                case AppScreenId.Processing:
                    RenderProcessing();
                    break;

                case AppScreenId.Preview:
                    RenderPreview();
                    break;

                case AppScreenId.Placement:
                    RenderPlacement();
                    break;

                case AppScreenId.Creations:
                    RenderCreations();
                    break;

                case AppScreenId.Settings:
                    RenderSettings();
                    break;

                default:
                    BuildSplash();
                    break;
            }
        }

        // ---------------------------------------------------------------- screens

        private void BuildSplash()
        {
            var screen = new SplashScreen(_screenRoot, SkipSplash);
            _screenObject = screen.Root;
        }

        private void RenderHome()
        {
            var screen = new HomeScreen(
                _screenRoot,
                _catalog != null ? _catalog.Count : 0,
                StartDrawing,
                OpenCreations,
                OpenSettings,
                _connection.HomeNotice);
            _screenObject = screen.Root;
        }

        private void RenderSettings()
        {
            _settingsScreen = new SettingsScreen(
                _screenRoot,
                _settings.BackendUrl,
                _accessibility.TextScale,
                _accessibility.ReduceMotion,
                SaveBackendUrl,
                ResetBackendUrl,
                ChangeTextScale,
                ChangeReduceMotion,
                GoHome);
            _screenObject = _settingsScreen.Root;
        }

        private void ChangeTextScale(float scale)
        {
            _accessibility.SetTextScale(scale);
            AppUi.TextScale = _accessibility.TextScale;

            // Text size is applied while labels are created, so the screen has to be built again
            // for the change to reach every label instead of only the next one.
            Rebuild();
        }

        private void ChangeReduceMotion(bool reduce)
        {
            _accessibility.SetReduceMotion(reduce);
            _performance = _performance.WithMotion(!reduce);

            if (_settingsScreen != null)
            {
                _settingsScreen.SetMotionLabel(reduce);
                _settingsScreen.SetStatus(reduce
                    ? "Reduced motion is on."
                    : "Motion is back on.");
            }
        }

        /// <summary>Rebuilds the screen that is showing, keeping the child where they are.</summary>
        private void Rebuild()
        {
            if (_flow.Current != AppScreenId.Settings)
            {
                return;
            }

            ClearScreen();
            Render();
        }

        private void SaveBackendUrl(string input)
        {
            string error;
            if (!_settings.TrySetBackendUrl(input, out error))
            {
                if (_settingsScreen != null)
                {
                    _settingsScreen.SetStatus(error);
                }

                return;
            }

            ApplyBackendUrl();
            _settingsScreen.SetValue(_settings.BackendUrl);
            _settingsScreen.SetStatus("Saved. New drawings will use this address.");
        }

        private void ResetBackendUrl()
        {
            _settings.ResetBackendUrl();
            ApplyBackendUrl();

            if (_settingsScreen != null)
            {
                _settingsScreen.SetValue(_settings.BackendUrl);
                _settingsScreen.SetStatus("Back to the default address.");
            }
        }

        /// <summary>Recognition reads the address when it is built, so a new one needs a new service.</summary>
        private void ApplyBackendUrl()
        {
            if (_options != null)
            {
                _options.BaseUrl = _settings.BackendUrl;
            }

            if (_catalog != null && _options != null)
            {
                _recognition = new RecognitionService(new HttpRecognitionClient(_options), _catalog, _options);
            }
        }

        private void RenderCreations()
        {
            _creationsScreen = new CreationListScreen(
                _screenRoot,
                GoHome,
                StartDrawing,
                OpenCreation,
                DeleteCreation);
            _screenObject = _creationsScreen.Root;

            LoadCreations(_creationsScreen);
        }

        private void RenderDrawing()
        {
            _drawingObject = new GameObject(
                "DrawingStage",
                typeof(DrawingCanvasController),
                typeof(DrawingScreen));
            _drawingObject.transform.SetParent(transform, false);

            DrawingScreen screen = _drawingObject.GetComponent<DrawingScreen>();
            if (screen != null)
            {
                screen.Submitted += HandleDrawingSubmitted;
                screen.BackRequested += GoHome;
            }
        }

        private void RenderProcessing()
        {
            _processing = new ProcessingScreen(_screenRoot, _lastDrawing, CancelProcessing);
            _screenObject = _processing.Root;
        }

        private void RenderPreview()
        {
            PreviewCardContent content = _openedCreation != null
                ? PreviewCopy.ForSavedCreation(
                    _openedCreation.DisplayName,
                    _lastOutcome != null && _lastOutcome.HasCharacter)
                : PreviewCopy.For(_lastOutcome);

            _preview = new PreviewScreen(
                _screenRoot,
                content,
                content.ShowCharacter ? null : _lastDrawing,
                StartDrawing,
                GoHome,
                StartPlacement,
                SaveCreation,
                RetryRecognition);
            _screenObject = _preview.Root;

            // "Try again" is offered only when the helper gave no usable answer, so a child is
            // never invited to resend a drawing that was understood or rejected on purpose.
            _preview.SetRetryEnabled(CanRetry());

            // Coming back from AR rebuilds Preview; the same drawing must not offer a second save.
            if (_savedCurrentDrawing)
            {
                _preview.SetSaved(true);
            }

            ConfigurePreviewCamera();

            if (_lastOutcome != null && _lastOutcome.HasCharacter)
            {
                _stageObject = new GameObject("CharacterStage");
                _stageObject.transform.SetParent(transform, false);
                _stageObject.transform.position = Vector3.zero;
                StartCharacterLoad(_lastOutcome.Character);
            }
        }

        // ---------------------------------------------------------------- drawing -> recognition

        private void HandleDrawingSubmitted(byte[] png)
        {
            if (png == null || png.Length == 0)
            {
                return;
            }

            _lastDrawing = png;
            _openedCreation = null;
            _savedCurrentDrawing = false;
            _retry.Reset();
            Navigate(AppScreenId.Processing);

            if (_recognition != null)
            {
                _recognitionRoutine = StartCoroutine(Recognise());
            }
        }

        private IEnumerator Recognise()
        {
            if (_recognition == null)
            {
                yield break;
            }

            RecognitionOutcome outcome = null;
            yield return _recognition.Recognize(_lastDrawing, delegate(RecognitionOutcome result)
            {
                outcome = result;
            });

            _recognitionRoutine = null;

            // The child may have stopped waiting while the request was in flight.
            if (_leaving || _flow.Current != AppScreenId.Processing)
            {
                yield break;
            }

            _lastOutcome = outcome;

            // A real HTTP answer proves the helper is there even when it did not know the drawing;
            // only a request that never got an answer counts towards "offline".
            if (outcome != null)
            {
                if (outcome.HttpStatus > 0)
                {
                    _connection.RecordResponse(Time.unscaledTime);
                }
                else
                {
                    _connection.RecordTransportFailure(Time.unscaledTime);
                }
            }

            Navigate(AppScreenId.Preview);
        }

        /// <summary>Whether the preview may offer to resend this drawing.</summary>
        private bool CanRetry()
        {
            if (_lastOutcome == null || _lastDrawing == null || _retry.Remaining <= 0)
            {
                return false;
            }

            return _lastOutcome.Status == RecognitionStatus.Unavailable
                || _lastOutcome.Status == RecognitionStatus.RateLimited;
        }

        /// <summary>Resends the same drawing after a helper that did not answer, within a budget.</summary>
        private void RetryRecognition()
        {
            if (_flow.Current != AppScreenId.Preview || _lastDrawing == null || _recognition == null)
            {
                return;
            }

            if (!_retry.TryConsume(Time.unscaledTime))
            {
                SetPreviewNotice(_retry.WaitMessage);
                return;
            }

            _lastOutcome = null;
            Navigate(AppScreenId.Processing);
            _recognitionRoutine = StartCoroutine(Recognise());
        }

        private void CancelProcessing()
        {
            StopRoutine(ref _recognitionRoutine);
            Navigate(AppScreenId.Drawing);
        }

        // ---------------------------------------------------------------- character preview

        private async void StartCharacterLoad(CharacterDefinition definition)
        {
            if (definition == null || _stageObject == null)
            {
                return;
            }

            _loadCancellation = new CancellationTokenSource();
            CancellationToken token = _loadCancellation.Token;

            CharacterLoadResult result;
            try
            {
                var loader = new CharacterLoader(_catalog);
                result = await loader.LoadAsync(definition.Id, _stageObject.transform, token);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Preview load failed: " + exception.Message);
                SetPreviewNotice("That friend could not come out to play just now.");
                return;
            }

            if (token.IsCancellationRequested || _leaving)
            {
                if (result.Success)
                {
                    result.Instance.Dispose();
                }

                return;
            }

            if (!result.Success)
            {
                Debug.LogWarning("[Shaka Laka] Preview load failed: " + result.Error);
                SetPreviewNotice("That friend could not come out to play just now.");
                return;
            }

            DestroyCharacter();
            _character = result.Instance;
            _character.PlayIdle();

            // AR is offered only once a real character exists to put in the room, and keeping is
            // offered only for a drawing that was just made (a reopened creation is already saved).
            if (_preview != null)
            {
                _preview.SetPlaceEnabled(_arPlacement != null);
                _preview.SetSaveEnabled(
                    _openedCreation == null && !_savedCurrentDrawing && _lastDrawing != null);
            }
        }

        // ---------------------------------------------------------------- creations

        private async void LoadCreations(CreationListScreen screen)
        {
            CancelCreationList();
            _creationsCancellation = new CancellationTokenSource();
            CancellationToken token = _creationsCancellation.Token;

            IReadOnlyList<CreationRecord> records;
            try
            {
                records = await _creations.ListAsync(token);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not list creations: " + exception.Message);
                if (IsShowingCreations(screen))
                {
                    screen.SetNotice("Could not look at your drawings just now.");
                }

                return;
            }

            if (token.IsCancellationRequested || !IsShowingCreations(screen))
            {
                return;
            }

            var cards = new List<CreationCard>();
            int maxThumbnails = _performance != null ? _performance.MaxThumbnails : 12;
            int limit = records.Count < maxThumbnails ? records.Count : maxThumbnails;

            for (int i = 0; i < limit; i++)
            {
                byte[] png;
                try
                {
                    png = await _creations.ReadDrawingAsync(records[i].id, token);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[Shaka Laka] Could not read a drawing: " + exception.Message);
                    png = null;
                }

                if (token.IsCancellationRequested || !IsShowingCreations(screen))
                {
                    DisposeCards(cards);
                    return;
                }

                cards.Add(BuildCard(records[i], png, _performance != null ? _performance.MaxThumbnailSize : ThumbnailPlan.DefaultMaxSize));
            }

            DisposeCreationCards();
            _creationCards = cards;
            screen.SetItems(cards);

            if (records.Count > limit)
            {
                screen.SetNotice("Showing the newest " + limit + " drawings.");
            }
        }

        private static CreationCard BuildCard(CreationRecord record, byte[] png, int maxSize)
        {
            Texture2D texture;
            Sprite sprite;
            if (!CreationThumbnail.TryCreate(png, maxSize, out texture, out sprite))
            {
                return new CreationCard(record, null, null);
            }

            return new CreationCard(record, sprite, texture);
        }

        private bool IsShowingCreations(CreationListScreen screen)
        {
            return _flow.Current == AppScreenId.Creations && _creationsScreen == screen;
        }

        private async void OpenCreation(string id)
        {
            CreationContent content;
            try
            {
                content = await _creations.LoadAsync(id, CancellationToken.None);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not open a creation: " + exception.Message);
                content = null;
            }

            if (_flow.Current != AppScreenId.Creations)
            {
                return;
            }

            if (content == null)
            {
                if (_creationsScreen != null)
                {
                    _creationsScreen.SetNotice("That drawing could not be opened.");
                }

                return;
            }

            CharacterDefinition definition = null;
            if (_catalog != null)
            {
                _catalog.TryGet(content.Record.characterId, out definition);
            }

            _openedCreation = content.Record;
            _lastDrawing = content.DrawingPng;
            _lastOutcome = definition != null
                ? RecognitionOutcome.FromSavedCharacter(definition, content.Record.DisplayName)
                : null;

            Navigate(AppScreenId.Preview);
        }

        private async void SaveCreation()
        {
            if (_saving || _preview == null || _openedCreation != null)
            {
                return;
            }

            if (_lastDrawing == null || _character == null || _character.Definition == null)
            {
                return;
            }

            if (_flow.Current != AppScreenId.Preview)
            {
                return;
            }

            _saving = true;
            CreationSaveResult result;

            try
            {
                result = await _creations.SaveAsync(
                    _lastDrawing,
                    _character.Definition.Id,
                    _character.Definition.DisplayNameOrId,
                    CancellationToken.None);
            }
            catch (Exception exception)
            {
                _saving = false;
                Debug.LogWarning("[Shaka Laka] Could not save: " + exception.Message);
                if (_preview != null)
                {
                    _preview.SetNotice("That could not be saved just now.");
                }

                return;
            }

            _saving = false;

            if (_flow.Current != AppScreenId.Preview || _preview == null)
            {
                return;
            }

            if (result.Success)
            {
                _savedCurrentDrawing = true;
                _preview.SetSaved(true);
                _preview.SetNotice("Saved! Find it under My creations.");
                Debug.Log("[Shaka Laka] Saved creation " + result.Record.id);
            }
            else
            {
                _preview.SetNotice("That could not be saved just now.");
                Debug.LogWarning("[Shaka Laka] Save failed: " + result.Error);
            }
        }

        private async void DeleteCreation(string id)
        {
            if (_creationsScreen == null)
            {
                return;
            }

            bool deleted;
            try
            {
                deleted = await _creations.DeleteAsync(id, CancellationToken.None);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Shaka Laka] Could not delete: " + exception.Message);
                deleted = false;
            }

            if (_flow.Current != AppScreenId.Creations || _creationsScreen == null)
            {
                return;
            }

            if (!deleted)
            {
                _creationsScreen.SetNotice("That one is already gone.");
                return;
            }

            LoadCreations(_creationsScreen);
        }

        private void CancelCreationList()
        {
            if (_creationsCancellation != null)
            {
                _creationsCancellation.Cancel();
                _creationsCancellation.Dispose();
                _creationsCancellation = null;
            }
        }

        private void DisposeCreationCards()
        {
            DisposeCards(_creationCards);
            _creationCards = null;
        }

        private static void DisposeCards(List<CreationCard> cards)
        {
            if (cards == null)
            {
                return;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Thumbnail != null)
                {
                    AppUi.DestroyObject(cards[i].Thumbnail);
                }

                if (cards[i].Texture != null)
                {
                    AppUi.DestroyObject(cards[i].Texture);
                }
            }
        }

        // ---------------------------------------------------------------- augmented reality

        private void StartPlacement()
        {
            if (_character == null || _character.Root == null || _arRig == null || _arPlacement == null)
            {
                SetPreviewNotice("This phone cannot put your creature in the room yet.");
                return;
            }

            Navigate(AppScreenId.Placement);
        }

        private void RenderPlacement()
        {
            if (_character == null || _character.Root == null || _arRig == null || _arPlacement == null)
            {
                // Nothing to place: never leave the child on an empty camera screen.
                Navigate(AppScreenId.Preview);
                return;
            }

            _placementScreen = new ArPlacementScreen(_screenRoot, LeavePlacement, GoHome, ResetPlacement);
            _screenObject = _placementScreen.Root;

            // The AR camera draws the room, so the menu camera must stop drawing over it.
            if (_camera != null)
            {
                _camera.enabled = false;
            }

            // AR cannot start without the camera. Ask first, with an explanation, and only
            // switch the rig on once the answer is yes. The character stays loaded meanwhile.
            _cameraPermission.StateChanged += HandleCameraPermission;
            _cameraPermission.Refresh();

            if (_cameraPermission.HasPermission)
            {
                BeginAr();
                return;
            }

            _cameraPermissionScreen = new CameraPermissionScreen(
                _screenRoot,
                _cameraPermission.State,
                AllowCamera,
                LeavePlacement);
        }

        private void BeginAr()
        {
            if (_arStarted || _arPlacement == null || _arRig == null || _character == null || _character.Root == null)
            {
                return;
            }

            _arStarted = true;
            _arPlacement.StatusChanged += HandleArStatus;
            _arPlacement.Placed += HandleArPlaced;
            _arRig.SetActive(true);

            Transform content = _stageObject != null ? _stageObject.transform : _character.Root.transform;
            _arPlacement.Begin(content);

            if (_placementScreen != null)
            {
                _placementScreen.SetStatus(_arPlacement.Status);
            }
        }

        private void AllowCamera()
        {
            if (_cameraPermission != null)
            {
                _cameraPermission.Request();
            }
        }

        private void HandleCameraPermission(CameraPermissionState state)
        {
            if (_cameraPermissionScreen != null)
            {
                _cameraPermissionScreen.SetState(state);
            }

            if (state != CameraPermissionState.Granted || _flow.Current != AppScreenId.Placement)
            {
                return;
            }

            if (_cameraPermissionScreen != null)
            {
                _cameraPermissionScreen.Dispose();
                AppUi.DestroyObject(_cameraPermissionScreen.Root);
                _cameraPermissionScreen = null;
            }

            BeginAr();
        }

        private void HandleArStatus(ArStatus status)
        {
            if (_placementScreen != null)
            {
                _placementScreen.SetStatus(status);
            }
        }

        private void HandleArPlaced(Transform placed)
        {
            if (placed == null)
            {
                return;
            }

            // The child can still walk around, but the idle animation keeps it alive on the floor.
            if (_character != null)
            {
                _character.PlayIdle();
            }

            // Phase 6: dragging, pinching and twisting work on the character inside the anchored
            // stage, so the anchor keeps owning the stage while the creature moves. The hint and
            // reset button appear only when gestures actually work, so an old scene cannot offer
            // a button that does nothing.
            if (_arManipulation != null && _character != null && _character.Root != null)
            {
                _arManipulation.Begin(_character.Root.transform);

                if (_placementScreen != null)
                {
                    _placementScreen.ShowManipulation();
                }
            }
        }

        private void ResetPlacement()
        {
            if (_arManipulation != null)
            {
                _arManipulation.ResetPlacement();
            }
        }

        private void LeavePlacement()
        {
            Navigate(AppScreenId.Preview);
        }

        /// <summary>Stops AR, puts the menu camera back and drops the overlay. Idempotent.</summary>
        private void ReleaseAr()
        {
            _arStarted = false;

            if (_cameraPermission != null)
            {
                _cameraPermission.StateChanged -= HandleCameraPermission;
            }

            if (_cameraPermissionScreen != null)
            {
                _cameraPermissionScreen.Dispose();
                AppUi.DestroyObject(_cameraPermissionScreen.Root);
                _cameraPermissionScreen = null;
            }

            if (_arManipulation != null)
            {
                _arManipulation.Stop();
            }

            if (_arPlacement != null)
            {
                _arPlacement.StatusChanged -= HandleArStatus;
                _arPlacement.Placed -= HandleArPlaced;
                _arPlacement.Stop();
            }

            if (_arRig != null && _arRig.activeSelf)
            {
                _arRig.SetActive(false);
            }

            if (_camera != null && !_camera.enabled)
            {
                _camera.enabled = true;
            }

            if (_placementScreen != null)
            {
                _placementScreen.Dispose();
                _placementScreen = null;
            }
        }

        private void SetPreviewNotice(string message)
        {
            if (_preview != null && _flow.Current == AppScreenId.Preview)
            {
                _preview.SetNotice(message);
            }
        }

        private void DestroyStage()
        {
            DestroyCharacter();

            if (_stageObject != null)
            {
                AppUi.DestroyObject(_stageObject);
                _stageObject = null;
            }
        }

        private void DestroyCharacter()
        {
            if (_character != null)
            {
                _character.Dispose();
                _character = null;
            }
        }

        private void CancelCharacterLoad()
        {
            if (_loadCancellation != null)
            {
                _loadCancellation.Cancel();
                _loadCancellation.Dispose();
                _loadCancellation = null;
            }
        }

        // ---------------------------------------------------------------- scene helpers

        private void BuildCanvas()
        {
            Canvas canvas = AppUi.CreateCanvas(transform, "AppCanvas", 5);

            var host = new GameObject("Screens", typeof(RectTransform));
            host.transform.SetParent(canvas.GetComponent<RectTransform>(), false);
            _screenRoot = host.GetComponent<RectTransform>();
            AppUi.Fill(_screenRoot);

            // Every flow screen (including the AR overlay and the camera card) lives inside
            // this host, so one fitter keeps all of them clear of notches and system bars.
            host.AddComponent<SafeAreaFitter>();
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private void ConfigureMenuCamera()
        {
            if (_camera == null)
            {
                return;
            }

            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = AppUi.Background;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.transform.rotation = Quaternion.identity;
        }

        private void ConfigurePreviewCamera()
        {
            if (_camera == null)
            {
                return;
            }

            _camera.orthographic = false;
            _camera.fieldOfView = 40f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.10f, 0.11f, 0.15f, 1f);
            _camera.transform.position = new Vector3(0f, 0.35f, -1.4f);
            _camera.transform.LookAt(new Vector3(0f, 0.25f, 0f));
        }

        private void StopRoutine(ref Coroutine routine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
        }

        private void DisposeScreens()
        {
            if (_settingsScreen != null)
            {
                _settingsScreen.Dispose();
                _settingsScreen = null;
            }

            if (_creationsScreen != null)
            {
                _creationsScreen.Dispose();
                _creationsScreen = null;
            }

            if (_processing != null)
            {
                _processing.Dispose();
                _processing = null;
            }

            if (_preview != null)
            {
                _preview.Dispose();
                _preview = null;
            }
        }
    }
}
