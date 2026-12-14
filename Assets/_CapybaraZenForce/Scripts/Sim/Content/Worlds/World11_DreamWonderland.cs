using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 11 — Dream Wonderland
        //  Floating libraries, giant toys and instruments that play themselves.
        //  Mechanics: reversible shots that turn round when the dream bell tolls, toy drums that
        //  bounce hostile fire, dream portals that re-route it, a carousel that sweeps the lanes.
        //  Bullet language: a hollow Ring in palette 3 (pale lilac) is ALWAYS a shot that comes
        //  back — nothing else in this world uses that shape and colour together. In the mission
        //  the dream bell (a scripted Reverse) turns them round; in the Dream Eater's fight, where
        //  the mission script is paused, "dream mirrors" low in the field bounce them back up.
        // =========================================================================================
        static partial void BuildWorld11()
        {
            const string W = "dream_wonderland";

            // Marks a pattern as a "returning" shot: the one look reserved for shots that turn round.
            PatternDef Returning(PatternDef p) => p.Reversing().Look(BulletShape.Ring, 3);

            // A dream mirror: a bumper below the usual flying height that sends hostile shots back up the field.
            // MirrorLeft / MirrorRight are the firing angles from the Dream Eater's hover point to each mirror.
            // Only one mirror is ever up at a time, and it never outlives its own attack.
            const float MirrorX = 2.4f, MirrorY = -6.6f, MirrorLeft = -1.7875f, MirrorRight = -1.3541f;
            ZoneSpawn Mirror(float side, float duration) => Hz.Bumper(MirrorX * side, MirrorY, 1.0f, 0.8f, duration);

            Add(new EnemyDef
            {
                Id = "windup_soldier", Name = "Wind-Up Soldier", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 20f, Radius = 0.36f, Speed = 1.9f,
                Move = MoveKind.ZigZag, P1 = 0.9f, Xp = 1, Score = 120, MeshId = "soldier_windup", Colour = 0xD64550, ColourAccent = 0x5CE6FF,
                Emitters = new[] { Pat.Aimed(3.4f).Rep(2, 0.26f).Look(BulletShape.Needle, 0).Every(2.8f, 1.0f), Pat.Fan(3, 0.6f, 2.9f).Look(BulletShape.Needle, 0).Tier(1).Every(2.8f, 2.4f) }
            });
            Add(new EnemyDef
            {
                Id = "paper_dart", Name = "Paper Dart", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 14f, Radius = 0.32f, Speed = 4.6f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 160, CoinChance = 0.25f, MeshId = "dart_paper", Colour = 0xF7F3E8, ColourAccent = 0xFF6FB1,
                Emitters = new[] { Pat.Fan(2, 0.3f, 3.2f).Look(BulletShape.Needle, 0).Tier(1).Every(2.0f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "pillow_puff", Name = "Grumpy Pillow", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 135f, Radius = 0.54f, Speed = 1.5f,
                Move = MoveKind.EnterHover, P0 = 4.9f, P1 = 8f, Xp = 3, Score = 450, MeshId = "pillow_grumpy", Colour = 0xBFD7FF, ColourAccent = 0xB8FF5A,
                Emitters = new[]
                {
                    Pat.Burst(8, 1.4f, 2.4f).Look(BulletShape.Petal, 2).Every(3.2f, 1.4f),
                    Pat.Ring(10, 2.0f).Look(BulletShape.Petal, 2).Tier(1).Every(3.2f, 3.0f)
                },
                DeathPattern = Pat.Ring(10, 2.2f).Look(BulletShape.Petal, 2).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "nightmare_puppet", Name = "Nightmare Puppet", Archetype = EnemyArchetype.FormationLeader, WorldId = W, Health = 60f, Radius = 0.44f, Speed = 1.8f,
                Move = MoveKind.Strafe, P0 = 5.2f, P1 = 2.2f, P2 = 11f, Xp = 2, Score = 380, MeshId = "puppet_nightmare", Colour = 0x5B3A8C, ColourAccent = 0xF4ECFF,
                Emitters = new[] { Returning(Pat.Fan(5, 1.2f, 2.6f).Rep(2, 0.5f)).Every(3.0f, 1.3f), Returning(Pat.Ring(8, 2.2f)).Tier(1).Every(6.0f, 3.9f) }
            });
            Add(new EnemyDef
            {
                Id = "lullaby_moth", Name = "Lullaby Moth", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 26f, Radius = 0.38f, Speed = 1.8f,
                Move = MoveKind.Sine, P0 = 1.1f, P1 = 1.8f, Xp = 1, Score = 180, MeshId = "moth_lullaby", Colour = 0x9AD0F5, ColourAccent = 0xFF6FB1,
                Emitters = new[] { Pat.Wave(2, 0.5f, 2.6f, 0.5f, 2.4f).Look(BulletShape.Orb, 1).Every(2.6f, 1.2f), Pat.Wave(3, 0.9f, 2.4f, 0.5f, 2.4f).Look(BulletShape.Orb, 1).Tier(1).Every(2.6f, 2.5f) }
            });
            Add(new EnemyDef
            {
                Id = "toybox_jack", Name = "Jack-in-the-Box", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 85f, Radius = 0.48f, Speed = 1.9f,
                Move = MoveKind.Bounce, P0 = 1f, Flags = EnemyFlags.Armoured, Armour = 0.3f, Xp = 3, Score = 420, MeshId = "jack_toybox", Colour = 0xE2574C, ColourAccent = 0xB8FF5A,
                Emitters = new[] { Pat.Ring(6, 2.1f).Bouncy(1).Look(BulletShape.Star, 1).Every(3.0f, 1.6f) },
                SpawnOnDeathId = "windup_soldier", SpawnOnDeathCount = 2
            });
            Add(new EnemyDef
            {
                Id = "music_box_mender", Name = "Music-Box Mender", Archetype = EnemyArchetype.SupportDrone, WorldId = W, Health = 48f, Radius = 0.4f, Speed = 1.6f,
                Move = MoveKind.Orbit, P0 = 1.0f, P1 = 1.3f, Flags = EnemyFlags.Healer, ShieldRadius = 2.4f, Xp = 2, Score = 340, CoinChance = 0.3f, MeshId = "musicbox_mender",
                Colour = 0xF2C6DE, ColourAccent = 0x5CE6FF,
                Emitters = new[] { Pat.Aimed(3.0f).Look(BulletShape.Needle, 0).Tier(1).Every(3.2f, 2.0f) }
            });
            Add(new EnemyDef
            {
                Id = "drifting_bookcase", Name = "Runaway Bookcase", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.6f, Speed = 1.3f, Move = MoveKind.Drift, P0 = 0.8f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "obstacle_bookcase", Colour = 0x8A5A44, ColourAccent = 0xF4ECFF
            });

            // ---- Mid-boss: The Clockwork Teddy -----------------------------------------------------------
            // A wind-up toy: everything it does keeps strict time.
            Add(new BossDef
            {
                Id = "clockwork_teddy", Name = "The Clockwork Teddy", Title = "Wound Far Too Tight", WorldId = W, IsFinal = false,
                IntroLine = "Tick. Tock. Time for a great big hug!", DefeatLine = "Tick… tock… somebody wind me up again…?",
                Description = "A giant wind-up bear that marches, crashes its cymbals and fires in strict time. Count the beat and the gaps appear.",
                Health = 5300f, Radius = 1.1f, HoverY = 4.0f, MeshId = "boss_clockwork_teddy", IntroStyle = "windup_march", SoundSet = "clockwork",
                Colour = 0xB07A4A, ColourAccent = 0x5CE6FF, ColourGlow = 0xFF6FB1, CoinReward = 85, Score = 28000,
                Modules = new[]
                {
                    Turret("Left Cymbal", -1.35f, -0.2f, 0.36f, 0.07f, Pat.Fan(3, 0.5f, 2.9f).Look(BulletShape.Star, 1).Every(3.6f, 2.0f)),
                    Turret("Right Cymbal", 1.35f, -0.2f, 0.36f, 0.07f, Pat.Fan(3, 0.5f, 2.9f).Look(BulletShape.Star, 1).Every(3.6f, 3.8f)),
                    WeakPoint("Ticking Heart", 0f, -0.8f, 0.32f)
                },
                Phases = new[]
                {
                    Phase("Wound Tight", 0.5f, BossMoveKind.Sweep, 0.9f, null,
                        Attack("Tick-Tock March", 0.8f, 3.0f, 1.5f, Pat.Alternating(6, 1.6f, 2.7f, 5, 0.5f).Look(BulletShape.Square, 0), Pat.Aimed(3.6f, 3, 0.75f).Look(BulletShape.Needle, 0).Tier(1)),
                        Attack("Cymbal Crash", 1.0f, 2.4f, 1.5f, Pat.Ring(8, 2.3f).Rep(2, 0.9f).Spun(0.2f).Look(BulletShape.Star, 1)).Modules(),
                        Attack("Toy Parade", 0.8f, 2.0f, 1.8f).Summon("windup_soldier", 3),
                        Attack("Second Hand", 0.9f, 3.0f, 1.4f, Pat.Cross(4, 2.7f, 7, 0.36f, 0.22f).Look(BulletShape.Square, 0)).Tier(1)),
                    Phase("Overwound", 0.5f, BossMoveKind.Bounce, 0.9f, "Tick. Tick. TICK!",
                        Attack("Spring Burst", 0.8f, 2.8f, 1.5f, Pat.Burst(12, 1.3f, 2.9f).Rep(3, 0.8f).Look(BulletShape.Star, 1), Pat.Ring(10, 2.0f).Tele(0.4f).Look(BulletShape.Orb, 1).Tier(1)),
                        Attack("Building Blocks", 1.0f, 3.8f, 1.5f, Pat.Wall(2.2f, 3, 1.15f, 2, 1.8f).Look(BulletShape.Square, 0)).Moving(BossMoveKind.Still),
                        Attack("Music-Box Spiral", 0.9f, 3.6f, 1.5f, Pat.Spiral(4, 20, 0.16f, 0.24f, 2.5f).Look(BulletShape.Orb, 1), Pat.Fan(3, 0.5f, 3.3f).Rep(2, 1.5f).Look(BulletShape.Needle, 0).Tier(1)),
                        Attack("Cymbal Encore", 1.0f, 2.8f, 1.5f, Pat.Ring(10, 2.4f).Rep(3, 0.7f).Spun(0.3f).Look(BulletShape.Star, 1)).Modules().Moving(BossMoveKind.Still),
                        Attack("Mainspring", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 22, 0.14f, 0.2f, 2.5f).Look(BulletShape.Square, 0)).Tier(2))
                }
            });

            // ---- Final boss: Dream Eater -----------------------------------------------------------------
            // Four dream forms, each with its own pattern family. Its pale ring shots always come back: it spits them
            // into a dream mirror, which scatters them back up the field.
            Add(new BossDef
            {
                Id = "dream_eater", Name = "Dream Eater", Title = "The Thief of Sweet Dreams", WorldId = W, IsFinal = true,
                IntroLine = "Such delicious dreams. I shall have them all.", DefeatLine = "Oh… bother. I do believe… I am waking up…",
                Description = "A shapeshifter that feasts on dreams, wearing each stolen one in turn: a cuddly cloud, a toy-box tyrant, a midnight orchestra and, at last, its own hungry self.",
                Health = 11500f, Radius = 1.3f, HoverY = 4.3f, MeshId = "boss_dream_eater", IntroStyle = "storybook_unfold", SoundSet = "dream",
                Colour = 0x6B4FA8, ColourAccent = 0xFF6FB1, ColourGlow = 0xF4ECFF, CoinReward = 160, Score = 66000,
                Modules = new[]
                {
                    Turret("Left Dream Bubble", -1.55f, -0.45f, 0.34f, 0.06f, Pat.Aimed(2.6f).Look(BulletShape.Bubble, 0).Every(3.2f, 1.8f)),
                    Turret("Right Dream Bubble", 1.55f, -0.45f, 0.34f, 0.06f, Pat.Aimed(2.6f).Look(BulletShape.Bubble, 0).Every(3.2f, 3.4f)),
                    WeakPoint("Dream Core", 0f, -0.95f, 0.34f)
                },
                Phases = new[]
                {
                    new BossPhaseDef
                    {
                        Name = "The Cuddly Cloud", HealthFraction = 0.26f, Move = BossMoveKind.Hover, MoveSpeed = 1.0f, FormId = "cloud", Scale = 1.0f,
                        Attacks = new[]
                        {
                            Attack("Pillow Rain", 0.8f, 3.4f, 1.5f, Pat.Rain(5, 2.4f, 6, 0.5f).Look(BulletShape.Bubble, 0), Pat.Fan(5, 1.4f, 2.7f).Rep(2, 1.5f).Look(BulletShape.Orb, 1).Tier(1)),
                            Attack("Counting Sheep", 0.9f, 3.2f, 1.4f, Pat.Wave(7, 2.0f, 2.5f, 0.6f, 2.2f).Rep(3, 0.9f).Look(BulletShape.Orb, 1)),
                            Attack("Recurring Dream", 1.0f, 3.8f, 1.6f, Returning(Pat.Fan(5, 0.16f, 3.4f, false).At(MirrorLeft).Rep(3, 0.8f)))
                                .Moving(BossMoveKind.Still).Zones(Mirror(-1f, 5.2f)),
                            Attack("Drifting Off", 0.9f, 3.0f, 1.4f, Pat.Homing(3, 2.2f, 1.5f, 2.0f).Rep(2, 1.2f).Look(BulletShape.Bubble, 0)).Tier(1)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "The Toy-Box Tyrant", HealthFraction = 0.26f, Move = BossMoveKind.Sweep, MoveSpeed = 1.0f, FormId = "toybox", Scale = 1.15f,
                        TransitionLine = "Shall we play a game instead?",
                        Attacks = new[]
                        {
                            Attack("Bouncing Balls", 0.9f, 3.4f, 1.5f, Pat.Fan(6, 1.9f, 2.7f, false).Bouncy(2).Rep(3, 0.9f).Look(BulletShape.Star, 1))
                                .Zones(Hz.Bumper(-2.4f, 0.4f, 0.8f, 0.7f, 4.0f), Hz.Bumper(2.4f, 0.4f, 0.8f, 0.7f, 4.0f)),
                            Attack("Building Blocks", 1.0f, 3.8f, 1.5f, Pat.Wall(2.3f, 3, 1.15f, 2, 1.8f).Look(BulletShape.Square, 0), Pat.Aimed(3.6f, 3, 1.1f).Look(BulletShape.Needle, 0).Tier(1)).Moving(BossMoveKind.Still),
                            Attack("Toy Parade", 0.8f, 2.0f, 1.8f).Summon("windup_soldier", 4),
                            Attack("Spinning Top", 0.9f, 3.2f, 1.4f, Pat.Cross(6, 2.7f, 8, 0.32f, 0.2f).Look(BulletShape.Square, 0)).Tier(1)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "The Midnight Orchestra", HealthFraction = 0.24f, Move = BossMoveKind.Hover, MoveSpeed = 1.0f, FormId = "orchestra", Scale = 1.25f,
                        TransitionLine = "And now… the lullaby.",
                        Attacks = new[]
                        {
                            Attack("Crescendo", 0.9f, 3.4f, 1.5f, Pat.Expanding(14, 1.2f, 1.5f).Rep(3, 1.0f).Spun(0.22f).Look(BulletShape.Orb, 1), Pat.Aimed(3.6f, 2, 0.9f).Look(BulletShape.Needle, 0).Tier(1)),
                            Attack("Harp Strings", 1.0f, 2.4f, 1.5f, Pat.Laser(0.6f, 1.3f, 0f, true), Pat.Fan(5, 2.0f, 2.5f, false).Look(BulletShape.Petal, 2).Tier(1)).Moving(BossMoveKind.Still),
                            Attack("Portal Duet", 1.0f, 3.6f, 1.5f, Pat.Fan(7, 2.0f, 2.5f, false).Rep(4, 0.75f).Spun(0.12f).Tele(0.3f).Look(BulletShape.Petal, 2))
                                .Moving(BossMoveKind.Still).Zones(Hz.Portal(-2.4f, 0.8f, 4.0f, 2.5f, 1.0f, 0.6f, 4.2f)),
                            Attack("Refrain", 1.0f, 3.8f, 1.6f, Returning(Pat.Fan(5, 0.16f, 3.4f, false).At(MirrorRight).Rep(3, 0.8f)), Pat.Aimed(3.6f, 3, 0.9f).Look(BulletShape.Needle, 0).Tier(1))
                                .Moving(BossMoveKind.Still).Zones(Mirror(1f, 5.2f)),
                            Attack("Fortissimo", 0.9f, 3.4f, 1.4f, Pat.Spiral(5, 22, 0.15f, 0.21f, 2.5f).Look(BulletShape.Orb, 1)).Tier(2)
                        }
                    },
                    new BossPhaseDef
                    {
                        Name = "The Hungry Dark", HealthFraction = 0.24f, Move = BossMoveKind.Still, MoveSpeed = 1.0f, FormId = "true_form", Scale = 1.4f,
                        TransitionLine = "Enough games. I am STILL hungry!",
                        Attacks = new[]
                        {
                            Attack("Recurring Nightmare", 1.0f, 3.8f, 1.6f,
                                    Returning(Pat.Fan(6, 0.18f, 3.4f, false).At(MirrorLeft).Rep(3, 0.8f)),
                                    Pat.Ring(10, 2.0f).Tele(0.6f).Look(BulletShape.Orb, 1),
                                    Pat.Aimed(3.6f, 2, 1.4f).Look(BulletShape.Needle, 0).Tier(1))
                                .Zones(Mirror(-1f, 5.2f)),
                            Attack("Big Yawn", 1.1f, 3.6f, 1.5f, Pat.Ring(10, 1.9f).Look(BulletShape.Orb, 1)).Zones(Hz.Shockwave(3.0f, 4, 0.5f, 1.1f, 3.4f)),
                            Attack("Kaleidoscope", 1.0f, 4.4f, 1.5f, Pat.DoubleSpiral(2, 26, 0.14f, 0.18f, 2.4f).Look(BulletShape.Orb, 1), Pat.Ring(10, 1.8f).Rep(2, 2.0f).Look(BulletShape.Petal, 2).Tier(1)),
                            Attack("…and Again", 1.0f, 3.8f, 1.6f,
                                    Returning(Pat.Fan(6, 0.18f, 3.4f, false).At(MirrorRight).Rep(3, 0.8f)),
                                    Pat.Ring(10, 2.0f).Tele(0.6f).Look(BulletShape.Orb, 1),
                                    Pat.Aimed(3.6f, 2, 1.4f).Look(BulletShape.Needle, 0).Tier(1))
                                .Zones(Mirror(1f, 5.2f)),
                            Attack("Second Helping", 1.0f, 3.4f, 1.5f, Pat.Delayed(9, 2.4f, 2.4f, 1.0f, 3.3f, true).Rep(2, 1.4f).Look(BulletShape.Bubble, 0)),
                            Attack("Wake-Up Call", 1.0f, 4.0f, 1.5f, Pat.Wall(2.4f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 0), Pat.Fan(3, 0.6f, 3.6f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(2)
                        }
                    }
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the floating library. Toys first, then the first pale rings — and the first toll of the dream bell.
            s.At(2.5f).Wave("windup_soldier", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("lullaby_moth", Formation.V, 5, 0f, 1.3f);
            s.At(10f).Wave("paper_dart", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(13f).Wave("nightmare_puppet", Formation.Line, 2, 0f, 4.4f);
            s.At(17f).Reverse();
            s.At(18f).Wave("windup_soldier", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(21f).Wave("paper_dart", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(23f).Rescue(-2f);
            s.At(25f).Zone(Hz.Bumper(-2.2f, 1.2f, 0.9f, 1.4f, 9f));
            s.At(25f).Zone(Hz.Bumper(2.2f, 2.6f, 0.9f, 1.4f, 9f));
            s.At(26f).Wave("pillow_puff", Formation.Line, 2, 0f, 4.4f);
            s.At(29f).Wave("lullaby_moth", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(33f).Wave("toybox_jack", Formation.Line, 2, 0f, 4f);
            s.At(36f).Wave("windup_soldier", Formation.Arc, 7, 0f, 1.0f, 0.25f);
            s.At(39f).Wave("drifting_bookcase", Formation.Line, 2, 0f, 4f, 0.8f, 1f);
            s.At(41f).Wave("nightmare_puppet", Formation.Line, 3, 0f, 2.8f);
            s.At(42f).Wave("music_box_mender", Formation.Single, 1, 0f);
            s.At(45.5f).Reverse();
            s.At(47f).Wave("paper_dart", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(50f).Wave("windup_soldier", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(53f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the toy room. Drums, a dream portal, the carousel — and puppets behind the pillows.
            s.At(55f).Wave("pillow_puff", Formation.Line, 3, 0f, 2.9f);
            s.At(57f).Wave("paper_dart", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(60f).Rescue(2.4f);
            s.At(62f).Wave("windup_soldier", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.Tiers(1).Wave("paper_dart", Formation.Stream, 5, 0f, 1f, 0.35f, -1f).AllTiers();
            s.At(66f).Zone(Hz.Portal(-2.4f, 0.8f, 4.0f, 2.5f, 1.0f, 1.4f, 10f));
            s.At(67f).Wave("nightmare_puppet", Formation.Line, 2, 0f, 5.6f);
            s.At(68f).Wave("lullaby_moth", Formation.Line, 4, 0f, 2.2f);
            s.At(71.5f).Reverse();
            s.At(73f).Wave("toybox_jack", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(76f).Wave("windup_soldier", Formation.V, 7, 0f, 1.1f);
            s.At(79f).Zone(Hz.BarrierAt(0f, 2.2f, 2, 0.5f, 2.3f, 0.45f, 0.8f, 1.5f, 9f));
            s.At(80f).Elite("pillow_puff", 0f);
            s.At(81f).Wave("music_box_mender", Formation.Line, 2, 0f, 3.6f);
            s.At(84f).Wave("paper_dart", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(88f).Wave("lullaby_moth", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.Tiers(1).Wave("nightmare_puppet", Formation.Single, 1, 0f).AllTiers();
            s.At(91f).Rescue(-0.5f);
            s.At(93f).Wave("nightmare_puppet", Formation.Line, 3, 0f, 2.8f);
            s.At(94f).Wave("drifting_bookcase", Formation.Line, 3, 0f, 2.8f, 0.7f, -1f);
            s.At(97.5f).Reverse();
            s.At(99f).Wave("pillow_puff", Formation.V, 3, 0f, 2.4f);
            s.At(102f).Wave("paper_dart", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(104f).Zone(Hz.Bumper(-3.0f, 2.0f, 0.9f, 1.3f, 9f, 0.5f));
            s.At(105f).Wave("toybox_jack", Formation.Line, 3, 0f, 2.6f);
            s.At(108f).Wave("windup_soldier", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.Tiers(1).Wave("pillow_puff", Formation.Line, 2, 0f, 6f).AllTiers();
            s.At(112f).Wave("lullaby_moth", Formation.V, 7, 0f, 1.1f);
            s.At(114f).Wave("nightmare_puppet", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(118f).Reverse();
            s.At(119f).Wave("windup_soldier", Formation.Stream, 7, -2.6f, 1f, 0.35f);
            s.At(121f).Elite("toybox_jack", 1.2f);
            s.At(123f).Wave("paper_dart", Formation.Stream, 6, 0f, 1f, 0.3f, 1f);
            s.At(130f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the midnight orchestra pit. Everything at once: portals beside drums, the bell tolling over mixed squads.
            s.Wait(2f).Pickup(PickupKind.ShieldCell, 0f);
            s.Wait(2f).Wave("windup_soldier", Formation.V, 9, 0f, 1.0f);
            s.Wait(3f).Zone(Hz.Bumper(3.0f, 1.6f, 0.9f, 1.3f, 9f, -0.5f));
            s.Wait(0f).Wave("pillow_puff", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("drifting_bookcase", Formation.Line, 3, 0f, 3f, 0.6f, 1f);
            s.Wait(1f).Wave("paper_dart", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("nightmare_puppet", Formation.Line, 3, 0f, 2.8f);
            s.Wait(0.5f).Wave("music_box_mender", Formation.Line, 2, 0f, 5f);
            s.Wait(2.5f).Wave("lullaby_moth", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Reverse();
            s.Wait(0.5f).Wave("lullaby_moth", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Zone(Hz.Portal(2.4f, 0.8f, -4.0f, 2.5f, 1.0f, 1.3f, 10f));
            s.Wait(0f).Wave("toybox_jack", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Wave("windup_soldier", Formation.Line, 6, 0f, 1.4f);
            s.Tiers(1).Wave("lullaby_moth", Formation.Line, 4, 0f, 2.4f).AllTiers();
            s.Wait(3f).Elite("nightmare_puppet", 0f);
            s.Wait(1f).Wave("paper_dart", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(3.5f).Reverse();
            s.Wait(0.5f).Wave("pillow_puff", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(1f).Zone(Hz.BarrierAt(-1.6f, 2.4f, 2, 0.5f, 2.2f, 0.45f, -0.85f, 1.5f, 9f));
            s.Wait(2f).Rescue(-2.6f);
            s.Wait(1f).Wave("windup_soldier", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Tiers(1).Wave("paper_dart", Formation.Stream, 6, 0f, 1f, 0.3f, 1f).AllTiers();
            s.Wait(4f).Wave("nightmare_puppet", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("drifting_bookcase", Formation.Line, 2, 0f, 2.5f, 0.8f, -1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(0.5f).Reverse();
            s.Wait(0.5f).Wave("lullaby_moth", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("paper_dart", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(2f).Zone(Hz.Bumper(-2.4f, 1.0f, 0.9f, 1.3f, 10f));
            s.Wait(0f).Zone(Hz.Bumper(2.4f, 2.4f, 0.9f, 1.3f, 10f));
            s.Wait(0f).Wave("toybox_jack", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(0.5f).Wave("music_box_mender", Formation.Line, 2, 0f, 4f);
            s.Wait(4f).Rescue(0.8f);
            s.Wait(1f).Elite("pillow_puff", -1.5f);
            s.Wait(1f).Wave("paper_dart", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(3f).Wave("windup_soldier", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("nightmare_puppet", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            s.Wait(4f).Reverse();
            s.Wait(0.5f).Wave("pillow_puff", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("lullaby_moth", Formation.Grid, 10, 0f, 1.2f, 0.45f);
            s.Tiers(1).Wave("nightmare_puppet", Formation.Line, 2, 0f, 6.4f).AllTiers();
            s.Wait(3f).Wave("paper_dart", Formation.Pincer, 10, 0f, 1f, 0.28f);
            s.Wait(2f).Wave("toybox_jack", Formation.Line, 2, 0f, 5f);
            s.Wait(2f).Wave("nightmare_puppet", Formation.Line, 3, 0f, 2.8f);
            s.Wait(3f).Wave("windup_soldier", Formation.InvertedV, 9, 0f, 1.0f);
            s.Wait(1f).Reverse();
            s.Wait(2f).Wave("toybox_jack", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Wave("paper_dart", Formation.Stream, 7, 0f, 1f, 0.28f, 1f);
            s.Wait(3f).Wave("pillow_puff", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("nightmare_puppet", Formation.Single, 1, 0f);
            s.Wait(2.5f).Wave("lullaby_moth", Formation.V, 9, 0f, 1.0f);
            s.Wait(1.5f).Reverse();
            s.Wait(1.5f).Elite("toybox_jack", -1.2f);
            s.Wait(2f).Wave("windup_soldier", Formation.Stream, 8, 2.6f, 1f, 0.32f);
            s.Wait(7f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Dream Wonderland", Subtitle = "Mind the bedtime stories",
                Description = "Floating libraries, giant toys and instruments that play themselves. Nothing stays put, and some shots have second thoughts.",
                EnemyIds = new[] { "windup_soldier", "paper_dart", "pillow_puff", "nightmare_puppet", "lullaby_moth", "toybox_jack", "music_box_mender", "drifting_bookcase" },
                MidBossId = "clockwork_teddy", FinalBossId = "dream_eater",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 5f, "Rescue 5 sleepwalking friends"),
                    Obj(ObjectiveKind.KillPercent, 80f, "Tidy away 80 % of the toys"),
                    Obj(ObjectiveKind.UnderTime, 450f, "Finish before bedtime (7 min 30 s)")
                },
                Story = new[]
                {
                    "Luna: Dream Wonderland. Do keep your voices down — half of these toys are sleepwalking.",
                    "Clementine: That teddy is ticking. Luna, is it meant to be ticking?",
                    "Luna: Something has been eating the dreams here. Let us give it a wake-up call it will not forget."
                },
                MechanicNotes = new[]
                {
                    "Pale hollow rings are returning shots: the dream bell turns every one of them round, and dream mirrors bounce them back. Never park behind them.",
                    "Toy drums bounce hostile shots and a dream portal sends them out of its marked exit — neither harms your aircraft.",
                    "Music-Box Menders repair nearby toys. Tidy them away first."
                },
                FragmentName = "Fragment of Imagination", MusicId = "music_dream_wonderland", EnvironmentId = "env_dream_wonderland",
                HostilePalette = new uint[] { 0x5CE6FF, 0xFF6FB1, 0xB8FF5A, 0xF4ECFF },
                SkyTop = 0x1B1145, SkyBottom = 0x5A3A8E, Ground = 0x2E2466, Accent = 0xFFC8EC, Fog = 0x6B55A8,
                ScrollSpeed = 1.9f, CoinReward = 340, UnlocksAircraftId = "dream_weaver", EnemyHealthScale = 1.5f, BulletSpeedScale = 1.16f,
                Hazards = new[]
                {
                    Hz.Bumper(0f, 1.6f, 0.9f, 1.3f, 8f),
                    Hz.Portal(-2.4f, 0.8f, 4.0f, 2.5f, 1.0f, 1.4f, 8f),
                    Hz.BarrierAt(0f, 2.2f, 2, 0.5f, 2.2f, 0.45f, 0.8f, 1.5f, 8f)
                },
                BonusPickup = PickupKind.ShieldCell
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
