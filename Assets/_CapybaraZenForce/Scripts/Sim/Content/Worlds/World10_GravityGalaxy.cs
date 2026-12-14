using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 10 — Gravity Galaxy
        //  Black holes, wormholes and the drifting halves of broken worlds.
        //  Mechanics: gravity wells that bend "heavy" shots (and tug at the aircraft), one-way
        //  wormholes that re-route hostile fire, curved and rotating patterns.
        //  Bullet language: Diamond + palette 2 is always a heavy shot — the only kind a gravity
        //  well bends on Easy and Medium (Hard and above bend everything).
        // =========================================================================================
        static partial void BuildWorld10()
        {
            const string W = "gravity_galaxy";

            // A gravity well, optionally drifting across the field.
            ZoneSpawn Well(float x, float y, float radius, float telegraph, float duration, float strength, float vx = 0f, float vy = 0f)
            {
                ZoneSpawn z = Hz.Circle(ZoneKind.GravityWell, x, y, radius, telegraph, duration, strength);
                z.Vx = vx; z.Vy = vy;
                return z;
            }

            Add(new EnemyDef
            {
                Id = "graviton_drone", Name = "Graviton Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 20f, Radius = 0.36f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 0.8f, P1 = 2.0f, Xp = 1, Score = 120, MeshId = "drone_graviton", Colour = 0x6C5CE7, ColourAccent = 0x7CFFCB,
                Emitters = new[] { Pat.Aimed(3.5f).Rep(2, 0.24f).Look(BulletShape.Needle, 0).Every(2.8f, 1.0f), Pat.Fan(3, 0.6f, 2.9f).Look(BulletShape.Needle, 0).Tier(1).Every(2.8f, 2.4f) }
            });
            Add(new EnemyDef
            {
                Id = "darkmatter_wisp", Name = "Dark-Matter Wisp", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 15f, Radius = 0.32f, Speed = 4.5f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 160, CoinChance = 0.25f, MeshId = "wisp_darkmatter", Colour = 0x3B1F6B, ColourAccent = 0xFF5FD2,
                Emitters = new[] { Pat.Curved(2, 0.5f, 3.1f, 0.6f).Look(BulletShape.Orb, 1).Tier(1).Every(2.0f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "void_sentinel", Name = "Void Sentinel", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 115f, Radius = 0.5f, Speed = 1.7f,
                Move = MoveKind.Strafe, P0 = 5.4f, P1 = 2.4f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.4f, Xp = 3, Score = 480, MeshId = "sentinel_void",
                Colour = 0x455A84, ColourAccent = 0xB4FF3A,
                Emitters = new[] { Pat.Alternating(5, 1.3f, 2.6f, 2, 0.45f).Heavy().Look(BulletShape.Diamond, 2).Every(2.7f, 1.2f), Pat.Aimed(3.4f, 2, 0.3f).Look(BulletShape.Needle, 0).Tier(1).Every(2.7f, 2.5f) },
                DeathPattern = Pat.Ring(8, 2.2f).Heavy().Look(BulletShape.Diamond, 2).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "rift_anomaly", Name = "Rift Anomaly", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 55f, Radius = 0.42f, Speed = 2.0f,
                Move = MoveKind.Teleport, P1 = 2.8f, P2 = 11f, Xp = 2, Score = 350, MeshId = "anomaly_rift", Colour = 0x1B1464, ColourAccent = 0xE8F4FF,
                Emitters = new[] { Pat.Ring(8, 2.1f).Look(BulletShape.Orb, 1).Every(2.8f, 1.8f), Pat.Curved(4, 1.2f, 2.6f, 0.5f).Look(BulletShape.Orb, 1).Tier(1).Every(2.8f, 3.2f) }
            });
            Add(new EnemyDef
            {
                Id = "darkmatter_manta", Name = "Dark-Matter Manta", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 130f, Radius = 0.52f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 4.8f, P1 = 8f, Xp = 3, Score = 450, MeshId = "manta_darkmatter", Colour = 0x2C2A4A, ColourAccent = 0xFF5FD2,
                Emitters = new[]
                {
                    Pat.Rotating(10, 2.1f, 0.5f).Look(BulletShape.Orb, 1).Every(3.4f, 1.4f),
                    Pat.Fan(5, 1.0f, 2.7f).Heavy().Look(BulletShape.Diamond, 2).Tier(1).Every(3.4f, 3.1f)
                },
                SpawnOnDeathId = "darkmatter_wisp", SpawnOnDeathCount = 2
            });
            Add(new EnemyDef
            {
                Id = "horizon_lens", Name = "Horizon Lens", Archetype = EnemyArchetype.Sniper, WorldId = W, Health = 45f, Radius = 0.38f, Speed = 1.6f,
                Move = MoveKind.Orbit, P0 = 1.2f, P1 = 1.4f, Xp = 2, Score = 320, MeshId = "lens_horizon", Colour = 0x00B8D4, ColourAccent = 0xE8F4FF,
                Emitters = new[] { Pat.Aimed(4.8f).Tele(0.5f).Look(BulletShape.Needle, 0).Every(2.6f, 1.6f), Pat.Aimed(4.4f, 3, 0.16f).Tele(0.5f).Look(BulletShape.Needle, 0).Tier(2).Every(5.2f, 3.4f) }
            });
            Add(new EnemyDef
            {
                Id = "broken_moonlet", Name = "Shattered Moonlet", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.58f, Speed = 1.4f, Move = MoveKind.Drift, P0 = 0.9f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "obstacle_moonlet", Colour = 0x5C5470, ColourAccent = 0x9D7BFF
            });
            Add(new EnemyDef
            {
                Id = "wormhole_anchor", Name = "Wormhole Anchor", Archetype = EnemyArchetype.Generator, WorldId = W, Health = 80f, Radius = 0.46f, Speed = 1.8f,
                Move = MoveKind.EnterHover, P0 = 5.6f, P1 = 9f, Flags = EnemyFlags.Objective | EnemyFlags.NoContactDamage | EnemyFlags.PullImmune, Xp = 3, Score = 600,
                CoinChance = 0.6f, HeartChance = 0.05f, MeshId = "anchor_wormhole", Colour = 0x8E7CFF, ColourAccent = 0x7CFFCB,
                Emitters = new[] { Pat.Ring(6, 1.9f).Heavy().Look(BulletShape.Diamond, 2).Tier(1).Every(3.6f, 2.2f) }
            });

            // ---- Mid-boss: Wormhole Serpent --------------------------------------------------------------
            // The line it spits into a wormhole comes back out of the far top corner (see the angles below).
            const float SpitLeft = -2.0236f, SpitRight = -1.1180f;   // from the hover point towards (-1.8, 0.6) / (1.8, 0.6)
            Add(new BossDef
            {
                Id = "wormhole_serpent", Name = "Wormhole Serpent", Title = "The Shortcut with Fangs", WorldId = W, IsFinal = false,
                IntroLine = "Sssso many ways in… and none of them out.", DefeatLine = "Tied… in a knot… how embarrasssing…",
                Description = "A star-scaled serpent that swims through wormholes of its own making and spits its venom the long way round.",
                Health = 5400f, Radius = 1.05f, HoverY = 4.3f, MeshId = "boss_wormhole_serpent", IntroStyle = "portal_uncoil", SoundSet = "serpent",
                Colour = 0x3D2C8D, ColourAccent = 0x7CFFCB, ColourGlow = 0xE8F4FF, CoinReward = 80, Score = 26000,
                Modules = new[]
                {
                    Turret("Tail Coil", -1.5f, 0.35f, 0.42f, 0.08f, Pat.Curved(2, 0.4f, 3.0f, 0.6f).Look(BulletShape.Orb, 1).Every(3.8f, 2.2f)),
                    Turret("Rattle", 1.5f, 0.35f, 0.42f, 0.08f, Pat.Curved(2, 0.4f, 3.0f, 0.6f).Look(BulletShape.Orb, 1).Every(3.8f, 4.1f)),
                    WeakPoint("Glowing Maw", 0f, -0.9f, 0.32f)
                },
                Phases = new[]
                {
                    Phase("Coiling Rift", 0.55f, BossMoveKind.Sweep, 1.0f, null,
                        Attack("Fang Volley", 0.8f, 2.6f, 1.4f, Pat.Fan(5, 0.9f, 3.1f).Rep(4, 0.55f).Look(BulletShape.Needle, 0), Pat.Ring(10, 2.0f).Look(BulletShape.Orb, 1).At(1.2f).Tier(1)),
                        Attack("Rift Spit", 1.0f, 3.4f, 1.5f,
                                Pat.Line(3, 2.9f, SpitLeft).Rep(4, 0.5f).Tele(0.3f).Look(BulletShape.Orb, 1),
                                Pat.Fan(5, 1.6f, 2.4f, false).Rep(3, 1.0f).Look(BulletShape.Square, 3))
                            .Moving(BossMoveKind.Still).Zones(Hz.Portal(-1.8f, 0.6f, 3.4f, 6.0f, 1.0f, 0.6f, 4.0f)),
                        Attack("Coil Ring", 0.9f, 2.6f, 1.4f, Pat.Rotating(12, 2.3f, 0.45f).Rep(2, 0.9f).Look(BulletShape.Orb, 1)).Tier(1)),
                    Phase("Everywhere at Once", 0.45f, BossMoveKind.TeleportSpots, 1.0f, "Now you sssee me…",
                        Attack("Blink Fangs", 0.8f, 3.2f, 1.4f, Pat.Ring(12, 2.4f).Rep(3, 1.0f).Spun(0.2f).Look(BulletShape.Orb, 1), Pat.Fan(3, 0.5f, 3.4f).Rep(2, 1.4f).Look(BulletShape.Needle, 0).At(0.5f).Tier(1)),
                        Attack("Tail Lash", 1.0f, 2.4f, 1.5f, Pat.Laser(0.6f, 1.3f, 0f, true), Pat.Ring(10, 2.1f).Look(BulletShape.Orb, 1).Tier(1)).Moving(BossMoveKind.Still),
                        Attack("Far Rift Spit", 1.0f, 3.4f, 1.5f,
                                Pat.Line(3, 2.9f, SpitRight).Rep(4, 0.5f).Tele(0.3f).Look(BulletShape.Orb, 1),
                                Pat.Aimed(3.8f, 3, 0.6f).Look(BulletShape.Needle, 0).Tier(1))
                            .Moving(BossMoveKind.Still).Zones(Hz.Portal(1.8f, 0.6f, -3.4f, 6.0f, 1.0f, 0.6f, 4.0f)),
                        Attack("Wormhole Brood", 0.8f, 2.0f, 1.8f).Summon("darkmatter_wisp", 3),
                        Attack("Serpent's Knot", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 22, 0.13f, 0.2f, 2.5f).Look(BulletShape.Orb, 1)).Tier(2))
                }
            });

            // ---- Final boss: Singularity Titan -----------------------------------------------------------
            // Its multi-singularity attacks live in the middle phase; the last phase keeps to one hazard zone at a time
            // (zones no longer than their own attack), so that only a single zone can be live when the Titan falls.
            Add(new BossDef
            {
                Id = "singularity_titan", Name = "Singularity Titan", Title = "The Weight of Worlds", WorldId = W, IsFinal = true,
                IntroLine = "I AM THE POINT OF NO RETURN.", DefeatLine = "IMPOSSIBLE… I AM… FEELING RATHER LIGHT…",
                Description = "A colossus built round a caged black hole. Its singularities circle the arena, and every heavy shot it fires bends to their pull.",
                Health = 11000f, Radius = 1.35f, HoverY = 4.4f, MeshId = "boss_singularity_titan", IntroStyle = "lensing_collapse", SoundSet = "titan",
                Colour = 0x1E1B3A, ColourAccent = 0x9D7BFF, ColourGlow = 0xB4FF3A, CoinReward = 150, Score = 62000,
                Modules = new[]
                {
                    Turret("Inner Port Emitter", -0.75f, -1.0f, 0.3f, 0.05f, Pat.Aimed(3.0f, 2, 0.4f).Heavy().Look(BulletShape.Diamond, 2).Every(3.2f, 1.6f)),
                    Turret("Inner Starboard Emitter", 0.75f, -1.0f, 0.3f, 0.05f, Pat.Aimed(3.0f, 2, 0.4f).Heavy().Look(BulletShape.Diamond, 2).Every(3.2f, 3.2f)),
                    Turret("Outer Port Emitter", -1.5f, -0.5f, 0.3f, 0.05f, Pat.Fan(3, 0.5f, 3.0f).Heavy().Look(BulletShape.Diamond, 2).Every(3.4f, 2.2f)),
                    Turret("Outer Starboard Emitter", 1.5f, -0.5f, 0.3f, 0.05f, Pat.Fan(3, 0.5f, 3.0f).Heavy().Look(BulletShape.Diamond, 2).Every(3.4f, 3.9f)),
                    WeakPoint("Naked Singularity", 0f, -1.05f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Event Horizon", 0.36f, BossMoveKind.Hover, 1.0f, null,
                        Attack("Graviton Barrage", 0.8f, 3.2f, 1.5f, Pat.Fan(7, 1.8f, 2.7f).Rep(3, 0.8f).Heavy().Look(BulletShape.Diamond, 2), Pat.Aimed(3.8f, 2, 0.9f).Look(BulletShape.Needle, 0).Tier(1))
                            .Zones(Well(-2.0f, 0.8f, 2.4f, 0.7f, 3.6f, 2.6f)),
                        Attack("Orbital Ring", 0.9f, 3.2f, 1.4f, Pat.Rotating(12, 2.3f, 0.5f).Rep(3, 1.0f).Look(BulletShape.Orb, 1), Pat.Aimed(3.8f, 3, 0.4f).Look(BulletShape.Needle, 0).At(1.5f).Tier(1)),
                        Attack("Lensing Beam", 1.0f, 2.4f, 1.5f, Pat.Laser(0.7f, 1.3f, 0f, true), Pat.Ring(10, 2.0f).Look(BulletShape.Orb, 1).At(0.9f).Tier(1)),
                        Attack("Far-Side Barrage", 0.8f, 3.2f, 1.5f, Pat.Fan(7, 1.8f, 2.7f).Rep(3, 0.8f).Heavy().Look(BulletShape.Diamond, 2), Pat.Aimed(3.8f, 2, 0.9f).Look(BulletShape.Needle, 0).Tier(1))
                            .Zones(Well(2.0f, 0.8f, 2.4f, 0.7f, 3.6f, 2.6f)),
                        Attack("Slingshot", 0.9f, 3.0f, 1.4f, Pat.Curved(6, 1.6f, 2.7f, 0.5f).Rep(3, 0.7f).Look(BulletShape.Orb, 1)).Tier(1)),
                    Phase("Twin Singularities", 0.34f, BossMoveKind.FigureEight, 1.0f, "TWO HORIZONS. NO ESCAPE VELOCITY.",
                        Attack("Binary Orbit", 1.0f, 5.0f, 1.6f, Pat.Ring(14, 2.2f).Rep(4, 1.1f).Spun(0.18f).Heavy().Look(BulletShape.Diamond, 2))
                            .Zones(Well(-3.0f, 2.4f, 2.0f, 0.9f, 5.2f, 2.6f, 1.1f), Well(3.0f, -0.4f, 2.0f, 0.9f, 5.2f, 2.6f, -1.1f)),
                        Attack("Rotating Singularities", 1.0f, 5.8f, 1.6f, Pat.DoubleSpiral(2, 26, 0.14f, 0.18f, 2.4f).Heavy().Look(BulletShape.Diamond, 2))
                            .Zones(Well(2.2f, 0.2f, 1.9f, 0.6f, 1.5f, 2.8f), Well(0f, 2.4f, 1.9f, 1.9f, 1.5f, 2.8f), Well(-2.2f, 0.2f, 1.9f, 3.2f, 1.5f, 2.8f), Well(0f, -2.0f, 1.9f, 4.5f, 1.5f, 2.8f)).Moving(BossMoveKind.Still),
                        Attack("Gravity Brood", 0.8f, 2.0f, 1.8f).Summon("graviton_drone", 4),
                        Attack("Tidal Sweep", 1.0f, 2.8f, 1.5f, Pat.Laser(0.6f, 1.5f, 0.28f), Pat.Fan(5, 2.2f, 2.5f, false).Rep(2, 0.9f).Look(BulletShape.Square, 3).Tier(1))
                            .Moving(BossMoveKind.Still),
                        Attack("Perihelion", 0.9f, 3.0f, 1.4f, Pat.Cross(8, 2.8f, 6, 0.42f, 0.2f).Look(BulletShape.Square, 3)).Tier(2)),
                    Phase("Collapse", 0.30f, BossMoveKind.Still, 1.0f, "EVERYTHING… FALLS… INWARDS.",
                        Attack("Accretion Arms", 1.0f, 5.0f, 1.6f, Pat.Spiral(3, 24, 0.14f, 0.2f, 2.5f).Look(BulletShape.Orb, 1))
                            .Zones(Hz.Barrier(2, 1.6f, 4.0f, 0.5f, 0.9f, 1.0f, 5.0f)),
                        Attack("Hawking Flash", 1.1f, 3.6f, 1.5f).Zones(Hz.Shockwave(3.0f, 4, 0.5f, 1.1f, 3.4f)),
                        Attack("Spaghettify", 1.1f, 4.2f, 1.6f, Pat.Ring(12, 2.3f).Rep(3, 1.2f).Spun(0.26f).Heavy().Look(BulletShape.Diamond, 2), Pat.Fan(3, 0.5f, 3.4f).Rep(2, 1.5f).Look(BulletShape.Needle, 0).Tier(1))
                            .Zones(Well(0f, 1.0f, 3.2f, 1.0f, 3.8f, 3.0f)),
                        Attack("Final Orbit", 0.9f, 3.4f, 1.4f, Pat.Rotating(14, 2.4f, 0.55f).Rep(3, 0.9f).Look(BulletShape.Orb, 1), Pat.Aimed(4.0f, 3, 0.5f).Look(BulletShape.Needle, 0).Tier(1)),
                        Attack("Event Wall", 1.0f, 4.0f, 1.5f, Pat.Wall(2.4f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.6f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(2))
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the wormhole approach. One idea at a time: curved shots, the first gravity well, the first wormhole.
            s.At(2.5f).Wave("graviton_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("graviton_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("darkmatter_wisp", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(13f).Zone(Well(-2.2f, 1.6f, 2.4f, 1.6f, 7f, 2.4f));
            s.At(14f).Wave("void_sentinel", Formation.Line, 2, 0f, 4.4f);
            s.At(17f).Wave("graviton_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(20f).Wave("darkmatter_wisp", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(22f).Rescue(-2f);
            s.At(24f).Wave("rift_anomaly", Formation.Line, 2, 0f, 4f);
            s.At(27f).Wave("graviton_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(30f).Zone(Hz.Portal(-2.6f, 1.0f, 2.6f, 5.8f, 1.0f, 1.4f, 9f));
            s.At(31f).Wave("wormhole_anchor", Formation.Line, 2, 0f, 5.2f);
            s.At(33f).Wave("darkmatter_wisp", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(37f).Wave("horizon_lens", Formation.Line, 2, 0f, 5f);
            s.At(39f).Wave("broken_moonlet", Formation.Line, 2, 0f, 4f, 0.8f, 1f);
            s.At(41f).Wave("graviton_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(45f).Zone(Well(2.2f, 1.4f, 2.4f, 1.4f, 7f, 2.4f));
            s.At(46f).Wave("darkmatter_manta", Formation.Line, 2, 0f, 4f);
            s.At(49f).Wave("graviton_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(52f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the broken worlds. Moonlets in the lanes, wells and wormholes together, the first cross-fire.
            s.At(54f).Wave("void_sentinel", Formation.Line, 3, 0f, 2.9f);
            s.At(56f).Wave("darkmatter_wisp", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(59f).Rescue(2.4f);
            s.At(61f).Wave("graviton_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.Tiers(1).Wave("darkmatter_wisp", Formation.Stream, 5, 0f, 1f, 0.35f, -1f).AllTiers();
            s.At(65f).Zone(Well(0f, 1.8f, 2.6f, 1.4f, 8f, 2.6f));
            s.At(66f).Wave("broken_moonlet", Formation.Line, 3, 0f, 2.8f, 0.7f, -1f);
            s.At(67f).Wave("horizon_lens", Formation.Line, 2, 0f, 6f);
            s.At(69f).Wave("void_sentinel", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(72f).Wave("graviton_drone", Formation.V, 7, 0f, 1.1f);
            s.At(75f).Zone(Hz.Portal(2.6f, 0.8f, -2.6f, 5.8f, 1.0f, 1.4f, 10f));
            s.At(76f).Wave("wormhole_anchor", Formation.Line, 2, 0f, 5.2f);
            s.At(77f).Elite("darkmatter_manta", 0f);
            s.At(80f).Wave("darkmatter_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(84f).Wave("rift_anomaly", Formation.Line, 3, 0f, 2.8f);
            s.At(86f).Wave("graviton_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.Tiers(1).Wave("horizon_lens", Formation.Line, 2, 0f, 6f).AllTiers();
            s.At(90f).Rescue(-0.5f);
            s.At(92f).Zone(Well(-2.4f, 1.2f, 2.4f, 1.3f, 8f, 2.6f, 0.5f));
            s.At(93f).Wave("darkmatter_manta", Formation.V, 3, 0f, 2.4f);
            s.At(95f).Wave("void_sentinel", Formation.Line, 2, 0f, 5.6f);
            s.At(99f).Wave("darkmatter_wisp", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(102f).Wave("horizon_lens", Formation.Line, 3, 0f, 3f);
            s.At(104f).Wave("graviton_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.Tiers(1).Wave("void_sentinel", Formation.Line, 2, 0f, 6f).AllTiers();
            s.At(109f).Wave("rift_anomaly", Formation.Line, 2, 0f, 5f);
            s.At(110f).Wave("graviton_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(113f).Zone(Well(2.4f, 1.4f, 2.4f, 1.3f, 8f, 2.6f, -0.5f));
            s.At(114f).Wave("void_sentinel", Formation.Line, 3, 0f, 2.9f);
            s.At(117f).Wave("darkmatter_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(120f).Wave("broken_moonlet", Formation.Line, 2, 0f, 4.4f, 0.8f, 1f);
            s.At(121f).Wave("horizon_lens", Formation.Line, 3, 0f, 2.6f);
            s.At(124f).Wave("graviton_drone", Formation.V, 9, 0f, 1.0f);
            s.At(127f).Elite("rift_anomaly", 0f);
            s.At(129f).Wave("darkmatter_manta", Formation.Line, 2, 0f, 5f);
            s.At(132f).Wave("graviton_drone", Formation.Stream, 7, -2.6f, 1f, 0.35f);
            s.At(133f).Wave("darkmatter_wisp", Formation.Stream, 6, 0f, 1f, 0.3f, 1f);
            s.At(137f).Zone(Hz.Portal(-2.6f, 0.8f, 2.6f, 5.8f, 1.0f, 1.4f, 9f));
            s.At(138f).Wave("void_sentinel", Formation.Line, 2, 0f, 5.6f);
            s.At(141f).Wave("graviton_drone", Formation.Arc, 9, 0f, 1.0f, 0.22f);
            s.At(144f).Wave("horizon_lens", Formation.Line, 2, 0f, 6f);
            s.At(145f).Wave("darkmatter_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(151f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the event horizon. Drifting wells, paired wormholes, denser mixes and two elites.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("graviton_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Zone(Well(-3.0f, 2.0f, 2.2f, 1.3f, 9f, 2.6f, 0.7f));
            s.Wait(0f).Wave("void_sentinel", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("broken_moonlet", Formation.Line, 3, 0f, 3f, 0.6f, 1f);
            s.Wait(1f).Wave("darkmatter_wisp", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("darkmatter_manta", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("graviton_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("graviton_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Zone(Hz.Portal(-2.6f, 0.8f, 2.6f, 5.8f, 1.0f, 1.3f, 10f));
            s.Wait(0f).Wave("wormhole_anchor", Formation.Line, 2, 0f, 5.2f);
            s.Wait(1f).Wave("horizon_lens", Formation.Line, 4, 0f, 2.2f);
            s.Wait(3f).Elite("void_sentinel", 0f);
            s.Wait(1f).Wave("darkmatter_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3f).Wave("rift_anomaly", Formation.Line, 3, 0f, 2.6f);
            s.Wait(1f).Zone(Well(3.0f, 1.6f, 2.2f, 1.3f, 9f, 2.6f, -0.7f));
            s.Wait(0f).Wave("darkmatter_manta", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("graviton_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(4f).Wave("void_sentinel", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("broken_moonlet", Formation.Line, 2, 0f, 2.5f, 0.8f, -1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("graviton_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Tiers(1).Wave("rift_anomaly", Formation.Line, 2, 0f, 6f).AllTiers();
            s.Wait(2f).Wave("darkmatter_wisp", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(2f).Zone(Hz.Portal(2.6f, 0.8f, -2.6f, 5.8f, 1.0f, 1.3f, 10f));
            s.Wait(0f).Wave("wormhole_anchor", Formation.Line, 2, 0f, 5.2f);
            s.Wait(0.5f).Wave("horizon_lens", Formation.Line, 3, 0f, 2.4f);
            s.Wait(4f).Rescue(0.8f);
            s.Wait(1f).Elite("darkmatter_manta", -1.5f);
            s.Wait(0f).Zone(Well(1.0f, 2.0f, 2.6f, 1.4f, 9f, 2.8f));
            s.Wait(1f).Wave("darkmatter_wisp", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(3f).Wave("graviton_drone", Formation.V, 9, 0f, 1.0f);
            s.Tiers(1).Wave("horizon_lens", Formation.Line, 2, 0f, 7f).AllTiers();
            s.Wait(1f).Wave("rift_anomaly", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(2f).Wave("void_sentinel", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(4f).Zone(Well(-3.0f, 1.8f, 2.2f, 1.3f, 9f, 2.8f, 0.7f));
            s.Wait(0f).Zone(Well(3.0f, 3.4f, 2.2f, 1.3f, 9f, 2.8f, -0.7f));
            s.Wait(1f).Wave("darkmatter_manta", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("horizon_lens", Formation.Line, 4, 0f, 2.2f);
            s.Wait(3f).Wave("graviton_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Tiers(1).Wave("darkmatter_wisp", Formation.Stream, 6, 0f, 1f, 0.3f, 1f).AllTiers();
            s.Wait(1f).Wave("broken_moonlet", Formation.Line, 3, 0f, 3f, 0.7f, -1f);
            s.Wait(3f).Wave("darkmatter_wisp", Formation.Pincer, 10, 0f, 1f, 0.28f);
            s.Wait(2f).Elite("void_sentinel", 1.5f);
            s.Wait(2f).Wave("rift_anomaly", Formation.Line, 3, 0f, 2.6f);
            s.Wait(3f).Wave("graviton_drone", Formation.InvertedV, 9, 0f, 1.0f);
            s.Wait(1f).Wave("darkmatter_wisp", Formation.Stream, 7, 0f, 1f, 0.28f, -1f);
            s.Wait(3f).Wave("void_sentinel", Formation.Line, 2, 0f, 5.6f);
            s.Wait(1f).Wave("graviton_drone", Formation.Stream, 8, -2.6f, 1f, 0.32f);
            s.Wait(3f).Wave("horizon_lens", Formation.Line, 3, 0f, 2.6f);
            s.Wait(7f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Gravity Galaxy", Subtitle = "Where down is a matter of opinion",
                Description = "Black holes, wormholes and the drifting halves of broken worlds. Shots curve, shortcuts bite, and nothing falls quite where you expect.",
                EnemyIds = new[] { "graviton_drone", "darkmatter_wisp", "void_sentinel", "rift_anomaly", "darkmatter_manta", "horizon_lens", "broken_moonlet", "wormhole_anchor" },
                MidBossId = "wormhole_serpent", FinalBossId = "singularity_titan",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.DestroyTargets, 4f, "Collapse 4 wormhole anchors"),
                    Obj(ObjectiveKind.GrazeCount, 45f, "Graze 45 hostile shots"),
                    Obj(ObjectiveKind.RescueAnimals, 4f, "Rescue 4 drifting friends")
                },
                Story = new[]
                {
                    "Nova: Gravity Galaxy. Mind the black holes, everyone — they're friendly, but they do hug rather hard.",
                    "Clementine: That wormhole just hissed at us. Steady paws, squadron.",
                    "Nova: The tenth fragment is inside that titan — and so is a black hole. Stay calm, and don't fall in."
                },
                MechanicNotes = new[]
                {
                    "Gravity wells bend green diamond shots and tug at your aircraft — watch where the curve is heading.",
                    "A wormhole swallows hostile shots and sends them out of its marked exit. The space beneath its mouth is safe.",
                    "Shattered moonlets block shots and bump aircraft — fly around them."
                },
                FragmentName = "Fragment of Equilibrium", MusicId = "music_gravity_galaxy", EnvironmentId = "env_gravity_galaxy",
                HostilePalette = new uint[] { 0x7CFFCB, 0xFF5FD2, 0xB4FF3A, 0xE8F4FF },
                SkyTop = 0x070618, SkyBottom = 0x24124F, Ground = 0x15103A, Accent = 0x9D7BFF, Fog = 0x2E1F66,
                ScrollSpeed = 2.0f, CoinReward = 320, UnlocksAircraftId = "nebula_voyager", EnemyHealthScale = 1.45f, BulletSpeedScale = 1.15f,
                Hazards = new[]
                {
                    Well(0f, 1.6f, 2.6f, 1.4f, 7f, 2.6f),
                    Hz.Portal(-2.6f, 0.8f, 2.6f, 5.8f, 1.0f, 1.4f, 8f),
                    Well(-3.0f, 2.0f, 2.2f, 1.3f, 8f, 2.6f, 0.7f)
                },
                BonusPickup = PickupKind.Magnet
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
