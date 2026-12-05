# My creations (Phase 7)

A child can keep a drawing and the friend it became, see everything they have made, open one
again, and delete it. Everything lives in the app's own storage on the device, with no account and
no network. **This code has never been compiled or run**, and the on-device storage path has never
been written to; the automated tests use a temporary folder on the machine instead.

## How it works

1. On the preview screen, once a creature has loaded, **Keep it** appears. Tapping it saves the
   transparent PNG that was sent for recognition plus the character's id and display name.
2. **Saved!** replaces the button, so a second tap cannot save a duplicate.
3. Home now has **My creations**. It lists saved drawings newest first, each with the child's
   picture, the friend's name and when it was made.
4. **Open** reads the saved drawing and metadata back and shows the same preview screen, with
   **Your creature is back**. If the character is no longer installed, the drawing is framed
   instead and the copy says so.
5. **Delete** asks for a second tap ("Tap again", for four seconds). One stray finger cannot erase
   a drawing. The folder is removed and the list refreshes.
6. Nothing leaves the device: no upload, no account, no sync.

## Storage layout

Under `Application.persistentDataPath` (Unity's private app folder), one folder per creation:

```
creations/
  20261204-070500-ab12cd/
    drawing.png      the transparent PNG the child drew
    metadata.json    who it was, and when
  20261204-070500-ab12cd.tmp/   only ever exists during a save
```

`metadata.json` (version 1):

```json
{
  "version": 1,
  "id": "20261204-070500-ab12cd",
  "createdUtc": "2026-12-04T07:05:00.0000000Z",
  "characterId": "dragon",
  "characterName": "Dragon",
  "drawingFile": "drawing.png"
}
```

Rules that matter:

- **The folder name is the id and wins over the file.** A hand-edited metadata file cannot point
  the app at another folder, because reading, listing and deleting all use the validated folder
  name, and the drawing is always read from the fixed `drawing.png`.
- **Ids are checked before any path is built.** Letters, digits, `-` and `_` only, up to 64
  characters, never starting with a dot. `../escape` is refused everywhere.
- **Saves are atomic.** The drawing and metadata are written into `<id>.tmp/`, then the folder is
  renamed to `<id>`. A crash can leave a temporary folder, which is never listed, but never a
  half-written creation.
- **One bad folder never hides the rest.** Unreadable or invalid metadata is skipped with a
  warning.
- **Bounded.** At most 100 creations of at most 8 MB each (`CreationLimits`), with a child-facing
  "ask a grown-up to delete one" message when full.

## Module layout

| Piece | Where | Why |
| --- | --- | --- |
| Id rules | `Assets/ShakaLaka/Creations/CreationId.cs` | A safe folder name, checked before every path |
| Limits | `Assets/ShakaLaka/Creations/CreationLimits.cs` | Count and drawing size caps |
| Metadata schema | `Assets/ShakaLaka/Creations/CreationRecord.cs` | `metadata.json`, validation, display name |
| List wording | `Assets/ShakaLaka/Creations/CreationLabels.cs` | "Made today", "2 creations", empty state |
| Save, list, open, delete | `Assets/ShakaLaka/Creations/CreationStore.cs` | All disk access; no scene objects |
| List UI | `Assets/ShakaLaka/App/CreationListScreen.cs` | Scrolling rows, thumbnails, two-tap delete |
| Keep button | `Assets/ShakaLaka/App/PreviewScreen.cs` | Save on the preview screen |
| Entry point | `Assets/ShakaLaka/App/HomeScreen.cs` | "My creations" on Home |
| Wiring | `Assets/ShakaLaka/App/AppRoot.cs` | Loads the list, opens one, saves, deletes |
| Flow | `Assets/ShakaLaka/App/AppFlow.cs` | Home → Creations → Preview/Home/Drawing |

`ShakaLaka.Creations` references only `ShakaLaka.Core` (for `ShakaLakaPaths`). It does not know
about the app, the UI or recognition, so the storage rules are testable on their own. The app
decides when to save and what to show.

## What needs a real device

None of this has been exercised on Android. On a phone, check:

1. `Application.persistentDataPath` is writable and survives force-stopping the app and rebooting
   the phone. Open a saved creation after a restart.
2. Saving shows **Saved!** and the creation appears under **My creations** with the right picture.
3. Reopening after a restart still finds the `.glb` character (the catalog is in StreamingAssets,
   so only the creation metadata and drawing come from persistent storage).
4. Deleting removes the folder and the row, and the drawing does not reappear after a restart.
5. Filling a little storage (or saving many large drawings) produces the friendly "ask a grown-up"
   message rather than a crash, and never leaves a `.tmp` folder visible.
6. Twenty thumbnails load without a long pause or an out-of-memory warning; the list is capped at
   twenty for this reason.
7. Uninstalling the app removes the creations, as with any app-private data. Android auto-backup
   may copy them off-device depending on the player's backup settings; nothing in this code
   controls that.

## What is verified and what is not

Verified here: `node tools/verify-project.mjs` confirms the storage files, the assembly wiring, the
atomic rename, the checked ids, the UI entry points and the documentation. 20 EditMode tests are
written in `Assets/Tests/EditMode/CreationsTests.cs` covering save, list order, reopen, delete,
unsafe ids, empty/oversized drawings, the creation limit, corrupt metadata, stray `.tmp` folders,
the folder name winning over metadata, id rules, list wording, the flow and the reopened copy.

**Not verified:** no C# has been compiled, no test has run, no file has ever been written to a
phone. The tests use a temporary folder via `System.IO`; Android's file system, permissions,
backup behaviour, free-space errors and the real disk speed are all untested. The list layout at
1080×1920 has never been rendered.

## Known limits in this phase

- **A creation is a drawing and a friend, not a room.** Where the creature was placed with AR is
  not saved; reopening goes to the preview, and placement starts fresh.
- **No renaming or editing.** Saving again from a reopened creation is deliberately not offered.
- **No cloud backup or sync.** Creations live on one device; Android's own backup may copy them.
- **Only the newest twenty drawings get thumbnails.** Older ones are still listed and openable,
  with a "?" instead of a picture.
- **Delete is immediate after the second tap.** There is no recycle bin and no undo.
- **Reloading the whole list after a delete** re-reads the files; acceptable at this size,
  measured later if list sizes grow.
