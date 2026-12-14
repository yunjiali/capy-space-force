using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 2 — Emerald Amazon
        //  Rainforest canopy, winding rivers and mossy ruins.
        //  Mechanics: moving vines (swinging in from the riverbanks), river currents that push the
        //  aircraft sideways, and telegraphed ambushes (pouncers that wobble before they dive).
        // =========================================================================================
        static partial void BuildWorld02()
        {
            const string W = "emerald_amazon";

            // A vine anchored on one riverbank (side -1 = left, +1 = right) that swings down across its half of the
            // field. It turns the whole time (warning included), so rate * (1.6 * telegraph + duration) is kept at or
            // below 1.65 rad: even with Easy's longer warning it stops well short of the bank, and the far half of the
            // field and the strip beside the bank are always safe.
            static ZoneSpawn SwingVine(float side, float y, float telegraph, float duration, float rate)
            {
                ZoneSpawn z = Hz.Rect(ZoneKind.VineSweep, side * Field.HalfW, y, 8.4f, 0.5f, telegraph, duration, -side * 0.5f);
                z.Spin = side * rate;
                return z;
            }

            // A vine that whips straight across the field through the aircraft's position (angle 0 = side to side).
            static ZoneSpawn VineLash(float angle, float telegraph, float duration)
            {
                return new ZoneSpawn { Kind = ZoneKind.VineSweep, AtPlayer = true, Width = 20f, Height = 0.7f, Radius = 10f, Angle = angle, Telegraph = telegraph, Duration = duration };
            }

            // A band of river current across the lower field (dir +1 pushes right, -1 pushes left).
            static ZoneSpawn River(float dir, float y, float height, float telegraph, float duration, float strength)
            {
                return Hz.Rect(ZoneKind.Current, 0f, y, Field.Width, height, telegraph, duration, 0f, 0f, 0f, strength, dir > 0f ? 0f : MathX.Pi);
            }

            Add(new EnemyDef
            {
                Id = "jungle_drone", Name = "Jungle Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 22f, Radius = 0.36f, Speed = 2.2f,
                Move = MoveKind.Sine, P0 = 0.8f, P1 = 2.2f, Xp = 1, Score = 110, MeshId = "drone_jungle", Colour = 0x43A047, ColourAccent = 0xFFEB3B,
                Emitters = new[]
                {
                    Pat.Aimed(3.9f).Rep(2, 0.22f).Look(BulletShape.Needle, 0).Every(2.5f, 0.9f),
                    Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Petal, 1).Tier(2).Every(3.6f, 2.2f)
                }
            });
            Add(new EnemyDef
            {
                Id = "toucan_raider", Name = "Toucan Raider", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 16f, Radius = 0.33f, Speed = 4.5f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 160, CoinChance = 0.3f, MeshId = "glider_toucan", Colour = 0x263238, ColourAccent = 0xFF7043,
                Emitters = new[] { Pat.Fan(2, 0.3f, 3.6f).Look(BulletShape.Needle, 0).Tier(1).Every(1.9f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "mech_crocodile", Name = "Mech Crocodile", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 125f, Radius = 0.52f, Speed = 1.7f,
                Move = MoveKind.Strafe, P0 = 5.3f, P1 = 2.5f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.4f, Xp = 3, Score = 480, MeshId = "croc_mech",
                Colour = 0x33691E, ColourAccent = 0xB0BEC5,
                Emitters = new[]
                {
                    Pat.Fan(5, 1.0f, 3.0f).Look(BulletShape.Diamond, 2).Every(2.6f, 1.2f),
                    Pat.Burst(6, 0.9f, 2.9f).Look(BulletShape.Orb, 3).Tier(1).Every(4.4f, 2.9f)
                }
            });
            Add(new EnemyDef
            {
                Id = "seed_launcher", Name = "Seed Launcher", Archetype = EnemyArchetype.MissileLauncher, WorldId = W, Health = 95f, Radius = 0.46f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 5.5f, P1 = 9f, Xp = 3, Score = 420, MeshId = "launcher_seed", Colour = 0x8D6E63, ColourAccent = 0xC6FF00,
                Emitters = new[]
                {
                    Pat.Homing(2, 2.5f, 1.5f, 1.5f).Look(BulletShape.Petal, 1).Every(3.2f, 1.3f),
                    Pat.Homing(3, 2.7f, 1.6f, 1.5f).Look(BulletShape.Petal, 1).Tier(2).Every(5.2f, 3.4f)
                }
            });
            Add(new EnemyDef
            {
                Id = "corrupted_snapvine", Name = "Corrupted Snapvine", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 70f, Radius = 0.42f, Speed = 0f,
                Move = MoveKind.Ground, Flags = EnemyFlags.Ground, Xp = 2, Score = 300, MeshId = "plant_snapvine", Colour = 0x6A1B9A, ColourAccent = 0x9CCC65,
                Emitters = new[] { Pat.Curved(4, 1.3f, 2.8f, 0.3f).Look(BulletShape.Petal, 1).Every(2.7f, 1.0f) },
                DeathPattern = Pat.Ring(6, 2.2f).Look(BulletShape.Petal, 1).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "canopy_lurker", Name = "Canopy Pouncer", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 34f, Radius = 0.38f, Speed = 2.5f,
                Move = MoveKind.Dive, P0 = 4.2f, Xp = 2, Score = 260, CoinChance = 0.15f, MeshId = "pouncer_canopy", Colour = 0xF9A825, ColourAccent = 0x3E2723,
                Emitters = new[] { Pat.Fan(3, 0.6f, 3.3f).Look(BulletShape.Needle, 0).Tier(1).Every(9f, 1.4f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "creeper_tangle", Name = "Thorny Creeper", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.52f, Speed = 2.2f, Move = MoveKind.Bounce,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "obstacle_creeper", Colour = 0x2E7D32, ColourAccent = 0x8BC34A
            });
            Add(new EnemyDef
            {
                Id = "corrupted_totem", Name = "Corrupted Totem", Archetype = EnemyArchetype.Generator, WorldId = W, Health = 55f, Radius = 0.46f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Destructible | EnemyFlags.Objective | EnemyFlags.NoContactDamage | EnemyFlags.Ground, Xp = 2, Score = 350, CoinChance = 0.7f, HeartChance = 0.05f,
                MeshId = "totem_corrupted", Colour = 0x78909C, ColourAccent = 0xE040FB
            });

            // ---- Mid-boss: Vine Serpent ---------------------------------------------------------------
            Add(new BossDef
            {
                Id = "vine_serpent", Name = "Vine Serpent", Title = "Coils of the Canopy", WorldId = W, IsFinal = false,
                IntroLine = "Sssso many oranges… and I do love a good ssssqueeze!", DefeatLine = "Oh, botheration. I've tied myssself in knotsss…",
                Description = "A serpent woven from living vines. It spits weaving thorn streams, lashes the riverbanks with its coils and calls pouncers down from the canopy.",
                Health = 9000f, Radius = 1.1f, HoverY = 4.9f, MeshId = "boss_vine_serpent", IntroStyle = "uncoil_from_canopy", SoundSet = "serpent",
                Colour = 0x2E7D32, ColourAccent = 0xAED581, ColourGlow = 0xF06292, CoinReward = 70, Score = 24000,
                Modules = new[]
                {
                    Turret("Rattle Tail", 1.6f, 0.5f, 0.42f, 0.10f, Pat.Curved(4, 1.2f, 2.8f, 0.3f).Look(BulletShape.Petal, 1).Every(3.8f, 2.4f)),
                    WeakPoint("Blossom Crest", 0f, -0.95f, 0.32f)
                },
                Phases = new[]
                {
                    Phase("Coiled in the Canopy", 0.56f, BossMoveKind.Sweep, 1.0f, null,
                        Attack("Thorn Spit", 0.8f, 2.0f, 1.5f, Pat.Fan(5, 0.9f, 3.3f).Rep(3, 0.5f).Look(BulletShape.Petal, 1)),
                        Attack("Serpentine Stream", 0.9f, 2.8f, 1.4f, Pat.Wave(3, 0.8f, 3.0f, 0.32f, 5f).Rep(5, 0.45f).Look(BulletShape.Orb, 0)),
                        Attack("Vine Lash", 1.0f, 3.4f, 1.5f, Pat.Aimed(4.2f, 3, 0.5f).Look(BulletShape.Needle, 0).Tier(1))
                            .Zones(SwingVine(-1f, -3f, 1.0f, 2.2f, 0.42f), SwingVine(1f, -3f, 1.0f, 2.2f, 0.42f)),
                        Attack("Seed Pods", 0.9f, 2.8f, 1.4f, Pat.Delayed(7, 2.6f, 5f, 1.0f, 3.6f, true).Look(BulletShape.Ring, 3)).Tier(1)),
                    Phase("Lashing Fury", 0.44f, BossMoveKind.FigureEight, 1.15f, "Sssstop wriggling about!",
                        Attack("Constrictor Rings", 1.0f, 4.2f, 1.6f, Pat.Rotating(10, 2.3f, 0.28f).Rep(3, 1.3f).Spun(0.2f).Look(BulletShape.Orb, 0)),
                        Attack("Ambush!", 0.9f, 2.4f, 1.8f).Summon("canopy_lurker", 3),
                        Attack("Whip Crack", 1.0f, 3.0f, 1.5f, Pat.Fan(3, 0.6f, 3.6f).Rep(2, 1.2f).Look(BulletShape.Needle, 0))
                            .Zones(VineLash(0f, 1.1f, 0.9f), VineLash(MathX.HalfPi, 1.9f, 0.9f)),
                        Attack("Thorn Storm", 0.9f, 3.4f, 1.4f, Pat.Rain(3, 2.7f, 12, 0.26f).Look(BulletShape.Petal, 1), Pat.Curved(6, 1.8f, 2.9f, 0.3f).Rep(2, 1.4f).Look(BulletShape.Diamond, 2).Tier(1)))
                }
            });

            // ---- Final boss: Titan Crocodile ----------------------------------------------------------
            Add(new BossDef
            {
                Id = "titan_crocodile", Name = "Titan Crocodile", Title = "Old Snapper of the Emerald River", WorldId = W, IsFinal = true,
                IntroLine = "CHOMP PROTOCOL ONLINE. WHO IS PADDLING IN MY RIVER?", DefeatLine = "SNAP… CRACKLE… YAWN. TIME FOR A VERY LONG NAP.",
                Description = "A colossal armoured crocodile with a cannon in its tail, a gatling beside its jaws and a seed mortar on its shoulder. It stalks whoever is below it — knock out its weapon modules to thin its broadsides.",
                Health = 17500f, Radius = 1.4f, HoverY = 4.7f, MeshId = "boss_titan_crocodile", IntroStyle = "surface_from_river", SoundSet = "reptile_mech",
                Colour = 0x33691E, ColourAccent = 0x90A4AE, ColourGlow = 0xC6FF00, CoinReward = 130, Score = 55000,
                Modules = new[]
                {
                    Turret("Jaw Gatling", -0.95f, -1.0f, 0.5f, 0.10f, Pat.Line(2, 3.4f).Look(BulletShape.Needle, 0).Every(3.2f, 2.0f)),
                    Turret("Seed Mortar", 0.95f, -1.0f, 0.5f, 0.10f, Pat.Homing(2, 2.4f, 1.4f, 1.4f).Look(BulletShape.Petal, 1).Every(4.4f, 3.4f)),
                    Turret("Tail Cannon", 1.9f, 0.45f, 0.5f, 0.04f, Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Diamond, 2).Every(3.6f, 2.6f)),
                    WeakPoint("Open Jaws", 0f, -1.25f, 0.58f)
                },
                Phases = new[]
                {
                    Phase("River Prowl", 0.36f, BossMoveKind.Chase, 0.6f, null,
                        Attack("Jaw Snap", 0.8f, 2.2f, 1.5f, Pat.Fan(7, 1.5f, 3.0f).Rep(2, 0.7f).Look(BulletShape.Diamond, 2)),
                        Attack("Broadside", 0.9f, 2.6f, 1.4f, Pat.Line(3, 3.3f).Rep(3, 0.7f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("River Surge", 1.0f, 4.0f, 1.5f, Pat.Wall(2.4f, 3, 1.25f, 1, 1.9f).Look(BulletShape.Bubble, 3))
                            .Zones(River(1f, -4.5f, 7f, 1.0f, 4.0f, 1.3f)),
                        Attack("Mud Mortars", 0.9f, 3.0f, 1.4f, Pat.Delayed(10, 5.6f, 4.5f, 1.2f, 3.0f, false).Look(BulletShape.Ring, 3)).Tier(1)),
                    Phase("Barrel Roll", 0.34f, BossMoveKind.Still, 1.0f, "ROLL MODE. HOLD ON TO YOUR HATS.",
                        Attack("Barrel Roll", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 26, 0.12f, 0.21f, 2.8f).Look(BulletShape.Orb, 3)),
                        Attack("Hatchling Patrol", 0.8f, 2.0f, 1.8f).Summon("jungle_drone", 4),
                        Attack("Tail Thrash", 1.0f, 3.2f, 1.5f, Pat.Ring(8, 2.3f).Rep(2, 1.3f).Spun(0.39f).Look(BulletShape.Diamond, 2)).Modules()
                            .Zones(Hz.Barrier(1, 1.3f, 4.6f, 0.6f, 1.2f, 1.0f, 2.8f)),
                        Attack("Swamp Gas", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Bubble, 3)).Tier(2)),
                    Phase("Titan Unleashed", 0.30f, BossMoveKind.Chase, 1.2f, "TITAN MODE. NOW I AM PROPERLY CROSS.",
                        Attack("Chomp Chase", 0.9f, 3.0f, 1.5f, Pat.Fan(5, 1.1f, 3.4f).Rep(4, 0.7f).Look(BulletShape.Diamond, 2)),
                        Attack("Twin Whirl", 0.9f, 3.6f, 1.5f, Pat.DoubleSpiral(2, 28, 0.12f, 0.19f, 2.7f).Look(BulletShape.Orb, 3)),
                        Attack("Flood Tide", 1.1f, 4.4f, 1.6f, Pat.Rain(3, 2.8f, 12, 0.3f).Look(BulletShape.Bubble, 3))
                            .Zones(River(-1f, -4.5f, 7f, 1.0f, 2.2f, 1.4f), River(1f, -4.5f, 7f, 3.2f, 2.2f, 1.4f)),
                        Attack("Full Broadside", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.25f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Line(2, 3.6f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Modules().Tier(1))
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the canopy. One family at a time; the first vine swings in with plenty of warning.
            s.At(2.5f).Wave("jungle_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("jungle_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("toucan_raider", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(12f).Wave("corrupted_totem", Formation.Line, 2, 0f, 4.4f);
            s.At(14f).Wave("jungle_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(16f).Wave("jungle_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(18f).Zone(SwingVine(-1f, -3f, 1.2f, 2.0f, 0.42f));
            s.At(20f).Wave("toucan_raider", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(22f).Rescue(2f);
            s.At(24f).Wave("corrupted_snapvine", Formation.Line, 3, 0f, 3f);
            s.At(26f).Wave("jungle_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(30f).Wave("canopy_lurker", Formation.Line, 3, 0f, 2.6f);
            s.At(33f).Wave("seed_launcher", Formation.Line, 2, 0f, 4.4f);
            s.At(35f).Zone(SwingVine(1f, -3f, 1.2f, 2.0f, 0.42f));
            s.At(37f).Wave("toucan_raider", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(40f).Wave("corrupted_totem", Formation.Line, 2, 0f, 5f);
            s.At(42f).Wave("jungle_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(45f).Wave("mech_crocodile", Formation.Line, 2, 0f, 4f);
            s.At(47f).Wave("creeper_tangle", Formation.Line, 2, 0f, 4.5f);
            s.At(48f).Pickup(PickupKind.ZenOrange, -1.5f);
            // ---- Act 2: the river. Currents drag the aircraft sideways while mixed squads cross the water.
            s.At(50f).Zone(River(1f, -4.5f, 7f, 1.6f, 10f, 1.4f));
            s.At(51f).Wave("mech_crocodile", Formation.Line, 2, 0f, 4.6f);
            s.At(53f).Wave("toucan_raider", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(56f).Rescue(-2.4f);
            s.At(58f).Wave("jungle_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(62f).Wave("seed_launcher", Formation.Line, 2, 0f, 5f);
            s.At(64f).Zone(River(-1f, -4.5f, 7f, 1.6f, 10f, 1.4f));
            s.At(65f).Wave("creeper_tangle", Formation.Line, 2, 0f, 5f);
            s.At(67f).Wave("canopy_lurker", Formation.Pincer, 4, 0f, 1f, 0.5f, 3f);
            s.At(70f).Wave("jungle_drone", Formation.V, 7, 0f, 1.1f);
            s.At(73f).Elite("mech_crocodile", 0f);
            s.At(75f).Wave("toucan_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(78f).Wave("corrupted_totem", Formation.Line, 2, 0f, 4f);
            s.At(79f).Zone(SwingVine(-1f, -2.5f, 1.2f, 2.0f, 0.42f));
            s.At(81f).Wave("jungle_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(85f).Rescue(0.5f);
            s.At(87f).Wave("corrupted_snapvine", Formation.Line, 3, 0f, 2.8f);
            s.At(89f).Wave("mech_crocodile", Formation.Line, 2, 0f, 5.6f);
            s.At(92f).Wave("canopy_lurker", Formation.Line, 4, 0f, 2.2f);
            s.At(94f).Zone(SwingVine(1f, -2.5f, 1.2f, 2.0f, 0.42f));
            s.At(96f).Wave("seed_launcher", Formation.Line, 3, 0f, 3f);
            s.At(98f).Wave("jungle_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.Tiers(2);
            s.At(100f).Wave("canopy_lurker", Formation.Pincer, 4, 0f, 1f, 0.4f, 3.4f);
            s.AllTiers();
            s.At(102f).Wave("toucan_raider", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(104f).Wave("jungle_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(107f).Wave("mech_crocodile", Formation.Line, 2, 0f, 4.4f);
            s.At(109f).Zone(River(1f, -4.5f, 7f, 1.6f, 8f, 1.5f));
            s.At(110f).Wave("jungle_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(113f).Wave("seed_launcher", Formation.Line, 2, 0f, 5.2f);
            s.At(115f).Wave("toucan_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(118f).Wave("corrupted_snapvine", Formation.Line, 3, 0f, 3f);
            s.At(120f).Wave("canopy_lurker", Formation.Line, 4, 0f, 2.4f);
            s.At(123f).Wave("jungle_drone", Formation.V, 9, 0f, 1.0f);
            s.At(129f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the ruins. Vines and currents together, denser mixes and two elites.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("jungle_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("mech_crocodile", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(River(1f, -4.5f, 7f, 1.4f, 9f, 1.6f));
            s.Wait(1f).Wave("creeper_tangle", Formation.Line, 3, 0f, 3f);
            s.Wait(1f).Wave("toucan_raider", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("seed_launcher", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("jungle_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("jungle_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("corrupted_snapvine", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Zone(SwingVine(-1f, -3f, 1.0f, 1.6f, 0.5f));
            s.Wait(2f).Elite("seed_launcher", 0f);
            s.Wait(1f).Wave("canopy_lurker", Formation.Pincer, 6, 0f, 1f, 0.4f, 3.2f);
            s.Wait(3f).Wave("corrupted_totem", Formation.Line, 3, 0f, 2.6f);
            s.Wait(1f).Wave("mech_crocodile", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("jungle_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(River(-1f, -4.5f, 7f, 1.4f, 9f, 1.6f));
            s.Wait(2f).Wave("seed_launcher", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("creeper_tangle", Formation.Line, 2, 0f, 2.5f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("jungle_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("toucan_raider", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(1f).Zone(SwingVine(1f, -3f, 1.0f, 1.6f, 0.5f));
            s.Wait(1f).Wave("mech_crocodile", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("corrupted_snapvine", Formation.Line, 3, 0f, 2.4f);
            s.Tiers(2);
            s.Wait(1f).Wave("seed_launcher", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.4f);
            s.AllTiers();
            s.Wait(3f).Rescue(0.8f);
            s.Wait(1f).Elite("mech_crocodile", -1.5f);
            s.Wait(1f).Wave("toucan_raider", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(3f).Wave("canopy_lurker", Formation.Line, 5, 0f, 1.8f);
            s.Wait(1f).Wave("jungle_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Zone(SwingVine(-1f, -2.5f, 1.0f, 1.6f, 0.5f));
            s.Wait(1f).Wave("seed_launcher", Formation.Line, 3, 0f, 3.2f);
            s.Wait(2f).Wave("toucan_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3f).Wave("mech_crocodile", Formation.Line, 2, 0f, 4.2f);
            s.Wait(1f).Wave("jungle_drone", Formation.Staggered, 10, 0f, 1.1f, 0.35f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Emerald Amazon", Subtitle = "Where the river remembers",
                Description = "A steaming rainforest of winding rivers and mossy ruins — where the vines have started moving by themselves and something enormous is snapping about in the shallows.",
                EnemyIds = new[] { "jungle_drone", "toucan_raider", "mech_crocodile", "seed_launcher", "corrupted_snapvine", "canopy_lurker", "creeper_tangle", "corrupted_totem" },
                MidBossId = "vine_serpent", FinalBossId = "titan_crocodile",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 5f, "Rescue 5 jungle friends"),
                    Obj(ObjectiveKind.DestroyTargets, 6f, "Topple 6 corrupted totems"),
                    Obj(ObjectiveKind.GrazeCount, 25f, "Graze 25 bullets without losing your calm")
                },
                Story = new[]
                {
                    "Bao: The Emerald Amazon! Mind the vines, everyone — they never used to move like that.",
                    "Clover: Something long and leafy is coiling in the canopy. I don't think it wants to be friends.",
                    "Clementine: The second fragment is inside that giant crocodile. Stay calm — and mind the teeth!"
                },
                MechanicNotes = new[]
                {
                    "Vines swing in from the riverbanks. Watch for the warning and move out of their arc.",
                    "River currents push your aircraft sideways — steer against them or climb above the water.",
                    "Canopy pouncers wobble before they dive. Side-step when they start to shake."
                },
                FragmentName = "Fragment of Growth", MusicId = "music_emerald_amazon", EnvironmentId = "env_emerald_amazon",
                HostilePalette = new uint[] { 0xFF2E93, 0xA44CFF, 0x3FB8FF, 0xF8F8F8 },
                SkyTop = 0x1F7A5C, SkyBottom = 0x9BE7C4, Ground = 0x1B6B3A, Accent = 0x7BD44A, Fog = 0xD8F5E3,
                ScrollSpeed = 2.3f, CoinReward = 140, UnlocksAircraftId = "bamboo_storm", EnemyHealthScale = 1.05f, BulletSpeedScale = 1f,
                Hazards = new[]
                {
                    River(1f, -4.5f, 7f, 1.4f, 6f, 1.5f),
                    SwingVine(-1f, -3f, 1.2f, 2.0f, 0.42f),
                    SwingVine(1f, -3f, 1.2f, 2.0f, 0.42f)
                },
                BonusPickup = PickupKind.Heart
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
