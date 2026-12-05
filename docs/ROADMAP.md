# Roadmap

Ten phases. Each phase is finished when it is implemented, verified on a real device or editor, and documented. Nothing is marked done on inspection alone.

| Phase | Goal | Exit criteria | State |
| --- | --- | --- | --- |
| 0 | Foundation | Editor version pinned, packages declared, module boundaries defined, verify script passes, docs written | **Code done, not compiled** |
| 1 | Drawing | Finger drawing with colour and brush options, undo/clear, transparent PNG export; edit-mode tests for the stroke model and rasteriser | **Code done, tests unrun** |
| 2 | Character catalog | Catalog JSON, validation, glTF loading, animation and a preview scene; two or more licensed `.glb` characters load and animate | **Code done, needs assets** |
| 3 | Backend + recognition | Express API deployed locally, Gemini Vision maps a real drawing to a catalog id, typed client on the Unity side with timeout and fallback | **Backend built, 20 tests pass; client written, 29 tests unrun**; live Gemini call pending |
| 4 | Flow | Splash → Home → Drawing → Processing → Preview works end to end on device | **Screens and fallback written, 13 tests unrun**; never compiled or rendered |
| 5 | AR placement | ARCore session starts, planes detected, tap places the character, it is anchored and stable | **Code done, 13 tests unrun; requires an ARCore phone** |
| 6 | Interaction | Tap/drag/scale/rotate the character, simple idle animation, reset | **Code done, 16 tests unrun; requires an ARCore phone** |
| 7 | My Creations | Save, list, reopen and delete creations from persistent storage | **Code done, 20 tests unrun; storage never written on a device** |
| 8 | Settings + permissions | Camera permission flow, backend URL config, safe-area and small-screen layout | **Code done, 21 tests unrun; dialog and notches need a device** |
| 9 | Hardening | Performance pass, offline/error states, accessibility basics, device test matrix | **Code done, 40 tests unrun; no device profile, memory measurement or rendered layout** |
| 10 | Release | Signed AAB, store listing, privacy policy (camera + drawings sent to a server), closed test | **Release config, policy and listing written, 25 tests unrun; no keystore, bundle, screenshots or hosted policy** |

## Critical path

Phase 1 → 2 → 3 → 4 can be developed in that order but phases 2 and 3 both need resources from you: licensed character `.glb` files (with rig + animation, or a clear decision to ship unrigged) and a Gemini API key. They are the most likely stalls, so raise them early.

Phase 3's backend runs and is tested here, but a real recognition needs a Gemini API key and at least one catalog entry. The Unity-side client is still to be written.

Phase 5's placement code exists, but only a physical ARCore-capable Android device can prove a plane is found and an anchor holds; there is no way to validate that in a cloud workspace. Phase 6 adds dragging, pinching, twisting and a reset on the same rig; it needs the same device, and its gesture thresholds and twist direction are unmeasured guesses until then.

## Sequencing choice

Drawing comes before recognition on purpose: a recogniser is only as good as the image it receives, and the drawing surface is the piece with the most unknowns (touch handling, transparency, brush quality) that can be verified with no external dependencies.
