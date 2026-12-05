# AR placement (Phase 5)

A recognised character can now be put on a real floor: ARCore finds planes, the child taps, and
the creature stands there, held in place by an anchor. **This code has never been compiled or run
on a device.** It needs a real ARCore phone to verify; an emulator cannot run ARCore.

## How it works

The flow gains one screen: Preview → **Placement**.

1. On Preview, once a character has actually loaded, a **Put it in your room** button appears.
   It is hidden while the character is loading and on devices where the scene has no AR rig, so it
   never leads to a dead camera screen.
2. Tapping it switches on the inactive AR rig, turns off the menu camera, and shows the placement
   overlay (`ArPlacementScreen`): a short instruction, **Take it back** and **Home**.
3. `ArPlacementController` reads ARCore's session state each frame. While the session is tracking,
   it raycasts from the screen centre (or from the finger while pressed) against detected planes.
   When a plane is hit, a blue disc (`ArReticle`) is drawn where the creature would stand.
4. A tap on the floor moves the character's stage transform to that pose, turned to face the child
   with its feet on the surface, and adds an `ARAnchor` component so ARCore keeps it in place as
   the phone moves. Taps on UI buttons are ignored, via `EventSystem.IsPointerOverGameObject`.
5. Only the first tap places anything. **Take it back** returns to Preview (which reloads the
   character), **Home** returns to the start.

Status wording lives in `ArStatusText` and is unit tested, so every state has one friendly sentence
("Move your phone slowly so we can find the floor", "This phone cannot show things in the room...").

## Module layout

| Piece | Where | Why |
| --- | --- | --- |
| Status enum + copy | `Assets/ShakaLaka/AR/ArStatus.cs` | Pure C#, testable without a device |
| One-placement rules | `Assets/ShakaLaka/AR/PlacementRules.cs` | Stops double taps and duplicates |
| Facing maths | `Assets/ShakaLaka/AR/PlacementOrientation.cs` | Turns a plane hit into a standing pose |
| Disc visual | `Assets/ShakaLaka/AR/ArReticle.cs` | Built in code; no prefab, texture or imported material |
| Raycast, place, anchor | `Assets/ShakaLaka/AR/ArPlacementController.cs` | The only file that talks to AR Foundation |
| Overlay | `Assets/ShakaLaka/App/ArPlacementScreen.cs` | UI belongs to the app assembly, not to AR |
| Rig factory + loader switch | `Assets/Editor/ArSceneBuilder.cs` | Builds the scene from code |

`ShakaLaka.AR` references AR Foundation, AR Subsystems and XR CoreUtils. It does **not** reference
`ShakaLaka.App`; the app is the only thing that wires AR to the flow.

## Scene setup

**Shaka Laka → Scenes → Create App Scene** now also builds the AR rig (switched off) and enables
the ARCore loader for Android:

```
AR Rig (ArPlacementController, inactive)
├─ AR Session        ARSession, ARInputManager
└─ XR Origin        XROrigin, ARRaycastManager, ARPlaneManager, ARAnchorManager
   └─ Camera Offset
      └─ AR Camera  Camera (MainCamera tag), AudioListener, ARCameraManager, ARCameraBackground
```

The rig is inactive on purpose: ARCore must not hold the camera while the child is drawing.

## What you must do on the developer machine

These steps cannot be done from a cloud workspace and are **unverified**:

1. **Enable ARCore for Android.** The scene builder does this via
   `Shaka Laka → AR → Enable ARCore Loader`, but check it by hand:
   Project Settings → **XR Plug-in Management** → Android tab → tick **ARCore**. Without it,
   `ARSession` never starts and the screen stays on "Starting the camera".
2. **URP camera background.** With URP the camera feed only draws if the URP renderer asset has the
   **AR Background Renderer Feature** added (Project Settings → Graphics → the renderer in use →
   Add Renderer Feature → AR Background Renderer Feature, from AR Foundation). If the screen is
   black but the instructions are visible, this is the missing piece. The project ships no URP
   asset yet, so it cannot be pre-configured here.
3. **Player settings.** Android, IL2CPP, **ARM64**, minimum API level **24** or higher (ARCore's
   requirement). `Shaka Laka → Apply Android Player Settings` sets the rest.
4. **A physical ARCore device** on the [supported devices list](https://developers.google.com/ar/devices).
   Emulators do not support ARCore.
5. Build and run, draw something, tap **Use it**, then **Put it in your room**. Move the phone
   slowly to find the floor, then tap it.

## What is verified and what is not

Verified here: the structural checks (`node tools/verify-project.mjs`) confirm the files, the
assembly wiring, the plane raycast, the anchor and the fact that the rig is switched off at start.
The pure rules and copy have EditMode tests written (`Assets/Tests/EditMode/ArPlacementTests.cs`).

**Not verified, and cannot be from this workspace:**

- No C# has been compiled. Any API mismatch in AR Foundation 6.3.5 will show up as a compiler
  error on first open.
- No ARCore session has ever started, no plane has been detected, nothing has been anchored.
- The `ARAnchor`-component-at-runtime path is the documented AR Foundation way to create an
  anchor, but ARCore's actual behaviour (drift, re-localisation) is unknown here.
- Placement has never been tested with a child's hands, at arm's length, or in bad light.
- The reticle's shader lookup (`Unlit/Color`, then URP Unlit, then Sprites/Default) has never been
  rendered; if the disc is magenta or invisible, that lookup is the first place to look.

## Known limits in this phase

- **No plane visuals.** Detected planes are not drawn; only the reticle shows what the app found.
  This is deliberate: drawing planes needs either a plane prefab or per-plane meshes, and neither
  can be reviewed here.
- **Single placement.** The character is placed once. Phase 6 adds dragging, pinching, twisting and a reset on top of this placement; see [AR_INTERACTION.md](AR_INTERACTION.md).
- **No persistence.** Anchors are session-only; reopening the app starts fresh. Saved anchors are
  Phase 7 at the earliest.
- **Character scale is whatever the `.glb` is.** The asset policy asks for 0.2–0.6 m models. A
  model at a different scale will look giant or tiny on a real floor.
- **Reloading on the way back.** Returning from Placement to Preview reloads the character from
  disk. Correct, but wasteful; measure before adding caching.
