# Settings, camera permission and layout (Phase 8)

Three grown-up concerns are now handled in code: the address of the drawing-helper computer, the
camera permission before AR starts, and keeping the UI clear of notches, rounded corners and
gesture bars. **None of it has been compiled or run.** The permission dialog, the keyboard over the
settings field and a real notched phone can only be checked on a device.

## Settings screen

Home has a small **Settings** button in the top-left corner. The screen shows:

- the address of the drawing helper in an editable field (`http://192.168.1.20:8080` style);
- **Save address**, which checks the address before storing it;
- **Use the default**, which removes the saved address (`http://10.0.2.2:8080`, the Android
  emulator's alias for the developer's computer);
- the reason when an address is not accepted (missing `http://`, spaces, no host, a query string).

A saved address is used for the next recognition immediately: the app rebuilds its recognition
service against the new URL, so no restart is needed.

### What counts as a valid address

`BackendAddress.TryNormalize` accepts only:

- a non-empty string with no spaces;
- an absolute `http://` or `https://` address with a host;
- no query string and no fragment.

Leading and trailing spaces are trimmed and trailing slashes are removed, so
`  http://192.168.0.5:8080/  ` becomes `http://192.168.0.5:8080`. The stored key is the one
recognition already used (`shakalaka.ai.backend-url`), now defined once in
`ShakaLaka.Core/BackendDefaults.cs` so the two can never drift apart.

## Camera permission flow

Camera access is asked for only when the child taps **Put it in your room**, so the request has a
reason the child can see:

1. The placement screen opens with the room camera still off. A card explains why the camera is
   needed ("The picture stays on this phone") and offers **Allow camera** or **Not now**.
2. **Allow camera** asks Android once. The button shows "Waiting..." and cannot be tapped again
   while the system dialog is open.
3. Allowed: the card disappears and AR starts immediately, with the character that was already
   loaded.
4. Refused: the card explains that a grown-up can allow the camera in the phone's Settings, and
   offers **Try again** or **Not now**. **Not now** returns to Preview; nothing is forced.
5. If no answer arrives at all, the request is treated as refused after 25 seconds rather than
   leaving the app waiting forever.

On every platform except Android (including the Editor) the camera is treated as already allowed,
because there is no runtime permission to grant. The Android piece uses Unity's built-in
`Android.Permission` API, so no extra plugin is needed.

## Layout on small screens and notches

- Each canvas now has a full-screen **SafeArea** container with `SafeAreaFitter`, which sets the
  container's anchors to `Screen.safeArea`. Every screen is built inside it, so the AR overlay and
  the camera card avoid notches and gesture bars too. The drawing scene gets its own safe-area
  container because its toolbar runs to the bottom edge.
- The canvas scaler picks its blend from the screen shape (`ScreenLayout.MatchWidthOrHeight`):
  tall phones scale by width so nothing is cut off sideways, wide screens and tablets scale by
  height so the bottom rows stay on screen, and ordinary phones keep the 0.5 blend.
- All screens are anchored in fractions of the screen, not fixed pixels, and the settings controls
  sit in the upper half so the keyboard cannot cover them.

## Module layout

| Piece | Where | Why |
| --- | --- | --- |
| Address validation | `Assets/ShakaLaka/Settings/BackendAddress.cs` | Pure string rules, testable |
| Stored setting | `Assets/ShakaLaka/Settings/SettingsStore.cs` | PlayerPrefs behind a small interface |
| Shared defaults | `Assets/ShakaLaka/Core/BackendDefaults.cs` | One key and default for recognition and settings |
| Permission decisions | `Assets/ShakaLaka/Device/CameraPermissionGate.cs` | Pure state machine plus copy |
| Android permission | `Assets/ShakaLaka/Device/CameraPermissionBackend.cs` | The only file that calls the Android API |
| Safe area maths | `Assets/ShakaLaka/Layout/SafeAreaMath.cs` | Pure, testable insets |
| Safe area component | `Assets/ShakaLaka/Layout/SafeAreaFitter.cs` | Applies the insets, re-applies on change |
| Screen scaling | `Assets/ShakaLaka/Layout/ScreenLayout.cs` | Tall/wide blend choice |
| Settings UI | `Assets/ShakaLaka/App/SettingsScreen.cs` | Field, save, reset, back |
| Permission UI | `Assets/ShakaLaka/App/CameraPermissionScreen.cs` | Rationale, allow, refused copy |
| Wiring | `Assets/ShakaLaka/App/AppRoot.cs` | Applies the address, gates AR, owns the cards |

`ShakaLaka.Settings` references only `Core`. `ShakaLaka.Device` and `ShakaLaka.Layout` reference
nothing project-level. The app is still the only composition root.

## What needs a real device

1. **The camera dialog.** Deny it once and confirm the refused copy appears and **Not now** returns
   to Preview. Allow it and confirm AR starts without a second prompt. On Android 11+, denying
   twice can turn the dialog off; the app then stays on the refused card and a grown-up must allow
   the camera in the phone's Settings. Confirm that path.
2. **The camera permission in the manifest.** ARCore's plugin adds `android.permission.CAMERA` to
   the built manifest. Check the built APK or the device's App info -> Permissions. Without it the
   request silently fails.
3. **Cleartext HTTP.** Android 9+ blocks plain `http://` traffic unless the app allows it. If the
   helper never answers on a real phone but works from a desktop browser, this is the cause: use an
   HTTPS helper, or add a manifest `android:usesCleartextTraffic="true"` and rebuild. The project
   ships no custom Android manifest yet, so this is unverified.
4. **The settings keyboard.** Type an address on a small phone and confirm the Save button stays
   visible above the keyboard.
5. **A notched phone.** Confirm the Home buttons, the AR instructions and the drawing toolbar are
   not under a notch, rounded corner or gesture bar, and that the drawing toolbar is not cut off.
6. **A very tall phone and a tablet.** Confirm the Home screen and the creations list fit without
   clipped buttons, and that the scaler's tall/wide choice does not make text unreadable.
7. **Rotation** is locked to portrait, so landscape is not a supported path yet.

## Known limits in this phase

- **No connection test.** The settings screen validates the address's shape but does not call the
  helper to prove it is reachable; the next drawing is the test.
- **The default address is the emulator alias.** A physical phone needs the computer's LAN address
  typed in, and both devices on the same network.
- **No QR code or discovery.** Typing an IP address is a grown-up job by design.
- **The camera card always offers "Try again".** It cannot tell "denied" from "denied and don't ask
  again" without an extra Android API, so it explains the Settings route instead.
- **Safe area applies to the app's canvases.** A future world-space UI would need its own fitter.
