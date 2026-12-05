# Architecture

Target: one Android app, one small backend, no accounts in v1.

```
┌─────────────────────────── Unity app (Android, IL2CPP, ARCore) ───────────────────────────┐
│                                                                                           │
│  App (composition root)                                                                   │
│   ├─ AppBootstrap / NavigationManager / screens (UGUI)                                    │
│   ├─ Drawing      canvas + touch input → PNG capture (transparent background)             │
│   ├─ AI           GeminiClient → multipart POST /api/v1/recognize → RecognitionResult     │
│   ├─ Characters   AssetCatalog (curated .glb) → GLBModelLoader (glTFast) → animation      │
│   ├─ Creations    creation folders: drawing.png + metadata.json (save/list/open/delete)   │
│   ├─ Settings     backend address + comfort prefs (validated, PlayerPrefs)                 │
│   ├─ Quality      device tier, frame cap, thumbnail budget, offline monitor, retry budget   │
│   ├─ Release      version/signing rules, store listing copy, privacy policy, release gate   │
│   ├─ AR           ARSession / plane detection / placement / tap interaction               │
│   └─ Core         shared models, result types, JSON metadata, storage paths               │
│                                                                                           │
│  Local persistence: Application.persistentDataPath/creations/<id>/  (drawing.png +       │
│  metadata.json + character.glb reference)                                                 │
└───────────────────────────────────────────────────────────────────────────────────────────┘
                                        │  HTTPS (multipart image, no key in the app)
                                        ▼
┌──────────────────────────── Node + Express + TypeScript ──────────────────────────────────┐
│  POST /api/v1/recognize   validate → Gemini Vision (structured prompt) → map to catalog   │
│  GET  /health             liveness                                                        │
│  Secrets: GEMINI_API_KEY in backend/.env (never shipped, never committed)                 │
└───────────────────────────────────────────────────────────────────────────────────────────┘
```

## Module boundaries (assembly definitions)

| Assembly | May reference | Responsibility |
| --- | --- | --- |
| `ShakaLaka.Core` | nothing project-level | Data contracts, storage paths, small utilities |
| `ShakaLaka.Drawing` | Core | Drawing surface state, stroke input, PNG export |
| `ShakaLaka.AI` | Core | Backend HTTP client, request/response models |
| `ShakaLaka.Characters` | Core, glTFast | Curated catalog (`StreamingAssets/Characters/catalog.json`), GLB loading, animation |
| `ShakaLaka.Creations` | Core | Saved creations in persistent storage: metadata, atomic save, list, reopen, delete |
| `ShakaLaka.Settings` | Core | Backend address validation and storage; text-size and reduce-motion preferences |
| `ShakaLaka.Device` | nothing project-level | Camera permission decisions and the Android permission call |
| `ShakaLaka.Layout` | nothing project-level | Safe-area insets, screen-shape scaling, WCAG contrast maths, 48 dp touch-target maths |
| `ShakaLaka.Quality` | nothing project-level | Device tier, frame cap, thumbnail limits, connection monitor, retry budget |
| `ShakaLaka.Release` | nothing project-level, no engine | Store version rules, signing requirements, listing copy and limits, privacy policy, release gate |
| `ShakaLaka.AR` | Core, AR Foundation, ARCore subsystems, XR CoreUtils | AR session, plane raycasts, placement, anchoring, drag/pinch/twist interaction, status wording |
| `ShakaLaka.App` | all of the above + UGUI | Bootstrapping, navigation, screens, wiring |
| `ShakaLaka.Editor` | Core, App, Release (Editor platform only) | Build settings, environment validation, signed release build and document export |
| `ShakaLaka.Tests.EditMode` | Core, Characters, Quality, Release, test framework | Edit-mode tests |

`ShakaLaka.App` is the only composition root. Feature assemblies do not reference each other, so drawing code cannot reach AR code directly; the app passes data between them. In particular `ShakaLaka.AR` does not reference `ShakaLaka.App`: it exposes events (`StatusChanged`, `Placed`), takes a transform to place, and is started, reset and stopped by the app, which owns the overlay and decides when AR may run.

Interaction follows the same split. `ArPlacementController` anchors the stage it is given; `ArManipulationController` changes only the character inside that stage, so ARCore's anchor and the child's fingers never write the same transform. The gesture maths (`GestureMath`, `ManipulationLimits`, `PlacedManipulation`) is plain C# with no AR Foundation types, so it is testable without a device.

## Key design decisions

1. **The app never holds a Gemini key.** The image goes to our backend; the backend talks to Gemini. This keeps the credential revocable and out of the APK.
2. **Canned catalog, not generated meshes.** Gemini's job is recognition (map a drawing to a curated character id), not mesh generation. Every character is a hand-picked, licensed `.glb`; see `ASSET_POLICY.md`.
3. **Deterministic fallback.** If the network or the backend fails, recognition returns the closest catalog match with a confidence flag so the app can still show something and say so, rather than dead-ending a child mid-flow.
4. **Local-first storage.** A creation is a folder on the device with its drawing, metadata and character reference. No login, no sync in v1.
5. **No scene magic.** AR rig, catalog and navigation are wired by explicit code, not by relying on hand-edited scene YAML that cloud tooling cannot validate.

## Not decided yet (deliberately)

- How the curated catalog is delivered (streaming assets vs downloaded and cached).
- Whether the GLB is embedded in a creation folder or referenced by catalog id.
- Analytics, crash reporting, localization.

These are resolved in Phase 2/4 when real constraints (asset size, licensing terms) are known.
