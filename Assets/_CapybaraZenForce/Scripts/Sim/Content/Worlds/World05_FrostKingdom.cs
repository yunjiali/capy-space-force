using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 5 — Frost Kingdom
        //  Ice castles on a frozen sea, with the aurora rippling overhead.
        //  Mechanics: slippery zones (the aircraft skids), ice barriers (frozen walls to shoot through
        //  or fly around) and freeze attacks (snowballs that chill the aircraft instead of hurting it).
        // =========================================================================================
        static partial void BuildWorld05()
        {
            const string W = "frost_kingdom";

            // A patch of black ice: harmless, but the aircraft skids instead of stopping dead.
            static ZoneSpawn IcePatch(float x, float y, float radius, float duration)
            {
                return Hz.Circle(ZoneKind.SlipperyIce, x, y, radius, 1.0f, duration);
            }

            // A wall of ice that freezes into place after a clear warning and never moves: fly round it.
            static ZoneSpawn IceWall(float x, float y, float width, float height, float telegraph, float duration)
            {
                return Hz.Rect(ZoneKind.IceBarrier, x, y, width, height, telegraph, duration);
            }

            Add(new EnemyDef
            {
                Id = "snowball_drone", Name = "Snowball Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 25f, Radius = 0.37f, Speed = 2.0f,
                Move = MoveKind.ZigZag, P1 = 1.0f, Xp = 1, Score = 125, MeshId = "drone_snowball", Colour = 0xE3F2FD, ColourAccent = 0x4FC3F7,
                Emitters = new[]
                {
                    Pat.Aimed(3.9f).Rep(2, 0.22f).Look(BulletShape.Shard, 0).Every(2.7f, 0.9f),
                    Pat.Fan(2, 0.5f, 3.2f).Look(BulletShape.Bubble, 3).Size(0.24f).Chilling().Every(3.3f, 2.0f)
                }
            });
            Add(new EnemyDef
            {
                Id = "penguin_slider", Name = "Penguin Slider", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 19f, Radius = 0.34f, Speed = 2.6f,
                Move = MoveKind.Dive, P0 = 4.4f, Xp = 1, Score = 170, CoinChance = 0.3f, MeshId = "robot_penguin_slider", Colour = 0x263238, ColourAccent = 0xFFB300,
                Emitters = new[] { Pat.Fan(3, 0.6f, 3.5f).Look(BulletShape.Shard, 0).Tier(1).Every(9f, 1.2f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "penguin_captain", Name = "Penguin Captain", Archetype = EnemyArchetype.FormationLeader, WorldId = W, Health = 115f, Radius = 0.48f, Speed = 1.8f,
                Move = MoveKind.Strafe, P0 = 5.3f, P1 = 2.6f, P2 = 10f, Xp = 3, Score = 470, CoinChance = 0.3f, MeshId = "robot_penguin_captain", Colour = 0x37474F, ColourAccent = 0xFF7043,
                Emitters = new[]
                {
                    Pat.Alternating(5, 1.3f, 2.9f, 3, 0.45f).Look(BulletShape.Diamond, 1).Every(2.7f, 1.2f),
                    Pat.Aimed(4.1f, 3, 0.18f).Look(BulletShape.Shard, 0).Tier(1).Every(4.6f, 3.0f)
                }
            });
            Add(new EnemyDef
            {
                Id = "ice_golem", Name = "Ice Golem", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 150f, Radius = 0.55f, Speed = 1.5f,
                Move = MoveKind.EnterHover, P0 = 5.2f, P1 = 9f, Flags = EnemyFlags.Armoured | EnemyFlags.FreezeImmune, Armour = 0.25f, Xp = 4, Score = 520,
                MeshId = "golem_ice", Colour = 0x81D4FA, ColourAccent = 0xFFFFFF,
                Emitters = new[]
                {
                    Pat.Ring(10, 2.3f).Look(BulletShape.Shard, 1).Every(3.0f, 1.4f),
                    Pat.Burst(5, 0.9f, 2.8f).Look(BulletShape.Bubble, 3).Size(0.24f).Chilling().Every(4.2f, 2.6f)
                },
                DeathPattern = Pat.Ring(8, 2.2f).Look(BulletShape.Shard, 1).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "frost_wisp", Name = "Frost Wisp", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 42f, Radius = 0.36f, Speed = 2.2f,
                Move = MoveKind.Chase, P0 = 5.6f, P2 = 9f, Flags = EnemyFlags.FreezeImmune, Xp = 2, Score = 260, MeshId = "wisp_frost", Colour = 0xB3E5FC, ColourAccent = 0xE1BEE7,
                Emitters = new[] { Pat.Line(1, 2.7f).Look(BulletShape.Bubble, 3).Size(0.22f).Chilling().Every(1.7f, 1.2f) }
            });
            Add(new EnemyDef
            {
                Id = "aurora_sprite", Name = "Aurora Sprite", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 46f, Radius = 0.38f, Speed = 2.0f,
                Move = MoveKind.Teleport, P1 = 2.8f, P2 = 11f, Flags = EnemyFlags.FreezeImmune, Xp = 2, Score = 330, CoinChance = 0.2f,
                MeshId = "sprite_aurora", Colour = 0x69F0AE, ColourAccent = 0xEA80FC,
                Emitters = new[] { Pat.Ring(8, 2.3f).Look(BulletShape.Shard, 3).Every(2.5f, 1.4f) }
            });
            Add(new EnemyDef
            {
                Id = "ice_crystal_turret", Name = "Crystal Turret", Archetype = EnemyArchetype.Sniper, WorldId = W, Health = 76f, Radius = 0.42f, Speed = 0f,
                Move = MoveKind.Ground, Flags = EnemyFlags.Ground | EnemyFlags.FreezeImmune, Xp = 2, Score = 340, MeshId = "turret_ice_crystal", Colour = 0x80DEEA, ColourAccent = 0xE040FB,
                Emitters = new[]
                {
                    Pat.Aimed(5.6f).Tele(0.7f).Look(BulletShape.Shard, 1).Every(2.8f, 1.3f),
                    Pat.Fan(3, 0.6f, 3.2f).Look(BulletShape.Shard, 1).Tier(1).Every(4.4f, 2.9f)
                }
            });
            Add(new EnemyDef
            {
                Id = "ice_barrier_block", Name = "Ice Barrier", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 46f, Radius = 0.5f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Destructible | EnemyFlags.Ground | EnemyFlags.FreezeImmune | EnemyFlags.PullImmune, Xp = 1, Score = 80, CoinChance = 0.25f, HeartChance = 0.03f,
                MeshId = "obstacle_ice_block", Colour = 0xB3E5FC, ColourAccent = 0xFFFFFF
            });

            // ---- Mid-boss: Frostbite Yeti --------------------------------------------------------------
            // Shockwaves always have gaps; on Easy and Medium they also melt away before the bottom of the field.
            Add(new BossDef
            {
                Id = "frostbite_yeti", Name = "Frostbite Yeti", Title = "Snowball Champion of the North", WorldId = W, IsFinal = false,
                IntroLine = "SNOWBALL FIGHT! Last one standing gets all the oranges!", DefeatLine = "Brrr… all right, you win. Anyone for cocoa?",
                Description = "A woolly giant who loves a snowball fight. Its stomps send rings of ice across the field — slip through the gaps or drop back until they melt.",
                Health = 9000f, Radius = 1.2f, HoverY = 5.0f, MeshId = "boss_frostbite_yeti", IntroStyle = "avalanche_tumble", SoundSet = "yeti",
                Colour = 0xECEFF1, ColourAccent = 0x4FC3F7, ColourGlow = 0xE040FB, CoinReward = 85, Score = 30000,
                Modules = new[]
                {
                    Turret("Left Mitten", -1.5f, -0.4f, 0.4f, 0.07f, Pat.Aimed(3.3f).Look(BulletShape.Bubble, 3).Size(0.26f).Chilling().Every(3.0f, 2.2f)),
                    Turret("Right Mitten", 1.5f, -0.4f, 0.4f, 0.07f, Pat.Aimed(3.3f).Look(BulletShape.Bubble, 3).Size(0.26f).Chilling().Every(3.0f, 3.7f)),
                    WeakPoint("Ticklish Tummy", 0f, -1.0f, 0.36f)
                },
                Phases = new[]
                {
                    Phase("Snowball Fight", 0.52f, BossMoveKind.Hover, 1.0f, null,
                        Attack("Snowball Volley", 0.8f, 2.4f, 1.5f, Pat.Fan(5, 1.2f, 3.0f).Rep(3, 0.6f).Look(BulletShape.Bubble, 3).Size(0.26f).Chilling(),
                            Pat.Aimed(4.0f, 2, 0.2f).Rep(2, 1.0f).Look(BulletShape.Shard, 0).Tier(1)),
                        Attack("Ground Pound", 1.1f, 3.2f, 1.6f, Pat.Ring(8, 2.2f).Look(BulletShape.Shard, 1))
                            .Zones(Hz.Shockwave(3.2f, 4, 0.42f, 1.1f, 2.6f)),
                        Attack("Icicle Drop", 0.9f, 3.0f, 1.4f, Pat.Rain(3, 2.7f, 10, 0.28f).Look(BulletShape.Shard, 0)),
                        Attack("Slippery Slope", 1.0f, 3.0f, 1.5f, Pat.Fan(3, 0.7f, 3.4f).Rep(3, 0.8f).Look(BulletShape.Shard, 0))
                            .Zones(Hz.AtPlayer(ZoneKind.SlipperyIce, 1.8f, 0.8f, 4.5f)).Tier(1)),
                    Phase("Abominable Tantrum", 0.48f, BossMoveKind.Sweep, 0.7f, "NOW I'M ALL HOT AND BOTHERED! AND I HATE BEING HOT!",
                        Attack("Double Pound", 1.1f, 4.2f, 1.6f, Pat.Ring(10, 2.3f).Rep(2, 1.2f).Spun(0.3f).Look(BulletShape.Shard, 1))
                            .Zones(Hz.Shockwave(3.2f, 4, 0.42f, 1.1f, 2.6f), Hz.Shockwave(3.2f, 5, 0.36f, 2.3f, 2.6f)),
                        Attack("Avalanche", 1.0f, 4.0f, 1.5f, Pat.Wall(2.4f, 3, 1.3f, 1, 1.8f).Look(BulletShape.Square, 2)),
                        Attack("Frost Breath", 0.9f, 2.8f, 1.5f, Pat.Burst(9, 1.3f, 3.0f).Rep(3, 0.5f).Look(BulletShape.Bubble, 3).Size(0.24f).Chilling(),
                            Pat.Fan(3, 0.6f, 3.5f).Rep(2, 1.1f).Look(BulletShape.Shard, 0))
                            .Zones(IcePatch(0f, -3.0f, 2.0f, 4.5f)),
                        Attack("Snowman Squad", 0.8f, 2.0f, 1.8f).Summon("snowball_drone", 4),
                        Attack("Big Stomp", 1.2f, 4.0f, 1.6f, Pat.Cross(6, 2.9f, 4, 0.5f, 0.24f).Look(BulletShape.Shard, 1))
                            .Zones(Hz.Shockwave(3.3f, 6, 0.3f, 1.2f, 3.3f)).Tier(2))
                }
            });

            // ---- Final boss: Aurora Dragon -------------------------------------------------------------
            // Beam geometry: the dragon holds still while a beam sweeps, and every sweep stops well short of a wall,
            // so there is always a side (or a middle) that the light never reaches.
            Add(new BossDef
            {
                Id = "aurora_dragon", Name = "Aurora Dragon", Title = "Keeper of the Northern Lights", WorldId = W, IsFinal = true,
                IntroLine = "Ah, visitors! Do stay for the light show. I insist.", DefeatLine = "A splendid performance… yours, I mean. The lights are all yours.",
                Description = "A dragon of living crystal who paints the sky with sweeping beams and grows gardens of ice shards. Watch which way the light is turning.",
                Health = 20000f, Radius = 1.45f, HoverY = 5.0f, MeshId = "boss_aurora_dragon", IntroStyle = "aurora_ribbon_descend", SoundSet = "crystal_dragon",
                Colour = 0x80DEEA, ColourAccent = 0xEA80FC, ColourGlow = 0x69F0AE, CoinReward = 160, Score = 70000,
                Modules = new[]
                {
                    Turret("Left Wing Crystal", -2.0f, 0.1f, 0.46f, 0.07f, Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Shard, 1).Every(3.4f, 2.2f)),
                    Turret("Right Wing Crystal", 2.0f, 0.1f, 0.46f, 0.07f, Pat.Fan(3, 0.5f, 3.2f).Look(BulletShape.Shard, 1).Every(3.4f, 3.9f)),
                    WeakPoint("Heart Crystal", 0f, -1.15f, 0.38f)
                },
                Phases = new[]
                {
                    Phase("Northern Lights", 0.36f, BossMoveKind.Hover, 0.8f, null,
                        Attack("Frost Feathers", 0.8f, 2.4f, 1.5f, Pat.Fan(5, 1.2f, 3.2f).Rep(3, 0.6f).Look(BulletShape.Shard, 0)),
                        Attack("Aurora Sweep", 1.0f, 3.4f, 1.6f, Pat.Laser(0.55f, 2.2f, 0.26f, false, MathX.DownAngle - 0.14f).Look(BulletShape.Orb, 3)).Moving(BossMoveKind.Still),
                        Attack("Crystal Garden", 0.9f, 3.0f, 1.4f, Pat.Delayed(8, 2.8f, 5f, 1.1f, 3.3f, true).Look(BulletShape.Shard, 1)),
                        Attack("Aurora Return", 1.0f, 3.4f, 1.6f, Pat.Laser(0.55f, 2.2f, -0.26f, false, MathX.DownAngle + 0.14f).Look(BulletShape.Orb, 3)).Moving(BossMoveKind.Still),
                        Attack("Wing Shards", 0.9f, 2.6f, 1.4f, Pat.Line(3, 3.3f).Rep(3, 0.7f).Look(BulletShape.Shard, 0)).Modules().Tier(1)),
                    Phase("Crystal Storm", 0.34f, BossMoveKind.Sweep, 0.7f, "Let us grow something a little more… pointed.",
                        Attack("Crystal Lattice", 1.2f, 4.4f, 1.5f, Pat.Rain(3, 2.7f, 10, 0.32f).Look(BulletShape.Shard, 1))
                            .Zones(IceWall(-1.5f, -4.5f, 0.5f, 7f, 1.2f, 3.6f), IceWall(1.5f, -4.5f, 0.5f, 7f, 1.2f, 3.6f)),
                        Attack("Prism Spiral", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 24, 0.13f, 0.22f, 2.7f).Look(BulletShape.Shard, 0)),
                        Attack("Snow Flurry", 0.8f, 2.0f, 1.8f).Summon("snowball_drone", 4),
                        Attack("Chill Wind", 1.0f, 3.2f, 1.5f, Pat.Wave(4, 1.4f, 2.9f, 0.3f, 4.5f).Rep(4, 0.6f).Look(BulletShape.Bubble, 3).Size(0.24f).Chilling(),
                            Pat.Aimed(4.0f, 2, 0.2f).Rep(2, 1.2f).Look(BulletShape.Shard, 0))
                            .Zones(IcePatch(0f, -3.0f, 2.2f, 4.5f)),
                        Attack("Shatter", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Shard, 1)).Tier(2)),
                    Phase("Aurora Unbound", 0.30f, BossMoveKind.Hover, 1.0f, "Very well. The FULL light show!",
                        Attack("Twin Aurora", 1.0f, 3.4f, 1.6f, Pat.Laser(0.5f, 2.0f, 0.15f, false, MathX.DownAngle - 0.28f).Look(BulletShape.Orb, 3),
                            Pat.Laser(0.5f, 2.0f, -0.15f, false, MathX.DownAngle + 0.28f).Look(BulletShape.Orb, 2)).Moving(BossMoveKind.Still),
                        Attack("Crystal Crown", 0.9f, 3.2f, 1.5f, Pat.Delayed(10, 4.2f, 5f, 1.2f, 3.4f, true).Look(BulletShape.Shard, 1)),
                        Attack("Diamond Dust", 1.0f, 3.4f, 1.5f, Pat.Rain(3, 2.8f, 12, 0.28f).Look(BulletShape.Diamond, 0))
                            .Zones(IcePatch(-2.4f, -3.2f, 1.8f, 4.5f), IcePatch(2.4f, -3.2f, 1.8f, 4.5f)),
                        Attack("Grand Finale", 1.0f, 4.2f, 1.6f, Pat.Laser(0.55f, 2.4f, 0.22f, false, MathX.DownAngle - 0.14f).Look(BulletShape.Orb, 3),
                            Pat.Ring(10, 2.3f).Rep(2, 1.4f).Spun(0.3f).Look(BulletShape.Shard, 1)).Moving(BossMoveKind.Still).Tier(1))
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the frozen sea. Snowballs chill rather than hurt; the first ice barriers drift past.
            s.At(2.5f).Wave("snowball_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("snowball_drone", Formation.V, 7, 0f, 1.1f);
            s.At(10f).Wave("penguin_slider", Formation.Line, 3, 0f, 2.6f);
            s.At(13f).Wave("ice_barrier_block", Formation.Line, 4, 0f, 1.6f);
            s.At(15f).Wave("snowball_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(17f).Wave("snowball_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(19f).Zone(IcePatch(-2.4f, -3.4f, 1.8f, 8f));
            s.At(21f).Wave("penguin_slider", Formation.Line, 4, 0f, 2.2f);
            s.At(23f).Rescue(2f);
            s.At(25f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 4.6f);
            s.At(27f).Wave("snowball_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(28.5f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 6f);
            s.At(31f).Wave("frost_wisp", Formation.Line, 2, 0f, 4f);
            s.At(34f).Wave("ice_golem", Formation.Line, 2, 0f, 4.4f);
            s.At(36f).Zone(IceWall(0f, -4.5f, 0.5f, 6f, 1.6f, 6f));
            s.At(38f).Wave("penguin_slider", Formation.Pincer, 6, 0f, 1f, 0.4f, 3f);
            s.At(39.5f).Wave("snowball_drone", Formation.Line, 5, 0f, 1.5f);
            s.At(41f).Wave("ice_barrier_block", Formation.Line, 5, 0f, 1.6f);
            s.At(43f).Wave("snowball_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(46f).Wave("penguin_captain", Formation.Single, 1, 0f);
            s.At(47f).Wave("penguin_slider", Formation.V, 4, 0f, 1.6f);
            s.At(49f).Pickup(PickupKind.ZenOrange, -1.5f);
            // ---- Act 2: the ice castle. Captains lead penguin squads; sprites blink about; the floor gets slippery.
            s.At(51f).Wave("ice_golem", Formation.Line, 2, 0f, 4.8f);
            s.At(52f).Wave("snowball_drone", Formation.Stream, 6, -2.8f, 1f, 0.4f);
            s.At(53f).Zone(IcePatch(2.4f, -3.4f, 1.8f, 8f));
            s.At(54f).Wave("aurora_sprite", Formation.Line, 2, 0f, 4f);
            s.At(57f).Rescue(-2.4f);
            s.At(59f).Wave("snowball_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(60.5f).Wave("penguin_captain", Formation.Single, 1, 0f);
            s.At(62f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 5.4f);
            s.At(64f).Zone(IceWall(-2.4f, -2.2f, 4.2f, 0.5f, 1.6f, 6f));
            s.At(65f).Wave("frost_wisp", Formation.Line, 3, 0f, 3f);
            s.At(66.5f).Wave("snowball_drone", Formation.Line, 5, 0f, 1.5f);
            s.At(68f).Wave("penguin_slider", Formation.Pincer, 6, 0f, 1f, 0.4f, 3.2f);
            s.At(71f).Wave("snowball_drone", Formation.V, 7, 0f, 1.1f);
            s.At(72.5f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 6f);
            s.At(74f).Elite("ice_golem", 0f);
            s.At(76f).Wave("ice_barrier_block", Formation.Line, 5, 0f, 1.6f);
            s.At(78f).Wave("penguin_captain", Formation.Line, 2, 0f, 4.6f);
            s.At(79f).Wave("penguin_slider", Formation.Line, 4, 0f, 2f);
            s.At(80.5f).Wave("snowball_drone", Formation.Stream, 6, 2.8f, 1f, 0.4f);
            s.At(82f).Zone(IcePatch(0f, -3.6f, 2.0f, 8f));
            s.At(83f).Wave("snowball_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(86f).Rescue(0.5f);
            s.At(88f).Wave("aurora_sprite", Formation.Line, 3, 0f, 3f);
            s.At(89.5f).Wave("ice_golem", Formation.Single, 1, 0f);
            s.At(91f).Wave("ice_crystal_turret", Formation.Line, 3, 0f, 3f);
            s.At(94f).Wave("ice_golem", Formation.Line, 2, 0f, 3.6f);
            s.At(95f).Wave("snowball_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(96f).Zone(IceWall(2.4f, -2.2f, 4.2f, 0.5f, 1.6f, 6f));
            s.At(97f).Wave("frost_wisp", Formation.Line, 2, 0f, 5f);
            s.At(99f).Wave("snowball_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(100f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 5f);
            s.Tiers(2);
            s.At(101f).Wave("penguin_slider", Formation.Pincer, 4, 0f, 1f, 0.4f, 3.4f);
            s.AllTiers();
            s.At(103f).Wave("ice_barrier_block", Formation.Line, 4, 0f, 1.8f);
            s.At(105f).Wave("penguin_captain", Formation.Single, 1, 0f);
            s.At(106f).Wave("snowball_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(107.5f).Wave("ice_golem", Formation.Line, 2, 0f, 4.8f);
            s.At(109f).Wave("aurora_sprite", Formation.Line, 2, 0f, 5f);
            s.At(110.5f).Wave("penguin_slider", Formation.Line, 4, 0f, 2.2f);
            s.At(112f).Wave("snowball_drone", Formation.V, 9, 0f, 1.0f);
            s.At(118f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: beneath the aurora. Ice walls and black ice together, denser squads and two elites.
            s.Wait(2f).Pickup(PickupKind.Bomb, 0f);
            s.Wait(2f).Wave("snowball_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Wave("ice_golem", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(IceWall(0f, -4.5f, 0.5f, 6f, 1.4f, 7f));
            s.Wait(1f).Wave("ice_barrier_block", Formation.Line, 5, 0f, 1.6f);
            s.Wait(1f).Wave("penguin_slider", Formation.Line, 5, 0f, 1.8f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(0.5f).Wave("snowball_drone", Formation.Line, 5, 0f, 1.5f);
            s.Wait(1f).Wave("ice_crystal_turret", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("snowball_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("snowball_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("frost_wisp", Formation.Line, 3, 0f, 2.6f);
            s.Wait(1f).Zone(IcePatch(-2.2f, -3.4f, 2.0f, 8f));
            s.Wait(2f).Elite("penguin_captain", 0f);
            s.Wait(1f).Wave("penguin_slider", Formation.Pincer, 6, 0f, 1f, 0.4f, 3.2f);
            s.Wait(3f).Wave("aurora_sprite", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Wave("ice_golem", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(0.5f).Wave("snowball_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("snowball_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(IceWall(-2.4f, -2.2f, 4.2f, 0.5f, 1.4f, 6f));
            s.Wait(2f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("penguin_captain", Formation.Single, 1, 0f);
            s.Wait(0.5f).Wave("ice_barrier_block", Formation.Line, 4, 0f, 1.8f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, 1.5f);
            s.Wait(1f).Wave("snowball_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("penguin_captain", Formation.Line, 2, 0f, 4.4f);
            s.Wait(0.5f).Wave("ice_crystal_turret", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(IcePatch(2.2f, -3.4f, 2.0f, 8f));
            s.Wait(1f).Wave("penguin_slider", Formation.V, 5, 0f, 1.5f);
            s.Wait(0.5f).Wave("frost_wisp", Formation.Line, 2, 0f, 5f);
            s.Tiers(2);
            s.Wait(1f).Wave("ice_crystal_turret", Formation.Line, 2, 0f, 6f);
            s.AllTiers();
            s.Wait(3f).Rescue(0.8f);
            s.Wait(1f).Elite("ice_golem", -1.5f);
            s.Wait(1f).Wave("aurora_sprite", Formation.Line, 2, 0f, 4.6f);
            s.Wait(3f).Wave("penguin_slider", Formation.Line, 5, 0f, 1.8f);
            s.Wait(1f).Wave("snowball_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Zone(IceWall(2.4f, -2.2f, 4.2f, 0.5f, 1.4f, 6f));
            s.Wait(1f).Wave("ice_golem", Formation.Line, 2, 0f, 4.2f);
            s.Wait(0.5f).Wave("snowball_drone", Formation.Line, 5, 0f, 1.5f);
            s.Wait(2f).Wave("frost_wisp", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Wave("snowball_drone", Formation.Staggered, 10, 0f, 1.1f, 0.35f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Frost Kingdom", Subtitle = "Keep a cool head",
                Description = "Ice castles on a frozen sea, lit by the northern lights. The snowmen have declared a snowball fight on everybody — and the aurora itself seems to be watching.",
                EnemyIds = new[] { "snowball_drone", "penguin_slider", "penguin_captain", "ice_golem", "frost_wisp", "aurora_sprite", "ice_crystal_turret", "ice_barrier_block" },
                MidBossId = "frostbite_yeti", FinalBossId = "aurora_dragon",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 6f, "Rescue all 6 snow friends"),
                    Obj(ObjectiveKind.NoDamage, 2f, "Lose no more than 2 hearts"),
                    Obj(ObjectiveKind.UnderTime, 480f, "Finish within 8 minutes")
                },
                Story = new[]
                {
                    "Snowdrop: Frost Kingdom — my favourite! Careful, though: the snowballs won't hurt, but they will slow you right down.",
                    "Nova: Something very large and very woolly is rolling a very big snowball. I think it wants to play.",
                    "Clementine: The fifth fragment glows inside the aurora, and a crystal dragon keeps the lights. Watch which way the beams turn!"
                },
                MechanicNotes = new[]
                {
                    "Snowballs chill your aircraft instead of costing a heart — but a chilled aircraft is slow, so the next shot is harder to dodge.",
                    "Black ice makes you skid. Steer early and gently while you are on it.",
                    "Ice walls freeze into place after a warning and drifting ice barriers can be shot apart. Fly round or blast through."
                },
                FragmentName = "Fragment of Calm", MusicId = "music_frost_kingdom", EnvironmentId = "env_frost_kingdom",
                HostilePalette = new uint[] { 0xE0218A, 0x7B2FF7, 0xFF2D55, 0x00B36B },
                SkyTop = 0x14204F, SkyBottom = 0x5C7FD6, Ground = 0xE8F4FF, Accent = 0x7CFFCB, Fog = 0xD9ECFF,
                ScrollSpeed = 2.3f, CoinReward = 200, UnlocksAircraftId = "frost_glider", EnemyHealthScale = 1.2f, BulletSpeedScale = 1.06f,
                Hazards = new[]
                {
                    IcePatch(0f, -3.4f, 2.0f, 7f),
                    IceWall(-2.4f, -2.2f, 4.2f, 0.5f, 1.6f, 5f),
                    IceWall(2.4f, -2.2f, 4.2f, 0.5f, 1.6f, 5f)
                },
                BonusPickup = PickupKind.Bomb
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
