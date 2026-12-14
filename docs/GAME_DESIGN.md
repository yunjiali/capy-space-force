# CAPYBARA Space Force — Game Design (specification of record)

**Tagline:** *Stay Calm. Blast Everything.*

This document condenses the owner's "Complete Game Development Master Prompt" (received
2026-12-13) into the working specification. Section numbers (§n) refer to the master prompt.
Where this document records a *design decision made during implementation*, it is marked **[D]**.

## 1. Product (§2)

| Property | Requirement |
|---|---|
| Genre | Vertical scrolling shoot 'em up + bullet hell + roguelite |
| Art style | Chibi 3D characters, stylised 2.5D environments |
| Audience | Ages 6+; deep enough for experienced adults |
| Session | 5–10 minutes per mission |
| Content | 12 aircraft · 12 worlds · 24 bosses · 120+ upgrades · 8 premium beams |
| Weapons | 12 primary families · 8 secondary families |
| Modes | Campaign · Survival · Two-Player Co-op · Boss Rush |
| Platforms | iOS, Android, Steam (Windows), Nintendo Switch |
| Tech | Unity 6.3 LTS · C# · URP · Unity Input System · English |
| Business | Family friendly, premium, never pay-to-win, offline, no accounts |

Inspirations (principles only, nothing copied): Raiden Fighters, Sky Force Reloaded, Vampire
Survivors, Archero, Kirby, Cuphead, Ratchet & Clank.

## 2. World and story (§3)

The **Great Zen Orange** kept harmony between the physical universe and the Dream Dimension until
the **Nightmare King** shattered it into twelve fragments, one per world. Machines turned
aggressive and dreams became nightmares. Extraordinarily calm capybaras form the **Zen Force**
squadron to recover the fragments, rescue trapped animals and defeat the Nightmare King.

Tone: humorous, light, adventurous; minimal dialogue; the defining joke is the contrast between
*utterly relaxed capybaras* and *spectacular combat* (sipping orange juice while charging a cannon,
dozing through a boss intro, hot-spring victory pose, expressionless amid explosions).

## 3. Core loop (§4)

Select aircraft → configure loadout → choose world + difficulty → 5–10 min mission (waves → mid-boss
→ waves → final boss) with XP level-ups offering 3 random upgrade cards → rewards + rating → hangar
→ unlocks. Combat starts within seconds; no long tutorials or loading.

**[D] Mission shape (Medium):** ~150 s of waves, mid-boss (~45–70 s), ~120 s of harder waves with
elites and hazards, final boss (~80–120 s). Target 6–8 minutes.

**[D] Playfield:** a 9 × 16 world-unit portrait combat rectangle (x ∈ [−4.5, 4.5], y ∈ [−8, 8]),
identical on every platform; landscape displays letterbox it with scenery and info panels.

## 4. Art direction (§5)

Premium chibi "collectible figurine" look: rounded exaggerated proportions, soft colourful
materials, readable silhouettes, controlled lighting and post-processing. Must not look like an
educational app or a primitives prototype.

**Capybaras:** rounded rectangular snout, small round ears, short legs, big round body, warm brown
fur, relaxed face, small expressive eyes. The default hero has an orange on its head. Twelve pilot
looks: Classic Orange, Aviator, Ninja, Astronaut, Wizard, Scientist, Pirate, Arctic, Royal,
Cyberpunk, Dragon, Dream Guardian. Animations: idle, blink, breathe, look around, steer, celebrate,
hurt, charge, Zen activation, sleep, drink juice, hangar relax. The pilot must stay visible in the
cockpit.

**Aircraft:** rounded fuselages, oversized engines, colourful armour, visible weapon modules,
glowing energy parts, animated wings, floating parts, distinctive trails; every aircraft a unique
silhouette (no recolours); weapon level visibly changes the craft.

**Environments:** real 3D under a fixed overhead camera with layered terrain, parallax, water,
clouds, vegetation, lava, ice, ruins, cities, stations, asteroids, dreamscapes; alive with subtle
animation but subordinate to projectile readability.

## 5. Camera (§6)

Orthographic, slightly tilted overhead view; fixed gameplay plane; no perspective distortion;
smooth scrolling; cinematic boss intros; controlled shake; optional slow motion. Mobile: portrait,
one-handed, safe areas, finger never hides the craft. Steam/Switch: landscape with a central
vertical combat area of identical dimensions.

## 6. Premium beams and VFX (§7) — top priority

The supplied reference (`References/beam-reference.jpg`) shows near-white HDR cores, saturated
bodies, wide soft halos, overlapping layers, rotating magic circles, spiral ribbons, arcs,
travelling particles, muzzle flashes and strong contrast against darker backgrounds. Reproduce the
*principles* with original shaders/meshes/particles. A single LineRenderer + Bloom is not
acceptable.

> **Note:** the reference image was **not present** in the repository or the message when
> implementation began, so the work follows the textual description above. Add the file to
> `References/` to enable a side-by-side comparison.

**Seven layers:** (1) HDR near-white core, (2) coloured body with animated gradient/noise,
(3) additive outer halo, (4) flowing energy pulses/streaks at several frequencies, (5) secondary
structures (helices, strands, branches, rings, flame tongues, crystals, symbols), (6) muzzle/charge
effects (converging particles, concentric rotating circles, release flash), (7) impact effects
(flare, sparks, shockwave, element-specific bursts). All parameters configurable.

**Lifecycle:** Idle → Charge → Release → Expansion → Sustain → Impact → Dissipation → Idle, with
smooth curves (no popping).

**Technology:** custom URP HLSL shaders, procedural beam/ribbon meshes, Particle System, instancing
or MaterialPropertyBlock, HDR emission, additive + alpha blending, UV animation, procedural noise,
Fresnel, soft edges, URP Bloom; optional VFX Graph only as an enhancement; mobile fallbacks.

**Eight beams:**

| Beam | Identity | Gameplay |
|---|---|---|
| Solar Lance | white-yellow core, gold body, orange plasma streaks, golden circles | piercing, radiant impacts; evolves to a miniature solar eruption |
| Arc Lightning | white-blue core, cyan glow, jagged ever-changing branches | chain lightning; networks across enemies |
| Mystic Void | purple-white core, violet/magenta glow, arcane symbols, helical ribbons, distortion | gravity; evolves to a singularity |
| Frost Ray | white/icy blue, crystal shards, snow, translucent glow | slow and freeze |
| Verdant Pulse | emerald with lime-white core, double helix, leaves, nature circles | pulsing heal / energy steal |
| Phoenix Inferno | yellow-white core, orange/red turbulent flame, embers | burn DoT, explosive impacts; top evolution forms a phoenix silhouette |
| Prism Needle | razor-thin white core, rainbow edges, fast pulses, star particles | precise high damage; refracts/splits on impact |
| Zen Nova Cannon | enormous golden-white beam, concentric circles, orange-shaped symbols, expanding rings, golden lightning | signature ultimate; purifies enemy bullets; calm capybara |

**BeamLab.unity** must expose: beam, level, length, width, core/halo intensity, particle density,
flow speed, noise frequency, circle rotation speed, charge duration, impact intensity, bloom,
background brightness, camera angle, quality level, simultaneous beam count; screenshots/video
where possible. "Shaders compile" is not completion — rendered output must be inspected.

## 7. Aircraft (§8)

Five attributes (Attack, Fire Rate, Mobility, Defence, Special) with a 300-point starting budget.

| Aircraft | Atk | Rate | Mob | Def | Spc | Identity | Special ability |
|---|---:|---:|---:|---:|---:|---|---|
| Orange Fighter | 60 | 60 | 60 | 60 | 60 | balanced starter, rapid fire | Orange Burst |
| Bamboo Storm | 45 | 85 | 75 | 45 | 50 | bamboo wings, many streams | Bamboo Bullet Storm |
| Coconut Bomber | 85 | 35 | 40 | 70 | 70 | heavy, explosive coconuts | Tropical Carpet Bomb |
| Bubble Guardian | 40 | 50 | 45 | 90 | 75 | bubble shields, co-op support | Guardian Bubble Dome |
| Thunder Cappy | 60 | 75 | 70 | 40 | 55 | lightning wings, chains | Thunder Overload |
| Rainbow Phantom | 45 | 60 | 90 | 35 | 70 | iridescent, evasive | Rainbow Dash |
| Frost Glider | 55 | 50 | 70 | 65 | 60 | ice, slows and freezes | Absolute Zero |
| Phoenix Rider | 80 | 60 | 55 | 35 | 70 | flame wings, burn, glass cannon | Phoenix Ascension |
| Nebula Voyager | 75 | 40 | 55 | 45 | 85 | gravity, mini black holes | Cosmic Singularity |
| Forest Spirit | 50 | 55 | 60 | 65 | 70 | seeds and healing | Emerald Sanctuary |
| Dream Weaver | 40 | 55 | 75 | 45 | 85 | illusions, duplicates, purification | Dreamscape Shift |
| Solar Emperor | 75 | 45 | 35 | 65 | 80 | golden, sustained beams | Solar Dominion |

Principles: the starter stays viable everywhere; rare aircraft add playstyles, not raw power;
permanent upgrades are modest (**~10–15 %** total); in-run upgrades are the big multipliers; every
aircraft can finish every world.

## 8. Weapons (§9)

Per aircraft: one primary, up to two secondaries, one drone configuration, one special, one Zen
ultimate.

**Primary families (12):** Orange Vulcan (rapid bullets) · Bamboo Burst (piercing multi-direction) ·
Coconut Mortar (explosive area) · Bubble Blaster (bouncing/bursting bubbles) · Star Seeker (homing)
· Solar Lance · Arc Lightning · Mystic Void · Frost Ray · Verdant Pulse · Phoenix Inferno · Prism
Needle (the last seven are premium beams).

**Secondary families (8):** Homing Missiles · Orbiting Energy Blades · Companion Drones · Gravity
Orbs · Frost Mines · Thunder Satellites · Bouncing Star Bombs · Orange Shield Emitters.

Each primary has ≥5 meaningful upgrades plus an advanced evolution; evolution must change
behaviour/pattern/visuals, never only numbers. Behaviours required: straight, spread, homing,
piercing, bouncing, splitting, explosive, continuous/pulsed/sweeping beams, chain lightning,
orbiting, area, persistent zones, gravity, DoT, freezing, bullet interception, support/healing.
Beams use controlled damage ticks; gameplay hits are separate from decorative particles.

## 9. Roguelite upgrades (§10)

Enemies drop XP; a level-up pauses (or safely slows) the game and offers three cards. In co-op the
shared battlefield pauses while both choose.

**Minimum 120 distinct functional upgrades:** 60 primary (5 × 12) + 24 secondary (3 × 8) + 24
general perks + 12 synergy/evolution. Every upgrade has: id, name, description, icon, rarity/weight,
unlock condition, max stacks, effect, compatible weapons, prerequisites, incompatibilities.

General perk themes — Offence: attack speed, extra projectiles, crit chance, crit damage, armour
penetration, explosion radius. Defence: extra shields, post-hit immunity, max health, shield regen,
emergency recovery, collision damage reduction. Utility: move speed, pickup radius, XP gain,
special cooldown, better drones, extra rerolls. Zen: energy gain, duration, purification radius,
extra shockwaves, ultimate damage, shield restore in Zen.

**Twelve synergies (real effects + visuals + hangar collection):**
Fire+Ice → Steam Explosion · Bubble/Water+Lightning → Conductive Storm · Lightning+Gravity → Cosmic
Thunderstorm · Fire+Gravity → Black Flame Vortex · Frost+Prism → Crystal Refraction · Nature+Solar
→ Solar Bloom · Nature+Bubble → Healing Rain · Void+Prism → Dimensional Fracture · Missiles+Fire →
Meteor Barrage · Drones+Lightning → Electric Drone Network · Gravity+Orbiting Blades → Singularity
Blades · Zen+Solar Lance → Celestial Orange Cannon.

Selection: weighted random, prerequisite validation, no duplicates, stack limits, seeded RNG,
build diversity, protection against irrelevant offers; a Normal mission never needs unrealistic
luck.

**[D]** Elements come from the primary family, equipped secondaries and seven "Elemental Core"
perks, so every aircraft can reach several synergies. Total shipped definitions therefore exceed
the minimum (see `docs/CONTENT_MANIFEST.md`).

## 10. Zen Mode (§11)

Zen Energy 0–100, gained by kills, staying unhurt, kill streaks, special oranges, grazing, rescues,
elites and objectives. **Graze:** an enemy bullet passing close without hitting grants a little Zen
once per bullet; children can still fill the meter through normal play.

At 100 the player may activate Zen Mode (≈5–8 s): eyes close, orange symbol, expanding magic
circle, cinematic environment, selected bullets become collectible energy, invulnerability, boosted
weapons, evolved appearance, and the aircraft's spectacular ultimate (Zen Nova Cannon is the
squadron signature). Each aircraft has its own presentation. Optional auto-activation for young
players; manual for experts. No aggressive flashing; reduced-motion and reduced-flash settings.

## 11. Worlds and bosses (§12)

Every world: unique look and assets, enemy families, formations, hazards/mechanics, music, a
mid-boss, a final boss, a Zen Orange fragment, objectives and rewards, and one complete polished
5–10 minute mission with both bosses.

| # | World | Theme | Enemies | Mechanics | Mid-boss | Final boss |
|---|---|---|---|---|---|---|
| 1 | Orange Island | tropical island, orange groves, waterfalls, capybara villages | fruit drones, coconut robots, mechanical crabs, orange thieves | rescue stranded animals, moving tropical obstacles | Coconut Crusher (coconut crab, rotating claws, explosive fruit) | Orange Devourer (harvester robot that transforms) |
| 2 | Emerald Amazon | rainforest, rivers, ruins | mech crocodiles, jungle drones, corrupted plants, seed launchers | moving vines, river currents, telegraphed ambushes | Vine Serpent | Titan Crocodile (tail + weapon modules) |
| 3 | Candy Cosmos | candy mountains, chocolate rivers, desserts | marshmallows, doughnuts, jelly monsters, candy machines | bouncing candy bullets, sugar-speed bonuses | Marshmallow Mech (bouncing, transforming) | The Candy Colossus (flavour-switching patterns) |
| 4 | Ocean of Dreams | floating islands, reefs, sunken cities | jellyfish drones, mech fish, bubble launchers, ocean robots | bubble shields, whirlpools, currents | Jellyfish Queen (rotating electric patterns) | Kraken Nautilus (independent tentacles) |
| 5 | Frost Kingdom | ice castles, auroras | snowball drones, ice creatures, penguin robots, crystal turrets | slippery zones, ice barriers, freeze attacks | Frostbite Yeti (ice shockwaves) | Aurora Dragon (sweeping beams, crystal formations) |
| 6 | Volcano Realm | lava rivers, obsidian, fire temples | fire drones, lava creatures, flame robots, volcanic rocks | telegraphed eruptions, moving fire barriers | Magma Golem (detachable armour) | Inferno Phoenix (transforms in final phase) |
| 7 | Sky Temple | floating islands, golden temples, windmills | sky guardians, wind spirits, flying statues, temple drones | wind currents, moving islands, rotating barriers | Storm Griffin (lightning) | Celestial Guardian (rotating circles, sweeping beams) |
| 8 | Cyber City | neon skyscrapers, holograms | security drones, cyber animals, turrets, hologram enemies | laser gates, telegraphed EMP zones, destructible generators | Neon Enforcer (transforming police robot) | Cyber Overlord (modular weapons, drones) |
| 9 | Asteroid Frontier | asteroid belts, nebulae, derelict stations | alien drones, mining robots, cosmic creatures, rogue ships | moving asteroids, destructible debris, gravity zones | Asteroid Behemoth | Starship Leviathan (multi-section, destructible modules, beams) |
| 10 | Gravity Galaxy | black holes, wormholes, broken worlds | gravity drones, dark-matter creatures, anomalies, sentinels | gravity fields bending bullets, portals, curved patterns | Wormhole Serpent (portals) | Singularity Titan (rotating singularities) |
| 11 | Dream Wonderland | floating libraries, giant toys, instruments | corrupted toys, pillows, nightmare puppets, dream creatures | transforming scenery, dream portals, reversible bullets (clearly indicated) | The Clockwork Teddy | Dream Eater (several dream forms) |
| 12 | Nightmare Citadel | grand dark-fantasy fortress — dramatic, never frightening | nightmare knights, dark drones, corrupted guardians, remixed elites | multi-element arenas, rotating barriers, combined patterns, Zen challenges | The Midnight Emperor | The Nightmare King — 4 phases: dark projectiles → giant cosmic creature → combined elemental beams → Zen confrontation, ending with the restoration of the Great Zen Orange |

## 12. Boss rules (§13)

Each boss: unique model/silhouette, intro animation, name, sounds, ≥2 phases (final bosses ≥3),
several attack patterns, readable telegraphs, weak points/tactical openings, hit reactions, defeat
sequence, difficulty-dependent behaviour. Attack vocabulary: rings, spirals, sweeping lasers,
targeted missiles, summoned drones, moving barriers, shockwaves, destructible modules,
environmental attacks, temporary shields, combinations. **Never unavoidable damage**; a skilled
player can win hitless. Easy simplifies patterns, lengthens telegraphs and adds safe areas; higher
difficulties add pattern complexity rather than health.

## 13. Enemies and patterns (§14)

Archetypes: basic fighter, fast interceptor, heavy fighter, armoured, sniper, shield generator,
missile launcher, support drone, beam emitter, turret, carrier, formation leader, elite,
environmental creature. Pattern generators: lines, fans, circular bursts, spirals, double spirals,
waves, alternating, aimed, delayed, homing, rotating formations, expanding rings, walls with safe
gaps, sweeping lasers, curved paths, multi-phase sequences — all data-driven. An encounter director
schedules waves, formations, environment events, power-ups, elites, bosses and story beats.
Deterministic simulation for tests.

## 14. Difficulty and accessibility (§15)

| Difficulty | Audience | Health | Bullet complexity | Assistance |
|---|---|---:|---|---|
| Easy | children, beginners | 8 | low | high |
| Medium | casual | 5 | moderate | moderate |
| Hard | experienced | 3 | high | low |
| Impossible | experts | 1 | extreme | none by default |

Difficulty changes bullet speed, density, attack frequency, pattern complexity, telegraph length,
player health, recovery, shields, boss phases, score multiplier and rewards — never only enemy HP.

Accessibility: auto-fire (default) / manual fire, aim assist, auto-Zen, touch + controller
sensitivity, remapping, reduced shake/flash/particles, high-contrast bullets, colour-blind-safe
indicators (shape + outline + motion, never colour alone), large text, volume sliders, pause,
tutorial help, beginner damage protection. Enemy bullets always read differently from friendly
fire.

## 15. Modes (§16)

- **Campaign:** 12 worlds, 24 bosses, unlocks, ratings (completion, survival, kills, rescues,
  objectives, damage avoided, score), fragments, short story scenes, replayable, achievements.
- **Survival:** endless randomised encounters/events/bosses in 5–10 minute segments, seeded runs,
  survival-only combos, high scores, optional challenge modifiers; players may stop at a segment.
- **Co-op (shared screen):** two aircraft, separate health and upgrades, shared progression,
  revive/rescue, per-player accessibility (parent + child), co-op abilities: combined beams, shared
  bubble shields, cross-beams, lightning networks, combined Zen Nova. Local only.
- **Boss Rush:** sequential sets, practice, random order, rewards, time and no-damage challenges,
  aircraft challenges, modifiers; standard sets 5–10 minutes; an all-24 gauntlet with checkpoints.

## 16. Hangar and progression (§17)

Interactive 3D hangar with the capybara, selected and unlocked aircraft, animated machinery, weapon
displays, drones, orange décor and a mission terminal. Rotate/inspect, preview weapons, change
equipment, upgrade, pick pilot look and skins, view attributes, synergies, achievements, boss
records, missions.

Five component categories with several levels each: Primary Weapon Module, Engine, Armour, Energy
Core, Support Drone Module. Permanent power stays modest.

## 17. Economy (§18)

**Orange Coins** (missions, bosses, objectives, achievements, survival) buy upgrades, equipment,
aircraft, cosmetics. **Zen Crystals** (milestones, hard challenges, special achievements, Boss
Rush) buy special cosmetics and advanced options. No other currencies; no loot boxes, gambling,
ads, energy timers, pay-to-win, grind walls or pressure prompts. Everything essential is earnable.

## 18. UI/UX (§19)

Colourful premium cartoon UI: rounded panels, clear type, large buttons, smooth transitions.
Screens: loading, title, main menu, aircraft select, capybara select, hangar, equipment, weapon
upgrades, world map, mission select, difficulty, HUD, upgrade selection, pause, settings,
accessibility, results, victory, defeat, achievements, boss collection, synergy collection, co-op
player select, survival select, Boss Rush select, credits.

HUD: health, shield, XP, level, Zen, score, combo, mission progress, weapon info, special cooldown,
boss health, objectives — never covering the combat area. Upgrade cards: icon, name, plain
description, rarity/category, weapon, current → next level, synergy hints, clear select button;
optional detailed stats.

## 19. Controls (§20)

Mobile: relative drag anywhere, configurable sensitivity, finger offset, auto-fire, big Special and
Zen buttons, one-handed. Desktop: WASD/arrows, optional mouse, shortcuts, gamepad, remapping.
Switch: standard layout, handheld/tabletop/docked; no platform APIs inside gameplay code.

## 20. Audio (§21)

Original identity: upbeat arcade electronics + orchestral adventure + cosy capybara motifs; a theme
per world, dramatic boss variations, a distinctive Zen Mode treatment. Layered beam audio (charge
hum, release, sustain, texture, impact, dissipate). Pooling, concurrency limits, priorities,
normalisation. Only original/procedural/PD/licensed audio.

## 21. Technical (§22–§27)

Unity 6.3 LTS pinned patch; URP; modular testable C#; ScriptableObjects for configuration; JSON
saves; stable ids; simulation/presentation/data/input separated. Centralised pooled projectile
simulation with spatial partitioning, batched/instanced rendering and minimal allocations. Stress
targets (engineering, not promises): ~3,000 projectiles, 100 enemies, 10,000 decorative particles,
several premium beams, two players — measured in `CombatStressTest.unity` with live metrics.

Three quality profiles (Low/Medium/High) that never change collision or remove telegraphs; 60 FPS
target with a 30 FPS fallback; Switch claims only after authorised hardware tests.

Save: versioned, atomic, corruption detection, backup recovery, migration, platform paths, offline.

Editor automation: `Tools > CAPYBARA Space Force > Build Game Content` and batch entry
`CapybaraZenForce.Editor.ProjectBuilder.BuildAll`, reproducible and idempotent.

Tests: Unity Test Framework Edit/Play Mode covering the systems and content counts listed in §27,
including checks that content is *wired into gameplay*.

Builds: Windows/Steam, Android, iOS, Switch via platform abstraction; never claim an unbuilt build.

## 22. Milestones (§28)

1 Foundation · 2 Art + premium beams (visual quality gate) · 3 Core combat · 4 Aircraft +
progression · 5 Roguelite content · 6 Campaign · 7 Extra modes · 8 UX/accessibility/audio ·
9 Optimisation + testing · 10 Release preparation.

## 23. Acceptance (§30) — priorities

1 Combat feel · 2 Beautiful chibi characters · 3 Spectacular beams · 4 Meaningful weapon evolution
· 5 Memorable bosses · 6 Replayability · 7 Accessibility · 8 Cross-platform reliability.
