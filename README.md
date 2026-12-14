# CAPYBARA Space Force

**Stay Calm. Blast Everything.**

A family-friendly vertical-scrolling shoot-'em-up, bullet hell and roguelite for Unity 6.3 LTS
(URP, C#). A very calm capybara, twelve aircraft, twelve worlds, twenty-four bosses and eight
spectacular energy beams.

> ## Read this first: what has and has not been verified
>
> This project was implemented in a cloud environment with **no Unity Editor, no Unity licence and
> no GPU**. Consequently:
>
> - The **game rules** (the engine-free simulation: weapons, enemies, bosses, upgrades, modes,
>   progression, saving) are compiled and covered by an automated test-suite that passes under
>   `dotnet test`.
> - The **Unity layer** (rendering, interface, input, audio playback, Editor tools) is real Unity
>   code that compiles against Unity 6000.3.28f1 reference assemblies — but it has **never been
>   run**. The project has never been opened in Unity. No scene has been seen, no Unity test
>   executed, no build produced, no performance measured.
> - Shaders are statically checked and were looked at in a WebGL **preview harness**; pictures under
>   `docs/preview/` come from that harness, not from the game.
> - All art and audio are original and procedurally generated, and are **prototype quality**.
>
> Expect first-run fixes when the project is opened in Unity. `docs/KNOWN_ISSUES.md` lists every
> unverified area; `docs/PROGRESS.md` says exactly what was checked and how.

## The game

- **12 aircraft**, each with a 300-point attribute spread, its own weapon and special ability
- **12 primary** and **8 secondary** weapon families; **8 premium beams** (Solar Lance, Arc
  Lightning, Mystic Void, Frost Ray, Verdant Pulse, Phoenix Inferno, Prism Needle, Zen Nova Cannon)
- **154 upgrades**, including 12 evolutions and 12 synergies, chosen as you level up during a run
- **12 worlds** with their own enemies, hazards and music, and **24 bosses**
- **Zen Mode**: graze bullets to fill the gauge, then turn the storm into light
- **Campaign, Survival, Boss Rush** and **two-player local Co-op**
- Four difficulties, from *Easy* (eight hearts, for children and beginners) to *Impossible* (one)
- Hangar with permanent progression bought with Orange Coins and Zen Crystals earned by playing
- Accessibility options, full controller / keyboard / touch support, portrait and landscape
- No adverts, no purchases, no loot boxes, no accounts, no data collection. Fully offline.

The specification of record is `docs/GAME_DESIGN.md`.

## Getting started

Requirements: **Unity 6000.3.28f1** with the Universal Render Pipeline (see `docs/BUILD_GUIDE.md`).

1. Open the repository root as a Unity project.
2. Run **Tools > CAPYBARA Space Force > Build Game Content**.
3. Open `Assets/_CapybaraZenForce/Scenes/Bootstrap/Boot.unity` and press Play.

Laboratories: `Scenes/Laboratories/BeamLab.unity` (inspect and tune every beam) and
`Scenes/Laboratories/CombatStressTest.unity` (3,000 projectiles, 100 enemies, 10,000 particles with
live metrics).

### Without Unity

```bash
dotnet test Tools/SimTests/SimTests.sln
```

```bash
python3 Tools/ShaderCheck/check.py
```

```bash
dotnet run --project Tools/SimTests/Balance -c Release -- world all
```

The last command plays every mission headlessly with an autopilot and prints the results.

## Controls (defaults)

| Action | Keyboard / mouse (player 1) | Gamepad | Touch |
| --- | --- | --- | --- |
| Move | WASD or arrow keys; or hold the mouse button and drag | left stick or D-pad | drag anywhere |
| Fire | Space (automatic fire is on by default) | A / Cross or right trigger | automatic |
| Focus (slow, precise) | Left Shift | left trigger | — |
| Special ability | E | X / Square or right shoulder | Special button |
| Zen Mode | Q | Y / Triangle or left shoulder | Zen button |
| Pause | Esc or P | Start | pause button |

In Co-op the second player uses a second gamepad, or the arrow keys with Right Ctrl (fire),
Right Shift (special), Enter (Zen) and / (focus).

Bindings can be changed in Settings; see `Scripts/Game/Input/InputHub.cs` for the definitive list.

## Repository layout

    Assets/_CapybaraZenForce/
      Scripts/Sim/        engine-free simulation, content database, procedural models and audio
      Scripts/Game/       Unity runtime: rendering, effects, interface, input, audio, laboratories
      Scripts/GameUrp/    URP post-processing backend
      Editor/             content builder and build automation
      Tests/              Edit Mode and Play Mode tests
      Resources/          shaders, interface theme, fonts
      Scenes/ Settings/   scenes and render-pipeline assets
    Tools/                tests, compile check, shader check, preview harness, generators
    docs/                 design, architecture, guides, manifest, progress, known issues

## Documentation

| Document | Contents |
| --- | --- |
| `AGENTS.md` | rules for anyone (human or agent) continuing the project |
| `docs/GAME_DESIGN.md` | the design specification |
| `docs/TECHNICAL_ARCHITECTURE.md` | how the code is organised and why |
| `docs/ART_DIRECTION.md` | look, palettes, shape language |
| `docs/VFX_GUIDE.md` | beams and effects: anatomy, tuning, the Beam Laboratory |
| `docs/WEAPON_BALANCE.md` | weapon roles, measured damage, difficulty table |
| `docs/CONTENT_MANIFEST.md` / `.json` | every content item with its verification state |
| `docs/TESTING.md` | suites, commands, manual checks |
| `docs/BUILD_GUIDE.md` | generating content and building each platform |
| `docs/ASSET_LICENCES.md` | asset register and licences |
| `docs/PROGRESS.md` | what was done, how it was verified, what remains |
| `docs/KNOWN_ISSUES.md` | everything unverified or unfinished |

## Licences

Fonts: Fredoka, SIL Open Font Licence 1.1. Everything else is original to this project; the owner
has not yet chosen a licence for it. See `docs/ASSET_LICENCES.md`.
