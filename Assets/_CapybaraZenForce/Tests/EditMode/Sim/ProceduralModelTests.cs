using System;
using System.Collections.Generic;
using NUnit.Framework;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.Procedural;

namespace CapybaraZenForce.Tests
{
    /// <summary>
    /// The procedural model library: every model the game can ask for builds a valid, budgeted,
    /// deterministic mesh. These tests say nothing about how the models look — that is judged from
    /// the preview-harness contact sheets in docs/preview/models.
    /// </summary>
    public class ProceduralModelTests
    {
        // ---- ids --------------------------------------------------------------------------------------

        // Enemy mesh ids authored across the twelve worlds at the time of writing. The tests also walk
        // the content database, so this list only has to keep the recipes honest on branches that do
        // not contain every world yet.
        private static readonly string[] KnownEnemyMeshIds =
        {
            "rescue_pod", "balloon", "dummy", "drone_fruit", "thief_glider", "robot_coconut", "crab_mech", "turret_palm", "obstacle_log", "crate_orange",
            "drone_jungle", "glider_toucan", "croc_mech", "launcher_seed", "plant_snapvine", "pouncer_canopy", "obstacle_creeper", "totem_corrupted",
            "doughnut_candy", "roller_gumball", "puff_marshmallow", "jelly_wobbler", "jelly_bit", "machine_gumball", "turret_candy_cane", "obstacle_jawbreaker",
            "drone_jellyfish", "fish_piranha", "fish_torpedo", "launcher_bubble", "robot_lantern_diver", "drone_seahorse", "ray_mirage", "buoy_bubble",
            "drone_snowball", "robot_penguin_slider", "robot_penguin_captain", "golem_ice", "wisp_frost", "sprite_aurora", "turret_ice_crystal", "obstacle_ice_block",
            "drone_ember", "dart_cinder", "blob_magma", "droplet_magma", "robot_flame", "launcher_pyro", "boulder_volcanic", "geode_obsidian",
            "drone_temple", "wisp_wind", "guardian_sky", "spirit_chime", "statue_flying", "herald_temple", "turret_windmill", "islet_floating",
            "drone_cyber", "hound_cyber", "sentry_cyber", "phantom_holo", "pylon_shield", "mech_riot", "generator_cyber",
            "scout_frontier", "raider_rogue", "bot_mining", "jelly_nebula", "carrier_rogue", "rock_frontier", "debris_station",
            "drone_graviton", "wisp_darkmatter", "sentinel_void", "anomaly_rift", "manta_darkmatter", "lens_horizon", "obstacle_moonlet", "anchor_wormhole",
            "soldier_windup", "dart_paper", "pillow_grumpy", "puppet_nightmare", "moth_lullaby", "jack_toybox", "musicbox_mender", "obstacle_bookcase",
            "drone_gloom", "dart_umbra", "knight_nightmare", "guardian_corrupted", "banner_midnight", "carrier_dread", "marksman_phantom", "seal_nightmare"
        };

        private static readonly string[] KnownBossMeshIds =
        {
            "boss_coconut_crusher", "boss_orange_devourer", "boss_vine_serpent", "boss_titan_crocodile", "boss_marshmallow_mech", "boss_candy_colossus",
            "boss_jellyfish_queen", "boss_kraken_nautilus", "boss_frostbite_yeti", "boss_aurora_dragon", "boss_magma_golem", "boss_inferno_phoenix",
            "boss_storm_griffin", "boss_celestial_guardian", "boss_neon_enforcer", "boss_cyber_overlord", "boss_asteroid_behemoth", "boss_starship_leviathan",
            "boss_wormhole_serpent", "boss_singularity_titan", "boss_clockwork_teddy", "boss_dream_eater", "boss_midnight_emperor", "boss_nightmare_king"
        };

        private static readonly string[] MadeUpEnemyIds =
        {
            "bee_honey", "snake_jungle", "ufo_neon", "teddy_cursed", "clock_brass", "mushroom_moss", "shark_reef", "squid_ink", "cupcake_cherry", "lollipop_swirl",
            "bean_sour", "snowflake_arctic", "icicle_frozen", "snowman_grumpy", "penguin_royal", "tank_lava", "cruiser_void", "bat_midnight", "cat_shadow", "gargoyle_citadel",
            "cloud_thunder", "mine_sea", "drill_asteroid", "satellite_cosmic", "shield_golden", "dice_toy", "flower_dream", "crab_frost", "saucer_candy", "turret_storm",
            "owl_temple", "dragon_ember", "ghost_holo", "golem_stone", "puppet_gear", "fish_electric", "plant_fire", "rocket_sugar", "eye_void", "portal_dream"
        };

        private static readonly string[] Environments =
        {
            "env_orange_island", "env_emerald_amazon", "env_candy_cosmos", "env_ocean_of_dreams", "env_frost_kingdom", "env_volcano_realm",
            "env_sky_temple", "env_cyber_city", "env_asteroid_frontier", "env_gravity_galaxy", "env_dream_wonderland", "env_nightmare_citadel"
        };

        // ---- helpers ----------------------------------------------------------------------------------

        private static EnemyDef EnemyWith(string meshId, EnemyArchetype archetype = EnemyArchetype.BasicFighter, float radius = 0.4f)
            => new EnemyDef { Id = "test_" + (meshId ?? "null"), MeshId = meshId, Archetype = archetype, Radius = radius, Colour = 0xD84315, ColourAccent = 0x80DEEA };

        private static BossDef BossWith(string meshId, int phases = 3, float radius = 1.2f)
        {
            BossPhaseDef[] p = new BossPhaseDef[phases];
            for (int i = 0; i < phases; i++) p[i] = new BossPhaseDef { Name = "Phase " + (i + 1) };
            return new BossDef
            {
                Id = "test_" + (meshId ?? "null"), MeshId = meshId, Radius = radius, Colour = 0x5E35B1, ColourAccent = 0xFFCC80, ColourGlow = 0x18FFFF, Phases = p,
                Modules = new[]
                {
                    new BossModuleDef { Name = "Left Cannon", OffsetX = -1.5f, OffsetY = -0.3f, Radius = 0.45f },
                    new BossModuleDef { Name = "Right Cannon", OffsetX = 1.5f, OffsetY = -0.3f, Radius = 0.45f },
                    new BossModuleDef { Name = "Armour Plate", OffsetX = 0.6f, OffsetY = -0.7f, Radius = 0.4f, Armour = true },
                    new BossModuleDef { Name = "Core", OffsetX = 0f, OffsetY = -0.95f, Radius = 0.34f, WeakPoint = true }
                }
            };
        }

        private static List<BossDef> AllBosses()
        {
            List<BossDef> list = new List<BossDef>(Content.Bosses);
            HashSet<string> seen = new HashSet<string>();
            foreach (BossDef b in list) seen.Add(b.MeshId ?? "");
            foreach (string id in KnownBossMeshIds) if (seen.Add(id)) list.Add(BossWith(id));
            return list;
        }

        /// <summary>Structural validity that every mesh must satisfy, plus its triangle budget.</summary>
        private static void AssertValid(MeshData m, string what, int budget)
        {
            Assert.IsNotNull(m, what);
            Assert.Greater(m.VertexCount, 0, what + ": no vertices");
            Assert.Greater(m.TriangleCount, 0, what + ": no triangles");
            Assert.AreEqual(m.VertexCount * 3, m.Positions.Count, what + ": positions");
            Assert.AreEqual(m.VertexCount * 3, m.Normals.Count, what + ": normals");
            Assert.AreEqual(m.VertexCount, m.Colours.Count, what + ": colours");
            Assert.AreEqual(0, m.Indices.Count % 3, what + ": index count is not a multiple of three");
            Assert.AreEqual(m.Indices.Count / 3, m.TriangleCount, what + ": triangle count");
            Assert.LessOrEqual(m.TriangleCount, budget, what + ": over its triangle budget");

            for (int i = 0; i < m.Positions.Count; i++)
                if (float.IsNaN(m.Positions[i]) || float.IsInfinity(m.Positions[i])) Assert.Fail(what + ": non-finite position at " + i);
            for (int v = 0; v < m.VertexCount; v++)
            {
                float nx = m.Normals[v * 3], ny = m.Normals[v * 3 + 1], nz = m.Normals[v * 3 + 2];
                float len = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                if (!(MathF.Abs(len - 1f) <= 1e-3f)) Assert.Fail(what + ": normal " + v + " has length " + len);
            }
            int solid = 0;
            double volume = 0;
            for (int t = 0; t < m.Indices.Count; t += 3)
            {
                int a = m.Indices[t], b = m.Indices[t + 1], c = m.Indices[t + 2];
                if (a < 0 || b < 0 || c < 0 || a >= m.VertexCount || b >= m.VertexCount || c >= m.VertexCount) Assert.Fail(what + ": index out of range in triangle " + t / 3);
                double ax = m.Positions[a * 3], ay = m.Positions[a * 3 + 1], az = m.Positions[a * 3 + 2];
                double bx = m.Positions[b * 3], by = m.Positions[b * 3 + 1], bz = m.Positions[b * 3 + 2];
                double cx = m.Positions[c * 3], cy = m.Positions[c * 3 + 1], cz = m.Positions[c * 3 + 2];
                double ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az;
                double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                if (Math.Sqrt(nx * nx + ny * ny + nz * nz) > 1e-9) solid++;
                volume += (ax * (by * cz - bz * cy) + ay * (bz * cx - bx * cz) + az * (bx * cy - by * cx)) / 6.0;
            }
            Assert.Greater(solid, m.TriangleCount / 2, what + ": mostly degenerate triangles");
            // Counter-clockwise from outside means the enclosed (signed) volume is positive.
            Assert.Greater(volume, 0.0, what + ": triangles wind the wrong way (negative volume)");
            Assert.IsTrue(m.Radius > 0f && !float.IsNaN(m.Radius) && !float.IsInfinity(m.Radius), what + ": radius");
            Assert.LessOrEqual(m.MinZ, m.MaxZ, what + ": Z bounds");
        }

        private static string Signature(MeshData m)
            => m.VertexCount + "/" + m.TriangleCount + "/" + MathF.Round(m.MinX, 3) + "," + MathF.Round(m.MaxX, 3) + "," + MathF.Round(m.MinY, 3) + "," + MathF.Round(m.MaxY, 3) + ","
               + MathF.Round(m.MinZ, 3) + "," + MathF.Round(m.MaxZ, 3);

        private static void AssertAllDifferent(List<KeyValuePair<string, MeshData>> models, string what)
        {
            for (int i = 0; i < models.Count; i++)
            {
                for (int j = i + 1; j < models.Count; j++)
                {
                    MeshData a = models[i].Value, b = models[j].Value;
                    string pair = what + " " + models[i].Key + " vs " + models[j].Key;
                    Assert.AreNotEqual(a.PositionHash(), b.PositionHash(), pair + ": identical geometry");
                    Assert.AreNotEqual(Signature(a), Signature(b), pair + ": same vertex count, triangle count and bounding box");
                }
            }
        }

        // ---- aircraft ---------------------------------------------------------------------------------

        [Test]
        public void EveryAircraft_BuildsWithinBudget_AndFitsTheHitbox()
        {
            Assert.AreEqual(12, Content.Aircrafts.Count);
            foreach (AircraftDef a in Content.Aircrafts)
            {
                MeshData m = ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow);
                AssertValid(m, "aircraft " + a.Id, ModelLibrary.AircraftTriangleBudget);
                Assert.LessOrEqual(m.Radius, 0.7f + 1e-3f, a.Id + ": must fit a 0.7 radius");
                Assert.GreaterOrEqual(m.Radius, 0.5f, a.Id + ": far too small");
                int lit = 0;
                for (int v = 0; v < m.VertexCount; v++) if ((m.Colours[v] >> 24) >= 128) lit++;
                Assert.Greater(lit, 6, a.Id + ": no self-lit engine or glow parts");

                Mount c = ModelLibrary.Cockpit(a);
                Assert.Greater(c.Scale, 0.05f, a.Id + ": cockpit scale");
                Assert.IsTrue(c.X >= m.MinX && c.X <= m.MaxX && c.Y >= m.MinY && c.Y <= m.MaxY && c.Z >= m.MinZ - 0.05f && c.Z <= m.MaxZ + 0.2f, a.Id + ": cockpit mount lies outside the airframe");
            }
        }

        [Test]
        public void Aircraft_UseAllThreeColourSlots()
        {
            foreach (AircraftDef a in Content.Aircrafts)
            {
                MeshData m = ModelLibrary.Aircraft(a, 0xFF0000, 0x00FF00, 0x0000FF);
                int red = 0, green = 0, blue = 0;
                for (int v = 0; v < m.VertexCount; v++)
                {
                    uint c = m.Colours[v];
                    int r = (int)((c >> 16) & 255), g = (int)((c >> 8) & 255), b = (int)(c & 255);
                    if (r > 90 && r > g * 2 && r > b * 2) red++;
                    if (g > 90 && g > r * 2 && g > b * 2) green++;
                    if (b > 90 && b > r * 2 && b > g * 2) blue++;
                }
                Assert.Greater(red, 20, a.Id + ": primary colour barely used");
                Assert.Greater(green, 8, a.Id + ": secondary colour barely used");
                Assert.Greater(blue, 3, a.Id + ": glow colour barely used");
            }
        }

        [Test]
        public void TwelveAircraft_AreAllDifferent()
        {
            List<KeyValuePair<string, MeshData>> models = new List<KeyValuePair<string, MeshData>>();
            foreach (AircraftDef a in Content.Aircrafts)
                models.Add(new KeyValuePair<string, MeshData>(a.Id, ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow)));
            AssertAllDifferent(models, "aircraft");
        }

        // ---- pilots -----------------------------------------------------------------------------------

        [Test]
        public void EveryPilot_AndBust_BuildsWithinBudget()
        {
            Assert.AreEqual(13, Content.Pilots.Count);
            foreach (PilotDef p in Content.Pilots)
            {
                MeshData m = ModelLibrary.Pilot(p);
                AssertValid(m, "pilot " + p.Id, ModelLibrary.PilotTriangleBudget);
                float height = m.MaxZ - m.MinZ;
                Assert.IsTrue(height > 0.8f && height < 1.7f, p.Id + ": about one unit tall, was " + height);
                Assert.IsTrue(m.MinZ < 0f && m.MaxZ > 0.4f, p.Id + ": origin should be at the hips");

                MeshData bust = ModelLibrary.PilotBust(p);
                AssertValid(bust, "bust " + p.Id, ModelLibrary.BustTriangleBudget);
                Assert.Less(bust.MaxZ - bust.MinZ, height, p.Id + ": the bust should be shorter than the whole pilot");
            }
        }

        [Test]
        public void ThirteenPilots_AreAllDifferent()
        {
            List<KeyValuePair<string, MeshData>> whole = new List<KeyValuePair<string, MeshData>>(), busts = new List<KeyValuePair<string, MeshData>>();
            foreach (PilotDef p in Content.Pilots)
            {
                whole.Add(new KeyValuePair<string, MeshData>(p.Id, ModelLibrary.Pilot(p)));
                busts.Add(new KeyValuePair<string, MeshData>(p.Id, ModelLibrary.PilotBust(p)));
            }
            AssertAllDifferent(whole, "pilot");
            AssertAllDifferent(busts, "bust");
        }

        [Test]
        public void StarterPilot_WearsAnOrangeOnItsHead()
        {
            PilotDef starter = Content.Pilots[0];
            foreach (MeshData m in new[] { ModelLibrary.Pilot(starter), ModelLibrary.PilotBust(starter) })
            {
                float top = m.MaxZ, band = (m.MaxZ - m.MinZ) * 0.3f;
                int orange = 0;
                for (int v = 0; v < m.VertexCount; v++)
                {
                    if (m.Positions[v * 3 + 2] < top - band) continue;
                    uint c = m.Colours[v];
                    int r = (int)((c >> 16) & 255), g = (int)((c >> 8) & 255), b = (int)(c & 255);
                    if (r > 170 && g > 70 && g < 190 && b < 90) orange++;
                }
                Assert.Greater(orange, 10, starter.Id + ": expected orange vertices at the top of the head");
            }
        }

        // ---- enemies ----------------------------------------------------------------------------------

        [Test]
        public void EveryEnemyInTheDatabase_BuildsWithinBudget_AndMatchesItsRadius()
        {
            Assert.Greater(Content.Enemies.Count, 0);
            foreach (EnemyDef e in Content.Enemies)
            {
                MeshData m = ModelLibrary.Enemy(e);
                if (e.Archetype == EnemyArchetype.BossBody)
                {
                    AssertValid(m, "enemy " + e.Id, ModelLibrary.BossTriangleBudget);
                    Assert.IsTrue(m.Radius >= 1.2f * e.Radius && m.Radius <= 2.4f * e.Radius, e.Id + ": boss body footprint " + m.Radius + " for radius " + e.Radius);
                }
                else if (e.Archetype == EnemyArchetype.BossModule)
                {
                    AssertValid(m, "enemy " + e.Id, ModelLibrary.ModuleTriangleBudget);
                    Assert.IsTrue(m.Radius >= 0.75f * e.Radius && m.Radius <= 1.5f * e.Radius, e.Id + ": module footprint " + m.Radius + " for radius " + e.Radius);
                }
                else
                {
                    AssertValid(m, "enemy " + e.Id, ModelLibrary.EnemyTriangleBudget);
                    Assert.IsTrue(m.Radius >= 0.75f * e.Radius && m.Radius <= 1.7f * e.Radius, e.Id + ": footprint " + m.Radius + " for radius " + e.Radius);
                }
            }
        }

        [Test]
        public void KnownEnemyMeshIds_Build_AndResolveToARecipeRatherThanTheFallback()
        {
            HashSet<string> plans = new HashSet<string>();
            foreach (string id in KnownEnemyMeshIds)
            {
                // The archetype is deliberately unhelpful: the id alone has to pick the body plan.
                EnemyDef e = EnemyWith(id, EnemyArchetype.EnvironmentalCreature, 0.45f);
                EnemyDef other = EnemyWith(id, EnemyArchetype.Carrier, 0.45f);
                MeshData m = ModelLibrary.Enemy(e);
                AssertValid(m, "enemy " + id, ModelLibrary.EnemyTriangleBudget);
                Assert.IsTrue(m.Radius >= 0.75f * e.Radius && m.Radius <= 1.7f * e.Radius, id + ": footprint " + m.Radius);
                Assert.AreEqual(ModelLibrary.EnemyBodyPlan(e), ModelLibrary.EnemyBodyPlan(other), id + ": the body plan should come from the id, not the archetype");
                plans.Add(ModelLibrary.EnemyBodyPlan(e));
            }
            Assert.GreaterOrEqual(plans.Count, 40, "the authored enemy ids should spread over many body plans");
        }

        [Test]
        public void UnknownEnemyMeshIds_StillBuildSomethingSensible()
        {
            string[] ids = { "zzz_unknown_42", "", null, "x", "____", "42", "ünïcödé_thing" };
            foreach (string id in ids)
            {
                foreach (EnemyArchetype archetype in Enum.GetValues(typeof(EnemyArchetype)))
                {
                    EnemyDef e = EnemyWith(id, archetype, 0.4f);
                    if (id == null) e.Id = null;
                    MeshData m = ModelLibrary.Enemy(e);
                    int budget = archetype == EnemyArchetype.BossBody ? ModelLibrary.BossTriangleBudget : ModelLibrary.EnemyTriangleBudget;
                    AssertValid(m, "enemy '" + id + "' as " + archetype, budget);
                }
            }
            AssertValid(ModelLibrary.Enemy(null), "enemy (null definition)", ModelLibrary.EnemyTriangleBudget);
        }

        [Test]
        public void MadeUpKindAndThemeIds_GiveManyDifferentModels()
        {
            Assert.GreaterOrEqual(MadeUpEnemyIds.Length, 40);
            HashSet<string> topologies = new HashSet<string>(), plans = new HashSet<string>();
            HashSet<ulong> shapes = new HashSet<ulong>();
            foreach (string id in MadeUpEnemyIds)
            {
                EnemyDef e = EnemyWith(id);
                MeshData m = ModelLibrary.Enemy(e);
                AssertValid(m, "enemy " + id, ModelLibrary.EnemyTriangleBudget);
                Assert.IsTrue(m.Radius >= 0.75f * e.Radius && m.Radius <= 1.7f * e.Radius, id + ": footprint " + m.Radius);
                topologies.Add(m.VertexCount + "/" + m.TriangleCount);
                plans.Add(ModelLibrary.EnemyBodyPlan(e));
                shapes.Add(m.PositionHash());
            }
            Assert.GreaterOrEqual(topologies.Count, 12, "distinct topologies");
            Assert.GreaterOrEqual(plans.Count, 12, "distinct body plans");
            Assert.AreEqual(MadeUpEnemyIds.Length, shapes.Count, "every made-up id should give its own shape");
        }

        [Test]
        public void ThemeWords_ChangeTheModel()
        {
            MeshData plain = ModelLibrary.Enemy(EnemyWith("drone"));
            foreach (string theme in new[] { "jungle", "ember", "frost", "cyber", "candy", "void", "nightmare", "temple", "storm" })
            {
                MeshData themed = ModelLibrary.Enemy(EnemyWith("drone_" + theme));
                Assert.AreNotEqual(plain.PositionHash(), themed.PositionHash(), "drone_" + theme + " should be decorated differently from a plain drone");
            }
        }

        [Test]
        public void EliteEnemies_LookDifferentFromOrdinaryOnes()
        {
            EnemyDef ordinary = EnemyWith("drone_fruit"), elite = EnemyWith("drone_fruit");
            elite.Flags = EnemyFlags.Elite;
            Assert.AreNotEqual(ModelLibrary.Enemy(ordinary).PositionHash(), ModelLibrary.Enemy(elite).PositionHash());
        }

        // ---- bosses -----------------------------------------------------------------------------------

        [Test]
        public void EveryBoss_BuildsInEveryPhase_WithItsModules()
        {
            List<BossDef> bosses = AllBosses();
            Assert.GreaterOrEqual(bosses.Count, 24);
            foreach (BossDef b in bosses)
            {
                int phases = Math.Max(1, b.Phases.Length);
                for (int p = 0; p < phases; p++)
                {
                    MeshData m = ModelLibrary.BossBody(b, p);
                    AssertValid(m, "boss " + b.MeshId + " phase " + p, ModelLibrary.BossTriangleBudget);
                    Assert.IsTrue(m.Radius >= 1.2f * b.Radius && m.Radius <= 2.4f * b.Radius, b.MeshId + " phase " + p + ": footprint " + m.Radius + " for radius " + b.Radius);
                }
                // Out-of-range phases are clamped rather than thrown.
                AssertValid(ModelLibrary.BossBody(b, -1), "boss " + b.MeshId + " phase -1", ModelLibrary.BossTriangleBudget);
                AssertValid(ModelLibrary.BossBody(b, 99), "boss " + b.MeshId + " phase 99", ModelLibrary.BossTriangleBudget);

                for (int i = 0; i < b.Modules.Length; i++)
                {
                    MeshData m = ModelLibrary.BossModule(b, i);
                    float r = b.Modules[i].Radius;
                    AssertValid(m, "boss " + b.MeshId + " module " + i, ModelLibrary.ModuleTriangleBudget);
                    Assert.IsTrue(m.Radius >= 0.75f * r && m.Radius <= 1.5f * r, b.MeshId + " module " + i + ": footprint " + m.Radius + " for radius " + r);
                    for (int p = 0; p < phases; p++)
                    {
                        // The body shows where each module sits: (-OffsetX, -OffsetY), because the view
                        // turns the nose-forward model to face down the screen.
                        Mount at = ModelLibrary.BossModuleMount(b, i, p);
                        Assert.AreEqual(-b.Modules[i].OffsetX, at.X, 1e-3f, b.MeshId + " module " + i + " mount X");
                        Assert.AreEqual(-b.Modules[i].OffsetY, at.Y, 1e-3f, b.MeshId + " module " + i + " mount Y");
                        Assert.IsFalse(float.IsNaN(at.Z) || float.IsInfinity(at.Z), b.MeshId + " module " + i + " mount Z");
                        Assert.Greater(at.Scale, 0f);
                    }
                }
                AssertValid(ModelLibrary.BossModule(b, -1), "boss " + b.MeshId + " module -1", ModelLibrary.ModuleTriangleBudget);
                AssertValid(ModelLibrary.BossModule(b, 99), "boss " + b.MeshId + " module 99", ModelLibrary.ModuleTriangleBudget);
            }
        }

        [Test]
        public void TwentyFourBosses_AreAllDifferent_AndChangeBetweenPhases()
        {
            List<KeyValuePair<string, MeshData>> models = new List<KeyValuePair<string, MeshData>>();
            HashSet<string> plans = new HashSet<string>();
            foreach (BossDef b in AllBosses())
            {
                MeshData first = ModelLibrary.BossBody(b, 0);
                models.Add(new KeyValuePair<string, MeshData>(b.MeshId, first));
                plans.Add(ModelLibrary.BossBodyPlan(b));
                for (int p = 1; p < b.Phases.Length; p++)
                    Assert.AreNotEqual(first.ContentHash(), ModelLibrary.BossBody(b, p).ContentHash(), b.MeshId + ": phase " + p + " looks identical to phase 0");
            }
            AssertAllDifferent(models, "boss");
            Assert.GreaterOrEqual(plans.Count, 24, "each of the 24 bosses has its own body plan");
        }

        [Test]
        public void UnknownBossMeshIds_StillBuildABoss()
        {
            foreach (string id in new[] { "zzz_unknown_42", "", null, "boss_whale_sky", "boss_tree_ancient", "boss_made_up_thing" })
            {
                BossDef b = BossWith(id, 2);
                for (int p = 0; p < 2; p++)
                    AssertValid(ModelLibrary.BossBody(b, p), "boss '" + id + "' phase " + p, ModelLibrary.BossTriangleBudget);
                for (int i = 0; i < b.Modules.Length; i++)
                    AssertValid(ModelLibrary.BossModule(b, i), "boss '" + id + "' module " + i, ModelLibrary.ModuleTriangleBudget);
            }
            BossDef bare = new BossDef { Id = "bare" };
            AssertValid(ModelLibrary.BossBody(bare, 0), "boss with no phases, modules or colours", ModelLibrary.BossTriangleBudget);
            AssertValid(ModelLibrary.BossModule(bare, 0), "module of a boss with no modules", ModelLibrary.ModuleTriangleBudget);
            AssertValid(ModelLibrary.BossBody(null, 0), "boss (null definition)", ModelLibrary.BossTriangleBudget);
            AssertValid(ModelLibrary.BossModule(null, 0), "module (null definition)", ModelLibrary.ModuleTriangleBudget);
        }

        // ---- pickups, orbiters, props -----------------------------------------------------------------

        [Test]
        public void EveryPickupAndOrbiter_BuildsWithinBudget()
        {
            HashSet<ulong> shapes = new HashSet<ulong>();
            Array pickups = Enum.GetValues(typeof(PickupKind));
            foreach (PickupKind k in pickups)
            {
                MeshData m = ModelLibrary.Pickup(k);
                AssertValid(m, "pickup " + k, ModelLibrary.PickupTriangleBudget);
                Assert.AreEqual(ModelLibrary.PickupRadius, m.Radius, 0.01f, "pickup " + k + " footprint");
                shapes.Add(m.PositionHash());
            }
            Assert.AreEqual(pickups.Length, shapes.Count, "every pickup kind has its own shape");
            AssertValid(ModelLibrary.Pickup((PickupKind)250), "pickup (undefined kind)", ModelLibrary.PickupTriangleBudget);

            shapes.Clear();
            Array orbiters = Enum.GetValues(typeof(OrbiterKind));
            foreach (OrbiterKind k in orbiters)
            {
                MeshData m = ModelLibrary.Orbiter(k, 0x62E6FF);
                AssertValid(m, "orbiter " + k, ModelLibrary.OrbiterTriangleBudget);
                Assert.LessOrEqual(m.Radius, 0.35f, "orbiter " + k + " footprint");
                shapes.Add(m.PositionHash());
                Assert.AreNotEqual(m.ContentHash(), ModelLibrary.Orbiter(k, 0xFF2E88).ContentHash(), "orbiter " + k + " should take the colour it is given");
            }
            Assert.AreEqual(orbiters.Length, shapes.Count, "every orbiter kind has its own shape");
            AssertValid(ModelLibrary.Orbiter((OrbiterKind)250, 0), "orbiter (undefined kind)", ModelLibrary.OrbiterTriangleBudget);
        }

        [Test]
        public void EveryProp_BuildsWithinBudget_AndVariantsDiffer()
        {
            foreach (string env in Environments)
            {
                HashSet<ulong> shapes = new HashSet<ulong>();
                for (int v = 0; v < 8; v++)
                {
                    MeshData m = ModelLibrary.Prop(env, v);
                    AssertValid(m, "prop " + env + " " + v, ModelLibrary.PropTriangleBudget);
                    Assert.IsTrue(m.Radius >= 1f - 1e-3f && m.Radius <= 3f + 1e-3f, env + " " + v + ": footprint radius " + m.Radius);
                    Assert.LessOrEqual(m.MaxZ, m.Radius * 3f, env + " " + v + ": too tall for its footprint");
                    shapes.Add(m.PositionHash());
                }
                Assert.AreEqual(8, shapes.Count, env + ": the eight variants should all differ");
                // Variants outside 0..7 wrap round rather than throw.
                Assert.AreEqual(ModelLibrary.Prop(env, 3).ContentHash(), ModelLibrary.Prop(env, 11).ContentHash());
                Assert.AreEqual(ModelLibrary.Prop(env, 7).ContentHash(), ModelLibrary.Prop(env, -1).ContentHash());
            }
            foreach (string env in new[] { "zzz_unknown_42", "", null, "env_made_up_swamp" })
            {
                for (int v = 0; v < 8; v++)
                {
                    MeshData m = ModelLibrary.Prop(env, v);
                    AssertValid(m, "prop '" + env + "' " + v, ModelLibrary.PropTriangleBudget);
                    Assert.IsTrue(m.Radius >= 1f - 1e-3f && m.Radius <= 3f + 1e-3f, "prop '" + env + "' " + v + ": footprint radius " + m.Radius);
                }
            }
        }

        // ---- determinism and robustness ---------------------------------------------------------------

        [Test]
        public void Builders_AreDeterministic()
        {
            // Building in a different order, twice, must give bit-identical meshes: no hidden state.
            List<Func<MeshData>> builders = new List<Func<MeshData>>();
            foreach (AircraftDef a in Content.Aircrafts) { AircraftDef d = a; builders.Add(() => ModelLibrary.Aircraft(d, d.ColourPrimary, d.ColourSecondary, d.ColourGlow)); }
            foreach (PilotDef p in Content.Pilots) { PilotDef d = p; builders.Add(() => ModelLibrary.Pilot(d)); builders.Add(() => ModelLibrary.PilotBust(d)); }
            foreach (EnemyDef e in Content.Enemies) { EnemyDef d = e; builders.Add(() => ModelLibrary.Enemy(d)); }
            foreach (string id in KnownEnemyMeshIds) { string d = id; builders.Add(() => ModelLibrary.Enemy(EnemyWith(d))); }
            foreach (BossDef b in AllBosses())
            {
                BossDef d = b;
                for (int p = 0; p < Math.Max(1, b.Phases.Length); p++) { int phase = p; builders.Add(() => ModelLibrary.BossBody(d, phase)); }
                for (int i = 0; i < b.Modules.Length; i++) { int module = i; builders.Add(() => ModelLibrary.BossModule(d, module)); }
            }
            foreach (PickupKind k in Enum.GetValues(typeof(PickupKind))) { PickupKind d = k; builders.Add(() => ModelLibrary.Pickup(d)); }
            foreach (OrbiterKind k in Enum.GetValues(typeof(OrbiterKind))) { OrbiterKind d = k; builders.Add(() => ModelLibrary.Orbiter(d, 0x62E6FF)); }
            foreach (string env in Environments) for (int v = 0; v < 8; v++) { string d = env; int variant = v; builders.Add(() => ModelLibrary.Prop(d, variant)); }

            ulong[] first = new ulong[builders.Count];
            for (int i = 0; i < builders.Count; i++) first[i] = builders[i]().ContentHash();
            for (int i = builders.Count - 1; i >= 0; i--)
                Assert.AreEqual(first[i], builders[i]().ContentHash(), "builder " + i + " gave a different mesh the second time");
        }

        [Test]
        public void NullAndUnknownDefinitions_NeverThrow()
        {
            AssertValid(ModelLibrary.Aircraft(null, 0xFFA726, 0xFFFFFF, 0x80DEEA), "aircraft (null definition)", ModelLibrary.AircraftTriangleBudget);
            AssertValid(ModelLibrary.Aircraft(new AircraftDef { Id = "mystery_ship" }, 0, 0, 0), "aircraft with an unknown id", ModelLibrary.AircraftTriangleBudget);
            Assert.Greater(ModelLibrary.Cockpit(null).Scale, 0f);
            Assert.Greater(ModelLibrary.Cockpit(new AircraftDef { Id = "mystery_ship" }).Scale, 0f);
            AssertValid(ModelLibrary.Pilot(null), "pilot (null definition)", ModelLibrary.PilotTriangleBudget);
            AssertValid(ModelLibrary.PilotBust(null), "bust (null definition)", ModelLibrary.BustTriangleBudget);
            AssertValid(ModelLibrary.Pilot(new PilotDef { Id = "mystery_pilot" }), "pilot with an unknown id", ModelLibrary.PilotTriangleBudget);
            AssertValid(ModelLibrary.PilotBust(new PilotDef { Id = "mystery_pilot" }), "bust with an unknown id", ModelLibrary.BustTriangleBudget);
        }

        [Test]
        public void MeshData_Append_KeepsTheMeshValid()
        {
            AircraftDef a = Content.Aircrafts[0];
            MeshData m = ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow);
            int before = m.TriangleCount;
            Mount c = ModelLibrary.Cockpit(a);
            MeshData bust = ModelLibrary.PilotBust(Content.Pilots[0]);
            m.Append(bust, c.X, c.Y, c.Z, c.Scale);
            Assert.AreEqual(before + bust.TriangleCount, m.TriangleCount);
            AssertValid(m, "aircraft with its pilot", ModelLibrary.AircraftTriangleBudget + ModelLibrary.BustTriangleBudget);
        }
    }
}
