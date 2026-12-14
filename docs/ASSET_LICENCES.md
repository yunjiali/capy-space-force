# Asset register and licences

Every asset in the repository, where it came from, how it was made, its licence, where it is used
and its production status. Keep this file up to date whenever an asset is added.

**Policy.** Only original, procedurally generated, public-domain or properly licensed material may
be added. Nothing has been copied from any existing game: no characters, models, textures, music,
sound effects, level layouts or interface art. The game is an original work in the vertical
shoot-'em-up / bullet-hell genre.

Production status uses the project vocabulary (`AGENTS.md`). "Prototype art" means structurally
complete and original, but not reviewed in Unity and not polished by an artist.

## 1. Assets shipped in the game

| Asset | Location | Source | Creation method | Licence | Used for | Status |
| --- | --- | --- | --- | --- | --- | --- |
| Fredoka Regular, Fredoka SemiBold | `Assets/_CapybaraZenForce/Resources/UI/Fonts/*.ttf` | The Fredoka Project Authors, via the npm package `@fontsource/fredoka` 5.3.1 (Latin subset, version 2.001) | Third-party font; the package's WOFF2 files were converted to TrueType with fontTools. Glyphs and names unchanged | **SIL Open Font Licence 1.1** — licence text shipped alongside as `Fredoka-OFL.txt`; copyright 2016 The Fredoka Project Authors | All interface text | Third-party, finished. Not yet seen rendered in Unity |
| Beam, shape, toon and backdrop shaders | `Resources/Shaders/Czf*.shader`, `*.hlsl` | Original, written for this project | Hand-written HLSL | Project (see §5) | All rendering | Compiled (glslang static check); inspected in the preview harness only |
| Aircraft, pilot, enemy, boss, pickup and scenery models | generated at run time by `Scripts/Sim/Procedural`; optional baked copies under `Art/Generated/Meshes` | Original | Procedural: built from primitives in code | Project | 3D actors and props | Prototype art |
| Sound effects and music | generated at run time by `Scripts/Sim/AudioSynth` | Original | Procedural synthesis in code (oscillators, noise, envelopes, filters); original melodies | Project | All audio | Prototype; passes signal tests; **never auditioned by a person** |
| Interface theme, style sheet and vector icons | `Resources/UI/CzfTheme.tss`, `Czf.uss`, `Scripts/Game/UI/UiIcon.cs` | Original | Hand-written USS; icons drawn in code | Project | Interface | Compiled; never displayed |
| Content database (names, descriptions, numbers) | `Scripts/Sim/Content` | Original | Hand-written | Project | Everything | Tested (rules); text reviewed by automated checks only |
| Scenes, project settings, URP pipeline / renderer / volume assets | `Scenes/`, `ProjectSettings/`, `Assets/_CapybaraZenForce/Settings/` | Configuration in Unity's serialisation format, starting from the defaults of Unity's Universal 3D template | Written as YAML without an Editor, then adjusted (`Tools/gen_world_scenes.py`, `Tools/gen_meta.py`) | Project configuration; contains no third-party art | Project set-up | Implemented; never imported by Unity |

There are **no textures, sprites, audio files, video files or third-party models** in the game.

## 2. Unity packages (referenced, not redistributed)

Resolved by the Unity Package Manager from `Packages/manifest.json`; their code is not in this
repository.

| Package | Version | Licence |
| --- | --- | --- |
| Universal Render Pipeline (`com.unity.render-pipelines.universal`) | 17.3.0 | Unity Companion Licence |
| Input System (`com.unity.inputsystem`) | 1.20.1 | Unity Companion Licence |
| Test Framework (`com.unity.test-framework`) | 1.6.0 | Unity Companion Licence |
| Unity UI (`com.unity.ugui`) | 2.0.0 | Unity Companion Licence |

`Tools/UnityCompileCheck/UrpStubs/UrpStubs.cs` contains hand-written *declarations* (no
implementation) of the handful of URP members that `UrpPostFx.cs` calls, so that the file can be
compile-checked without the package. It is a development aid and is not part of any build.

## 3. Development tools (not shipped)

| Tool | Used for | Licence |
| --- | --- | --- |
| .NET SDK 8, NUnit, Microsoft.NET.Test.Sdk | engine-free tests and tools | MIT |
| glslang (`glslangValidator`) | shader static check | BSD-3-Clause and others (Khronos) |
| Node.js, Playwright, Chromium | preview harness | MIT / Apache-2.0 / BSD |
| three.js 0.170.0 | model preview renders | MIT |
| fontTools | font conversion (one-off) | MIT |
| NumPy, Matplotlib | audio spectrograms | BSD-3-Clause / Matplotlib licence (BSD-compatible) |
| Unity reference assemblies | compile check only; **not in the repository** and not redistributable | Unity terms |

## 4. Documentation images

| Asset | Source | Method | Status |
| --- | --- | --- | --- |
| `docs/preview/beams/*`, `docs/preview/shapes/*`, `docs/preview/backdrops/*` | this project's shaders | rendered by `Tools/Preview` in headless Chromium (software WebGL) | Preview-harness output, **not** screenshots of the game in Unity |
| `docs/preview/models/*` | this project's model library | rendered by `Tools/Preview/render_models.js` with three.js | as above |
| `docs/preview/audio/*` | this project's audio synthesiser | spectrograms and a measurement report produced by `Tools/Bake/AudioBake` | diagnostic plots, not a substitute for listening |

## 5. Licence of the project itself

The repository owner has not yet chosen a licence for the project's own code and assets, and no
`LICENSE` file is included; until one is added, all rights are reserved by the owner. The Fredoka
fonts remain under the SIL Open Font Licence regardless.

## 6. Names

"CAPYBARA Space Force", the aircraft, pilots, worlds, bosses and upgrades are original names
invented for this project. No trademark search has been carried out; the owner should do one before
release.
