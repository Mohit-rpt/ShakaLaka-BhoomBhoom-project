# Character assets

This folder ships **empty on purpose**. A `.glb` may only be added here when it is a real,
licensed model whose source and licence are recorded in `catalog.json`. See
`docs/ASSET_POLICY.md` before adding anything.

## Adding a character

1. Put the binary model here, for example `friendly-dragon.glb`. It must be self-contained
   (textures embedded), Y-up, roughly 0.2-0.6 m tall with the origin at its feet.
2. Add one entry to `catalog.json`:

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
      "animations": ["Idle"],
      "idleAnimation": "Idle",
      "triangleCount": 12000,
      "fileBytes": 3456789
    }
  ]
}
```

3. Prefix characters with `Assets/` in Unity, then open
   **Shaka Laka → Scenes → Create Character Preview Scene** and press Play to check that it
   loads and animates.

## Rules the code enforces

- `id` may only contain letters, digits, `-` and `_`; it must be unique.
- `file` must be a bare `.glb` file name in this folder (no folders, no `..`).
- `license` is required. Either `sourceUrl` or `author` must be present.
- `node tools/verify-project.mjs` fails on a catalog entry whose file is missing, and on any
  `.glb` in the project that is not listed here.
