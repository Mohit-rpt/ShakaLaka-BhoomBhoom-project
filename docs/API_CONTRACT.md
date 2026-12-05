# API contract

Implemented in `backend/` (Phase 3). The server holds the Gemini key; the app never sees it. The Unity client that consumes this contract is still to be written.

Base URL is configuration, not a constant: the app reads it from settings (default points at a dev machine on the LAN).

## `GET /health`

```
200 { "status": "ok", "version": "1.0.0", "characters": 2, "recognitionConfigured": true, "model": "gemini-2.5-flash" }
```

`characters` is the number of valid entries in the shared catalog. `recognitionConfigured` is true only when a key is present and the catalog is non-empty, so a device can tell the difference between "AI is ready" and "AI is set up but has nothing to offer".

## `POST /api/v1/recognize`

`multipart/form-data`:

| Field | Type | Required | Notes |
| --- | --- | --- | --- |
| `image` | file | yes | PNG, transparent background, ≤ 4 MB |
| `locale` | text | no | BCP-47, e.g. `en`, used for any returned label |

Response `200`:

```json
{
  "requestId": "3f0c…",
  "characterId": "friendly-dragon",
  "confidence": 0.82,
  "label": "dragon",
  "alternatives": [
    { "characterId": "friendly-dinosaur", "confidence": 0.41 }
  ],
  "source": "gemini",
  "fallback": false
}
```

- `characterId` must exist in the app's curated catalog. The backend reads the same `Assets/StreamingAssets/Characters/catalog.json`, so it cannot return an id the app cannot display. Ids the model invents are dropped.
- `confidence` is 0..1. The app may apply its own threshold.
- `source` is `gemini` when the model named a catalog id, or `catalog` when the model's label was remapped onto a catalog name.
- `fallback: true` means the app should not claim the drawing was understood with confidence. It is set together with `source: "catalog"`.
- At most 3 `alternatives` are returned, highest confidence first.
- An empty catalog is answered with `422 unrecognized` before any model call, because nothing could be shown anyway.

Errors:

| Status | `code` | Meaning | App behaviour |
| --- | --- | --- | --- |
| 400 | `invalid_image` | Missing, empty, wrong type or too large | Ask the child to draw again |
| 415 | `unsupported_media` | Not PNG/JPEG | Internal bug; log |
| 422 | `unrecognized` | Model ran but nothing mapped | Offer alternatives or a generic character |
| 429 | `rate_limited` | Per-client limit | Retry later, show a friendly message |
| 502 | `upstream_error` | Gemini failed | Fallback character + `fallback: true` |
| 500 | `internal_error` | Anything else | Fallback character + `fallback: true` |
| 404 | `not_found` | Unknown route | Internal bug; log |

A missing `GEMINI_API_KEY` is reported as `502 upstream_error`: the server is up but cannot recognise yet.

Error body shape:

```json
{ "code": "unrecognized", "message": "Could not match the drawing.", "requestId": "3f0c…" }
```

## Client rules (Unity side)

Implemented in `Assets/ShakaLaka/AI/`; the backend URL is stored in `PlayerPrefs` under `shakalaka.ai.backend-url` (default `http://10.0.2.2:8080`, the Android emulator's host alias).

- Timeout 20 s for recognition, with a single retry on network error only. A timeout is not retried, and neither is any 4xx or 5xx.
- Confidence threshold is 0.4: below it the character is still offered, but as a question. A server `fallback: true` is always presented as unsure.
- An id the local catalog does not know is never displayed. The client tries the returned alternatives, then reports `Unavailable`.
- Never log the raw image or the API key. Log `requestId`, status and timing.
- Never show a stack trace to a child; map every failure to one of three messages: try again, no connection, or a friendly fallback.
- The app must work with the backend absent: it shows the fallback character path and says the AI is unavailable.

## Security notes

- `GEMINI_API_KEY` lives in `backend/.env` only, is read server-side, and never travels to the client. `.env` is git-ignored.
- Validate image content type and decode size on the server, not just the declared size.
- Add a per-IP rate limit before exposing the endpoint publicly.
- No user accounts in v1, so no authentication; the endpoint must be treated as public and rate limited accordingly.
