# VFX guide

How the effects are built, how to tune them, and how to check them. The premium energy beams are
the centre-piece of the game's look, so most of this guide is about them.

> **Verification status.** Every picture referred to here comes from the *preview harness*
> (`Tools/Preview`: the project's own shader source, mechanically translated to GLSL and rendered by
> headless Chromium with software WebGL). It shows the shader maths faithfully but it is **not**
> Unity: URP bloom, tonemapping, colour space, draw order and frame timing must still be inspected
> in the Editor's Beam Laboratory. No beam is marked *Visually verified* in Unity yet.

## 1. Principles

1. **Readability first.** Hostile bullets are drawn above every player effect and keep a dark
   outline and bright rim at all times. Player effects may be spectacular but never hide a threat.
2. **A beam is a composition, not a line.** Seven layers, each with a job (below). A single
   LineRenderer with bloom is explicitly not acceptable.
3. **The simulation owns timing.** Charge, release, expansion, sustain and dissipation are stages of
   the weapon in the simulation; the renderer only follows the published envelope.
4. **Everything is procedural.** No textures: shapes come from signed-distance functions and noise in
   the fragment shader, so effects stay sharp at any resolution and cost no memory.
5. **Budgets are explicit.** Each quality tier has a particle capacity and a density scale.

## 2. Anatomy of a beam

A beam is drawn as three quads that share one material (`CZF/Beam`):

| Quad | Layers | Purpose |
| --- | --- | --- |
| body | 1 core · 2 coloured body · 3 additive halo · 4 flowing pulses · 5 secondary structures | the beam itself |
| muzzle | 6 | converging charge particles, concentric rotating circles, release flash |
| impact | 7 | flare, sparks, shockwave rings, element-specific burst |

On top of the shader layers `BeamRenderer` emits real particles into the shared `ParticleField`
(converging motes during charge, element-specific flow along the beam, sparks at the hit point).

All functions return premultiplied colour: `rgb` is added (HDR, so it feeds URP Bloom) and `a` is
coverage (how much of the background the beam hides). That is what lets Mystic Void be *dark* in the
middle while still glowing at the rim.

### Life cycle

| Stage | What you see | Envelope published by the simulation |
| --- | --- | --- |
| Charge | particles converge on the muzzle, circles spin up | 0 → 1 over the charge time |
| Release | flash at the muzzle, the beam punches out | 0 → 0.6 |
| Expansion | the beam swells to full width, structures unfold | 0.6 → 1 (eased) |
| Sustain | full effect, flowing | 1 |
| Dissipate | the beam thins and tears into strands that fade; no popping | 1 → 0 (eased) |

## 3. The eight premium beams

| # | Beam | Signature structures (layer 5) |
| --- | --- | --- |
| 0 | **Solar Lance** | racing pulses and orange plasma streaks hugging the edge; golden rings wrapping the beam, more with each level; miniature solar prominences arcing off it |
| 1 | **Arc Lightning** | a hard, jagged, near-white bolt redrawn about twenty times a second; branches that fork away and rejoin; crackling nodes; bolts converging on both ends |
| 2 | **Mystic Void** | a cross-section that breathes and wobbles; a dark sheath between body and halo; arcane glyphs drifting along both flanks; a wandering dark knot with a bright accretion rim |
| 3 | **Frost Ray** | crystal shards giving a spiky silhouette that slides along the ray; facet pattern in the body; drifting snow sparkles; aurora curtains wavering beside it |
| 4 | **Verdant Pulse** | a train of travelling swellings; two strands joined by rungs like a living ladder; leaves streaming along the flanks |
| 5 | **Phoenix Inferno** | turbulent flame edge with long tongues; yellow → orange → deep red temperature ramp; shed embers; phoenix wings swept back from the head, beating slowly |
| 6 | **Prism Needle** | chromatic dispersion (the three primaries ride at breathing offsets); a slow rainbow in the outer glow; fast dashes along the core; four-pointed glints; twin satellite needles |
| 7 | **Zen Nova Cannon** | a broad, serene, nearly flat-topped core; slow luminous waves; expanding rings shed outwards; orange-slice sigils gliding up both flanks; golden lightning along the rim |

Type 8 is a cheap utility laser used by drones and some enemies.

Weapon level drives width, the number of secondary structures and particle density; the evolved
form of each weapon adds its own flourish. See `docs/WEAPON_BALANCE.md` for what the levels do in
play.

Preview sheets: `docs/preview/beams/` (sustain at level 1 and at maximum, close-ups, the low
quality tier, a bright-background readability check, and a life-cycle strip per beam).

## 4. Tuning

Global multipliers live in `RenderKit.BeamTune` (core intensity, halo intensity, flow speed, noise
frequency) and on `BeamRenderer` (`ParticleDensity`). They default to 1 and are what the Beam
Laboratory sliders drive. Per-beam palettes and constants are at the top of each section of
`Resources/Shaders/CzfBeam.hlsl`.

When adding or changing a beam:

1. keep to the restricted shader dialect described at the top of `CzfCommon.hlsl` (so that the
   static check and the preview keep working);
2. run `python3 Tools/ShaderCheck/check.py`;
3. render `node Tools/Preview/beams.js` and look at every sheet, including the bright background;
4. open **BeamLab** in Unity and check the same beam at each quality level, with bloom on and off.

## 5. Beam Laboratory (`Scenes/Laboratories/BeamLab.unity`)

Open the scene and press Play, or choose *Beam Laboratory* from the main menu. Controls:

- beam type, weapon level, evolved form, colour skin
- length, width
- core intensity, halo intensity
- particle density
- flow speed, noise frequency, circle rotation speed
- charge duration, sustain time, hold a stage, loop
- impact intensity, training-dummy target on/off
- bloom, background brightness
- camera angle
- quality level
- number of simultaneous beams (1–8) and "all types at once"

Read-outs: current stage and stage time, beams drawn, quads submitted, live particles, frame time.

## 6. Other effects

| Effect | Where | Notes |
| --- | --- | --- |
| Hostile bullets | `CZF/Shapes` via `FieldRenderer` | eleven shapes (orb, needle, diamond, star, ring, shard, flame, bubble, square, bolt, petal); each world's enemies favour their own shapes and palette; high-contrast mode swaps to a two-tone scheme |
| Player shots | `CZF/Shapes` | per-weapon shapes and trails |
| Zones | `CZF/Shapes` | telegraph first (outline + filling sweep), then the active hazard; never damage without a warning |
| Lasers and arcs | `CZF/Shapes` | enemy sweep lasers with a thin warning line; chain-lightning arcs |
| Particles | `ParticleField` | sparks, smoke, embers, snow, leaves, bubbles, stars, rings; pooled, capped per quality tier |
| Hit feedback | `GameView.Events` | hit flashes, kill bursts sized by enemy class, boss phase shockwaves, pickup trails, level-up ring |
| Screen effects | `CameraRig`, `HudScreen` | camera shake (reduced-shake option) and a soft screen flash (reduced-flash option) |
| Backdrops | `CZF/Backdrop` | one scrolling procedural style per world with two parallax depths |
| Post-processing | `UrpPostFx` | Bloom + neutral tonemapping, intensity per quality tier |

Preview sheets: `docs/preview/shapes/` and `docs/preview/backdrops/`.

## 7. Accessibility hooks

Settings → Accessibility exposes reduced screen shake, reduced flashes, reduced particles,
high-contrast bullets, two colour-blind modes (strong outlines with shape coding, optionally with an
alternative hostile palette), large text and vibration. Effects must respect these: when adding an
effect, route its flash through `IMissionFeedback.ScreenFlash` and its shake through `CameraRig`,
which already apply the settings, and emit decorative particles through `ParticleField`, whose
budget shrinks with the reduced-particles option.

## 8. Quality tiers

| Tier | Particle capacity | Beam particle density | Bloom |
| --- | --- | --- | --- |
| Low | 3,000 | × 0.35 | off |
| Medium | 7,000 | × 0.7 | 0.55 |
| High | 12,000 | × 1 | 0.8 |

Values are defaults in `PresentationConfig`; they are design budgets, not measurements.
