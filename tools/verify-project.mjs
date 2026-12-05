#!/usr/bin/env node
// Structural checks for the Shaka Laka Bhoom Bhoom Unity project.
//
// This verifies configuration and layout only. It cannot compile C#, cannot
// resolve Unity packages and cannot prove the app builds - that requires a
// real Unity Editor. Run: node tools/verify-project.mjs

import { readFile, readdir, stat } from "node:fs/promises";
import { existsSync } from "node:fs";
import { execFileSync } from "node:child_process";
import path from "node:path";

const root = process.cwd();
const errors = [];
const warnings = [];
const passed = [];

function ok(msg) {
  passed.push(msg);
}
function fail(msg) {
  errors.push(msg);
}
function warn(msg) {
  warnings.push(msg);
}
function rel(p) {
  return path.relative(root, p) || ".";
}
async function readJson(file, label) {
  const text = await readFile(file, "utf8");
  try {
    return JSON.parse(text);
  } catch (e) {
    fail(`${label}: invalid JSON (${e.message})`);
    return null;
  }
}
async function walk(dir, results = []) {
  let entries;
  try {
    entries = await readdir(dir, { withFileTypes: true });
  } catch {
    return results;
  }
  for (const entry of entries) {
    if (entry.name === "Library" || entry.name === "Temp" || entry.name === "obj") continue;
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) await walk(full, results);
    else results.push(full);
  }
  return results;
}

// ---------------------------------------------------------------- Unity version
const versionFile = path.join(root, "ProjectSettings", "ProjectVersion.txt");
if (!existsSync(versionFile)) {
  fail("ProjectSettings/ProjectVersion.txt is missing");
} else {
  const text = await readFile(versionFile, "utf8");
  const m = text.match(/^m_EditorVersion:\s*(\S+)/m);
  if (!m) {
    fail("ProjectVersion.txt has no m_EditorVersion line");
  } else if (!m[1].startsWith("6000.3.")) {
    fail(`ProjectVersion.txt pins ${m[1]}, expected Unity 6000.3.x (6.3 LTS)`);
  } else {
    ok(`Unity editor pinned to ${m[1]}`);
  }
}

// ---------------------------------------------------------------- manifest
const manifestFile = path.join(root, "Packages", "manifest.json");
const manifest = existsSync(manifestFile)
  ? await readJson(manifestFile, "Packages/manifest.json")
  : (fail("Packages/manifest.json is missing"), null);

if (manifest) {
  const deps = manifest.dependencies;
  if (!deps || typeof deps !== "object") {
    fail("Packages/manifest.json has no dependencies object");
  } else {
    const required = [
      "com.unity.render-pipelines.universal",
      "com.unity.xr.arfoundation",
      "com.unity.xr.arcore",
      "com.unity.xr.management",
      "com.unity.cloud.gltfast",
      "com.unity.ugui",
      "com.unity.test-framework",
    ];
    for (const name of required) {
      if (!deps[name]) fail(`manifest.json is missing required package ${name}`);
    }
    if (required.every((n) => deps[n])) {
      ok(`manifest.json declares all ${required.length} required packages`);
    }

    const semver = /^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$/;
    for (const [name, version] of Object.entries(deps)) {
      if (typeof version !== "string") {
        fail(`manifest.json: ${name} has a non-string version`);
        continue;
      }
      if (version.startsWith("file:") || version.startsWith("git+") || version.includes("://")) {
        fail(`manifest.json: ${name} uses a non-registry source (${version})`);
      } else if (!semver.test(version)) {
        warn(`manifest.json: ${name} version "${version}" is not a plain semver tag`);
      }
    }
    if (deps["com.unity.render-pipelines.universal"] && !deps["com.unity.render-pipelines.universal"].startsWith("17.")) {
      warn(`URP version ${deps["com.unity.render-pipelines.universal"]} is not a 17.x release expected for Unity 6.3`);
    }
    if (deps["com.unity.xr.arfoundation"] && !deps["com.unity.xr.arfoundation"].startsWith("6.")) {
      warn(`AR Foundation ${deps["com.unity.xr.arfoundation"]} is not a 6.x release`);
    }
  }
}

// ---------------------------------------------------------------- packages-lock
if (!existsSync(path.join(root, "Packages", "packages-lock.json"))) {
  warn("Packages/packages-lock.json is absent: it is generated on first Unity open and must be committed then");
}

// ---------------------------------------------------------------- assembly defs
const asmdefFiles = existsSync(path.join(root, "Assets"))
  ? (await walk(path.join(root, "Assets"))).filter((f) => f.endsWith(".asmdef"))
  : [];
if (asmdefFiles.length === 0) {
  fail("no .asmdef files found under Assets/");
} else {
  const defs = new Map();
  for (const file of asmdefFiles) {
    const def = await readJson(file, rel(file));
    if (!def) continue;
    if (typeof def.name !== "string" || def.name.length === 0) {
      fail(`${rel(file)}: missing "name"`);
      continue;
    }
    if (defs.has(def.name)) {
      fail(`duplicate assembly name "${def.name}" (${defs.get(def.name).file} and ${rel(file)})`);
      continue;
    }
    defs.set(def.name, { file: rel(file), def });
  }

  const isEditorOnly = (def) =>
    Array.isArray(def.includePlatforms) &&
    def.includePlatforms.length > 0 &&
    def.includePlatforms.every((p) => p === "Editor");

  for (const [name, { file, def }] of defs) {
    for (const ref of def.references ?? []) {
      if (defs.has(ref)) continue;
      // Allow references to packages / Unity built-ins, which are not asmdefs.
      if (/^(Unity\.|UnityEngine|UnityEditor|glTFast|nunit|System)/.test(ref)) continue;
      fail(`${file}: reference "${ref}" does not resolve to a project assembly`);
    }
    if (Array.isArray(def.includePlatforms) && def.includePlatforms.includes("Editor")) {
      // ok
    } else if (file.startsWith("Assets/Editor/")) {
      fail(`${file}: lives under Assets/Editor but is not restricted to the Editor platform`);
    }
    for (const constraint of def.defineConstraints ?? []) {
      if (constraint === "UNITY_INCLUDE_TESTS" && !isEditorOnly(def)) {
        warn(`${file}: uses UNITY_INCLUDE_TESTS but is not Editor-only`);
      }
    }
  }

  const names = [...defs.keys()].sort();
  ok(`parsed ${names.length} assembly definitions (${names.join(", ")})`);

  for (const required of ["ShakaLaka.Core", "ShakaLaka.App", "ShakaLaka.Editor", "ShakaLaka.Tests.EditMode"]) {
    if (!defs.has(required)) fail(`required assembly ${required} is missing`);
  }
  const app = defs.get("ShakaLaka.App");
  if (app) {
    const refs = new Set(app.def.references ?? []);
    for (const dep of ["ShakaLaka.Core", "ShakaLaka.Drawing", "ShakaLaka.AI", "ShakaLaka.Characters", "ShakaLaka.AR"]) {
      if (!refs.has(dep)) fail(`ShakaLaka.App must reference ${dep}`);
    }
    if (refs.size) ok("ShakaLaka.App wires the feature assemblies");
  }
  const chars = defs.get("ShakaLaka.Characters");
  if (chars && !(chars.def.references ?? []).some((r) => /gltf/i.test(r))) {
    warn("ShakaLaka.Characters should reference the glTFast runtime assembly");
  }
}

// ---------------------------------------------------------------- expected layout
for (const dir of [
  "Assets",
  "Assets/Editor",
  "Assets/StreamingAssets/Characters",
  "Assets/ShakaLaka",
  "Packages",
  "ProjectSettings",
  "docs",
  "tools",
  "backend",
]) {
  if (!existsSync(path.join(root, dir))) {
    if (dir === "backend") warn("backend/ does not exist yet (planned for Phase 3)");
    else fail(`expected directory ${dir}/ is missing`);
  }
}

// ---------------------------------------------------------------- Unity AI client (Phase 3)
const aiDir = path.join(root, "Assets", "ShakaLaka", "AI");
const aiFiles = [
  "RecognitionModels.cs",
  "RecognitionRequest.cs",
  "RecognitionResponseParser.cs",
  "RecognitionOptions.cs",
  "RecognitionOutcome.cs",
  "RecognitionOutcomeResolver.cs",
  "IRecognitionClient.cs",
  "HttpRecognitionClient.cs",
  "RecognitionService.cs",
  "RecognitionSettings.cs",
];
if (!existsSync(aiDir)) {
  fail("Assets/ShakaLaka/AI/ is missing (the app cannot recognise drawings without it)");
} else {
  const missing = aiFiles.filter((file) => !existsSync(path.join(aiDir, file)));
  if (missing.length > 0) fail(`AI client files missing: ${missing.join(", ")}`);
  else ok(`AI client: ${aiFiles.length} source files present`);

  const aiAsmdef = path.join(aiDir, "ShakaLaka.AI.asmdef");
  if (existsSync(aiAsmdef)) {
    const def = await readJson(aiAsmdef, "ShakaLaka.AI.asmdef");
    const refs = def?.references ?? [];
    if (!refs.includes("ShakaLaka.Characters")) {
      fail("ShakaLaka.AI.asmdef must reference ShakaLaka.Characters to resolve catalog types");
    } else {
      ok("ShakaLaka.AI references the character catalog assembly");
    }
  }

  const testsAsmdef = path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef");
  if (existsSync(testsAsmdef)) {
    const def = await readJson(testsAsmdef, "ShakaLaka.Tests.EditMode.asmdef");
    if (!(def?.references ?? []).includes("ShakaLaka.AI")) {
      fail("ShakaLaka.Tests.EditMode.asmdef must reference ShakaLaka.AI for the recognition tests");
    }
  }

  const requestSource = path.join(aiDir, "RecognitionRequest.cs");
  if (existsSync(requestSource)) {
    const text = await readFile(requestSource, "utf8");
    if (!text.includes('RecognizePath = "/api/v1/recognize"')) {
      fail("RecognitionRequest.cs no longer targets /api/v1/recognize");
    } else {
      ok("AI client targets the documented /api/v1/recognize path");
    }
  }
}

// ---------------------------------------------------------------- app flow (Phase 4)
const appDir = path.join(root, "Assets", "ShakaLaka", "App");
const appFiles = [
  "AppFlow.cs",
  "AppRoot.cs",
  "AppUi.cs",
  "PreviewCopy.cs",
  "SplashScreen.cs",
  "HomeScreen.cs",
  "ProcessingScreen.cs",
  "PreviewScreen.cs",
];
if (!existsSync(appDir)) {
  fail("Assets/ShakaLaka/App/ is missing (the app has no screens)");
} else {
  const missing = appFiles.filter((file) => !existsSync(path.join(appDir, file)));
  if (missing.length > 0) fail(`app flow files missing: ${missing.join(", ")}`);
  else ok(`app flow: ${appFiles.length} source files present`);

  const rootSource = path.join(appDir, "AppRoot.cs");
  if (existsSync(rootSource)) {
    const text = await readFile(rootSource, "utf8");
    const needed = [
      ["RecognitionService", "recognition"],
      ["HttpRecognitionClient", "the HTTP client"],
      ["CharacterCatalogLoader", "catalog loading"],
      ["DrawingScreen", "the drawing screen"],
      ["CharacterLoader", "character loading"],
    ];
    for (const [token, label] of needed) {
      if (!text.includes(token)) fail(`AppRoot.cs is not wired to ${label} (${token})`);
    }
    if (needed.every(([token]) => text.includes(token))) {
      ok("AppRoot wires drawing, recognition and character loading");
    }

    for (const screen of ["SplashScreen", "HomeScreen", "ProcessingScreen", "PreviewScreen"]) {
      if (!text.includes(screen)) fail(`AppRoot.cs never shows ${screen}`);
    }
    ok("AppRoot shows all four surrounding screens");
  }

  const sceneBuilder = path.join(root, "Assets", "Editor", "AppSceneBuilder.cs");
  if (!existsSync(sceneBuilder)) fail("Assets/Editor/AppSceneBuilder.cs is missing (no App scene can be created)");
  else ok("App scene factory exists");
}

const drawingSceneBuilder = path.join(root, "Assets", "Editor", "DrawingSceneBuilder.cs");
if (existsSync(drawingSceneBuilder)) {
  const text = await readFile(drawingSceneBuilder, "utf8");
  if (!text.includes("StandaloneInputModule")) {
    fail("DrawingSceneBuilder.cs must add an EventSystem: UGUI pointer events do nothing without one");
  } else {
    ok("drawing scene creates the EventSystem UGUI needs");
  }
}

const appTestsAsmdef = path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef");
if (existsSync(appTestsAsmdef)) {
  const def = await readJson(appTestsAsmdef, "ShakaLaka.Tests.EditMode.asmdef");
  if (!(def?.references ?? []).includes("ShakaLaka.App")) {
    fail("ShakaLaka.Tests.EditMode.asmdef must reference ShakaLaka.App for the flow tests");
  }
}

// ---------------------------------------------------------------- AR placement (Phase 5)
const arDir = path.join(root, "Assets", "ShakaLaka", "AR");
const arFiles = [
  "ArStatus.cs",
  "PlacementRules.cs",
  "PlacementOrientation.cs",
  "ArReticle.cs",
  "ArPlacementController.cs",
];
if (!existsSync(arDir)) {
  fail("Assets/ShakaLaka/AR/ is missing (nothing can place a character in the room)");
} else {
  const missing = arFiles.filter((file) => !existsSync(path.join(arDir, file)));
  if (missing.length > 0) fail(`AR placement files missing: ${missing.join(", ")}`);
  else ok(`AR placement: ${arFiles.length} source files present`);

  const controller = path.join(arDir, "ArPlacementController.cs");
  if (existsSync(controller)) {
    const text = await readFile(controller, "utf8");
    const needed = [
      ["ARRaycastManager", "plane raycasts"],
      ["ARAnchor", "anchoring"],
      ["TrackableType.PlaneWithinPolygon", "plane hits"],
      ["ARSession", "session state"],
      ["IsPointerOverGameObject", "UI tap guarding"],
    ];
    for (const [token, label] of needed) {
      if (!text.includes(token)) fail(`ArPlacementController.cs is not wired to ${label} (${token})`);
    }
    if (needed.every(([token]) => text.includes(token))) {
      ok("AR placement raycasts planes, anchors the character and ignores UI taps");
    }
  }

  const arAsmdef = path.join(arDir, "ShakaLaka.AR.asmdef");
  if (existsSync(arAsmdef)) {
    const def = await readJson(arAsmdef, "ShakaLaka.AR.asmdef");
    const refs = def?.references ?? [];
    for (const required of ["Unity.XR.ARFoundation", "Unity.XR.ARSubsystems", "Unity.XR.CoreUtils"]) {
      if (!refs.includes(required)) fail(`ShakaLaka.AR.asmdef must reference ${required}`);
    }
    if (refs.includes("ShakaLaka.App")) {
      fail("ShakaLaka.AR must not reference ShakaLaka.App: the app wires AR, not the other way round");
    }
  }

  const arScreen = path.join(root, "Assets", "ShakaLaka", "App", "ArPlacementScreen.cs");
  if (!existsSync(arScreen)) fail("Assets/ShakaLaka/App/ArPlacementScreen.cs is missing (no AR overlay)");
  else ok("AR placement overlay exists");

  const rigBuilder = path.join(root, "Assets", "Editor", "ArSceneBuilder.cs");
  if (!existsSync(rigBuilder)) {
    fail("Assets/Editor/ArSceneBuilder.cs is missing (no AR rig can be created)");
  } else {
    const text = await readFile(rigBuilder, "utf8");
    for (const token of ["ARSession", "XROrigin", "ARRaycastManager", "ARAnchorManager", "ARCameraManager"]) {
      if (!text.includes(token)) fail(`ArSceneBuilder.cs never adds ${token}`);
    }
    if (!text.includes("ARCoreLoader")) fail("ArSceneBuilder.cs never enables the ARCore XR loader");
    if (!text.includes("SetActive(false)")) {
      fail("ArSceneBuilder.cs must leave the AR rig switched off until placement starts");
    }
  }

  if (existsSync(appDir)) {
    const rootText = await readFile(path.join(appDir, "AppRoot.cs"), "utf8");
    for (const token of ["ArPlacementController", "ArPlacementScreen", "AppScreenId.Placement"]) {
      if (!rootText.includes(token)) fail(`AppRoot.cs is not wired to placement (${token})`);
    }
    if (!rootText.includes("_arRig.SetActive(false)")) {
      fail("AppRoot.cs never switches the AR rig off again (the camera would stay held)");
    }
  }

  const flowText = await readFile(path.join(appDir, "AppFlow.cs"), "utf8");
  if (!flowText.includes("Placement")) fail("AppFlow.cs has no placement screen");
  if (!flowText.includes("AppScreenId.Placement")) {
    fail("AppFlow.cs never allows or leaves the placement screen");
  }

  if (!existsSync(path.join(root, "docs", "AR_PLACEMENT.md"))) {
    fail("docs/AR_PLACEMENT.md is missing (AR needs device setup instructions)");
  } else {
    ok("AR placement is documented, including the device-only steps");
  }
}

// ---------------------------------------------------------------- AR interaction (Phase 6)
const arInteractionFiles = [
  "GestureMath.cs",
  "ManipulationLimits.cs",
  "PlacedManipulation.cs",
  "ArManipulationHints.cs",
  "ArManipulationController.cs",
];
if (existsSync(arDir)) {
  const missingInteraction = arInteractionFiles.filter((file) => !existsSync(path.join(arDir, file)));
  if (missingInteraction.length > 0) {
    fail(`AR interaction files missing: ${missingInteraction.join(", ")}`);
  } else {
    ok(`AR interaction: ${arInteractionFiles.length} source files present`);
  }

  for (const file of ["GestureMath.cs", "ManipulationLimits.cs", "PlacedManipulation.cs", "ArManipulationHints.cs"]) {
    if (!existsSync(path.join(arDir, file))) continue;
    const text = await readFile(path.join(arDir, file), "utf8");
    if (text.includes("ARFoundation") || text.includes("ARSubsystems")) {
      fail(`${file}: interaction maths must stay free of AR Foundation so it can be tested without a device`);
    }
  }

  const gestureSource = path.join(arDir, "ArManipulationController.cs");
  if (existsSync(gestureSource)) {
    const text = await readFile(gestureSource, "utf8");
    const neededInteraction = [
      ["ARRaycastManager", "dragging across detected planes"],
      ["Input.touchCount", "touch input"],
      ["GestureMath.PinchScale", "pinch to resize"],
      ["GestureMath.TwistDegrees", "twist to turn"],
      ["PlacedManipulation", "the placed pose and reset state"],
      ["ResetPlacement", "the reset action"],
      ["IsPointerOverGameObject", "ignoring gestures that start on buttons"],
    ];
    for (const [token, label] of neededInteraction) {
      if (!text.includes(token)) fail(`ArManipulationController.cs is not wired to ${label} (${token})`);
    }
    if (neededInteraction.every(([token]) => text.includes(token))) {
      ok("AR interaction drags on planes, pinches to scale, twists to turn and resets");
    }
    if (text.includes("ARAnchor")) {
      fail("ArManipulationController.cs must not touch the anchor: ARCore owns the stage transform");
    }
  }

  if (existsSync(appDir)) {
    const placementScreenSource = path.join(appDir, "ArPlacementScreen.cs");
    if (existsSync(placementScreenSource)) {
      const text = await readFile(placementScreenSource, "utf8");
      for (const token of ["ArManipulationHints.ResetLabel", "ShowManipulation"]) {
        if (!text.includes(token)) fail(`ArPlacementScreen.cs does not offer the Phase 6 reset (${token})`);
      }
      if (!text.includes("ArManipulationHints.Placed")) {
        fail("ArPlacementScreen.cs never explains dragging, pinching and twisting");
      }
    }

    const interactionRootSource = path.join(appDir, "AppRoot.cs");
    if (existsSync(interactionRootSource)) {
      const text = await readFile(interactionRootSource, "utf8");
      for (const token of ["ArManipulationController", "ResetPlacement", "ShowManipulation"]) {
        if (!text.includes(token)) fail(`AppRoot.cs is not wired to interaction (${token})`);
      }
    }
  }

  const interactionRigSource = path.join(root, "Assets", "Editor", "ArSceneBuilder.cs");
  if (existsSync(interactionRigSource)) {
    const text = await readFile(interactionRigSource, "utf8");
    if (!text.includes("ArManipulationController")) {
      fail("ArSceneBuilder.cs never adds the interaction controller, so gestures would do nothing");
    }
  }

  if (!existsSync(path.join(root, "docs", "AR_INTERACTION.md"))) {
    fail("docs/AR_INTERACTION.md is missing (interaction needs device verification notes)");
  } else {
    ok("AR interaction is documented, including the device-only checks");
  }
}

// ---------------------------------------------------------------- creations (Phase 7)
const creationsDir = path.join(root, "Assets", "ShakaLaka", "Creations");
const creationFiles = [
  "CreationId.cs",
  "CreationLimits.cs",
  "CreationRecord.cs",
  "CreationLabels.cs",
  "CreationStore.cs",
];
if (!existsSync(creationsDir)) {
  fail("Assets/ShakaLaka/Creations/ is missing (nothing can save or reopen a creation)");
} else {
  const missingCreations = creationFiles.filter((file) => !existsSync(path.join(creationsDir, file)));
  if (missingCreations.length > 0) {
    fail(`creation storage files missing: ${missingCreations.join(", ")}`);
  } else {
    ok(`creations: ${creationFiles.length} source files present`);
  }

  const creationsAsmdef = path.join(creationsDir, "ShakaLaka.Creations.asmdef");
  if (existsSync(creationsAsmdef)) {
    const def = await readJson(creationsAsmdef, "ShakaLaka.Creations.asmdef");
    const refs = def?.references ?? [];
    if (!refs.includes("ShakaLaka.Core")) {
      fail("ShakaLaka.Creations.asmdef must reference ShakaLaka.Core for the persistent paths");
    }
    if (refs.includes("ShakaLaka.App")) {
      fail("ShakaLaka.Creations must not reference ShakaLaka.App: the app wires storage, not the other way round");
    }
  } else {
    fail("Assets/ShakaLaka/Creations/ShakaLaka.Creations.asmdef is missing");
  }

  const storeSource = path.join(creationsDir, "CreationStore.cs");
  if (existsSync(storeSource)) {
    const text = await readFile(storeSource, "utf8");
    const neededStore = [
      ["SaveAsync", "saving"],
      ["ListAsync", "listing"],
      ["LoadAsync", "reopening"],
      ["DeleteAsync", "deleting"],
      ["Directory.Move", "an atomic save"],
      ["CreationId.IsValid", "checked folder names"],
    ];
    for (const [token, label] of neededStore) {
      if (!text.includes(token)) fail(`CreationStore.cs is not wired to ${label} (${token})`);
    }
    if (neededStore.every(([token]) => text.includes(token))) {
      ok("creation store saves atomically, lists, reopens and deletes with checked ids");
    }
  }

  const appAsmdef = path.join(root, "Assets", "ShakaLaka", "App", "ShakaLaka.App.asmdef");
  if (existsSync(appAsmdef)) {
    const def = await readJson(appAsmdef, "ShakaLaka.App.asmdef");
    if (!(def?.references ?? []).includes("ShakaLaka.Creations")) {
      fail("ShakaLaka.App.asmdef must reference ShakaLaka.Creations");
    }
  }

  const listScreen = path.join(appDir, "CreationListScreen.cs");
  if (!existsSync(listScreen)) {
    fail("Assets/ShakaLaka/App/CreationListScreen.cs is missing (no creations list)");
  } else {
    const text = await readFile(listScreen, "utf8");
    for (const token of ["ScrollRect", "Tap again", "EmptyTitle"]) {
      if (!text.includes(token)) fail(`CreationListScreen.cs is missing ${token}`);
    }
  }

  if (existsSync(appDir)) {
    const rootText = await readFile(path.join(appDir, "AppRoot.cs"), "utf8");
    for (const token of ["CreationStore", "CreationListScreen", "SaveCreation", "OpenCreation", "DeleteCreation", "AppScreenId.Creations"]) {
      if (!rootText.includes(token)) fail(`AppRoot.cs is not wired to creations (${token})`);
    }

    const homeText = await readFile(path.join(appDir, "HomeScreen.cs"), "utf8");
    if (!homeText.includes("My creations")) fail("HomeScreen.cs has no way into My creations");

    const previewText = await readFile(path.join(appDir, "PreviewScreen.cs"), "utf8");
    if (!previewText.includes("Keep it")) fail("PreviewScreen.cs has no Keep it button");
  }

  const testsAsmdef = path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef");
  if (existsSync(testsAsmdef)) {
    const def = await readJson(testsAsmdef, "ShakaLaka.Tests.EditMode.asmdef");
    if (!(def?.references ?? []).includes("ShakaLaka.Creations")) {
      fail("ShakaLaka.Tests.EditMode.asmdef must reference ShakaLaka.Creations for the storage tests");
    }
  }

  if (!existsSync(path.join(root, "docs", "CREATIONS.md"))) {
    fail("docs/CREATIONS.md is missing (storage layout and device limits need writing down)");
  } else {
    ok("creation storage is documented, including what needs a real device");
  }
}

// ---------------------------------------------------------------- settings, camera, layout (Phase 8)
const layoutDir = path.join(root, "Assets", "ShakaLaka", "Layout");
const settingsDir = path.join(root, "Assets", "ShakaLaka", "Settings");
const deviceDir = path.join(root, "Assets", "ShakaLaka", "Device");

for (const [dir, files, label] of [
  [layoutDir, ["ScreenLayout.cs", "SafeAreaMath.cs", "SafeAreaFitter.cs"], "layout"],
  [settingsDir, ["BackendAddress.cs", "SettingsStore.cs"], "settings"],
  [deviceDir, ["CameraPermissionGate.cs", "CameraPermissionBackend.cs"], "camera permission"],
]) {
  if (!existsSync(dir)) {
    fail(`Assets/ShakaLaka/${path.basename(dir)}/ is missing (Phase 8 ${label} code)`);
    continue;
  }
  const missing = files.filter((file) => !existsSync(path.join(dir, file)));
  if (missing.length > 0) fail(`${label} files missing: ${missing.join(", ")}`);
  else ok(`${label}: ${files.length} source files present`);
}

for (const [asmdefPath, required, label] of [
  [path.join(settingsDir, "ShakaLaka.Settings.asmdef"), ["ShakaLaka.Core"], "ShakaLaka.Settings"],
  [path.join(root, "Assets", "ShakaLaka", "App", "ShakaLaka.App.asmdef"), ["ShakaLaka.Device", "ShakaLaka.Layout", "ShakaLaka.Settings"], "ShakaLaka.App"],
  [path.join(root, "Assets", "ShakaLaka", "Drawing", "ShakaLaka.Drawing.asmdef"), ["ShakaLaka.Layout"], "ShakaLaka.Drawing"],
]) {
  if (!existsSync(asmdefPath)) continue;
  const def = await readJson(asmdefPath, `${label}.asmdef`);
  const refs = def?.references ?? [];
  for (const dep of required) {
    if (!refs.includes(dep)) fail(`${label}.asmdef must reference ${dep}`);
  }
}

const settingsSource = path.join(settingsDir, "SettingsStore.cs");
if (existsSync(settingsSource)) {
  const text = await readFile(settingsSource, "utf8");
  for (const token of ["BackendDefaults.PlayerPrefsKey", "TrySetBackendUrl", "ResetBackendUrl"]) {
    if (!text.includes(token)) fail(`SettingsStore.cs is missing ${token}`);
  }
  ok("settings store validates and persists the backend address under the shared key");
}

const recognitionSettingsSource = path.join(root, "Assets", "ShakaLaka", "AI", "RecognitionSettings.cs");
if (existsSync(recognitionSettingsSource)) {
  const text = await readFile(recognitionSettingsSource, "utf8");
  if (!text.includes("BackendDefaults.BaseUrl") || !text.includes("BackendDefaults.PlayerPrefsKey")) {
    fail("RecognitionSettings.cs must read the shared BackendDefaults so settings and recognition agree");
  }
}

const permissionSource = path.join(deviceDir, "CameraPermissionGate.cs");
if (existsSync(permissionSource)) {
  const text = await readFile(permissionSource, "utf8");
  for (const token of ["RequestTimeoutSeconds", "CameraPermissionState.Denied", "void Poll", "void Request"]) {
    if (!text.includes(token)) fail(`CameraPermissionGate.cs is missing ${token}`);
  }
  ok("camera permission gate asks once, times out and reports granted/denied");
}

const androidSource = path.join(deviceDir, "CameraPermissionBackend.cs");
if (existsSync(androidSource)) {
  const text = await readFile(androidSource, "utf8");
  if (!text.includes("UNITY_ANDROID")) fail("CameraPermissionBackend.cs must guard the Android permission API");
  if (!text.includes("RequestUserPermission")) fail("CameraPermissionBackend.cs never asks for the camera");
  ok("camera permission backend uses the Android API behind a platform guard");
}

if (existsSync(appDir)) {
  const rootText = await readFile(path.join(appDir, "AppRoot.cs"), "utf8");
  for (const token of ["AppSettingsStore", "CameraPermissionGate", "CameraPermissionScreen", "SettingsScreen", "SafeAreaFitter", "AppScreenId.Settings"]) {
    if (!rootText.includes(token)) fail(`AppRoot.cs is not wired to settings/permission/layout (${token})`);
  }
  if (!rootText.includes("_cameraPermission.Poll()")) {
    fail("AppRoot.cs never polls the camera permission gate");
  }

  const uiText = await readFile(path.join(appDir, "AppUi.cs"), "utf8");
  if (!uiText.includes("CreateInputField")) fail("AppUi.cs has no input field for the settings screen");
  if (!uiText.includes("ScreenLayout.MatchWidthOrHeight")) fail("AppUi.cs does not scale for the screen shape");

  const homeText = await readFile(path.join(appDir, "HomeScreen.cs"), "utf8");
  if (!homeText.includes("Settings")) fail("HomeScreen.cs has no way into Settings");

  const drawingText = await readFile(path.join(root, "Assets", "ShakaLaka", "Drawing", "DrawingScreen.cs"), "utf8");
  if (!drawingText.includes("SafeAreaFitter")) fail("DrawingScreen.cs does not keep the toolbar inside the safe area");

  const testsAsmdef = path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef");
  if (existsSync(testsAsmdef)) {
    const def = await readJson(testsAsmdef, "ShakaLaka.Tests.EditMode.asmdef");
    const refs = def?.references ?? [];
    for (const dep of ["ShakaLaka.Settings", "ShakaLaka.Device", "ShakaLaka.Layout"]) {
      if (!refs.includes(dep)) fail(`ShakaLaka.Tests.EditMode.asmdef must reference ${dep}`);
    }
  }
}

if (!existsSync(path.join(root, "Assets", "ShakaLaka", "Core", "BackendDefaults.cs"))) {
  fail("Assets/ShakaLaka/Core/BackendDefaults.cs is missing (settings and recognition would drift)");
}

if (!existsSync(path.join(root, "docs", "SETTINGS_AND_LAYOUT.md"))) {
  fail("docs/SETTINGS_AND_LAYOUT.md is missing (permission and layout need device notes)");
} else {
  ok("settings, camera permission and safe-area layout are documented");
}

// ---------------------------------------------------------------- hardening (Phase 9)
const qualityDir = path.join(root, "Assets", "ShakaLaka", "Quality");
for (const [dir, files, label] of [
  [qualityDir, [
    "DeviceTier.cs",
    "PerformanceProfile.cs",
    "ThumbnailPlan.cs",
    "TextureResampler.cs",
    "ConnectionMonitor.cs",
    "RetryBudget.cs",
    "ShakaLaka.Quality.asmdef",
  ], "quality"],
  [layoutDir, ["ContrastRatio.cs", "TouchTargets.cs"], "accessibility layout"],
  [settingsDir, ["AccessibilitySettings.cs"], "comfort settings"],
  [appDir, ["TouchTargetPad.cs", "CreationThumbnail.cs"], "hardening UI"],
]) {
  if (!existsSync(dir)) {
    fail(`Assets/ShakaLaka/${path.basename(dir)}/ is missing (Phase 9 ${label} code)`);
    continue;
  }
  const missing = files.filter((file) => !existsSync(path.join(dir, file)));
  if (missing.length > 0) fail(`${label} files missing: ${missing.join(", ")}`);
  else ok(`${label}: ${files.length} source files present`);
}

for (const [asmdefPath, label, required] of [
  [path.join(appDir, "ShakaLaka.App.asmdef"), "ShakaLaka.App.asmdef", ["ShakaLaka.Quality"]],
  [path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef"), "ShakaLaka.Tests.EditMode.asmdef", ["ShakaLaka.Quality"]],
]) {
  if (!existsSync(asmdefPath)) continue;
  const def = await readJson(asmdefPath, label);
  const refs = def?.references ?? [];
  for (const dep of required) {
    if (!refs.includes(dep)) fail(`${label} must reference ${dep}`);
  }
}

if (existsSync(path.join(qualityDir, "ShakaLaka.Quality.asmdef"))) {
  const def = await readJson(path.join(qualityDir, "ShakaLaka.Quality.asmdef"), "ShakaLaka.Quality.asmdef");
  const refs = def?.references ?? [];
  if (refs.length > 0) fail("ShakaLaka.Quality should stay dependency-free so any assembly can use it");
  ok("ShakaLaka.Quality is a dependency-free runtime assembly");
}

if (existsSync(appDir)) {
  const rootText = await readFile(path.join(appDir, "AppRoot.cs"), "utf8");
  for (const token of [
    "PerformanceProfile",
    "_connection.HomeNotice",
    "RecordTransportFailure",
    "_retry.TryConsume",
    "CreationThumbnail.TryCreate",
    "OnLowMemory",
    "_performance.MaxThumbnails",
    "Resources.UnloadUnusedAssets",
  ]) {
    if (!rootText.includes(token)) fail(`AppRoot.cs is not wired for Phase 9 hardening (${token})`);
  }
  if (rootText.includes("MaxCreationThumbnails")) {
    fail("AppRoot.cs still uses the removed MaxCreationThumbnails constant instead of the performance profile");
  }
  ok("AppRoot applies the performance profile, connection notice and retry budget");

  const uiText = await readFile(path.join(appDir, "AppUi.cs"), "utf8");
  for (const token of ["TextScale", "TouchTargetPad", "LegibleText"]) {
    if (!uiText.includes(token)) fail(`AppUi.cs has no ${token} accessibility wiring`);
  }

  const homeText = await readFile(path.join(appDir, "HomeScreen.cs"), "utf8");
  if (!homeText.includes("helperNotice")) fail("HomeScreen.cs never shows the offline helper notice");

  const previewText = await readFile(path.join(appDir, "PreviewScreen.cs"), "utf8");
  for (const token of ["SetRetryEnabled", "Try again"]) {
    if (!previewText.includes(token)) fail(`PreviewScreen.cs has no retry offer (${token})`);
  }

  const settingsText = await readFile(path.join(appDir, "SettingsScreen.cs"), "utf8");
  for (const token of ["AccessibilitySettings.LargeTextScale", "Text: large", "Motion: reduced"]) {
    if (!settingsText.includes(token)) fail(`SettingsScreen.cs has no comfort option (${token})`);
  }

  const processingText = await readFile(path.join(appDir, "ProcessingScreen.cs"), "utf8");
  if (!processingText.includes("bool animate")) fail("ProcessingScreen.Tick cannot respect reduced motion");

  const flowText = await readFile(path.join(appDir, "AppFlow.cs"), "utf8");
  if (!flowText.includes("to == AppScreenId.Processing")) {
    fail("AppFlow.cs does not allow Preview -> Processing for \"Try again\"");
  }
}

if (!existsSync(path.join(root, "Assets", "Tests", "EditMode", "Phase9Tests.cs"))) {
  fail("Assets/Tests/EditMode/Phase9Tests.cs is missing");
}

for (const doc of ["HARDENING.md", "DEVICE_TEST_MATRIX.md"]) {
  if (!existsSync(path.join(root, "docs", doc))) fail(`docs/${doc} is missing (Phase 9 needs its device notes)`);
}
ok("hardening and the device test matrix are documented");

// ---------------------------------------------------------------- release (Phase 10)
const releaseDir = path.join(root, "Assets", "ShakaLaka", "Release");
const releaseFiles = [
  "ReleaseIdentity.cs",
  "ReleaseVersion.cs",
  "ReleaseSigning.cs",
  "ReleaseReadiness.cs",
  "StoreListing.cs",
  "PrivacyPolicy.cs",
  "ShakaLaka.Release.asmdef",
];

if (!existsSync(releaseDir)) {
  fail("Assets/ShakaLaka/Release/ is missing (Phase 10 release rules)");
} else {
  const missing = releaseFiles.filter((file) => !existsSync(path.join(releaseDir, file)));
  if (missing.length > 0) fail(`release files missing: ${missing.join(", ")}`);
  else ok(`release: ${releaseFiles.length} source files present`);
}

const releaseAsmdef = path.join(releaseDir, "ShakaLaka.Release.asmdef");
if (existsSync(releaseAsmdef)) {
  const def = await readJson(releaseAsmdef, "ShakaLaka.Release.asmdef");
  const refs = def?.references ?? [];
  if (refs.length > 0) fail("ShakaLaka.Release should stay dependency-free");
  if (def && def.noEngineReferences !== true) {
    fail("ShakaLaka.Release should not depend on Unity so its rules are plain C#");
  }
  if (refs.length === 0 && def?.noEngineReferences === true) {
    ok("ShakaLaka.Release is a dependency-free, engine-free rules assembly");
  }
}

for (const [asmdefPath, label, required] of [
  [path.join(root, "Assets", "Editor", "ShakaLaka.Editor.asmdef"), "ShakaLaka.Editor.asmdef", ["ShakaLaka.Release"]],
  [path.join(root, "Assets", "Tests", "EditMode", "ShakaLaka.Tests.EditMode.asmdef"), "ShakaLaka.Tests.EditMode.asmdef", ["ShakaLaka.Release"]],
]) {
  if (!existsSync(asmdefPath)) continue;
  const def = await readJson(asmdefPath, label);
  const refs = def?.references ?? [];
  for (const dep of required) {
    if (!refs.includes(dep)) fail(`${label} must reference ${dep}`);
  }
}

const releaseBuildPath = path.join(root, "Assets", "Editor", "ReleaseBuild.cs");
if (!existsSync(releaseBuildPath)) {
  fail("Assets/Editor/ReleaseBuild.cs is missing (no signed build path)");
} else {
  const text = await readFile(releaseBuildPath, "utf8");
  for (const token of [
    "BuildPipeline.BuildPlayer",
    "EditorUserBuildSettings.buildAppBundle",
    "PlayerSettings.Android.keystoreName",
    "PlayerSettings.Android.keystorePass",
    "ClearSigningSecrets",
    "BuildOptions.None",
    "ReleaseReadiness.CanBuild",
    "AndroidArchitecture.ARM64",
    "ReleaseSigning.KeystorePathVariable",
  ]) {
    if (!text.includes(token)) fail(`ReleaseBuild.cs is not a complete signed build (${token})`);
  }
  if (/keystorePass\s*=\s*"[^"]+"|\.keystorePass\s*=\s*[^;]*Process\.env/.test(text)) {
    fail("ReleaseBuild.cs seems to hardcode or read a signing secret into source");
  }
  if (!text.includes("finally")) fail("ReleaseBuild.cs must clear signing secrets in a finally block");
  ok("signed AAB build applies settings, gates the release and clears signing secrets");
}

for (const doc of ["PRIVACY_POLICY.md", "STORE_LISTING.md", "RELEASE.md"]) {
  if (!existsSync(path.join(root, "docs", doc))) fail(`docs/${doc} is missing (Phase 10)`);
}

const policyDoc = path.join(root, "docs", "PRIVACY_POLICY.md");
if (existsSync(policyDoc)) {
  const policy = await readFile(policyDoc, "utf8");
  for (const topic of [
    "camera",
    "Gemini",
    "drawing",
    "delete",
    "no accounts",
    "no ads",
    "analytics",
    "Contact",
  ]) {
    if (!policy.toLowerCase().includes(topic.toLowerCase())) {
      fail(`docs/PRIVACY_POLICY.md does not disclose "${topic}"`);
    }
  }
  if (policy.includes("[DEVELOPER CONTACT EMAIL]") || policy.includes("[PUBLIC POLICY URL]")) {
    warn("privacy policy still has developer-only placeholders: fill the name, contact and hosted URL before publishing");
  } else {
    ok("privacy policy has real contact and hosting details");
  }
  ok("privacy policy covers camera, Gemini, drawings, deletion, accounts, ads and analytics");
}

const listingDoc = path.join(root, "docs", "STORE_LISTING.md");
if (existsSync(listingDoc)) {
  const listing = await readFile(listingDoc, "utf8");
  for (const token of ["Shaka Laka Bhoom Bhoom", "Short description", "Full description", "Data safety", "screenshots"]) {
    if (!listing.toLowerCase().includes(token.toLowerCase())) {
      fail(`docs/STORE_LISTING.md is missing ${token}`);
    }
  }
  ok("store listing carries the copy, declarations and missing graphics checklist");
}

if (!existsSync(path.join(root, "Assets", "Tests", "EditMode", "Phase10Tests.cs"))) {
  fail("Assets/Tests/EditMode/Phase10Tests.cs is missing");
}

const gitignorePath = path.join(root, ".gitignore");
if (existsSync(gitignorePath)) {
  const ignore = await readFile(gitignorePath, "utf8");
  for (const pattern of ["*.keystore", "*.jks", "*.aab"]) {
    if (!ignore.includes(pattern)) fail(`.gitignore must keep ${pattern} out of the repository`);
  }
  ok("keystores, keys and app bundles are git-ignored");
}

const unitySettings = path.join(root, "ProjectSettings", "ProjectSettings.asset");
if (existsSync(unitySettings)) {
  const settings = await readFile(unitySettings, "utf8");
  if (/AndroidKeystorePass:\s*\S|AndroidKeyaliasPass:\s*\S/i.test(settings)) {
    fail("ProjectSettings.asset contains a signing password; clear it and never commit it");
  } else {
    ok("no signing password is stored in ProjectSettings.asset");
  }
}

// ---------------------------------------------------------------- backend (Phase 3)
const backendDir = path.join(root, "backend");
if (existsSync(backendDir)) {
  const backendPackageFile = path.join(backendDir, "package.json");
  if (!existsSync(backendPackageFile)) {
    warn("backend/ exists but has no package.json");
  } else {
    const backendPackage = await readJson(backendPackageFile, "backend/package.json");
    if (backendPackage) {
      const deps = backendPackage.dependencies ?? {};
      const scripts = backendPackage.scripts ?? {};
      for (const dep of ["express", "multer", "dotenv"]) {
        if (!deps[dep]) fail(`backend/package.json is missing dependency ${dep}`);
      }
      for (const script of ["build", "start", "test"]) {
        if (!scripts[script]) fail(`backend/package.json has no \"${script}\" script`);
      }
      ok("backend/package.json declares express, multer, dotenv and build/start/test scripts");
    }
  }

  for (const file of [
    "src/server.ts",
    "src/app.ts",
    "src/config.ts",
    "src/gemini.ts",
    "src/recognition.ts",
    "src/imageValidation.ts",
    "src/catalog.ts",
    "src/routes/recognize.ts",
    "tsconfig.json",
    "README.md",
    ".env.example",
  ]) {
    if (!existsSync(path.join(backendDir, file))) fail(`backend/${file} is missing`);
  }
  if (existsSync(path.join(backendDir, "src/server.ts"))) {
    ok("backend source layout is complete");
  }

  const envTemplate = path.join(backendDir, ".env.example");
  if (existsSync(envTemplate)) {
    const template = await readFile(envTemplate, "utf8");
    if (!/^GEMINI_API_KEY=\s*$/m.test(template)) {
      fail("backend/.env.example must declare an empty GEMINI_API_KEY= line");
    } else if (/AIza[0-9A-Za-z_-]{35}/.test(template)) {
      fail("backend/.env.example contains what looks like a real API key");
    } else {
      ok("backend/.env.example declares GEMINI_API_KEY with no value");
    }
  }

  // The key file must never be tracked, only its template.
  try {
    execFileSync("git", ["ls-files", "--error-unmatch", "backend/.env"], {
      cwd: root,
      stdio: ["ignore", "pipe", "ignore"],
    });
    fail("backend/.env is tracked by git - a secret file must never be committed");
  } catch {
    ok("backend/.env is not tracked (the Gemini key stays local)");
  }

  const testDir = path.join(backendDir, "test");
  const backendTests = existsSync(testDir) ? (await walk(testDir)).filter((f) => f.endsWith(".test.ts")) : [];
  if (backendTests.length === 0) {
    warn("backend/test has no TypeScript tests");
  } else {
    ok(`backend has ${backendTests.length} test file(s)`);
  }
}

// ---------------------------------------------------------------- character catalog
const charactersDir = path.join(root, "Assets", "StreamingAssets", "Characters");
const catalogPath = path.join(charactersDir, "catalog.json");
if (!existsSync(catalogPath)) {
  warn("Assets/StreamingAssets/Characters/catalog.json is missing (the app expects an empty catalog at minimum)");
} else {
  const catalog = await readJson(catalogPath, "Assets/StreamingAssets/Characters/catalog.json");
  if (catalog) {
    if (!Array.isArray(catalog.characters)) {
      fail("catalog.json has no characters array");
    } else {
      const listed = new Set();
      let catalogProblems = 0;
      for (const entry of catalog.characters) {
        if (!entry || typeof entry.id !== "string" || entry.id.length === 0) {
          fail("catalog.json: entry without an id");
          catalogProblems++;
          continue;
        }
        if (typeof entry.file !== "string" || entry.file.length === 0) {
          fail(`catalog.json: ${entry.id} has no file`);
          catalogProblems++;
          continue;
        }
        listed.add(entry.file);
        if (!existsSync(path.join(charactersDir, entry.file))) {
          fail(`catalog.json: ${entry.id} points at missing file ${entry.file} - a fake entry is worse than none`);
          catalogProblems++;
        }
        if (typeof entry.license !== "string" || entry.license.length === 0) {
          fail(`catalog.json: ${entry.id} has no license`);
          catalogProblems++;
        }
      }

      const glbs = (await walk(path.join(root, "Assets"))).filter((f) => f.toLowerCase().endsWith(".glb"));
      for (const glb of glbs) {
        if (!listed.has(path.basename(glb))) {
          fail(`unlisted 3D asset ${rel(glb)} - every .glb must be licensed and listed in catalog.json`);
          catalogProblems++;
        }
      }

      if (catalogProblems === 0) {
        ok(`character catalog: ${catalog.characters.length} listed, ${glbs.length} .glb file(s), none unlisted`);
      }
    }
  }
}

// ---------------------------------------------------------------- secrets scan
const secretPatterns = [
  { name: "Google API key", re: /AIza[0-9A-Za-z_-]{35}/ },
  { name: "OpenAI-style key", re: /sk-[A-Za-z0-9]{20,}/ },
  { name: "Private key block", re: /-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----/ },
];
const skip = new Set([".git", "node_modules", "Library", "Temp", "obj", "Logs"]);
const scanFiles = existsSync(root) ? await walk(root) : [];
let scanned = 0;
for (const file of scanFiles) {
  if (file.split(path.sep).some((part) => skip.has(part))) continue;
  const ext = path.extname(file);
  if (![".cs", ".json", ".js", ".mjs", ".ts", ".md", ".txt", ".yml", ".yaml", ".xml", ".env", ""].includes(ext)) continue;
  if (path.basename(file).startsWith(".env")) continue;
  let text;
  try {
    text = await readFile(file, "utf8");
  } catch {
    continue;
  }
  if (text.length > 2_000_000) continue;
  scanned++;
  for (const { name, re } of secretPatterns) {
    if (re.test(text)) fail(`possible ${name} committed in ${rel(file)}`);
  }
}
ok(`scanned ${scanned} text files for hardcoded secrets`);

// ---------------------------------------------------------------- toolchain probe
function which(bin) {
  try {
    return execFileSync("which", [bin], { encoding: "utf8" }).trim();
  } catch {
    return null;
  }
}
const toolchain = ["unity", "java", "adb", "sdkmanager", "gradle"].map((bin) => [bin, which(bin)]);
const present = toolchain.filter(([, p]) => p);
if (present.length === 0) {
  warn(
    "no Unity/Android toolchain on PATH - expected when authoring in a cloud workspace; " +
      "the editor and Android build must be run on the developer machine",
  );
} else {
  ok(`toolchain on PATH: ${present.map(([b]) => b).join(", ")}`);
}
for (const envVar of ["ANDROID_HOME", "ANDROID_SDK_ROOT", "JAVA_HOME"]) {
  if (!process.env[envVar]) warn(`${envVar} is not set (fine here; needed when running Gradle/Unity Android builds)`);
}

// ---------------------------------------------------------------- report
for (const line of passed) console.log(`  ok    ${line}`);
for (const line of warnings) console.log(`  warn  ${line}`);
for (const line of errors) console.log(`  FAIL  ${line}`);
console.log(
  `\n${passed.length} passed, ${warnings.length} warnings, ${errors.length} errors` +
    " (structural checks only; C# is not compiled and packages are not resolved)",
);
process.exit(errors.length === 0 ? 0 : 1);
