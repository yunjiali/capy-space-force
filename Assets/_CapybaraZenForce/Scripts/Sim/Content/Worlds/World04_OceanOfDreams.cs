using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 4 — Ocean of Dreams
        //  Floating islands, glowing reefs and sunken cities under a sleepy, starlit sea.
        //  Mechanics: bubble shields (buoys that protect everything near them), whirlpools that tug
        //  the aircraft and bend heavy bubbles, and tidal currents that push the aircraft sideways.
        // =========================================================================================
        static partial void BuildWorld04()
        {
            const string W = "ocean_of_dreams";

            // A whirlpool: harmless on its own, but it drags the aircraft round and inwards, and bends heavy bubbles.
            static ZoneSpawn Whirl(float x, float y, float radius, float telegraph, float duration, float strength)
            {
                return Hz.Circle(ZoneKind.Whirlpool, x, y, radius, telegraph, duration, strength);
            }

            // A tidal current across the lower field (dir +1 pushes right, -1 pushes left).
            static ZoneSpawn Tide(float dir, float y, float height, float telegraph, float duration, float strength)
            {
                return Hz.Rect(ZoneKind.Current, 0f, y, Field.Width, height, telegraph, duration, 0f, 0f, 0f, strength, dir > 0f ? 0f : MathX.Pi);
            }

            Add(new EnemyDef
            {
                Id = "jellyfish_drone", Name = "Jellyfish Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 24f, Radius = 0.37f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 1.0f, P1 = 1.8f, Xp = 1, Score = 120, MeshId = "drone_jellyfish", Colour = 0xCE93D8, ColourAccent = 0x80DEEA,
                Emitters = new[]
                {
                    Pat.Aimed(3.7f).Rep(2, 0.25f).Look(BulletShape.Bolt, 1).Every(2.4f, 0.9f),
                    Pat.Fan(3, 0.6f, 3.1f).Look(BulletShape.Bolt, 1).Tier(1).Every(3.6f, 2.1f)
                }
            });
            Add(new EnemyDef
            {
                Id = "mech_piranha", Name = "Mech Piranha", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 17f, Radius = 0.32f, Speed = 4.6f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 160, CoinChance = 0.3f, MeshId = "fish_piranha", Colour = 0x455A64, ColourAccent = 0xFF5252,
                Emitters = new[] { Pat.Fan(2, 0.3f, 3.6f).Look(BulletShape.Needle, 0).Tier(1).Every(1.9f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "torpedo_fish", Name = "Torpedo Fish", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 21f, Radius = 0.34f, Speed = 2.4f,
                Move = MoveKind.Kamikaze, Xp = 2, Score = 210, CoinChance = 0.15f, MeshId = "fish_torpedo", Colour = 0x90A4AE, ColourAccent = 0xFFEE58,
                Emitters = new[] { Pat.Fan(2, 0.5f, 3.3f).Look(BulletShape.Bubble, 2).Tier(1).Every(9f, 0.7f, 1) },
                DeathPattern = Pat.Ring(5, 2.2f).Look(BulletShape.Bubble, 2).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "bubble_launcher", Name = "Bubble Launcher", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 120f, Radius = 0.5f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 5.4f, P1 = 9f, Xp = 3, Score = 450, MeshId = "launcher_bubble", Colour = 0x26A69A, ColourAccent = 0xE0F7FA,
                Emitters = new[]
                {
                    Pat.Burst(7, 1.2f, 2.4f).Look(BulletShape.Bubble, 2).Size(0.26f).Heavy().Every(2.8f, 1.2f),
                    Pat.Ring(10, 2.2f).Look(BulletShape.Bubble, 2).Heavy().Tier(1).Every(4.6f, 2.8f)
                }
            });
            Add(new EnemyDef
            {
                Id = "lantern_diver", Name = "Lantern Diver", Archetype = EnemyArchetype.BeamEmitter, WorldId = W, Health = 100f, Radius = 0.46f, Speed = 1.7f,
                Move = MoveKind.EnterHover, P0 = 5.9f, P1 = 9f, Xp = 3, Score = 480, MeshId = "robot_lantern_diver", Colour = 0x5C6BC0, ColourAccent = 0xFFF59D,
                Emitters = new[]
                {
                    Pat.Laser(0.42f, 1.1f).Look(BulletShape.Orb, 2).Every(4.6f, 1.6f),
                    Pat.Fan(4, 1.2f, 3.0f).Look(BulletShape.Orb, 2).Every(4.6f, 3.6f)
                }
            });
            Add(new EnemyDef
            {
                Id = "nurse_seahorse", Name = "Nurse Seahorse", Archetype = EnemyArchetype.SupportDrone, WorldId = W, Health = 56f, Radius = 0.36f, Speed = 1.5f,
                Move = MoveKind.Orbit, P0 = 1.2f, P1 = 1.4f, Flags = EnemyFlags.Healer, ShieldRadius = 2.6f, Xp = 2, Score = 320, HeartChance = 0.08f,
                MeshId = "drone_seahorse", Colour = 0xF8BBD0, ColourAccent = 0x69F0AE,
                Emitters = new[] { Pat.Aimed(3.2f).Rep(2, 0.3f).Look(BulletShape.Bubble, 3).Every(3.2f, 1.6f) }
            });
            Add(new EnemyDef
            {
                Id = "mirage_ray", Name = "Mirage Ray", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 64f, Radius = 0.48f, Speed = 1.8f,
                Move = MoveKind.Strafe, P0 = 5.0f, P1 = 2.8f, P2 = 10f, Flags = EnemyFlags.Stealth, Xp = 3, Score = 400, CoinChance = 0.25f,
                MeshId = "ray_mirage", Colour = 0x7E57C2, ColourAccent = 0xB2EBF2,
                Emitters = new[] { Pat.Wave(4, 1.0f, 2.9f, 0.3f, 4.5f).Look(BulletShape.Orb, 3).Every(2.4f, 1.1f) }
            });
            Add(new EnemyDef
            {
                Id = "bubble_buoy", Name = "Bubble Buoy", Archetype = EnemyArchetype.ShieldGenerator, WorldId = W, Health = 58f, Radius = 0.44f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Shielded | EnemyFlags.Objective | EnemyFlags.Destructible | EnemyFlags.NoContactDamage | EnemyFlags.Ground, ShieldRadius = 2.4f,
                Xp = 2, Score = 380, CoinChance = 0.6f, HeartChance = 0.05f, MeshId = "buoy_bubble", Colour = 0xFFCA28, ColourAccent = 0x80DEEA
            });

            // ---- Mid-boss: Jellyfish Queen -------------------------------------------------------------
            Add(new BossDef
            {
                Id = "jellyfish_queen", Name = "Jellyfish Queen", Title = "Her Glowing Majesty", WorldId = W, IsFinal = false,
                IntroLine = "Curtsey, little pilots! One is about to become rather… electrifying.", DefeatLine = "Oh, how frightfully undignified. One's crown has gone all wobbly.",
                Description = "A regal jellyfish who waltzes in slow circles. Her sparks spin as they fly, her tentacles whirl like a carousel, and she hides in a bubble when cross.",
                Health = 8000f, Radius = 1.1f, HoverY = 5.0f, MeshId = "boss_jellyfish_queen", IntroStyle = "float_up_glowing", SoundSet = "royal_jelly",
                Colour = 0xCE93D8, ColourAccent = 0x80DEEA, ColourGlow = 0xFFF59D, CoinReward = 80, Score = 28000,
                Modules = new[]
                {
                    Turret("Left Stinger", -1.35f, -0.55f, 0.36f, 0.07f, Pat.Aimed(3.6f, 2, 0.22f).Look(BulletShape.Bolt, 1).Every(3.8f, 2.4f)),
                    Turret("Right Stinger", 1.35f, -0.55f, 0.36f, 0.07f, Pat.Aimed(3.6f, 2, 0.22f).Look(BulletShape.Bolt, 1).Every(3.8f, 4.3f)),
                    WeakPoint("Crown Jewel", 0f, -0.95f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Royal Waltz", 0.55f, BossMoveKind.Circle, 0.5f, null,
                        Attack("Static Bloom", 1.0f, 3.8f, 1.5f, Pat.Rotating(10, 2.3f, 0.3f).Rep(3, 1.2f).Spun(0.2f).Look(BulletShape.Bolt, 1)),
                        Attack("Tentacle Carousel", 1.1f, 3.6f, 1.5f, Pat.Fan(3, 0.7f, 3.1f).Rep(2, 1.3f).Look(BulletShape.Bubble, 3))
                            .Zones(Hz.Barrier(3, 1.4f, 4.2f, 0.5f, 0.7f, 1.1f, 3.4f)),
                        Attack("Bubble Veil", 0.8f, 2.2f, 1.8f).Shielded().Summon("jellyfish_drone", 3),
                        Attack("Spark Shower", 0.9f, 3.0f, 1.4f, Pat.Rain(3, 2.7f, 10, 0.28f).Look(BulletShape.Bolt, 1)).Tier(1)),
                    Phase("Royal Tempest", 0.45f, BossMoveKind.Hover, 1.0f, "You have tangled one's tentacles. One is NOT amused!",
                        Attack("Electric Carousel", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 24, 0.13f, 0.2f, 2.6f).Look(BulletShape.Bolt, 1)),
                        Attack("Whirlpool Waltz", 1.1f, 4.0f, 1.6f, Pat.Rotating(8, 2.2f, 0.26f).Rep(3, 1.2f).Spun(0.26f).Look(BulletShape.Bubble, 3).Heavy())
                            .Zones(Whirl(0f, -3.2f, 3.0f, 1.1f, 3.8f, 1.6f)),
                        Attack("Royal Guard", 0.8f, 2.0f, 1.8f).Summon("jellyfish_drone", 4),
                        Attack("Crown of Sparks", 1.1f, 3.6f, 1.5f, Pat.Cross(6, 2.9f, 5, 0.45f, 0.22f).Look(BulletShape.Bolt, 1))
                            .Zones(Hz.Barrier(4, 1.4f, 4.4f, 0.5f, -0.8f, 1.1f, 3.4f)).Tier(1))
                }
            });

            // ---- Final boss: Kraken Nautilus -----------------------------------------------------------
            Add(new BossDef
            {
                Id = "kraken_nautilus", Name = "Kraken Nautilus", Title = "Admiral of the Sunken City", WorldId = W, IsFinal = true,
                IntroLine = "AHOY, TIDDLERS. EIGHT ARMS, ONE SHELL, AND NO PATIENCE WHATSOEVER.", DefeatLine = "BLUB… ALL HANDS… ER, ALL TENTACLES… ABANDON SHELL…",
                Description = "A giant armoured nautilus. Each of its four tentacles fights on its own, with its own weapon and its own timing — trim them back before the tide turns.",
                Health = 22000f, Radius = 1.4f, HoverY = 4.8f, MeshId = "boss_kraken_nautilus", IntroStyle = "rise_from_whirlpool", SoundSet = "deep_sea",
                Colour = 0x5E35B1, ColourAccent = 0xFFCC80, ColourGlow = 0x18FFFF, CoinReward = 150, Score = 65000,
                Modules = new[]
                {
                    Turret("Lashing Tentacle", -2.2f, -0.15f, 0.42f, 0.05f, Pat.Aimed(3.8f, 2, 0.2f).Look(BulletShape.Needle, 0).Every(3.6f, 2.0f)),
                    Turret("Inking Tentacle", -1.35f, -1.1f, 0.42f, 0.05f, Pat.Fan(3, 0.6f, 2.8f).Look(BulletShape.Bubble, 2).Every(4.3f, 3.1f)),
                    Turret("Curling Tentacle", 1.35f, -1.1f, 0.42f, 0.05f, Pat.Curved(4, 1.2f, 2.8f, 0.3f).Look(BulletShape.Orb, 3).Every(4.1f, 4.2f)),
                    Turret("Grasping Tentacle", 2.2f, -0.15f, 0.42f, 0.05f, Pat.Homing(1, 2.4f, 1.3f, 1.4f).Look(BulletShape.Diamond, 1).Every(5.0f, 5.3f)),
                    WeakPoint("Great Eye", 0f, -1.15f, 0.4f)
                },
                Phases = new[]
                {
                    Phase("From the Deep", 0.36f, BossMoveKind.Hover, 0.7f, null,
                        Attack("Ink Cloud", 0.8f, 2.4f, 1.5f, Pat.Burst(8, 1.5f, 2.7f).Rep(2, 0.9f).Look(BulletShape.Bubble, 2).Size(0.24f)),
                        Attack("Tentacle Volley", 0.9f, 2.6f, 1.4f, Pat.Line(2, 3.3f).Rep(3, 0.7f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("Riptide", 1.0f, 4.0f, 1.5f, Pat.Wall(2.3f, 2, 1.6f, 2, 1.8f).Look(BulletShape.Bubble, 2))
                            .Zones(Tide(1f, -4.5f, 7f, 1.0f, 4.0f, 1.3f)),
                        Attack("Depth Charges", 0.9f, 3.0f, 1.4f, Pat.Delayed(9, 5.2f, 4.5f, 1.2f, 3.0f, false).Look(BulletShape.Ring, 3)).Tier(1)),
                    Phase("Maelstrom", 0.34f, BossMoveKind.Still, 1.0f, "THE TIDE IS TURNING, TIDDLERS.",
                        Attack("Maelstrom", 1.1f, 4.2f, 1.6f, Pat.Spiral(3, 24, 0.13f, 0.22f, 2.7f).Look(BulletShape.Bubble, 2).Heavy())
                            .Zones(Whirl(0f, -2.8f, 3.2f, 1.1f, 4.0f, 1.7f)),
                        Attack("Nautilus Spin", 1.0f, 3.8f, 1.5f, Pat.Rotating(10, 2.3f, 0.28f).Rep(3, 1.2f).Spun(0.2f).Look(BulletShape.Orb, 3)),
                        Attack("Hatchery", 0.8f, 2.0f, 1.8f).Summon("jellyfish_drone", 4),
                        Attack("Pressure Wave", 1.1f, 3.4f, 1.5f, Pat.Cross(8, 3.0f, 5, 0.42f, 0.2f).Look(BulletShape.Diamond, 1)).Tier(2)),
                    Phase("All Arms on Deck", 0.30f, BossMoveKind.Chase, 0.8f, "ALL ARMS ON DECK! AND I DO MEAN ALL OF THEM!",
                        Attack("Eye of the Deep", 1.0f, 2.8f, 1.6f, Pat.Laser(0.7f, 1.5f).Look(BulletShape.Orb, 1), Pat.Fan(4, 1.8f, 3.0f).Rep(2, 1.0f).Look(BulletShape.Bubble, 2).Tier(1)).Moving(BossMoveKind.Still),
                        Attack("Tentacle Storm", 0.9f, 3.0f, 1.5f, Pat.Fan(3, 0.6f, 3.2f).Rep(2, 1.1f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("Whirl and Surge", 1.1f, 4.4f, 1.6f, Pat.Rain(3, 2.8f, 12, 0.3f).Look(BulletShape.Bubble, 2))
                            .Zones(Tide(-1f, -4.5f, 7f, 1.0f, 2.2f, 1.4f), Tide(1f, -4.5f, 7f, 3.2f, 2.2f, 1.4f)),
                        Attack("Twin Maelstrom", 0.9f, 3.6f, 1.5f, Pat.DoubleSpiral(2, 26, 0.12f, 0.19f, 2.7f).Look(BulletShape.Orb, 3)).Tier(1))
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the floating islands. Gentle shoals, the first bubble buoy and the first tide.
            s.At(2.5f).Wave("jellyfish_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("jellyfish_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("mech_piranha", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(12f).Wave("bubble_buoy", Formation.Single, 1, 0f);
            s.At(13f).Wave("jellyfish_drone", Formation.Line, 4, 0f, 1.3f);
            s.At(17f).Wave("jellyfish_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(19f).Wave("jellyfish_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(21f).Zone(Tide(1f, -4.5f, 7f, 1.6f, 8f, 1.3f));
            s.At(22f).Wave("mech_piranha", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(24f).Rescue(2f);
            s.At(26f).Wave("bubble_launcher", Formation.Line, 2, 0f, 4.4f);
            s.At(27.5f).Wave("jellyfish_drone", Formation.Line, 4, 0f, 1.6f);
            s.At(29f).Wave("jellyfish_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(32f).Wave("torpedo_fish", Formation.Line, 3, 0f, 2.8f);
            s.At(35f).Wave("lantern_diver", Formation.Line, 2, 0f, 4.6f);
            s.At(36.5f).Wave("jellyfish_drone", Formation.Stream, 6, 2.8f, 1f, 0.4f);
            s.At(37f).Zone(Whirl(-1.8f, -2.6f, 2.6f, 1.6f, 8f, 1.5f));
            s.At(39f).Wave("mech_piranha", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(42f).Wave("bubble_buoy", Formation.Single, 1, -2.2f);
            s.At(43f).Wave("jellyfish_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(45f).Wave("bubble_launcher", Formation.Single, 1, 0f);
            s.At(46f).Wave("mirage_ray", Formation.Line, 2, 0f, 4f);
            s.At(48f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the reef. Healers, shielded shoals and whirlpools that bend the bubble fire.
            s.At(50f).Wave("bubble_launcher", Formation.Line, 2, 0f, 4.8f);
            s.At(51f).Wave("nurse_seahorse", Formation.Single, 1, 0f);
            s.At(54f).Wave("mech_piranha", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(55.5f).Wave("jellyfish_drone", Formation.Line, 5, 0f, 1.5f);
            s.At(57f).Rescue(-2.4f);
            s.At(59f).Wave("jellyfish_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(62f).Zone(Tide(-1f, -4.5f, 7f, 1.6f, 9f, 1.4f));
            s.At(63f).Wave("lantern_diver", Formation.Line, 2, 0f, 5.2f);
            s.At(64.5f).Wave("bubble_launcher", Formation.Line, 2, 0f, 5.6f);
            s.At(66f).Wave("torpedo_fish", Formation.Line, 4, 0f, 2.2f);
            s.At(69f).Wave("bubble_buoy", Formation.Single, 1, 2.2f);
            s.At(70f).Wave("jellyfish_drone", Formation.V, 7, 0f, 1.1f);
            s.At(71.5f).Wave("mirage_ray", Formation.Single, 1, 0f);
            s.At(73f).Elite("bubble_launcher", 0f);
            s.At(75f).Wave("mech_piranha", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(77f).Wave("jellyfish_drone", Formation.Stream, 6, -2.8f, 1f, 0.4f);
            s.At(78f).Zone(Whirl(1.8f, -2.6f, 2.6f, 1.6f, 8f, 1.6f));
            s.At(79f).Wave("mirage_ray", Formation.Line, 2, 0f, 5f);
            s.At(81f).Wave("nurse_seahorse", Formation.Line, 2, 0f, 4f);
            s.At(82f).Wave("jellyfish_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(84.5f).Wave("bubble_launcher", Formation.Single, 1, 0f);
            s.At(86f).Rescue(0.5f);
            s.At(88f).Wave("bubble_buoy", Formation.Single, 1, 0f);
            s.At(89f).Wave("bubble_launcher", Formation.Line, 2, 0f, 3.6f);
            s.At(92f).Wave("torpedo_fish", Formation.Line, 4, 0f, 2.4f);
            s.At(93.5f).Wave("jellyfish_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(95f).Wave("lantern_diver", Formation.Line, 3, 0f, 3f);
            s.At(98f).Wave("jellyfish_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.Tiers(2);
            s.At(100f).Wave("torpedo_fish", Formation.Line, 3, 0f, 3.4f);
            s.AllTiers();
            s.At(102f).Wave("mech_piranha", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(103.5f).Wave("bubble_launcher", Formation.Line, 2, 0f, 4.6f);
            s.At(105f).Zone(Tide(1f, -4.5f, 7f, 1.6f, 8f, 1.4f));
            s.At(106f).Wave("mirage_ray", Formation.Single, 1, 0f);
            s.At(108f).Wave("jellyfish_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(111f).Wave("bubble_buoy", Formation.Single, 1, -2.4f);
            s.At(112f).Wave("bubble_launcher", Formation.Line, 2, 0f, 5.2f);
            s.At(113.5f).Wave("mirage_ray", Formation.Line, 2, 0f, 4.4f);
            s.At(115f).Wave("mech_piranha", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(118f).Wave("jellyfish_drone", Formation.V, 9, 0f, 1.0f);
            s.At(121f).Wave("torpedo_fish", Formation.Line, 4, 0f, 2.4f);
            s.At(123f).Zone(Whirl(0f, -2.8f, 2.8f, 1.5f, 8f, 1.6f));
            s.At(124f).Wave("lantern_diver", Formation.Line, 2, 0f, 4.8f);
            s.At(125.5f).Wave("jellyfish_drone", Formation.Line, 5, 0f, 1.5f);
            s.At(127f).Wave("mech_piranha", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.At(130f).Wave("jellyfish_drone", Formation.Staggered, 9, 0f, 1.2f, 0.4f);
            s.At(133f).Wave("bubble_launcher", Formation.Line, 2, 0f, 4.2f);
            s.At(140f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the sunken city. Whirlpools and tides together, guarded shoals and two elites.
            s.Wait(2f).Pickup(PickupKind.ShieldCell, 0f);
            s.Wait(2f).Wave("jellyfish_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("bubble_launcher", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(Tide(1f, -4.5f, 7f, 1.4f, 9f, 1.5f));
            s.Wait(1f).Wave("bubble_buoy", Formation.Single, 1, 0f);
            s.Wait(1f).Wave("mech_piranha", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(0.5f).Wave("jellyfish_drone", Formation.Line, 5, 0f, 1.5f);
            s.Wait(1f).Wave("lantern_diver", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("jellyfish_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("jellyfish_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("torpedo_fish", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Zone(Whirl(-1.6f, -2.8f, 2.8f, 1.4f, 9f, 1.7f));
            s.Wait(2f).Elite("lantern_diver", 0f);
            s.Wait(1f).Wave("nurse_seahorse", Formation.Line, 2, 0f, 3.6f);
            s.Wait(1f).Wave("mirage_ray", Formation.Line, 2, 0f, 4.4f);
            s.Wait(3f).Wave("bubble_buoy", Formation.Single, 1, 2.4f);
            s.Wait(1f).Wave("bubble_launcher", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(0.5f).Wave("jellyfish_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("jellyfish_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(Tide(-1f, -4.5f, 7f, 1.4f, 9f, 1.5f));
            s.Wait(2f).Wave("lantern_diver", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("mirage_ray", Formation.Single, 1, 0f);
            s.Wait(0.5f).Wave("torpedo_fish", Formation.Line, 3, 0f, 3f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("jellyfish_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("mech_piranha", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(0.5f).Wave("bubble_launcher", Formation.Single, 1, 0f);
            s.Wait(1f).Zone(Whirl(1.6f, -2.8f, 2.8f, 1.4f, 9f, 1.7f));
            s.Wait(1f).Wave("bubble_launcher", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("bubble_buoy", Formation.Single, 1, -2.2f);
            s.Tiers(2);
            s.Wait(1f).Wave("mirage_ray", Formation.Line, 2, 0f, 5.6f);
            s.AllTiers();
            s.Wait(3f).Rescue(0.8f);
            s.Wait(1f).Elite("mirage_ray", -1.5f);
            s.Wait(1f).Wave("mech_piranha", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(3f).Wave("torpedo_fish", Formation.Line, 5, 0f, 1.8f);
            s.Wait(1f).Wave("jellyfish_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("lantern_diver", Formation.Line, 2, 0f, 4.4f);
            s.Wait(0.5f).Wave("bubble_launcher", Formation.Line, 2, 0f, 5.4f);
            s.Wait(1f).Wave("nurse_seahorse", Formation.Single, 1, 0f);
            s.Wait(1f).Wave("jellyfish_drone", Formation.Staggered, 10, 0f, 1.1f, 0.35f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Ocean of Dreams", Subtitle = "Drift where the tide dreams",
                Description = "Floating islands above a glowing reef, and a sunken city fast asleep beneath it. The tide has started pulling in odd directions — and something with far too many arms is stirring.",
                EnemyIds = new[] { "jellyfish_drone", "mech_piranha", "torpedo_fish", "bubble_launcher", "lantern_diver", "nurse_seahorse", "mirage_ray", "bubble_buoy" },
                MidBossId = "jellyfish_queen", FinalBossId = "kraken_nautilus",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 5f, "Rescue 5 sea friends"),
                    Obj(ObjectiveKind.DestroyTargets, 5f, "Pop 5 bubble buoys"),
                    Obj(ObjectiveKind.KillPercent, 75f, "Send 75 % of the shoal packing")
                },
                Story = new[]
                {
                    "Bubbles: The Ocean of Dreams! Mind the bubble buoys — everything near one is wrapped in a shield.",
                    "Sparky: I'm picking up a lot of static ahead. Either it's a storm or a very grand jellyfish.",
                    "Clementine: The fourth fragment sank with the old city, and a kraken has made its shell there. Steady now!"
                },
                MechanicNotes = new[]
                {
                    "Bubble buoys shield every enemy near them. Pop the buoy first.",
                    "Whirlpools tug your aircraft round and inwards, and bend heavy bubbles. Steer against the pull.",
                    "Tidal currents push you sideways across the lower half of the screen."
                },
                FragmentName = "Fragment of Dreams", MusicId = "music_ocean_of_dreams", EnvironmentId = "env_ocean_of_dreams",
                HostilePalette = new uint[] { 0xFF4FA0, 0xD4FF4F, 0xFFFFFF, 0xE29BFF },
                SkyTop = 0x0B2E7A, SkyBottom = 0x2FB6C4, Ground = 0x0E5E6F, Accent = 0x7CF5FF, Fog = 0xBFEFFF,
                ScrollSpeed = 2.2f, CoinReward = 180, UnlocksAircraftId = "bubble_guardian", EnemyHealthScale = 1.15f, BulletSpeedScale = 1.04f,
                Hazards = new[]
                {
                    Tide(1f, -4.5f, 7f, 1.4f, 6f, 1.5f),
                    Whirl(0f, -2.6f, 2.6f, 1.4f, 7f, 1.6f)
                },
                BonusPickup = PickupKind.ShieldCell
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
