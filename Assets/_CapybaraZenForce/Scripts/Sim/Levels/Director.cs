using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// The encounter director: schedules waves, formations, environmental events, power-ups, elites,
    /// bosses and story beats. One subclass per game mode; all of them are deterministic for a seed.
    /// </summary>
    public abstract class Director
    {
        /// <summary>Extra enemy health scaling (Survival escalation).</summary>
        public float HealthScale = 1f;
        /// <summary>Enemy emitter interval scaling (&lt;1 = faster fire; Survival escalation).</summary>
        public float FireIntervalScale = 1f;
        public bool Complete;
        /// <summary>0..1 progress through the mission / current segment (HUD).</summary>
        public float Progress;
        /// <summary>Seconds of boss warning remaining (HUD shows the WARNING banner while &gt; 0).</summary>
        public float BossWarningTime;
        public BossDef IncomingBoss;
        /// <summary>Current segment (Survival) or boss number (Boss Rush), zero based.</summary>
        public int Segment;
        /// <summary>True during the calm window between segments when a run may be banked.</summary>
        public bool SegmentBreak;
        public float SegmentBreakTime;
        /// <summary>The world whose enemies and hazards are currently being used (changes in Survival).</summary>
        public WorldDef Theme;

        protected struct PendingSpawn
        {
            public float time;
            public EnemyDef def;
            public float x, y, p0;
            public bool elite, hasP0;
        }

        protected readonly List<PendingSpawn> Queue = new List<PendingSpawn>(64);
        protected float Clock;

        public abstract void Step(GameSim sim, float dt);
        public virtual void OnBossDefeated(GameSim sim, Boss boss) { }

        public static Director Create(GameSim sim)
        {
            Director d;
            switch (sim.Config.Mode)
            {
                case GameMode.Survival: d = new SurvivalDirector(); break;
                case GameMode.BossRush: d = new BossRushDirector(); break;
                case GameMode.Practice: d = sim.Config.BossIds != null && sim.Config.BossIds.Length > 0 ? (Director)new BossRushDirector() : new PracticeDirector(); break;
                case GameMode.StressTest: d = new StressDirector(); break;
                case GameMode.Sandbox: d = new SandboxDirector(); break;
                default: d = new CampaignDirector(); break;
            }
            d.Theme = sim.World;
            d.Init(sim);
            return d;
        }

        protected virtual void Init(GameSim sim) { }

        // -----------------------------------------------------------------------------------------
        //  Shared helpers
        // -----------------------------------------------------------------------------------------

        protected void StepQueue(GameSim sim, float dt)
        {
            for (int i = Queue.Count - 1; i >= 0; i--)
            {
                PendingSpawn s = Queue[i];
                s.time -= dt;
                if (s.time > 0f) { Queue[i] = s; continue; }
                Queue.RemoveAt(i);
                Enemy e = sim.SpawnEnemy(s.def, s.x, s.y, s.elite);
                if (e == null) continue;
                if (s.hasP0)
                {
                    e.P0 = s.p0;
                    if (s.def.Move == MoveKind.Swoop) e.P2 = MathX.DownAngle - e.P0 * 0.75f;
                }
            }
        }

        protected void Enqueue(EnemyDef def, float x, float y, float delay, bool elite = false, bool hasP0 = false, float p0 = 0f)
        {
            PendingSpawn s;
            s.time = delay; s.def = def; s.x = x; s.y = y; s.elite = elite; s.hasP0 = hasP0; s.p0 = p0;
            Queue.Add(s);
        }

        public static int ScaleCount(GameSim sim, int count)
        {
            if (count < 3) return count;
            float k;
            switch (sim.Diff.ComplexityTier)
            {
                case 0: k = 0.8f; break;
                case 1: k = 1f; break;
                case 2: k = 1.12f; break;
                default: k = 1.25f; break;
            }
            return Math.Max(2, MathX.RoundToInt(count * k));
        }

        /// <summary>Queues a formation of one enemy type. All geometry lives here so content stays declarative.</summary>
        protected void SpawnFormation(GameSim sim, EnemyDef def, Formation formation, int count, float cx, float y, float spacing, float interval, float param, bool elite = false)
        {
            if (def == null || count <= 0) return;
            int n = ScaleCount(sim, count);
            float lim = Field.HalfW - MathX.Max(0.45f, def.Radius + 0.1f);
            sim.Events.Add(SimEventType.WaveSpawn, cx, y, n, 0f, def.Index, (int)formation);

            if (def.Move == MoveKind.Swoop)
            {
                // Swoopers always enter from a flank and arc across; param chooses the side (0 = alternate).
                for (int i = 0; i < n; i++)
                {
                    float side = param != 0f ? MathF.Sign(param) : (i % 2 == 0 ? 1f : -1f);
                    if (formation == Formation.Pincer) side = i % 2 == 0 ? 1f : -1f;
                    Enqueue(def, side * (Field.HalfW + 0.9f), Field.HalfH - 1.5f - (i % 3) * 0.5f, (formation == Formation.Pincer ? i / 2 : i) * interval, elite, true, side);
                }
                return;
            }
            if (def.Move == MoveKind.Drift)
            {
                for (int i = 0; i < n; i++)
                {
                    float side = param != 0f ? MathF.Sign(param) : (i % 2 == 0 ? 1f : -1f);
                    Enqueue(def, cx + (i - (n - 1) * 0.5f) * spacing, y + (i % 2) * 0.8f, i * interval, elite, true, -side * MathX.Abs(def.P0));
                }
                return;
            }

            switch (formation)
            {
                case Formation.Single:
                    Enqueue(def, MathX.Clamp(cx, -lim, lim), y, 0f, elite);
                    break;
                case Formation.Line:
                    for (int i = 0; i < n; i++) Enqueue(def, MathX.Clamp(cx + (i - (n - 1) * 0.5f) * spacing, -lim, lim), y, 0f, elite);
                    break;
                case Formation.Column:
                case Formation.Stream:
                    for (int i = 0; i < n; i++)
                    {
                        float wob = formation == Formation.Stream ? MathF.Sin(i * 1.3f) * 0.35f : 0f;
                        Enqueue(def, MathX.Clamp(cx + wob, -lim, lim), y, i * interval, elite);
                    }
                    break;
                case Formation.V:
                case Formation.InvertedV:
                    for (int i = 0; i < n; i++)
                    {
                        float dx = (i - (n - 1) * 0.5f) * spacing;
                        float dy = MathX.Abs(dx) * 0.55f;
                        if (formation == Formation.InvertedV) dy = (n - 1) * 0.5f * spacing * 0.55f - dy;
                        Enqueue(def, MathX.Clamp(cx + dx, -lim, lim), y + dy, 0f, elite);
                    }
                    break;
                case Formation.Arc:
                    for (int i = 0; i < n; i++)
                    {
                        float a = n > 1 ? MathX.Lerp(-1.1f, 1.1f, (float)i / (n - 1)) : 0f;
                        float r = param > 0f ? param : spacing * n * 0.45f;
                        Enqueue(def, MathX.Clamp(cx + MathF.Sin(a) * r, -lim, lim), y + (1f - MathF.Cos(a)) * r * 0.8f, i * interval * 0.4f, elite);
                    }
                    break;
                case Formation.Pincer:
                    for (int i = 0; i < n; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        float off = param > 0f ? param : lim - 0.4f;
                        Enqueue(def, MathX.Clamp(cx + side * off, -lim, lim), y + (i / 2) * 0.2f, (i / 2) * interval, elite);
                    }
                    break;
                case Formation.Grid:
                {
                    int cols = Math.Max(2, (int)MathF.Ceiling(MathF.Sqrt(n)));
                    for (int i = 0; i < n; i++)
                    {
                        int c = i % cols, r = i / cols;
                        Enqueue(def, MathX.Clamp(cx + (c - (cols - 1) * 0.5f) * spacing, -lim, lim), y + r * spacing * 0.85f, r * interval, elite);
                    }
                    break;
                }
                case Formation.Circle:
                {
                    float r = param > 0f ? param : 1.4f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = MathX.Tau * i / n;
                        Enqueue(def, MathX.Clamp(cx + MathF.Cos(a) * r, -lim, lim), y + r + MathF.Sin(a) * r, 0f, elite);
                    }
                    break;
                }
                case Formation.Staggered:
                    for (int i = 0; i < n; i++)
                        Enqueue(def, MathX.Clamp(cx + (i - (n - 1) * 0.5f) * spacing, -lim, lim), y + (i % 2) * spacing * 0.8f, (i % 2) * interval, elite);
                    break;
                default: // Random
                    for (int i = 0; i < n; i++)
                        Enqueue(def, sim.Rng.Range(-lim, lim), y + sim.Rng.Range(0f, 1.2f), i * interval, elite);
                    break;
            }
        }

        /// <summary>Sends the remaining rank-and-file enemies away so a boss always starts on a clean field.</summary>
        protected static void DismissEnemies(GameSim sim)
        {
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Alive || e.IsBossPart) continue;
                if ((e.Def.Flags & EnemyFlags.Friendly) != 0)
                {
                    // Never strand a rescue: pods left on screen open on their own.
                    sim.KillEnemy(e, null);
                    continue;
                }
                if (e.CountsForKills) sim.Stats.EnemiesSpawned--;
                e.Alive = false; e.KilledByPlayer = false;
                sim.Events.Add(SimEventType.Explosion, e.X, e.Y, e.Radius, 0f, 7);
            }
            sim.Emissions.Clear();
        }

        protected static int RankAndFileCount(GameSim sim)
        {
            int n = 0;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (e.Alive && !e.IsBossPart && e.CountsForKills) n++;
            }
            return n;
        }

        // ---- shared boss sequencing ------------------------------------------------------------

        protected enum BossFlow { None, Warning, Fighting }
        protected BossFlow Flow;
        protected float FlowTime;
        protected bool BossJustDefeated;
        protected Boss LastBoss;

        protected void BeginBoss(GameSim sim, BossDef def)
        {
            if (def == null) return;
            Flow = BossFlow.Warning; FlowTime = 0f;
            IncomingBoss = def;
            BossWarningTime = 2.8f;
            Queue.Clear();
            sim.Events.Add(SimEventType.BossWarning, 0f, 0f, BossWarningTime, 0f, def.Index, def.IsFinal ? 1 : 0);
        }

        /// <summary>Advances the warning → fight sequence. Returns true while a boss sequence blocks the timeline.</summary>
        protected bool StepBossFlow(GameSim sim, float dt)
        {
            if (Flow == BossFlow.None) return false;
            FlowTime += dt;
            if (Flow == BossFlow.Warning)
            {
                BossWarningTime = MathX.Max(0f, BossWarningTime - dt);
                bool clear = RankAndFileCount(sim) == 0;
                if (FlowTime >= 2.8f && (clear || FlowTime >= 6f))
                {
                    DismissEnemies(sim);
                    sim.Bullets.Clear();
                    sim.Lasers.Clear();
                    sim.Zones.ClearHostile();
                    BossWarningTime = 0f;
                    Boss b = Boss.Spawn(sim, IncomingBoss);
                    if (b == null) { Flow = BossFlow.None; return false; }
                    Flow = BossFlow.Fighting; FlowTime = 0f;
                }
                return true;
            }
            // Fighting: OnBossDefeated ends the flow.
            return true;
        }

        public override string ToString() => GetType().Name;
    }

    // =============================================================================================
    //  Campaign: executes a world's authored timeline
    // =============================================================================================

    public sealed class CampaignDirector : Director
    {
        private List<TimelineEvent> _timeline;
        private int _next;
        private float _waitClear;          // > 0: timeline paused until the field is clear or this much time passes
        private float _reverseIn = -1f;
        private bool _outro;
        private float _outroTime;
        private float _length = 1f;

        protected override void Init(GameSim sim)
        {
            _timeline = new List<TimelineEvent>(sim.World.Timeline);
            _timeline.Sort((a, b) => a.Time.CompareTo(b.Time));
            _length = _timeline.Count > 0 ? MathX.Max(1f, _timeline[_timeline.Count - 1].Time) : 1f;
        }

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);

            if (_reverseIn >= 0f)
            {
                _reverseIn -= dt;
                if (_reverseIn < 0f)
                {
                    int n = sim.Bullets.ReverseAll();
                    sim.Events.Add(SimEventType.BulletReverse, 0f, 0f, n);
                }
            }

            if (_outro)
            {
                _outroTime += dt;
                Progress = 1f;
                if (_outroTime > 4f)
                {
                    sim.Stats.FragmentCollected = true;     // the fragment is a story item: never missable
                    Complete = true;
                }
                return;
            }

            if (StepBossFlow(sim, dt)) return;

            if (_waitClear > 0f)
            {
                _waitClear -= dt;
                if (RankAndFileCount(sim) > 0 || Queue.Count > 0) { if (_waitClear > 0f) return; }
                _waitClear = 0f;
            }

            Clock += dt;
            Progress = MathX.Clamp01(Clock / _length);
            while (_next < _timeline.Count && _timeline[_next].Time <= Clock)
            {
                TimelineEvent ev = _timeline[_next++];
                if (!EmissionSystem.TierAllows(sim, ev.MinTier, ev.MaxTier)) continue;
                Execute(sim, ev);
                if (Flow != BossFlow.None || _waitClear > 0f) break;
            }

            if (_next >= _timeline.Count && Flow == BossFlow.None && !_outro && sim.Bosses.Count == 0 && RankAndFileCount(sim) == 0 && Queue.Count == 0)
            {
                // A timeline without a final boss (should not happen in shipped worlds) still ends cleanly.
                _outro = true; _outroTime = 2f;
            }
        }

        private void Execute(GameSim sim, TimelineEvent ev)
        {
            switch (ev.Kind)
            {
                case TimelineKind.Wave:
                    SpawnFormation(sim, Content.Enemy(ev.EnemyId), ev.Formation, ev.Count, ev.X, ev.Y, ev.Spacing, ev.Interval, ev.Param);
                    break;
                case TimelineKind.Elite:
                    SpawnFormation(sim, Content.Enemy(ev.EnemyId), Formation.Single, 1, ev.X, ev.Y, ev.Spacing, ev.Interval, ev.Param, true);
                    break;
                case TimelineKind.Zone:
                    sim.Zones.Spawn(sim, ev.Zone);
                    break;
                case TimelineKind.Pickup:
                    sim.Pickups.Spawn(ev.Pickup, ev.X, ev.Y, Math.Max(1, ev.Count), 0f, -1.2f);
                    break;
                case TimelineKind.Rescue:
                    Enqueue(Content.Enemy(ev.EnemyId ?? "rescue_pod"), MathX.Clamp(ev.X, -Field.HalfW + 0.8f, Field.HalfW - 0.8f), ev.Y, 0f);
                    break;
                case TimelineKind.Story:
                    sim.Events.Add(SimEventType.Story, 0f, 0f, 0f, 0f, ev.StoryIndex);
                    break;
                case TimelineKind.MidBoss:
                    BeginBoss(sim, Content.Boss(sim.World.MidBossId));
                    break;
                case TimelineKind.FinalBoss:
                    BeginBoss(sim, Content.Boss(sim.World.FinalBossId));
                    break;
                case TimelineKind.WaitClear:
                    _waitClear = ev.Param > 0f ? ev.Param : 8f;
                    break;
                case TimelineKind.Checkpoint:
                    sim.Events.Add(SimEventType.Checkpoint, 0f, 0f, 0f, 0f, ev.StoryIndex);
                    for (int i = 0; i < sim.Players.Length; i++) sim.AddZen(sim.Players[i], 8f);
                    break;
                case TimelineKind.Reverse:
                    // Clearly indicated: a warning first, then every reversible bullet turns around.
                    _reverseIn = 1.2f * sim.Diff.TelegraphMul;
                    sim.Events.Add(SimEventType.HazardWarning, 0f, 0f, 0f, _reverseIn, -2, 0);
                    break;
            }
        }

        public override void OnBossDefeated(GameSim sim, Boss boss)
        {
            Flow = BossFlow.None;
            IncomingBoss = null;
            if (boss.Def.IsFinal || boss.Def.Id == sim.World.FinalBossId)
            {
                _outro = true; _outroTime = 0f;
                sim.Pickups.Spawn(PickupKind.Fragment, boss.X, boss.Y, 1, 0f, 0.6f, true);
            }
        }
    }

    // =============================================================================================
    //  Survival: endless, randomised, escalating segments that each end in a boss
    // =============================================================================================

    public sealed class SurvivalDirector : Director
    {
        public const float SegmentWaveTime = 210f;      // + boss ≈ 5–6 minutes per segment
        public const float BreakTime = 8f;

        private Rng _rng;
        private float _segmentClock, _nextWave, _nextEvent, _nextElite;
        private float _budgetRate = 1f;
        private readonly List<int> _worldOrder = new List<int>();
        private readonly List<string> _bossOrder = new List<string>();
        private int _bossCursor;

        protected override void Init(GameSim sim)
        {
            _rng = new Rng(sim.Config.Seed ^ 0xC0FFEEUL, 91UL);
            for (int i = 0; i < Content.Worlds.Count; i++) _worldOrder.Add(i);
            // Early segments draw from the first worlds so new players meet simple enemies first.
            ShuffleRange(_worldOrder, 0, Math.Min(4, _worldOrder.Count));
            ShuffleRange(_worldOrder, Math.Min(4, _worldOrder.Count), _worldOrder.Count);
            List<string> mids = new List<string>(), finals = new List<string>();
            for (int i = 0; i < Content.Bosses.Count; i++) (Content.Bosses[i].IsFinal ? finals : mids).Add(Content.Bosses[i].Id);
            Shuffle(mids); Shuffle(finals);
            _bossOrder.AddRange(mids); _bossOrder.AddRange(finals);
            Segment = Math.Max(0, sim.Config.StartSegment);
            StartSegment(sim);
        }

        private void Shuffle(List<string> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = _rng.NextInt(i + 1); string t = list[i]; list[i] = list[j]; list[j] = t; }
        }

        private void ShuffleRange(List<int> list, int from, int to)
        {
            for (int i = to - 1; i > from; i--) { int j = from + _rng.NextInt(i - from + 1); int t = list[i]; list[i] = list[j]; list[j] = t; }
        }

        private void StartSegment(GameSim sim)
        {
            _segmentClock = 0f; _nextWave = 2f; _nextEvent = 14f; _nextElite = 45f;
            HealthScale = 1f + 0.22f * Segment;
            FireIntervalScale = MathX.Max(0.6f, 1f - 0.05f * Segment);
            _budgetRate = 1f + 0.18f * Segment;
            Theme = Content.Worlds[_worldOrder[Segment % _worldOrder.Count]];
            SegmentBreak = false;
            sim.Events.Add(SimEventType.Checkpoint, 0f, 0f, 0f, 0f, Segment, Theme.Index);
        }

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);

            if (SegmentBreak)
            {
                SegmentBreakTime -= dt;
                Progress = 1f;
                if (SegmentBreakTime <= 0f) { Segment++; StartSegment(sim); }
                return;
            }

            if (StepBossFlow(sim, dt)) return;

            _segmentClock += dt;
            Progress = MathX.Clamp01(_segmentClock / SegmentWaveTime);
            float intensity = 0.55f + 0.45f * Progress;      // each segment ramps up towards its boss

            if (_segmentClock >= SegmentWaveTime)
            {
                BeginBoss(sim, Content.Boss(_bossOrder[_bossCursor % _bossOrder.Count]));
                _bossCursor++;
                return;
            }

            _nextWave -= dt;
            if (_nextWave <= 0f && sim.Enemies.Count < 46)
            {
                SpawnRandomWave(sim, intensity);
                _nextWave = _rng.Range(2.6f, 4.4f) / (0.75f + 0.25f * _budgetRate) / MathX.Lerp(0.8f, 1.15f, intensity);
            }

            _nextEvent -= dt;
            if (_nextEvent <= 0f)
            {
                _nextEvent = _rng.Range(13f, 22f);
                RandomEvent(sim);
            }

            _nextElite -= dt;
            if (_nextElite <= 0f)
            {
                _nextElite = _rng.Range(40f, 60f) / sim.Rules.EliteChanceMul;
                EnemyDef def = PickEnemy(sim, true);
                if (def != null) SpawnFormation(sim, def, Formation.Single, 1, _rng.Range(-2.5f, 2.5f), Field.HalfH + 1f, 1f, 0f, 0f, true);
            }
        }

        private EnemyDef PickEnemy(GameSim sim, bool sturdy)
        {
            string[] ids = Theme.EnemyIds;
            if (ids.Length == 0) return null;
            for (int tries = 0; tries < 8; tries++)
            {
                EnemyDef d = Content.Enemy(ids[_rng.NextInt(ids.Length)]);
                if (d == null) continue;
                if ((d.Flags & (EnemyFlags.Indestructible | EnemyFlags.Friendly | EnemyFlags.Objective)) != 0) continue;
                if (sturdy && d.Health < 20f && tries < 6) continue;
                return d;
            }
            return Content.Enemy(ids[0]);
        }

        private static readonly Formation[] WaveFormations =
        {
            Formation.Line, Formation.V, Formation.InvertedV, Formation.Stream, Formation.Pincer, Formation.Arc,
            Formation.Staggered, Formation.Column, Formation.Random, Formation.Grid, Formation.Circle
        };

        private void SpawnRandomWave(GameSim sim, float intensity)
        {
            EnemyDef def = PickEnemy(sim, false);
            if (def == null) return;
            // Budget: weaker enemies arrive in larger groups.
            float cost = MathX.Max(1f, def.Health / 9f + def.Emitters.Length * 1.5f);
            float budget = (7f + 7f * intensity) * _budgetRate;
            int count = MathX.Clamp(MathX.RoundToInt(budget / cost), 1, 9);
            Formation f = count == 1 ? Formation.Single : WaveFormations[_rng.NextInt(WaveFormations.Length)];
            float cx = f == Formation.Line || f == Formation.V || f == Formation.InvertedV || f == Formation.Grid || f == Formation.Staggered ? _rng.Range(-0.8f, 0.8f) : _rng.Range(-3f, 3f);
            float spacing = MathX.Clamp(def.Radius * 2.6f, 0.9f, 1.6f);
            if (count * spacing > Field.Width - 1f) spacing = (Field.Width - 1f) / count;
            SpawnFormation(sim, def, f, count, cx, Field.HalfH + 1f, spacing, _rng.Range(0.3f, 0.55f), 0f);
        }

        private void RandomEvent(GameSim sim)
        {
            int roll = _rng.NextInt(100);
            if (roll < 38 && Theme.Hazards.Length > 0)
            {
                ZoneSpawn z = Theme.Hazards[_rng.NextInt(Theme.Hazards.Length)];
                if (!z.AtPlayer && z.Width <= 0f) z.X = _rng.Range(-3f, 3f);
                sim.Zones.Spawn(sim, z);
            }
            else if (roll < 58)
            {
                EnemyDef pod = Content.Enemy("rescue_pod");
                if (pod != null) Enqueue(pod, _rng.Range(-3.2f, 3.2f), Field.HalfH + 1f, 0f);
            }
            else if (roll < 74) sim.Pickups.Spawn(PickupKind.ZenOrange, _rng.Range(-3.5f, 3.5f), Field.HalfH + 0.5f, 1, 0f, -1.3f);
            else if (roll < 86) sim.Pickups.Spawn(PickupKind.Magnet, _rng.Range(-3.5f, 3.5f), Field.HalfH + 0.5f, 1, 0f, -1.3f);
            else if (roll < 94) sim.Pickups.Spawn(Theme.BonusPickup, _rng.Range(-3.5f, 3.5f), Field.HalfH + 0.5f, 1, 0f, -1.3f);
            else sim.Pickups.Spawn(PickupKind.Bomb, _rng.Range(-3.5f, 3.5f), Field.HalfH + 0.5f, 1, 0f, -1.3f);
        }

        public override void OnBossDefeated(GameSim sim, Boss boss)
        {
            Flow = BossFlow.None;
            IncomingBoss = null;
            sim.Stats.SegmentsCleared++;
            SegmentBreak = true;
            SegmentBreakTime = BreakTime;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                sim.HealPlayer(p, 1);
                sim.RestoreShield(p, 1);
            }
        }
    }

    // =============================================================================================
    //  Boss Rush (also used for single-boss practice)
    // =============================================================================================

    public sealed class BossRushDirector : Director
    {
        public const int CheckpointEvery = 4;
        private string[] _ids;
        private int _index;
        private float _gap;

        protected override void Init(GameSim sim)
        {
            _ids = sim.Config.BossIds ?? Array.Empty<string>();
            _index = MathX.Clamp(sim.Config.StartSegment * CheckpointEvery, 0, Math.Max(0, _ids.Length - 1));
            Segment = _index;
            _gap = 1.5f;
        }

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);
            if (_ids.Length == 0) { Complete = true; return; }
            Progress = MathX.Clamp01((float)_index / _ids.Length);
            if (StepBossFlow(sim, dt)) return;
            if (_index >= _ids.Length)
            {
                _gap -= dt;
                if (_gap <= 0f) Complete = true;
                return;
            }
            _gap -= dt;
            if (_gap > 0f) return;
            BossDef def = Content.Boss(_ids[_index]);
            if (def == null) { _index++; return; }
            Theme = Content.World(def.WorldId) ?? sim.World;
            BeginBoss(sim, def);
        }

        public override void OnBossDefeated(GameSim sim, Boss boss)
        {
            Flow = BossFlow.None;
            IncomingBoss = null;
            _index++;
            Segment = _index;
            _gap = 3.5f;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                p.PendingLevelUps += 2;                 // builds keep growing between bosses
                sim.RestoreShield(p, 1);
            }
            if (_index % CheckpointEvery == 0 && _index < _ids.Length)
            {
                sim.Stats.SegmentsCleared = _index / CheckpointEvery;
                sim.Events.Add(SimEventType.Checkpoint, 0f, 0f, 0f, 0f, _index / CheckpointEvery);
                for (int i = 0; i < sim.Players.Length; i++) sim.HealPlayer(sim.Players[i], 2);
            }
        }
    }

    // =============================================================================================
    //  Practice range: gentle endless waves, never ends on its own (tutorial + free flight)
    // =============================================================================================

    public sealed class PracticeDirector : Director
    {
        private float _next = 1.5f;
        private int _wave;

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);
            _next -= dt;
            if (_next > 0f || sim.Enemies.Count > 14) return;
            _next = 4.5f;
            string[] ids = sim.World.EnemyIds;
            if (ids.Length == 0) return;
            EnemyDef def = Content.Enemy(ids[_wave % Math.Min(3, ids.Length)]);
            Formation f = (_wave % 3) == 0 ? Formation.Line : ((_wave % 3) == 1 ? Formation.V : Formation.Stream);
            SpawnFormation(sim, def, f, 4, 0f, Field.HalfH + 1f, 1.3f, 0.4f, 0f);
            _wave++;
        }
    }

    // =============================================================================================
    //  Stress test: holds a requested number of enemies and hostile bullets on screen (benchmarks)
    // =============================================================================================

    public sealed class StressDirector : Director
    {
        public int TargetBullets = 2500;
        public int TargetEnemies = 60;
        public bool KeepPlayersAlive = true;
        private float _angle;

        protected override void Init(GameSim sim)
        {
            string[] m = sim.Config.Modifiers ?? Array.Empty<string>();
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i].StartsWith("stress_bullets:", StringComparison.Ordinal)) int.TryParse(m[i].Substring(15), out TargetBullets);
                else if (m[i].StartsWith("stress_enemies:", StringComparison.Ordinal)) int.TryParse(m[i].Substring(15), out TargetEnemies);
                else if (m[i] == "stress_mortal") KeepPlayersAlive = false;
            }
        }

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);
            if (KeepPlayersAlive)
            {
                for (int i = 0; i < sim.Players.Length; i++) { sim.Players[i].Invuln = 1f; sim.Players[i].Zen = MathX.Min(sim.Players[i].Zen, 99f); }
            }

            string[] ids = sim.World.EnemyIds;
            int guard = 0;
            while (ids.Length > 0 && sim.Enemies.Count + Queue.Count < TargetEnemies && guard++ < 4)
            {
                EnemyDef def = Content.Enemy(ids[sim.Rng.NextInt(ids.Length)]);
                if (def == null || (def.Flags & (EnemyFlags.Friendly | EnemyFlags.Indestructible)) != 0) continue;
                Enqueue(def, sim.Rng.Range(-4f, 4f), Field.HalfH + 1f, 0f);
            }

            // Top up hostile bullets with slow rotating rings from the upper field.
            int budget = 48;
            _angle += 0.7f * dt;
            while (sim.Bullets.Count < TargetBullets && budget-- > 0)
            {
                BulletSpawn s = default(BulletSpawn);
                s.x = sim.Rng.Range(-4f, 4f); s.y = sim.Rng.Range(1f, 7.5f);
                s.angle = _angle + sim.Rng.Range(0f, MathX.Tau);
                s.speed = sim.Rng.Range(0.8f, 2.2f);
                s.radius = 0.14f; s.life = 14f;
                s.shape = (BulletShape)(sim.Bullets.TotalSpawned % 12);
                s.palette = (byte)(sim.Bullets.TotalSpawned % 4);
                s.flags = BulletFlags.Bounce; s.bounces = 6;
                sim.Bullets.Spawn(ref s);
            }
        }
    }

    // =============================================================================================
    //  Sandbox: a calm room with training dummies (Beam Lab, hangar weapon preview, DPS measurement)
    // =============================================================================================

    public sealed class SandboxDirector : Director
    {
        public int Targets = 1;
        public float TargetY = 3.5f;
        public float Spacing = 1.6f;
        public bool KeepPlayersAlive = true;
        private readonly List<int> _ids = new List<int>(8);

        protected override void Init(GameSim sim)
        {
            string[] m = sim.Config.Modifiers ?? Array.Empty<string>();
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i].StartsWith("sandbox_targets:", StringComparison.Ordinal)) int.TryParse(m[i].Substring(16), out Targets);
                else if (m[i].StartsWith("sandbox_spacing:", StringComparison.Ordinal)) float.TryParse(m[i].Substring(16), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out Spacing);
                else if (m[i].StartsWith("sandbox_y:", StringComparison.Ordinal)) float.TryParse(m[i].Substring(10), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out TargetY);
                else if (m[i] == "sandbox_mortal") KeepPlayersAlive = false;
            }
            Targets = MathX.Clamp(Targets, 0, 8);
        }

        public override void Step(GameSim sim, float dt)
        {
            StepQueue(sim, dt);
            if (KeepPlayersAlive)
                for (int i = 0; i < sim.Players.Length; i++) sim.Players[i].Invuln = 1f;

            while (_ids.Count < Targets) _ids.Add(0);
            EnemyDef def = Content.Enemy("training_dummy");
            for (int i = 0; i < Targets; i++)
            {
                Enemy e = _ids[i] != 0 ? sim.FindEnemy(_ids[i]) : null;
                if (e == null || !e.Alive)
                {
                    float x = (i - (Targets - 1) * 0.5f) * Spacing;
                    e = sim.SpawnEnemy(def, x, TargetY, false);
                    if (e == null) continue;
                    _ids[i] = e.Id;
                }
                e.Hp = e.MaxHp;     // dummies shrug everything off
            }
        }
    }
}
