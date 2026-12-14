# Progress log

The hand-over document. Read `AGENTS.md` first, then this, then `docs/KNOWN_ISSUES.md`.

Last updated: 2026-12-14 (first implementation session).

## 1. Environment (what could and could not be verified)

The implementation session ran in a Linux cloud container.

| Available | Not available |
| --- | --- |
| .NET SDK 8 (compiles and tests the engine-free simulation) | Unity Editor |
| Unity 6000.3.28f1 **reference assemblies** (compile check only; never executed) | a Unity licence |
| glslang (shader static check) | a GPU |
| Node, Playwright and headless Chromium with software WebGL (preview harness) | Android / iOS / console SDKs, Xcode, macOS |
| Python 3 | real devices; audio output; game controllers |

Consequences, stated once so that nothing below is misread:

- **No Unity scene has been opened, played or rendered.** No Unity test has been executed. No build
  has been made. No performance figure has been measured.
- "Compiled" for the Unity layer means *compiled against Unity's reference assemblies by `dotnet`*.
- "Inspected" for visuals means *looked at preview-harness renders*, which are not Unity output.
- Audio has been rendered to files and checked numerically; nobody has listened to it.
- No reference image was supplied, so the look could not be compared with the owner's intent.

## 2. Status by milestone

| Milestone | Status | Verified how |
| --- | --- | --- |
| M0 Toolchain, repository, specification of record | done | — |
| M1 Project foundation (Unity project skeleton, boot flow, one playable loop) | written | simulation Tested; Unity layer Compiled; **never run** |
| M2 Art direction and premium beam effects | written | shaders pass the static check; all eight beams inspected in the preview harness; **not seen in Unity** |
| M3 Core combat (weapons, enemies, bullets, zones, pickups, Zen, graze) | done in the simulation | Tested (`WeaponTests`, `MechanicsTests`, `MissionTests`) |
| M4 Aircraft and permanent progression | done in the simulation; hangar screens written | rules Tested (`ContentTests`, `ProgressionTests`); screens Compiled |
| M5 Roguelite content (154 upgrades, 12 evolutions, 12 synergies) | done in the simulation | Tested (`UpgradeTests`, `ScopeTests`) |
| M6 Campaign (12 worlds, 24 bosses) | done in the simulation | Tested (`MissionTests`, `BossTests`); the autopilot clears every world on Easy, Medium and Hard, and none on Impossible |
| M7 Survival, Co-op, Boss Rush | done in the simulation; screens written | rules Tested; screens Compiled |
| M8 Interface, accessibility, audio | written | Compiled; audio passes signal tests; **never displayed or heard** |
| M9 Optimisation and testing | partly | simulation step is allocation-free in steady state (Tested); stress scene written; **nothing measured on a device** |
| M10 Release preparation | not started beyond scripts and documents | build entry points Compiled; **no build attempted** |

The fixed scope is met in the content database (12 aircraft, 12 worlds, 24 bosses, 12 + 8 weapon
families, 8 premium beams, 154 upgrades, 4 modes); `ScopeTests` enforces it. See
`docs/CONTENT_MANIFEST.md`.

## 3. What exists

- **Simulation** (`Scripts/Sim`, about 32,500 lines of the project's 46,800 lines of C#): deterministic fixed-step game, content
  database, six directors (campaign, survival, boss rush, practice, stress, sandbox), autopilot,
  progression, save system, procedural model library, procedural audio synthesiser.
- **Unity runtime** (`Scripts/Game`, `Scripts/GameUrp`): application root and services, mission
  runner, batched renderers, toon model renderer, backdrops, particles, camera, post-processing
  backend, audio manager, Input System hub, UI Toolkit interface (HUD, mission flow, menus, hangar,
  settings, accessibility, codex), Beam Laboratory, Combat Stress Test, platform abstraction.
- **Shaders**: `CZF/Beam` (eight premium beams, seven layers), `CZF/Shapes`, `CZF/Toon`,
  `CZF/Backdrop` (twelve world styles).
- **Editor**: `ProjectBuilder` (Build Game Content), model baking, `BuildAutomation`.
- **Scenes**: Boot, MainMenu, Hangar, Gameplay, BeamLab, CombatStressTest and twelve world scenes.
- **Tests**: engine-free suites (run by `dotnet test` and by Unity Edit Mode), Unity Edit Mode
  wiring tests, Play Mode smoke tests.
- **Tools**: simulation tests and balance runner, Unity compile check, shader check, preview
  harness, bake tools, meta / scene / manifest generators, CI template.
- **Documents**: everything listed in `README.md`.

## 4. Verification record

Each line is a check that was actually run in the implementation session, with its real result.

<!-- VERIFICATION:BEGIN -->
| Check | Command | Result (2026-12-14) |
| --- | --- | --- |
| Engine-free test-suite | `dotnet test Tools/SimTests/SimTests.sln -c Release` | **143 passed, 0 failed, 0 skipped** (.NET 8, 1 min 19 s) |
| Unity-layer compile check | `Tools/UnityCompileCheck/check.sh` against the Unity 6000.3.28f1 reference assemblies | **OK** for all six projects (Game, GamePlayer, GameUrp, Editor, TestsEditMode, TestsPlayMode); 0 compiler warning lines; no missing `.meta` files |
| Shader static check | `python3 Tools/ShaderCheck/check.py` | 10 stages checked, 0 failed (glslang; this is not Unity's shader compiler) |
| Sound identifiers | `python3 Tools/check_sound_ids.py` | 115 references checked against 124 sounds and 19 music tracks; 0 problems |
| Style classes | `python3 Tools/check_uss_classes.py` | 81 class names used, 84 defined, 0 undefined |
| Interface glyphs | `python3 Tools/check_ui_glyphs.py` | 0 characters in interface strings missing from the font (217 code points covered) |
| World scenes | `python3 Tools/gen_world_scenes.py --check` | 0 of 12 out of date |
| Asset references | `python3 Tools/check_guids.py` | 261 meta files, 18 scenes (6 in the build list), 72 script and 1,620 local references in scenes; 0 problems; 118 package GUIDs cannot be verified without the packages |
| Content validation | `czf-balance validate` | "Content valid." — aircraft 12, pilots 13, weapons 20, upgrades 154, enemies 204, bosses 24, worlds 12, achievements 44, skins 24 |
| Manifest | `python3 Tools/gen_manifest.py` then `--check` | regenerated; in step; every scope requirement met; nothing marked production ready |
| Campaign autopilot | `czf-balance world all` (Orange Fighter, skill 0.80, seeds 1–3, 144 runs) | Easy 36/36, Medium 36/36 and Hard 36/36 cleared; **Impossible 0/36** (see `docs/KNOWN_ISSUES.md`, section B) |
| Weapon damage | `czf-balance dps` and `dps each=<weapon>` | tables in `docs/WEAPON_BALANCE.md` are the measured output |
| Bake tools | `dotnet build Tools/Bake/Bake.csproj`, `Tools/Bake/AudioBake/AudioBake.csproj` | both build with 0 errors |
| Beam, shape and backdrop previews | `Tools/Preview` (headless Chromium, software WebGL) | sheets in `docs/preview` rendered and looked at: all eight beams through their five stages, the twelve backdrop styles, the shape atlas. **Preview harness only — not Unity output** |
| Model previews | `Tools/Bake` + `Tools/Preview/render_models.js` | 483 procedural models baked; 16 contact sheets rendered; the aircraft, boss and enemy sheets were looked at. Preview harness only |
| Audio renders | `Tools/Bake/AudioBake` | every sound and track rendered to a file and measured (`docs/preview/audio/REPORT.md`); spectrogram sheets looked at. **Nobody has listened to any of it** |

The autopilot is a scripted player, not a person: its results show that every world can be finished
and that nothing dead-locks, not that the difficulty feels right.
<!-- VERIFICATION:END -->

Not run, because the environment could not: anything in a Unity Editor (import, shader
compilation, Edit Mode and Play Mode test runners, Build Game Content, the laboratories, any
player build), anything on a device, any listening test.

## 5. Failures and corrections during the session

- A crash when hostile zones were cleared while the zone list was being stepped was found by the
  mission tests and fixed (`MechanicsTests.ClearingHostileZones_WhileZonesAreStepping_IsSafe`).
- Zone visuals were reworked to match the simulation's hit shapes exactly.
- Three space backdrops (Asteroid Frontier, Gravity Galaxy, Dream Wonderland) looked alike in the
  first preview sheet; they were redesigned and re-inspected.
- The Tidal Bubble evolution measurably reduced crowd damage; it was strengthened and re-measured
  (`docs/WEAPON_BALANCE.md`, finding 1).
- The menu screens' review found three gaps in older code, all fixed: boss best times were never
  recorded (now stored by `Rewards.Apply` and covered by `ProgressionTests`), an arrow character
  outside the font's coverage was used in the upgrade screen (replaced; `Tools/check_ui_glyphs.py`
  now guards against it), and the saved full-screen setting was not applied at start-up.
- Two settings were saved and shown but read by nothing (*Finger offset*, *Tutorial hints*). Both
  are now wired: `InputHub` slides the aircraft out from under a finger that lands on it, and
  `MissionHints` shows seven one-off tips. Also fixed: mission, results and laboratory screens now
  rebuild when the display turns; assistance options changed from the pause menu are applied by
  `MissionRunner`; deleting progress keeps each player's assistance options. All compiled, none
  seen running.
- The GitHub connector failed to connect in this environment; plain `git` was used instead. No pull
  request was opened (none was asked for).

## 6. Decisions worth knowing

1. **Engine-free simulation.** Chosen so that the game could be built and tested without Unity, and
   kept because it gives determinism and headless balance testing.
2. **No GameObjects for bullets, beams, particles or enemies.** Batched quads and `Graphics.DrawMesh`.
3. **Everything procedural** (models, backdrops, effects, audio): no third-party art or audio to
   license, at the cost of prototype-level polish.
4. **Interface built in code** with UI Toolkit: no UXML assets that would need an Editor to author.
5. **Scenes are thin** (camera + volume + one `SceneEntry`), so hand-written scene files carry little
   risk.
6. **URP types isolated** in `CapybaraZenForce.Game.Urp`, the one assembly that could not be
   compile-checked against real package assemblies.
7. **Diminishing returns on primary cards** (`GameSim.PrimaryEfficiency`) to keep full builds near
   four to five times base output.
8. **Difficulty changes patterns, not sponges**: enemy health varies only from × 0.85 to × 1.2.
9. **CI**: the general template under `Tools/CI` is still not installed. One workflow was installed
   at the owner's request on 2026-12-14: `.github/workflows/webgl-netlify.yml`, which builds a
   browser test build with a licensed Editor (GameCI) and publishes it to Netlify.
10. **No store or console SDK** in the repository; platform services go through `IPlatformServices`.
11. **Content is a C# database, not ScriptableObject assets.** Assets cannot be authored without an
    Editor, and the simulation must stay engine-free. The only ScriptableObject is
    `PresentationConfig` (quality budgets). If designers later want Inspector editing, export the
    database to assets from `ProjectBuilder`; keep the identifiers.
12. **Sub-agents were used** for the worlds, the model library, the audio library and the menu
    screens; their work was merged only after the shared test-suite and compile check passed.

## 7. Remaining work, in order

1. **Open the project in Unity 6000.3.28f1.** Fix import, shader and serialisation errors. Run
   *Build Game Content*. Record the outcome here.
2. Run the Edit Mode and Play Mode tests in Unity; fix what fails.
3. Play the boot → menu → mission → results loop; fix interface layout and input problems.
4. Inspect every beam in the Beam Laboratory at each quality level; compare with `docs/preview`.
5. Listen to all audio; adjust the mix.
6. Run the Combat Stress Test on target devices; record real numbers; optimise if needed.
7. Balance pass with human play-testers (see the findings in `docs/WEAPON_BALANCE.md` and section B
   of `docs/KNOWN_ISSUES.md`), especially Impossible difficulty and late-world boss health.
8. Art pass on models and backdrops; obtain the owner's reference image and sign-off.
9. Platform builds: Windows, Android, iOS (on a Mac); store integrations in separate assemblies;
   Nintendo Switch only with official developer access.
10. Choose a licence; trademark check; store assets; privacy statement.

## 7a. Browser test build (added 2026-12-14, at the owner's request)

The owner asked for a Netlify deployment to test the game. Nothing playable existed, so the chosen
route is a real Unity WebGL build made in GitHub Actions and published to the Netlify project
`capy-space-force` (https://capy-space-force.netlify.app). Done so far:

- Netlify project created (empty until the first successful build).
- `BuildAutomation.BuildWebGL` / `BuildWebGLWithContent`, and the browser differences in the
  runtime (save storage, queued music, frame pacing, full screen). Compiled against the reference
  assemblies; never built.
- `.github/workflows/webgl-netlify.yml` and the instructions in `docs/BUILD_GUIDE.md`, section 4.

What has really happened in GitHub Actions so far (2026-12-14):

- Run 49258540827 (commit `ffc4471`) **failed, as designed**, at the first step, *Check the required
  secrets*: `Missing repository secret(s): UNITY_LICENSE UNITY_EMAIL UNITY_PASSWORD
  NETLIFY_AUTH_TOKEN`. Unity was never started; nothing was built or published.
- That run also showed the digest job posting an empty digest (the GitHub command-line tool would not
  print a log with colour codes in it). Fixed in `b38d221` by fetching the log with `curl`; run
  49259094746 on that commit stopped at the same first step and its digest carried the log text.
- The Editor image the builder will ask for, `unityci/editor:ubuntu-6000.3.28f1-webgl-3`, exists on
  Docker Hub (registry answered 200 for its manifest). Whether the project imports in it is unknown.
- Job logs can also be read straight from the API
  (`gh api repos/<owner>/<repo>/actions/jobs/<job id>/logs`), so the digest is a convenience, not
  the only way in.

- The owner stored the four secrets in a GitHub environment, `UNITY_CONFIG`; the build job names it
  (`e4bd0d8`).
- **Run 49305719332 (commit `e4bd0d8`) succeeded.** This was the first time a real Unity Editor
  (6000.3.28f1) imported the project. From its log: *Build Game Content: 436 asset(s) created,
  0 updated, 0 problem(s)*; no C# compiler errors; *WebGL build Succeeded: 0 error(s), 8 warning(s),
  16.7 MB, 688 s*; Netlify reported *Deploy is live* at https://capy-space-force.netlify.app.
  The 8 warnings are shader warnings in `CZF/Beam` and `CZF/Shapes` (see KNOWN_ISSUES D.5).
- **Not verified:** nobody has opened the page. Whether the game starts, renders, sounds or saves
  in a browser is unknown; Netlify cannot be reached from the agent's container. No Unity test has
  been run; the workflow only builds.

## 8. Next step for whoever continues

Step 1 above. Nothing else is worth doing before the project has been opened in Unity once, because
that is where the unknowns are. Then update the states in `Tools/gen_manifest.py` (never by editing
the generated manifest), re-run it, and replace the verification record in section 4.
