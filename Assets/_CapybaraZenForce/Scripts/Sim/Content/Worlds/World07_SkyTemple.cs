using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 7 — Sky Temple
        //  Floating islands, golden temples and creaking windmills high above the clouds.
        //  Mechanics: wind currents (gusts that push the aircraft sideways or down); moving islands
        //  (indestructible islets drifting across the lanes); rotating barriers (prayer vanes).
        //  Hostile shots are deep crimson / violet / emerald / indigo so they read against a bright sky.
        // =========================================================================================
        static partial void BuildWorld07()
        {
            const string W = "sky_temple";
            const float Down = -MathX.Pi * 0.5f;

            // A band of wind across the whole field. Direction: 0 = to the right, Pi = to the left, Down = a downdraught.
            ZoneSpawn Gust(float y, float height, float strength, float direction, float life)
                => Hz.Rect(ZoneKind.WindGust, 0f, y, Field.Width, height, 1.3f, life, 0f, 0f, 0f, strength, direction);
            // A slowly spinning prayer vane that drifts down the field: slip between the arms or go round.
            ZoneSpawn Vane(float x, int arms, float reach, float spin, float life, float fall = -1.4f)
                => Hz.BarrierAt(x, 8.6f, arms, 0.3f, reach, 0.42f, spin, 1.3f, life, fall);
            BossPhaseDef Form(BossPhaseDef phase, float scale, string formId) { phase.Scale = scale; phase.FormId = formId; return phase; }

            Add(new EnemyDef
            {
                Id = "temple_drone", Name = "Temple Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 20f, Radius = 0.36f, Speed = 2.0f,
                Move = MoveKind.ZigZag, P1 = 0.9f, Xp = 1, Score = 130, MeshId = "drone_temple", Colour = 0xD9A441, ColourAccent = 0x6A1FD0,
                Emitters = new[]
                {
                    Pat.Aimed(4.0f).Rep(2, 0.22f).Look(BulletShape.Needle, 0).Every(2.5f, 0.9f),
                    Pat.Fan(3, 0.55f, 3.1f).Look(BulletShape.Orb, 1).Tier(1).Every(3.6f, 2.2f)
                }
            });
            Add(new EnemyDef
            {
                Id = "wind_wisp", Name = "Wind Wisp", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 15f, Radius = 0.32f, Speed = 4.5f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 170, CoinChance = 0.3f, MeshId = "wisp_wind", Colour = 0xBFEFFF, ColourAccent = 0x00A37A,
                Emitters = new[] { Pat.Curved(2, 0.5f, 3.3f, 0.5f).Look(BulletShape.Petal, 2).Tier(1).Every(1.9f, 0.7f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "sky_guardian", Name = "Sky Guardian", Archetype = EnemyArchetype.Sniper, WorldId = W, Health = 60f, Radius = 0.42f, Speed = 1.9f,
                Move = MoveKind.EnterHover, P0 = 6.2f, P1 = 9f, Xp = 2, Score = 380, MeshId = "guardian_sky", Colour = 0xF2E3B3, ColourAccent = 0xE81E63,
                Emitters = new[]
                {
                    // A long-range marksman: a clear glint, then one very fast bolt.
                    Pat.Aimed(6.2f).Tele(0.6f).Look(BulletShape.Bolt, 0).Every(2.9f, 1.6f),
                    Pat.Aimed(5.6f, 2, 0.16f).Tele(0.6f).Look(BulletShape.Bolt, 0).Tier(2).Every(4.4f, 3.0f)
                }
            });
            Add(new EnemyDef
            {
                Id = "chime_spirit", Name = "Chime Spirit", Archetype = EnemyArchetype.SupportDrone, WorldId = W, Health = 46f, Radius = 0.38f, Speed = 1.7f,
                Move = MoveKind.Orbit, P0 = 1.1f, P1 = 1.5f, Flags = EnemyFlags.Healer, ShieldRadius = 2.5f, Xp = 2, Score = 360, HeartChance = 0.05f,
                MeshId = "spirit_chime", Colour = 0x9FE8C7, ColourAccent = 0xFFF3C4,
                // Mends its neighbours; its own attack is only a lazy, weaving pair of notes.
                Emitters = new[] { Pat.Wave(2, 0.5f, 2.5f, 0.3f, 3.2f).Look(BulletShape.Ring, 2).Every(3.6f, 1.9f) }
            });
            Add(new EnemyDef
            {
                Id = "flying_statue", Name = "Flying Statue", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 105f, Radius = 0.5f, Speed = 1.6f,
                Move = MoveKind.Strafe, P0 = 5.2f, P1 = 2.4f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.5f, Xp = 3, Score = 480, MeshId = "statue_flying",
                Colour = 0x9A9484, ColourAccent = 0xD9A441,
                Emitters = new[]
                {
                    Pat.Ring(8, 2.2f).Look(BulletShape.Diamond, 3).Every(3.0f, 1.4f),
                    Pat.Fan(3, 0.5f, 3.3f).Rep(2, 0.35f).Look(BulletShape.Needle, 0).Tier(1).Every(4.2f, 2.9f)
                }
            });
            Add(new EnemyDef
            {
                Id = "temple_herald", Name = "Temple Herald", Archetype = EnemyArchetype.FormationLeader, WorldId = W, Health = 95f, Radius = 0.46f, Speed = 2.0f,
                Move = MoveKind.Chase, P0 = 5.7f, P2 = 11f, Xp = 3, Score = 520, CoinChance = 0.4f, MeshId = "herald_temple", Colour = 0xE7C25B, ColourAccent = 0xE81E63,
                // Leads a wing of temple drones and calls the shots for them.
                Emitters = new[]
                {
                    Pat.Fan(5, 1.0f, 3.0f).Look(BulletShape.Orb, 1).Every(2.6f, 1.3f),
                    Pat.Line(3, 3.2f).Look(BulletShape.Needle, 0).Tier(1).Every(3.9f, 2.6f)
                },
                DeathPattern = Pat.Ring(8, 2.3f).Look(BulletShape.Orb, 1).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "windmill_turret", Name = "Windmill Turret", Archetype = EnemyArchetype.Turret, WorldId = W, Health = 80f, Radius = 0.44f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Ground, Xp = 2, Score = 320, MeshId = "turret_windmill", Colour = 0xB98B5E, ColourAccent = 0xF7F3E8,
                // Its sails fling a ring that keeps turning as it spreads.
                Emitters = new[] { Pat.Rotating(6, 2.3f, 0.45f).Look(BulletShape.Petal, 2).Every(3.0f, 1.1f) }
            });
            Add(new EnemyDef
            {
                Id = "floating_islet", Name = "Floating Islet", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.66f, Speed = 1.25f, Move = MoveKind.Drift, P0 = 0.8f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "islet_floating", Colour = 0x6FA85B, ColourAccent = 0x8D7B68
            });

            // ---- Mid-boss: Storm Griffin ----------------------------------------------------------------
            Add(new BossDef
            {
                Id = "storm_griffin", Name = "Storm Griffin", Title = "Rider of the Thunderhead", WorldId = W, IsFinal = false,
                IntroLine = "SCREEE! Who dares flap about in MY sky?", DefeatLine = "Squawk… all right, all right… you may share the sky.",
                Description = "A proud griffin who rides the storm front. Every lightning strike is announced by a bright line — and it swoops low enough to be caught.",
                Health = 9400f, Radius = 1.1f, HoverY = 3.9f, MeshId = "boss_storm_griffin", IntroStyle = "thunder_dive", SoundSet = "griffin",
                Colour = 0xC9A227, ColourAccent = 0x4B3A6B, ColourGlow = 0xCFE8FF, CoinReward = 90, Score = 34000,
                Modules = new[]
                {
                    Turret("Left Talon", -1.15f, -0.75f, 0.4f, 0.08f, Pat.Aimed(4.6f, 2, 0.18f).Look(BulletShape.Bolt, 0).Every(3.6f, 2.1f)),
                    Turret("Right Talon", 1.15f, -0.75f, 0.4f, 0.08f, Pat.Aimed(4.6f, 2, 0.18f).Look(BulletShape.Bolt, 0).Every(3.6f, 3.9f)),
                    WeakPoint("Storm Collar", 0f, -0.9f, 0.32f)
                },
                Phases = new[]
                {
                    Phase("Gale Wings", 0.55f, BossMoveKind.FigureEight, 0.9f, null,
                        Attack("Feather Darts", 0.8f, 2.2f, 1.5f, Pat.Fan(5, 0.85f, 3.4f).Rep(3, 0.5f).Look(BulletShape.Needle, 0)),
                        Attack("Chain Lightning", 0.9f, 4.6f, 1.5f, Pat.Seq(1.4f,
                            Pat.Laser(0.5f, 0.55f, 0f, true), Pat.Laser(0.5f, 0.55f, 0f, true), Pat.Laser(0.5f, 0.55f, 0f, true)),
                            Pat.Fan(5, 1.2f, 3.0f).Rep(2, 1.6f).Look(BulletShape.Needle, 0).Tier(1)),
                        Attack("Gust Front", 1.0f, 3.6f, 1.5f, Pat.Wave(6, 2.2f, 2.6f, 0.3f, 3f).Rep(3, 0.9f).Look(BulletShape.Petal, 2))
                            .Zones(Gust(-4.6f, 5f, 1.7f, 0f, 3.6f)),
                        Attack("Thunderclap", 1.1f, 3.4f, 1.5f, Pat.Aimed(4.4f, 3, 0.5f).Look(BulletShape.Bolt, 0).Tier(1)).Zones(Hz.Shockwave(3.1f, 3, 0.5f, 1.1f, 3.3f)),
                        Attack("Static Feathers", 0.9f, 3.0f, 1.4f, Pat.Delayed(8, 5.4f, 4.5f, 1.2f, 3.1f, false).Look(BulletShape.Ring, 1)).Tier(1)),
                    // No hazard zones in a boss's last phase: the defeat clears hostile zones, which must not happen while a player's own zone is landing the final blow.
                    Phase("Thunderhead", 0.45f, BossMoveKind.Hover, 1.2f, "You've ruffled my feathers. Now you get the THUNDER!",
                        Attack("Storm Cage", 1.0f, 3.2f, 1.5f,
                            Pat.Laser(0.5f, 1.7f, 0f, false, Down - 0.42f), Pat.Laser(0.5f, 1.7f, 0f, false, Down + 0.42f),
                            Pat.Aimed(4.3f, 3, 0.5f).Look(BulletShape.Bolt, 0)),
                        Attack("Ball Lightning", 0.9f, 3.6f, 1.5f, Pat.Ring(10, 2.3f).Rep(3, 1.1f).Spun(0.2f).Look(BulletShape.Bolt, 1)),
                        Attack("Lightning Dive", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Thunder Volley", 0.9f, 3.2f, 1.5f, Pat.Delayed(7, 4.6f, 4.5f, 1.1f, 3.4f, true).Look(BulletShape.Bolt, 0), Pat.Ring(10, 2.2f).Look(BulletShape.Orb, 1).Tier(1)),
                        Attack("Forked Lightning", 0.9f, 3.4f, 1.4f,
                            Pat.Laser(0.45f, 1.5f, 0.16f, false, Down - 0.5f), Pat.Laser(0.45f, 1.5f, -0.16f, false, Down + 0.5f)).Tier(2))
                }
            });

            // ---- Final boss: Celestial Guardian ---------------------------------------------------------
            Add(new BossDef
            {
                Id = "celestial_guardian", Name = "Celestial Guardian", Title = "Warden of the Golden Gate", WorldId = W, IsFinal = true,
                IntroLine = "None may pass the Golden Gate. …Unless you have an appointment?", DefeatLine = "Most irregular… but the heavens approve. Go well, little pilots.",
                Description = "An ancient, rather pompous temple guardian wreathed in turning halos. It fights with spinning rings of light and slow, sweeping beams.",
                Health = 17000f, Radius = 1.3f, HoverY = 4.7f, MeshId = "boss_celestial_guardian", IntroStyle = "halo_descent", SoundSet = "celestial",
                Colour = 0xF1E4B8, ColourAccent = 0xC99A2E, ColourGlow = 0xFFFBE6, CoinReward = 180, Score = 90000,
                Modules = new[]
                {
                    Turret("Sun Disc", -1.9f, 0.2f, 0.46f, 0.08f, Pat.Rotating(6, 2.2f, 0.4f).Look(BulletShape.Orb, 1).Every(3.8f, 2.2f)),
                    Turret("Moon Disc", 1.9f, 0.2f, 0.46f, 0.08f, Pat.Rotating(6, 2.2f, -0.4f).Look(BulletShape.Orb, 1).Every(3.8f, 4.1f)),
                    WeakPoint("Celestial Eye", 0f, -1.05f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Watchful Halo", 0.36f, BossMoveKind.Hover, 1.0f, null,
                        Attack("Halo Rings", 0.8f, 3.4f, 1.5f, Pat.Rotating(12, 2.2f, 0.35f).Rep(3, 1.0f).Look(BulletShape.Ring, 1)),
                        Attack("Judgement Beam", 1.0f, 2.8f, 1.6f, Pat.Laser(0.7f, 1.7f, 0.2f), Pat.Ring(10, 2.2f).Rep(2, 1.1f).Look(BulletShape.Orb, 1).Tier(1)),
                        Attack("Prayer Wheels", 1.0f, 5.0f, 1.5f, Pat.Fan(5, 1.0f, 3.1f).Rep(3, 1.3f).Look(BulletShape.Diamond, 3))
                            .Zones(Hz.Barrier(3, 1.6f, 3.5f, 0.45f, 0.8f, 1.0f, 4.8f)),
                        Attack("Star Lines", 0.9f, 3.0f, 1.4f, Pat.Cross(8, 2.9f, 5, 0.45f, 0.14f).Look(BulletShape.Star, 2)).Tier(1)),
                    Phase("Turning Heavens", 0.32f, BossMoveKind.Circle, 1.0f, "The heavens turn. Do try to keep up.",
                        Attack("Twin Halos", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 26, 0.12f, 0.2f, 2.7f).Look(BulletShape.Orb, 1)),
                        Attack("Scissor Beams", 1.0f, 3.2f, 1.6f,
                            Pat.Laser(0.5f, 2.0f, 0.26f, false, Down - 0.5f), Pat.Laser(0.5f, 2.0f, -0.26f, false, Down + 0.5f)),
                        Attack("Temple Guard", 0.8f, 2.0f, 1.8f).Summon("temple_drone", 4),
                        Attack("Wheel of Dawn", 1.0f, 5.4f, 1.5f, Pat.Ring(10, 2.2f).Rep(4, 1.2f).Spun(0.22f).Look(BulletShape.Ring, 1))
                            .Zones(Hz.Barrier(4, 1.6f, 3.8f, 0.45f, 0.7f, 1.0f, 5.2f)),
                        Attack("Halo Collapse", 1.1f, 3.6f, 1.6f, Pat.Ring(12, 2.2f).Rep(2, 1.4f).Look(BulletShape.Diamond, 3).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Falling Stars", 0.9f, 3.2f, 1.4f, Pat.Rain(3, 2.8f, 12, 0.25f).Look(BulletShape.Star, 2)).Tier(2)),
                    // The finale is rings and beams only (no hazard zones in a boss's last phase — see the Storm Griffin).
                    Form(Phase("Final Judgement", 0.32f, BossMoveKind.Still, 0.9f, "Very well. Behold the WHOLE sky!",
                        Attack("Orbiting Rings", 0.9f, 4.0f, 1.5f, Pat.Rotating(13, 2.1f, 0.42f).Rep(4, 0.95f).Look(BulletShape.Ring, 1),
                            Pat.Rotating(9, 1.8f, -0.42f).Rep(2, 1.9f).Look(BulletShape.Orb, 2).Tier(1)),
                        Attack("Great Sweep", 1.1f, 6.6f, 1.6f, Pat.Laser(0.75f, 2.0f, 0.24f).Rep(2, 3.4f), Pat.Rotating(9, 2.0f, 0.4f).Rep(3, 1.8f).Look(BulletShape.Orb, 2).Tier(1)),
                        Attack("Counter-Turning Halos", 0.9f, 3.8f, 1.5f, Pat.Rotating(11, 2.2f, 0.5f).Rep(3, 1.2f).Look(BulletShape.Diamond, 3), Pat.Rotating(11, 2.2f, -0.5f).Rep(3, 1.2f).Look(BulletShape.Ring, 1).Tier(1)),
                        Attack("Constellation", 0.9f, 3.2f, 1.4f, Pat.Delayed(10, 5.6f, 4.5f, 1.2f, 3.0f, false).Look(BulletShape.Star, 2)),
                        Attack("Dawn Wall", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.8f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(1)), 1.15f, "final_judgement")
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the outer islands. A breeze picks up, and the first islets drift across the lanes.
            s.At(2.5f).Wave("temple_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("temple_drone", Formation.V, 7, 0f, 1.1f);
            s.At(9f).Zone(Gust(-4.6f, 4.5f, 1.4f, 0f, 5f));
            s.At(10f).Wave("wind_wisp", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(13f).Wave("windmill_turret", Formation.Line, 2, 0f, 5f);
            s.At(15f).Wave("temple_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(17f).Wave("temple_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(20f).Wave("wind_wisp", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(22f).Rescue(-2f);
            s.At(24f).Wave("sky_guardian", Formation.Line, 2, 0f, 5f);
            s.At(26f).Wave("temple_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(29f).Wave("floating_islet", Formation.Line, 2, 0f, 4.2f, 0.9f, 1f);
            s.At(31f).Wave("wind_wisp", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(33f).Zone(Gust(-4.6f, 4.5f, 1.6f, MathX.Pi, 5f));
            s.At(35f).Wave("flying_statue", Formation.Line, 2, 0f, 4.4f);
            s.At(37f).Wave("chime_spirit", Formation.Single, 1, 0f);
            s.At(39f).Wave("temple_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(42f).Zone(Vane(-2.3f, 2, 1.6f, 0.9f, 10.5f));
            s.At(44f).Wave("temple_herald", Formation.Single, 1, 0f);
            s.At(44.5f).Wave("temple_drone", Formation.V, 6, 0f, 1.25f);
            s.At(48f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the windmill terraces. Cross-winds, prayer vanes and guardians on the rooftops.
            s.At(50f).Wave("flying_statue", Formation.Line, 3, 0f, 2.9f);
            s.At(52f).Wave("wind_wisp", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(54f).Zone(Vane(2.3f, 2, 1.6f, -0.9f, 10.5f));
            s.At(55f).Rescue(2.4f);
            s.At(57f).Wave("temple_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(60f).Zone(Gust(-4.4f, 5f, 1.7f, 0f, 6f));
            s.At(62f).Wave("floating_islet", Formation.Line, 3, 0f, 2.9f, 0.8f, -1f);
            s.At(63f).Wave("windmill_turret", Formation.Line, 2, 0f, 6f);
            s.At(65f).Wave("sky_guardian", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(67f).Wave("chime_spirit", Formation.Line, 2, 0f, 3.4f);
            s.At(68f).Wave("temple_drone", Formation.V, 7, 0f, 1.1f);
            s.At(72f).Elite("flying_statue", 0f);
            s.At(74f).Wave("wind_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(76f).Zone(Gust(-4.4f, 5f, 1.7f, MathX.Pi, 6f));
            s.At(78f).Wave("windmill_turret", Formation.Line, 3, 0f, 3f);
            s.At(80f).Wave("temple_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(82f).Zone(Vane(0f, 3, 1.7f, 0.8f, 10.5f));
            s.At(84f).Rescue(-0.5f);
            s.At(86f).Wave("temple_herald", Formation.Single, 1, -1.5f);
            s.At(86.5f).Wave("temple_drone", Formation.V, 6, -1.5f, 1.2f);
            s.At(88f).Wave("flying_statue", Formation.Line, 2, 0f, 5.6f);
            s.At(92f).Wave("wind_wisp", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(94f).Tiers(1).Zone(Gust(-1.5f, 4f, 1.5f, Down, 5f)).AllTiers();
            s.At(95f).Wave("sky_guardian", Formation.Line, 3, 0f, 3f);
            s.At(97f).Wave("temple_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(100f).Wave("floating_islet", Formation.Line, 2, 0f, 4.6f, 0.9f, 1f);
            s.At(102f).Wave("flying_statue", Formation.Line, 2, 0f, 5f);
            s.At(103f).Wave("temple_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            // The bell tower: two prayer vanes turn side by side while the wind tries to push you into them.
            s.At(108f).Zone(Vane(-2.3f, 2, 1.6f, 0.9f, 10.5f)).Zone(Vane(2.3f, 2, 1.6f, -0.9f, 10.5f));
            s.At(109f).Wave("temple_herald", Formation.Single, 1, 0f);
            s.At(109.5f).Wave("temple_drone", Formation.V, 8, 0f, 1.1f);
            s.At(112f).Zone(Gust(-4.4f, 5f, 1.6f, 0f, 6f));
            s.At(113f).Wave("wind_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(116f).Wave("sky_guardian", Formation.Line, 3, 0f, 3f);
            s.At(118f).Wave("chime_spirit", Formation.Line, 2, 0f, 4f);
            s.At(119f).Wave("flying_statue", Formation.Line, 3, 0f, 2.9f);
            s.At(122f).Wave("windmill_turret", Formation.Line, 3, 0f, 3f);
            s.At(124f).Wave("temple_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.At(126f).Zone(Gust(-4.4f, 5f, 1.6f, MathX.Pi, 6f));
            s.At(127f).Wave("floating_islet", Formation.Line, 2, 0f, 4.2f, 0.9f, -1f);
            s.At(129f).Wave("wind_wisp", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.At(135f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the golden stair. The wind keeps changing its mind and two elites bar the gate.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("temple_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(2f).Zone(Gust(-4.4f, 5f, 1.8f, 0f, 6f));
            s.Wait(1f).Wave("flying_statue", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("floating_islet", Formation.Line, 3, 0f, 3f, 0.7f, 1f);
            s.Wait(1f).Wave("wind_wisp", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("sky_guardian", Formation.Line, 3, 0f, 3f);
            s.Wait(1f).Zone(Vane(-2.4f, 2, 1.7f, 1.0f, 10f, -1.5f));
            s.Wait(1f).Wave("temple_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("temple_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("windmill_turret", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Wave("chime_spirit", Formation.Line, 2, 0f, 4f);
            s.Wait(2f).Elite("temple_herald", 0f);
            s.Wait(0.5f).Wave("temple_drone", Formation.V, 8, 0f, 1.1f);
            s.Wait(2.5f).Zone(Gust(-4.4f, 5f, 1.8f, MathX.Pi, 6f));
            s.Wait(1f).Wave("wind_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(2f).Wave("flying_statue", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("temple_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Zone(Vane(2.4f, 2, 1.7f, -1.0f, 10f, -1.5f));
            s.Wait(2f).Wave("sky_guardian", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("floating_islet", Formation.Line, 2, 0f, 2.6f, 0.9f, -1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("temple_drone", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("wind_wisp", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(1f).Tiers(1).Zone(Gust(-1.5f, 4f, 1.6f, Down, 5f)).AllTiers();
            s.Wait(1f).Wave("flying_statue", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("windmill_turret", Formation.Line, 3, 0f, 2.4f);
            s.Wait(4f).Rescue(0.8f);
            s.Wait(1f).Elite("flying_statue", -1.5f);
            s.Wait(1f).Wave("chime_spirit", Formation.Single, 1, 1.5f);
            s.Wait(1f).Wave("wind_wisp", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(2f).Zone(Vane(0f, 3, 1.8f, 0.85f, 10f, -1.5f));
            s.Wait(1f).Wave("temple_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("sky_guardian", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            // The golden gate: the whole temple guard turns out, with a pair of vanes swinging across the approach.
            s.Wait(3f).Wave("flying_statue", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(Gust(-4.4f, 5f, 1.8f, 0f, 6f));
            s.Wait(1f).Wave("temple_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Wave("windmill_turret", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Wave("wind_wisp", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(2f).Zone(Vane(-2.4f, 2, 1.7f, 1.0f, 10f, -1.5f)).Zone(Vane(2.4f, 2, 1.7f, -1.0f, 10f, -1.5f));
            s.Wait(1f).Wave("sky_guardian", Formation.Line, 3, 0f, 3f);
            s.Wait(2f).Wave("temple_herald", Formation.Single, 1, 1.5f);
            s.Wait(0.5f).Wave("temple_drone", Formation.V, 9, 1.5f, 1.0f);
            s.Wait(2.5f).Wave("wind_wisp", Formation.Stream, 8, 0f, 1f, 0.28f, -1f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Sky Temple", Subtitle = "Head in the clouds",
                Description = "Floating islands, golden temples and creaking windmills far above the clouds — where the wind has opinions and the guardian has a rule book.",
                EnemyIds = new[] { "temple_drone", "wind_wisp", "sky_guardian", "chime_spirit", "flying_statue", "temple_herald", "windmill_turret", "floating_islet" },
                MidBossId = "storm_griffin", FinalBossId = "celestial_guardian",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 5f, "Rescue 5 windswept friends"),
                    Obj(ObjectiveKind.ComboReach, 30f, "Reach a 30 combo"),
                    Obj(ObjectiveKind.NoDamage, 3f, "Lose no more than 3 hearts")
                },
                Story = new[]
                {
                    "Iris: Floating islands, golden temples… and a breeze! Mind the wind, squadron — it has opinions.",
                    "Sparky: My whiskers are tingling. Something stormy is circling the bell tower!",
                    "Clover: The temple's guardian keeps the next fragment. Let's be polite — and then let's be quick."
                },
                MechanicNotes = new[]
                {
                    "Streaks in the air show where a gust will blow and which way it pushes — steer against it.",
                    "Floating islets block shots and drift across the lanes — fly around them.",
                    "Prayer vanes spin slowly: slip between the arms or go round the outside."
                },
                FragmentName = "Fragment of Breath", MusicId = "music_sky_temple", EnvironmentId = "env_sky_temple",
                HostilePalette = new uint[] { 0xE81E63, 0x6A1FD0, 0x00A37A, 0x1F2A6B },
                SkyTop = 0x4E9CF0, SkyBottom = 0xFFE9BD, Ground = 0xE8DFC8, Accent = 0xE0B13A, Fog = 0xFDF6E3,
                ScrollSpeed = 2.2f, CoinReward = 240, UnlocksAircraftId = "forest_spirit", EnemyHealthScale = 1.3f, BulletSpeedScale = 1.1f,
                Hazards = new[]
                {
                    Hz.Rect(ZoneKind.WindGust, 0f, -4.4f, Field.Width, 5f, 1.3f, 6f, 0f, 0f, 0f, 1.7f, 0f),
                    Hz.Rect(ZoneKind.WindGust, 0f, -4.4f, Field.Width, 5f, 1.3f, 6f, 0f, 0f, 0f, 1.7f, MathX.Pi),
                    Hz.BarrierAt(0f, 8.6f, 2, 0.3f, 1.7f, 0.42f, 0.9f, 1.3f, 10.5f, -1.4f)
                },
                BonusPickup = PickupKind.Magnet
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
