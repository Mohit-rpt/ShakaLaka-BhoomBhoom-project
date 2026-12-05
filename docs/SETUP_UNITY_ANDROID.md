# Setup: Unity and Android

You need a Windows or macOS machine (Linux works too) with at least ~30 GB free, 8 GB RAM recommended, and a USB cable.

## 1. Install Unity

1. Install **Unity Hub**: <https://unity.com/download>
2. In Hub → Installs → Install Editor, choose **Unity 6.3 LTS**, version **6000.3.29f1** (the version pinned in `ProjectSettings/ProjectVersion.txt`).
3. In the module list, tick:
   - **Android Build Support**
   - **Android SDK & NDK Tools** (under Android Build Support)
   - **OpenJDK** (under Android Build Support)
   Installing these through Hub is the supported path; they land in `Editor/Data/PlaybackEngines/AndroidPlayer/`.
4. Do not install a separate JDK/SDK/NDK unless you have a specific reason. If you already have one, point Unity at it in Preferences → External Tools.

## 2. Open the project

1. Hub → Add → select the folder containing this repository (the one with `Assets/` and `Packages/`).
2. Open it. The first import takes several minutes and generates `ProjectSettings/*.asset`, `Library/` and `Packages/packages-lock.json`.
3. Check the Console. The project ships **no compiled guarantee** — if `Assets/Editor/ProjectBootstrap.cs` reports an error, that is the first thing to fix.
4. Run **Shaka Laka → Apply Android Player Settings**, then **Shaka Laka → Validate Environment** and resolve anything not marked `[ok]`.

## 3. Commit the generated files

After the first successful open:

```bash
git add ProjectSettings Assets Packages/packages-lock.json
git status   # confirm no Library/, Temp/, Logs/ or .env files are staged
git commit -m "Add Unity-generated project settings and meta files"
```

`.meta` files are required: without them, Unity re-assigns GUIDs and every scene/prefab reference breaks for the next person.

## 4. Prepare the phone

1. On the Android device: Settings → About phone → tap **Build number** seven times to unlock Developer options.
2. Developer options → enable **USB debugging**.
3. Plug in, accept the "Allow USB debugging" prompt.
4. Check with `adb devices` (Unity ships adb under the Android module). The device must appear as `device`, not `unauthorized`.

ARCore requirement: the phone must be on the [ARCore supported devices list](https://developers.google.com/ar/devices). Emulators do not run ARCore.

## 5. Build and install

1. File → Build Profiles (Unity 6) or Build Settings → **Android** → Switch Platform.
2. Add the app scene to the build list once Phase 1 creates it.
3. Player Settings are already applied by the bootstrap: IL2CPP, ARM64 + ARMv7, min API 25, Vulkan then GLES3, linear color space, portrait, internet permission.
4. Build And Run with the device connected. First build is slow (IL2CPP + Gradle).

If the build fails on SDK/NDK paths, re-run **Shaka Laka → Validate Environment** and check Preferences → External Tools.

## 6. Backend (from Phase 3)

The backend runs separately; the app talks to it over HTTP. On a physical device, `localhost` means the phone, so use your computer's LAN address (for example `http://192.168.1.20:8080`) or a tunnel. Android blocks plain HTTP by default — either use HTTPS or add a debug-only cleartext exception in Phase 3. Never ship a Gemini key inside the app.
