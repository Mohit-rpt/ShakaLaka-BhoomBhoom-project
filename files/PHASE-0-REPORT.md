# Phase 0 report — Shaka Laka Bhoom Bhoom

## What Phase 0 produced

A Unity project skeleton that Unity can open, plus the documentation and checks that keep later phases honest.

- **Unity 6.3 LTS pinned** to editor `6000.3.29f1`.
- **Packages declared** with versions checked against Unity's package registry: URP 17.3.0, AR Foundation 6.3.5, ARCore 6.3.5, XR Management 4.6.1, glTFast 6.21.0, uGUI 2.0.0, Test Framework 1.4.6.
- **Eight module boundaries** (assembly definitions) so drawing code, AI code, character code, AR code and the app shell stay separated:
  Core, Drawing, AI, Characters, AR, App, Editor, Tests.
- **One editor script** (`Assets/Editor/ProjectBootstrap.cs`) that applies the Android settings on first open — bundle id `com.shakalaka.bhoombhoom`, IL2CPP, ARM64 + ARMv7, min API 25, Vulkan then GLES3, linear colour, portrait, internet permission — plus two menu items to re-apply the settings and to check the Android SDK/NDK/JDK.
- **A verify script**: `node tools/verify-project.mjs`.
- **Documentation**: README, environment audit, architecture, roadmap (10 phases), development status, Unity/Android setup guide, asset policy, planned API contract.

No gameplay, no AI call, no AR scene, no 3D model and no APK exists yet. That is deliberate: Phase 0 was the foundation only.

## What was checked, and what was not

Checked:
- `node tools/verify-project.mjs` → 5 checks passed, 6 warnings, **0 errors**. It confirms the editor pin, the package manifest, that all eight assemblies parse and resolve their references, and that no API keys or secrets are committed.
- Package versions were confirmed to exist in Unity's registry (6.3.5, 17.3.0, 6.21.0 all resolve).

Not checked, and cannot be checked here:
- **No C# was compiled.** There is no Unity Editor in this environment, so `ProjectBootstrap.cs` is verified by inspection only.
- **The project has never been opened in Unity**, so no `ProjectSettings` asset files, `.meta` files or package lock exist yet. Unity generates them on first open and they should be committed then.
- No Android build, no device test, no ARCore session.

## What you need to do next

1. Install **Unity Hub**, then Unity **6.3 LTS (6000.3.29f1)** with the **Android Build Support** module (Android SDK & NDK Tools + OpenJDK).
2. Open this folder in Unity Hub and let the first import finish (several minutes). Check the Console.
3. Run **Shaka Laka → Apply Android Player Settings**, then **Shaka Laka → Validate Environment**.
4. Commit the generated `ProjectSettings` files and `.meta` files.

## Phase 1 (next phase) — drawing

The child draws on a full-screen canvas with a finger: brush selection, colour, undo, clear, and export of a clean transparent PNG. Unit tests for the stroke model. This is first because it has no external dependency and can be judged by eye.

## Things only you can supply, later

- A **Gemini API key** for the backend (Phase 3). It stays on the server, never in the app.
- **Licensed 3D character files** (`.glb`) with a documented licence (Phase 2). I will not invent models; the asset policy requires a real source and licence for each one.
- An **ARCore-supported Android phone** for the AR phases (5 and 6).
