# Asset policy

The product promise is that a child's drawing becomes a real, appealing 3D character. That promise is broken by placeholder or stolen assets, so this policy is strict.

## Hard rules

1. **No invented 3D assets.** A `.glb` may only enter the repository if a human obtained it from a real source with a licence that permits redistribution inside an app.
2. **No ripped game models, no scraped model sites with unclear terms, no AI-generated meshes presented as production assets.**
3. **Every asset has a record.** Each file gets an entry in `Assets/StreamingAssets/Characters/catalog.json`:

   ```json
   {
     "version": 1,
     "characters": [
       {
         "id": "friendly-dragon",
         "displayName": "Friendly Dragon",
         "file": "friendly-dragon.glb",
         "sourceUrl": "https://example.com/friendly-dragon",
         "author": "Example Artist",
         "license": "CC-BY-4.0",
         "licenseUrl": "https://creativecommons.org/licenses/by/4.0/",
         "attributionRequired": true,
         "attributionText": "Friendly Dragon by Example Artist, CC-BY-4.0",
         "rigged": true,
         "animations": ["Idle", "Wave"],
         "idleAnimation": "Idle",
         "triangleCount": 12000,
         "fileBytes": 3456789
       }
     ]
   }
   ```

4. **Attribution is honoured.** If the licence requires credit, the credit appears in the app's Settings/About screen, not only in a text file.
5. **Size budget.** Each character should stay under ~8 MB and ~30k triangles so it loads quickly on a mid-range phone and places comfortably in AR.
6. **License compatibility.** CC0 and CC-BY are fine. CC-BY-SA and NC/ND licences need a product decision before use; "free download" sites are not a licence.

## Technical requirements per character

| Requirement | Why |
| --- | --- |
| `.glb` (binary glTF 2.0), embedded textures | Single-file loading through glTFast |
| Real-world scale, roughly 0.2–0.6 m tall, Y-up, origin at the feet | AR placement and ground alignment |
| Linear-space PBR materials, no custom shaders | URP compatibility |
| Optional but strongly preferred: rig with an `Idle` clip | Animation without bespoke work |
| No baked lighting, no cameras, no lights inside the file | The AR scene supplies its own |

## Verified by code, not just by review

`node tools/verify-project.mjs` reads `catalog.json` and fails when:

- an entry has no `id`, no `file` or no `license`;
- an entry points at a `.glb` that is not on disk;
- a `.glb` exists in the project but is not listed in the catalog.

The runtime does the same checks in `CharacterCatalog.Parse`: invalid entries are dropped individually with an error message, so one bad row cannot break the rest of the catalog.

## Verification before adding an asset

1. Open the file in a glTF viewer and confirm it looks like the intended character and is not broken.
2. Check the licence text at the source URL yourself and record it. Do not trust a search result summary.
3. Create the preview scene (**Shaka Laka → Scenes → Create Character Preview Scene**), press Play and confirm it loads without Console warnings, at a sensible size with its idle animation.
4. Record the triangle count and file size in the catalog entry.

## What the repository contains today

**No 3D assets.** `catalog.json` has an empty `characters` array. This is deliberate: fabricating a `.glb` to make the folder look complete would misrepresent the project.
