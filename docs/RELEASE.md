# Release runbook (Phase 10)

How to produce a signed Android App Bundle and submit it. **None of this has been executed**: the
authoring environment has no Unity Editor, JDK, Android SDK or keystore, so the build script and
the Play Console steps are written and reviewed, not run. Treat the first execution as a test.

The release code has two parts:

- `ShakaLaka.Release` - dependency-free rules: version validation, store listing limits, privacy
  policy text, signing requirements and the release gate. Covered by EditMode tests.
- `ShakaLaka.Editor.ReleaseBuild` - the Unity menu that applies settings, gathers the facts,
  refuses a bad release, builds the bundle and exports the two documents.

## 1. Prerequisites

- Unity 6.3 LTS with the Android Build Support module (SDK, NDK, JDK). Check with
  **Shaka Laka > Validate Environment**.
- An Android SDK whose target API meets Google Play's current requirement. The player setting uses
  `AndroidApiLevelAuto`, which picks the highest installed API; install a recent SDK platform or
  Play will reject the upload before review.
- An Android upload keystore. Create it once and keep it safe; losing it without Play App Signing
  means you cannot update the app.

```bash
keytool -genkeypair -v \
  -keystore ~/keys/shakalaka-upload.jks \
  -alias shakalaka-upload \
  -keyalg RSA -keysize 4096 -validity 10000
```

Store the keystore outside the project (or in a git-ignored `secrets/` folder). Never commit it.
The repository already ignores `*.keystore`, `*.jks`, `.env*` and `secrets/`.

## 2. Environment variables

The build reads secrets only from the process environment. It never logs a value, and it clears
the passwords from Unity's player settings after the build.

| Variable | Required for | Meaning |
| --- | --- | --- |
| `SHAKALAKA_KEYSTORE_PATH` | signed build | Absolute path to the upload keystore |
| `SHAKALAKA_KEYSTORE_PASSWORD` | signed build | Keystore password |
| `SHAKALAKA_KEY_ALIAS` | signed build | Alias inside the keystore |
| `SHAKALAKA_KEY_PASSWORD` | signed build | Password for that alias |
| `SHAKALAKA_VERSION_NAME` | apply settings | e.g. `1.0.0`; one to three dot-separated numbers |
| `SHAKALAKA_VERSION_CODE` | apply settings | Positive integer, greater than the last upload |
| `SHAKALAKA_PREVIOUS_VERSION_CODE` | validation | The last code uploaded, so a stale code is refused |
| `SHAKALAKA_PRIVACY_POLICY_URL` | validation | Public HTTPS address of the policy |
| `SHAKALAKA_CONTACT_EMAIL` | validation | Real contact address used in the policy |

Example for a local shell (never commit this file):

```bash
export SHAKALAKA_KEYSTORE_PATH="$HOME/keys/shakalaka-upload.jks"
export SHAKALAKA_KEYSTORE_PASSWORD='...'
export SHAKALAKA_KEY_ALIAS='shakalaka-upload'
export SHAKALAKA_KEY_PASSWORD='...'
export SHAKALAKA_VERSION_NAME='1.0.0'
export SHAKALAKA_VERSION_CODE='1'
export SHAKALAKA_PREVIOUS_VERSION_CODE='0'
export SHAKALAKA_PRIVACY_POLICY_URL='https://your.site/shaka-laka/privacy'
export SHAKALAKA_CONTACT_EMAIL='privacy@your.site'
```

In CI, put the same values in the CI secret store and export them for the Unity process.

## 3. Apply, validate, build

In the Editor:

1. **Shaka Laka > Release > Apply Release Player Settings** - sets the bundle id
   `com.shakalaka.bhoombhoom`, company/product name, version name and code, IL2CPP, ARM64 only,
   minimum API 25, target API automatic, linear colour, Vulkan/GLES3, portrait, internet
   permission, App Bundle output, development build off, and the keystore path/alias. It refuses
   an invalid or backwards version.
2. **Shaka Laka > Release > Validate Release Setup** - runs the gate. Errors block the build;
   warnings are decisions to record. It also checks the store listing length and that the policy
   document covers every required topic.
3. **Shaka Laka > Release > Build Signed App Bundle** - builds
   `Builds/Android/ShakaLaka-BhoomBhoom-<version>.aab`.

The same steps from a terminal (each launch is separate because `-quit` exits):

```bash
Unity -batchmode -quit -buildTarget Android -projectPath . \
  -executeMethod ShakaLaka.Editor.ReleaseBuild.ApplyReleasePlayerSettings

Unity -batchmode -quit -buildTarget Android -projectPath . \
  -executeMethod ShakaLaka.Editor.ReleaseBuild.BuildSignedAppBundle
```

`BuildSignedAppBundle` re-runs the gate and refuses to build if anything fails.

### What the gate refuses

- A version name that is not one to three dot-separated numbers.
- A version code below 1, above 2,100,000,000, or not greater than
  `SHAKALAKA_PREVIOUS_VERSION_CODE`.
- A missing App scene, or a scene that is not enabled in Build Settings.
- The Android module missing, a development build, Mono instead of IL2CPP, no ARM64, an API below
  25, or APK instead of App Bundle.
- No custom keystore, an unreadable keystore path, or any of the four signing values missing.
- A privacy policy URL that is not public HTTPS, or a contact still set to a placeholder.

It warns, but still builds, when the catalog has no characters and when the app may use plain HTTP
for the helper.

### After the build

- Confirm the bundle exists and is signed: `jarsigner -verify -verbose -certs <file>.aab`.
- Confirm the version with `bundletool dump manifest --bundle <file>.aab`.
- Run `git diff ProjectSettings` and check that no keystore password or alias was left behind.
  The script clears them in a `finally` block and saves, but a crash between set and clear could
  still leave them on disk.
- Install the same code as an APK on the test phone (a separate build is fine) and work through
  `docs/DEVICE_TEST_MATRIX.md`. An AAB cannot be installed directly.

## 4. Privacy policy

`docs/PRIVACY_POLICY.md` is the working copy. Before submitting:

1. Replace `[DEVELOPER NAME]`, `[DEVELOPER CONTACT EMAIL]` and `[PUBLIC POLICY URL]`.
2. Set the effective date.
3. Host it at a public HTTPS address and use that exact URL in Play Console and in
   `SHAKALAKA_PRIVACY_POLICY_URL`.
4. Keep it truthful if the helper is moved or the data flow changes. The policy currently says:
   drawings are sent to the helper and Gemini only on **Use it**, the helper keeps them in memory
   only, camera frames stay on the phone, creations stay on the phone, and there are no accounts,
   ads or analytics.

`Shaka Laka > Release > Export Privacy Policy and Store Listing` regenerates the policy and the
listing from the release module. It overwrites `docs/PRIVACY_POLICY.md` with the generated text, so
re-apply the developer name, contact and URL after exporting.

## 5. Store listing and Play Console

The copy and declarations are in `docs/STORE_LISTING.md`. The remaining console work:

1. Create the app with the package name `com.shakalaka.bhoombhoom`. The package name is permanent.
2. Enrol in Play App Signing; the uploaded `.aab` is signed with the upload key, not the final app
   signing key.
3. Fill in the store listing: name, short and full descriptions, category, contact details,
   privacy policy URL.
4. Add the icon, feature graphic and at least two phone screenshots. **None exist yet.**
5. Complete Data safety from the actual behaviour: drawings are transmitted for the core
   recognition feature, not sold, not used for advertising; users can delete drawings in the app.
6. Complete the content rating questionnaire and the Families policy declarations; the app targets
   children, has no ads, no accounts and no user-to-user sharing.
7. Declare the camera and internet permissions and explain the camera is used only for AR
   placement.
8. Upload the bundle to a testing track first. New personal developer accounts may have to run a
   closed test with a minimum number of testers for a minimum period before production; check the
   current Play requirement rather than assuming.

## 6. What still needs a real device

Everything in `docs/DEVICE_TEST_MATRIX.md`, plus:

- The first signed build has never been produced. Expect to fix Unity or Gradle errors on the first
  run; the API names were checked against the Unity 6.3 scripting reference, not compiled.
- The `.aab` has never been uploaded, so Play's pre-launch report, manifest checks and Data safety
  review are unseen.
- The screenshots and feature graphic can only be made after the app runs on a phone.
- Real frame time, memory use, AR tracking and the permission dialog are unmeasured.
- Cleartext HTTP: the default helper address is `http://10.0.2.2:8080`. A release should point at
  an HTTPS helper. Test whether the chosen hosting provides TLS; Play and the policy both assume it.

## 7. Known release blockers

- **No characters.** The catalog is empty. Recognition always answers 422 and no creature can
  appear. A licensed `.glb` plus a catalog row is required.
- **No Gemini key or hosted helper.** Recognition needs a running backend with `GEMINI_API_KEY`
  and a network address a phone can reach.
- **No developer identity.** The policy and listing need a real name, contact and hosted URL.
- **No store graphics.** Icon, feature graphic and screenshots are missing.
- **No compiled code, tests or build.** Nine phases of C# remain uncompiled in this environment.

Do not publish until the device matrix passes and the data-safety answers match what the app
actually does.
