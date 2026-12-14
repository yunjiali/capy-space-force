# Technical architecture

How CAPYBARA Space Force is put together, and why. Read `AGENTS.md` first for the rules; this
document explains the structure those rules protect.

Verification of everything described here is tracked in `docs/PROGRESS.md` and
`docs/CONTENT_MANIFEST.json`. Nothing in this document is a claim that a feature has run inside the
Unity Editor unless it says so.

## 1. Two layers

    Assets/_CapybaraZenForce/Scripts/
      Sim/       CapybaraZenForce.Sim        engine-free, deterministic, C# 9 / .NET Standard 2.1
      Game/      CapybaraZenForce.Game       Unity runtime: draws the simulation, plays it, drives it
      GameUrp/   CapybaraZenForce.Game.Urp   the single file that touches URP volume types

**The simulation is the game.** Movement, weapons, bullets, enemies, bosses, upgrades, Zen, scoring,
rewards and saving all live in `Sim` and never reference `UnityEngine` (`noEngineReferences` in the
asmdef enforces it). The Unity layer reads simulation state every frame and draws it; it never
decides a gameplay outcome.

Why this split:

- the whole game can be played headlessly — thousands of missions by a bot in a test run — so balance
  and regressions are measured, not guessed;
- the same code compiles under plain `dotnet`, which is the only compiler available in environments
  without a Unity licence;
- determinism (same seed + same inputs → same run) makes replays, co-op fairness and bug
  reproduction straightforward.

### Fixed step

`Field.Dt` is 1/60 s. `MissionRunner` accumulates real time and calls `GameSim.Step(inputs)` a whole
number of times per frame (frame time capped by `PresentationConfig.maxFrameTime`). The playfield is
9 × 16 world units (`Field.HalfW` 4.5, `Field.HalfH` 8) in portrait and is letter-boxed into a lane
in landscape.

## 2. Simulation (`Scripts/Sim`)

| Folder | Contents |
| --- | --- |
| `Core` | `Vec2`, `MathX`, `Rng` (seeded, splittable), `MiniJson` (reader/writer with no dependencies) |
| `Content` | `Definitions` (all `*Def` types), `Content` (registry + validation), `ContentCore`, `ContentUpgrades`, `ContentMeta`, `ContentAuthoring` (builder helpers), `Worlds/WorldNN_*.cs` (one file per world: enemies, waves, two bosses, palette, objectives) |
| `Combat` | `GameSim` (the step loop), damage rules, `SpatialGrid`, `PickupField`, `ZoneSystem` (telegraphed area hazards), shared sim types and events |
| `Projectiles` | `EnemyBulletField` and `PlayerShotField`: struct-of-arrays pools with fixed capacity, no per-bullet objects |
| `Weapons` | `WeaponBase`, `ProjectilePrimaries` (5), `BeamPrimaries` (7 primaries + the Zen Nova Cannon), `Secondaries` (8) |
| `Aircraft` | `Player`, player stepping, `SpecialAbilities` (one per aircraft) |
| `Enemies`, `Bosses` | enemy behaviours, bullet `Patterns`, multi-phase `Boss` with modules |
| `Levels` | `Director` base class and `CampaignDirector`, `SurvivalDirector`, `BossRushDirector`, `PracticeDirector`, `StressDirector`, `SandboxDirector` |
| `Roguelite` | `Stats`, `UpgradeSystem` (offers, weighting, rerolls, synergies, evolutions) |
| `Zen` | Zen gauge, graze, Zen Mode and the Zen Nova Cannon trigger |
| `Multiplayer` | local two-player co-op rules (shared lives pool, revive, split rewards) |
| `Progression` | `Profile`, `Hangar` (purchases, loadouts), `Rewards`, `SaveSystem` |
| `Bots` | `AutoPilot` (plays missions for tests and the stress scene), `UpgradeProbe` |
| `Procedural` | `MeshBuilder`, `ModelLibrary`: every 3D model as code (see §5) |
| `AudioSynth` | `SfxLibrary`, `MusicEngine`: every sound as code (see §6) |

### Data-driven content

Every weapon, upgrade, aircraft, pilot, enemy, boss, world, achievement and skin is a definition
object registered under a **stable string identifier** (`orange_fighter`, `solar_lance`,
`volcano_realm`, …). Save files, the manifest and the tests refer to those identifiers only.
`Content.Validate()` checks cross-references, counts and text; it runs in the test-suite and in the
Editor build.

The catalogue can be dumped as JSON at any time:

    dotnet run --project Tools/SimTests/Balance -c Release -- catalogue

### Events, not callbacks

The simulation appends plain structs to `GameSim.Events` (hit, kill, pickup, level-up, boss phase,
beam stage, …). The view consumes and clears the list each frame and turns events into particles,
sound, screen shake and HUD messages. The simulation never calls into the view.

### Beam life cycle

A beam weapon publishes a `BeamView` each step: stage (`Charge`, `Release`, `Expansion`, `Sustain`,
`Dissipate`), stage time, geometry and an *intensity envelope* (0–1). The renderer multiplies every
layer by the envelope, so timing is owned by the simulation and the Beam Laboratory can reproduce it
exactly.

### Saving

`SaveSystem` writes versioned JSON through an `ISaveStorage`. A file is one header line (format,
version, checksum, length) followed by the payload, so truncation and corruption are detected before
parsing. Saving first copies the previous good save to `profile.bak.json`, then writes the new one
to a temporary file and renames it into place. Loading falls back to the backup when the main file
is damaged and reports a `LoadStatus`, which the loading screen shows to the player. Older versions
are migrated by version number.

## 3. Unity runtime (`Scripts/Game`)

Scenes are deliberately thin: each holds a camera, a global volume and one `SceneEntry` naming the
mode. `GameApp` (a persistent singleton created on first scene load) builds everything else in code.

| Folder | Contents |
| --- | --- |
| `Core` | `GameApp` (services: profile, settings, input, audio, UI, platform), `SceneEntry`, `MissionRequest`, `MissionRunner` (owns one `GameSim` + `GameView`), `PresentationConfig` (quality tiers) |
| `Rendering` | `RenderKit` (materials, property ids), `QuadBatch` (dynamic quad mesh), `FieldRenderer` (bullets, shots, zones, lasers, pickups), `BeamRenderer`, `ActorRenderer` (3D toon models), `BackdropRenderer`, `MeshCache`, `CameraRig`, `PostFx` |
| `VFX` | `ParticleField`: pooled struct particles drawn through a `QuadBatch` |
| `Views` | `GameView` (sim → renderers), `GameView.Events` (sim events → effects and sound), `MenuStage` (hangar / menu showcase) |
| `UI` | UI Toolkit, built in code: `UiRoot`, `UiScreen`, `UiKit`, `UiIcon`, HUD and mission screens, `Menus/*` |
| `Input` | `InputHub`: Input System actions for keyboard + mouse, gamepads and touch, per-player devices, rebinding, controller loss events |
| `Audio` | `AudioManager`: renders and caches synthesised clips, pooled sources, music cross-fade |
| `Labs` | Beam Laboratory and Combat Stress Test controllers and their screens |
| `Platform` | `IPlatformServices` and the offline implementation (see §7) |

### Rendering approach

Projectiles, beams, particles and zone markers are **not GameObjects**. Each category is a
`QuadBatch`: one dynamic mesh refilled per frame from simulation arrays and drawn with a single
material. Shape, colour, glow and animation are computed in the fragment shader from per-vertex
data, so 3,000 bullets cost one draw call and no allocations.

3D models (aircraft, enemies, bosses, pickups, props) are procedural meshes drawn with
`Graphics.DrawMesh` and a toon shader; there are no per-enemy GameObjects either.

Render-queue layering, back to front:

    backdrop 1000 → zones 1990 → toon models 2000 → pickups 3000 → actor effects 3005 → player shots 3010
    → particles 3015 → beams 3030 → lasers and arcs 3035 → hostile bullets 3050 → overlay 3060

Hostile bullets are always drawn above player effects: readability beats spectacle.

### Shaders

`Resources/Shaders`: `CzfBeam`, `CzfShapes`, `CzfToon`, `CzfBackdrop`, with the maths in `.hlsl`
includes written in a restricted dialect that is valid HLSL and, after a mechanical translation,
GLSL ES 3.0. That lets the same source be type-checked by `glslang` and rendered in a headless
browser by the preview harness (`Tools/Preview`). The harness is a way to look at shader maths
without a GPU-backed Editor; it is not the game.

### Post-processing

`PostFx` is a small facade in the Game assembly. `UrpPostFx` (in the separate `GameUrp` assembly, the
only code that references URP volume types) installs itself at start-up and drives a runtime Bloom +
neutral tonemapping volume from `PresentationConfig`. If the URP assembly were absent the game would
still run, without bloom.

### UI

UI Toolkit with one `UIDocument`. Screens derive from `UiScreen` and are registered by name with
`UiRoot` (`Show`, `Push`, `Pop`, `Back`). Layout adapts through two classes, portrait (reference
1080 × 1920) and landscape (1920 × 1080). All navigation works by pointer, touch, keyboard and
gamepad. Icons are vector-drawn (`UiIcon`) because the bundled font has no symbol glyphs.

### Quality profiles

Three URP assets (Mobile, Balanced, PC) are bound to the Low / Medium / High quality levels;
`PresentationConfig` adds the game-side budget per tier (particle capacity, bloom, scenery density,
glow scale). Settings → Graphics switches both.

## 4. Modes

| Mode | Director | Entry |
| --- | --- | --- |
| Campaign | `CampaignDirector` | world map → mission briefing → difficulty |
| Survival | `SurvivalDirector` | main menu → Survival |
| Boss Rush | `BossRushDirector` with `RushSets` | main menu → Boss Rush |
| Co-op (two players, local) | any of the above with two `Player`s | main menu → Co-op |
| Practice / Sandbox / Stress | `PracticeDirector`, `SandboxDirector`, `StressDirector` | laboratories |

## 5. Procedural models

`Sim/Procedural/ModelLibrary` builds every model from primitives with per-vertex colour: aircraft
(with weapon mounts that change with the equipped weapons), pilots and cockpit busts, enemies, boss
bodies per phase and boss modules, pickups, orbiters and world props. Because the builders are
engine-free they are unit-tested (closed, non-degenerate, bounded triangle counts) and can be
previewed outside Unity. `MeshCache` converts them to `UnityEngine.Mesh` on demand;
`ProjectBuilder` can also bake them to `.asset` + prefab for inspection.

## 6. Procedural audio

`Sim/AudioSynth` synthesises every sound effect and music loop from oscillators, noise, envelopes and
filters. `AudioManager` renders clips at start-up (and lazily), so the repository contains no
third-party audio. `Tools/Bake` can write the same output to `.wav` for listening outside Unity.

## 7. Platform abstraction

`IPlatformServices` covers save storage, achievements, user display name, overlay state, vibration,
quit behaviour and life-cycle ticks. `OfflinePlatform` implements it with local files and no network
access. Store or console integrations (Steamworks, Google Play Games, Game Center, Nintendo
Switch) belong in **separate assemblies outside the public core** that call `Platform.Register(...)`
before the first scene; none is included, and no SDK, key or credential is in this repository.

Input devices, controller connection and application life-cycle are handled by `InputHub` and
`GameApp` through the same seams.

## 8. Editor automation

`Tools > CAPYBARA Space Force > Build Game Content` (batch: `-executeMethod
CapybaraZenForce.Editor.ProjectBuilder.BuildAll`) validates content, checks project settings,
creates/repairs UI assets, the presentation config, the input-actions export, materials, the six
core scenes and twelve world scenes, the build-settings scene list, and bakes procedural meshes and
prefabs. It is idempotent: existing authored assets are repaired or left alone, never duplicated.
`BuildAutomation` adds one entry point per platform. See `docs/BUILD_GUIDE.md`.

## 9. Tools outside Unity

| Tool | Purpose |
| --- | --- |
| `Tools/SimTests` | dotnet solution: compiles `Scripts/Sim` and runs the EditMode simulation tests; `Balance` is the headless balance runner |
| `Tools/UnityCompileCheck` | compiles `Scripts/Game`, `GameUrp`, `Editor` and the Unity tests against real Unity reference assemblies |
| `Tools/ShaderCheck` | parses and type-checks every shader pass with `glslang` |
| `Tools/Preview` | headless WebGL renders of beams, bullet shapes, backdrops and models for inspection |
| `Tools/Bake` | bakes audio to `.wav` and models to files for inspection |
| `Tools/gen_meta.py`, `Tools/gen_world_scenes.py` | deterministic `.meta` files and the per-world scenes when no Editor is available |

## 10. Performance design

- No per-frame managed allocations in the step loop or the renderers (pools, struct arrays, reused
  lists). The stress scene reports managed bytes per frame so this can be checked on device.
- Broad-phase collision through a uniform `SpatialGrid`.
- One draw call per effect category, with hard caps. Decorative particles beyond the quality tier's
  budget are skipped (and counted); gameplay projectiles are never dropped silently — the stress
  report counts any quad that did not fit its batch.

No frame-rate figure is claimed anywhere in this repository: none has been measured on real
hardware. See `docs/TESTING.md` for how to measure.
