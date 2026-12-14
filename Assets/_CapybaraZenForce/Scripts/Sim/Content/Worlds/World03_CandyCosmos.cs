using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 3 — Candy Cosmos
        //  Candy mountains, chocolate rivers and dessert asteroids drifting through a lavender sky.
        //  Mechanics: bouncing candy bullets (star shots rebound off the side walls and off gumdrop
        //  bumpers) and sugar-speed bonuses (sugar clouds and Sugar Rush sweets make the aircraft zippy).
        // =========================================================================================
        static partial void BuildWorld03()
        {
            const string W = "candy_cosmos";

            // A round gumdrop bumper: hostile shots ricochet off it, aircraft fly straight through. Bumpers stay in
            // the upper half of the field so a ricochet always has room to be read before it arrives.
            static ZoneSpawn Gumdrop(float x, float y, float radius, float telegraph, float duration, float vx)
            {
                return Hz.Bumper(x, y, radius, telegraph, duration, vx, 0f);
            }

            // A drifting cloud of icing sugar. Flying through it is a bonus: the aircraft speeds up for a moment.
            static ZoneSpawn SugarPuff(float x, float y, float radius, float duration)
            {
                return Hz.Circle(ZoneKind.SugarCloud, x, y, radius, 0.6f, duration);
            }

            Add(new EnemyDef
            {
                Id = "doughnut_drone", Name = "Doughnut Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 23f, Radius = 0.37f, Speed = 2.2f,
                Move = MoveKind.Sine, P0 = 0.9f, P1 = 2.0f, Xp = 1, Score = 115, MeshId = "doughnut_candy", Colour = 0xF48FB1, ColourAccent = 0xFFF59D,
                Emitters = new[]
                {
                    Pat.Fan(2, 1.5f, 3.1f, false).Look(BulletShape.Star, 1).Bouncy(1).Every(2.4f, 0.9f),
                    Pat.Aimed(3.8f).Rep(2, 0.24f).Look(BulletShape.Orb, 0).Every(3.0f, 1.7f),
                    Pat.Fan(3, 0.6f, 3.3f).Look(BulletShape.Orb, 0).Tier(2).Every(4.4f, 3.0f)
                }
            });
            Add(new EnemyDef
            {
                Id = "gumball_roller", Name = "Gumball Roller", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 17f, Radius = 0.32f, Speed = 3.4f,
                Move = MoveKind.ZigZag, P1 = 0.7f, Xp = 1, Score = 150, CoinChance = 0.3f, MeshId = "roller_gumball", Colour = 0x29B6F6, ColourAccent = 0xFFFFFF,
                Emitters = new[] { Pat.Aimed(3.9f).Look(BulletShape.Orb, 1).Tier(1).Every(2.4f, 0.9f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "marshmallow_puff", Name = "Marshmallow Puff", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 140f, Radius = 0.55f, Speed = 1.5f,
                Move = MoveKind.EnterHover, P0 = 5.4f, P1 = 9f, Xp = 3, Score = 460, MeshId = "puff_marshmallow", Colour = 0xFFF3F8, ColourAccent = 0xF8BBD0,
                Emitters = new[]
                {
                    Pat.Ring(10, 2.3f).Look(BulletShape.Bubble, 3).Every(3.0f, 1.4f),
                    Pat.Fan(3, 0.7f, 3.1f).Look(BulletShape.Star, 1).Bouncy(1).Tier(1).Every(4.4f, 2.8f)
                },
                DeathPattern = Pat.Ring(8, 2.1f).Look(BulletShape.Bubble, 3).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "jelly_wobbler", Name = "Jelly Wobbler", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 62f, Radius = 0.46f, Speed = 1.9f,
                Move = MoveKind.Bounce, Xp = 2, Score = 280, MeshId = "jelly_wobbler", Colour = 0x69F0AE, ColourAccent = 0xE8FFF4,
                SpawnOnDeathId = "jelly_bit", SpawnOnDeathCount = 2,
                Emitters = new[] { Pat.Wave(3, 0.8f, 2.8f, 0.3f, 4f).Look(BulletShape.Bubble, 2).Every(2.8f, 1.2f) }
            });
            Add(new EnemyDef
            {
                Id = "jelly_bit", Name = "Jelly Bit", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 12f, Radius = 0.27f, Speed = 2.5f,
                Move = MoveKind.Sine, P0 = 0.5f, P1 = 3.2f, Xp = 1, Score = 60, CoinChance = 0.12f, MeshId = "jelly_bit", Colour = 0xB9F6CA, ColourAccent = 0xE8FFF4,
                Emitters = new[] { Pat.Aimed(3.4f).Look(BulletShape.Bubble, 2).Tier(1).Every(3.0f, 1.2f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "gumball_machine", Name = "Gumball Machine", Archetype = EnemyArchetype.Carrier, WorldId = W, Health = 150f, Radius = 0.58f, Speed = 1.4f,
                Move = MoveKind.EnterHover, P0 = 5.7f, P1 = 11f, Xp = 4, Score = 560, CoinChance = 0.5f, MeshId = "machine_gumball", Colour = 0xE53935, ColourAccent = 0x81D4FA,
                CarrierSpawnId = "gumball_roller", CarrierInterval = 3.4f, CarrierMax = 3,
                Emitters = new[] { Pat.Burst(6, 0.9f, 2.9f).Look(BulletShape.Orb, 1).Every(3.6f, 2.0f) }
            });
            Add(new EnemyDef
            {
                Id = "candy_cane_turret", Name = "Candy Cane Cannon", Archetype = EnemyArchetype.Turret, WorldId = W, Health = 78f, Radius = 0.42f, Speed = 0f,
                Move = MoveKind.Ground, Flags = EnemyFlags.Ground, Xp = 2, Score = 300, MeshId = "turret_candy_cane", Colour = 0xFFFFFF, ColourAccent = 0xE53935,
                Emitters = new[]
                {
                    Pat.Fan(3, 1.5f, 3.0f, false).Look(BulletShape.Star, 0).Bouncy(1).Every(2.6f, 1.1f),
                    Pat.Aimed(3.9f, 2, 0.22f).Look(BulletShape.Needle, 3).Every(4.2f, 2.7f)
                }
            });
            Add(new EnemyDef
            {
                Id = "giant_jawbreaker", Name = "Giant Jawbreaker", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.58f, Speed = 1.6f, Move = MoveKind.Drift, P0 = 0.8f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "obstacle_jawbreaker", Colour = 0xFFFFFF, ColourAccent = 0x7E57C2
            });

            // ---- Mid-boss: Marshmallow Mech ------------------------------------------------------------
            BossPhaseDef mechPuffed = Phase("Puffed Up", 0.32f, BossMoveKind.Hover, 0.8f, "OOF! I'VE GONE ALL PUFFY!",
                Attack("Puff Burst", 0.9f, 3.0f, 1.6f, Pat.Expanding(12, 1.3f, 1.4f).Rep(2, 1.3f).Spun(0.26f).Look(BulletShape.Bubble, 3)),
                Attack("Icing Spill", 1.0f, 3.6f, 1.5f, Pat.Wall(2.4f, 2, 1.5f, 2, 1.8f).Look(BulletShape.Orb, 3))
                    .Zones(SugarPuff(-2.6f, -4.6f, 1.5f, 5f), SugarPuff(2.6f, -4.6f, 1.5f, 5f)),
                Attack("Mallow Minions", 0.8f, 2.0f, 1.8f).Summon("doughnut_drone", 3),
                Attack("Toasting Fork", 0.9f, 2.6f, 1.4f, Pat.Aimed(4.0f, 3, 0.16f).Rep(3, 0.8f).Look(BulletShape.Needle, 0)).Tier(1));
            mechPuffed.Scale = 1.3f; mechPuffed.FormId = "puffed";
            BossPhaseDef mechToasted = Phase("Toasted and Cross", 0.30f, BossMoveKind.Bounce, 1.35f, "NOW I'M TOASTED! AND A BIT CROSS!",
                Attack("Toastie Scatter", 0.8f, 2.4f, 1.5f, Pat.Burst(7, 1.1f, 3.1f).Rep(3, 0.6f).Look(BulletShape.Star, 1).Bouncy(1)),
                Attack("Caramel Curl", 0.9f, 3.2f, 1.5f, Pat.Spiral(3, 20, 0.14f, 0.24f, 2.6f).Look(BulletShape.Orb, 0)),
                Attack("Ricochet Rally", 1.0f, 3.4f, 1.5f, Pat.Fan(4, 2.0f, 3.0f, false).Rep(3, 0.7f).Look(BulletShape.Star, 1).Bouncy(2))
                    .Zones(Gumdrop(-2.4f, 1.6f, 0.8f, 1.0f, 4.5f, 0.5f), Gumdrop(2.4f, 0.4f, 0.8f, 1.0f, 4.5f, -0.5f)).Tier(1));
            mechToasted.Scale = 0.85f; mechToasted.FormId = "toasted";
            BossPhaseDef mechWalker = Phase("Squishy Stomper", 0.38f, BossMoveKind.Bounce, 1.0f, null,
                Attack("Marshmallow Lob", 0.8f, 2.4f, 1.5f, Pat.Fan(4, 1.2f, 3.0f).Rep(3, 0.6f).Look(BulletShape.Star, 1).Bouncy(1)),
                Attack("Sprinkle Shower", 0.9f, 3.0f, 1.4f, Pat.Rain(3, 2.6f, 10, 0.28f).Look(BulletShape.Diamond, 0)),
                Attack("Sticky Stomp", 1.0f, 3.0f, 1.6f, Pat.Ring(10, 2.3f).Rep(2, 1.0f).Spun(0.3f).Look(BulletShape.Bubble, 3)),
                Attack("Gumdrop Pinball", 1.0f, 3.4f, 1.5f, Pat.Ring(12, 2.5f).Rep(2, 1.2f).Spun(0.26f).Look(BulletShape.Star, 1))
                    .Zones(Gumdrop(-2.2f, 1.2f, 0.8f, 1.0f, 4.5f, 0.4f), Gumdrop(2.2f, 2.4f, 0.8f, 1.0f, 4.5f, -0.4f)).Tier(1));
            mechWalker.FormId = "walker";
            Add(new BossDef
            {
                Id = "marshmallow_mech", Name = "Marshmallow Mech", Title = "The Squishiest Stomper", WorldId = W, IsFinal = false,
                IntroLine = "BOING! BOING! Who's nibbling MY candy mountain?", DefeatLine = "Squish… I think I need a lie-down in some hot chocolate.",
                Description = "A bouncing walker built from marshmallow. Toast it and it puffs up, then shrinks into a small, speedy and rather cross little mech.",
                Health = 9000f, Radius = 1.1f, HoverY = 4.9f, MeshId = "boss_marshmallow_mech", IntroStyle = "bounce_in_squash", SoundSet = "squishy_mech",
                Colour = 0xFFF3F8, ColourAccent = 0xF48FB1, ColourGlow = 0xFFD54F, CoinReward = 75, Score = 26000,
                Modules = new[]
                {
                    ArmourPlate("Wafer Plate", -0.95f, -0.3f, 0.4f, 0.05f),
                    ArmourPlate("Biscuit Plate", 0.95f, -0.3f, 0.4f, 0.05f),
                    WeakPoint("Jam Centre", 0f, -0.95f, 0.34f)
                },
                Phases = new[] { mechWalker, mechPuffed, mechToasted }
            });

            // ---- Final boss: The Candy Colossus --------------------------------------------------------
            // Each phase is a flavour: its own bullet colour (palette index) and its own family of patterns.
            BossPhaseDef flavourStrawberry = Phase("Strawberry Fizz", 0.28f, BossMoveKind.Hover, 1.0f, null,
                Attack("Strawberry Laces", 0.8f, 2.4f, 1.5f, Pat.Fan(5, 1.0f, 3.2f).Rep(3, 0.6f).Look(BulletShape.Petal, 0)),
                Attack("Fizzy Stream", 0.9f, 2.8f, 1.4f, Pat.Aimed(3.9f, 3, 0.16f).Rep(4, 0.6f).Look(BulletShape.Needle, 0)),
                Attack("Bonbon Barrage", 0.9f, 2.6f, 1.4f, Pat.Line(3, 3.3f).Rep(3, 0.7f).Look(BulletShape.Orb, 0)).Modules(),
                Attack("Sherbet Pop", 0.9f, 3.0f, 1.4f, Pat.Delayed(8, 3.2f, 4.5f, 1.1f, 3.2f, true).Look(BulletShape.Ring, 0)).Tier(1));
            flavourStrawberry.FormId = "strawberry";
            BossPhaseDef flavourRaspberry = Phase("Blue Raspberry Bounce", 0.26f, BossMoveKind.Sweep, 0.8f, "FLAVOUR SWITCH! BLUE RASPBERRY!",
                Attack("Gobstopper Bounce", 0.8f, 2.8f, 1.5f, Pat.Fan(4, 2.2f, 3.0f, false).Rep(3, 0.7f).Look(BulletShape.Star, 1).Bouncy(2)),
                Attack("Pinball Wizard", 1.0f, 3.6f, 1.5f, Pat.Ring(12, 2.5f).Rep(2, 1.3f).Spun(0.26f).Look(BulletShape.Star, 1))
                    .Zones(Gumdrop(-2.3f, 1.0f, 0.85f, 1.0f, 5f, 0.45f), Gumdrop(2.3f, 2.2f, 0.85f, 1.0f, 5f, -0.45f)),
                Attack("Sugar Sprinkle", 0.9f, 3.0f, 1.6f, Pat.Rain(3, 2.7f, 10, 0.28f).Look(BulletShape.Star, 1))
                    .Zones(SugarPuff(0f, -4.6f, 1.6f, 5f)),
                Attack("Rebound Rally", 0.9f, 3.0f, 1.4f, Pat.Burst(8, 1.4f, 3.2f).Rep(3, 0.6f).Look(BulletShape.Star, 1).Bouncy(1)).Tier(1));
            flavourRaspberry.FormId = "blue_raspberry";
            BossPhaseDef flavourApple = Phase("Sour Apple Swirl", 0.24f, BossMoveKind.Still, 1.0f, "FLAVOUR SWITCH! SOUR APPLE! IT'S A BIT TART!",
                Attack("Apple Peel", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 24, 0.13f, 0.22f, 2.7f).Look(BulletShape.Orb, 2)),
                Attack("Sour Rings", 1.0f, 4.0f, 1.6f, Pat.Rotating(10, 2.3f, 0.26f).Rep(3, 1.2f).Spun(0.2f).Look(BulletShape.Diamond, 2)),
                Attack("Toffee Apples", 0.8f, 2.0f, 1.8f).Summon("jelly_wobbler", 2),
                Attack("Double Twist", 0.9f, 3.6f, 1.5f, Pat.DoubleSpiral(2, 26, 0.12f, 0.2f, 2.7f).Look(BulletShape.Orb, 2)).Tier(1));
            flavourApple.FormId = "sour_apple";
            BossPhaseDef flavourVanilla = Phase("Vanilla Avalanche", 0.22f, BossMoveKind.Chase, 0.9f, "FINAL FLAVOUR! VANILLA! WITH EVERYTHING ON TOP!",
                Attack("Ice-Cream Slide", 1.0f, 4.0f, 1.5f, Pat.Wall(2.4f, 3, 1.3f, 1, 1.8f).Look(BulletShape.Bubble, 3)),
                Attack("Hundreds and Thousands", 0.9f, 3.2f, 1.4f, Pat.Rain(3, 2.8f, 12, 0.25f).Look(BulletShape.Diamond, 3)),
                Attack("Sundae Swirl", 0.9f, 3.4f, 1.5f, Pat.Spiral(2, 22, 0.14f, 0.24f, 2.7f).Look(BulletShape.Orb, 3), Pat.Fan(3, 0.6f, 3.6f).Rep(2, 1.4f).Look(BulletShape.Needle, 3).Tier(1)),
                Attack("Everything On Top", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 2, 1.6f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(4, 2.0f, 3.0f, false).Rep(2, 1.5f).Look(BulletShape.Star, 3).Bouncy(1)).Modules().Tier(1));
            flavourVanilla.FormId = "vanilla";
            Add(new BossDef
            {
                Id = "candy_colossus", Name = "The Candy Colossus", Title = "Every Flavour at Once", WorldId = W, IsFinal = true,
                IntroLine = "WELCOME TO THE SWEET SHOP. TODAY'S SPECIAL… IS YOU!", DefeatLine = "OH DEAR. I APPEAR TO HAVE… MELTED.",
                Description = "A towering sweet-shop robot that changes flavour as it takes damage. Every flavour has its own colour of shot and its own way of throwing it.",
                Health = 18500f, Radius = 1.4f, HoverY = 4.7f, MeshId = "boss_candy_colossus", IntroStyle = "unwrap_from_wrapper", SoundSet = "sweet_shop",
                Colour = 0xEC407A, ColourAccent = 0xFFF8E7, ColourGlow = 0x18E0FF, CoinReward = 140, Score = 60000,
                Modules = new[]
                {
                    Turret("Left Gumball Cannon", -1.8f, -0.25f, 0.46f, 0.07f, Pat.Fan(2, 1.4f, 3.0f, false).Look(BulletShape.Star, 1).Bouncy(1).Every(3.4f, 2.2f)),
                    Turret("Right Gumball Cannon", 1.8f, -0.25f, 0.46f, 0.07f, Pat.Fan(2, 1.4f, 3.0f, false).Look(BulletShape.Star, 1).Bouncy(1).Every(3.4f, 3.9f)),
                    WeakPoint("Jelly Belly", 0f, -1.1f, 0.38f)
                },
                Phases = new[] { flavourStrawberry, flavourRaspberry, flavourApple, flavourVanilla }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the candy mountains. Bouncing shots are introduced slowly, with sugar clouds to play in.
            s.At(2.5f).Wave("doughnut_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("doughnut_drone", Formation.V, 7, 0f, 1.1f);
            s.At(8f).Zone(SugarPuff(-2.4f, -3.6f, 1.6f, 8f));
            s.At(10f).Wave("gumball_roller", Formation.Line, 5, 0f, 1.6f);
            s.At(13f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 4.6f);
            s.At(15f).Wave("doughnut_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(17f).Wave("doughnut_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(20f).Pickup(PickupKind.SugarRush, 1.8f);
            s.At(21f).Wave("gumball_roller", Formation.Staggered, 6, 0f, 1.4f, 0.3f);
            s.At(23f).Rescue(-2.2f);
            s.At(25f).Wave("jelly_wobbler", Formation.Line, 2, 0f, 4f);
            s.At(28f).Wave("doughnut_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(29.5f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 6f);
            s.At(31f).Zone(Gumdrop(-2.2f, 2.4f, 0.8f, 1.2f, 9f, 0.35f));
            s.At(32f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 3f);
            s.At(35f).Wave("marshmallow_puff", Formation.Line, 2, 0f, 4.4f);
            s.At(38f).Wave("giant_jawbreaker", Formation.Line, 2, 0f, 4f, 0.8f, 1f);
            s.At(40f).Wave("gumball_roller", Formation.Line, 6, 0f, 1.4f);
            s.At(43f).Wave("doughnut_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(44.5f).Wave("marshmallow_puff", Formation.Single, 1, 0f);
            s.At(46f).Wave("jelly_bit", Formation.Stream, 6, 0f, 1f, 0.35f);
            s.At(48f).Pickup(PickupKind.ZenOrange, -1.5f);
            // ---- Act 2: the chocolate river. Gumball machines roll out reinforcements; bumpers scatter the cross-fire.
            s.At(50f).Wave("gumball_machine", Formation.Single, 1, 0f);
            s.At(52f).Zone(SugarPuff(2.6f, -3.8f, 1.6f, 8f));
            s.At(53f).Wave("doughnut_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(55.5f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 6f);
            s.At(57f).Rescue(2.4f);
            s.At(59f).Wave("jelly_wobbler", Formation.Line, 3, 0f, 3f);
            s.At(60.5f).Wave("doughnut_drone", Formation.Line, 5, 0f, 1.5f);
            s.At(62f).Zone(Gumdrop(2.2f, 1.8f, 0.8f, 1.2f, 9f, -0.35f));
            s.At(63f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 5.4f);
            s.At(65f).Wave("giant_jawbreaker", Formation.Line, 2, 0f, 4.4f, 0.8f, -1f);
            s.At(67f).Wave("gumball_roller", Formation.Staggered, 7, 0f, 1.3f, 0.3f);
            s.At(68.5f).Wave("doughnut_drone", Formation.Stream, 6, -2.8f, 1f, 0.4f);
            s.At(70f).Wave("marshmallow_puff", Formation.Line, 2, 0f, 5f);
            s.At(72f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 2.6f);
            s.At(73f).Elite("jelly_wobbler", 0f);
            s.At(75f).Pickup(PickupKind.SugarRush, -2f);
            s.At(76f).Wave("doughnut_drone", Formation.V, 7, 0f, 1.1f);
            s.At(79f).Wave("jelly_bit", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(80.5f).Wave("doughnut_drone", Formation.Stream, 6, 2.8f, 1f, 0.4f);
            s.At(82f).Wave("gumball_machine", Formation.Line, 2, 0f, 5f);
            s.At(85f).Rescue(-0.6f);
            s.At(87f).Zone(Gumdrop(0f, 2.6f, 0.9f, 1.2f, 9f, 0f));
            s.At(88f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 2.8f);
            s.At(91f).Wave("doughnut_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(92.5f).Wave("jelly_wobbler", Formation.Line, 2, 0f, 4.4f);
            s.At(94f).Wave("marshmallow_puff", Formation.Line, 2, 0f, 3.6f);
            s.At(96f).Zone(SugarPuff(-2.6f, -3.8f, 1.6f, 8f));
            s.At(97f).Wave("gumball_roller", Formation.Line, 6, 0f, 1.4f);
            s.At(98.5f).Wave("doughnut_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(100f).Wave("jelly_wobbler", Formation.Line, 3, 0f, 2.6f);
            s.Tiers(2);
            s.At(102f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 6f);
            s.AllTiers();
            s.At(104f).Wave("doughnut_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(105.5f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 5f);
            s.At(107f).Wave("giant_jawbreaker", Formation.Line, 3, 0f, 2.8f, 0.7f, 1f);
            s.At(109f).Wave("gumball_roller", Formation.Staggered, 8, 0f, 1.2f, 0.28f);
            s.At(110.5f).Wave("marshmallow_puff", Formation.Line, 2, 0f, 4.6f);
            s.At(112f).Wave("marshmallow_puff", Formation.Single, 1, 0f);
            s.At(114f).Wave("doughnut_drone", Formation.V, 9, 0f, 1.0f);
            s.At(115.5f).Wave("jelly_wobbler", Formation.Line, 3, 0f, 2.8f);
            s.At(117f).Wave("jelly_bit", Formation.Stream, 8, 0f, 1f, 0.3f);
            s.At(123f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the dessert belt. Everything at once, with bumpers and jawbreakers crowding the lanes.
            s.Wait(2f).Pickup(PickupKind.SugarRush, 0f);
            s.Wait(2f).Wave("doughnut_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("gumball_machine", Formation.Line, 2, 0f, 5.2f);
            s.Wait(1f).Zone(Gumdrop(-2.4f, 2.2f, 0.85f, 1.1f, 10f, 0.4f));
            s.Wait(1f).Wave("giant_jawbreaker", Formation.Line, 3, 0f, 3f, 0.7f, -1f);
            s.Wait(1f).Wave("gumball_roller", Formation.Staggered, 8, 0f, 1.2f, 0.28f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(0.5f).Wave("doughnut_drone", Formation.Line, 5, 0f, 1.5f);
            s.Wait(1f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("doughnut_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("doughnut_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("jelly_wobbler", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Zone(SugarPuff(2.6f, -3.8f, 1.6f, 8f));
            s.Wait(2f).Elite("marshmallow_puff", 0f);
            s.Wait(1f).Wave("jelly_bit", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 5.6f);
            s.Wait(1f).Wave("marshmallow_puff", Formation.Line, 3, 0f, 2.8f);
            s.Wait(0.5f).Wave("doughnut_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("doughnut_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(Gumdrop(2.4f, 1.6f, 0.85f, 1.1f, 10f, -0.4f));
            s.Wait(2f).Wave("gumball_machine", Formation.Single, 1, 0f);
            s.Wait(0.5f).Wave("candy_cane_turret", Formation.Line, 2, 0f, 6f);
            s.Wait(0.5f).Wave("giant_jawbreaker", Formation.Line, 2, 0f, 5f, 0.8f, 1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, 1.5f);
            s.Wait(1f).Wave("doughnut_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("gumball_roller", Formation.Line, 7, 0f, 1.2f);
            s.Wait(0.5f).Wave("jelly_wobbler", Formation.Line, 2, 0f, 5f);
            s.Wait(2f).Wave("marshmallow_puff", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 2.4f);
            s.Tiers(2);
            s.Wait(1f).Wave("jelly_wobbler", Formation.Line, 3, 0f, 3f);
            s.AllTiers();
            s.Wait(3f).Rescue(0.8f);
            s.Wait(1f).Elite("gumball_machine", -1.5f);
            s.Wait(1f).Wave("gumball_roller", Formation.Staggered, 8, 0f, 1.2f, 0.28f);
            s.Wait(1f).Pickup(PickupKind.SugarRush, 2f);
            s.Wait(2f).Wave("jelly_wobbler", Formation.Line, 3, 0f, 2.8f);
            s.Wait(0.5f).Wave("candy_cane_turret", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Wave("doughnut_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("jelly_bit", Formation.Stream, 8, 0f, 1f, 0.3f);
            s.Wait(1f).Wave("doughnut_drone", Formation.Staggered, 10, 0f, 1.1f, 0.35f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Candy Cosmos", Subtitle = "Sweet dreams are made of this",
                Description = "Candy mountains, chocolate rivers and whole planets made of pudding. The sweets have started rolling about by themselves — and one of them is the size of a sweet shop.",
                EnemyIds = new[] { "doughnut_drone", "gumball_roller", "marshmallow_puff", "jelly_wobbler", "jelly_bit", "gumball_machine", "candy_cane_turret", "giant_jawbreaker" },
                MidBossId = "marshmallow_mech", FinalBossId = "candy_colossus",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.CollectCoins, 200f, "Collect 200 orange coins"),
                    Obj(ObjectiveKind.ComboReach, 60f, "Reach a 60 combo"),
                    Obj(ObjectiveKind.UseZen, 2f, "Enter Zen Mode twice")
                },
                Story = new[]
                {
                    "Iris: Candy Cosmos! Everything here is edible. Please don't eat the scenery mid-flight, Coco.",
                    "Coco: Something big and squishy is bouncing this way. It smells of toasted marshmallow!",
                    "Clementine: The third fragment is inside that walking sweet shop. Watch for the flavour changes!"
                },
                MechanicNotes = new[]
                {
                    "Star-shaped candy shots bounce off the side walls. Watch where they are going, not where they came from.",
                    "Gumdrop bumpers scatter hostile shots but are harmless to fly through.",
                    "Sugar clouds and Sugar Rush sweets make your aircraft faster for a moment — use the burst of speed."
                },
                FragmentName = "Fragment of Joy", MusicId = "music_candy_cosmos", EnvironmentId = "env_candy_cosmos",
                HostilePalette = new uint[] { 0xFF3D9A, 0x18E0FF, 0x9CFF3D, 0xFFF8E7 },
                SkyTop = 0x2B1B5E, SkyBottom = 0x8E5BD9, Ground = 0x5A3220, Accent = 0xFF8AD8, Fog = 0xF7C8FF,
                ScrollSpeed = 2.4f, CoinReward = 160, UnlocksAircraftId = "rainbow_phantom", EnemyHealthScale = 1.1f, BulletSpeedScale = 1.02f,
                Hazards = new[]
                {
                    Gumdrop(-2.2f, 2.2f, 0.85f, 1.2f, 9f, 0.35f),
                    Gumdrop(2.2f, 1.4f, 0.85f, 1.2f, 9f, -0.35f),
                    SugarPuff(0f, -3.8f, 1.6f, 8f)
                },
                BonusPickup = PickupKind.SugarRush
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
