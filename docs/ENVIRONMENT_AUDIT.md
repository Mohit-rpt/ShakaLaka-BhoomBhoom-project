# Environment audit

Date: 2026-12-04. The audit was run in the cloud workspace where this project was authored.

## Result: the product cannot be built or tested in this workspace

| Requirement | Found | Consequence |
| --- | --- | --- |
| Unity Editor 6.3 | **Not installed**, not installable here | Nothing can be compiled, imported, opened or built |
| Disk space | 8.0 GB free on `/workspace` | A Unity 6.3 editor with Android modules needs ~10 GB+ |
| RAM / CPU | 4.0 GiB, 2 vCPU | Too small for a comfortable Unity editor session |
| JDK 17 | Not installed | Android Gradle builds impossible |
| Android SDK / NDK | Not installed, no `ANDROID_HOME` | No APK/AAB output, no adb |
| `adb` / USB | Missing; no `/dev/bus/usb` | No device, no ARCore session |
| Unity license | None | Editor activation impossible |
| Git / Node / npm | `git 2.43.0`, `node v24.22.1`, `npm 11.19.1` | Documentation, config and the verify script work |
| Network | Reachable (`unity.com`, npm registry) | Package versions could be checked |

## What that means

- **Phase 0 (this repository) is complete as configuration and code, but unverified by compilation.** The `.cs` files have never been compiled and the project has never been opened in Unity. Any C# error will only surface on the developer machine.
- **Phases 1 and onwards must be executed on a machine with Unity installed.** The Unity Editor, the Android build and ARCore device testing are all hardware-bound.
- Package versions were chosen from the Unity package registry and the Unity 6.3 documentation, not from a resolved `packages-lock.json`. Expect to resolve possible minor version drift the first time Unity opens the project.

## Verified package versions

Checked against `https://packages.unity.com/<package>` on 2026-12-04:

| Package | Version | Note |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | 17.3.0 | bundled with the editor; registry "latest" tag is stale |
| `com.unity.xr.arfoundation` | 6.3.5 | |
| `com.unity.xr.arcore` | 6.3.5 | |
| `com.unity.xr.management` | 4.6.1 | |
| `com.unity.cloud.gltfast` | 6.21.0 | |
| `com.unity.ugui` | 2.0.0 | |
| `com.unity.test-framework` | 1.4.6 | |

Android toolchain versions expected by Unity 6000.3: JDK 17, NDK r27c (`27.2.12479018`), minimum API 25, target API 35/36, build-tools 36.0.0, platform-tools 37.0.1, cmdline-tools 21.0. Unity Hub installs these as an editor module; do not install them separately unless you have a reason to.

`com.unity.2d.sprite` was **not** used: its registry lookup returned 404, so nothing depends on it.

## Deliberate omissions

- `ProjectSettings.asset` and the other generated `ProjectSettings/*.asset` files are **not** hand-written. They are version-specific YAML; a mistake there can corrupt the project. Unity generates them on first open and `Assets/Editor/ProjectBootstrap.cs` applies the Android settings afterwards.
- No `.meta` files are hand-written. Unity generates them on first open; **commit them** immediately after.
- No Input System package: its version could not be verified for this editor, so the first phases use UGUI plus legacy touch input.
