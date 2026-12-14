# Testing

What is tested, how to run it, and — just as important — what has **not** been verified.

The results of the most recent runs are recorded in `docs/PROGRESS.md`. This document describes the
suites; it does not restate results.

## 1. Layers of verification

| Layer | Tool | Needs Unity? | What it proves | What it does not prove |
| --- | --- | --- | --- | --- |
| Simulation tests | `dotnet test Tools/SimTests/SimTests.sln` | no | game rules, content scope, balance guarantees, saving, determinism | anything about rendering, input or UI |
| Content validation | `czf-balance validate` | no | the content database is consistent | |
| Unity compile check | `Tools/UnityCompileCheck/check.sh` | reference assemblies only | `Scripts/Game`, `GameUrp`, `Editor` and the Unity tests compile against the real Unity API (Editor and player defines) | that the code *runs*; URP calls are checked against hand-copied declarations |
| Shader static check | `python3 Tools/ShaderCheck/check.py` | no | every shader pass parses and type-checks (glslang HLSL front-end) | that Unity's shader compiler accepts it on every platform |
| Wiring checks | `Tools/check_sound_ids.py`, `Tools/check_uss_classes.py`, `Tools/check_ui_glyphs.py` | no | sound identifiers, style classes and font glyphs used by the Unity layer exist | that they sound or look right |
| Asset references | `python3 Tools/check_guids.py` | no | no duplicate GUIDs; every script and object a scene refers to exists; the build list matches the scene files | that Unity imports the hand-written scenes and settings; package GUIDs (render pipeline) |
| Preview harness | `node Tools/Preview/*.js` | no | what the shader maths and procedural models look like | what the game looks like in Unity (bloom, colour space, draw order) |
| Edit Mode tests | Unity Test Runner | **yes** | assets import, scenes are wired, models convert, sounds exist | |
| Play Mode tests | Unity Test Runner | **yes** | the game boots, every screen builds, every mode and world runs | feel, fairness, performance |
| Manual checks | Beam Laboratory, Combat Stress Test, play | **yes** | look, performance, fun | |

**As of this writing nothing in the "needs Unity: yes" rows has ever been run.**

## 2. Simulation tests (engine-free)

```bash
dotnet test Tools/SimTests/SimTests.sln -c Release
```

The project compiles `Assets/_CapybaraZenForce/Scripts/Sim` and the test sources in
`Assets/_CapybaraZenForce/Tests/EditMode/Sim` (the same files Unity's Edit Mode runner uses).

| Suite | Covers |
| --- | --- |
| `ScopeTests` | the fixed scope: 12 playable aircraft; 12 worlds and 24 bosses, two per world; 12 primary and 8 secondary families and 8 premium beams; at least 120 upgrades in the required groups; four modes each running its own rules; complete, plain British English text |
| `ContentTests` | database consistency, the 300-point attribute table and that attributes change play, stable identifiers, complete missions, hostile bullets never using the player palette |
| `WeaponTests` | every primary deals damage at range, base power band, every secondary works, every aircraft fires its own weapons, beam life cycle, Zen Mode, every special ability |
| `UpgradeTests` | every upgrade changes the simulation and has text, offers are distinct and eligible, evolutions and synergies obey their rules, levelling pauses for a choice |
| `MissionTests` | every world can be completed on Easy and Medium by the autopilot and terminates on Hard and Impossible (the balance runner's `world all` additionally showed every world cleared on Hard and none on Impossible); difficulty table; co-op play and revive; Survival escalation and banking; Boss Rush order; the stress scene holds thousands of bullets without dropping any; the step loop does not allocate in steady state |
| `BossTests` | every boss can be defeated on every difficulty by a strong build, fight lengths on Medium, invulnerability during intros and transitions, telegraphs |
| `MechanicsTests` | world mechanics: chill shots, portals, bumpers, ice barriers, zone clearing |
| `ProgressionTests` | save round trip, corruption detection, backup recovery, migration, newer-version saves kept aside, hand-edited saves, atomic file writes; hangar rules and prices; rewards; achievements; Boss Rush sets; no grind wall in the economy |
| `DeterminismTests` | same seed → identical run, different seeds diverge, recorded inputs replay exactly, the random generator is stable |
| `ProceduralModelTests` | every aircraft, pilot, enemy, boss (each phase, with modules), pickup, orbiter and prop builds within its triangle budget and matches its hit radius; the twelve aircraft, thirteen pilots and twenty-four bosses are all different; unknown identifiers still build something sensible; builders are deterministic |
| `AudioSynthTests` | every required sound exists once; sounds are finite, normalised, free of DC and distinct; loops are seamless; every music track renders without clipping or silence, loops cleanly, gains energy with intensity and loses treble in Zen; cross-fades are continuous; `MusicEngine.Read` does not allocate and is faster than real time; DSP building blocks behave |

### Balance runner

```bash
dotnet run --project Tools/SimTests/Balance -c Release -- validate
```

```bash
dotnet run --project Tools/SimTests/Balance -c Release -- world all
```

```bash
dotnet run --project Tools/SimTests/Balance -c Release -- dps
```

```bash
dotnet run --project Tools/SimTests/Balance -c Release -- stress bullets=3000 enemies=120 seconds=20
```

`world` plays missions with the autopilot; `dps` measures weapons (see `docs/WEAPON_BALANCE.md`;
`dps each=<weaponId>` measures one upgrade at a time);
`stress` times the **simulation only** on the machine it runs on — useful for spotting regressions,
meaningless as a statement about frame rate on a phone or console; `catalogue` prints the content
database as JSON; `probe` and `trace` help when investigating one upgrade or one mission.

## 3. Unity compile check

```bash
UNITY_REF=/path/to/Unity/Editor/Data UNITY_PKG=/path/to/extracted/packages Tools/UnityCompileCheck/check.sh
```

`UNITY_REF` is the `Editor/Data` folder of Unity 6000.3.28f1; `UNITY_PKG/inputsystem/package` holds
the extracted Input System package (the script header explains how to extract it). Six projects are
built: `Game` (Editor defines), `GamePlayer` (player defines), `GameUrp`, `Editor`,
`TestsEditMode`, `TestsPlayMode`. The reference assemblies are not redistributed here.

## 4. Sound identifiers

```bash
python3 Tools/check_sound_ids.py
```

Checks from source text that every sound and music identifier the Unity layer asks for exists in
the synthesiser, and that every world's music resolves to a track of its own.

```bash
python3 Tools/check_uss_classes.py
```

Checks that every style class the interface code uses is defined in a style sheet (UI Toolkit
ignores unknown classes silently). `--unused` also lists classes nothing refers to.

```bash
python3 Tools/check_ui_glyphs.py        # needs: pip install fonttools
```

Checks that every non-ASCII character in the interface's string literals has a glyph in both weights
of the bundled font, so that no label shows a missing-glyph box.

```bash
python3 Tools/check_guids.py            # --external lists the package GUIDs it cannot verify
```

The scenes, settings and `.meta` files were written without an Editor, so nothing has resolved their
cross-references. This checks from text that no two `.meta` files share a GUID, that every script a
scene uses is a script in the repository (or one of three known render-pipeline components), that
local object references inside each scene point at objects the scene defines, and that the build
list names existing scenes with their own GUIDs. It cannot check the GUIDs that belong to Unity
packages, and it does not show that Unity will import the files.

## 4b. Shader check and previews

```bash
python3 Tools/ShaderCheck/check.py
```

```bash
cd Tools/Preview && node beams.js && node shapes.js && node backdrops.js
```

```bash
dotnet run -c Release --project Tools/Bake/Bake.csproj -- models Tools/Preview/out/models
```

```bash
cd Tools/Preview && npm install && node render_models.js --data out/models --out ../../docs/preview/models
```

```bash
Tools/Bake/AudioBake/render_previews.sh
```

The preview scripts need Node with Playwright and Chromium; they write sheets to `docs/preview/`.
The audio script renders every sound to WAV (in a git-ignored `out` folder), prints measurements and
draws spectrograms; `docs/preview/audio/REPORT.md` is its report.
`backdrops.js` reads world palettes from `Tools/Preview/out/catalogue.json`, produced by:

```bash
mkdir -p Tools/Preview/out && dotnet run --project Tools/SimTests/Balance -c Release -- catalogue > Tools/Preview/out/catalogue.json
```

## 5. Unity tests (require a licensed Editor)

*Window > General > Test Runner*, or:

```bash
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile -
```

```bash
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml -logFile -
```

**Edit Mode** runs all the simulation suites above inside Unity, plus:

| Suite | Covers |
| --- | --- |
| `ProjectSetupTests` | every scene in the build list exists and carries a `SceneEntry` |
| `UnityLayerTests` | every aircraft, pilot, enemy and boss model converts to a Unity mesh; every world has its own backdrop, scenery and music; every sound the game asks for exists; shaders, theme, style sheet and fonts load; each world has its direct-play scene; controls cover every action for both players; quality profiles are ordered; tutorial hints are remembered in the profile and can be brought back |

**Play Mode** (`SmokeTests`): the application boots and persists; every registered screen builds;
a Campaign mission, a Co-op mission, a Survival run and a Boss Rush run each play (the simulation
advances, upgrades can be chosen, pause freezes it); every world starts and renders; the Beam
Laboratory shows every beam; the stress test reaches its load without dropping projectiles.

These tests check *connection*: that content reaches the screen through the real game code. They do
not assert frame rates.

## 6. Manual verification in Unity

### Beam Laboratory

`Scenes/Laboratories/BeamLab.unity`. For each of the eight beams: check the charge, release,
expansion, sustain and dissipation stages; level 1 against maximum level; each quality level; bloom
on and off; a bright background. Compare with `docs/preview/beams/`. Controls are listed in
`docs/VFX_GUIDE.md`.

### Combat Stress Test

`Scenes/Laboratories/CombatStressTest.unity`. Default load: 3,000 hostile projectiles, 100 enemies,
10,000 decorative particles, autopilot on. The panel shows average FPS, average / 99th percentile /
worst frame time, simulation time per step, render submission time, managed bytes allocated per
frame, generation-0 collections, object counts, draw calls for models and dropped quads. *Log
report* writes the figures to the console.

Record for each device: the device, the build type (development or release), the quality level and
the report. **No performance figures exist yet; do not quote any until this has been done.**

### Play checklist

- Each world on each difficulty; both bosses.
- Survival, Boss Rush, two-player Co-op (two gamepads; gamepad + keyboard).
- Touch controls on a phone in portrait and landscape; left-handed layout.
- Controller disconnect and reconnect during a mission.
- Quit during a mission and relaunch; corrupt the save file by hand and relaunch.
- Every accessibility option.
- Every screen with keyboard only, gamepad only and touch only.

## 7. Adding tests

- Rules and content → `Tests/EditMode/Sim` (must stay engine-free; runs under `dotnet test`).
- Asset and wiring checks → `Tests/EditMode/Unity`.
- Boot and flow checks → `Tests/PlayMode`.
- A feature is not *Tested* until an automated test that exercises it has actually passed; say which
  suite in the manifest.
