# Recognition backend

Node + Express + TypeScript. It receives a drawing, asks Gemini what the child drew, and answers with an id that exists in the app's character catalog. The Gemini key stays here, server-side, and never reaches the phone.

The wire format is in [`../docs/API_CONTRACT.md`](../docs/API_CONTRACT.md).

## Setup

```bash
cd backend
npm install
cp .env.example .env      # then paste your key into GEMINI_API_KEY
npm run build
npm test                  # tests run offline, no key needed
npm start                 # http://localhost:8080
```

`backend/.env` is git-ignored. The key is read once at startup, sent only to Google, and never included in a response or a log line.

Get a key at <https://aistudio.google.com/apikey>.

## Configuration

| Variable | Default | Purpose |
| --- | --- | --- |
| `GEMINI_API_KEY` | none | Required for recognition. Without it the server still starts and `/health` works, but `/recognize` answers `502 upstream_error`. |
| `GEMINI_MODEL` | `gemini-2.5-flash` | Vision model. Change it without touching code. |
| `GEMINI_BASE_URL` | Google's `v1beta` URL | Only for a proxy or emulator. |
| `GEMINI_TIMEOUT_MS` | `15000` | Model request timeout. |
| `PORT` | `8080` | Listening port. |
| `MAX_IMAGE_BYTES` | `4194304` | Largest accepted drawing (4 MB). |
| `RATE_LIMIT_WINDOW_MS` / `RATE_LIMIT_MAX` | `60000` / `20` | Per-IP limit on `/api/v1`. |
| `CHARACTER_CATALOG_PATH` | `../Assets/StreamingAssets/Characters/catalog.json` | The app's catalog is the single source of truth for valid ids. |
| `LOG_LEVEL` | `info` | `debug`, `info`, `warn` or `error`. |

The server binds `0.0.0.0` so an Android device on the same network can reach it. Do not expose it to the internet without the rate limit, and read the security notes in the API contract first.

## Behaviour worth knowing

- **The catalog decides what is possible.** Ids are read from the app's `catalog.json` and checked against it, so the backend cannot name a character the app cannot show. Today that catalog is empty, so `/api/v1/recognize` answers `422 unrecognized` with "No characters are installed yet". Add licensed `.glb` files and catalog rows first.
- **The model never invents an id that is returned.** Unknown ids are dropped. If the model's label matches a catalog name (or slug), the answer is remapped and marked `source: "catalog", fallback: true` so the app does not overclaim.
- **Images are checked, not trusted.** Declared content type, magic bytes and size must all agree. Non-image bytes declared as PNG are rejected.
- **Nothing is written to disk.** Uploads live in memory for the request only.
- **Every error is one of the contract's codes.** Provider errors, timeouts and stack traces are logged here and replaced with a friendly `upstream_error`.

## Layout

```
src/config.ts            env parsing and limits
src/catalog.ts           shared catalog loading and id/name lookup
src/imageValidation.ts   magic-byte and size checks
src/gemini.ts            REST client, prompt, JSON parsing
src/recognition.ts       model answer -> catalog id, fallback rules
src/routes/recognize.ts  multipart route
src/app.ts               middleware, rate limit, health, error shapes
src/server.ts            startup, logging, graceful shutdown
test/recognize.test.ts   offline tests with a fake model
```
