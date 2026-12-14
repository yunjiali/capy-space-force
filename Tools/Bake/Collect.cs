using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.Procedural;

namespace CapybaraZenForce.Tools
{
    internal static partial class ModelBaker
    {
        /// <summary>
        /// Made-up ids in the "&lt;kind&gt;_&lt;theme&gt;" style that content authors use, to show what the
        /// keyword layer does with ids nobody has written a recipe for.
        /// </summary>
        internal static readonly string[] MadeUpEnemyIds =
        {
            "bee_honey", "snake_jungle", "ufo_neon", "teddy_cursed", "clock_brass", "mushroom_moss", "shark_reef", "squid_ink",
            "cupcake_cherry", "lollipop_swirl", "bean_sour", "snowflake_arctic", "icicle_frozen", "snowman_grumpy", "penguin_royal", "tank_lava",
            "cruiser_void", "bat_midnight", "cat_shadow", "gargoyle_citadel", "cloud_thunder", "mine_sea", "drill_asteroid", "satellite_cosmic",
            "shield_golden", "dice_toy", "flower_dream", "crab_frost", "saucer_candy", "turret_storm", "owl_temple", "dragon_ember",
            "ghost_holo", "golem_stone", "puppet_gear", "fish_electric", "plant_fire", "rocket_sugar", "eye_void", "portal_dream",
            "balloon_storm", "bookshelf_dream", "kite_wind", "chest_gold", "moth_fire", "jelly_citrus", "marble_neon", "flag_royal",
            "wreck_cosmic", "lighthouse_storm", "pillow_sleepy", "soldier_brass", "croc_swamp", "manta_storm", "totem_golden", "donut_berry"
        };

        private static readonly uint[] DemoColours =
        {
            0xE94F64, 0x7E57C2, 0x43A047, 0xFFA726, 0x29B6F6, 0xEC407A, 0x8D6E63, 0x26A69A, 0x5C6BC0, 0xD84315, 0x9CCC65, 0x78909C
        };

        private static uint Hex(string s) => uint.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        private static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>
        /// Enemy and boss records from Tools/Bake/content_snapshot.tsv that are not in this branch's
        /// content database. They are preview input only — the game always uses the content database.
        /// </summary>
        private static void LoadSnapshot(List<EnemyDef> enemies, List<BossDef> bosses, HashSet<string> snapshotIds)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "content_snapshot.tsv");
            if (!File.Exists(path)) { Console.WriteLine("(no content_snapshot.tsv next to the tool: baking the content database only)"); return; }
            Dictionary<string, BossDef> byId = new Dictionary<string, BossDef>();
            Dictionary<string, List<BossPhaseDef>> phases = new Dictionary<string, List<BossPhaseDef>>();
            Dictionary<string, List<BossModuleDef>> modules = new Dictionary<string, List<BossModuleDef>>();
            foreach (string raw in File.ReadAllLines(path))
            {
                if (raw.Length == 0 || raw[0] == '#') continue;
                string[] c = raw.Split('\t');
                switch (c[0])
                {
                    case "E":
                        if (Content.Enemy(c[1]) != null) break;
                        enemies.Add(new EnemyDef
                        {
                            Id = c[1], MeshId = c[2], Archetype = (EnemyArchetype)Enum.Parse(typeof(EnemyArchetype), c[3]), Radius = Num(c[4]),
                            Colour = Hex(c[5]), ColourAccent = Hex(c[6]), Flags = (EnemyFlags)ulong.Parse(c[7], CultureInfo.InvariantCulture)
                        });
                        snapshotIds.Add(c[1]);
                        break;
                    case "B":
                        if (Content.Boss(c[1]) != null) break;
                        BossDef b = new BossDef { Id = c[1], MeshId = c[2], Radius = Num(c[3]), Colour = Hex(c[4]), ColourAccent = Hex(c[5]), ColourGlow = Hex(c[6]), WorldId = c[7], Name = c[8] };
                        byId[b.Id] = b; phases[b.Id] = new List<BossPhaseDef>(); modules[b.Id] = new List<BossModuleDef>();
                        bosses.Add(b);
                        snapshotIds.Add("boss:" + b.Id);
                        break;
                    case "P":
                        if (byId.ContainsKey(c[1])) phases[c[1]].Add(new BossPhaseDef { FormId = c[2].Length == 0 ? null : c[2], Scale = Num(c[3]), Name = c[4] });
                        break;
                    case "M":
                        if (byId.ContainsKey(c[1]))
                            modules[c[1]].Add(new BossModuleDef { Name = c[2], MeshId = c[3].Length == 0 ? null : c[3], OffsetX = Num(c[4]), OffsetY = Num(c[5]), Radius = Num(c[6]), WeakPoint = c[7] == "1", Armour = c[8] == "1" });
                        break;
                }
            }
            foreach (KeyValuePair<string, BossDef> kv in byId)
            {
                kv.Value.Phases = phases[kv.Key].ToArray();
                kv.Value.Modules = modules[kv.Key].ToArray();
            }
        }

        /// <summary>Decides what goes on the contact sheets.</summary>
        private static void Collect()
        {
            // Aircraft, shown as in the game: default skin, default pilot's bust in the cockpit.
            foreach (AircraftDef a in Content.Aircrafts)
            {
                MeshData m = ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow);
                int bare = m.TriangleCount;
                Mount c = ModelLibrary.Cockpit(a);
                m.Append(ModelLibrary.PilotBust(Content.Pilot(a.DefaultPilotId)), c.X, c.Y, c.Z, c.Scale);
                Add("aircraft", a.Id, a.Id + "  (" + bare + " tris)", "game", m, 0.78f);
            }
            foreach (PilotDef p in Content.Pilots)
            {
                MeshData m = ModelLibrary.Pilot(p);
                Add("pilots", p.Id, p.Id + " / " + p.Name + "  (" + m.TriangleCount + ")", "hero", m, 0.7f);
            }
            foreach (PilotDef p in Content.Pilots)
            {
                MeshData m = ModelLibrary.PilotBust(p);
                Add("busts", p.Id, p.Id + " bust  (" + m.TriangleCount + ")", "game", m, 0.6f);
            }
            foreach (PilotDef p in Content.Pilots)
                Add("busts_hero", p.Id, p.Id + " bust", "hero", ModelLibrary.PilotBust(p), 0.6f);

            // Enemies: the content database first, then snapshot records for worlds not in this branch (marked *).
            List<EnemyDef> enemies = new List<EnemyDef>();
            List<BossDef> bosses = new List<BossDef>();
            HashSet<string> fromSnapshot = new HashSet<string>();
            foreach (EnemyDef e in Content.Enemies)
                if (e.Archetype != EnemyArchetype.BossBody && e.Archetype != EnemyArchetype.BossModule) enemies.Add(e);
            foreach (BossDef b in Content.Bosses) bosses.Add(b);
            LoadSnapshot(enemies, bosses, fromSnapshot);

            foreach (EnemyDef e in enemies)
            {
                MeshData m = ModelLibrary.Enemy(e);
                string star = fromSnapshot.Contains(e.Id) ? " *" : "";
                Add("enemies", e.Id, (e.MeshId ?? e.Id) + star + "  [" + ModelLibrary.EnemyBodyPlan(e) + " " + m.TriangleCount + "]", "game_enemy", m);
            }

            // The keyword layer and the fallbacks.
            for (int i = 0; i < MadeUpEnemyIds.Length; i++)
            {
                EnemyDef e = new EnemyDef { Id = MadeUpEnemyIds[i], MeshId = MadeUpEnemyIds[i], Radius = 0.4f, Colour = DemoColours[i % DemoColours.Length], ColourAccent = DemoColours[(i * 5 + 3) % DemoColours.Length] | 0x808080 };
                MeshData m = ModelLibrary.Enemy(e);
                Add("enemy_keywords", e.Id, e.MeshId + "  [" + ModelLibrary.EnemyBodyPlan(e) + " " + m.TriangleCount + "]", "game_enemy", m);
            }
            string[] unknown = { "zzz_unknown_42", "", null, "qwerty", "x9", "thing_stuff", "blorp_fizz", "mk7" };
            for (int i = 0; i < unknown.Length; i++)
            {
                EnemyArchetype arch = (EnemyArchetype)(i * 2 % (int)EnemyArchetype.BossBody);
                EnemyDef e = new EnemyDef { Id = unknown[i] == null ? null : "fallback_" + i, MeshId = unknown[i], Archetype = arch, Radius = 0.4f, Colour = DemoColours[(i + 4) % DemoColours.Length], ColourAccent = 0xFFDD66 };
                MeshData m = ModelLibrary.Enemy(e);
                string shown = unknown[i] == null ? "(null)" : unknown[i].Length == 0 ? "(empty)" : unknown[i];
                Add("enemy_keywords", "unknown_" + i, shown + " / " + arch + "  [" + ModelLibrary.EnemyBodyPlan(e) + " " + m.TriangleCount + "]", "game_enemy", m);
            }

            // Bosses: every phase, with the modules sitting in their cradles as the view would place them.
            foreach (BossDef b in bosses)
            {
                int phases = Math.Max(1, b.Phases.Length);
                string star = fromSnapshot.Contains("boss:" + b.Id) ? " *" : "";
                for (int p = 0; p < phases; p++)
                {
                    MeshData m = ModelLibrary.BossBody(b, p);
                    int bare = m.TriangleCount;
                    for (int i = 0; i < b.Modules.Length; i++)
                    {
                        Mount at = ModelLibrary.BossModuleMount(b, i, p);
                        m.Append(ModelLibrary.BossModule(b, i), at.X, at.Y, at.Z, at.Scale);
                    }
                    string form = p < b.Phases.Length && !string.IsNullOrEmpty(b.Phases[p].FormId) ? " " + b.Phases[p].FormId : "";
                    Add("bosses", b.Id + "_p" + (p + 1), b.Id + star + " p" + (p + 1) + form + "  (" + bare + ")", "game_enemy", m);
                }
            }
            foreach (BossDef b in bosses)
            {
                for (int i = 0; i < b.Modules.Length; i++)
                {
                    MeshData m = ModelLibrary.BossModule(b, i);
                    Add("boss_modules", b.Id + "_m" + i, b.Modules[i].Name + "  [" + ModelLibrary.BossModuleKind(b, i) + " " + m.TriangleCount + "]", "game_enemy", m);
                }
            }

            // Unknown boss ids must still give a boss.
            string[] oddBosses = { "boss_zzz_unknown", "", null, "boss_whale_sky", "boss_tree_ancient", "boss_cake_birthday", "boss_clown_circus", "boss_robot_king" };
            for (int i = 0; i < oddBosses.Length; i++)
            {
                BossDef b = new BossDef
                {
                    Id = "odd_boss_" + i, MeshId = oddBosses[i], Radius = 1.2f, Colour = DemoColours[i % DemoColours.Length], ColourAccent = DemoColours[(i + 5) % DemoColours.Length], ColourGlow = 0xFFE082,
                    Phases = new[] { new BossPhaseDef(), new BossPhaseDef() },
                    Modules = new[]
                    {
                        new BossModuleDef { Name = "Left Cannon", OffsetX = -1.5f, OffsetY = -0.3f, Radius = 0.45f },
                        new BossModuleDef { Name = "Right Cannon", OffsetX = 1.5f, OffsetY = -0.3f, Radius = 0.45f },
                        new BossModuleDef { Name = "Core", OffsetX = 0f, OffsetY = -0.95f, Radius = 0.34f, WeakPoint = true }
                    }
                };
                MeshData m = ModelLibrary.BossBody(b, 1);
                int bare = m.TriangleCount;
                for (int k = 0; k < b.Modules.Length; k++)
                {
                    Mount at = ModelLibrary.BossModuleMount(b, k, 1);
                    m.Append(ModelLibrary.BossModule(b, k), at.X, at.Y, at.Z, at.Scale);
                }
                string shown = oddBosses[i] == null ? "(null)" : oddBosses[i].Length == 0 ? "(empty)" : oddBosses[i];
                Add("bosses_unknown", "odd_boss_" + i, shown + "  [" + ModelLibrary.BossBodyPlan(b) + " " + bare + "]", "game_enemy", m);
            }

            foreach (PickupKind k in Enum.GetValues(typeof(PickupKind)))
            {
                MeshData m = ModelLibrary.Pickup(k);
                Add("pickups", k.ToString(), "pickup " + k + "  (" + m.TriangleCount + ")", "game", m);
            }
            foreach (OrbiterKind k in Enum.GetValues(typeof(OrbiterKind)))
            {
                MeshData m = ModelLibrary.Orbiter(k, 0x62E6FF);
                Add("orbiters", k.ToString(), "orbiter " + k + "  (" + m.TriangleCount + ")", "game", m);
            }

            string[] environments =
            {
                "env_orange_island", "env_emerald_amazon", "env_candy_cosmos", "env_ocean_of_dreams", "env_frost_kingdom", "env_volcano_realm",
                "env_sky_temple", "env_cyber_city", "env_asteroid_frontier", "env_gravity_galaxy", "env_dream_wonderland", "env_nightmare_citadel"
            };
            foreach (string env in environments)
            {
                for (int v = 0; v < 8; v++)
                {
                    MeshData m = ModelLibrary.Prop(env, v);
                    Add("props", env + "_" + v, env.Substring(4) + " " + v + "  (" + m.TriangleCount + ")", "game", m);
                }
            }
        }
    }
}
