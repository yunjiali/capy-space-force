using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed class SimConfig
    {
        public GameMode Mode = GameMode.Campaign;
        public string WorldId = "orange_island";
        public Difficulty Difficulty = Difficulty.Medium;
        public ulong Seed = 1UL;
        public PlayerSetup[] Players = { new PlayerSetup() };
        public string[] BossIds = Array.Empty<string>();        // Boss Rush / practice sequence
        public string[] Modifiers = Array.Empty<string>();      // challenge modifier ids
        public bool EmitEvents = true;
        public int StartLevelUps;                               // free upgrade picks at the start (Boss Rush)
        public int StartSegment;                                // survival / gauntlet continuation
        /// <summary>Profile unlock ids that gate some upgrade cards; null = everything unlocked (tests, practice).</summary>
        public HashSet<string> Unlocks;
        public int BulletCapacity = 4096;
        public int ShotCapacity = 2048;
    }

    public sealed class MissionStats
    {
        public float Time;
        public int EnemiesSpawned, EnemiesKilled;
        public int AnimalsTotal, AnimalsRescued;
        public int DamageTaken;
        public int Grazes;
        public int ZenUses, SpecialUses;
        public int MaxCombo;
        public long Score;
        public int Coins;
        public int BossesDefeated;
        public int BulletsPurified;
        public int TargetsDestroyed;
        public int SegmentsCleared;
        public bool FragmentCollected;
        public bool[] ObjectivesDone = Array.Empty<bool>();
        public float BossTime;              // seconds spent in boss fights
        public int BossDamageTaken;         // hits taken during boss fights
        public readonly List<string> SynergiesDiscovered = new List<string>();
        public readonly List<string> BossesDefeatedIds = new List<string>();
        public readonly List<float> BossesDefeatedTimes = new List<float>();   // fight length of each entry above, in seconds
        public readonly List<string> BossesNoDamageIds = new List<string>();
        public bool Evolved;
    }

    /// <summary>A short-lived lightning / ray segment for the presentation layer.</summary>
    public struct Arc
    {
        public float x0, y0, x1, y1, life, maxLife;
        public byte style;   // 0 lightning, 1 prism ray, 2 sun ray, 3 fracture, 4 crystal ray, 5 drone link, 6 golden lightning
        public int seed;
    }

    /// <summary>
    /// The complete deterministic simulation of one run. No engine types, no wall-clock time, no
    /// global state: identical configuration + inputs always produce an identical result.
    /// </summary>
    public sealed partial class GameSim
    {
        public readonly SimConfig Config;
        public readonly DifficultyDef Diff;
        public readonly WorldDef World;
        public readonly RunRules Rules;
        public readonly Rng Rng;
        public readonly Rng UpgradeRng;
        public readonly Rng DropRng;

        public float Time;
        public int Frame;
        public SimPhase Phase = SimPhase.Playing;
        public float EndTimer;

        public readonly Player[] Players;
        public readonly EnemyBulletField Bullets;
        public readonly PlayerShotField Shots;
        public readonly List<Enemy> Enemies = new List<Enemy>(128);
        public readonly List<Boss> Bosses = new List<Boss>(2);
        public readonly PickupField Pickups = new PickupField(1536);
        public readonly ZoneSystem Zones = new ZoneSystem();
        public readonly LaserField Lasers = new LaserField();
        public readonly EmissionSystem Emissions = new EmissionSystem();
        public readonly SpatialGrid Grid = new SpatialGrid();
        public readonly EventBuffer Events = new EventBuffer();
        public readonly MissionStats Stats = new MissionStats();
        public readonly List<Arc> Arcs = new List<Arc>(128);
        public Director Director;

        public int Combo;
        public float ComboTimer;
        public float TimeScale = 1f;         // presentation hint for optional slow motion
        public float SlowMoTime;
        public bool BossActive => Bosses.Count > 0;
        public float EnemyFreezeTime;        // Absolute Zero
        public float CoopHealthMul = 1f;

        private readonly Stack<Enemy> _enemyPool = new Stack<Enemy>(128);
        private int _nextEnemyId = 1;
        private readonly List<Enemy> _query = new List<Enemy>(64);
        private int _queryStamp;
        /// <summary>Short-lived scratch list for systems that need the enemies hit by one call (never held across calls).</summary>
        public readonly List<Enemy> ScratchEnemies = new List<Enemy>(64);

        public GameSim(SimConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Diff = Content.Difficulty(config.Difficulty);
            World = Content.World(config.WorldId) ?? Content.Worlds[0];
            Rules = RunRules.From(config.Modifiers);
            Rng = new Rng(config.Seed, 11UL);
            UpgradeRng = new Rng(config.Seed ^ 0xA5A5A5A5UL, 23UL);
            DropRng = new Rng(config.Seed ^ 0x5EEDUL, 37UL);
            Bullets = new EnemyBulletField(config.BulletCapacity);
            Shots = new PlayerShotField(config.ShotCapacity);
            Events.Enabled = config.EmitEvents;

            int n = MathX.Clamp(config.Players.Length, 1, 2);
            Players = new Player[n];
            CoopHealthMul = n > 1 ? 1.6f : 1f;
            for (int i = 0; i < n; i++) Players[i] = CreatePlayer(i, config.Players[i]);

            Stats.ObjectivesDone = new bool[World.Objectives.Length];
            Director = Director.Create(this);
            for (int i = 0; i < n; i++) Players[i].PendingLevelUps += config.StartLevelUps;
        }

        public bool IsCoop => Players.Length > 1;
        public bool Finished => Phase == SimPhase.Victory || Phase == SimPhase.Defeat;

        public bool HasModifier(string id)
        {
            string[] m = Config.Modifiers;
            for (int i = 0; i < m.Length; i++) if (m[i] == id) return true;
            return false;
        }

        // =========================================================================================
        //  Main step
        // =========================================================================================

        private static readonly InputFrame[] NoInput = { default(InputFrame), default(InputFrame) };

        /// <summary>Advances the simulation by one fixed step (<see cref="Field.Dt"/>).</summary>
        public void Step(InputFrame[] inputs)
        {
            if (inputs == null) inputs = NoInput;
            if (Finished) { EndTimer += Field.Dt; return; }
            if (Phase == SimPhase.UpgradeChoice) return;        // paused until every pending card is chosen
            if (OpenPendingChoices()) return;

            float dt = Field.Dt;
            Frame++;
            Time += dt;
            Stats.Time = Time;
            if (SlowMoTime > 0f) { SlowMoTime -= dt; TimeScale = 0.45f; } else TimeScale = 1f;
            if (EnemyFreezeTime > 0f) EnemyFreezeTime -= dt;

            Director.Step(this, dt);

            for (int i = 0; i < Players.Length; i++)
            {
                Players[i].Beams.Clear();
                Players[i].Orbiters.Clear();
                StepPlayerMovement(Players[i], i < inputs.Length ? inputs[i] : default(InputFrame), dt);
            }

            Grid.Rebuild(Enemies);
            StepEnemies(dt);
            for (int i = Bosses.Count - 1; i >= 0; i--) Bosses[i].Step(this, dt);
            Emissions.Step(this, dt);
            Grid.Rebuild(Enemies);

            for (int i = 0; i < Players.Length; i++)
            {
                StepPlayerCombat(Players[i], i < inputs.Length ? inputs[i] : default(InputFrame), dt);
            }
            StepCoop(dt);

            StepShots(dt);
            Zones.Step(this, dt);
            Bullets.Step(this, dt);
            Lasers.Step(this, dt);
            CollidePlayers(dt);
            Pickups.Step(this, dt);
            StepArcs(dt);
            ReapEnemies();
            StepCombo(dt);
            CheckObjectives();
            CheckEnd();
        }

        private void StepArcs(float dt)
        {
            for (int i = Arcs.Count - 1; i >= 0; i--)
            {
                Arc a = Arcs[i];
                a.life -= dt;
                if (a.life <= 0f) { Arcs[i] = Arcs[Arcs.Count - 1]; Arcs.RemoveAt(Arcs.Count - 1); }
                else Arcs[i] = a;
            }
        }

        public void AddArc(float x0, float y0, float x1, float y1, byte style, float life = 0.14f)
        {
            if (Arcs.Count >= 160) return;
            Arc a;
            a.x0 = x0; a.y0 = y0; a.x1 = x1; a.y1 = y1; a.life = a.maxLife = life; a.style = style; a.seed = Frame * 31 + Arcs.Count;
            Arcs.Add(a);
        }

        private void StepCombo(float dt)
        {
            if (Combo <= 0) return;
            ComboTimer -= dt;
            if (ComboTimer <= 0f) Combo = 0;
        }

        public float ComboMultiplier => 1f + MathX.Min(Combo, 100) / 25f;

        private void CheckEnd()
        {
            if (Finished) return;
            bool anyUp = false;
            for (int i = 0; i < Players.Length; i++) if (!Players[i].Down) anyUp = true;
            if (!anyUp)
            {
                EndTimer += Field.Dt;
                if (EndTimer > 1.2f)
                {
                    Phase = SimPhase.Defeat;
                    EndTimer = 0f;
                    FinaliseStats();
                    Events.Add(SimEventType.MissionFailed);
                }
                return;
            }
            if (Director.Complete)
            {
                Phase = SimPhase.Victory;
                EndTimer = 0f;
                FinaliseStats();
                Events.Add(SimEventType.MissionComplete);
            }
        }

        private void FinaliseStats()
        {
            long score = 0; int coins = 0; int grazes = 0, zen = 0, special = 0, rescued = 0;
            for (int i = 0; i < Players.Length; i++)
            {
                Player p = Players[i];
                score += p.Score; coins += p.CoinsCollected; grazes += p.Grazes; zen += p.ZenUses; special += p.SpecialUses; rescued += p.AnimalsRescued;
                if (p.Evolved) Stats.Evolved = true;
            }
            Stats.Score = score; Stats.Coins = coins; Stats.Grazes = grazes; Stats.ZenUses = zen; Stats.SpecialUses = special; Stats.AnimalsRescued = rescued;
            CheckObjectives();
        }

        /// <summary>Ends a survival / gauntlet run at a segment boundary with a victory (the player chose to bank the rewards).</summary>
        public void BankRun()
        {
            if (Finished) return;
            Phase = SimPhase.Victory;
            FinaliseStats();
            Events.Add(SimEventType.MissionComplete);
        }

        // =========================================================================================
        //  Queries
        // =========================================================================================

        public Player NearestPlayer(float x, float y)
        {
            Player best = null; float bestD = float.MaxValue;
            for (int i = 0; i < Players.Length; i++)
            {
                Player p = Players[i];
                if (p.Down) continue;
                float d = MathX.Sqr(p.X - x) + MathX.Sqr(p.Y - y);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best ?? Players[0];
        }

        public Vec2 NearestPlayerPosition(float x, float y)
        {
            Player p = NearestPlayer(x, y);
            return new Vec2(p.X, p.Y);
        }

        /// <summary>Nearest targetable enemy to a point, optionally restricted to a maximum range and to enemies above a y value.</summary>
        public Enemy NearestEnemy(float x, float y, float maxRange = 99f, Enemy exclude = null, bool onScreenOnly = true)
        {
            Enemy best = null; float bestD = maxRange * maxRange;
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (!e.Targetable || e == exclude) continue;
                if (onScreenOnly && !e.OnScreen) continue;
                float d = MathX.Sqr(e.X - x) + MathX.Sqr(e.Y - y) - e.Radius * e.Radius;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        public Enemy FindEnemy(int id)
        {
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Id == id && Enemies[i].Alive) return Enemies[i];
            return null;
        }

        /// <summary>Fills <paramref name="results"/> with targetable enemies overlapping a circle.</summary>
        public void QueryEnemies(float x, float y, float radius, List<Enemy> results)
        {
            results.Clear();
            Grid.Query(x, y, radius, results, ++_queryStamp);
            for (int i = results.Count - 1; i >= 0; i--)
            {
                Enemy e = results[i];
                float r = radius + e.Radius;
                if (!e.Targetable || MathX.Sqr(e.X - x) + MathX.Sqr(e.Y - y) > r * r)
                {
                    results[i] = results[results.Count - 1];
                    results.RemoveAt(results.Count - 1);
                }
            }
        }

        public int CountTargetableEnemies()
        {
            int n = 0;
            for (int i = 0; i < Enemies.Count; i++) if (Enemies[i].Targetable && Enemies[i].CountsForKills) n++;
            return n;
        }

        /// <summary>A stable hash of the gameplay state, used by determinism tests.</summary>
        public ulong StateHash()
        {
            unchecked
            {
                ulong h = 1469598103934665603UL;
                void Mix(float f) { h ^= (ulong)BitConverter.SingleToInt32Bits(f); h *= 1099511628211UL; }
                void MixI(int v) { h ^= (ulong)v; h *= 1099511628211UL; }
                MixI(Frame); MixI(Enemies.Count); MixI(Bullets.Count); MixI(Shots.Count); MixI(Pickups.Count);
                for (int i = 0; i < Players.Length; i++) { Player p = Players[i]; Mix(p.X); Mix(p.Y); MixI(p.Hp); MixI(p.Shields); Mix(p.Zen); MixI(p.Level); h ^= (ulong)p.Score; h *= 1099511628211UL; }
                for (int i = 0; i < Enemies.Count; i++) { Mix(Enemies[i].X); Mix(Enemies[i].Y); Mix(Enemies[i].Hp); }
                for (int i = 0; i < Bullets.Count; i += 7) { Mix(Bullets.Items[i].x); Mix(Bullets.Items[i].y); }
                return h;
            }
        }
    }
}
