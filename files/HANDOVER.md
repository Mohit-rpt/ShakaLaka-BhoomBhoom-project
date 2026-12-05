# Handover guide

Shaka Laka Bhoom Bhoom is a Unity 6.3 Android app for children: draw a creature, have a small
local backend recognise it with Gemini, meet a curated 3D character, place it in the room with AR,
manipulate it, and save it.

**Status in one line:** all ten phases are written and structurally verified, but no C# has been
compiled, no Unity test has run, and no build has been made or seen on a phone.

## What is built

| Area | What exists |
| --- | --- |
| Drawing | Finger drawing with colours and brush sizes, undo/clear, transparent PNG export |
| Characters | Validated catalog in StreamingAssets, glTFast loading, legacy animation, preview |
| Backend | Express/TypeScript API, Gemini held server-side, catalog-checked ids, fallbacks, rate limit |
| App flow | Splash → Home → Drawing → Processing → Preview, all built in code |
| AR | Inactive ARCore rig, plane raycast, tap to place, anchor, drag/pinch/twist, reset |
| My creations | Atomic folder saves, list with thumbnails, reopen, delete, validated ids |
| Settings | Helper address, camera permission card, safe-area layout |
| Hardening | Device tiers, bounded thumbnails, offline notice, retry budget, large text, reduced motion, contrast, 48 dp targets |
| Release | Version/signing rules, release gate, signed AAB menu, privacy policy, store listing |

## What is actually tested

- **Backend: 20 tests execute and pass.** The server was started and probed over HTTP. No live
  Gemini call has been made.
- **Project checks: 49 structural checks pass, 0 errors**, and a scan of 99 C# files finds 0
  bracket/string problems. This does not compile the code.
- **Unity: 220 EditMode tests are written, none have run.** They cover drawing, catalog, the AI
  client, flow, AR rules, gestures, creations, settings, hardening and release rules.
- **Not tested at all:** compilation, rendering, any screen, AR, permissions, a keystore, a build.

## What still needs a real device

- The first compile and the first Unity Test Runner pass.
- The camera permission dialog, a notched screen, the settings keyboard.
- An ARCore session: floor detection, anchoring, drag/pinch/twist feel, and the twist direction
  (the sign is an unverified guess).
- Saving, reopening and deleting after a force-stop; thumbnail memory; low-memory recovery.
- Large text at 1.3×, every button's finger target, reduced motion.
- Real frame time per tier, the offline notice, the retry cooldown.
- The signed AAB, `jarsigner` verification, Play upload and a closed test.

## Order after opening the project for the first time

1. Open in **Unity 6.3 LTS (6000.3.29f1)** and let packages resolve. The Console must show no
   compile errors before anything else.
2. Run **Window → General → Test Runner → EditMode → Run All** (220 tests) and fix what fails.
3. Run **Shaka Laka → Validate Environment** and confirm the Android SDK/NDK/JDK module.
4. Add one licensed `.glb` and its catalog row under `Assets/StreamingAssets/Characters/`. Until
   then recognition always answers 422 and no creature can appear.
5. Set up the backend: `cd backend && npm install`, put a key in `.env`, run `npm test`, then
   `npm start`. Check `/health` from another device on the same network.
6. Run **Shaka Laka → Scenes → Create App Scene** and press Play. First test with the backend
   stopped (friendly fallback, **Try again**), then with it running. Set the phone's helper address
   in **Settings** (the default `10.0.2.2` is only for the emulator).
7. Build a development APK and work through `docs/DEVICE_TEST_MATRIX.md` in order: drawing and
   recognition, offline/retry, AR and gestures, creations, settings/permissions, accessibility,
   performance. Fix the twist sign if the character turns the wrong way.
8. Only after the device matrix passes, follow `docs/RELEASE.md`: create and back up an upload
   keystore, set the environment variables, **Release → Apply Release Player Settings**, validate,
   build the signed `.aab`, and verify it with `jarsigner`.
9. Replace the developer name, contact email and policy URL in `docs/PRIVACY_POLICY.md`, host it
   at a public HTTPS address, and set the same URL in Play Console.
10. Produce the app icon, feature graphic and at least two screenshots from the real app, then
    upload to a testing track and run a closed test before production.

## Publishing blockers

- No licensed character yet, so nothing can be recognised or shown.
- No Gemini key and no reachable helper.
- No real developer identity, contact or hosted policy.
- No icon, feature graphic or screenshots.
- Nothing compiled or device-tested, and no signed bundle.

Do not publish until the device matrix passes and the Data safety answers match the app's real
behaviour.
