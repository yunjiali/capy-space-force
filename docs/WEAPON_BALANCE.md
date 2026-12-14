# Weapon balance

What each weapon is for, how its power was measured, what the measurements say, and where to change
the numbers.

> **How to read the figures.** Every number in this document was produced by the headless balance
> runner on the real simulation (`Tools/SimTests/Balance`). They are measurements of *this build's
> rules against static dummies*, not of human play, and not of frame rate. Re-run the commands after
> any tuning change; do not edit the tables by hand.

## 1. Roles

### Primary weapons (12 families, 5 upgrades + 1 evolution each)

| Weapon | Kind | Role | Evolution |
| --- | --- | --- | --- |
| Orange Vulcan | projectile | a rapid stream of pellets; reliable straight-line damage, the baseline | Citrus Cyclone |
| Bamboo Burst | projectile | fans of piercing needles; strong against groups, weak on one target | Bamboo Forest |
| Coconut Mortar | projectile | slow, heavy lobbed shots that burst in a wide explosion | Tropical Thunder Nut |
| Bubble Blaster | projectile | bubbles that bounce off the walls, soak what they hit and pop in a splash | Tidal Bubble |
| Star Seeker | projectile | homing stars; trades damage for freedom to dodge | Supernova Swarm |
| Solar Lance | beam | concentrated sunlight; sustained line damage | Solar Eruption |
| Arc Lightning | beam | leaps to the nearest foe and chains through the pack | Storm Network |
| Mystic Void | beam | gravity beam that drags enemies into its heart | Singularity |
| Frost Ray | beam | slows, chills and finally freezes; utility over damage | Absolute Glacier |
| Verdant Pulse | beam | travelling pulses that steal a little strength with every beat | World Tree |
| Phoenix Inferno | beam | living flame that sets enemies alight and leaves embers | Phoenix Form |
| Prism Needle | beam | hair-thin beam for pinpoint strikes and critical hits | Kaleidoscope |

An evolution is offered once three upgrades of its family have been taken.

The **Zen Nova Cannon** is the eighth premium beam. It is not equipped: it fires when Zen Mode is
triggered with a full gauge.

### Secondary weapons (8 families, 3 upgrades each)

| Weapon | Role |
| --- | --- |
| Homing Missiles | salvoes of rockets that find their own targets |
| Orbiting Energy Blades | blades that circle the aircraft and cut anything that comes close |
| Companion Drones | drones that fly in formation and add their own fire |
| Gravity Orbs | slow orbs that tug enemies together and grind them down |
| Frost Mines | drifting mines that burst into a chilling cloud |
| Thunder Satellites | satellites that strike nearby enemies with chain lightning |
| Bouncing Star Bombs | bombs that ricochet around the field, exploding at every bounce |
| Orange Shield Emitters | an extra shield, a faster recharge and a burst whenever a shield breaks |

Twelve **synergies** reward specific pairs (for example *Steam Explosion*, *Conductive Storm*,
*Crystal Refraction*, *Celestial Orange Cannon*). The full list of the 154 upgrades with rarity and
stack limits is in `docs/CONTENT_MANIFEST.md`.

## 2. Measured damage per second

    dotnet run --project Tools/SimTests/Balance -c Release -- dps
    dotnet run --project Tools/SimTests/Balance -c Release -- dps each=frost_ray      (one card at a time)

Set-up: the Orange Fighter idles at y = −5 and fires for 20 simulated seconds at dummies placed at
y = 3.5; one dummy (`1t`) or five spread across the lane (`5t`). Stages: **base** (no upgrades),
**upgraded** (each of the family's five upgrades once), **evolved** (+ evolution), **maxed** (every
upgrade at its stack limit + evolution). Figures are total damage per second, rounded.

| Primary | base 1t | base 5t | upgraded 1t | upgraded 5t | evolved 1t | evolved 5t | maxed 1t | maxed 5t |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Orange Vulcan | 60 | 60 | 143 | 223 | 143 | 279 | 221 | 461 |
| Bamboo Burst | 23 | 69 | 37 | 182 | 97 | 253 | 104 | 316 |
| Coconut Mortar | 36 | 109 | 103 | 320 | 117 | 397 | 162 | 745 |
| Bubble Blaster | 39 | 78 | 31 | 148 | 104 | 211 | 124 | 194 |
| Star Seeker | 44 | 44 | 84 | 84 | 107 | 175 | 170 | 257 |
| Solar Lance | 53 | 53 | 145 | 168 | 206 | 290 | 299 | 411 |
| Arc Lightning | 47 | 98 | 91 | 313 | 101 | 459 | 120 | 677 |
| Mystic Void | 40 | 40 | 85 | 150 | 110 | 227 | 131 | 272 |
| Frost Ray | 40 | 40 | 84 | 115 | 87 | 118 | 109 | 145 |
| Verdant Pulse | 36 | 36 | 81 | 81 | 96 | 204 | 161 | 340 |
| Phoenix Inferno | 47 | 47 | 72 | 120 | 113 | 197 | 129 | 252 |
| Prism Needle | 65 | 65 | 99 | 100 | 99 | 237 | 123 | 401 |

| Secondary | base 1t | base 5t | upgraded 1t | upgraded 5t | maxed 1t | maxed 5t |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Homing Missiles | 14 | 14 | 36 | 174 | 65 | 307 |
| Companion Drones | 0 | 15 | 0 | 36 | 0 | 53 |
| Frost Mines | 5 | 15 | 0 | 50 | 9 | 75 |
| Bouncing Star Bombs | 2 | 5 | 4 | 12 | 5 | 14 |
| Orbiting Energy Blades | 0 | 0 | 0 | 0 | 0 | 0 |
| Gravity Orbs | 0 | 0 | 0 | 0 | 0 | 0 |
| Thunder Satellites | 0 | 0 | 0 | 0 | 0 | 0 |
| Orange Shield Emitters | 0 | 0 | 0 | 0 | 0 | 0 |

### What the measurement does not capture

- **Short-range secondaries read zero** because the dummies are 8.5 units away. Blades, orbs,
  satellites and shields only act near the aircraft; this set-up cannot rate them. They are
  exercised by `WeaponTests.EverySecondaryFamily_Works` but have no comparable DPS figure yet.
- Crowd control (slow, freeze, pull, trap), healing and survivability have no column. Frost Ray,
  Bubble Blaster, Verdant Pulse and Mystic Void are worth more in play than their numbers.
- Dummies do not move, dodge or shoot back.

## 3. Findings

Recorded as open balance issues in `docs/KNOWN_ISSUES.md`:

1. **Utility cards cost a little single-target damage — by design.** Every primary-weapon card
   trims each hit slightly (`GameSim.PrimaryEfficiency`: 1 / (1 + 0.05 × cards owned); evolutions are
   exempt) because cards also add projectiles, blasts or chains. A card that adds only utility
   therefore lowers the single-target figure by about 5 %. Measured with
   `dps each=bubble_blaster`: every Bubble Blaster card alone gives 39 → 37 on one target, while
   Foam Spray and Pop Rocks raise five-target damage from 78 to 111 and 130. This is why Bubble
   Blaster reads 39 → 31 at the *upgraded* stage. Whether a card may ever lower a number is a design
   decision for the owner; the rule is one line to change.
   **Fixed in this pass:** the Tidal Bubble evolution used to *reduce* crowd damage (78 → 64 alone,
   because seeking bubbles bunch up on one target). Evolved bubbles now hit 45 % harder and the tidal
   wall deals 16 instead of 6; the evolution alone now measures 73 / 123. The fully maxed weapon
   still does slightly less to five targets (194) than the evolved one (211).
2. **Frost Ray scales weakly** (40 → 109 single target, 40 → 145 on five): by far the lowest
   ceiling. Acceptable only if freezing is strong enough to compensate, which this test cannot show.
3. **Coconut Mortar and Arc Lightning dominate crowds** when maxed (745 and 677 on five targets,
   against a median near 330).
4. **Solar Lance has the best single-target ceiling** (299), about 35 % above Orange Vulcan (221).
5. **Companion Drones do no single-target damage** in this set-up (0 in every stage) while hitting
   five-target spreads; their aim probably never converges on a lone distant dummy.
6. **Bouncing Star Bombs are very weak at range** (14 at most).
7. Several evolutions add nothing against a single target (Orange Vulcan 143 → 143, Prism Needle
   99 → 99); they are multi-target upgrades by design, but the card text should say so.

Apart from the Tidal Bubble change in finding 1, none of these has been tuned: the figures describe
the build as it stands.

## 4. Difficulty

Difficulty changes the patterns the player faces rather than turning enemies into sponges.

| | Easy | Medium | Hard | Impossible |
| --- | ---: | ---: | ---: | ---: |
| Hearts | 8 | 5 | 3 | 1 |
| Starting shields | 1 | 0 | 0 | 0 |
| Enemy bullet speed | × 0.72 | × 1 | × 1.18 | × 1.35 |
| Bullets per pattern | × 0.6 | × 1 | × 1.25 | × 1.5 |
| Enemy fire interval | × 1.45 | × 1 | × 0.85 | × 0.72 |
| Pattern complexity tier | 0 | 1 | 2 | 3 |
| Warning (telegraph) time | × 1.6 | × 1 | × 0.85 | × 0.7 |
| Enemy health | × 0.85 | × 1 | × 1.1 | × 1.2 |
| Heart drops | × 2 | × 1 | × 0.6 | none |
| Invulnerability after a hit | 3 s | 2 s | 1.5 s | 1 s |
| A hit clears nearby bullets | yes | no | no | no |
| Safe gaps in walls and rings | × 1.5 | × 1 | × 0.85 | × 0.72 |
| Zen from grazing | × 1 | × 1 | × 1.25 | × 1.6 |
| Score | × 0.5 | × 1 | × 2 | × 4 |
| Rewards | × 0.8 | × 1 | × 1.35 | × 1.8 |
| Assists on by default | yes | no | no | no |

## 5. Mission-level balance

    dotnet run --project Tools/SimTests/Balance -c Release -- world all
    dotnet run --project Tools/SimTests/Balance -c Release -- world volcano_realm skill=0.8 seeds=5

plays whole missions with the autopilot and prints clear rate, duration, hearts lost, boss fight
lengths and objectives met, per difficulty. Known results and gaps (the bot has never cleared
Impossible; three bosses sit below the health baseline; worlds 6–9 have boss health at or below
world 1's) are listed in `docs/KNOWN_ISSUES.md`.

## 6. Where the numbers live

| What | File |
| --- | --- |
| Weapon base values and per-level behaviour | `Scripts/Sim/Weapons/ProjectilePrimaries.cs`, `BeamPrimaries.cs`, `Secondaries.cs` |
| Upgrade definitions, stack limits, rarities, synergies, evolutions | `Scripts/Sim/Content/ContentUpgrades.cs` |
| Offer weighting and reroll rules | `Scripts/Sim/Roguelite/UpgradeSystem.cs` |
| Aircraft attribute tables (each totals 300) and special abilities | `Scripts/Sim/Content/ContentCore.cs`, `Scripts/Sim/Aircraft/SpecialAbilities.cs` |
| Difficulty | `Scripts/Sim/Content/ContentCore.cs` |
| Enemies, waves and bosses per world | `Scripts/Sim/Content/Worlds/WorldNN_*.cs` |
| Rewards and prices | `Scripts/Sim/Progression/Rewards.cs`, `Hangar.cs` |

## 7. Tuning procedure

1. Change the definition (never a view script).
2. `dotnet test Tools/SimTests/SimTests.sln` — the weapon, upgrade and mission tests encode the
   guarantees: `EveryPrimaryFamily_DealsDamage_AtRange`, `PrimaryFamilies_ShareABasePowerBand`,
   `EverySecondaryFamily_Works`, `EveryUpgrade_ChangesTheSimulation`,
   `Evolution_NeedsThreeFamilyUpgrades`, `Synergies_RequireBothElements`,
   `EveryWorld_CanBeCompleted_OnEasyAndMedium`.
3. Re-run `dps` and the affected `world` runs; paste the new tables here.
4. Play it. Numbers are a guide; the feel is the goal.
