using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 9 — Asteroid Frontier
        //  Asteroid belts, glowing nebulae and derelict stations at the edge of the map.
        //  Mechanics: moving asteroids (indestructible rocks that drift across the lanes, plus
        //  telegraphed meteors); destructible debris (shoot a path through, salvage the coins);
        //  gravity zones (wells that tug the aircraft and bend heavy shots).
        //  Hostile shots are magenta / toxic green / ice blue / rose so they stand out against deep space.
        // =========================================================================================
        static partial void BuildWorld09()
        {
            const string W = "asteroid_frontier";
            const float Down = -MathX.Pi * 0.5f;

            // A meteor: a telegraphed rock that crosses the field in a straight line.
            ZoneSpawn Meteor(float x, float y, float radius, float vx, float vy, float life)
            {
                ZoneSpawn z = Hz.Circle(ZoneKind.Asteroid, x, y, radius, 1.3f, life);
                z.Vx = vx; z.Vy = vy;
                return z;
            }
            // A gravity well: tugs the aircraft towards its centre and bends heavy shots around it.
            ZoneSpawn Well(float x, float y, float radius, float strength, float life)
                => Hz.Circle(ZoneKind.GravityWell, x, y, radius, 1.4f, life, strength);
            BossPhaseDef Form(BossPhaseDef phase, float scale, string formId) { phase.Scale = scale; phase.FormId = formId; return phase; }

            Add(new EnemyDef
            {
                Id = "frontier_alien_scout", Name = "Alien Scout", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 22f, Radius = 0.36f, Speed = 2.1f,
                Move = MoveKind.Sine, P0 = 1.0f, P1 = 1.5f, Xp = 1, Score = 150, MeshId = "scout_frontier", Colour = 0x4F3B8C, ColourAccent = 0x4DFF88,
                Emitters = new[]
                {
                    Pat.Aimed(4.1f).Rep(2, 0.22f).Look(BulletShape.Orb, 0).Every(2.4f, 0.9f),
                    Pat.Fan(3, 0.55f, 3.2f).Look(BulletShape.Orb, 1).Tier(1).Every(3.5f, 2.1f)
                }
            });
            Add(new EnemyDef
            {
                Id = "rogue_raider", Name = "Rogue Raider", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 16f, Radius = 0.33f, Speed = 4.6f,
                Move = MoveKind.Swoop, P0 = 1f, P1 = 0.85f, Xp = 1, Score = 180, CoinChance = 0.35f, MeshId = "raider_rogue", Colour = 0x8C8FA3, ColourAccent = 0xFF3D8B,
                Emitters = new[] { Pat.Aimed(4.6f).Look(BulletShape.Needle, 0).Tier(1).Every(1.7f, 0.6f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "asteroid_mining_bot", Name = "Mining Bot", Archetype = EnemyArchetype.Armoured, WorldId = W, Health = 110f, Radius = 0.5f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 5.3f, P1 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.45f, Xp = 3, Score = 520, CoinChance = 0.6f, MeshId = "bot_mining",
                Colour = 0x9A7B4F, ColourAccent = 0x7FD8FF,
                // Lobs lumps of ore. They are heavy: a gravity well will swing them off course.
                Emitters = new[]
                {
                    Pat.Fan(4, 0.9f, 2.7f).Look(BulletShape.Diamond, 2).Heavy().Every(2.7f, 1.3f),
                    Pat.Aimed(3.9f, 3, 0.2f).Look(BulletShape.Needle, 0).Tier(1).Every(4.0f, 2.8f)
                }
            });
            Add(new EnemyDef
            {
                Id = "nebula_jelly", Name = "Nebula Jelly", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 58f, Radius = 0.44f, Speed = 1.6f,
                Move = MoveKind.Bounce, Xp = 2, Score = 380, CoinChance = 0.3f, HeartChance = 0.04f, MeshId = "jelly_nebula", Colour = 0xC77DFF, ColourAccent = 0x7FD8FF,
                // A drifting cosmic jellyfish that puffs out slow, widening rings.
                Emitters = new[] { Pat.Expanding(8, 1.2f, 1.1f).Look(BulletShape.Ring, 3).Every(3.2f, 1.4f) },
                DeathPattern = Pat.Ring(8, 2.1f).Look(BulletShape.Ring, 3).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "rogue_carrier", Name = "Rogue Carrier", Archetype = EnemyArchetype.Carrier, WorldId = W, Health = 170f, Radius = 0.62f, Speed = 1.5f,
                Move = MoveKind.Strafe, P0 = 6.0f, P1 = 2.0f, P2 = 14f, Flags = EnemyFlags.Large, CarrierSpawnId = "frontier_alien_scout", CarrierInterval = 3.0f, CarrierMax = 4,
                Xp = 5, Score = 800, CoinChance = 0.8f, MeshId = "carrier_rogue", Colour = 0x5C6078, ColourAccent = 0xFF3D8B,
                // A patched-up pirate hauler that keeps launching scouts until it is dealt with.
                Emitters = new[]
                {
                    Pat.Fan(5, 1.1f, 2.9f).Look(BulletShape.Orb, 0).Every(3.0f, 1.6f),
                    Pat.Ring(10, 2.2f).Look(BulletShape.Orb, 1).Tier(1).Every(4.6f, 3.0f)
                }
            });
            Add(new EnemyDef
            {
                Id = "drift_asteroid", Name = "Drifting Asteroid", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.64f, Speed = 1.4f, Move = MoveKind.Drift, P0 = 0.9f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "rock_frontier", Colour = 0x6B6474, ColourAccent = 0x9A8FB0
            });
            Add(new EnemyDef
            {
                Id = "station_debris", Name = "Station Debris", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 34f, Radius = 0.44f, Speed = 1.5f, Move = MoveKind.Descend,
                Flags = EnemyFlags.Destructible, Xp = 1, Score = 60, CoinChance = 0.7f, HeartChance = 0.02f,
                MeshId = "debris_station", Colour = 0x7C8794, ColourAccent = 0xC9D3DE
            });

            // ---- Mid-boss: Asteroid Behemoth ------------------------------------------------------------
            Add(new BossDef
            {
                Id = "asteroid_behemoth", Name = "Asteroid Behemoth", Title = "The Rock That Rolled Too Far", WorldId = W, IsFinal = false,
                IntroLine = "RUMBLE… Little ships! Come and orbit me. EVERYTHING orbits me.", DefeatLine = "Crumbs… I've gone all… to pieces…",
                Description = "A living asteroid with a crystal heart and a very high opinion of its own gravity. It hurls rocks, drags you in, and sulks when its crust cracks.",
                Health = 8200f, Radius = 1.2f, HoverY = 3.9f, MeshId = "boss_asteroid_behemoth", IntroStyle = "belt_breakout", SoundSet = "behemoth",
                Colour = 0x5E5568, ColourAccent = 0x3B3346, ColourGlow = 0x7FD8FF, CoinReward = 100, Score = 42000,
                Modules = new[]
                {
                    Turret("Left Boulder Fist", -1.2f, -0.6f, 0.44f, 0.09f, Pat.Aimed(3.4f).Look(BulletShape.Diamond, 2).Heavy().Every(3.4f, 2.0f)),
                    Turret("Right Boulder Fist", 1.2f, -0.6f, 0.44f, 0.09f, Pat.Aimed(3.4f).Look(BulletShape.Diamond, 2).Heavy().Every(3.4f, 3.7f)),
                    WeakPoint("Crystal Heart", 0f, -0.95f, 0.33f)
                },
                Phases = new[]
                {
                    Phase("Rock Slinger", 0.36f, BossMoveKind.Sweep, 0.9f, null,
                        Attack("Rock Toss", 0.9f, 2.6f, 1.5f, Pat.Delayed(6, 2.2f, 5f, 1.0f, 3.4f, true).Look(BulletShape.Diamond, 2), Pat.Fan(5, 1.1f, 3.0f).Look(BulletShape.Orb, 0).Tier(1)),
                        Attack("Pebble Spray", 0.8f, 2.2f, 1.5f, Pat.Fan(5, 0.95f, 3.2f).Rep(3, 0.55f).Look(BulletShape.Orb, 0)),
                        Attack("Meteor Shower", 1.0f, 3.8f, 1.5f, Pat.Rain(2, 2.6f, 9, 0.3f).Look(BulletShape.Diamond, 2))
                            .Zones(Meteor(-3.0f, 7.5f, 0.85f, 0.5f, -2.6f, 6.4f), Meteor(0.2f, 9.5f, 0.85f, -0.3f, -2.6f, 7.2f), Meteor(3.0f, 11.5f, 0.85f, -0.5f, -2.6f, 8.0f)),
                        Attack("Boulder Wall", 0.9f, 3.4f, 1.4f, Pat.Wall(2.4f, 3, 1.15f, 1, 1.9f).Look(BulletShape.Square, 3)).Tier(1)),
                    Phase("Heavy Presence", 0.32f, BossMoveKind.Hover, 1.0f, "Feel that? That's ME. I'm very attractive.",
                        Attack("Gravity Pull", 1.1f, 4.2f, 1.5f, Pat.Ring(11, 2.2f).Rep(3, 1.2f).Spun(0.24f).Look(BulletShape.Diamond, 2).Heavy())
                            .Zones(Well(0f, 0.6f, 3.6f, 2.2f, 3.8f)),
                        Attack("Orbiting Rubble", 0.9f, 3.4f, 1.5f, Pat.Rotating(10, 2.2f, 0.45f).Rep(3, 1.0f).Look(BulletShape.Orb, 0), Pat.Rotating(8, 1.9f, -0.45f).Rep(2, 1.5f).Look(BulletShape.Diamond, 2).Tier(1)),
                        Attack("Crater Slam", 1.1f, 3.4f, 1.5f, Pat.Aimed(4.2f, 3, 0.5f).Look(BulletShape.Needle, 3).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Rubble Toss", 0.8f, 2.0f, 1.8f).Summon("station_debris", 4),
                        Attack("Slingshot", 0.9f, 3.6f, 1.4f, Pat.Fan(7, 1.7f, 3.0f).Rep(2, 1.0f).Look(BulletShape.Diamond, 2).Heavy())
                            .Zones(Well(-2.6f, -1.0f, 2.6f, 2.0f, 3.4f), Well(2.6f, -1.0f, 2.6f, 2.0f, 3.4f)).Tier(1)),
                    // No hazard zones in a boss's last phase: the defeat clears hostile zones, which must not happen while a player's own zone is landing the final blow.
                    Form(Phase("Cracked Crust", 0.32f, BossMoveKind.Chase, 0.9f, "Ow! My crust! Now you've made me CROSS.",
                        Attack("Rubble Spiral", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 24, 0.13f, 0.2f, 2.7f).Look(BulletShape.Orb, 0)),
                        Attack("Rolling Thunder", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Shatter", 0.9f, 3.0f, 1.5f, Pat.Burst(14, 1.5f, 3.0f).Rep(2, 1.1f).Look(BulletShape.Shard, 2), Pat.Aimed(4.2f, 2, 0.5f).Look(BulletShape.Needle, 3).Tier(1)),
                        Attack("Comet Tails", 0.9f, 3.2f, 1.4f, Pat.Curved(5, 1.2f, 3.0f, 0.5f).Rep(2, 0.8f).Look(BulletShape.Orb, 1), Pat.Curved(5, 1.2f, 3.0f, -0.5f).Rep(2, 0.8f).Look(BulletShape.Orb, 1)).Tier(1)), 0.9f, "cracked_crust")
                }
            });

            // ---- Final boss: Starship Leviathan ---------------------------------------------------------
            Add(new BossDef
            {
                Id = "starship_leviathan", Name = "Starship Leviathan", Title = "Flagship of the Scrap Armada", WorldId = W, IsFinal = true,
                IntroLine = "Attention, small fluffy vessels: prepare to be MILDLY inconvenienced.", DefeatLine = "Abandon ship! …Oh. I AM the ship. Bother.",
                Description = "A pompous pirate dreadnought bolted together from a dozen wrecks. Knock out its batteries and engines one section at a time, then crack the bow shield over the reactor.",
                Health = 13000f, Radius = 1.3f, HoverY = 4.6f, MeshId = "boss_starship_leviathan", IntroStyle = "warp_arrival", SoundSet = "leviathan",
                Colour = 0x4A4F63, ColourAccent = 0xFF3D8B, ColourGlow = 0x7FD8FF, CoinReward = 200, Score = 110000,
                Modules = new[]
                {
                    Turret("Port Engine", -2.0f, 0.35f, 0.46f, 0.06f, Pat.Line(2, 3.0f).Look(BulletShape.Orb, 1).Every(3.8f, 2.4f)),
                    Turret("Starboard Engine", 2.0f, 0.35f, 0.46f, 0.06f, Pat.Line(2, 3.0f).Look(BulletShape.Orb, 1).Every(3.8f, 4.3f)),
                    Turret("Port Battery", -1.05f, -0.7f, 0.46f, 0.09f, Pat.Aimed(4.0f, 2, 0.2f).Look(BulletShape.Needle, 0).Every(3.4f, 2.0f)),
                    Turret("Starboard Battery", 1.05f, -0.7f, 0.46f, 0.09f, Pat.Aimed(4.0f, 2, 0.2f).Look(BulletShape.Needle, 0).Every(3.4f, 3.7f)),
                    ArmourPlate("Bow Shield", 0f, -1.3f, 0.5f, 0.07f),
                    WeakPoint("Reactor Core", 0f, -1.0f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Battle Stations", 0.36f, BossMoveKind.Sweep, 0.7f, null,
                        Attack("Broadside", 0.9f, 2.6f, 1.4f, Pat.Line(2, 3.3f).Rep(3, 0.7f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("Twin Beams", 1.0f, 2.6f, 1.6f, Pat.Laser(0.5f, 1.5f).Off(-1.5f, -0.4f), Pat.Laser(0.5f, 1.5f).Off(1.5f, -0.4f), Pat.Fan(5, 1.2f, 3.0f).Rep(2, 0.9f).Look(BulletShape.Orb, 0).Tier(1)),
                        Attack("Flak Burst", 0.9f, 3.0f, 1.5f, Pat.Delayed(9, 5.4f, 4.5f, 1.2f, 3.1f, false).Look(BulletShape.Ring, 3)),
                        Attack("Asteroid Sweep", 1.0f, 4.0f, 1.5f, Pat.Fan(5, 1.0f, 3.1f).Rep(2, 1.0f).Look(BulletShape.Orb, 0))
                            .Zones(Meteor(-5.6f, -1.5f, 0.8f, 2.4f, -0.5f, 6.0f), Meteor(5.6f, 1.2f, 0.8f, -2.4f, -0.5f, 6.0f)),
                        Attack("Torpedo Spread", 0.9f, 3.0f, 1.5f, Pat.Homing(3, 2.6f, 1.6f, 1.7f).Rep(2, 1.3f).Look(BulletShape.Diamond, 2)).Tier(1)),
                    Phase("Launch Bays", 0.32f, BossMoveKind.Hover, 0.9f, "All hands on deck! …I AM all the hands. Launch the scouts!",
                        Attack("Scramble Scouts", 0.8f, 2.0f, 1.8f).Summon("frontier_alien_scout", 4),
                        Attack("Sweeping Beam", 1.0f, 2.8f, 1.6f, Pat.Laser(0.6f, 1.8f, 0.24f), Pat.Ring(10, 2.2f).Rep(2, 1.2f).Look(BulletShape.Orb, 1).Tier(1)),
                        Attack("Tractor Beam", 1.1f, 4.2f, 1.5f, Pat.Ring(12, 2.2f).Rep(3, 1.2f).Spun(0.2f).Look(BulletShape.Diamond, 2).Heavy())
                            .Zones(Well(0f, 0.2f, 3.4f, 2.1f, 3.8f)),
                        Attack("Point Defence", 0.9f, 3.4f, 1.5f, Pat.DoubleSpiral(2, 26, 0.12f, 0.2f, 2.7f).Look(BulletShape.Orb, 0)),
                        Attack("Shock Pulse", 1.1f, 3.6f, 1.6f, Pat.Ring(12, 2.2f).Rep(2, 1.4f).Look(BulletShape.Orb, 1).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Crossfire", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Square, 3)).Tier(2)),
                    // The finale is beams and broadsides only (no hazard zones in a boss's last phase — see the Asteroid Behemoth).
                    Form(Phase("Red Alert", 0.32f, BossMoveKind.Still, 0.9f, "Red alert! Divert all power to… EVERYTHING!",
                        Attack("Main Cannon", 1.2f, 3.0f, 1.6f, Pat.Laser(1.0f, 1.8f), Pat.Fan(6, 2.2f, 2.9f).Rep(3, 0.8f).Look(BulletShape.Orb, 0).Tier(1)),
                        Attack("Reactor Spiral", 0.9f, 3.6f, 1.5f, Pat.Spiral(4, 30, 0.11f, 0.17f, 2.7f).Look(BulletShape.Orb, 0)),
                        Attack("Scissor Beams", 1.0f, 3.2f, 1.6f, Pat.Laser(0.5f, 2.0f, 0.26f, false, Down - 0.5f), Pat.Laser(0.5f, 2.0f, -0.26f, false, Down + 0.5f)),
                        Attack("Emergency Shields", 0.9f, 2.6f, 1.6f, Pat.Expanding(14, 1.3f, 1.5f).Rep(2, 1.2f).Look(BulletShape.Ring, 3)).Shielded(),
                        Attack("All Batteries", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.8f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(1)), 1.15f, "red_alert")
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the outer belt. Scouts, the first drifting rocks and a field of wreckage to salvage.
            s.At(2.5f).Wave("frontier_alien_scout", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("frontier_alien_scout", Formation.V, 7, 0f, 1.1f);
            s.At(9f).Wave("drift_asteroid", Formation.Line, 2, 0f, 4.4f, 0.9f, 1f);
            s.At(10f).Wave("rogue_raider", Formation.Stream, 5, 0f, 1f, 0.4f, 1f);
            s.At(13f).Wave("station_debris", Formation.Staggered, 8, 0f, 1.1f, 0.3f);
            s.At(15f).Wave("frontier_alien_scout", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(17f).Wave("frontier_alien_scout", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(19f).Zone(Meteor(-3.2f, 9.5f, 0.9f, 0.6f, -2.4f, 8.5f));
            s.At(20f).Wave("rogue_raider", Formation.Stream, 5, 0f, 1f, 0.4f, -1f);
            s.At(22f).Rescue(-2f);
            s.At(24f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 4.6f);
            s.At(26f).Wave("frontier_alien_scout", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(29f).Wave("nebula_jelly", Formation.Line, 2, 0f, 4f);
            s.At(31f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.35f);
            s.At(33f).Zone(Well(0f, -1.0f, 3.0f, 2.0f, 6f));
            s.At(34f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 5.6f);
            s.At(37f).Wave("drift_asteroid", Formation.Line, 3, 0f, 2.9f, 0.8f, -1f);
            s.At(39f).Wave("frontier_alien_scout", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(42f).Wave("rogue_carrier", Formation.Single, 1, 0f);
            s.At(45f).Wave("station_debris", Formation.Grid, 9, 0f, 1.15f, 0.5f);
            s.At(48f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the derelict yards. Miners, jellies, gravity wells and meteors from both sides.
            s.At(50f).Wave("asteroid_mining_bot", Formation.Line, 3, 0f, 2.9f);
            s.At(52f).Wave("rogue_raider", Formation.Stream, 6, 0f, 1f, 0.35f, 1f);
            s.At(54f).Zone(Meteor(3.2f, 9.5f, 0.9f, -0.6f, -2.4f, 8.5f)).Zone(Meteor(-1.0f, 11.5f, 0.9f, 0.3f, -2.4f, 9.3f));
            s.At(55f).Rescue(2.4f);
            s.At(57f).Wave("frontier_alien_scout", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(60f).Wave("nebula_jelly", Formation.Line, 3, 0f, 3f);
            s.At(62f).Wave("drift_asteroid", Formation.Line, 3, 0f, 2.9f, 0.8f, 1f);
            s.At(64f).Wave("station_debris", Formation.Staggered, 8, 0f, 1.1f, 0.3f);
            s.At(66f).Zone(Well(-2.2f, -2.0f, 2.8f, 2.0f, 6f));
            s.At(67f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 4f);
            s.At(68f).Wave("frontier_alien_scout", Formation.V, 7, 0f, 1.1f);
            s.At(72f).Elite("asteroid_mining_bot", 0f);
            s.At(74f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(76f).Zone(Meteor(-5.6f, -2.5f, 0.85f, 2.2f, -0.4f, 6.5f));
            s.At(78f).Wave("rogue_carrier", Formation.Single, 1, -1.5f);
            s.At(80f).Wave("frontier_alien_scout", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(82f).Zone(Well(2.2f, -2.0f, 2.8f, 2.0f, 6f));
            s.At(84f).Rescue(-0.5f);
            s.At(86f).Wave("nebula_jelly", Formation.Line, 2, 0f, 5f);
            s.At(88f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 5.6f);
            s.At(90f).Wave("station_debris", Formation.Grid, 12, 0f, 1.1f, 0.45f);
            s.At(92f).Wave("rogue_raider", Formation.Stream, 7, 0f, 1f, 0.3f, -1f);
            s.At(94f).Tiers(1).Zone(Meteor(5.6f, -3.5f, 0.85f, -2.2f, -0.3f, 6.5f)).AllTiers();
            s.At(95f).Wave("drift_asteroid", Formation.Line, 2, 0f, 4.6f, 0.9f, -1f);
            s.At(97f).Wave("frontier_alien_scout", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(100f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 4.4f);
            s.At(102f).Wave("nebula_jelly", Formation.Single, 1, 0f);
            s.At(103f).Wave("frontier_alien_scout", Formation.Stream, 6, 0f, 1f, 0.4f);
            s.At(106f).Zone(Well(0f, -1.5f, 3.0f, 2.1f, 6f));
            s.At(107f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(110f).Wave("rogue_carrier", Formation.Single, 1, 1.5f);
            s.At(112f).Wave("frontier_alien_scout", Formation.V, 9, 0f, 1.0f);
            s.At(115f).Wave("station_debris", Formation.Staggered, 8, 0f, 1.1f, 0.3f);
            // The old station: a wall of wreckage with meteors punching through it and a carrier lurking behind.
            s.At(119f).Wave("station_debris", Formation.Grid, 12, 0f, 1.1f, 0.45f);
            s.At(120f).Zone(Meteor(-3.2f, 9.5f, 0.9f, 0.6f, -2.4f, 8.5f)).Zone(Meteor(3.2f, 11f, 0.9f, -0.6f, -2.4f, 9.2f));
            s.At(122f).Wave("rogue_carrier", Formation.Single, 1, 0f);
            s.At(123f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.At(126f).Wave("asteroid_mining_bot", Formation.Line, 3, 0f, 2.9f);
            s.At(128f).Zone(Well(0f, -1.5f, 3.0f, 2.1f, 6f));
            s.At(129f).Wave("frontier_alien_scout", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.At(132f).Wave("nebula_jelly", Formation.Line, 3, 0f, 3f);
            s.At(134f).Wave("drift_asteroid", Formation.Line, 3, 0f, 2.9f, 0.8f, 1f);
            s.At(136f).Wave("frontier_alien_scout", Formation.Stream, 7, -2.8f, 1f, 0.35f);
            s.At(137f).Wave("frontier_alien_scout", Formation.Stream, 7, 2.8f, 1f, 0.35f);
            s.At(139f).Tiers(1).Zone(Meteor(-5.6f, -3.0f, 0.85f, 2.2f, -0.3f, 6.5f)).AllTiers();
            s.At(140f).Wave("rogue_raider", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.At(147f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the scrap armada. Carriers in pairs, meteors through the wreckage and wells in the worst places.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("frontier_alien_scout", Formation.V, 9, 0f, 1.0f);
            s.Wait(2f).Wave("asteroid_mining_bot", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(Meteor(-3.4f, 9.5f, 0.9f, 0.7f, -2.6f, 8f)).Zone(Meteor(3.4f, 11.5f, 0.9f, -0.7f, -2.6f, 8.8f));
            s.Wait(1f).Wave("drift_asteroid", Formation.Line, 3, 0f, 3f, 0.7f, 1f);
            s.Wait(1f).Wave("rogue_raider", Formation.Stream, 7, 0f, 1f, 0.3f, 1f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("nebula_jelly", Formation.Line, 3, 0f, 3f);
            s.Wait(1f).Wave("station_debris", Formation.Grid, 12, 0f, 1.1f, 0.45f);
            s.Wait(1f).Wave("frontier_alien_scout", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("frontier_alien_scout", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(2.5f).Zone(Well(0f, -1.5f, 3.2f, 2.2f, 6f));
            s.Wait(1f).Wave("rogue_carrier", Formation.Line, 2, 0f, 4.6f);
            s.Wait(2f).Elite("asteroid_mining_bot", 0f);
            s.Wait(0.5f).Wave("frontier_alien_scout", Formation.V, 8, 0f, 1.1f);
            s.Wait(3.5f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(1f).Zone(Meteor(-5.6f, -3.0f, 0.85f, 2.3f, -0.3f, 6.5f));
            s.Wait(1f).Wave("asteroid_mining_bot", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(3f).Rescue(-2.6f);
            s.Wait(1f).Wave("frontier_alien_scout", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(2f).Wave("drift_asteroid", Formation.Line, 2, 0f, 2.6f, 0.9f, -1f);
            s.Wait(0.5f).Wave("nebula_jelly", Formation.Line, 2, 0f, 5f);
            s.Wait(2.5f).Zone(Well(-2.4f, -2.5f, 2.8f, 2.1f, 6f)).Zone(Meteor(5.6f, -1.0f, 0.85f, -2.3f, -0.4f, 6.5f));
            s.Wait(1f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("frontier_alien_scout", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("rogue_raider", Formation.Stream, 6, 0f, 1f, 0.3f, -1f);
            s.Wait(1f).Tiers(1).Zone(Meteor(0f, 9.5f, 1.0f, 0f, -2.8f, 7.5f)).AllTiers();
            s.Wait(1f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("station_debris", Formation.Staggered, 8, 0f, 1.1f, 0.3f);
            s.Wait(3.5f).Rescue(0.8f);
            s.Wait(1f).Elite("nebula_jelly", -1.5f);
            s.Wait(1f).Wave("rogue_carrier", Formation.Single, 1, 1.5f);
            s.Wait(1f).Wave("rogue_raider", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(2f).Zone(Well(2.4f, -2.5f, 2.8f, 2.1f, 6f));
            s.Wait(1f).Wave("frontier_alien_scout", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("asteroid_mining_bot", Formation.Line, 2, 0f, 4f);
            // The picket line: the armada's last ships, with the belt closing in behind them.
            s.Wait(3f).Wave("station_debris", Formation.Grid, 12, 0f, 1.1f, 0.45f);
            s.Wait(1f).Zone(Meteor(-3.4f, 9.5f, 0.9f, 0.7f, -2.6f, 8f)).Zone(Meteor(3.4f, 11.5f, 0.9f, -0.7f, -2.6f, 8.8f));
            s.Wait(1f).Wave("asteroid_mining_bot", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("rogue_raider", Formation.Pincer, 8, 0f, 1f, 0.3f);
            s.Wait(2f).Wave("frontier_alien_scout", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(1f).Zone(Well(0f, -1.5f, 3.2f, 2.2f, 6f));
            s.Wait(2f).Wave("rogue_carrier", Formation.Line, 2, 0f, 4.6f);
            s.Wait(1f).Wave("nebula_jelly", Formation.Line, 2, 0f, 5f);
            s.Wait(3f).Wave("frontier_alien_scout", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("rogue_raider", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(7f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Asteroid Frontier", Subtitle = "Rocks ahead, keep calm",
                Description = "Tumbling asteroid belts, glowing nebulae and the wrecks of old stations, patrolled by scrap pirates and something very large that thinks it is a planet.",
                EnemyIds = new[] { "frontier_alien_scout", "rogue_raider", "asteroid_mining_bot", "nebula_jelly", "rogue_carrier", "drift_asteroid", "station_debris" },
                MidBossId = "asteroid_behemoth", FinalBossId = "starship_leviathan",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 5f, "Rescue 5 stranded space critters"),
                    Obj(ObjectiveKind.CollectCoins, 250f, "Salvage 250 coins from the wreckage"),
                    Obj(ObjectiveKind.UnderTime, 420f, "Reach the far side in under 7 minutes")
                },
                Story = new[]
                {
                    "Nova: Welcome to the Frontier. Rocks, wrecks and no speed limit — eyes open, everyone.",
                    "Luna: Is that asteroid… looking at us? It is. It's definitely looking at us.",
                    "Sol: A whole pirate flagship, guarding one little fragment. Let's take it apart, one section at a time."
                },
                MechanicNotes = new[]
                {
                    "Grey asteroids cannot be destroyed and block your shots — fly around them. Meteors glow before they turn solid, so clear their path.",
                    "Station debris can be shot apart, and it is full of salvage.",
                    "A swirling ring is a gravity well: it tugs you towards its centre and bends heavy shots."
                },
                FragmentName = "Fragment of Wonder", MusicId = "music_asteroid_frontier", EnvironmentId = "env_asteroid_frontier",
                HostilePalette = new uint[] { 0xFF3D8B, 0x4DFF88, 0x7FD8FF, 0xFFB3E6 },
                SkyTop = 0x05030F, SkyBottom = 0x1B1140, Ground = 0x2A2438, Accent = 0x9B5DE5, Fog = 0x30235C,
                ScrollSpeed = 2.5f, CoinReward = 280, UnlocksAircraftId = "solar_emperor", EnemyHealthScale = 1.4f, BulletSpeedScale = 1.14f,
                Hazards = new[]
                {
                    Well(0f, -1.5f, 3.0f, 2.1f, 6f),
                    Meteor(-3.2f, 9.5f, 0.9f, 0.6f, -2.4f, 8.5f),
                    Meteor(3.2f, 9.5f, 0.9f, -0.6f, -2.4f, 8.5f)
                },
                BonusPickup = PickupKind.Magnet
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
