using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 8 — Cyber City
        //  Neon skyscrapers, holograms and a very officious security system.
        //  Mechanics: laser gates (bars of light with gaps, some of them blinking); telegraphed EMP
        //  zones (weapons are jammed while inside); destructible power generators (bonus targets).
        //  Hostile shots are hot pink / acid lime / signal red / white so they pop against the night.
        // =========================================================================================
        static partial void BuildWorld08()
        {
            const string W = "cyber_city";
            const float Down = -MathX.Pi * 0.5f;

            // One segment of a laser gate that slides down the field. A gate is two or three segments with gaps between them.
            ZoneSpawn Bar(float x, float width, float blink = 0f, float fall = -1.6f, float life = 10.4f)
                => Hz.Rect(ZoneKind.LaserGate, x, 8.6f, width, 0.4f, 1.2f, life, 0f, 0f, fall, 0f, blink);
            // A lane divider: a tall, blinking beam that splits the street for a few seconds.
            ZoneSpawn Lane(float x, float life, float blink = 1.8f)
                => Hz.Rect(ZoneKind.LaserGate, x, -1.2f, 0.4f, 9.5f, 1.5f, life, 0f, 0f, 0f, 0f, blink);
            // An EMP field: harmless to the hull, but nothing fires while inside it.
            ZoneSpawn Emp(float x, float y, float radius, float life)
                => Hz.Circle(ZoneKind.EmpField, x, y, radius, 1.4f, life);
            BossPhaseDef Form(BossPhaseDef phase, float scale, string formId) { phase.Scale = scale; phase.FormId = formId; return phase; }

            Add(new EnemyDef
            {
                Id = "siren_drone", Name = "Siren Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 21f, Radius = 0.36f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 0.9f, P1 = 1.7f, Xp = 1, Score = 140, MeshId = "drone_cyber", Colour = 0x2B3A67, ColourAccent = 0xFF2E88,
                Emitters = new[]
                {
                    Pat.Aimed(4.0f).Rep(2, 0.24f).Look(BulletShape.Square, 0).Every(2.4f, 0.9f),
                    Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Square, 1).Tier(1).Every(3.5f, 2.1f)
                }
            });
            Add(new EnemyDef
            {
                Id = "cyber_hound", Name = "Cyber Hound", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 15f, Radius = 0.33f, Speed = 2.5f,
                Move = MoveKind.Kamikaze, Xp = 1, Score = 170, CoinChance = 0.3f, MeshId = "hound_cyber", Colour = 0x5A6B8C, ColourAccent = 0xB6FF3A,
                // Bounds straight at whoever it has sniffed out; it barks a single pellet on the way in.
                Emitters = new[] { Pat.Aimed(3.6f).Look(BulletShape.Orb, 1).Tier(1).Every(2.2f, 0.6f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "cyber_laser_sentry", Name = "Laser Sentry", Archetype = EnemyArchetype.BeamEmitter, WorldId = W, Health = 85f, Radius = 0.44f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Ground, Xp = 2, Score = 340, MeshId = "sentry_cyber", Colour = 0x3C4466, ColourAccent = 0xFF5A4D,
                // A rooftop emitter: paints a thin warning line, then fires a short beam along it.
                Emitters = new[] { Pat.Laser(0.34f, 0.55f, 0f, true).Every(4.0f, 1.5f) }
            });
            Add(new EnemyDef
            {
                Id = "holo_phantom", Name = "Holo Phantom", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 48f, Radius = 0.4f, Speed = 2.2f,
                Move = MoveKind.Teleport, P1 = 3.2f, P2 = 13f, Flags = EnemyFlags.Stealth, Xp = 2, Score = 400, CoinChance = 0.25f, MeshId = "phantom_holo",
                Colour = 0x62E6FF, ColourAccent = 0xFF2E88,
                // A flickering hologram that blinks from billboard to billboard.
                Emitters = new[]
                {
                    Pat.Fan(4, 0.9f, 2.9f).Look(BulletShape.Ring, 0).Every(2.7f, 1.2f),
                    Pat.Ring(8, 2.2f).Look(BulletShape.Ring, 3).Tier(2).Every(4.3f, 2.7f)
                }
            });
            Add(new EnemyDef
            {
                Id = "cyber_shield_pylon", Name = "Shield Pylon", Archetype = EnemyArchetype.ShieldGenerator, WorldId = W, Health = 70f, Radius = 0.42f, Speed = 1.8f,
                Move = MoveKind.EnterHover, P0 = 6.1f, P1 = 12f, Flags = EnemyFlags.Shielded, ShieldRadius = 2.8f, Xp = 2, Score = 420, HeartChance = 0.05f,
                MeshId = "pylon_shield", Colour = 0x8FA3C8, ColourAccent = 0x62E6FF,
                // Projects a shield over everything nearby. Pop the pylon first.
                Emitters = new[] { Pat.Ring(6, 2.0f).Look(BulletShape.Orb, 3).Tier(1).Every(4.4f, 2.4f) }
            });
            Add(new EnemyDef
            {
                Id = "riot_mech", Name = "Riot Mech", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 150f, Radius = 0.54f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 5.1f, P1 = 10f, Xp = 4, Score = 620, CoinChance = 0.5f, MeshId = "mech_riot", Colour = 0x27325C, ColourAccent = 0xFF5A4D,
                Emitters = new[]
                {
                    Pat.Fan(5, 0.95f, 3.0f).Look(BulletShape.Square, 2).Every(2.5f, 1.3f),
                    Pat.Line(3, 3.3f).Rep(2, 0.4f).Look(BulletShape.Needle, 0).Tier(1).Every(3.8f, 2.6f)
                },
                DeathPattern = Pat.Ring(9, 2.3f).Look(BulletShape.Square, 2).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "cyber_power_generator", Name = "Power Generator", Archetype = EnemyArchetype.Generator, WorldId = W, Health = 90f, Radius = 0.5f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Ground | EnemyFlags.Objective | EnemyFlags.NoContactDamage | EnemyFlags.PullImmune, Xp = 2, Score = 500, CoinChance = 1f, HeartChance = 0.04f,
                MeshId = "generator_cyber", Colour = 0x44506E, ColourAccent = 0xB6FF3A
            });

            // ---- Mid-boss: Neon Enforcer ----------------------------------------------------------------
            Add(new BossDef
            {
                Id = "neon_enforcer", Name = "Neon Enforcer", Title = "Officer of the Overnight Shift", WorldId = W, IsFinal = false,
                IntroLine = "HALT! You are flying in a no-capybara zone!", DefeatLine = "Bzzt… issuing myself… a ticket…",
                Description = "A stickler of a police robot. It folds itself into a pursuit cruiser, then into a great stomping riot walker — and reads out the rules the whole time.",
                Health = 6100f, Radius = 1.1f, HoverY = 3.9f, MeshId = "boss_neon_enforcer", IntroStyle = "siren_drop", SoundSet = "enforcer",
                Colour = 0x243B8F, ColourAccent = 0xE9EEF7, ColourGlow = 0xFF2E88, CoinReward = 95, Score = 38000,
                Modules = new[]
                {
                    Turret("Siren Light", 0f, 0.95f, 0.4f, 0.08f, Pat.Ring(6, 2.2f).Look(BulletShape.Ring, 0).Every(4.2f, 2.6f)),
                    Turret("Chest Cannon", 0f, -0.95f, 0.44f, 0.1f, Pat.Aimed(4.2f, 2, 0.2f).Look(BulletShape.Needle, 2).Every(3.6f, 1.8f))
                },
                Phases = new[]
                {
                    Phase("Patrol Mode", 0.34f, BossMoveKind.Sweep, 0.9f, null,
                        Attack("Stop Right There", 0.8f, 2.4f, 1.5f, Pat.Aimed(4.2f, 3, 0.18f).Rep(2, 1.0f).Look(BulletShape.Needle, 2)),
                        Attack("Siren Rings", 0.9f, 3.2f, 1.5f, Pat.Ring(10, 2.3f).Rep(3, 0.95f).Spun(0.18f).Look(BulletShape.Ring, 0)),
                        Attack("Barrier Tape", 1.0f, 4.0f, 1.5f, Pat.Fan(3, 0.6f, 3.2f).Rep(2, 1.2f).Look(BulletShape.Square, 1), Pat.Ring(8, 2.1f).Look(BulletShape.Orb, 3).Tier(1))
                            .Zones(Hz.Rect(ZoneKind.LaserGate, -2.9f, 3.0f, 3.2f, 0.4f, 1.2f, 6.2f, 0f, 0f, -1.8f), Hz.Rect(ZoneKind.LaserGate, 2.9f, 3.0f, 3.2f, 0.4f, 1.2f, 6.2f, 0f, 0f, -1.8f)),
                        Attack("Lockdown", 1.0f, 4.6f, 1.5f, Pat.Fan(3, 0.6f, 3.0f).Rep(3, 1.2f).Look(BulletShape.Orb, 1)).Zones(Lane(-1.6f, 4.2f, 1.6f), Lane(1.6f, 4.2f, 1.6f)).Tier(1)),
                    Form(Phase("Pursuit Mode", 0.33f, BossMoveKind.Chase, 1.0f, "Switching to pursuit mode. Nee-naw! Nee-naw!",
                        Attack("Highway Lines", 0.8f, 2.8f, 1.5f, Pat.Line(3, 3.5f).Rep(4, 0.55f).Look(BulletShape.Needle, 2), Pat.Fan(5, 1.2f, 3.0f).Rep(2, 1.1f).Look(BulletShape.Square, 1).Tier(1)),
                        Attack("Dazzle Flash", 1.0f, 3.4f, 1.5f, Pat.Ring(9, 2.2f).Rep(2, 1.2f).Look(BulletShape.Orb, 3))
                            .Zones(Hz.AtPlayer(ZoneKind.EmpField, 1.6f, 1.3f, 3.2f)),
                        Attack("Ramming Speed", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Siren Blast", 1.1f, 3.4f, 1.5f, Pat.Aimed(4.2f, 3, 0.5f).Look(BulletShape.Needle, 2).Tier(1)).Zones(Hz.Shockwave(3.1f, 3, 0.5f, 1.1f, 3.3f)),
                        Attack("Road Spikes", 0.9f, 3.0f, 1.4f, Pat.Rain(3, 2.9f, 10, 0.26f).Look(BulletShape.Shard, 1)).Tier(1)), 0.85f, "pursuit_cruiser"),
                    // No hazard zones in a boss's last phase: the defeat clears hostile zones, which must not happen while a player's own zone is landing the final blow.
                    Form(Phase("Riot Mode", 0.33f, BossMoveKind.Hover, 1.0f, "Right. That's it. RIOT MODE. Please form an orderly queue!",
                        Attack("Riot Wall", 1.0f, 3.6f, 1.5f, Pat.Wall(2.4f, 2, 1.5f, 1, 1.9f).Look(BulletShape.Square, 1)),
                        Attack("Megaphone", 0.9f, 3.2f, 1.5f, Pat.Wave(6, 2.0f, 2.7f, 0.3f, 3f).Rep(3, 0.9f).Look(BulletShape.Ring, 0), Pat.Aimed(4.2f, 2, 0.5f).Look(BulletShape.Needle, 2).Tier(1)),
                        Attack("Calling All Units", 0.8f, 2.0f, 1.8f).Summon("siren_drone", 4),
                        Attack("Twin Batons", 1.0f, 2.8f, 1.5f, Pat.Laser(0.5f, 1.5f, 0.2f, false, Down - 0.45f), Pat.Laser(0.5f, 1.5f, -0.2f, false, Down + 0.45f)).Tier(1)), 1.15f, "riot_walker")
                }
            });

            // ---- Final boss: Cyber Overlord -------------------------------------------------------------
            Add(new BossDef
            {
                Id = "cyber_overlord", Name = "Cyber Overlord", Title = "Self-Appointed Mayor of Everything", WorldId = W, IsFinal = true,
                IntroLine = "Greetings, organic visitors. Your flight plan has been… DECLINED.", DefeatLine = "Shutting down… please… rate your experience…",
                Description = "The city's runaway mainframe, bristling with bolt-on weapon pods and a swarm of helper drones. Every pod you knock off is one less gun pointing at you.",
                Health = 12600f, Radius = 1.25f, HoverY = 4.6f, MeshId = "boss_cyber_overlord", IntroStyle = "hologram_assemble", SoundSet = "overlord",
                Colour = 0x1E2440, ColourAccent = 0x62E6FF, ColourGlow = 0xB6FF3A, CoinReward = 190, Score = 100000,
                Modules = new[]
                {
                    Turret("Left Missile Rack", -1.65f, 0.1f, 0.48f, 0.07f, Pat.Homing(1, 2.5f, 1.5f, 1.6f).Look(BulletShape.Diamond, 2).Every(4.2f, 2.6f)),
                    Turret("Right Missile Rack", 1.65f, 0.1f, 0.48f, 0.07f, Pat.Homing(1, 2.5f, 1.5f, 1.6f).Look(BulletShape.Diamond, 2).Every(4.2f, 4.7f)),
                    Turret("Left Plasma Pod", -0.55f, -0.95f, 0.46f, 0.16f, Pat.Aimed(4.0f).Look(BulletShape.Square, 0).Every(3.2f, 2.0f)),
                    Turret("Right Plasma Pod", 0.55f, -0.95f, 0.46f, 0.16f, Pat.Aimed(4.0f).Look(BulletShape.Square, 0).Every(3.2f, 3.6f)),
                    WeakPoint("Central Processor", 0f, -1.0f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Firewall", 0.36f, BossMoveKind.Hover, 0.9f, null,
                        Attack("Packet Storm", 0.8f, 2.4f, 1.5f, Pat.Fan(7, 1.5f, 3.0f).Rep(2, 0.75f).Look(BulletShape.Square, 0), Pat.Ring(10, 2.2f).Look(BulletShape.Orb, 3).Tier(1)),
                        Attack("Weapon Pods", 0.9f, 2.6f, 1.4f, Pat.Line(2, 3.3f).Rep(3, 0.7f).Look(BulletShape.Needle, 2)).Modules(),
                        Attack("Laser Grid", 1.0f, 4.6f, 1.5f, Pat.Fan(3, 0.7f, 3.0f).Rep(3, 1.2f).Look(BulletShape.Orb, 1))
                            .Zones(Lane(-1.6f, 4.2f, 1.6f), Lane(1.6f, 4.2f, 1.6f)),
                        Attack("Seeker Missiles", 0.9f, 3.0f, 1.5f, Pat.Homing(3, 2.6f, 1.6f, 1.7f).Rep(2, 1.3f).Look(BulletShape.Diamond, 2)).Tier(1)),
                    Phase("Drone Network", 0.32f, BossMoveKind.Sweep, 0.7f, "Deploying helpers. I have SO many helpers.",
                        Attack("Deploy Drones", 0.8f, 2.0f, 1.8f).Summon("siren_drone", 4),
                        Attack("Scan Beam", 1.0f, 2.8f, 1.6f, Pat.Laser(0.6f, 1.8f, 0.24f), Pat.Fan(5, 1.3f, 2.9f).Rep(2, 0.9f).Look(BulletShape.Orb, 1).Tier(1)),
                        Attack("EMP Burst", 1.0f, 3.6f, 1.5f, Pat.Ring(12, 2.2f).Rep(2, 1.3f).Look(BulletShape.Orb, 3))
                            .Zones(Hz.AtPlayer(ZoneKind.EmpField, 1.6f, 1.3f, 3.4f), Emp(-3.0f, -2.2f, 1.3f, 3.4f), Emp(3.0f, -2.2f, 1.3f, 3.4f)),
                        Attack("Data Stream", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 26, 0.12f, 0.2f, 2.7f).Look(BulletShape.Square, 0)),
                        Attack("Pulse Wave", 1.1f, 3.6f, 1.6f, Pat.Ring(12, 2.2f).Rep(2, 1.4f).Look(BulletShape.Orb, 3).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Lockdown Grid", 1.0f, 4.4f, 1.5f, Pat.Aimed(4.2f, 2, 0.6f).Rep(2, 1.4f).Look(BulletShape.Needle, 2))
                            .Zones(Hz.Rect(ZoneKind.LaserGate, -2.9f, 3.0f, 3.2f, 0.4f, 1.2f, 6.2f, 0f, 0f, -1.8f), Hz.Rect(ZoneKind.LaserGate, 2.9f, 5.6f, 3.2f, 0.4f, 1.2f, 7.6f, 0f, 0f, -1.8f)).Tier(1),
                        Attack("Crossfire Protocol", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Square, 1)).Tier(2)),
                    // The finale spawns no hazard zones (see the Neon Enforcer): spirals, beams, a shielded reboot and one last wave of drones.
                    Form(Phase("System Overload", 0.32f, BossMoveKind.Still, 0.9f, "Error! Error! Ooh, that tickles. OVERCLOCKING!",
                        Attack("Overclock Spiral", 0.9f, 3.6f, 1.5f, Pat.Spiral(4, 30, 0.11f, 0.17f, 2.7f).Look(BulletShape.Square, 0)),
                        Attack("Power Surge", 1.0f, 3.2f, 1.6f, Pat.Laser(0.5f, 1.9f, 0.24f, false, Down - 0.5f), Pat.Laser(0.5f, 1.9f, -0.24f, false, Down + 0.5f), Pat.Ring(12, 2.2f).Rep(2, 1.2f).Look(BulletShape.Orb, 3).Tier(1)),
                        Attack("Defragmenter", 0.9f, 3.2f, 1.4f, Pat.Delayed(10, 5.6f, 4.5f, 1.2f, 3.0f, false).Look(BulletShape.Square, 1)),
                        Attack("Reboot", 0.9f, 2.6f, 1.6f, Pat.Expanding(14, 1.3f, 1.5f).Rep(2, 1.2f).Look(BulletShape.Ring, 1)).Shielded().Summon("siren_drone", 3),
                        Attack("Blue Screen", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.8f).Rep(3, 1.2f).Look(BulletShape.Needle, 2)).Tier(1)), 1.2f, "overload_core")
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the neon strip. Patrols, the first laser gate and the first generators.
            s.At(2.5f).Wave("siren_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("siren_drone", Formation.V, 7, 0f, 1.1f);
            s.At(9f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 5f);
            s.At(11f).Wave("cyber_hound", Formation.Stream, 4, -2.6f, 1f, 0.5f);
            s.At(13f).Wave("cyber_hound", Formation.Stream, 4, 2.6f, 1f, 0.5f);
            s.At(15f).Zone(Bar(-2.9f, 3.2f)).Zone(Bar(2.9f, 3.2f));
            s.At(17f).Wave("siren_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(18.5f).Wave("siren_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(21f).Wave("cyber_laser_sentry", Formation.Line, 2, 0f, 5.6f);
            s.At(23f).Rescue(2.2f);
            s.At(25f).Wave("holo_phantom", Formation.Line, 2, 0f, 4f);
            s.At(28f).Wave("siren_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(31f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.At(31.5f).Wave("riot_mech", Formation.Line, 2, 0f, 3.4f);
            s.At(35f).Wave("cyber_hound", Formation.Pincer, 6, 0f, 1f, 0.4f);
            s.At(37f).Zone(Emp(-2.4f, -4.8f, 1.6f, 4.5f));
            s.At(39f).Wave("siren_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(42f).Wave("cyber_power_generator", Formation.Single, 1, -2.6f);
            s.At(42.5f).Wave("cyber_laser_sentry", Formation.Single, 1, 2.6f);
            s.At(45f).Wave("siren_drone", Formation.V, 7, 0f, 1.1f);
            s.At(48f).Pickup(PickupKind.ZenOrange, -1.5f);
            // ---- Act 2: the data district. Holograms, shielded riot squads and gates that blink.
            s.At(50f).Wave("riot_mech", Formation.Line, 2, 0f, 5f);
            s.At(52f).Wave("holo_phantom", Formation.Line, 3, 0f, 3f);
            s.At(54f).Zone(Bar(-3.75f, 1.5f)).Zone(Bar(0f, 2.2f)).Zone(Bar(3.75f, 1.5f));
            s.At(56f).Rescue(-2.4f);
            s.At(58f).Wave("siren_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(61f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 4.2f);
            s.At(62f).Zone(Lane(0f, 6f));
            s.At(63f).Wave("cyber_hound", Formation.Stream, 5, -2.5f, 1f, 0.45f);
            s.At(64.5f).Wave("cyber_hound", Formation.Stream, 5, 2.5f, 1f, 0.45f);
            s.At(67f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.At(67.5f).Wave("riot_mech", Formation.Line, 2, 0f, 3.6f);
            s.At(70f).Wave("siren_drone", Formation.V, 7, 0f, 1.1f);
            s.At(73f).Elite("riot_mech", 0f);
            s.At(75f).Zone(Emp(2.4f, -4.8f, 1.6f, 4.5f));
            s.At(77f).Wave("holo_phantom", Formation.Line, 2, 0f, 5f);
            s.At(79f).Wave("cyber_laser_sentry", Formation.Line, 3, 0f, 3f);
            s.At(82f).Rescue(0.6f);
            s.At(84f).Wave("cyber_hound", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(86f).Zone(Bar(-2.9f, 3.2f, 1.8f)).Zone(Bar(2.9f, 3.2f, 1.8f));
            s.At(88f).Wave("siren_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(91f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 5.6f);
            s.At(93f).Wave("riot_mech", Formation.Line, 2, 0f, 4.4f);
            s.At(96f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.At(97f).Wave("siren_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(100f).Tiers(1).Zone(Hz.AtPlayer(ZoneKind.EmpField, 1.5f, 1.4f, 3.6f)).AllTiers();
            s.At(101f).Wave("holo_phantom", Formation.Line, 2, 0f, 4f);
            s.At(103f).Wave("cyber_hound", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(106f).Wave("cyber_laser_sentry", Formation.Line, 2, 0f, 6f);
            s.At(108f).Wave("siren_drone", Formation.V, 9, 0f, 1.0f);
            s.At(111f).Zone(Bar(-3.75f, 1.5f, 0f, -1.8f, 9.4f)).Zone(Bar(0f, 2.2f, 0f, -1.8f, 9.4f)).Zone(Bar(3.75f, 1.5f, 0f, -1.8f, 9.4f));
            s.At(113f).Wave("riot_mech", Formation.Single, 1, 0f);
            s.At(114f).Wave("siren_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(117f).Wave("cyber_power_generator", Formation.Single, 1, 2.2f);
            // The gate run: three gates in a row, each with its gaps somewhere new, and the pack snapping at your heels.
            s.At(121f).Zone(Bar(-3.75f, 1.5f)).Zone(Bar(0f, 2.2f)).Zone(Bar(3.75f, 1.5f));
            s.At(122f).Wave("cyber_hound", Formation.Pincer, 8, 0f, 1f, 0.32f);
            s.At(124f).Zone(Bar(-2.9f, 3.2f, 1.8f)).Zone(Bar(2.9f, 3.2f, 1.8f));
            s.At(125f).Wave("siren_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.At(127f).Zone(Bar(-3.75f, 1.5f)).Zone(Bar(0f, 2.2f)).Zone(Bar(3.75f, 1.5f));
            s.At(128f).Wave("holo_phantom", Formation.Line, 3, 0f, 3f);
            s.At(131f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.At(131.5f).Wave("riot_mech", Formation.Line, 2, 0f, 3.6f);
            s.At(133f).Wave("cyber_laser_sentry", Formation.Line, 3, 0f, 3f);
            s.At(135f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 5f);
            s.At(137f).Wave("siren_drone", Formation.Stream, 7, -2.8f, 1f, 0.35f);
            s.At(138f).Wave("siren_drone", Formation.Stream, 7, 2.8f, 1f, 0.35f);
            s.At(140f).Zone(Emp(-2.4f, -4.8f, 1.6f, 4.5f));
            s.At(141f).Wave("cyber_hound", Formation.Stream, 6, 0f, 1f, 0.3f);
            s.At(148f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the mainframe plaza. Everything at once, with the last generators tucked behind the gates.
            s.Wait(2f).Pickup(PickupKind.Bomb, 0f);
            s.Wait(2f).Wave("siren_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(2f).Wave("riot_mech", Formation.Line, 3, 0f, 2.9f);
            s.Wait(1f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.Wait(2f).Zone(Bar(-2.9f, 3.2f, 0f, -1.8f, 9.4f)).Zone(Bar(2.9f, 3.2f, 0f, -1.8f, 9.4f));
            s.Wait(1f).Wave("cyber_hound", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("holo_phantom", Formation.Line, 3, 0f, 3f);
            s.Wait(1f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 4.8f);
            s.Wait(1f).Wave("siren_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("siren_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(2.5f).Zone(Emp(0f, -4.8f, 1.7f, 4.5f));
            s.Wait(1f).Wave("cyber_laser_sentry", Formation.Line, 4, 0f, 2.2f);
            s.Wait(2f).Elite("riot_mech", 0f);
            s.Wait(0.5f).Wave("siren_drone", Formation.V, 8, 0f, 1.1f);
            s.Wait(3.5f).Wave("cyber_hound", Formation.Stream, 7, 0f, 1f, 0.3f);
            s.Wait(1f).Zone(Lane(-1.6f, 6f)).Zone(Lane(1.6f, 6f));
            s.Wait(1f).Wave("holo_phantom", Formation.Line, 2, 0f, 5.4f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("siren_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Wave("cyber_power_generator", Formation.Single, 1, -2f);
            s.Wait(0.5f).Wave("cyber_laser_sentry", Formation.Single, 1, 2f);
            s.Wait(2f).Wave("riot_mech", Formation.Line, 2, 0f, 5f);
            s.Wait(1f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.Wait(2f).Pickup(PickupKind.ZenOrange, 1.5f);
            s.Wait(1f).Zone(Bar(-3.75f, 1.5f, 1.6f, -1.8f, 9.4f)).Zone(Bar(0f, 2.2f, 1.6f, -1.8f, 9.4f)).Zone(Bar(3.75f, 1.5f, 1.6f, -1.8f, 9.4f));
            s.Wait(1f).Wave("siren_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("cyber_hound", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(1f).Tiers(1).Zone(Hz.AtPlayer(ZoneKind.EmpField, 1.5f, 1.4f, 3.6f)).AllTiers();
            s.Wait(1f).Wave("holo_phantom", Formation.Line, 3, 0f, 3f);
            s.Wait(3f).Rescue(0.8f);
            s.Wait(1f).Elite("holo_phantom", 1.5f);
            s.Wait(1f).Wave("cyber_power_generator", Formation.Line, 2, 0f, 6f);
            s.Wait(1f).Wave("siren_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(2f).Wave("riot_mech", Formation.Line, 2, 0f, 4f);
            s.Wait(1f).Wave("cyber_hound", Formation.Stream, 8, 0f, 1f, 0.28f);
            // The plaza steps: one last gate run with the full security detail behind it.
            s.Wait(3f).Zone(Bar(-2.9f, 3.2f, 0f, -1.8f, 9.4f)).Zone(Bar(2.9f, 3.2f, 0f, -1.8f, 9.4f));
            s.Wait(1f).Wave("siren_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(Bar(-3.75f, 1.5f, 0f, -1.8f, 9.4f)).Zone(Bar(0f, 2.2f, 0f, -1.8f, 9.4f)).Zone(Bar(3.75f, 1.5f, 0f, -1.8f, 9.4f));
            s.Wait(1f).Wave("riot_mech", Formation.Line, 3, 0f, 2.9f);
            s.Wait(1f).Wave("cyber_shield_pylon", Formation.Single, 1, 0f);
            s.Wait(2f).Wave("cyber_hound", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(2f).Wave("cyber_laser_sentry", Formation.Line, 3, 0f, 3f);
            s.Wait(1f).Wave("holo_phantom", Formation.Line, 2, 0f, 5f);
            s.Wait(2f).Wave("siren_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("cyber_hound", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(7f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Cyber City", Subtitle = "Lights, lasers, action",
                Description = "A glittering city of neon towers and chatty holograms, run by a mainframe that has decided it is in charge of absolutely everything.",
                EnemyIds = new[] { "siren_drone", "cyber_hound", "cyber_laser_sentry", "holo_phantom", "cyber_shield_pylon", "riot_mech", "cyber_power_generator" },
                MidBossId = "neon_enforcer", FinalBossId = "cyber_overlord",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.DestroyTargets, 7f, "Shut down 7 power generators"),
                    Obj(ObjectiveKind.RescueAnimals, 4f, "Rescue 4 city critters"),
                    Obj(ObjectiveKind.KillPercent, 70f, "Clear 70% of the security patrols")
                },
                Story = new[]
                {
                    "Sparky: So many lights! Stay sharp — the city's security system doesn't like visitors.",
                    "Nova: Sirens! Something with a very big badge is heading our way.",
                    "Bubbles: The Overlord's tower is just ahead. Knock out its weapon pods and it's all talk."
                },
                MechanicNotes = new[]
                {
                    "Laser gates slide down the street — fly through the gaps, and watch for the ones that blink.",
                    "A crackling circle is an EMP field: your weapons will not fire inside it, so step out.",
                    "Power generators are bonus targets, and shield pylons protect everything near them — pop the pylon first."
                },
                FragmentName = "Fragment of Clarity", MusicId = "music_cyber_city", EnvironmentId = "env_cyber_city",
                HostilePalette = new uint[] { 0xFF2E88, 0xB6FF3A, 0xFF5A4D, 0xF5F7FF },
                SkyTop = 0x0B1030, SkyBottom = 0x2A1B5C, Ground = 0x151A33, Accent = 0x62E6FF, Fog = 0x3A2A70,
                ScrollSpeed = 2.4f, CoinReward = 260, UnlocksAircraftId = "thunder_cappy", EnemyHealthScale = 1.35f, BulletSpeedScale = 1.12f,
                Hazards = new[]
                {
                    Hz.Rect(ZoneKind.LaserGate, -2.9f, 8.6f, 3.2f, 0.4f, 1.2f, 10.4f, 0f, 0f, -1.6f),
                    Hz.Rect(ZoneKind.LaserGate, 2.9f, 8.6f, 3.2f, 0.4f, 1.2f, 10.4f, 0f, 0f, -1.6f, 0f, 1.8f),
                    Hz.AtPlayer(ZoneKind.EmpField, 1.5f, 1.4f, 3.6f)
                },
                BonusPickup = PickupKind.ShieldCell
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
