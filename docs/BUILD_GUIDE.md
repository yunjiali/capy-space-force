# Build guide

How to open, generate and build CAPYBARA Space Force.

> **Status.** No build of any platform has been produced: the implementation environment had no
> Unity Editor, no licence and no platform SDKs. The scripts below compile against Unity's reference
> assemblies but have **never been executed**. The first person to run them in a licensed Editor
> should expect to fix first-run problems and should record the outcome in `docs/PROGRESS.md`.

## 1. Requirements

| | |
| --- | --- |
| Unity | **6000.3.28f1** (Unity 6.3 LTS); see `ProjectSettings/ProjectVersion.txt` |
| Render pipeline | Universal Render Pipeline 17.3.0 |
| Packages | Input System 1.20.1, Test Framework 1.6.0, uGUI 2.0.0 (see `Packages/manifest.json`) |
| Colour space | Linear |
| Scripting | C# 9, .NET Standard 2.1 |

Install the build-support modules for the platforms you need through Unity Hub (Windows, Android
with SDK/NDK/OpenJDK, iOS).

## 2. First open

1. Open the repository root as a project in Unity Hub with the version above.
2. Let the import finish, then run **Tools > CAPYBARA Space Force > Build Game Content**.
3. Open `Scenes/Bootstrap/Boot.unity` and press Play.

The repository already contains scenes, settings and `.meta` files written without an Editor
(deterministic GUIDs from `Tools/gen_meta.py`). Unity will re-serialise some of them on first import;
commit those changes.

## 3. Generating content

Menu: **Tools > CAPYBARA Space Force > Build Game Content**

Batch:

```bash
Unity -batchmode -quit -projectPath . -executeMethod CapybaraZenForce.Editor.ProjectBuilder.BuildAll -logFile -
```

Steps, in order; each reports what it created, repaired or left alone:

1. **Validate content** — cross-references and the fixed scope (12 aircraft, 12 worlds, 24 bosses,
   120+ upgrades, weapon families, text).
2. **Project settings** — linear colour space, three quality levels with their URP assets, the
   default render pipeline, the four `CZF/*` shaders import without errors.
3. **UI assets** — `Resources/UI/CzfPanel.asset` (PanelSettings bound to the theme), fonts present.
4. **Presentation config** — `Resources/Config/PresentationConfig.asset`, created only if missing.
5. **Input actions** — exports `Data/Input/CzfControls.inputactions` from the code-defined maps.
6. **Materials** — `Art/Generated/Materials/Czf{Toon,Shapes,Beam,Backdrop}.mat`.
7. **Scenes** — the six core scenes: camera and `SceneEntry` created or repaired.
8. **World scenes** — `Scenes/Worlds/World_NN_Name.unity`, one per world, for direct play.
9. **Build settings** — scene list.
10. **Models** — bakes procedural meshes to `Art/Generated/Meshes` and inspection prefabs to
    `Prefabs/Generated`.

The build is idempotent. Generated meshes are updated in place (GUIDs are kept); prefabs,
materials and the presentation config are **never overwritten once they exist**, so hand-tuned
values survive. In batch mode any problem makes the Editor exit with code 1.

Other menu items: **Validate Content**, **Open Scene** (Boot, Beam Laboratory, Combat Stress Test).

Without an Editor, two helpers keep the repository consistent:

```bash
python3 Tools/gen_meta.py
```

```bash
python3 Tools/gen_world_scenes.py
```

## 4. Player builds

Menu: **Tools > CAPYBARA Space Force > Build > …**, or in batch mode:

```bash
Unity -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod CapybaraZenForce.Editor.BuildAutomation.BuildWindows -logFile -
```

```bash
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod CapybaraZenForce.Editor.BuildAutomation.BuildAndroid -logFile -
```

```bash
Unity -batchmode -quit -projectPath . -buildTarget iOS -executeMethod CapybaraZenForce.Editor.BuildAutomation.BuildIOS -logFile -
```

Optional arguments: `-czfOutput <directory>` (default `Builds/<Platform>`) and `-czfDevelopment`
(development build with script debugging). Each entry point checks that the build-support
module is installed, logs Unity's own `BuildReport` summary and, in batch mode, exits with code 1 on
failure. `Builds/` is ignored by git.

### Windows (Steam)

`BuildWindows` produces `Builds/Windows/CapybaraSpaceForce.exe` (x86-64). Steam integration is
**not included**: the game runs fully offline through `OfflinePlatform`. To ship on Steam, add
Steamworks in a separate assembly that implements `IPlatformServices` and calls
`Platform.Register(...)` before the first scene; keep the app id and any keys out of the repository.

### Android

`BuildAndroid` produces an APK. For store submission switch to an App Bundle and configure signing
in *Player Settings → Publishing Settings* **on the build machine**: keystores and passwords must
never be committed (`.gitignore` excludes `*.keystore`). Application id:
`com.capybaraspaceforce.game`. The game needs no permissions and no network access.

### iOS

Requires **macOS with Xcode**; Unity cannot produce an iOS binary on Windows or Linux.

1. On a Mac, run `BuildIOS`. It writes an Xcode project to `Builds/iOS/Xcode`.
2. Open `Unity-iPhone.xcodeproj` in Xcode.
3. In *Signing & Capabilities* choose your Apple Developer team and a provisioning profile
   (automatic signing is simplest). The bundle identifier is `com.capybaraspaceforce.game`; change
   it to one your team owns.
4. Select a device, then *Product → Archive* and distribute through Xcode / App Store Connect.

Signing certificates and provisioning profiles stay in the Mac's keychain and Apple's portal; none
belong in this repository. The game requests no tracking permission and collects no data.

### Nintendo Switch

Building for Nintendo Switch requires being an **approved Nintendo developer** and obtaining the
Unity Switch build support and SDK through Nintendo's official developer portal. None of that is in
this repository and nothing here attempts to work around it. `BuildSwitch` exists only so that an
approved developer has an entry point: without the official module installed it stops with a clear
message. Platform-specific code (user accounts, save-data mounting, controller applets) must live
in a private assembly that implements `IPlatformServices`, outside this public core.

### Linux

`BuildLinux` is a development convenience for CI smoke builds; Linux is not a target platform.

### Browser test build (WebGL) and Netlify

Not a release target: a browser build exists so that the game can be play-tested from a link. It
was added at the owner's request on 2026-12-14. The first build was made and published by the workflow below on
2026-12-14 (run 49305719332); it has not been played yet.

- `BuildWebGL` (menu: *Build > WebGL (browser test build)*) writes a folder with `index.html`.
  `BuildWebGLWithContent` is the batch entry point: it runs *Build Game Content* first, reports
  content problems as errors, and builds the player regardless.
- The build uses Gzip compression with the loader's decompression fallback, so it works on any
  static host without response-header configuration, and Unity's default page template.
- Browser differences handled in code: the save goes to the browser's storage for the page through
  PlayerPrefs (`PlayerPrefsSaveStorage`), so progress stays in that browser; music is rendered a
  little ahead on the main thread and queued as half-second clips (`AudioManager`), because a
  browser has no audio thread to pull from; the frame rate follows the browser; the page never
  jumps to full screen by itself; there is no Quit button.

**The workflow.** `.github/workflows/webgl-netlify.yml` builds with a licensed Unity Editor through
[GameCI](https://game.ci) (`game-ci/unity-builder@v5`) and publishes the result to the Netlify
project `capy-space-force` (https://capy-space-force.netlify.app, public). It runs on every push to
the working branch that touches `Assets`, `Packages`, `ProjectSettings` or the workflow itself, and
on demand. A second job publishes a digest of the Unity log as a check run named *Unity log digest*
on the commit.

It needs these secrets in the GitHub environment `UNITY_CONFIG` (the repository > Settings >
Environments; the build job names that environment), or as repository secrets if the `environment:`
line is removed (Settings > Secrets and variables >
Actions). Nobody but the owner can provide them, and they must never be committed:

| Secret | What it is |
| --- | --- |
| `UNITY_LICENSE` | The whole contents of `Unity_lic.ulf` for a Personal licence. Activate in Unity Hub (Preferences > Licenses > Add > Get a free personal license), then find the file at `C:\ProgramData\Unity\Unity_lic.ulf` (Windows), `/Library/Application Support/Unity/Unity_lic.ulf` (macOS) or `~/.local/share/unity3d/Unity/Unity_lic.ulf` (Linux). |
| `UNITY_SERIAL` | Instead of `UNITY_LICENSE`, for a Plus / Pro licence: the serial number. |
| `UNITY_EMAIL` | The e-mail address of the Unity account that owns the licence. |
| `UNITY_PASSWORD` | That account's password. |
| `NETLIFY_AUTH_TOKEN` | A Netlify personal access token (Netlify > User settings > Applications > Personal access tokens). |

The licence steps are GameCI's own (their *Activation* page). Until the secrets exist the workflow
stops at its first step and says which are missing. The Netlify project identifier in the workflow
is not a secret.

This workflow is also the first time a real Unity Editor imports the project, so expect it to fail
on import, shader or serialisation errors before it produces a playable page; read the digest, fix,
push again.

## 5. Platform abstraction

| Concern | Seam |
| --- | --- |
| Save storage | `IPlatformServices.CreateSaveStorage()` → `ISaveStorage` |
| Achievements | `UnlockAchievement(id)` |
| User profile | `UserDisplayName` |
| Overlay / suspend | `OverlayActive` (the mission pauses), `Tick`, `Shutdown` |
| Vibration | `Vibrate(strength, seconds)` |
| Input and controller connection | `InputHub` (Input System): keyboard and mouse, gamepads, touch; `ControllerLost` pauses the game |
| Application life-cycle | `GameApp` saves on pause/quit |

## 6. Verifying without Unity

See `docs/TESTING.md`. In short:

```bash
dotnet test Tools/SimTests/SimTests.sln
```

```bash
UNITY_REF=/path/to/Editor/Data UNITY_PKG=/path/to/packages Tools/UnityCompileCheck/check.sh
```

```bash
python3 Tools/ShaderCheck/check.py
```

## 7. Continuous integration

`Tools/CI/github-actions.example.yml` is a template (not installed under `.github/workflows`): it
runs the three checks above on every push, and shows where a licensed Unity job (GameCI) would run
the Edit Mode and Play Mode tests and the content build. A Unity licence must be provided as a
repository secret by the owner; never commit a `.ulf` file.

One workflow **is** installed, at the owner's request: `.github/workflows/webgl-netlify.yml`, the
browser test build described in section 4.

## 8. Release checklist (nothing here has been done yet)

- [ ] Open in Unity 6000.3.28f1; fix any import errors; run *Build Game Content*.
- [ ] Run Edit Mode and Play Mode tests in the Test Runner.
- [ ] Inspect every beam in the Beam Laboratory at each quality level.
- [ ] Run the Combat Stress Test on each target device; record the report in `docs/PROGRESS.md`.
- [ ] Play every world on every difficulty; play Survival, Boss Rush and Co-op.
- [ ] Listen to every music track and sound effect; mix.
- [ ] Build each platform; test on hardware; record results.
- [ ] Store assets, age ratings, privacy statement ("collects no data").
