# AR interaction (Phase 6)

Once a creature is standing on the floor, the child can drag it with one finger, pinch to make it
bigger or smaller, twist to turn it, and press **Put it back** to undo everything. **This code has
never been compiled or run on a device.** Two-finger gestures need a real touch screen, and no
ARCore session has ever started; a physical ARCore phone is required to verify it.

## How it works

The placement flow is unchanged: Preview → **Put it in your room** → find the floor → tap. Phase 6
adds one controller that starts listening the moment the character is anchored.

1. `ArPlacementController` places the character and anchors the stage. It raises `Placed`.
2. `AppRoot` hands the **character inside the stage** to `ArManipulationController.Begin`, and the
   overlay switches from "Tap the floor..." to "Drag it with one finger. Pinch to make it bigger or
   smaller. Twist to turn it." The **Put it back** button appears.
3. **Drag.** One finger on the floor moves the creature along detected planes. The surface hit
   follows the finger, offset by wherever the finger grabbed it, so it never jumps when the drag
   starts. A 16-pixel dead zone means a tap cannot nudge it.
4. **Pinch.** Two fingers resize the creature between half and twice the size it was placed at.
   The multiplier is captured when the gesture starts, so fingers landing together cannot make it
   explode. The limits clamp hard.
5. **Twist.** The same two fingers turn it. The turn is wrapped to -180..180 degrees so it never
   grows without bound.
6. **Put it back** returns the creature to exactly the pose it was placed in — position, facing and
   size — without touching the anchor, so it stays world-locked.
7. Leaving the screen stops the controller and switches the AR rig off, as before.

## Why the character, not the stage

Phase 5 put an `ARAnchor` on the stage the character sits in. ARCore's anchor owns that transform:
it keeps updating it as the phone moves. If Phase 6 moved the stage too, the anchor and the
gesture would overwrite each other every frame and the creature would fight the child's finger.

So gestures change **the character inside the stage** instead: its local position, local rotation
and local scale. The anchor stays authoritative for the stage, the creature still follows the room,
and the two systems never write the same transform. Drags that land on a plane are converted from
world space into the stage's local space with `InverseTransformPoint`.

## Module layout

| Piece | Where | Why |
| --- | --- | --- |
| Gesture arithmetic | `Assets/ShakaLaka/AR/GestureMath.cs` | Dead zone, pinch ratio, twist angle; pure C# |
| Size limits | `Assets/ShakaLaka/AR/ManipulationLimits.cs` | Half to twice the placed size, clamped |
| Placement state and reset | `Assets/ShakaLaka/AR/PlacedManipulation.cs` | Position, turn and size relative to the anchored stage |
| Copy | `Assets/ShakaLaka/AR/ArManipulationHints.cs` | The hint and the reset label, testable |
| Touch handling | `Assets/ShakaLaka/AR/ArManipulationController.cs` | The only new file that talks to AR Foundation |
| Overlay button and hint | `Assets/ShakaLaka/App/ArPlacementScreen.cs` | UI stays in the app assembly |
| Wiring | `Assets/ShakaLaka/App/AppRoot.cs` | Starts on `Placed`, stops on leaving |
| Rig factory | `Assets/Editor/ArSceneBuilder.cs` | Adds the controller to the existing inactive rig |

`ShakaLaka.AR` gains no new assembly references and still does not reference `ShakaLaka.App`. The
app starts the controller, triggers the reset and stops it; the controller knows nothing about
screens, catalogues or the flow.

## Gesture rules in one table

| Gesture | What it does | Guard |
| --- | --- | --- |
| One finger drag | Moves the creature along detected planes | 16 px dead zone; UI taps ignored |
| Two finger pinch | Size from 0.5× to 2× the placed size | Ratio ignored under 24 px finger separation |
| Two finger twist | Turns the creature | Wrapped to -180..180; ignored if the finger axis is too short |
| Put it back | Restores position, facing and size | Only appears once placed |

## What you must do on the developer machine

Everything in `docs/AR_PLACEMENT.md` still applies (ARCore loader, URP AR Background Renderer
Feature, ARM64, API 24+, a supported phone). Then:

1. Open the project, run **Shaka Laka → Scenes → Create App Scene** (rebuild it so the rig gets the
   new controller), and run the EditMode tests.
2. Build to the phone, place a creature on the floor, then:
   - drag it a little and a lot, including towards the edge of the detected plane;
   - pinch it open and closed until it stops growing and shrinking;
   - twist it with two fingers both ways;
   - walk around it and confirm it stays anchored and does not slide;
   - press **Put it back** and confirm it returns to the placement pose;
   - tap a button while the creature is under the finger and confirm it does not jump.

## What is verified and what is not

Verified here: the structural checks (`node tools/verify-project.mjs`) confirm the files, the
assembly wiring, the plane raycast used for dragging, the pinch/twist calls, the reset path, the
scene factory adding the controller, the app wiring, and the documentation. The pure maths and the
state have 16 EditMode tests written (`Assets/Tests/EditMode/ArInteractionTests.cs`).

**Not verified, and cannot be from this workspace:**

- No C# has been compiled. Any API or typo error will show up on first open in Unity.
- No touch screen has ever fed this code. Every threshold (16 px dead zone, 24 px pinch guard,
  0.5–2× limits) is a considered guess, not a measured value.
- **The twist sign is unproven.** Screen coordinates are y-up while Unity yaw is clockwise from
  above, so the controller subtracts the screen angle. If two fingers turn the creature the wrong
  way on the phone, flip that one sign in `HandlePinch`.
- Dragging has never been tried against a real plane, so how it feels at the edge of a detected
  plane, or with a plane that is lost mid-drag, is unknown.
- The character's pivot comes from the `.glb`. Scaling turns about that pivot; if a model's origin
  is not near its feet, the creature may grow into the floor or float.
- The reset has never been pressed, and the overlay copy has never been read on a screen.

## Known limits in this phase

- **No plane visuals.** As in Phase 5, only the reticle shows what ARCore found.
- **Two-finger gestures need two fingers.** With one hand holding the phone, the child needs a
  helpful grown-up. No on-screen slider alternative exists yet.
- **No rotation snapping or free vertical movement.** The creature stays on the floor.
- **Gestures start only with a fresh touch.** Lifting one finger from a pinch does not continue as
  a drag; the child lifts and touches again. This deliberately prevents a jump.
- **Reset returns to the placement pose**, not to a saved pose from a previous session.
- **No persistence.** Closing the app still loses the placement; saved creations are Phase 7.
- **Returning to Preview reloads the character from disk**, as it did in Phase 5.
