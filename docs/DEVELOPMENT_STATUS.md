# Development status

Last updated: 2026-12-05 (Phase 10).

## Honest summary

Drawing works in code (Phase 1) and the character pipeline is now written (Phase 2): a validated catalog loaded from `StreamingAssets`, glTF loading through glTFast, legacy animation playback, a preview scene, and an empty catalog that is a valid state rather than an error.

**Nothing has been compiled, opened in Unity or run on a device.** There is no Unity Editor in the authoring environment. Every C# file below is verified by inspection and a bracket/string scan only. No tests have executed and no `.glb` has ever been loaded by this code.

The recognition backend is now built and running (Phase 3): an Express/TypeScript service that validates a drawing, asks Gemini what it is with the key held server-side, and answers with an id that exists in the app's catalog. Its 20 automated tests execute and pass, and the built server was started and probed over HTTP.

The app-side recognition client is written as well: URL and multipart building, safe response parsing, an outcome resolver that owns the fallback rules, a `UnityWebRequest` transport with the 20-second timeout, one retry on network error only, and a coroutine service that always reports an outcome instead of throwing. **None of this C# has been compiled** — there is no Unity Editor here, so its 29 EditMode tests are written but not run. **No real Gemini call has been made** either: there is no API key and no catalog entry, so the contract is verified only against a local stand-in server.

The screen flow is written too (Phase 4): splash, home, drawing, processing and preview in one scene. The drawing screen hands a transparent PNG to the recognition service, the processing screen shows the child's own drawing while it waits, and the preview loads the matched character. When the helper is unavailable, the same preview screen becomes a friendly card showing the drawing and the first installed friend instead.

AR placement is now written (Phase 5): the preview offers **Put it in your room**, an inactive AR rig starts ARCore, raycasts against detected planes with a disc showing where the creature would stand, and a tap moves the character onto the floor and adds an `ARAnchor` so it stays put. **AR is the least verified part of the project**: it needs a physical ARCore phone, and none of it has been compiled, started or seen.

Interaction is written too (Phase 6): once placed, the creature can be dragged with one finger along detected planes, resized with a two-finger pinch between half and twice its placed size, turned with a two-finger twist, and returned with **Put it back**. Gestures change the character inside the anchored stage, never the anchor itself. Like Phase 5, none of it has been compiled or touched on a screen; two-finger gestures need a real device, and the twist direction is an unproven guess.

Saving is now written as well (Phase 7): **Keep it** on the preview writes the drawing and the matched friend into the app's own storage, Home offers **My creations**, the list shows saved drawings newest first, opening one restores the drawing and the 3D friend, and deleting asks for a second tap. Saves are atomic and every folder name is validated before a path is built. **No file has ever been written to a phone**; the automated tests use a temporary folder on the machine, and the on-device storage path is untested.

Phase 8 adds the grown-up controls: a **Settings** screen that validates and stores the drawing-helper address (used by the next recognition without a restart), a camera permission card shown before AR starts with allow/refused paths, and a safe-area layout so screens clear notches, rounded corners and gesture bars on small phones. **The Android permission dialog has never been shown and no notched screen has been seen.**

Phase 9 is the hardening pass. A device tier now decides the frame cap and how much picture decoding the phone is asked to do; thumbnails are shrunk with a box-average resampler and bounded by both count and size, and are dropped on a low-memory signal. Home can warn that the helper is unreachable, but only after two real transport failures, and Preview offers **Try again** for the same drawing within a three-retry, eight-second budget. Settings gained **Text: normal/large** and **Motion: on/reduced**, contrast maths now chooses a readable ink for every button, and every button has an invisible 48 dp finger target. **None of it has been compiled, rendered or measured**: the tier boundaries, frame caps, memory use and 1.3× layout are designed, not observed. See `docs/HARDENING.md` and `docs/DEVICE_TEST_MATRIX.md`.

Phase 10 adds the release path. A dependency-free release module now owns the store version rules, the four signing requirements, Google Play's listing limits, the privacy policy text and a release gate that refuses a development build, Mono, a missing ARM64 build, an old minimum API, an APK, a missing or stale version code, an unreadable keystore, a non-public policy URL or a placeholder contact. An Editor menu applies the release player settings, runs the gate, builds a signed `.aab` with the keystore read from environment variables, clears the passwords afterwards, and exports the policy and listing. The policy discloses the camera use, drawings sent to the helper and Gemini, local storage, deletion and the absence of accounts, ads and analytics. **No keystore exists here, no bundle has been built or signed, the policy has never been hosted, and the placeholder developer name, contact and URL must be filled in before publishing.** See `docs/RELEASE.md`.

## What exists

| Item | File | Verified? |
| --- | --- | --- |
| Editor version pin | `ProjectSettings/ProjectVersion.txt` | Yes — content checked |
| Package manifest | `Packages/manifest.json` | Structure yes; resolution no |
| Assembly definitions | `Assets/ShakaLaka/*/*.asmdef`, `Assets/Editor/…`, `Assets/Tests/EditMode/…` | Structure yes; compilation no |
| Android player settings bootstrap | `Assets/Editor/ProjectBootstrap.cs` | **No — never compiled** |
| Persistent path helpers | `Assets/ShakaLaka/Core/ShakaLakaPaths.cs` | **No — never compiled** |
| Drawing model, rasteriser, export, screen | `Assets/ShakaLaka/Drawing/*.cs` | **No — tests written, not run** |
| Catalog schema and validation | `Assets/ShakaLaka/Characters/CharacterDefinition.cs`, `CharacterCatalog.cs` | **No — tests written, not run** |
| Catalog loading from StreamingAssets | `Assets/ShakaLaka/Characters/CharacterCatalogLoader.cs`, `CharacterAssetReader.cs` | **No — never compiled** |
| glTF loading and lifetime | `Assets/ShakaLaka/Characters/GLBModelLoader.cs` | **No — glTFast API chosen from docs, not compiled** |
| Animation playback | `Assets/ShakaLaka/Characters/CharacterAnimationController.cs` | **No — never compiled** |
| Character instance and loader service | `Assets/ShakaLaka/Characters/CharacterInstance.cs`, `CharacterLoader.cs` | **No — never compiled** |
| Preview component | `Assets/ShakaLaka/Characters/CharacterPreviewController.cs` | **No — never compiled or seen** |
| Empty catalog | `Assets/StreamingAssets/Characters/catalog.json` | Yes — JSON validated by the verify script |
| Scene factories | `Assets/Editor/DrawingSceneBuilder.cs`, `CharacterPreviewSceneBuilder.cs` | **No — never compiled** |
| Structural checks | `tools/verify-project.mjs` | Yes — runs and passes |
| Backend config, catalog, image validation | `backend/src/config.ts`, `catalog.ts`, `imageValidation.ts` | **Yes — 20 tests pass** |
| Gemini REST client (key server-side) | `backend/src/gemini.ts` | **Yes — request shape asserted against a local stand-in** |
| Recognition mapping and fallback | `backend/src/recognition.ts` | **Yes — tested** |
| Express app, routes, rate limit, errors | `backend/src/app.ts`, `src/server.ts`, `src/routes/recognize.ts` | **Yes — started and probed with curl** |
| Backend env template and docs | `backend/.env.example`, `backend/README.md` | Yes — key declared empty; `.env` untracked |
| AI client: URL, multipart, parsing | `Assets/ShakaLaka/AI/RecognitionRequest.cs`, `RecognitionResponseParser.cs`, `RecognitionModels.cs` | **No — never compiled** |
| AI client: outcome and fallback rules | `Assets/ShakaLaka/AI/RecognitionOutcome.cs`, `RecognitionOutcomeResolver.cs` | **No — tests written, not run** |
| AI client: transport, options, retry service | `Assets/ShakaLaka/AI/HttpRecognitionClient.cs`, `IRecognitionClient.cs`, `RecognitionService.cs`, `RecognitionOptions.cs`, `RecognitionSettings.cs` | **No — never compiled** |
| AI client tests | `Assets/Tests/EditMode/RecognitionTests.cs` | **No — 29 tests written, not run** |
| Flow transitions and shared UI helpers | `Assets/ShakaLaka/App/AppFlow.cs`, `AppUi.cs` | **No — never compiled** |
| Composition root: screens, camera, character preview | `Assets/ShakaLaka/App/AppRoot.cs` | **No — never compiled** |
| Splash, home, processing and preview screens | `Assets/ShakaLaka/App/SplashScreen.cs`, `HomeScreen.cs`, `ProcessingScreen.cs`, `PreviewScreen.cs` | **No — never compiled or seen** |
| Friendly fallback card copy | `Assets/ShakaLaka/App/PreviewCopy.cs` | **No — 13 tests written, not run** |
| App scene factory | `Assets/Editor/AppSceneBuilder.cs` | **No — never compiled** |
| AR status wording and rules | `Assets/ShakaLaka/AR/ArStatus.cs`, `PlacementRules.cs`, `PlacementOrientation.cs` | **No — 13 tests written, not run** |
| AR reticle and placement controller | `Assets/ShakaLaka/AR/ArReticle.cs`, `ArPlacementController.cs` | **No — never compiled; needs a device** |
| AR overlay screen | `Assets/ShakaLaka/App/ArPlacementScreen.cs` | **No — never compiled or seen** |
| AR rig factory and loader switch | `Assets/Editor/ArSceneBuilder.cs` | **No — never compiled or run** |
| AR setup notes | `docs/AR_PLACEMENT.md` | Documentation only |
| Gesture maths, limits and placed pose | `Assets/ShakaLaka/AR/GestureMath.cs`, `ManipulationLimits.cs`, `PlacedManipulation.cs`, `ArManipulationHints.cs` | **No — 16 tests written, not run** |
| Drag, pinch, twist and reset | `Assets/ShakaLaka/AR/ArManipulationController.cs` | **No — never compiled; needs a device** |
| Interaction notes | `docs/AR_INTERACTION.md` | Documentation only |
| Creation storage: ids, limits, metadata, labels, store | `Assets/ShakaLaka/Creations/*` | **No — 20 tests written, not run** |
| Creations list screen | `Assets/ShakaLaka/App/CreationListScreen.cs` | **No — never compiled or seen** |
| Keep it and My creations wiring | `Assets/ShakaLaka/App/PreviewScreen.cs`, `HomeScreen.cs`, `AppRoot.cs` | **No — never compiled** |
| Creation storage notes | `docs/CREATIONS.md` | Documentation only |
| Settings validation and storage | `Assets/ShakaLaka/Settings/BackendAddress.cs`, `SettingsStore.cs` | **No — 8 tests written, not run** |
| Camera permission gate and Android call | `Assets/ShakaLaka/Device/CameraPermissionGate.cs`, `CameraPermissionBackend.cs` | **No — never compiled; Android dialog untested** |
| Safe area and screen-shape scaling | `Assets/ShakaLaka/Layout/SafeAreaMath.cs`, `SafeAreaFitter.cs`, `ScreenLayout.cs` | **No — 4 tests written, not run** |
| Settings and permission screens | `Assets/ShakaLaka/App/SettingsScreen.cs`, `CameraPermissionScreen.cs` | **No — never compiled or seen** |
| Settings and layout notes | `docs/SETTINGS_AND_LAYOUT.md` | Documentation only |
| Device tier, frame cap, thumbnail budget | `Assets/ShakaLaka/Quality/DeviceTier.cs`, `PerformanceProfile.cs`, `ThumbnailPlan.cs`, `TextureResampler.cs` | **No — 16 tests written, not run** |
| Offline monitor and retry budget | `Assets/ShakaLaka/Quality/ConnectionMonitor.cs`, `RetryBudget.cs` | **No — 11 tests written, not run** |
| Comfort settings | `Assets/ShakaLaka/Settings/AccessibilitySettings.cs` | **No — 5 tests written, not run** |
| Contrast and touch-target maths | `Assets/ShakaLaka/Layout/ContrastRatio.cs`, `TouchTargets.cs` | **No — 8 tests written, not run** |
| Finger pad and bounded thumbnail decoding | `Assets/ShakaLaka/App/TouchTargetPad.cs`, `CreationThumbnail.cs` | **No — never compiled** |
| Hardening notes and device matrix | `docs/HARDENING.md`, `docs/DEVICE_TEST_MATRIX.md` | Documentation only |
| Release version, signing and readiness rules | `Assets/ShakaLaka/Release/ReleaseIdentity.cs`, `ReleaseVersion.cs`, `ReleaseSigning.cs`, `ReleaseReadiness.cs` | **No — never compiled; covered by Phase 10 tests, not run** |
| Store listing and privacy policy text | `Assets/ShakaLaka/Release/StoreListing.cs`, `PrivacyPolicy.cs` | **No — covered by Phase 10 tests, not run** |
| Signed AAB menu and document export | `Assets/Editor/ReleaseBuild.cs` | **No — never compiled or executed; no keystore or SDK** |
| Privacy policy, store listing and release runbook | `docs/PRIVACY_POLICY.md`, `docs/STORE_LISTING.md`, `docs/RELEASE.md` | Documentation; developer details still placeholders |

## Tests written (none executed yet)

`Assets/Tests/EditMode/`:

- `StrokeTests`, `StrokeCanvasModelTests`, `CanvasRasterizerTests`, `DrawingExporterTests` (Phase 1).
- `CharacterCatalogTests` (Phase 2): empty catalog, valid entry parsing, case-insensitive lookup, duplicate ids, missing id, non-glb file, path traversal, missing licence, missing attribution trail, malformed JSON, blank JSON, missing `characters` array, empty-catalog reason.

Run them in Unity with **Window → General → Test Runner → EditMode → Run All**.

`backend/test/` holds 20 tests that **have been executed and pass** (`cd backend && npm test`, about 2 s):

- `recognize.test.ts` — health shape, missing/oversized/mislabelled images, a successful match with alternatives, id remapped by name, no-match `422`, model failure `502`, missing key, empty catalog, rate limit `429`, unknown route `404`, magic-byte sniffing, JSON parsing with fences, confidence clamping, catalog licence filtering.
- `gemini.test.ts` — the real client against a local stand-in: key sent only as `x-goog-api-key`, model path, inline image base64, JSON response mode, prompt contains catalog ids, provider errors become `upstream_error` with no provider detail, and no call at all without a key.

`Assets/Tests/EditMode/RecognitionTests.cs` adds 29 EditMode tests for the Unity client: URL joining and rejection, multipart bytes, success and error parsing, confident match, low confidence, a server-flagged fallback, an unknown id remapped to a known alternative, no invented characters, every contract status, an empty catalog, retry policy, and the service flow with a fake transport (retries once, never retries a timeout, never throws, always calls back). **These have not run**: they need the Unity Test Runner.

`Assets/Tests/EditMode/AppFlowTests.cs` adds 13 tests for the flow: only legal transitions are accepted and each raises one event, and the preview card copy is checked for a confident match, a low-confidence guess, a server-flagged fallback, a dead backend both with and without installed characters, and a rejected drawing. **Not run.**

`Assets/Tests/EditMode/ArPlacementTests.cs` adds 13 tests for the AR layer's decisions, none of which need AR Foundation: a tap with no surface does nothing, the second tap cannot place a second creature, re-placement only when allowed, a reset allows a fresh placement, a floor character faces the camera and keeps the surface's up axis, a camera straight overhead leaves the rotation alone, the facing stays flat on the floor, every status has friendly wording, only `ReadyToPlace` invites a tap, an unsupported phone is sent to a grown-up, and the flow allows Preview ↔ Placement but not an early or Processing jump. **Not run.**

`Assets/Tests/EditMode/Phase8Tests.cs` adds 21 tests for Phase 8: the default address, trimming and trailing slashes, HTTPS, seven bad addresses refused with a reason, the unset setting, saving and reloading, a bad edit keeping the good address, reset, the camera starting granted or unknown, asking once, allowing, refusing, the timeout, returning from phone Settings, wording for every state, full-screen and notched safe areas, a broken safe area, tall/wide scaling, and the Home ↔ Settings flow. **Not run.**

`Assets/Tests/EditMode/Phase9Tests.cs` adds 40 tests for Phase 9: unknown hardware treated as Medium, the low/medium/high boundaries, the tier profiles and that no tier removes a feature, reduce-motion keeping the numbers, thumbnail fitting for landscape, portrait, small, empty and missing-limit cases, box-average resampling and its guards, the connection monitor's two-failure threshold and reset, an answer clearing offline, the retry budget and cooldown, reset on a new drawing, comfort defaults and clamping and persistence, 21:1 and 1:1 contrast, the body palette, legible button ink, 48 dp at 160/320/480 dpi, the 144-unit reference pad, and Preview → Processing being allowed while Home → Processing is not. **Not run.**

`Assets/Tests/EditMode/Phase10Tests.cs` adds 25 tests for Phase 10: accepted and refused version names, version-code bounds and forward-only codes, strict parsing, bundle naming, the listing limits and required claims, every privacy topic, placeholder contacts, public HTTPS policy URLs, all four signing values and their names, and the release gate accepting a clean configuration while refusing a development build, Mono, no ARM64, an old API, an APK, a missing or unlisted scene, missing signing, a bad policy URL, a placeholder contact and a stale code. An empty catalog and cleartext HTTP warn but still build. **Not run.**

`Assets/Tests/EditMode/CreationsTests.cs` adds 20 tests for Phase 7 against a temporary folder on disk: saving then listing, the drawing bytes round-tripping, newest-first ordering, the empty list, deleting only one and deleting something already gone, unsafe ids refused everywhere, empty and oversized drawings refused, the creation limit, corrupt metadata skipped, a leftover `.tmp` folder never listed, saving leaving no `.tmp` folder, the folder name winning over metadata, id rules, today/yesterday wording, counts, the flow, and the reopened copy. **Not run.**

`Assets/Tests/EditMode/ArInteractionTests.cs` adds 16 tests for Phase 6, again without AR Foundation or a touch screen: size limits clamp and broken limits fall back, a placed creature starts at its placed pose, dragging changes only position, turning keeps the placed facing, turns wrap, resizing is clamped and relative, reset restores position, facing and size, manipulation before placement is ignored, a wobble is not a drag, a pinch reports the finger spread, a fingers-together pinch is ignored, a quarter twist is 90 degrees, a short finger axis has no direction, angles wrap into one turn, and the hint mentions dragging, pinching and twisting. **Not run.**

## Character catalog: how it behaves

- `catalog.json` lives at `Assets/StreamingAssets/Characters/catalog.json` with `{"version":1,"characters":[]}` today.
- Invalid entries are dropped one at a time with a message in `CharacterCatalog.Errors`; a bad row never removes good ones.
- A missing catalog file is a warning and an empty catalog, not an exception, so the app always boots.
- `verify-project.mjs` fails if an entry names a missing `.glb`, lacks a licence, or if any `.glb` in the project is unlisted — this is what stops a fabricated asset entering the repo.
- Loading uses `UnityWebRequest` on Android (StreamingAssets lives inside the APK) and file reads elsewhere.
- Animation uses `AnimationMethod.Legacy`, because Mecanim needs an `AnimatorController` asset that cannot be generated at runtime.

## Phase 3 backend: what is real

- `POST /api/v1/recognize` accepts `multipart/form-data` with an `image` field and optional `locale`.
- The uploaded file is checked three ways before any model call: declared content type, 4 MB size limit (enforced during upload), and real magic bytes. Non-PNG/JPEG bytes are rejected.
- The Gemini request uses `x-goog-api-key` server-side, a catalog-aware prompt, and structured JSON output. The key is never in a response, a log line or the repo.
- The model's ids are checked against the app's `catalog.json`; invented ids are dropped. If a label matches a catalog display name or slug, the answer is remapped with `source: "catalog"` and `fallback: true`.
- Every failure maps to the documented code: `invalid_image` 400, `unsupported_media` 415, `unrecognized` 422, `rate_limited` 429, `upstream_error` 502, `internal_error` 500, `not_found` 404. Provider details stay in the server log.
- Per-IP rate limiting (default 20 requests/minute), request ids, structured logs with timings, graceful shutdown.
- `GET /health` reports catalog size and whether recognition is actually configured.

Verified here: `npm run build` succeeds, `npm test` reports 20/20 passing, and the built server answers `/health` (200), an empty-catalog recognition (422) and a mislabelled upload (415) over real HTTP.

Not verified: a live call to Google. Without `GEMINI_API_KEY` the server deliberately answers `502` rather than pretending.

## Unity AI client (Phase 3): behaviour

`Assets/ShakaLaka/AI/` is the only code that knows the backend exists.

- Entry point is the coroutine `RecognitionService.Recognize(pngBytes, callback)`. It always calls back once with a `RecognitionOutcome`; a thrown transport, a dead server or an empty catalog becomes a friendly status, never an exception.
- Timeout is 20 seconds per attempt (`UnityWebRequest.timeout`). Exactly one retry happens, and only when no HTTP response arrived at all (connection failure). Timeouts, 4xx and 5xx are not retried; a timeout has already spent its 20 seconds.
- Confidence threshold is 0.4. A match below it is `LowConfidence`: the character is still offered, but the copy asks "Is this your creature?". A server `fallback: true` is always treated as unsure, even at high confidence.
- The backend's id must exist in the local catalog. An unknown primary id falls back to the first known alternative; if nothing is known, the outcome is `Unavailable` and no character is invented.
- Fallback character is the first catalog entry. With an empty catalog there is no character and the message says a grown-up must install one, so the app never shows a broken card.
- Status mapping: `400`/`415` → draw again (no character), `422` → not recognised (offers a friend), `429` → wait a moment, `5xx`/`404`/network/timeout/malformed → helper unavailable (offers a friend).
- The backend URL comes from `PlayerPrefs` key `shakalaka.ai.backend-url`; the default `http://10.0.2.2:8080` is the Android emulator's alias for the host machine. A physical device needs the computer's LAN address, which the Phase 8 settings screen saves.
- Only ids, statuses, attempt counts and timings are logged. The drawing and the key never are.

## App flow (Phase 4): behaviour

- One scene holds the whole flow: Splash → Home → Drawing → Processing → Preview. **Shaka Laka → Scenes → Create App Scene** creates it; every screen is built at runtime, so the scene file only holds a camera, light and the root object.
- The catalog is loaded once at startup, with a 5-second cap so a slow file mount cannot leave a child on the splash screen. Home reports how many friends are installed, including the honest empty state.
- The drawing screen gained a **Use it** button and a `Submitted` event. It exports the existing transparent PNG and refuses an empty page.
- Processing shows the drawing framed on white, animates its text, and offers **Stop waiting** back to the drawing. A result moves to Preview; the screen is never a dead end.
- Preview loads the matched character into a small stage and turns it slowly. The camera switches from orthographic (menus) to a perspective frame sized for a 0.2–0.6 m character.
- Fallback card rules live in `PreviewCopy`: confident match celebrates; low confidence asks "Is this your creature?"; a server-flagged fallback says it was not sure; unrecognised, rate-limited and unavailable all keep the copy friendly and offer the drawing plus whichever friend is installed; with no characters it says a grown-up needs to add one.
- Every navigation path disposes the texture and the loaded character, and cancels an in-flight character load.
- **Fixed while wiring this:** UGUI pointer events need an `EventSystem`, and the Phase 1 drawing scene never created one — the drawing surface would have received no finger. Both scene factories now add one, and the verify script fails if the drawing factory loses it.

Not verified: none of this has been compiled, rendered or touched. Layout at 1080×1920 is a guess until the scene is opened, and small-screen behaviour is unknown.

## AR placement (Phase 5): behaviour

- Preview shows **Put it in your room** only after a character has loaded and only when the scene contains an AR rig. Otherwise the button stays hidden rather than opening a dead camera screen.
- Placement is one more screen in the same scene: Preview → Placement → Preview or Home. The flow refuses every other transition.
- The AR rig (AR Session, XR Origin, AR camera, raycast/plane/anchor managers) is built by the scene factory and left **inactive**. Starting placement switches it on and turns the menu camera off; leaving destroys the anchor with its stage and switches the rig off again, so ARCore stops holding the camera.
- Each frame the controller maps `ARSession.state` to one of eight statuses and shows one friendly line: starting, searching for the floor, ready to tap, placed, tracking lost, unsupported, unavailable.
- Surface hits come from `ARRaycastManager` against `PlaneWithinPolygon | PlaneWithinBounds`. The first hit is turned so the character stands on the plane and faces the child (`PlacementOrientation.FaceCamera`).
- A tap places once: the stage transform moves, an `ARAnchor` component is added to it, and the reticle disappears. Taps on buttons are ignored through `EventSystem.IsPointerOverGameObject`.
- All wording and all placement rules are plain C# in `ShakaLaka.AR`, with 13 EditMode tests written.

Not verified: nothing here has been compiled, started or touched on a phone. `docs/AR_PLACEMENT.md` lists the setup a developer must do (ARCore loader, URP AR Background Renderer Feature, ARM64, API 24+, a supported device).

## AR interaction (Phase 6): behaviour

- The moment the character is anchored, `AppRoot` hands the character inside the stage to `ArManipulationController`, the overlay switches to the drag/pinch/twist hint and **Put it back** appears.
- One finger drags the creature along detected planes, offset by wherever it was grabbed, with a 16-pixel dead zone so a tap cannot nudge it. Two fingers pinch it between 0.5× and 2× its placed size and twist it, with the turn wrapped to -180..180 and a guard for fingers that start too close to measure.
- Gestures start only on a fresh touch that did not begin on a button, so a pinch does not continue as a drag and a tap on **Put it back** cannot move the creature.
- Gestures change the character's local pose inside the anchored stage, never the stage itself, so ARCore's anchor and the fingers never write the same transform. The reset restores the placed pose without touching the anchor.
- All gesture maths and the placed pose are plain C# in `ShakaLaka.AR`, with 16 EditMode tests written (`docs/AR_INTERACTION.md`).

Not verified: nothing here has been compiled or touched. The thresholds, the feel of edge-of-plane drags and the twist direction are unmeasured; the twist sign may need flipping after a device test.

## Saved creations (Phase 7): behaviour

- **Keep it** appears on Preview only once a character has loaded and only for a drawing just made; a reopened creation never offers to save a duplicate. Success locks the button to **Saved!**.
- Each creation is a folder under `persistentDataPath/creations/<id>/` holding `drawing.png` and `metadata.json` (version, id, UTC time, character id, character name).
- Saves write into `<id>.tmp/` and then rename the folder, so a half-written creation can never appear in the list.
- **My creations** lists the newest first with the child's picture, the friend's name and a friendly date. It is capped at twenty thumbnails; older rows still open, with a `?` instead of a picture.
- **Open** reads both files back and shows the saved preview, with **Your creature is back**. If that character is no longer installed, the drawing is framed and the copy says the friend is not installed any more.
- **Delete** needs two taps within four seconds, then removes the folder and refreshes the list.
- Ids are validated before any path is built (letters, digits, `-`, `_`, never a leading dot), the folder name always wins over the metadata, and the drawing is always read from the fixed `drawing.png`.
- Limits: 100 creations of at most 8 MB each.
- All storage logic is in `ShakaLaka.Creations`, which references only `ShakaLaka.Core`; the app owns the screens and the timing.

Not verified: nothing here has been compiled or run. No file has been written to a phone, and Android permissions, free-space failures, backup behaviour, restart survival and thumbnail memory are all untested. `docs/CREATIONS.md` lists what to check on a device.

## Settings, camera and layout (Phase 8): behaviour

- Home has a small **Settings** button. The screen shows the drawing-helper address, **Save address**, **Use the default** and **Back**. Saving validates the address, stores it under the same PlayerPrefs key recognition uses, and rebuilds the recognition service so the next drawing uses it.
- Accepted addresses are absolute `http://` or `https://` with a host, no spaces, no query or fragment; spaces are trimmed and trailing slashes removed. Bad input stays on screen with a reason and never overwrites a good address.
- **Put it in your room** now asks for the camera first: the AR rig stays off while a card explains why the camera is needed, with **Allow camera** / **Not now**. Allowed starts AR immediately with the loaded character; refused explains the Settings route and offers **Try again**.
- A request with no answer is treated as refused after 25 seconds. The Android backend uses Unity's built-in `Android.Permission` API behind a platform guard; every other platform reports the camera as allowed.
- Each canvas has a safe-area container driven by `Screen.safeArea`, so the flow screens, the AR overlay, the camera card and the drawing toolbar clear notches and gesture bars. The scaler scales by width on tall phones and by height on wide screens instead of using one fixed blend.
- Settings, device and layout are separate assemblies; `ShakaLaka.Device` and `ShakaLaka.Layout` reference nothing project-level, and the app is still the only composition root.

Not verified: no Android permission dialog has been shown, no notched or extra-tall screen has been rendered, and the keyboard has never been open over the settings field. Cleartext HTTP on Android 9+ and the manifest's CAMERA entry are device checks; see `docs/SETTINGS_AND_LAYOUT.md`.

## What does not exist

- **Any 3D asset at all.** The catalog is empty; nothing has been loaded by this code, and therefore recognition has no valid id to return yet.
- Touch-tested UI: the screens exist in code but have never been rendered, so layout, safe areas, large text and small-screen behaviour are unknown.
- Screen-reader support: TalkBack is **not** wired up. UGUI needs explicit accessibility nodes and there is no device to verify them; `docs/DEVICE_TEST_MATRIX.md` records the gap rather than claiming support.
- A live Gemini response: no API key exists in this workspace.
- Verified AR: no ARCore session has run, no plane has been detected, no anchor has been created, and no gesture has ever reached the interaction controller. Plane visuals do not exist either.
- A signed release: no keystore, no `.aab` and no store upload exist here.
- A hosted privacy policy, a real developer identity, an app icon, a feature graphic and screenshots.
- A published store listing and a closed test (Phase 10's remaining console work).
- Release build, `.meta` files, `packages-lock.json`, generated `ProjectSettings/*.asset` — Unity creates these on first open and they must be committed then.

## Unverified risks in Phase 2

1. **glTFast API**: `GltfImport`, `LoadGltfBinary(byte[], Uri, ImportSettings, CancellationToken)`, `InstantiateMainSceneAsync(Transform)`, `ImportSettings.AnimationMethod` and `AnimationMethod.Legacy` were taken from the official 6.x docs, not compiled. If a signature moved in 6.21, this is where it will fail.
2. **Animation mounting**: `CharacterAnimationController` expects glTFast's legacy path to attach an `Animation` component with clips. If a model has no clips, `HasAnimation` is false and the preview says so — but the animation itself is unproven.
3. **Scale and framing**: the preview camera is framed for a 0.2–0.6 m character, per the asset policy. A model at a different scale will look too large or too small until the asset is fixed or normalisation is added in Phase 5.
4. **StreamingAssets on Android**: the `file://` + jar path behaviour of `UnityWebRequest` is standard but has not been exercised here.
5. **No caching**: every load creates its own glTF import, so preview → AR transitions will re-read the file. Acceptable for now; measure before optimising.

## Next step

1. Drop a licensed `.glb` file plus its catalog row into the project; the backend picks the id up on restart with no code change.
2. Put a real key in `backend/.env` (`GEMINI_API_KEY=`) and send one real drawing through `POST /api/v1/recognize` to confirm Gemini maps it to that id. This is the only step that can prove recognition works.
3. Open the project in Unity, create the App scene (**Shaka Laka → Scenes → Create App Scene**), run the EditMode tests (Window → General → Test Runner → Run All) and fix whatever the compiler reports — no C# here has ever been compiled.
4. Play the App scene with the backend stopped: drawing, **Use it** and the friendly fallback card should all work. Then start the backend with your key and a real character, and repeat.
5. Follow `docs/AR_PLACEMENT.md`, build for a physical ARCore phone, and confirm the floor is found, a tap places the character and it stays put when you walk around. That is the only way to verify Phase 5.
6. With the character placed, follow `docs/AR_INTERACTION.md`: drag it, pinch it to both limits, twist it both ways, press **Put it back**, and check the twist turns the creature the way the fingers do (if not, flip one sign in `HandlePinch`). That is the only way to verify Phase 6.
7. Follow `docs/CREATIONS.md`: save a drawing, force-stop the app, reopen **My creations**, open the creation again, delete it, and confirm the folder is gone after a restart. That is the only way to verify Phase 7.
8. Follow `docs/SETTINGS_AND_LAYOUT.md`: set the helper address from the phone, deny and then allow the camera, and check a notched phone and the settings keyboard. That is the only way to verify Phase 8.
9. Work through `docs/DEVICE_TEST_MATRIX.md`: the offline notice, **Try again**, large text, reduced motion, the 48 dp pads, thumbnail memory and the low-memory path. Measure real frame time on each tier; adjust the caps in `PerformanceProfile` only from those numbers. That is the only way to verify Phase 9.
10. Follow `docs/RELEASE.md`: create and back up an upload keystore, set the nine environment variables, apply the release settings, validate, build the signed `.aab`, verify it with `jarsigner`, fill the real developer name, contact and hosted policy URL, add the store graphics, and run a closed test. No bundle has ever been produced here, so expect first-run Gradle or Unity errors and fix them on the machine, not by guesswork.
