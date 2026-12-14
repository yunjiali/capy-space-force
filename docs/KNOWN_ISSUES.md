# Known issues and unverified areas

An honest list. Anything here that is fixed should be removed, with a note in `docs/PROGRESS.md`
saying how the fix was verified.

## A. Never verified in Unity (highest priority)

The project was written in an environment with **no Unity Editor, no Unity licence and no GPU**.
Until someone opens it in Unity 6000.3.28f1, all of the following are unknown:

1. **The project has never been opened.** Scenes, `ProjectSettings`, URP pipeline / renderer /
   volume assets and every `.meta` file were written as text. Import errors, missing references or
   re-serialisation differences are possible.
2. **Shaders have never been compiled by Unity.** They pass a glslang static check and render in a
   WebGL preview, but Unity's compiler, URP includes, SRP batcher compatibility and mobile GLES /
   Metal / Vulkan variants are untested.
3. **Nothing has been rendered by Unity.** Draw order between the render queues, `Graphics.DrawMesh`
   with property blocks, bloom strength, colour space and the tilted orthographic camera are all
   unseen. No asset is "Visually verified" in Unity.
4. **The interface has never been displayed.** UI Toolkit screens are built in code; layout at real
   resolutions, runtime loading of the PanelSettings / theme / font, focus navigation by gamepad and
   touch hit areas are unverified.
5. **Input has never been exercised**: Input System actions, per-player device assignment, touch
   controls, rebinding, controller loss and reconnection.
6. **Audio has never been heard.** Sound effects and music are synthesised and pass signal tests
   (finite, bounded, deterministic); nobody has listened to them, and the mix is a guess.
7. **Editor automation has never run**: `ProjectBuilder.BuildAll`, model baking, `BuildAutomation`.
8. **Unity tests have never run**: Edit Mode `UnityLayerTests` / `ProjectSetupTests` and Play Mode
   `SmokeTests` compile but have not been executed.
9. **No build exists** for Windows, Android, iOS or Nintendo Switch.
10. **No performance has been measured** on any device. The stress scene and its metrics exist;
    no numbers do.
11. `UrpPostFx` is compiled against hand-copied URP declarations (`UrpStubs`), not the real URP
    assemblies; a signature mismatch would only show up in the Editor.

## B. Gameplay and balance

1. **Impossible difficulty has never been cleared by the autopilot.** Tests only require those
   missions to terminate. Whether Impossible is fair for a human expert is unknown.
2. **Missions run about five minutes** with the autopilot; the target length should be confirmed by
   play-testing.
3. **Boss health is uneven**: `titan_crocodile`, `candy_colossus` and `jellyfish_queen` sit below
   the intended baseline, and the bosses of worlds 6–9 have health at or below world 1's, so late
   fights may feel short.
4. `bubble_guardian`'s low damage makes boss fights slow against the fight-length limits.
5. **Weapon balance findings** (measured; see `docs/WEAPON_BALANCE.md`): utility cards lower
   single-target damage by about 5 % each because of the diminishing-returns rule (owner's decision
   whether that is acceptable); Frost Ray scales weakly; Coconut Mortar and Arc Lightning dominate
   crowds when maxed; Companion Drones do no damage to a single distant target; Bouncing Star Bombs
   are very weak at range; some evolutions add nothing against one target.
6. Short-range secondaries (blades, orbs, satellites, shield) have no comparable damage figure.
7. **Graze objectives are not met by the autopilot** in some worlds; they may be too demanding or
   the bot too cautious.
8. The autopilot does not model wind, EMP or gravity fields, so the worlds that use them are tested
   less rigorously than the others.
9. Some world mechanics from the design are only partly expressed with the available zone and
   hazard types (for example Cyber City's generators and Sky Temple's floating islands).
10. Boss tests depend on the order in which bosses are registered.
11. No human has played the game. Feel, pacing, readability and fun are unassessed.

## C. Presentation

1. **All art is prototype quality**: procedural low-polygon models and procedural backdrops. No
   reference image was supplied, so the look has not been checked against the owner's intent.
2. Content fields `MeshId`, `IntroStyle`, `SoundSet` and `FormId` are mapped only through the
   generic model and sound libraries; bespoke per-boss intros and forms are not individually staged.
3. Pickups are drawn twice in intent: `FieldRenderer` draws 2D glyphs and `ActorRenderer` draws 3D
   models; one of the two should be removed once seen in Unity.
4. Baked prefabs under `Prefabs/Generated` are inspection copies; the game builds meshes at run
   time and does not use them.
5. The four late worlds share a violet palette family; they differ by motif only.
6. Preview-harness bloom is an approximation of URP's.
7. `ActorRenderer` has an unused `_playerColours` field.

8. **Model weaknesses seen in the preview sheets:** faces are small from the game camera (magma
   golem and midnight emperor are hard to read; singularity titan has none); pilots differ only by
   hat, collar and prop; several enemy families share a body plan and differ by colour and
   decoration; some props read as blobs from above; cyber props are dark on dark; faceting is
   visible on large rocks.
9. **Audio concerns from measurement** (`docs/preview/audio/REPORT.md`): volumes are calculated from
   loudness targets, not balanced by ear; ten bass-led sounds may be thin on phone speakers; calm
   tracks are dark; capybara voices and a few pickups may sound beep-like; `beam_frost_ray_loop` is
   a broadband hiss; Zen Mode music may read as muffled rather than serene.
10. Music rendering speed was measured only on a desktop-class .NET runtime (27× real time or more);
    Unity's Mono / IL2CPP and phone CPUs are unmeasured.

11. **Settings and menu limits** (none of this has been seen on screen yet):
    - *Finger offset* only acts when a touch lands on the aircraft: the aircraft then slides up to sit
      that far above the finger (`InputHub`, at most 0.4 s). Steering stays a relative drag. Whether
      the slide feels helpful or intrusive needs a phone; setting it to 0 switches it off.
    - *Tutorial hints* are seven one-off HUD messages (`MissionHints`): steering, the Special,
      grazing, Zen Mode, focus, the first hit and the first boss. They follow player 1 only, and
      there is no guided tutorial mission.
    - Only Fire, Special, Zen and Focus can be rebound; Move and Pause are listed read-only.
      `InputHub.Rebind` does not restrict the device or time out by itself (the settings screen
      reverts a wrong-device binding and cancels after eight seconds).
    - Touch steering, touch sensitivity and finger offset apply to player 1 only.
    - Changing beginner protection during a mission takes effect from the next mission (it sets the
      starting shields). The other assistance options apply at once.
    - Pilots are cosmetic: they have no gameplay effect. Survival and Co-op have no unlock
      condition; only Boss Rush sets are gated by progress.

## D. Platform

1. Only the offline platform implementation exists. Steamworks, Google Play Games, Game Center and
   Nintendo Switch services are not integrated (by design they belong outside this repository's
   public core).
2. Achievements are stored in the local profile only.
3. Nintendo Switch support is an entry point and an abstraction, nothing more; it needs official
   developer access.
4. iOS requires a Mac with Xcode; nothing has been tried.
5. **Browser (WebGL) test build: built and published, never played.** It is not a target of the
   specification. GitHub Actions run 49305719332 (2026-12-14) built it with Unity 6000.3.28f1
   (0 errors, 16.7 MB) and published it; nobody has yet opened the page, so whether it starts is
   unknown. Unverified assumptions, each of which may need a fix:
   - music is queued as half-second clips with `AudioSource.PlayScheduled`; clicks at the joins,
     drift or silence are all possible until someone has listened to it in a browser, and changes
     of intensity arrive about a second late;
   - the music is rendered on the main thread there, so its cost comes out of the frame time;
   - the save lives in the browser's storage for the page (PlayerPrefs, about 1 MB at most) and
     is lost when site data is cleared;
   - Unity's default page template is used: a fixed 1280 × 720 canvas on desktop browsers, a
     full-window canvas on phones;
   - the custom shaders compiled for WebGL 2 with warnings only (`pow` of a possibly negative value
     at `CzfBeam.hlsl` line 172; a possibly uninitialised `czf_zone` at `CzfShapes.hlsl` line 405;
     integer divides) but have not been seen rendering; phone browsers are untested.
   Unity's manual pages for the Web platform could not be read from the build container, so these
   choices rest on general knowledge of the platform rather than on the current documentation.

## E. Deviations from the specification

1. **Content is defined in code** (`Scripts/Sim/Content`), not as ScriptableObject assets, and
   prefabs are not used at run time (models are generated and drawn directly). The specification
   asked for ScriptableObject configurations and prefabs; `ProjectBuilder` bakes inspection prefabs
   and one configuration asset, but the game does not depend on them. See decision 11 in
   `docs/PROGRESS.md`.
2. `Data/Input/CzfControls.inputactions` is exported by the Editor build step and therefore does
   not exist in the repository yet; at run time the same actions are created in code.
3. Scenes for the twelve worlds are thin copies of the Gameplay scene that select a world; the
   world itself (backdrop, enemies, props, music) is built at run time from the content database.

## F. Process

1. No licence has been chosen for the project's own code (see `docs/ASSET_LICENCES.md`).
2. The general continuous-integration template (`Tools/CI/github-actions.example.yml`) is not
   installed and has never run. The one installed workflow is the browser test build
   (`.github/workflows/webgl-netlify.yml`); it needs the owner's Unity licence and a Netlify token
   as repository secrets and has not produced a build yet.
3. No trademark search has been done for the game's name.
