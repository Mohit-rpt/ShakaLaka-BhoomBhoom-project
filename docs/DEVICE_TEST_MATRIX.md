# Device test matrix

Everything below is **unrun**. The authoring environment has no Unity Editor, no Android SDK and
no ARCore phone, so this list is what a developer must execute to turn "written" into "verified".
Record the phone model, Android version, RAM and display in the first row.

Mark each line Pass / Fail / Blocked, with a note and a screenshot where the result is visual.

## 1. Build and first run

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 1.1 | Open the project in Unity 6.3 LTS; let packages resolve | No compile errors; `packages-lock.json` generated | |
| 1.2 | Run **Window → General → Test Runner → EditMode → Run All** | All EditMode tests pass | |
| 1.3 | **Shaka Laka → Scenes → Create App Scene**, build an ARM64 APK (API 24+) | Build succeeds; no missing scene or manifest error | |
| 1.4 | Install and launch | Splash for under 2 s, then Home | |
| 1.5 | Check the log for `[Shaka Laka] PerformanceProfile(...)` | One line with a tier and frame cap | |
| 1.6 | Kill and relaunch | No crash; Home returns | |

## 2. Drawing and recognition

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 2.1 | Draw with one finger, change colour and brush, undo, clear | Every stroke follows the finger; undo removes the last stroke | |
| 2.2 | Tap **Use it** on an empty page | Refused with a friendly line, stays on the drawing | |
| 2.3 | With the helper running and a real `.glb` installed, draw and submit | Processing, then Preview with the matched character | |
| 2.4 | Submit a deliberately unrecognisable scribble | Unrecognised card, drawing shown, a friend offered if installed | |
| 2.5 | Turn the phone during Processing | Screen stays usable; no stuck screen (rotation policy is whatever the player settings say) | |

## 3. Offline and retry

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 3.1 | Stop the backend, draw and submit once | Friendly unavailable card, **Try again** appears | |
| 3.2 | Go Home, then back to the fallback path | Home shows the helper notice only after **two** failed requests | |
| 3.3 | Start the backend and tap **Try again** | Same drawing is resent; Preview shows the result; no redraw needed | |
| 3.4 | Tap **Try again** four times as fast as possible | At most three resends; after that a "make a new drawing" line | |
| 3.5 | Tap **Try again** twice within 8 seconds | Second tap explains to wait; only one request is sent | |
| 3.6 | With the backend up, submit a drawing it rejects (422) | No offline notice; no "Try again" is offered | |

## 4. AR placement and gestures

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 4.1 | Tap **Put it in your room** on a fresh install | Camera permission card explains why | |
| 4.2 | Deny the camera | Card explains how to allow it in Settings; **Try again** present | |
| 4.3 | Allow the camera | AR starts; floor search, then "tap to place" | |
| 4.4 | Tap a detected plane | Character stands on the floor, facing the child | |
| 4.5 | Walk around the placed character | It stays anchored to the same spot | |
| 4.6 | Drag with one finger | Character follows along the floor; a tap does not nudge it | |
| 4.7 | Pinch out and in to both ends | Size stops at 0.5× and 2× the placed size | |
| 4.8 | Twist with two fingers both directions | Character turns the way the fingers turn (if not, flip the sign in `HandlePinch`) | |
| 4.9 | Tap **Put it back** | Position, facing and size return to the placed pose | |
| 4.10 | Leave AR | Camera stops; menu camera returns; nothing is left holding the camera | |

## 5. Creations

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 5.1 | On Preview, tap **Keep it** | Button becomes **Saved!**; a second tap cannot save again | |
| 5.2 | Open **My creations** | Newest first, with picture, name and date | |
| 5.3 | Save more drawings than the profile's thumbnail limit | Only the newest rows have pictures; the notice says so; older rows still open | |
| 5.4 | Scroll the list hard for 30 seconds | No jank collapse, no crash; memory does not keep climbing | |
| 5.5 | Force-stop the app, relaunch, open **My creations** | Saved drawings are still there | |
| 5.6 | Open a saved creation | Drawing and 3D friend restored; **Keep it** is not offered | |
| 5.7 | Tap **Delete** once, wait 5 s | Returns to **Delete** without deleting | |
| 5.8 | Tap **Delete** twice within 4 s | Row disappears; the folder is gone after a restart | |

## 6. Settings, permissions and layout

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 6.1 | Set a bad helper address and tap **Save address** | Refused with a reason; the previous address still works | |
| 6.2 | Set the computer's LAN address, draw | Recognition uses the new address without a restart | |
| 6.3 | Tap **Use the default** | Address returns to the documented default | |
| 6.4 | Open Settings with the keyboard up | Field and buttons stay visible above the keyboard | |
| 6.5 | Run on a notched phone and a gesture-bar phone | No text or button under a notch, rounded corner or bar | |
| 6.6 | Run on a short/wide screen | Bottom rows remain reachable; nothing is cut off | |
| 6.7 | Check cleartext HTTP works on Android 9+ | Recognition reaches a plain `http://` helper (manifest/network config) | |

## 7. Accessibility

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 7.1 | Settings → **Text: large** | Every screen rebuilds with bigger text; nothing overlaps or clips | |
| 7.2 | Restart the app | Large text is still on | |
| 7.3 | Settings → **Text: normal** | Text returns to the design size everywhere | |
| 7.4 | Settings → **Motion: reduced** | Processing text stops animating; preview no longer turns the character | |
| 7.5 | Place in AR with reduced motion | Placement and gestures still work | |
| 7.6 | Restart the app | Reduced motion is still on | |
| 7.7 | Tap every button with a thumb, including small ones (Settings, Delete, Back) | Each responds without precise aiming (48 dp pad) | |
| 7.8 | Read every screen at arm's length | Body text and helper lines are legible | |
| 7.9 | Enable TalkBack and swipe through Home | **Known gap:** labels are not exposed as accessibility nodes; record what is actually announced | |

## 8. Performance and memory

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 8.1 | On a low-tier phone, watch the drawing screen | Input follows the finger; frame cap does not make drawing feel laggy | |
| 8.2 | Profile the creations list with the maximum thumbnails | No large allocation spikes; no GC stall over ~50 ms | |
| 8.3 | Fill storage close to full, then save | Friendly "could not be saved" line, not a crash | |
| 8.4 | Open many creations in a row | Memory is released between screens (no monotonic climb) | |
| 8.5 | Trigger a low-memory condition (or `adb shell am send-trim-memory`) | Thumbnails drop, a safe notice appears, the app survives | |
| 8.6 | Measure real frame time on each tier | The chosen caps and thumbnail budgets are justified, or adjusted here | |

## 9. Failure honesty

| # | Step | Expected | Result |
| --- | --- | --- | --- |
| 9.1 | Airplane mode, cold start | App opens; Home reports no friends if the catalog is empty; drawing still works | |
| 9.2 | Empty catalog, submit a drawing | "Ask a grown-up to add one"; no invented character | |
| 9.3 | Helper returns garbage / 500 | Friendly unavailable card; no stack trace on screen | |
| 9.4 | Remove a character's `.glb` but keep its catalog row | Entry dropped at load with a logged reason; app still boots | |

Report the results with the phone details at the top. Any Fail is a blocker for Phase 10.
