using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tools
{
    /// <summary>
    /// Headless balance runner. Every number it prints is measured from a real simulation run in
    /// this process; nothing is estimated.
    ///
    ///   czf-balance world &lt;worldId|all&gt; [aircraft=orange_fighter] [skill=0.8] [seeds=3] [difficulty=all]
    ///   czf-balance validate
    ///   czf-balance catalogue          (the content database as JSON, for the manifest tools)
    ///   czf-balance sounds             (every sound and music identifier as JSON, for Tools/check_sound_ids.py)
    ///   czf-balance stress [bullets=3000] [enemies=120] [seconds=20]
    ///   czf-balance dps [aircraft=orange_fighter] [seconds=20] [y=3.5]     (every weapon at four upgrade stages)
    ///   czf-balance dps each=&lt;weaponId&gt;                                    (one weapon, one upgrade at a time)
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            string cmd = args.Length > 0 ? args[0] : "validate";
            Dictionary<string, string> opt = new Dictionary<string, string>();
            List<string> pos = new List<string>();
            for (int i = 1; i < args.Length; i++)
            {
                int eq = args[i].IndexOf('=');
                if (eq > 0) opt[args[i].Substring(0, eq)] = args[i].Substring(eq + 1); else pos.Add(args[i]);
            }
            switch (cmd)
            {
                case "validate": return Validate();
                case "catalogue": return Catalogue.Run();
                case "sounds": return Catalogue.Sounds();
                case "world": return World(pos.Count > 0 ? pos[0] : "all", opt);
                case "stress": return Stress(opt);
                case "dps": return Dps(opt);
                case "probe": return Probe(pos.Count > 0 ? pos[0] : null);
                case "trace": return Trace(pos.Count > 0 ? pos[0] : "orange_island", opt);
                default:
                    Console.Error.WriteLine("Unknown command: " + cmd);
                    return 2;
            }
        }

        private static string Opt(Dictionary<string, string> o, string k, string d) => o.TryGetValue(k, out string v) ? v : d;

        private static int Validate()
        {
            List<string> errors = Content.Validate();
            Console.WriteLine($"aircraft={Content.Aircrafts.Count} pilots={Content.Pilots.Count} weapons={Content.Weapons.Count} upgrades={Content.Upgrades.Count} " +
                              $"enemies={Content.Enemies.Count} bosses={Content.Bosses.Count} worlds={Content.Worlds.Count} achievements={Content.Achievements.Count} skins={Content.Skins.Count}");
            foreach (string e in errors) Console.WriteLine("ERROR " + e);
            Console.WriteLine(errors.Count == 0 ? "Content valid." : errors.Count + " content error(s).");
            return errors.Count == 0 ? 0 : 1;
        }

        private static int World(string worldId, Dictionary<string, string> opt)
        {
            string aircraft = Opt(opt, "aircraft", "orange_fighter");
            float skill = float.Parse(Opt(opt, "skill", "0.8"), CultureInfo.InvariantCulture);
            int seeds = int.Parse(Opt(opt, "seeds", "3"));
            string diffOpt = Opt(opt, "difficulty", "all");
            Console.WriteLine("world,difficulty,aircraft,skill,seed,result,time_s,hits,shields_lost,hp_left,level,upgrades,kills,spawned,rescued,peak_bullets,boss_time_s,bosses,objectives,ms_per_sim_s");
            foreach (WorldDef w in Content.Worlds)
            {
                if (worldId != "all" && w.Id != worldId) continue;
                for (int d = 0; d < 4; d++)
                {
                    Difficulty diff = (Difficulty)d;
                    if (diffOpt != "all" && !string.Equals(diffOpt, diff.ToString(), StringComparison.OrdinalIgnoreCase)) continue;
                    for (int s = 1; s <= seeds; s++)
                    {
                        SimConfig cfg = new SimConfig
                        {
                            Mode = GameMode.Campaign, WorldId = w.Id, Difficulty = diff, Seed = (ulong)(s * 7919),
                            Players = new[] { new PlayerSetup { AircraftId = aircraft } }, EmitEvents = false
                        };
                        Stopwatch sw = Stopwatch.StartNew();
                        HeadlessRun.Result r = HeadlessRun.Play(cfg, skill, 1200f);
                        sw.Stop();
                        int done = 0;
                        foreach (bool b in r.Stats.ObjectivesDone) if (b) done++;
                        Console.WriteLine(string.Join(",", w.Id, diff, aircraft, skill.ToString("0.00"), s, r.Phase, r.Time.ToString("0.0"), r.HitsTaken, r.ShieldsLost, r.HpLeft, r.Level, r.UpgradesTaken,
                            r.Stats.EnemiesKilled, r.Stats.EnemiesSpawned, r.Stats.AnimalsRescued, r.PeakBullets, r.Stats.BossTime.ToString("0.0"), r.Stats.BossesDefeated, done,
                            (sw.Elapsed.TotalMilliseconds / Math.Max(0.001, r.Time)).ToString("0.00")));
                    }
                }
            }
            return 0;
        }

        /// <summary>Prints a time series of one run: damage per second, bullets on screen, boss health, upgrades taken.</summary>
        private static int Trace(string worldId, Dictionary<string, string> opt)
        {
            string aircraft = Opt(opt, "aircraft", "orange_fighter");
            float skill = float.Parse(Opt(opt, "skill", "0.8"), CultureInfo.InvariantCulture);
            float every = float.Parse(Opt(opt, "every", "5"), CultureInfo.InvariantCulture);
            Difficulty diff = (Difficulty)Enum.Parse(typeof(Difficulty), Opt(opt, "difficulty", "Medium"), true);
            string mode = Opt(opt, "mode", "Campaign");
            SimConfig cfg = new SimConfig
            {
                Mode = (GameMode)Enum.Parse(typeof(GameMode), mode, true), WorldId = worldId, Difficulty = diff, Seed = ulong.Parse(Opt(opt, "seed", "7919")),
                Players = new[] { new PlayerSetup { AircraftId = aircraft, PrimaryWeaponId = opt.TryGetValue("primary", out string pw) ? pw : null } }, EmitEvents = true
            };
            if (opt.TryGetValue("bosses", out string bl)) cfg.BossIds = bl.Split('+');
            if (opt.TryGetValue("noupgrades", out string _)) cfg.Modifiers = new[] { "debug_no_xp" };
            GameSim sim = new GameSim(cfg);
            float last = 0f, lastDmg = 0f; int lastHits = 0, bulletSum = 0, bulletN = 0, bulletMax = 0;
            float zenDmg = 0f;
            Console.WriteLine("t,phase,level,dps,avg_bullets,max_bullets,enemies,hits,hp,zen,boss,boss_hp%,upgrades");
            HeadlessRun.Result r = HeadlessRun.Play(sim, skill, float.Parse(Opt(opt, "max", "1200"), CultureInfo.InvariantCulture), 0, s2 =>
            {
                bulletSum += s2.Bullets.Count; bulletN++; if (s2.Bullets.Count > bulletMax) bulletMax = s2.Bullets.Count;
                if (s2.Time - last >= every)
                {
                    Player p = s2.Players[0];
                    string boss = s2.Bosses.Count > 0 ? s2.Bosses[0].Def.Id + ":" + s2.Bosses[0].State + ":p" + s2.Bosses[0].Phase : "-";
                    string hp = s2.Bosses.Count > 0 ? (s2.Bosses[0].HealthFraction * 100f).ToString("0") : "-";
                    Console.WriteLine(string.Join(",", s2.Time.ToString("0"), s2.Director.Progress.ToString("0.00"), p.Level, ((p.DamageDealt - lastDmg) / (s2.Time - last)).ToString("0"),
                        (bulletSum / Math.Max(1, bulletN)), bulletMax, s2.Enemies.Count, p.HitsTaken - lastHits, p.Hp, p.Zen.ToString("0"), boss, hp, p.Owned.Count));
                    last = s2.Time; lastDmg = p.DamageDealt; lastHits = p.HitsTaken; bulletSum = 0; bulletN = 0; bulletMax = 0;
                }
            });
            Player pl = sim.Players[0];
            Console.WriteLine($"result={r.Phase} time={r.Time:0.0} hits={r.HitsTaken} level={pl.Level} total_damage={pl.DamageDealt:0} zen_uses={pl.ZenUses} special_uses={pl.SpecialUses} zen_damage={zenDmg:0}");
            Console.Write("upgrades:");
            foreach (UpgradeDef u in pl.Owned) Console.Write(" " + u.Id);
            Console.WriteLine();
            return 0;
        }

        /// <summary>
        /// Measures sustained damage per second of every primary family against training dummies:
        /// at level 1, with the five family upgrades (one stack each), and evolved. Single target and a
        /// row of five. The secondary column measures each secondary alone (primary held silent).
        /// </summary>
        private static float TargetY = 3.5f;
        private static UpgradeDef Only;         // dps each=<weapon>: the single upgrade being measured
        private static int OnlyStacks;

        private static int Dps(Dictionary<string, string> opt)
        {
            TargetY = float.Parse(Opt(opt, "y", "3.5"), CultureInfo.InvariantCulture);
            Console.WriteLine("# dummies at y=" + TargetY.ToString("0.0") + " (the aircraft idles at y=-5.0)");
            float seconds = float.Parse(Opt(opt, "seconds", "20"), CultureInfo.InvariantCulture);
            string aircraftOpt = Opt(opt, "aircraft", "orange_fighter");
            string each = Opt(opt, "each", null);
            if (each != null)
            {
                // One weapon, one upgrade at a time: shows which card helps and which one hurts.
                WeaponDef one = Content.Weapon(each);
                bool prim = one.Slot == WeaponSlot.Primary;
                Console.WriteLine("upgrade,stacks,dps_1t,dps_5t");
                Console.WriteLine("(none),0," + MeasureDps(aircraftOpt, one, 0, 1, seconds, prim).ToString("0") + "," + MeasureDps(aircraftOpt, one, 0, 5, seconds, prim).ToString("0"));
                foreach (UpgradeDef u in Content.Upgrades)
                {
                    if (u.WeaponId != one.Id || u.Category == UpgradeCategory.NewSecondary) continue;
                    for (int n = 1; n <= u.MaxStacks; n++)
                    {
                        Only = u; OnlyStacks = n;
                        Console.WriteLine(u.Id + "," + n + "," + MeasureDps(aircraftOpt, one, 0, 1, seconds, prim).ToString("0") + "," + MeasureDps(aircraftOpt, one, 0, 5, seconds, prim).ToString("0"));
                    }
                }
                Only = null;
                return 0;
            }
            Console.WriteLine("weapon,aircraft,base_1t,base_5t,upgraded_1t,upgraded_5t,evolved_1t,evolved_5t,maxed_1t,maxed_5t");
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Primary) continue;
                float[] r = new float[8];
                for (int stage = 0; stage < 4; stage++)
                    for (int multi = 0; multi < 2; multi++)
                        r[stage * 2 + multi] = MeasureDps(aircraftOpt, w, stage, multi == 1 ? 5 : 1, seconds, true);
                Console.WriteLine(w.Id + "," + aircraftOpt + "," + string.Join(",", Array.ConvertAll(r, x => x.ToString("0"))));
            }
            Console.WriteLine();
            Console.WriteLine("secondary,aircraft,base_1t,base_5t,upgraded_1t,upgraded_5t,maxed_1t,maxed_5t");
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Secondary) continue;
                float[] r = new float[6];
                int k = 0;
                foreach (int stage in new[] { 0, 1, 3 })
                    for (int multi = 0; multi < 2; multi++)
                        r[k++] = MeasureDps(aircraftOpt, w, stage, multi == 1 ? 5 : 1, seconds, false);
                Console.WriteLine(w.Id + "," + aircraftOpt + "," + string.Join(",", Array.ConvertAll(r, x => x.ToString("0"))));
            }
            return 0;
        }

        /// <summary>stage 0 = base, 1 = every family upgrade once, 2 = + evolution, 3 = every family upgrade at max stacks + evolution.</summary>
        private static float MeasureDps(string aircraft, WeaponDef w, int stage, int targets, float seconds, bool primary)
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.Sandbox, Difficulty = Difficulty.Medium, Seed = 4242UL, EmitEvents = false,
                Modifiers = new[] { "sandbox_targets:" + targets, "sandbox_spacing:1.1", "sandbox_y:" + TargetY.ToString(CultureInfo.InvariantCulture) },
                Players = new[] { new PlayerSetup { AircraftId = aircraft, PrimaryWeaponId = primary ? w.Id : null, SecondaryIds = primary ? new string[0] : new[] { w.Id }, AutoFire = primary } }
            };
            GameSim sim = new GameSim(cfg);
            Player p = sim.Players[0];
            if (primary) p.Secondaries.Clear();
            else
            {
                for (int i = p.Secondaries.Count - 1; i >= 0; i--) if (p.Secondaries[i].Def.Id != w.Id) p.Secondaries.RemoveAt(i);
                if (p.Secondaries.Count == 0) UpgradeSystem.GrantSecondary(sim, p, w);
            }
            if (stage >= 1)
            {
                foreach (UpgradeDef u in Content.Upgrades)
                {
                    if (u.WeaponId != w.Id) continue;
                    if (u.Category == UpgradeCategory.Evolution) { if (stage >= 2) UpgradeSystem.Apply(sim, p, u); continue; }
                    if (u.Category == UpgradeCategory.NewSecondary) continue;
                    int n = stage >= 3 ? u.MaxStacks : 1;
                    for (int i = 0; i < n; i++) UpgradeSystem.Apply(sim, p, u);
                }
            }
            if (Only != null) for (int i = 0; i < OnlyStacks; i++) UpgradeSystem.Apply(sim, p, Only);
            InputFrame[] inputs = new InputFrame[2];
            inputs[0].fire = primary;
            int warm = (int)(3f / Field.Dt), frames = (int)(seconds / Field.Dt);
            float start = 0f;
            for (int f = 0; f < warm + frames; f++)
            {
                if (f == warm) start = p.DamageDealt;
                p.Zen = 0f; p.SpecialCharges = 0; p.SpecialCooldown = 99f;
                sim.Step(inputs);
            }
            return (p.DamageDealt - start) / seconds;
        }

        /// <summary>Runs the upgrade probe for every card (or one) and lists the ones with no observable effect.</summary>
        private static int Probe(string only)
        {
            int bad = 0, n = 0;
            foreach (UpgradeDef u in Content.Upgrades)
            {
                if (only != null && u.Id != only) continue;
                n++;
                bool ok = UpgradeProbe.HasEffect(u, out string detail);
                if (!ok) bad++;
                if (!ok || only != null) Console.WriteLine((ok ? "ok   " : "FAIL ") + detail);
            }
            Console.WriteLine($"{n - bad}/{n} cards change the simulation.");
            return bad == 0 ? 0 : 1;
        }

        private static int Stress(Dictionary<string, string> opt)
        {
            int bullets = int.Parse(Opt(opt, "bullets", "3000"));
            int enemies = int.Parse(Opt(opt, "enemies", "120"));
            float seconds = float.Parse(Opt(opt, "seconds", "20"), CultureInfo.InvariantCulture);
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.StressTest, Difficulty = Difficulty.Hard, Seed = 99UL, EmitEvents = true, BulletCapacity = Math.Max(4096, bullets + 512),
                Modifiers = new[] { "stress_bullets:" + bullets, "stress_enemies:" + enemies },
                Players = new[] { new PlayerSetup { AircraftId = "thunder_cappy" }, new PlayerSetup { AircraftId = "solar_emperor" } }
            };
            GameSim sim = new GameSim(cfg);
            AutoPilot a = new AutoPilot(1, 1f), b = new AutoPilot(2, 1f);
            InputFrame[] inputs = new InputFrame[2];
            int frames = (int)(seconds / Field.Dt);
            long[] ticks = new long[frames];
            long alloc0 = GC.GetAllocatedBytesForCurrentThread();
            int gen0 = GC.CollectionCount(0);
            int peakBullets = 0, peakEnemies = 0, peakShots = 0;
            Stopwatch sw = new Stopwatch();
            for (int f = 0; f < frames; f++)
            {
                if (sim.Phase == SimPhase.UpgradeChoice)
                {
                    for (int i = 0; i < 2; i++) sim.ChooseUpgrade(i, 0);
                }
                inputs[0] = a.Think(sim, 0); inputs[1] = b.Think(sim, 1);
                sw.Restart();
                sim.Step(inputs);
                sw.Stop();
                ticks[f] = sw.ElapsedTicks;
                sim.Events.Clear();
                if (sim.Bullets.Count > peakBullets) peakBullets = sim.Bullets.Count;
                if (sim.Enemies.Count > peakEnemies) peakEnemies = sim.Enemies.Count;
                if (sim.Shots.Count > peakShots) peakShots = sim.Shots.Count;
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - alloc0;
            Array.Sort(ticks);
            double toMs = 1000.0 / Stopwatch.Frequency;
            double sum = 0; foreach (long t in ticks) sum += t;
            Console.WriteLine($"frames={frames} peak_bullets={peakBullets} peak_enemies={peakEnemies} peak_shots={peakShots}");
            Console.WriteLine($"sim_step_ms avg={(sum / frames * toMs):0.000} p50={(ticks[frames / 2] * toMs):0.000} p99={(ticks[(int)(frames * 0.99)] * toMs):0.000} max={(ticks[frames - 1] * toMs):0.000}");
            Console.WriteLine($"allocated_bytes_total={alloc} per_frame={(alloc / (double)frames):0.0} gen0_collections={GC.CollectionCount(0) - gen0}");
            Console.WriteLine("note: simulation only (no rendering); measured on this machine's CPU, not a target device.");
            return 0;
        }
    }
}
