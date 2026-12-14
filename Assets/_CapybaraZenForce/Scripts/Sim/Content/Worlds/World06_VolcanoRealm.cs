using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  World 6 — Volcano Realm
        //  Lava rivers, obsidian cliffs and ancient fire temples.
        //  Mechanics: telegraphed eruptions (glowing circles that burst); moving fire barriers
        //  (walls of flame that drift across the lanes); indestructible volcanic boulders.
        //  Hostile shots are magenta / cyan / violet / white so they never hide against the lava.
        // =========================================================================================
        static partial void BuildWorld06()
        {
            const string W = "volcano_realm";

            // A glowing circle on the ground that bursts after its warning.
            ZoneSpawn Eruption(float x, float y, float radius = 1.15f, float telegraph = 1.5f)
                => Hz.Circle(ZoneKind.LavaEruption, x, y, radius, telegraph, 1.5f);
            // A wall of flame that drifts with (vx, vy). Always shorter than the field: slip round its end.
            ZoneSpawn FireWall(float x, float y, float width, float vx, float vy, float life)
                => Hz.Rect(ZoneKind.FireBarrier, x, y, width, 0.5f, 1.2f, life, 0f, vx, vy);
            BossPhaseDef Form(BossPhaseDef phase, float scale, string formId) { phase.Scale = scale; phase.FormId = formId; return phase; }

            Add(new EnemyDef
            {
                Id = "ember_drone", Name = "Ember Drone", Archetype = EnemyArchetype.BasicFighter, WorldId = W, Health = 20f, Radius = 0.36f, Speed = 2.2f,
                Move = MoveKind.Sine, P0 = 0.8f, P1 = 2.2f, Xp = 1, Score = 120, MeshId = "drone_ember", Colour = 0x8E2B1D, ColourAccent = 0x5CE1FF,
                Emitters = new[]
                {
                    Pat.Aimed(4.0f).Rep(2, 0.22f).Look(BulletShape.Needle, 0).Every(2.5f, 0.9f),
                    Pat.Fan(3, 0.5f, 3.1f).Look(BulletShape.Flame, 1).Tier(1).Every(3.6f, 2.1f)
                }
            });
            Add(new EnemyDef
            {
                Id = "cinder_dart", Name = "Cinder Dart", Archetype = EnemyArchetype.FastInterceptor, WorldId = W, Health = 15f, Radius = 0.32f, Speed = 2.6f,
                Move = MoveKind.Dive, P0 = 4.2f, Xp = 1, Score = 160, CoinChance = 0.25f, MeshId = "dart_cinder", Colour = 0xD9481C, ColourAccent = 0xF2F2F2,
                Emitters = new[] { Pat.Aimed(3.8f).Look(BulletShape.Needle, 0).Tier(1).Every(6f, 1.2f, 1) }
            });
            Add(new EnemyDef
            {
                Id = "magma_blob", Name = "Magma Blob", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 55f, Radius = 0.46f, Speed = 2.1f,
                Move = MoveKind.Bounce, Xp = 2, Score = 300, MeshId = "blob_magma", Colour = 0xC0391B, ColourAccent = 0x40E0D0,
                Emitters = new[]
                {
                    Pat.Fan(3, 0.7f, 2.6f, false).Look(BulletShape.Flame, 1).Every(2.7f, 1.3f),
                    Pat.Ring(8, 2.0f).Look(BulletShape.Orb, 2).Tier(1).Every(4.8f, 3.2f)
                },
                SpawnOnDeathId = "magma_droplet", SpawnOnDeathCount = 2
            });
            Add(new EnemyDef
            {
                Id = "magma_droplet", Name = "Magma Droplet", Archetype = EnemyArchetype.EnvironmentalCreature, WorldId = W, Health = 10f, Radius = 0.26f, Speed = 2.5f,
                Move = MoveKind.ZigZag, P1 = 0.7f, Xp = 1, Score = 60, MeshId = "droplet_magma", Colour = 0xE2531F, ColourAccent = 0x40E0D0,
                Emitters = new[] { Pat.Aimed(3.4f).Look(BulletShape.Flame, 1).Tier(2).Every(3.2f, 1.4f, 2) }
            });
            Add(new EnemyDef
            {
                Id = "flame_sentinel", Name = "Flame Sentinel", Archetype = EnemyArchetype.HeavyFighter, WorldId = W, Health = 140f, Radius = 0.5f, Speed = 1.6f,
                Move = MoveKind.EnterHover, P0 = 4.9f, P1 = 8f, Xp = 3, Score = 450, MeshId = "robot_flame", Colour = 0x5A4A46, ColourAccent = 0xFF6A2B,
                Emitters = new[]
                {
                    Pat.Fan(5, 0.9f, 3.0f).Look(BulletShape.Flame, 1).Every(2.4f, 1.2f),
                    Pat.Ring(10, 2.1f).Look(BulletShape.Orb, 2).Tier(1).Every(4.4f, 3f)
                },
                DeathPattern = Pat.Ring(8, 2.4f).Look(BulletShape.Flame, 1).Tier(2)
            });
            Add(new EnemyDef
            {
                Id = "pyro_launcher", Name = "Pyro Launcher", Archetype = EnemyArchetype.MissileLauncher, WorldId = W, Health = 100f, Radius = 0.47f, Speed = 1.7f,
                Move = MoveKind.Strafe, P0 = 5.6f, P1 = 2.2f, P2 = 10f, Flags = EnemyFlags.Armoured, Armour = 0.35f, Xp = 3, Score = 500, MeshId = "launcher_pyro",
                Colour = 0x3B3440, ColourAccent = 0xFF4FB3,
                Emitters = new[]
                {
                    // Fire-wisps: slow seekers that give up the chase after a moment.
                    Pat.Homing(2, 2.7f, 1.5f, 1.8f).Look(BulletShape.Diamond, 2).Every(3.3f, 1.5f),
                    Pat.Aimed(4.1f, 2, 0.2f).Look(BulletShape.Needle, 0).Tier(1).Every(4.6f, 3.1f)
                }
            });
            Add(new EnemyDef
            {
                Id = "volcanic_boulder", Name = "Volcanic Boulder", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 999f, Radius = 0.55f, Speed = 1.6f, Move = MoveKind.Drift, P0 = 0.9f,
                Flags = EnemyFlags.Indestructible | EnemyFlags.PullImmune | EnemyFlags.FreezeImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "boulder_volcanic", Colour = 0x2B2326, ColourAccent = 0xFF6A2B
            });
            Add(new EnemyDef
            {
                Id = "obsidian_geode", Name = "Obsidian Geode", Archetype = EnemyArchetype.Obstacle, WorldId = W, Health = 45f, Radius = 0.45f, Speed = 0f, Move = MoveKind.Ground,
                Flags = EnemyFlags.Destructible | EnemyFlags.NoContactDamage | EnemyFlags.Ground, Xp = 2, Score = 220, CoinChance = 0.9f, HeartChance = 0.05f,
                MeshId = "geode_obsidian", Colour = 0x1F1A24, ColourAccent = 0xB98CFF
            });

            // ---- Mid-boss: Magma Golem ------------------------------------------------------------------
            Add(new BossDef
            {
                Id = "magma_golem", Name = "Magma Golem", Title = "The Grumbling Mountain", WorldId = W, IsFinal = false,
                IntroLine = "WHO… WOKE… THE MOUNTAIN? Oh. Tiny aeroplanes.", DefeatLine = "Crumbling… back to… my nap…",
                Description = "A sleepy giant of cooling lava in a suit of obsidian plates. Knock the plates off one by one to reach the molten core underneath.",
                Health = 8000f, Radius = 1.2f, HoverY = 4.4f, MeshId = "boss_magma_golem", IntroStyle = "lava_rise", SoundSet = "golem",
                Colour = 0x4A2F2A, ColourAccent = 0x241F2E, ColourGlow = 0xFF6A2B, CoinReward = 85, Score = 30000,
                Modules = new[]
                {
                    ArmourPlate("Left Breastplate", -0.62f, -0.8f, 0.5f, 0.08f),
                    ArmourPlate("Belt Plate", 0f, -1.0f, 0.5f, 0.08f),
                    ArmourPlate("Right Breastplate", 0.62f, -0.8f, 0.5f, 0.08f),
                    WeakPoint("Molten Core", 0f, -0.9f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Obsidian Armour", 0.36f, BossMoveKind.Sweep, 0.9f, null,
                        Attack("Boulder Toss", 0.9f, 2.6f, 1.5f, Pat.Delayed(6, 2.2f, 5f, 1.0f, 3.4f, true).Look(BulletShape.Diamond, 2)),
                        Attack("Magma Spit", 0.8f, 2.2f, 1.5f, Pat.Fan(5, 0.95f, 3.2f).Rep(3, 0.55f).Look(BulletShape.Flame, 1)),
                        Attack("Stomp", 1.0f, 3.0f, 1.5f, Pat.Ring(10, 2.1f).Look(BulletShape.Orb, 3))
                            .Zones(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.3f, 1.4f), Eruption(-3.1f, -3.4f, 1.1f, 1.7f), Eruption(3.1f, -3.4f, 1.1f, 1.7f)),
                        Attack("Rockslide", 0.9f, 3.4f, 1.4f, Pat.Wall(2.4f, 3, 1.15f, 1, 1.9f).Look(BulletShape.Square, 3)).Tier(1)),
                    Phase("Cracked Shell", 0.32f, BossMoveKind.Hover, 1.0f, "Crack! …That bit was load-bearing, you know.",
                        Attack("Lava Geysers", 1.0f, 3.2f, 1.5f, Pat.Rain(2, 2.6f, 9, 0.3f).Look(BulletShape.Flame, 1))
                            .Zones(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.3f, 1.4f), Eruption(-1.9f, -5.2f, 1.0f, 2.0f), Eruption(1.9f, -5.2f, 1.0f, 2.6f)),
                        Attack("Molten Slam", 1.1f, 3.4f, 1.5f, Pat.Aimed(4.2f, 3, 0.45f).Look(BulletShape.Needle, 0).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Splatter", 0.8f, 1.8f, 1.6f).Summon("magma_droplet", 4),
                        Attack("Pebble Dash", 0.8f, 2.4f, 1.4f, Pat.Fan(6, 1.3f, 3.1f).Rep(2, 0.8f).Look(BulletShape.Diamond, 2))),
                    // No hazard zones in the last phase (here and on every boss in this file): see the note on the Inferno Phoenix.
                    Form(Phase("Molten Core", 0.32f, BossMoveKind.FigureEight, 1.1f, "My lovely armour! Right — no more Mister Lukewarm!",
                        Attack("Core Flare", 1.0f, 4.2f, 1.5f, Pat.Ring(11, 2.3f).Rep(4, 1.0f).Spun(0.17f).Look(BulletShape.Flame, 1)),
                        Attack("Cinder Spiral", 0.9f, 3.2f, 1.4f, Pat.Spiral(3, 24, 0.13f, 0.2f, 2.7f).Look(BulletShape.Orb, 2)),
                        Attack("Rolling Boulder", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Meltdown", 0.9f, 3.0f, 1.4f, Pat.Burst(14, 1.5f, 3.0f).Rep(2, 1.1f).Look(BulletShape.Flame, 1), Pat.Aimed(4.2f, 2, 0.5f).Look(BulletShape.Needle, 0)).Tier(1)), 0.92f, "molten_core")
                }
            });

            // ---- Final boss: Inferno Phoenix ------------------------------------------------------------
            Add(new BossDef
            {
                Id = "inferno_phoenix", Name = "Inferno Phoenix", Title = "Keeper of the Crater", WorldId = W, IsFinal = true,
                IntroLine = "Visitors! How lovely. Do mind the feathers — they're a touch warm.", DefeatLine = "Phew… I think I'll just… smoulder here a while.",
                Description = "A show-off firebird nesting in the crater. Singe its tail feathers and it bursts into an even grander form for the finale.",
                Health = 13600f, Radius = 1.25f, HoverY = 4.7f, MeshId = "boss_inferno_phoenix", IntroStyle = "crater_burst", SoundSet = "phoenix",
                Colour = 0xD6361F, ColourAccent = 0x7A1E3C, ColourGlow = 0xFFD9A0, CoinReward = 170, Score = 80000,
                Modules = new[]
                {
                    Turret("Left Wing", -1.6f, 0.05f, 0.5f, 0.07f, Pat.Fan(3, 0.45f, 3.3f).Look(BulletShape.Flame, 1).Every(3.3f, 2.2f)),
                    Turret("Right Wing", 1.6f, 0.05f, 0.5f, 0.07f, Pat.Fan(3, 0.45f, 3.3f).Look(BulletShape.Flame, 1).Every(3.3f, 3.85f)),
                    Turret("Left Tail Plume", -0.55f, -0.95f, 0.46f, 0.13f),
                    Turret("Right Tail Plume", 0.55f, -0.95f, 0.46f, 0.13f),
                    WeakPoint("Ember Heart", 0f, -1.0f, 0.34f)
                },
                Phases = new[]
                {
                    Phase("Firebird", 0.36f, BossMoveKind.Sweep, 1.0f, null,
                        Attack("Feather Fan", 0.8f, 2.2f, 1.5f, Pat.Fan(7, 1.6f, 3.0f).Rep(2, 0.7f).Look(BulletShape.Flame, 1)),
                        Attack("Wingbeat Volley", 0.9f, 2.6f, 1.4f, Pat.Line(3, 3.4f).Rep(3, 0.7f).Look(BulletShape.Needle, 0)).Modules(),
                        Attack("Flame Breath", 1.0f, 2.4f, 1.6f, Pat.Laser(0.7f, 1.5f)),
                        Attack("Fire Curtain", 1.0f, 3.8f, 1.5f, Pat.Aimed(4.2f, 2, 0.6f).Look(BulletShape.Needle, 0).Tier(1))
                            .Zones(FireWall(-2.7f, 2.4f, 3.0f, 0f, -1.8f, 4.6f), FireWall(2.7f, 4.6f, 3.0f, 0f, -1.8f, 5.6f))),
                    Phase("Firestorm", 0.32f, BossMoveKind.FigureEight, 1.1f, "Is it warm in here, or is it just ME?",
                        Attack("Ember Spiral", 0.9f, 3.4f, 1.5f, Pat.Spiral(3, 26, 0.12f, 0.21f, 2.8f).Look(BulletShape.Flame, 1)),
                        Attack("Hatchlings", 0.8f, 2.0f, 1.8f).Summon("ember_drone", 4),
                        Attack("Eruption Chain", 1.0f, 3.4f, 1.5f, Pat.Fan(5, 1.0f, 3.1f).Rep(2, 0.9f).Look(BulletShape.Diamond, 2))
                            .Zones(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.3f, 1.4f), Eruption(-2.9f, -4.6f, 1.1f, 1.9f), Eruption(0f, -2.4f, 1.1f, 2.4f), Eruption(2.9f, -4.6f, 1.1f, 2.9f)),
                        Attack("Talon Swoop", 0.7f, 5.6f, 1.6f).Moving(BossMoveKind.Charge),
                        Attack("Supernova", 1.1f, 3.6f, 1.6f, Pat.Ring(12, 2.2f).Rep(2, 1.4f).Look(BulletShape.Diamond, 2).Tier(1)).Zones(Hz.Shockwave(3.0f, 3, 0.5f, 1.1f, 3.4f)),
                        Attack("Crossfire", 0.9f, 2.8f, 1.4f, Pat.Cross(8, 3.0f, 6, 0.42f, 0.2f).Look(BulletShape.Square, 3)).Tier(2)),
                    // The last phase of a boss deliberately spawns no hazard zones. A boss clears every hostile zone the instant
                    // it is defeated, and if the final blow comes from one of the player's own lingering zones (burning ground,
                    // frost field and so on) that clear happens in the middle of the zone update. Keeping the finale zone-free
                    // sidesteps it; the transformation, new movement and new pattern family carry the phase instead.
                    Form(Phase("Inferno Reborn", 0.32f, BossMoveKind.Circle, 0.9f, "FROM THE ASHES! Oh, I do love this bit.",
                        Attack("Twin Flame Spiral", 0.9f, 3.6f, 1.5f, Pat.DoubleSpiral(2, 28, 0.12f, 0.19f, 2.7f).Look(BulletShape.Flame, 1)),
                        Attack("Solar Flare", 1.1f, 6.2f, 1.6f, Pat.Laser(0.7f, 1.8f, 0.24f).Rep(2, 3.2f)),
                        Attack("Ash Rain", 0.8f, 3.2f, 1.4f, Pat.Rain(3, 2.8f, 12, 0.24f).Look(BulletShape.Shard, 3)),
                        Attack("Rising Ashes", 0.9f, 2.6f, 1.6f, Pat.Expanding(14, 1.3f, 1.5f).Rep(2, 1.2f).Look(BulletShape.Ring, 2)).Shielded(),
                        Attack("Wall of Fire", 1.0f, 4.0f, 1.5f, Pat.Wall(2.5f, 3, 1.2f, 1, 1.8f).Look(BulletShape.Square, 3), Pat.Fan(3, 0.6f, 3.8f).Rep(3, 1.2f).Look(BulletShape.Needle, 0)).Tier(1)), 1.3f, "inferno_reborn")
                }
            });

            // ---- Mission -------------------------------------------------------------------------------
            Script s = new Script();
            s.At(1.0f).Story(0);
            // ---- Act 1: the lava fields. One family at a time, and the first eruptions well away from the centre lane.
            s.At(2.5f).Wave("ember_drone", Formation.Line, 5, 0f, 1.4f);
            s.At(6f).Wave("ember_drone", Formation.V, 7, 0f, 1.1f);
            s.At(9f).Zone(Eruption(-2.7f, -4.4f, 1.15f, 1.9f));
            s.At(10f).Wave("cinder_dart", Formation.Stream, 4, -1.5f, 1f, 0.5f);
            s.At(12f).Wave("obsidian_geode", Formation.Line, 3, 0f, 2.4f);
            s.At(14f).Wave("ember_drone", Formation.Stream, 6, -2.6f, 1f, 0.45f);
            s.At(16f).Wave("ember_drone", Formation.Stream, 6, 2.6f, 1f, 0.45f);
            s.At(18f).Zone(Eruption(2.7f, -4.4f, 1.15f, 1.9f));
            s.At(20f).Wave("magma_blob", Formation.Line, 2, 0f, 4f);
            s.At(22f).Rescue(-2f);
            s.At(24f).Wave("flame_sentinel", Formation.Line, 2, 0f, 4.4f);
            s.At(26f).Wave("ember_drone", Formation.InvertedV, 7, 0f, 1.1f);
            s.At(29f).Zone(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.6f, 1.4f));
            s.At(31f).Wave("cinder_dart", Formation.Pincer, 6, 0f, 1f, 0.4f, 2.6f);
            s.At(34f).Wave("pyro_launcher", Formation.Line, 2, 0f, 5f);
            s.At(36f).Wave("volcanic_boulder", Formation.Line, 2, 0f, 4f, 0.8f, 1f);
            s.At(38f).Wave("ember_drone", Formation.Arc, 8, 0f, 1.0f, 0.25f);
            s.At(41f).Zone(FireWall(-2.7f, 7.6f, 3.0f, 0f, -1.6f, 9.6f));
            s.At(43f).Wave("magma_blob", Formation.Line, 3, 0f, 2.8f);
            s.At(45f).Wave("magma_droplet", Formation.Stream, 6, 1.5f, 1f, 0.4f);
            s.At(48f).Pickup(PickupKind.ZenOrange, 1.5f);
            // ---- Act 2: the obsidian canyon. Walls of fire drift down the lanes and the squads start to mix.
            s.At(50f).Wave("flame_sentinel", Formation.Line, 3, 0f, 2.9f);
            s.At(52f).Wave("cinder_dart", Formation.Stream, 5, 2f, 1f, 0.4f);
            s.At(54f).Zone(FireWall(2.7f, 7.6f, 3.0f, 0f, -1.6f, 9.6f));
            s.At(55f).Rescue(-2.4f);
            s.At(57f).Wave("ember_drone", Formation.Grid, 9, 0f, 1.2f, 0.5f);
            s.At(60f).Zone(Eruption(0f, -4.8f));
            s.At(60f).Tiers(1).Zone(Eruption(-3.2f, -2.4f, 1.1f, 2.1f)).Zone(Eruption(3.2f, -2.4f, 1.1f, 2.1f)).AllTiers();
            s.At(62f).Wave("volcanic_boulder", Formation.Line, 3, 0f, 2.8f, 0.7f, -1f);
            s.At(63f).Wave("pyro_launcher", Formation.Line, 2, 0f, 6f);
            s.At(65f).Wave("magma_blob", Formation.Pincer, 2, 0f, 1f, 0.2f, 3f);
            s.At(68f).Wave("ember_drone", Formation.V, 7, 0f, 1.1f);
            s.At(70f).Zone(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.5f, 1.4f));
            s.At(72f).Elite("flame_sentinel", 0f);
            s.At(74f).Wave("cinder_dart", Formation.Pincer, 8, 0f, 1f, 0.35f, 3f);
            s.At(77f).Zone(FireWall(-6.2f, -2.2f, 2.6f, 1.3f, 0f, 8.4f));
            s.At(78f).Wave("obsidian_geode", Formation.Line, 2, 0f, 5f);
            s.At(80f).Wave("ember_drone", Formation.Staggered, 8, 0f, 1.2f, 0.4f);
            s.At(84f).Rescue(0.5f);
            s.At(86f).Wave("flame_sentinel", Formation.V, 3, 0f, 2.4f);
            s.At(88f).Wave("pyro_launcher", Formation.Line, 2, 0f, 5.6f);
            s.At(90f).Zone(Eruption(-2.2f, -5.0f));
            s.At(91f).Zone(Eruption(2.2f, -5.0f));
            s.At(92f).Wave("cinder_dart", Formation.Stream, 6, -2f, 1f, 0.35f);
            s.At(95f).Wave("magma_blob", Formation.Line, 3, 0f, 3f);
            s.At(97f).Wave("ember_drone", Formation.Circle, 8, 0f, 1f, 0f, 1.6f);
            s.At(100f).Zone(FireWall(0f, 7.6f, 3.0f, 0f, -1.6f, 9.6f));
            s.At(102f).Wave("flame_sentinel", Formation.Line, 2, 0f, 5f);
            s.At(103f).Wave("ember_drone", Formation.Stream, 6, 0f, 1f, 0.4f);
            // The lava river: flame walls slide in from both banks while the eruptions walk up the middle.
            s.At(108f).Zone(FireWall(-6.2f, -3.4f, 2.6f, 1.3f, 0f, 8.4f));
            s.At(109f).Wave("pyro_launcher", Formation.Line, 2, 0f, 4.4f);
            s.At(110f).Wave("cinder_dart", Formation.Pincer, 8, 0f, 1f, 0.32f, 3f);
            s.At(113f).Zone(Eruption(-3.0f, -4.6f)).Zone(Eruption(0f, -2.6f, 1.15f, 2.1f)).Zone(Eruption(3.0f, -4.6f, 1.15f, 2.7f));
            s.At(114f).Wave("ember_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.At(117f).Wave("magma_blob", Formation.Line, 3, 0f, 2.8f);
            s.At(119f).Zone(FireWall(6.2f, -1.6f, 2.6f, -1.3f, 0f, 8.4f));
            s.At(120f).Wave("flame_sentinel", Formation.Line, 3, 0f, 2.9f);
            s.At(123f).Wave("volcanic_boulder", Formation.Line, 3, 0f, 2.8f, 0.7f, 1f);
            s.At(125f).Wave("ember_drone", Formation.Stream, 7, -2.8f, 1f, 0.35f);
            s.At(126f).Wave("ember_drone", Formation.Stream, 7, 2.8f, 1f, 0.35f);
            s.At(128f).Tiers(1).Zone(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.4f, 1.4f)).AllTiers();
            s.At(129f).Wave("cinder_dart", Formation.Stream, 6, 0f, 1f, 0.3f);
            s.At(135f).Clear(8f);
            s.Wait(1f).Story(1);
            s.Wait(1.5f).Checkpoint(1);
            s.Wait(0.5f).MidBoss();

            // ---- Act 3: the fire temple. Eruptions come in pairs, barriers criss-cross and two elites guard the crater.
            s.Wait(2f).Pickup(PickupKind.Magnet, 0f);
            s.Wait(2f).Wave("ember_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(2f).Zone(FireWall(-2.7f, 7.6f, 3.0f, 0f, -1.7f, 9.2f));
            s.Wait(1f).Wave("pyro_launcher", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("volcanic_boulder", Formation.Line, 3, 0f, 3f, 0.6f, 1f);
            s.Wait(1f).Wave("cinder_dart", Formation.Stream, 7, 1.5f, 1f, 0.32f);
            s.Wait(3f).Rescue(2.6f);
            s.Wait(1f).Wave("flame_sentinel", Formation.Line, 3, 0f, 2.8f);
            s.Wait(1f).Zone(Eruption(-2.4f, -4.8f)).Zone(Eruption(2.4f, -4.8f, 1.15f, 2.3f));
            s.Wait(1f).Wave("ember_drone", Formation.Stream, 7, -3f, 1f, 0.35f);
            s.Wait(0.5f).Wave("ember_drone", Formation.Stream, 7, 3f, 1f, 0.35f);
            s.Wait(3f).Wave("magma_blob", Formation.Line, 4, 0f, 2.2f);
            s.Wait(2f).Zone(FireWall(6.2f, -2.0f, 2.6f, -1.4f, 0f, 8f));
            s.Wait(1f).Elite("pyro_launcher", 0f);
            s.Wait(1f).Wave("cinder_dart", Formation.Pincer, 8, 0f, 1f, 0.3f, 3f);
            s.Wait(3f).Wave("obsidian_geode", Formation.Line, 3, 0f, 2.6f);
            s.Wait(1f).Wave("flame_sentinel", Formation.InvertedV, 3, 0f, 2.6f);
            s.Wait(2f).Zone(Hz.AtPlayer(ZoneKind.LavaEruption, 1.05f, 1.4f, 1.4f));
            s.Wait(1f).Rescue(-2.6f);
            s.Wait(1f).Wave("ember_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(3f).Zone(FireWall(2.7f, 7.6f, 3.0f, 0f, -1.7f, 9.2f));
            s.Wait(1f).Wave("pyro_launcher", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("volcanic_boulder", Formation.Line, 2, 0f, 2.5f, 0.8f, -1f);
            s.Wait(3f).Pickup(PickupKind.ZenOrange, -1.5f);
            s.Wait(1f).Wave("magma_droplet", Formation.Arc, 9, 0f, 1.0f, 0.2f);
            s.Wait(2f).Wave("cinder_dart", Formation.Stream, 6, -1.5f, 1f, 0.3f);
            s.Wait(1f).Tiers(1).Zone(Eruption(0f, -5.2f)).Zone(Eruption(-3.3f, -3.0f, 1.1f, 2.2f)).Zone(Eruption(3.3f, -3.0f, 1.1f, 2.2f)).AllTiers();
            s.Wait(1f).Wave("flame_sentinel", Formation.Line, 2, 0f, 5f);
            s.Wait(0.5f).Wave("magma_blob", Formation.Line, 3, 0f, 2.4f);
            s.Wait(4f).Rescue(0.8f);
            s.Wait(1f).Elite("flame_sentinel", -1.5f);
            s.Wait(1f).Wave("cinder_dart", Formation.Stream, 8, 2f, 1f, 0.28f);
            s.Wait(2f).Zone(FireWall(0f, 7.6f, 3.2f, 0f, -1.7f, 9.2f));
            s.Wait(1f).Wave("ember_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("pyro_launcher", Formation.Pincer, 2, 0f, 1f, 0.2f, 3.2f);
            // The crater rim: everything the temple has left, all at once.
            s.Wait(3f).Wave("magma_blob", Formation.Line, 4, 0f, 2.2f);
            s.Wait(1f).Zone(FireWall(-2.7f, 7.6f, 3.0f, 0f, -1.7f, 9.2f)).Zone(FireWall(2.7f, 10.2f, 3.0f, 0f, -1.7f, 10.8f));
            s.Wait(1f).Wave("flame_sentinel", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("cinder_dart", Formation.Pincer, 8, 0f, 1f, 0.3f, 3f);
            s.Wait(2f).Zone(Eruption(-2.4f, -4.8f)).Zone(Eruption(2.4f, -4.8f, 1.15f, 2.2f));
            s.Wait(1f).Wave("ember_drone", Formation.Grid, 12, 0f, 1.15f, 0.45f);
            s.Wait(3f).Wave("pyro_launcher", Formation.Line, 3, 0f, 2.8f);
            s.Wait(2f).Wave("ember_drone", Formation.V, 9, 0f, 1.0f);
            s.Wait(1f).Wave("cinder_dart", Formation.Stream, 8, 0f, 1f, 0.28f);
            s.Wait(6f).Clear(9f);
            s.Wait(1f).Story(2);
            s.Wait(1.5f).Checkpoint(2);
            s.Wait(0.5f).FinalBoss();

            WorldDef world = Add(new WorldDef
            {
                Id = W, Name = "Volcano Realm", Subtitle = "When it glows, it blows",
                Description = "Rivers of lava, glittering obsidian and ancient fire temples — with a very house-proud phoenix guarding a fragment in the crater.",
                EnemyIds = new[] { "ember_drone", "cinder_dart", "magma_blob", "magma_droplet", "flame_sentinel", "pyro_launcher", "volcanic_boulder", "obsidian_geode" },
                MidBossId = "magma_golem", FinalBossId = "inferno_phoenix",
                Objectives = new[]
                {
                    Obj(ObjectiveKind.RescueAnimals, 4f, "Rescue 4 singed friends"),
                    Obj(ObjectiveKind.GrazeCount, 40f, "Graze 40 hostile shots"),
                    Obj(ObjectiveKind.KillPercent, 70f, "Defeat 70% of the temple's fire guard")
                },
                Story = new[]
                {
                    "Ember: Welcome to my favourite holiday spot! Watch the ground, squadron — when it glows, it blows.",
                    "Coco: That hill just stood up. Hills are NOT supposed to stand up!",
                    "Clementine: The fragment is in the crater, and so is something with very large wings. Stay calm — and stay cool."
                },
                MechanicNotes = new[]
                {
                    "A glowing circle means an eruption is on its way — leave the ring before it bursts.",
                    "Walls of fire drift across the sky. Slip round the ends, never through the middle.",
                    "Volcanic boulders block shots and cannot be destroyed — fly around them."
                },
                FragmentName = "Fragment of Warmth", MusicId = "music_volcano_realm", EnvironmentId = "env_volcano_realm",
                HostilePalette = new uint[] { 0xFF3DD4, 0x3DF2FF, 0xB98CFF, 0xF4F8FF },
                SkyTop = 0x2A0E18, SkyBottom = 0x7A2414, Ground = 0x1C1516, Accent = 0xFF5A1F, Fog = 0x5C2A22,
                ScrollSpeed = 2.3f, CoinReward = 220, UnlocksAircraftId = "phoenix_rider", EnemyHealthScale = 1.25f, BulletSpeedScale = 1.08f,
                Hazards = new[]
                {
                    Hz.AtPlayer(ZoneKind.LavaEruption, 1.1f, 1.5f, 1.5f),
                    Hz.Circle(ZoneKind.LavaEruption, 0f, -3.5f, 1.25f, 1.7f, 1.6f),
                    Hz.Rect(ZoneKind.FireBarrier, 0f, 7.6f, 3.2f, 0.5f, 1.2f, 9.4f, 0f, 0f, -1.7f)
                },
                BonusPickup = PickupKind.Bomb
            });
            world.Timeline.AddRange(s.Events);
        }
    }
}
