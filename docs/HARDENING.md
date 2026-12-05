# Hardening (Phase 9)

What the app does on a slow phone, a missing helper and a child who needs bigger text. Every
number here is a deliberate, testable rule rather than a hope; the parts that can only be proven
on hardware are listed at the end.

## Performance: one profile per phone

`ShakaLaka.Quality.PerformanceProfile` is built once at startup from what Android reports
(`SystemInfo.systemMemorySize`, `SystemInfo.processorCount`). Nothing else in the app decides a
frame rate or a decoding budget.

| Tier | When | Frame cap | Thumbnails decoded | Longest thumbnail side |
| --- | --- | --- | --- | --- |
| Low | under 3 GB RAM, or fewer than 4 cores | 30 fps | 8 | 512 px |
| Medium | everything else, including unknown hardware | 60 fps | 12 | 768 px |
| High | 6 GB RAM or more | 60 fps | 20 | 1024 px |

Rules that matter:

- A zero from the platform ("it did not tell us") is **Medium**, never Low. A phone must not be
  punished for a missing syscall.
- No feature is tied to the tier. Drawing, recognition, placement and saving work on every tier;
  only the frame cap and the memory spent on pictures change.
- The tier is decided once. Changing it while a child is halfway through has no benefit and only
  adds ways to fail.

### Thumbnails are bounded twice

The creations list used to decode every saved drawing at full canvas size. On a 3 GB phone that is
how a list kills the app. Now:

1. `PerformanceProfile.MaxThumbnails` decides how many rows get a picture at all (older rows still
   open, with a `?`).
2. `CreationThumbnail.TryCreate` decodes the PNG, asks `ThumbnailPlan.Fit` for the largest size the
   profile allows, and box-averages the pixels down with `TextureResampler` before releasing the
   full-size texture. `ThumbnailPlan` never enlarges a small drawing and preserves the aspect ratio.
3. Leaving **My creations** disposes the pictures and asks Unity to unload unused assets.
4. `OnLowMemory` drops the thumbnails immediately and tells the child their drawings are safe,
   instead of risking the process being killed with a creation open.

## Offline and error states

`ConnectionMonitor` records what actually happened to recognition:

- A real HTTP response of any status (including 422 "not a creature" and 429 "too many") proves
  the helper is reachable. It is never shown as offline.
- Only a request that never got an HTTP response counts, and **two in a row** are needed before
  Home says the helper cannot be reached. One dropped packet is not an outage.
- While offline the app still draws, still shows the drawing on the fallback card, and still shows
  a friend if one is installed. The notice names Settings so a grown-up can fix the address.

### Trying again without redrawing

The recognition client already retries one network failure on its own. The **Try again** button on
the preview is for the case where two attempts still got nothing:

- It appears only when the outcome was `Unavailable` or `RateLimited`; it resends the **same**
  drawing, so an offline moment does not cost the child their picture.
- `RetryBudget` allows three resends per drawing with an 8-second gap, and resets when a new
  drawing is made. A child tapping repeatedly cannot hammer a home server.
- When the budget or the cooldown says no, the button explains with one friendly line rather than
  doing nothing.

## Accessibility basics

### Bigger text

- **Settings → Text: normal / large** switches `AppUi.TextScale` between 1.0 and 1.3.
- Every label and button is built through `AppUi.CreateLabel`, so the whole UI grows together.
- The setting is persisted through `AccessibilitySettings` (PlayerPrefs) and clamped to 1.0–1.3,
  so a corrupted preference cannot make the screen unreadable or overflow it.
- Changing the size rebuilds the current screen, because font sizes are applied when labels are
  built.

### Less motion

- **Settings → Motion: on / reduced** stops the processing animation and the preview turntable.
  Recognition, placement and saving are untouched; reduced motion removes movement, not features.
- The choice is stored beside the text size and is read once at startup.

### Contrast

`ContrastRatio` implements the WCAG 2.1 relative-luminance maths. The palette's body text passes
4.5:1 on the background, cards and surfaces. White ink does **not** pass on the accent blue
(about 2.7:1), so `AppUi.LegibleText` picks the readable ink for every button label: the caller's
colour when it passes, otherwise whichever of the dark background or white contrasts more. A new
button colour cannot silently produce unreadable text.

### Finger targets

`TouchTargets` encodes Android's 48 dp minimum. The canvas reference height is 1920 units, which
makes 48 dp **144 reference units**; `TouchTargetPad` adds an invisible, tap-through child to every
button and grows it to at least that size. A short screen or an unusually small layout row can no
longer leave a button below a child's finger size, and the visible design does not change.

### What is deliberately not claimed

TalkBack and other screen readers are **not** wired up. Unity UGUI needs explicit accessibility
nodes, and claiming support without a device and a screen reader would be false. The large-text
and contrast work is real and testable; screen-reader support is a separate, unstarted piece of
work recorded in `DEVICE_TEST_MATRIX.md`.

## What still needs a real device

None of this has been compiled or measured. In particular:

- The 30/60 fps caps are **intentions**, not measurements. Frame time on a real phone decides
  whether the Low tier should cap lower or drop another effect.
- Peak memory while scrolling twenty thumbnails has not been profiled. The bounds are designed to
  make it safe; only a device can show the actual number.
- `OnLowMemory` has never been called by Android here.
- The offline notice depends on real Wi-Fi loss and a real unreachable host.
- Text at 1.3× and every button's 144-unit pad have not been seen on a screen; overflow and
  overlap are layout risks until rendered.
- The retry cooldown has never been tapped by a human.

`docs/DEVICE_TEST_MATRIX.md` turns these into a checklist a person can run on hardware.
