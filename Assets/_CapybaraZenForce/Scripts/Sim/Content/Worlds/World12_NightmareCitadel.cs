using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 12 — Nightmare Citadel
        //  A grand dark-fantasy fortress: dramatic, never frightening.
        //  Mechanics: multi-element arenas (fire, frost, storm and shadow together), rotating
        //  barriers, combined patterns and Zen challenges.
        //  Bullet language: Flame + palette 0 = fire, Shard + palette 1 = frost (chills, costs no
        //  heart), Bolt + palette 2 = storm, Skull + palette 3 = shadow. Diamond + palette 2 is a
        //  heavy shot that gravity wells bend.
        // =========================================================================================
        static partial void BuildWorld12()
        {
            const string W = "nightmare_citadel";
            const float Down = -MathX.Pi * 0.5f;

            // Half a wall of fire or frost that scrolls down the field: the other half is always open.
            ZoneSpawn HalfWall(ZoneKind kind, float side, float telegraph, float duration)
                => Hz.Rect(kind, 2.5f * side, 9.4f, 4.0f, 0.5f, telegraph, duration, 0f, 0f, -1.5f);

            Add(new EnemyDef
            {
                Id = "gloom_drone", Name = "Gloom Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 22f, Radius = 0.36f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 0.8f, P1 = 2.1f, Xp = 1, Score = 130, MeshId = "drone_gloom", Colour = 0x3A2F5B, ColourAccent = 0xD6B0FF,
                Emitters = new[] { Pat.Aimed(3.5f).Rep(2, 0.26f).Look(BulletShape.Skull, 3).Every(2.7f, 1.0f), Pat.Fan(3, 0.6f, 2.9f).Look(BulletShape.Skull, 3).Tier(1).Every(2.7f, 2.3f) }
            });
            Add(new EnemyDef
            {
                Id = "umbra_dart", Name = "Umbra Dart", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 16f, Radius = 0.32f, Speed = 2.7f,
                Move = MoveKind.Dive, P0 = 3.8f, Xp = 1, Score = 170, CoinChance = 0.25f, MeshId = "dart_umbra", Colour = 0x241B3D, ColourAccent = 0xFF3B5C,
                Emitters = new[] { Pat.Fan(2, 0.3f, 3.2f).Look(BulletShape.Needle, 0).Tier(1).Every(2.2f, 0.6f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "nightmare_knight", Name = "Nightmare Knight", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 125f, Radius = 0.5f, Speed = 1.7f,
                Move = MoveKind.Strafe, P0 = 5.3f, P1 = 2.4f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.45f, Xp = 3, Score = 500, MeshId = "knight_nightmare",
                Colour = 0x4A4063, ColourAccent = 0xFF3B5C,
                Emitters = new[] { Pat.Fan(5, 1.2f, 2.7f).Rep(2, 0.5f).Look(BulletShape.Flame, 0).Every(2.8f, 1.2f), Pat.Aimed(3.5f, 2, 0.3f).Look(BulletShape.Needle, 0).Tier(1).Every(2.8f, 2.6f) },
                DeathPattern = Pat.Ring(8, 2.2f).Look(BulletShape.Flame, 0).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "corrupted_guardian", Name = "Corrupted Guardian", Archetype = EnemyArchetype.BeamEmitter, WorldId = W, Health = 140f, Radius = 0.54f, Speed = 1.5f,
                Move = MoveKind.EnterHover, P0 = 5.0f, P1 = 9f, Xp = 3, Score = 520, MeshId = "guardian_corrupted", Colour = 0x5C6E8F, ColourAccent = 0x6FE9FF,
                Emitters = new[]
                {
                    Pat.Laser(0.45f, 1.1f, 0f, true).Look(BulletShape.Orb, 1).Every(4.6f, 1.8f),
                    Pat.Ring(10, 2.1f).Chilling().Look(BulletShape.Shard, 1).Every(4.6f, 3.9f)
                }
            });
            Add(new EnemyDef
            {
                Id = "midnight_banner", Name = "Midnight Banner", Archetype = EnemyArchetype.ShieldGenerator, WorldId = W, Health = 55f, Radius = 0.4f, Speed = 1.6f,
                Move = MoveKind.Orbit, P0 = 1.0f, P1 = 1.3f, Flags = EnemyFlags.Shielded, ShieldRadius = 2.4f, Xp = 2, Score = 360, CoinChance = 0.3f, MeshId = "banner_midnight",
                Colour = 0x2B2350, ColourAccent = 0xF4FF7A,
                Emitters = new[] { Pat.Aimed(3.0f).Look(BulletShape.Bolt, 2).Tier(1).Every(3.2f, 2.0f) }
            });
            // Remixed elites: tougher, citadel-forged takes on the carrier and the sniper.
            Add(new EnemyDef
            {
                Id = "dread_carrier", Name = "Dread Carrier", Archetype = EnemyArchetype.Carrier, WorldId = W, Health = 150f, Radius = 0.58f, Speed = 1.4f,
                Move = MoveKind.Chase, P0 = 5.6f, P2 = 14f, Xp = 4, Score = 650, CoinChance = 0.4f, MeshId = "carrier_dread", Colour = 0x372A4F, ColourAccent = 0xD6B0FF,
                CarrierSpawnId = "gloom_drone", CarrierInterval = 3.2f, CarrierMax = 3,
                Emitters = new[] { Pat.Ring(8, 2.0f).Look(BulletShape.Skull, 3).Every(3.8f, 2.4f) }
            });
            Add(new EnemyDef
            {
                Id = "phantom_marksman", Name = "Phantom Marksman", Archetype = EnemyArchetype.Sniper, WorldId = W, Health = 50f, Radius = 0.38f, Speed = 1.7f,
                Move = MoveKind.Teleport, P1 = 3.0f, P2 = 11f, Flags = EnemyFlags.Stealth, Xp = 2, Score = 380, MeshId = "marksman_phantom", Colour = 0x8E86B5, ColourAccent = 0xF4FF7A,
                Emitters = new[] { Pat.Aimed(4.7f).Tele(0.5f).Look(BulletShape.Bolt, 2).Every(2.6f, 1.6f), Pat.Aimed(4.3f, 3, 0.16f).Tele(0.5f).Look(BulletShape.Bolt, 2).Tier(2).Every(5.2f, 3.4f) }
            });
            Add(new EnemyDef
            {
                Id = "nightmare_seal", Name = "Nightmare Seal", Archetype = EnemyArchetype.Generator, WorldId = W, Health = 90f, Radius = 0.46f, Speed = 1.8f,
                Move = MoveKind.EnterHover, P0 = 5.6f, P1 = 9f, Flags = EnemyFlags.Objective | EnemyFlags.NoContactDamage | EnemyFlags.PullImmune, Xp = 3, Score = 650,
                CoinChance = 0.6f, HeartChance = 0.06f, MeshId = "seal_nightmare", Colour = 0x6A4FB3, ColourAccent = 0xFF3B5C,
                Emitters = new[] { Pat.Ring(6, 1.9f).Look(BulletShape.Skull, 3).Tier(1).Every(3.6f, 2.2f) }
            });

            // ---- Mid-boss: The Midnight Emperor ----------------------------------------------------------
            // He rules by mixing the elements: fire from the sceptre, frost from the orb, storm and shadow from the throne.
            Add(new BossDef
            {
                Id = "midnight_emperor", Name = "The Midnight Emperor", Title = "Lord of the Long Night", WorldId = W, IsFinal = false,
                IntroLine = "Kneel, little pilots. It is always midnight here.", DefeatLine = "Is that… the dawn? How very… inconvenient…",
                Description = "The citadel's gatekeeper, wielding a sceptre of embers and an orb of frost. He never uses one element when two will do.",
                Health = 5000f, Radius = 1.1f, HoverY = 4.2f, MeshId = "boss_midnight_emperor", IntroStyle = "throne_descent", SoundSet = "emperor",
                Colour = 0x2E2459, ColourAccent = 0xF4FF7A, ColourGlow = 0xFF3B5C, CoinReward = 90, Score = 30000,
                Modules = new[]
                {
                    Turret("Ember Sceptre", -1.4f, -0.25f, 0.36f, 0.07f, Pat.Fan(3, 0.5f, 2.9f).Look(BulletShape.Flame, 0).Every(3.6f, 2.0f)),
                    Turret("Frost Orb", 1.4f, -0.25f, 0.36f, 0.07f, Pat.Aimed(2.8f, 2, 0.4f).Chilling().Look(BulletShape.Shard, 1).Every(3.6f, 3.8f)),
                    WeakPoint("Shadow Heart", 0f, -0.8f, 0.32f)
                },
                Phases = new[]
                {
                    Phase("Court of Embers and Frost", 0.5f, BossMoveKind.Sweep, 0.9f, null,
                        Attack("Ember Decree", 0.8f, 2.8f, 1.5f, Pat.Fan(7, 1.6f, 2.8f).Rep(3, 0.7f).Look(BulletShape.Flame, 0), Pat.Ring(10, 2.0f).Tele(1.0f).Chilling().Look(BulletShape.Shard, 1).Tier(1)),
                        Attack("Frost Edict", 0.9f, 2.8f, 1.5f, Pat.Ring(12, 2.2f).Rep(2, 1.0f).Spun(0.2f).Chilling().Look(BulletShape.Shard, 1), Pat.Aimed(3.6f, 2, 0.5f).Look(BulletShape.Needle, 0).At(Down).Tier(1)),
                        Attack("Royal Guard", 0.8f, 2.0f, 1.8f).Summon("gloom_drone", 4),
                        Attack("Fire and Ice", 0.9f, 3.2f, 1.4f,
                                Pat.Alternating(6, 1.7f, 2.7f, 3, 0.9f).Look(BulletShape.Flame, 0),
                                Pat.Alternating(5, 1.4f, 2.4f, 3, 0.9f).Tele(0.45f).Chilling().Look(BulletShape.Shard, 1)).Tier(1)),
                    Phase("Midnight Storm", 0.5f, BossMoveKind.FigureEight, 0.9f, "Then let midnight fall!",
                        Attack("Thunder Verdict", 1.0f, 2.4f, 1.5f, Pat.Laser(0.6f, 1.3f, 0f, true).Look(BulletShape.Orb, 2), Pat.Fan(5, 2.0f, 2.6f, false).Look(BulletShape.Bolt, 2).Tier(1))
                            .Moving(BossMoveKind.Still),
                        Attack("Eclipse", 1.0f, 2.8f, 1.6f, Pat.Rotating(12, 2.3f, 0.5f).Rep(3, 0.9f).Look(BulletShape.Skull, 3))
                            .Shielded().Zones(Hz.Barrier(2, 1.6f, 3.6f, 0.5f, 0.9f, 1.0f, 2.8f)),
                        Attack("Three Crowns", 0.9f, 3.6f, 1.5f, Pat.Spiral(3, 22, 0.15f, 0.22f, 2.5f).Look(BulletShape.Bolt, 2), Pat.Fan(3, 0.5f, 3.3f).Rep(2, 1.5f).Look(BulletShape.Flame, 0).Tier(1)),
                        Attack("Dark Tide", 1.1f, 3.6f, 1.5f, Pat.Ring(10, 1.9f).Look(BulletShape.Skull, 3)).Zones(Hz.Shockwave(3.0f, 4, 0.5f, 1.1f, 3.4f)).Moving(BossMoveKind.Still),
                        Attack("Midnight Mass", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 22, 0.14f, 0.2f, 2.5f).Look(BulletShape.Skull, 3)).Tier(2))
                }
            });

            // ---- Final boss: The Nightmare King ----------------------------------------------------------
            // Four acts: dark projectiles, a giant cosmic creature, combined elemental beams and, last of all, a duel of calm.
            Add(new BossDef
            {
                Id = "nightmare_king", Name = "The Nightmare King", Title = "He Who Stole the Calm", WorldId = W, IsFinal = true,
                IntroLine = "So the little squadron has come for the last fragment. Come, then — and despair, politely.",
                DefeatLine = "So this… is calm. How peaceful. Take it — the last fragment. Make your Great Zen Orange whole again.",
                Description = "The thief of the Great Zen Orange. He fights with shadow, then with the shape of a cosmic beast, then with every element at once — and finally with stillness itself.",
                Health = 15000f, Radius = 1.35f, HoverY = 4.4f, MeshId = "boss_nightmare_king", IntroStyle = "eclipse_coronation", SoundSet = "nightmare_king",
                Colour = 0x1A1433, ColourAccent = 0xD6B0FF, ColourGlow = 0xFF3B5C, CoinReward = 240, Score = 100000,
                Modules = new[]
                {
                    Turret("Left Gauntlet", -1.5f, -0.5f, 0.32f, 0.05f, Pat.Fan(3, 0.5f, 3.0f).Look(BulletShape.Skull, 3).Every(3.4f, 2.2f)),
                    Turret("Right Gauntlet", 1.5f, -0.5f, 0.32f, 0.05f, Pat.Fan(3, 0.5f, 3.0f).Look(BulletShape.Skull, 3).Every(3.4f, 3.9f)),
                    Turret("Left Crown Shard", -0.75f, -1.0f, 0.3f, 0.05f, Pat.Aimed(3.0f, 2, 0.4f).Look(BulletShape.Needle, 0).Every(3.2f, 1.6f)),
                    Turret("Right Crown Shard", 0.75f, -1.0f, 0.3f, 0.05f, Pat.Aimed(3.0f, 2, 0.4f).Look(BulletShape.Needle, 0).Every(3.2f, 3.2f)),
                    WeakPoint("Stolen Fragment", 0f, -1.05f, 0.34f)
                },
                Phases = new[]
                {
                    new BossPhaseDef
                    {
                        Name = "The Dark Sovereign", HealthFraction = 0.25f, Move = BossMoveKind.Hover, MoveSpeed = 1.0f, FormId = "sovereign", Scale = 1.0f,
                        Attacks = new[]
                        {
                            Attack("Royal Decree", 0.8f, 3.0f, 1.5f, Pat.Fan(7, 1.7f, 2.9f).Rep(3, 0.75f).Look(BulletShape.Skull, 3), Pat.Aimed(3.8f, 2, 1.0f).Look(BulletShape.Needle, 0).Tier(1)),
                            Attack("Shadow Lances", 0.9f, 2.8f, 1.4f, Pat.Aimed(4.1f, 4, 0.5f).Look(BulletShape.Needle, 0), Pat.Ring(10, 2.0f).Look(BulletShape.Skull, 3).Tier(1)),
                            Attack("Cloak of Night", 0.9f, 3.4f, 1.5f, Pat.Rotating(14, 2.3f, 0.5f).Rep(3, 1.0f).Look(BulletShape.Skull, 3), Pat.Fan(3, 0.5f, 3.3f).Rep(2, 1.6f).Look(BulletShape.Needle, 0).Tier(1)),
                            Attack("Falling Shadows", 1.0f, 3.2f, 1.5f, Pat.Rain(5, 2.5f, 6, 0.5f).Look(BulletShape.Skull, 3))
                                .Zones(Hz.Circle(ZoneKind.DarkPulse, -2.4f, -3.4f, 1.3f, 1.5f, 1.0f), Hz.Circle(ZoneKind.DarkPulse, 2.4f, -3.4f, 1.3f, 2.6f, 1.0f)),
                            Attack("Night Watch", 0.8f, 2.0f, 1.8f).Summon("gloom_drone", 4).Tier(1)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "The Cosmic Leviathan", HealthFraction = 0.25f, Move = BossMoveKind.Sweep, MoveSpeed = 0.8f, FormId = "cosmic_creature", Scale = 1.5f,
                        TransitionLine = "BEHOLD THE SHAPE OF YOUR BAD DREAMS!",
                        Attacks = new[]
                        {
                            Attack("Starfall", 0.8f, 3.6f, 1.5f, Pat.Rain(6, 2.6f, 7, 0.45f).Look(BulletShape.Orb, 1), Pat.Fan(5, 1.6f, 2.6f).Rep(2, 1.6f).Heavy().Look(BulletShape.Diamond, 2).Tier(1)),
                            Attack("Gravity Maw", 1.0f, 4.0f, 1.5f, Pat.Ring(12, 2.2f).Rep(3, 1.1f).Spun(0.2f).Heavy().Look(BulletShape.Diamond, 2))
                                .Zones(Hz.Circle(ZoneKind.GravityWell, 0f, 0.8f, 2.8f, 0.9f, 3.8f, 2.8f)).Moving(BossMoveKind.Still),
                            Attack("Tail Sweep", 1.0f, 4.6f, 1.6f, Pat.Spiral(3, 22, 0.15f, 0.2f, 2.5f).Look(BulletShape.Orb, 1))
                                .Zones(Hz.Barrier(2, 1.8f, 4.2f, 0.5f, 0.8f, 1.0f, 4.6f)).Moving(BossMoveKind.Still),
                            Attack("Nova Roar", 1.1f, 3.6f, 1.5f, Pat.Expanding(12, 1.1f, 1.4f).Look(BulletShape.Orb, 1)).Zones(Hz.Shockwave(3.0f, 4, 0.5f, 1.1f, 3.4f)).Moving(BossMoveKind.Still),
                            Attack("Comet Swarm", 0.9f, 3.0f, 1.4f, Pat.Homing(4, 2.3f, 1.5f, 2.0f).Rep(2, 1.2f).Look(BulletShape.Diamond, 2)).Tier(1)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "Elemental Wrath", HealthFraction = 0.25f, Move = BossMoveKind.Hover, MoveSpeed = 1.0f, FormId = "elemental", Scale = 1.2f,
                        TransitionLine = "Fire. Frost. Storm. All of it — MINE!",
                        Attacks = new[]
                        {
                            Attack("Fire Beam", 1.0f, 2.6f, 1.5f, Pat.Laser(0.65f, 1.3f, 0f, true).Look(BulletShape.Orb, 0), Pat.Fan(6, 2.2f, 2.6f, false).Rep(2, 0.9f).Look(BulletShape.Flame, 0))
                                .Moving(BossMoveKind.Still),
                            Attack("Frost Beam", 1.0f, 3.0f, 1.5f, Pat.Laser(0.6f, 1.6f, 0.28f).Look(BulletShape.Orb, 1), Pat.Ring(10, 2.0f).Rep(2, 1.2f).Chilling().Look(BulletShape.Shard, 1))
                                .Moving(BossMoveKind.Still),
                            Attack("Storm Beams", 1.0f, 2.8f, 1.5f,
                                    Pat.Laser(0.5f, 1.5f, 0f, false, Down - 0.5f).Look(BulletShape.Orb, 2), Pat.Laser(0.5f, 1.5f, 0f, false, Down + 0.5f).Look(BulletShape.Orb, 2),
                                    Pat.Aimed(3.6f, 3, 0.5f).Look(BulletShape.Bolt, 2))
                                .Moving(BossMoveKind.Still),
                            Attack("Convergence", 1.1f, 3.6f, 1.6f,
                                    Pat.Laser(0.55f, 2.0f, 0.22f).Look(BulletShape.Orb, 0),
                                    Pat.Alternating(6, 1.9f, 2.5f, 3, 0.9f).Look(BulletShape.Flame, 0),
                                    Pat.Ring(10, 2.0f).Tele(1.2f).Chilling().Look(BulletShape.Shard, 1).Tier(1))
                                .Moving(BossMoveKind.Still),
                            Attack("Prismatic Cross", 0.9f, 3.0f, 1.4f, Pat.Cross(8, 2.8f, 6, 0.42f, 0.2f).Look(BulletShape.Bolt, 2)).Tier(2)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "The Zen Confrontation", HealthFraction = 0.25f, Move = BossMoveKind.Still, MoveSpeed = 1.0f, FormId = "zen_duel", Scale = 1.0f,
                        TransitionLine = "…Be still, then. Let us see whose calm breaks first.",
                        Attacks = new[]
                        {
                            Attack("Breathing In", 1.0f, 4.6f, 1.6f, Pat.Rotating(16, 1.8f, 0.34f).Rep(4, 1.1f).Spun(0.1f).Look(BulletShape.Orb, 3)),
                            Attack("Still Water", 1.0f, 5.2f, 1.6f, Pat.DoubleSpiral(3, 30, 0.16f, 0.14f, 1.8f).Look(BulletShape.Petal, 2)),
                            Attack("Ripples", 1.0f, 4.4f, 1.6f, Pat.Expanding(18, 0.9f, 0.8f).Rep(4, 1.0f).Spun(0.17f).Look(BulletShape.Bubble, 1)),
                            Attack("Mandala", 1.0f, 4.6f, 1.6f, Pat.Cross(10, 1.9f, 10, 0.42f, 0.105f).Look(BulletShape.Petal, 2), Pat.Ring(20, 1.5f).Rep(2, 1.8f).Look(BulletShape.Orb, 3).Tier(1)),
                            Attack("Breathing Out", 1.0f, 5.0f, 1.6f, Pat.Spiral(6, 34, 0.14f, 0.11f, 1.9f).Look(BulletShape.Orb, 3), Pat.Aimed(2.6f, 3, 1.2f).Look(BulletShape.Needle, 0).Tier(2)),
                            Attack("One Last Breath", 1.1f, 5.4f, 1.6f, Pat.DoubleSpiral(4, 34, 0.15f, 0.12f, 1.8f).Look(BulletShape.Bubble, 1), Pat.Ring(16, 1.4f).Rep(3, 1.6f).Spun(0.2f).Look(BulletShape.Orb, 3)).Tier(2)
                        }
                    }
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the outer walls. One element at a time: shadow, then fire, then frost, then storm.
            s.At(2.5f).Wave("gloom_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("gloom_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("umbra_dart", Formation.Line, 4, 0f, 2f);
            s.At(13f).Zone(HalfWall(ZoneKind.FireBarrier, -1f, 1.4f, 12f));
            s.At(14f).Wave("nightmare_knight", Formation.Line, 2, 1.6f, 3.2f);
            s.At(18f).Wave("gloom_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(21f).Wave("umbra_dart", Formation.Line, 5, 0f, 1.7f);
            s.At(23f).Rescue(-2f);
            s.At(25f).Zone(HalfWall(ZoneKind.IceBarrier, 1f, 1.4f, 12f));
            s.At(26f).Wave("corrupted_guardian", Formation.Line, 2, -1.6f, 3.2f);
            s.At(30f).Wave("gloom_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(33f).Wave("nightmare_seal", Formation.Line, 2, 0f, 5.2f);
            s.At(34f).Wave("midnight_banner", Formation.Single, 1, 0f);
            s.At(37f).Wave("phantom_marksman", Formation.Line, 2, 0f, 5f);
            s.At(40f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.At(43f).Zone(Hz.BarrierAt(0f, 2.4f, 2, 0.5f, 2.3f, 0.45f, 0.8f, 1.5f, 9f));
            s.At(44f).Wave("gloom_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(47f).Wave("dread_carrier", Formation.Single, 1, 0f);
            s.At(51f).Wave("nightmare_knight", Formation.Line, 2, 0f, 5f);
            s.At(54f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the great hall. Two elements at a time, rotating barriers in the lanes and the first remixed elites.
            s.At(56f).Wave("nightmare_knight", Formation.Line, 3, 0f, 2.9f);
            s.At(58f).Wave("umbra_dart", Formation.Line, 5, 0f, 1.8f);
            s.At(61f).Rescue(2.4f);
            s.At(63f).Wave("gloom_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.Tiers(1).Wave("umbra_dart", Formation.Line, 4, 0f, 2.2f).AllTiers();
            s.At(66f).Zone(HalfWall(ZoneKind.FireBarrier, 1f, 1.4f, 12f));
            s.At(67f).Zone(Hz.Circle(ZoneKind.EmpField, -2.4f, -3.6f, 1.5f, 1.5f, 7f));
            s.At(68f).Wave("corrupted_guardian", Formation.Line, 2, -1.6f, 3.2f);
            s.At(70f).Wave("phantom_marksman", Formation.Line, 2, 0f, 6f);
            s.At(73f).Wave("gloom_drone", Formation.V, 7, 0f, 1.1f);
            s.At(76f).Wave("nightmare_seal", Formation.Line, 2, 0f, 5.2f);
            s.At(77f).Elite("dread_carrier", 0f);
            s.At(81f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.At(84f).Zone(Hz.Circle(ZoneKind.DarkPulse, -2.2f, -4.4f, 1.4f, 1.6f, 1.2f));
            s.At(85f).Zone(Hz.Circle(ZoneKind.DarkPulse, 2.2f, -4.4f, 1.4f, 1.6f, 1.2f));
            s.At(85f).Wave("nightmare_knight", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(88f).Wave("gloom_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.Tiers(1).Wave("phantom_marksman", Formation.Line, 2, 0f, 6f).AllTiers();
            s.At(91f).Rescue(-0.5f);
            s.At(93f).Zone(Hz.BarrierAt(-2.0f, 2.6f, 2, 0.5f, 2.0f, 0.45f, 0.85f, 1.5f, 9f));
            s.At(93f).Zone(Hz.BarrierAt(2.0f, 0.4f, 2, 0.5f, 2.0f, 0.45f, -0.85f, 1.5f, 9f));
            s.At(94f).Wave("corrupted_guardian", Formation.Line, 2, 0f, 5.6f);
            s.At(95f).Wave("midnight_banner", Formation.Line, 2, 0f, 3.4f);
            s.At(99f).Wave("umbra_dart", Formation.Line, 5, 0f, 1.8f);
            s.At(102f).Elite("phantom_marksman", 1.5f);
            s.At(104f).Wave("gloom_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.Tiers(1).Wave("nightmare_knight", Formation.Line, 2, 0f, 6f).AllTiers();
            s.At(108f).Zone(HalfWall(ZoneKind.IceBarrier, -1f, 1.4f, 12f));
            s.At(109f).Wave("nightmare_knight", Formation.Line, 2, 1.6f, 3.2f);
            s.At(112f).Wave("gloom_drone", Formation.Stream, 7, -2.6f, 1f, 0.35f);
            s.At(114f).Wave("dread_carrier", Formation.Single, 1, 1.5f);
            s.At(118f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.At(121f).Wave("phantom_marksman", Formation.Line, 3, 0f, 3f);
            s.At(124f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.At(126f).Zone(Hz.BarrierAt(0f, 2.2f, 2, 0.5f, 2.3f, 0.45f, -0.8f, 1.5f, 9f));
            s.At(127f).Wave("gloom_drone", Formation.Arc, 9, 0f, 1.0f, 0.22f);
            s.At(130f).Wave("corrupted_guardian", Formation.Line, 2, 0f, 5.6f);
            s.At(133f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.At(136f).Wave("nightmare_knight", Formation.Line, 2, 0f, 5f);
            s.At(143f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the throne approach. Every element together, mixed squads, elites — and Zen oranges for the calm to come.
            s.Wait(2f).Pickup(PickupKind.Heart, 0f);
            s.Wait(2f).Wave("gloom_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Zone(HalfWall(ZoneKind.FireBarrier, -1f, 1.3f, 12f));
            s.Wait(0f).Zone(Hz.Circle(ZoneKind.GravityWell, 2.4f, 1.6f, 2.3f, 1.3f, 9f, 2.6f));
            s.Wait(0f).Wave("nightmare_knight", Formation.Line, 2, 1.6f, 3.2f);
            s.Wait(3f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("corrupted_guardian", Formation.Line, 3, 0f, 2.8f);
            s.Wait(0.5f).Wave("midnight_banner", Formation.Line, 2, 0f, 5f);
            s.Wait(2.5f).Wave("gloom_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("gloom_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Zone(Hz.Rect(ZoneKind.LaserGate, 0f, -1.5f, 0.35f, 9f, 1.6f, 9f, 0f, 0f, 0f, 0f, 1.8f));
            s.Wait(0f).Wave("nightmare_seal", Formation.Line, 2, 0f, 5.2f);
            s.Wait(1f).Wave("phantom_marksman", Formation.Line, 4, 0f, 2.2f);
            s.Wait(3f).Elite("nightmare_knight", 0f);
            s.Wait(1f).Wave("umbra_dart", Formation.Line, 6, 0f, 1.5f);
            s.Wait(3f).Zone(Hz.BarrierAt(0f, 2.0f, 3, 0.5f, 2.4f, 0.45f, 0.75f, 1.5f, 10f));
            s.Wait(0f).Wave("dread_carrier", Formation.Line, 2, 0f, 5f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("gloom_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Tiers(1).Wave("phantom_marksman", Formation.Line, 2, 0f, 7f).AllTiers();
            s.Wait(4f).Zone(HalfWall(ZoneKind.IceBarrier, 1f, 1.3f, 12f));
            s.Wait(0f).Zone(Hz.Rect(ZoneKind.WindGust, -2.4f, -3.5f, 4.2f, 5f, 1.4f, 7f, 0f, 0f, 0f, 1.6f));
            s.Wait(0.5f).Wave("nightmare_knight", Formation.Line, 2, -1.6f, 3.2f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("gloom_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Tiers(1).Wave("umbra_dart", Formation.Line, 5, 0f, 1.8f).AllTiers();
            s.Wait(2f).Wave("phantom_marksman", Formation.Line, 3, 0f, 2.4f);
            s.Wait(2f).Wave("nightmare_seal", Formation.Line, 2, 0f, 5.2f);
            s.Wait(0.5f).Wave("midnight_banner", Formation.Single, 1, 0f);
            s.Wait(3.5f).Rescue(0.8f);
            s.Wait(1f).Elite("corrupted_guardian", -1.5f);
            s.Wait(0f).Zone(Hz.Circle(ZoneKind.DarkPulse, 2.4f, -4.2f, 1.4f, 1.6f, 1.2f));
            s.Wait(1f).Wave("umbra_dart", Formation.Line, 7, 0f, 1.3f);
            s.Wait(3f).Wave("gloom_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("nightmare_knight", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(4f).Zone(Hz.BarrierAt(-2.0f, 0.6f, 2, 0.5f, 2.0f, 0.45f, 0.85f, 1.5f, 9f));
            s.Wait(0f).Zone(Hz.BarrierAt(2.0f, 2.8f, 2, 0.5f, 2.0f, 0.45f, -0.85f, 1.5f, 9f));
            s.Wait(1f).Wave("corrupted_guardian", Formation.Line, 2, 0f, 5.6f);
            s.Wait(2f).Wave("phantom_marksman", Formation.Line, 4, 0f, 2.2f);
            s.Wait(3f).Wave("gloom_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Tiers(1).Wave("corrupted_guardian", Formation.Single, 1, 0f).AllTiers();
            s.Wait(3f).Elite("dread_carrier", 1.2f);
            s.Wait(2f).Wave("umbra_dart", Formation.Line, 7, 0f, 1.3f);
            s.Wait(3f).Wave("nightmare_knight", Formation.Line, 3, 0f, 2.9f);
            s.Wait(3f).Wave("gloom_drone", Formation.InvertedV, 9, 0f, 1.0f);
            s.Wait(4f).Pickup(PickupKind.ZenOrange, 1.5f);
            s.Wait(4f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(0.5f).Pickup(PickupKind.ZenOrange, 0f);
            s.Wait(1f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Nightmare Citadel", Subtitle = "The last fragment, and the longest night",
                Description = "A grand fortress of shadow where every element answers to the Nightmare King. Dramatic towers, rotating barriers — and, at the top, a duel of calm.",
                EnemyIds = new[] { "gloom_drone", "umbra_dart", "nightmare_knight", "corrupted_guardian", "midnight_banner", "dread_carrier", "phantom_marksman", "nightmare_seal" },
                MidBossId = "midnight_emperor", FinalBossId = "nightmare_king",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.UseZen, 3f, "Enter Zen Mode 3 times"),
                    Obj(ObjectiveKind.DestroyTargets, 4f, "Break 4 nightmare seals"),
                    Obj(ObjectiveKind.NoDamage, 4f, "Lose no more than 4 hearts")
                },
                Story = new[]
                {
                    "Clementine: The Nightmare Citadel. Eleven fragments are safely home — the last is behind those gates. Stay calm, everyone.",
                    "Sol: An emperor of midnight? Then let us show him what a sunrise looks like.",
                    "Clementine: This is it, squadron. Breathe in, breathe out — and bring the Great Zen Orange home."
                },
                MechanicNotes = new[]
                {
                    "Every element is here at once: flames burn, pale-blue shards only chill, bolts are quick and violet shadows are slow.",
                    "Walls of fire and frost always leave half the field open, and rotating barriers always leave a lane — follow the gap.",
                    "Save your Zen for the dense, slow patterns: one calm breath purifies the lot."
                },
                FragmentName = "Fragment of Harmony", MusicId = "music_nightmare_citadel", EnvironmentId = "env_nightmare_citadel",
                HostilePalette = new uint[] { 0xFF3B5C, 0x6FE9FF, 0xF4FF7A, 0xD6B0FF },
                SkyTop = 0x05030F, SkyBottom = 0x2A1040, Ground = 0x150C26, Accent = 0xB36BFF, Fog = 0x34184F,
                ScrollSpeed = 2.1f, CoinReward = 420, UnlocksAircraftId = null, EnemyHealthScale = 1.6f, BulletSpeedScale = 1.18f,
                Hazards = new[]
                {
                    Hz.BarrierAt(0f, 2.2f, 2, 0.5f, 2.2f, 0.45f, 0.8f, 1.5f, 8f),
                    Hz.AtPlayer(ZoneKind.DarkPulse, 1.3f, 1.6f, 1.0f),
                    HalfWall(ZoneKind.FireBarrier, -1f, 1.4f, 12f)
                },
                BonusPickup = PickupKind.ZenOrange
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
