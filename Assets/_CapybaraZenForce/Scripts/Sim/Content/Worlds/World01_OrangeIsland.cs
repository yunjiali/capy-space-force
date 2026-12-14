using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 1 — Orange Island
        //  Tropical island, orange groves, waterfalls and capybara villages.
        //  Mechanics: rescue stranded animals; moving tropical obstacles (drifting logs).
        // =========================================================================================
        private static void BuildWorld01()
        {
            const string W = "orange_island";

            Add(new EnemyDef
            {
                Id = "fruit_drone", Name = "Fruit Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 22f, Radius = 0.36f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 0.7f, P1 = 2.1f, Xp = 1, Score = 100, MeshId = "drone_fruit", Colour = 0xE94F64, ColourAccent = 0xFFE082,
                Emitters = new[] { Pat.Aimed(3.9f).Rep(2, 0.22f).Look(BulletShape.Needle, 0).Every(2.6f, 0.9f) }
            });
            Add(new EnemyDef
            {
                Id = "orange_thief", Name = "Orange Thief", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 16f, Radius = 0.33f, Speed = 4.4f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 150, CoinChance = 0.3f, MeshId = "thief_glider", Colour = 0x7E57C2, ColourAccent = 0xFFB74D,
                Emitters = new[] { Pat.Fan(2, 0.3f, 3.6f).Look(BulletShape.Needle, 1).Tier(1).Every(1.9f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "coconut_robot", Name = "Coconut Robot", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 150f, Radius = 0.5f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 4.8f, P1 = 8f, Xp = 3, Score = 400, MeshId = "robot_coconut", Colour = 0x8D6E63, ColourAccent = 0x80DEEA,
                Emitters = new[] { Pat.Fan(5, 0.9f, 2.9f).Look(BulletShape.Orb, 1).Every(2.4f, 1.2f), Pat.Ring(10, 2.1f).Look(BulletShape.Orb, 3).Tier(1).Every(4.4f, 3f) },
                DeathPattern = Pat.Ring(8, 2.4f).Look(BulletShape.Orb, 1).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "mech_crab", Name = "Mechanical Crab", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 110f, Radius = 0.48f, Speed = 1.8f,
                Move = MoveKind.Strafe, P0 = 5.4f, P1 = 2.4f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.45f, Xp = 3, Score = 450, MeshId = "crab_mech",
                Colour = 0xD84315, ColourAccent = 0xB0BEC5,
                Emitters = new[] { Pat.Alternating(5, 1.3f, 2.8f, 2, 0.4f).Look(BulletShape.Diamond, 2).Every(2.5f, 1.2f) }
            });
            Add(new EnemyDef
            {
                Id = "palm_turret", Name = "Palm Turret", Archetype = EnemyArchetype.Turret, WorldId = W, Health = 80f, Radius = 0.42f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Ground, Xp = 2, Score = 300, MeshId = "turret_palm", Colour = 0x5D9C59, ColourAccent = 0xFF7043,
                Emitters = new[] { Pat.Aimed(4.2f, 3, 0.16f).Look(BulletShape.Needle, 0).Every(2.2f, 1.0f) }
            });
            Add(new EnemyDef
            {
                Id = "drift_log", Name = "Drifting Log", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.55f, Speed = 1.5f, Move = MoveKind.Drift, P0 = 1.1f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "obstacle_log", Colour = 0x795548, ColourAccent = 0xA1887F
            });
            Add(new EnemyDef
            {
                Id = "orange_crate", Name = "Stolen Orange Crate", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 40f, Radius = 0.45f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Destructible | EnemyFlags.NoContactDamage | EnemyFlags.Ground, Xp = 2, Score = 200, CoinChance = 0.9f, HeartChance = 0.04f,
                MeshId = "crate_orange", Colour = 0xFFA726, ColourAccent = 0x8D6E63
            });

            // ---- Mid-boss: Coconut Crusher -----------------------------------------------------------
            Add(new BossDef
            {
                Id = "coconut_crusher", Name = "Coconut Crusher", Title = "Terror of the Tide Pools", WorldId = W, IsFinal = false,
                IntroLine = "Snip snap! These oranges are MINE!", DefeatLine = "My claws… my beautiful claws…",
                Description = "A giant coconut crab with rotating claws and a taste for explosive fruit.",
                Health = 9000f, Radius = 1.15f, HoverY = 4.9f, MeshId = "boss_coconut_crusher", IntroStyle = "burrow_up", SoundSet = "crab",
                Colour = 0xC2552D, ColourAccent = 0x8D6E63, ColourGlow = 0xFFCC80, CoinReward = 60, Score = 20000,
                Modules = new[]
                {
                    Turret("Left Claw", -1.55f, -0.35f, 0.5f, 0.11f, Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Diamond, 2).Every(3.6f, 2f)),
                    Turret("Right Claw", 1.55f, -0.35f, 0.5f, 0.11f, Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Diamond, 2).Every(3.6f, 3.8f))
                },
                Phases = new[]
                {
                    Phase("Snapping Claws", 0.58f, BossMoveKind.Sweep, 1.1f, null,
                        Attack("Claw Snap", 0.8f, 2.0f, 1.5f, Pat.Fan(5, 0.9f, 3.3f).Rep(3, 0.5f).Look(BulletShape.Diamond, 2)),
                        Attack("Fruit Toss", 0.9f, 2.6f, 1.5f, Pat.Delayed(8, 2.4f, 5f, 1.0f, 3.6f, true).Look(BulletShape.Bubble, 1)),
                        Attack("Rolling Coconuts", 0.9f, 3.6f, 1.4f, Pat.Wall(2.4f, 3, 1.15f, 1, 1.8f).Look(BulletShape.Orb, 3)).Tier(1)),
                    Phase("Whirling Fury", 0.42f, BossMoveKind.Hover, 1.3f, "Now I'm REALLY cracking!",
                        Attack("Rotating Claws", 1.0f, 5.2f, 1.6f, Pat.Ring(10, 2.3f).Rep(4, 1.2f).Spun(0.16f).Look(BulletShape.Orb, 1))
                            .Zones(Hz.Barrier(2, 1.5f, 3.6f, 0.5f, 1.0f, 1.0f, 5f)),
                        Attack("Crab Rush", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Fruit Storm", 0.9f, 3.4f, 1.4f, Pat.Rain(3, 2.7f, 12, 0.26f).Look(BulletShape.Bubble, 1), Pat.Aimed(4.4f, 3, 0.5f).Look(BulletShape.Needle, 0).Tier(1)))
                }
            });

            // ---- Final boss: Orange Devourer ----------------------------------------------------------
            Add(new BossDef
            {
                Id = "orange_devourer", Name = "Orange Devourer", Title = "The Great Harvester", WorldId = W, IsFinal = true,
                IntroLine = "HARVEST PROTOCOL ENGAGED. ALL ORANGES WILL BE JUICED.", DefeatLine = "ERROR… JUICE TANK… EMPTY…",
                Description = "A towering harvester robot that transforms as it takes damage: harvester, shredder, and finally an open, ravenous core.",
                Health = 22000f, Radius = 1.35f, HoverY = 4.7f, MeshId = "boss_orange_devourer", IntroStyle = "descend_unfold", SoundSet = "machine",
                Colour = 0x607D8B, ColourAccent = 0xFF8F00, ColourGlow = 0xFFE082, CoinReward = 120, Score = 50000,
                Modules = new[]
                {
                    Turret("Left Thresher", -1.75f, -0.2f, 0.48f, 0.09f, Pat.Fan(3, 0.45f, 3.3f).Look(BulletShape.Needle, 0).Every(3.2f, 2.2f)),
                    Turret("Right Thresher", 1.75f, -0.2f, 0.48f, 0.09f, Pat.Fan(3, 0.45f, 3.3f).Look(BulletShape.Needle, 0).Every(3.2f, 3.8f)),
                    WeakPoint("Juice Tank", 0f, -1.05f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Harvester", 0.36f, BossMoveKind.Sweep, 1.0f, null,
                        Attack("Seed Spray", 0.8f, 2.2f, 1.5f, Pat.Fan(7, 1.6f, 3.0f).Rep(2, 0.7f).Look(BulletShape.Petal, 2)),
                        Attack("Thresher Lines", 0.9f, 2.6f, 1.4f, Pat.Line(3, 3.4f).Rep(3, 0.7f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("Harvest Beam", 1.0f, 2.4f, 1.6f, Pat.Laser(0.7f, 1.5f)),
                        Attack("Orange Mines", 0.9f, 3.0f, 1.4f, Pat.Delayed(10, 5.6f, 4.5f, 1.2f, 3.0f, false).Look(BulletShape.Ring, 1)).Tier(1)),
                    Phase("Shredder", 0.34f, BossMoveKind.FigureEight, 1.1f, "SHREDDER MODE. RESISTANCE IS PULP.",
                        Attack("Spiral Pulp", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 26, 0.12f, 0.21f, 2.8f).Look(BulletShape.Orb, 1)),
                        Attack("Drone Harvest", 0.8f, 2.0f, 1.8f).Summon("fruit_drone", 4),
                        Attack("Juice Wave", 1.1f, 3.6f, 1.5f).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Crossfire", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Square, 3)).Tier(2)),
                    Phase("Devourer", 0.30f, BossMoveKind.Chase, 0.9f, "CORE EXPOSED. DEVOUR. EVERYTHING.",
                        Attack("Twin Pulp Spiral", 0.9f, 3.6f, 1.5f, Pat.DoubleSpiral(2, 28, 0.12f, 0.19f, 2.7f).Look(BulletShape.Orb, 1)),
                        Attack("Devour", 1.1f, 4.0f, 1.6f, Pat.Ring(12, 2.3f).Rep(3, 1.2f).Spun(0.26f).Look(BulletShape.Diamond, 2))
                            .Zones(Hz.Circle(ZoneKind.GravityWell, 0f, 2.2f, 3.4f, 1.1f, 3.6f, 2.2f)),
                        Attack("Seed Rain", 0.8f, 3.2f, 1.4f, Pat.Rain(3, 2.8f, 12, 0.24f).Look(BulletShape.Petal, 2)),
                        Attack("Final Harvest", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.8f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(1))
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the groves. Gentle introductions, one enemy family at a time.
            s.At(2.5f).Wave("fruit_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("fruit_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("orange_thief", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(12f).Wave("orange_crate", Formation.Line, 3, 0f, 2.4f);
            s.At(14f).Wave("fruit_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(16f).Wave("fruit_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(20f).Wave("orange_thief", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(22f).Rescue(-2f);
            s.At(24f).Wave("coconut_robot", Formation.Line, 2, 0f, 4.4f);
            s.At(26f).Wave("fruit_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(31f).Wave("orange_thief", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(34f).Wave("palm_turret", Formation.Line, 3, 0f, 3f);
            s.At(36f).Wave("drift_log", Formation.Line, 2, 0f, 4f, 0.8f, 1f);
            s.At(38f).Wave("fruit_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(43f).Wave("mech_crab", Formation.Line, 2, 0f, 4f);
            s.At(45f).Wave("fruit_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(48f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the river. Mixed squads and the first cross-fire.
            s.At(50f).Wave("coconut_robot", Formation.Line, 3, 0f, 2.9f);
            s.At(52f).Wave("orange_thief", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(55f).Rescue(2.4f);
            s.At(57f).Wave("fruit_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(62f).Wave("drift_log", Formation.Line, 3, 0f, 2.8f, 0.7f, -1f);
            s.At(63f).Wave("palm_turret", Formation.Line, 2, 0f, 6f);
            s.At(65f).Wave("mech_crab", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(68f).Wave("fruit_drone", Formation.V, 7, 0f, 1.1f);
            s.At(72f).Elite("coconut_robot", 0f);
            s.At(74f).Wave("orange_thief", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(78f).Wave("orange_crate", Formation.Line, 2, 0f, 5f);
            s.At(80f).Wave("fruit_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(84f).Rescue(-0.5f);
            s.At(86f).Wave("coconut_robot", Formation.V, 3, 0f, 2.4f);
            s.At(88f).Wave("mech_crab", Formation.Line, 2, 0f, 5.6f);
            s.At(92f).Wave("orange_thief", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(95f).Wave("palm_turret", Formation.Line, 3, 0f, 3f);
            s.At(97f).Wave("fruit_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(102f).Wave("coconut_robot", Formation.Line, 2, 0f, 5f);
            s.At(103f).Wave("fruit_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(109f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the waterfalls. Denser mixes, logs in the lanes, two elites.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("fruit_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("mech_crab", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("drift_log", Formation.Line, 3, 0f, 3f, 0.6f, 1f);
            s.Wait(1f).Wave("orange_thief", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("coconut_robot", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("fruit_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("fruit_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("palm_turret", Formation.Line, 4, 0f, 2.2f);
            s.Wait(3f).Elite("mech_crab", 0f);
            s.Wait(1f).Wave("orange_thief", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3f).Wave("orange_crate", Formation.Line, 3, 0f, 2.6f);
            s.Wait(1f).Wave("coconut_robot", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("fruit_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(4f).Wave("mech_crab", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("drift_log", Formation.Line, 2, 0f, 2.5f, 0.8f, -1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("fruit_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("orange_thief", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(2f).Wave("coconut_robot", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("palm_turret", Formation.Line, 3, 0f, 2.4f);
            s.Wait(4f).Rescue(0.8f);
            s.Wait(1f).Elite("coconut_robot", -1.5f);
            s.Wait(1f).Wave("orange_thief", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(3f).Wave("fruit_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("mech_crab", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Orange Island", Subtitle = "Where it all began",
                Description = "Sunny groves, tumbling waterfalls and capybara villages — and a robot harvester helping itself to every orange in sight.",
                EnemyIds = new[] { "fruit_drone", "orange_thief", "coconut_robot", "mech_crab", "palm_turret", "drift_log", "orange_crate" },
                MidBossId = "coconut_crusher", FinalBossId = "orange_devourer",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 4f, "Rescue 4 stranded friends"),
                    Obj(ObjectiveKind.NoDamage, 3f, "Lose no more than 3 hearts"),
                    Obj(ObjectiveKind.KillPercent, 75f, "Defeat 75 % of the raiders")
                },
                Story = new[]
                {
                    "Clementine: Raiders over the orange groves! Squadron, scramble — and stay calm.",
                    "Bao: Something big is snapping about in the tide pools…",
                    "Clementine: That harvester has the first fragment of the Great Zen Orange. Let's get it back!"
                },
                MechanicNotes = new[] { "Shoot open rescue pods to free stranded animals.", "Drifting logs block shots and bump aircraft — fly around them." },
                FragmentName = "Fragment of Zest", MusicId = "music_orange_island", EnvironmentId = "env_orange_island",
                HostilePalette = new uint[] { 0xFF3D81, 0xB04DFF, 0x35D6FF, 0xF2F2F2 },
                SkyTop = 0x4FC3F7, SkyBottom = 0xB3E5FC, Ground = 0x2E9E6B, Accent = 0xFF9A1F, Fog = 0xC8F1FF,
                ScrollSpeed = 2.2f, CoinReward = 120, UnlocksAircraftId = "coconut_bomber", EnemyHealthScale = 1f, BulletSpeedScale = 1f,
                Hazards = new[] { Hz.Rect(ZoneKind.Current, 0f, 2f, Field.Width, 3f, 1.2f, 5f, 0f, 0f, 0f, 1.6f) },
                BonusPickup = PickupKind.ZenOrange
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
