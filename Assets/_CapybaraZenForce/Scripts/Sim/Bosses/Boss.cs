using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public enum BossState : byte { Intro = 0, Fight = 1, Transition = 2, Defeat = 3, Done = 4 }

    public enum BossAttackStage : byte { Telegraph = 0, Firing = 1, Rest = 2 }

    /// <summary>
    /// Runtime controller for one boss: a body, optional destructible modules, weak points, health
    /// gated phases and a cycle of telegraphed attacks. All attack content comes from
    /// <see cref="BossDef"/>; this class only sequences it.
    ///
    /// Fairness rules enforced here:
    ///  * the boss cannot be hurt and does not attack during its intro and phase transitions;
    ///  * every attack is preceded by a telegraph scaled by the difficulty's TelegraphMul;
    ///  * every attack is followed by a rest during which the boss is open and takes bonus damage;
    ///  * a phase change purifies every bullet on screen, so no pattern overlaps the next phase.
    /// </summary>
    public sealed class Boss
    {
        public const float IntroTime = 2.6f;
        public const float TransitionTime = 1.7f;
        public const float DefeatTime = 2.4f;

        public BossDef Def;
        public Enemy Body;
        public Enemy[] Modules = Array.Empty<Enemy>();
        public bool[] ModuleAlive = Array.Empty<bool>();

        public BossState State;
        public float StateTime;
        public int Phase;
        public int AttackIndex = -1;
        public BossAttackStage AttackStage = BossAttackStage.Rest;
        public float AttackTime, AttackStageLength;
        public int AttacksStarted;

        /// <summary>Kept up to date even after the body is recycled, so the defeat sequence has a position.</summary>
        public float X, Y;
        public float Scale = 1f;
        public float TotalHealth;
        public float MoveT;
        public bool Shielded;
        /// <summary>True during the rest after an attack: the boss is open and takes bonus damage.</summary>
        public bool Open;
        public bool ChargeWarning;
        public float ChargeX;
        public int DamageTakenAtStart;
        public float FightTime;

        private bool _pendingTransition;
        private int _moveState;
        private float _moveTime;
        private float _vx = 1.6f, _vy = 0.9f;
        private float _spotX, _spotY;
        private float _defeatFx;
        private Player _lastHitBy;

        public BossPhaseDef PhaseDef => Def.Phases[MathX.Clamp(Phase, 0, Def.Phases.Length - 1)];
        public bool IsLastPhase => Phase >= Def.Phases.Length - 1;
        public float HealthFraction => TotalHealth > 0f && Body != null && State != BossState.Defeat && State != BossState.Done ? MathX.Clamp01(Body.Hp / TotalHealth) : 0f;
        public BossAttackDef CurrentAttack => AttackIndex >= 0 && AttackIndex < PhaseDef.Attacks.Length ? PhaseDef.Attacks[AttackIndex] : null;
        public bool AnyArmourAlive
        {
            get
            {
                for (int i = 0; i < Modules.Length; i++) if (ModuleAlive[i] && Def.Modules[i].Armour) return true;
                return false;
            }
        }

        /// <summary>Fraction of total health at which phase <paramref name="phase"/> ends (0 for the last phase).</summary>
        public float PhaseFloorFraction(int phase)
        {
            float total = 0f, spent = 0f;
            for (int i = 0; i < Def.Phases.Length; i++)
            {
                total += Def.Phases[i].HealthFraction;
                if (i <= phase) spent += Def.Phases[i].HealthFraction;
            }
            if (total <= 0f || phase >= Def.Phases.Length - 1) return 0f;
            return 1f - spent / total;
        }

        // -----------------------------------------------------------------------------------------

        public static Boss Spawn(GameSim sim, BossDef def)
        {
            if (def == null || def.BodyDef == null) return null;
            Boss b = new Boss();
            b.Def = def;
            b.X = 0f; b.Y = Field.HalfH + 3f;
            Enemy body = sim.SpawnEnemy(def.BodyDef, b.X, b.Y);
            if (body == null) return null;
            Uncount(sim, body);
            body.Boss = b; body.ModuleIndex = -1; body.Invulnerable = true;
            b.Body = body;
            b.TotalHealth = body.MaxHp;
            b.Scale = def.Phases.Length > 0 ? def.Phases[0].Scale : 1f;
            body.Radius = def.Radius * b.Scale;

            int n = def.Modules.Length;
            b.Modules = new Enemy[n];
            b.ModuleAlive = new bool[n];
            for (int i = 0; i < n; i++)
            {
                BossModuleDef md = def.Modules[i];
                Enemy m = sim.SpawnEnemy(def.ModuleDefs[i], b.X + md.OffsetX, b.Y + md.OffsetY);
                if (m == null) continue;
                Uncount(sim, m);
                m.Boss = b; m.ModuleIndex = i; m.Invulnerable = true;
                b.Modules[i] = m; b.ModuleAlive[i] = true;
            }

            b.State = BossState.Intro;
            b.DamageTakenAtStart = sim.Stats.DamageTaken;
            sim.Bosses.Add(b);
            sim.Events.Add(SimEventType.BossIntro, b.X, b.Y, IntroTime, 0f, def.Index, def.IsFinal ? 1 : 0);
            return b;
        }

        private static void Uncount(GameSim sim, Enemy e)
        {
            if (!e.CountsForKills) return;
            e.CountsForKills = false;
            sim.Stats.EnemiesSpawned--;
        }

        // -----------------------------------------------------------------------------------------
        //  Damage routing
        // -----------------------------------------------------------------------------------------

        /// <summary>Called by the damage pipeline for the body and every module. Returns the damage the part itself takes.</summary>
        /// <summary>Damage a weak point handed to the body during the last <see cref="FilterDamage"/> call (read and cleared by the caller).</summary>
        public float PassedThrough;
        private int _areaHitId;
        private float _areaHitBest;

        /// <summary>The bonus for striking a weak point instead of the hull.</summary>
        public const float WeakPointBonus = 1.5f;

        public float FilterDamage(GameSim sim, Enemy part, float amount, Player src = null)
        {
            PassedThrough = 0f;
            if (State != BossState.Fight) return 0f;
            if (Shielded) amount *= 0.15f;
            if (Open) amount *= 1.2f;
            int i = part.ModuleIndex;
            bool weak = part != Body && i >= 0 && i < Def.Modules.Length && Def.Modules[i].WeakPoint;
            if (part != Body && !weak) return amount;       // turrets and armour plates have their own health

            if (weak) amount *= WeakPointBonus;
            else if (AnyArmourAlive) amount *= 0.35f;

            // One area attack touching both the hull and a weak point counts once, at the better of the two values.
            if (sim.AreaHitId != 0)
            {
                if (sim.AreaHitId != _areaHitId) { _areaHitId = sim.AreaHitId; _areaHitBest = 0f; }
                float extra = amount - _areaHitBest;
                if (extra <= 0f) return 0f;
                _areaHitBest = amount;
                amount = extra;
            }

            if (!weak) return ClampToPhase(amount);

            // Weak points pass their damage straight to the body; they cannot be destroyed themselves.
            part.HitFlash = 0.09f;
            PassedThrough = ApplyToBody(sim, amount, src);
            return 0f;
        }

        private float ClampToPhase(float amount)
        {
            if (Body == null || !Body.Alive) return 0f;
            if (IsLastPhase) return amount;
            float floor = TotalHealth * PhaseFloorFraction(Phase);
            if (Body.Hp - amount <= floor)
            {
                amount = Body.Hp - floor;
                _pendingTransition = true;
            }
            return MathX.Max(0f, amount);
        }

        private float ApplyToBody(GameSim sim, float amount, Player src)
        {
            if (Body == null || !Body.Alive || State != BossState.Fight) return 0f;
            amount = ClampToPhase(amount);
            if (amount <= 0f) return 0f;
            Body.Hp -= amount;
            Body.HitFlash = 0.09f;
            if (src != null) Body.LastHitOwner = src.Index;
            if (Body.Hp <= 0f) sim.KillEnemy(Body, src);
            return amount;
        }

        public void OnPartKilled(GameSim sim, Enemy part, Player src)
        {
            if (src != null) _lastHitBy = src;
            if (part == Body) { BeginDefeat(sim); return; }

            int i = part.ModuleIndex;
            if (i < 0 || i >= Modules.Length) return;
            ModuleAlive[i] = false;
            Modules[i] = null;
            sim.Emissions.CancelOwner(part.Id);
            sim.Events.Add(SimEventType.ModuleDestroyed, part.X, part.Y, part.Radius, 0f, Def.Index, i);
            sim.Events.Add(SimEventType.Explosion, part.X, part.Y, part.Radius * 2.2f, 0f, 1);
            sim.Events.Add(SimEventType.ScreenShake, part.X, part.Y, 0.4f);
            for (int k = 0; k < 4; k++) sim.Pickups.Spawn(PickupKind.XpBig, part.X + sim.DropRng.Range(-0.4f, 0.4f), part.Y + sim.DropRng.Range(-0.3f, 0.3f), 4, sim.DropRng.Range(-1.5f, 1.5f), sim.DropRng.Range(0.5f, 2.5f));
            Player credit = src ?? sim.Players[0];
            credit.Score += (long)(Def.Score * 0.1f * sim.Diff.ScoreMul);
            sim.AddZen(credit, 6f);
            // Losing a module is a structural blow to the whole machine.
            ApplyToBody(sim, part.MaxHp * 0.5f, src);
        }

        // -----------------------------------------------------------------------------------------
        //  Per-step update
        // -----------------------------------------------------------------------------------------

        public void Step(GameSim sim, float dt)
        {
            StateTime += dt;
            switch (State)
            {
                case BossState.Intro:
                {
                    float t = MathX.Clamp01(StateTime / IntroTime);
                    Y = MathX.Lerp(Field.HalfH + 3f, Def.HoverY, MathX.EaseOutCubic(t));
                    X = 0f;
                    SetInvulnerable(true);
                    if (StateTime >= IntroTime)
                    {
                        State = BossState.Fight; StateTime = 0f;
                        SetInvulnerable(false);
                        EnterPhase(sim, 0, false);
                    }
                    break;
                }
                case BossState.Fight:
                    FightTime += dt;
                    sim.Stats.BossTime += dt;
                    if (_pendingTransition && !IsLastPhase) { BeginTransition(sim); break; }
                    _pendingTransition = false;
                    Move(sim, dt);
                    StepAttack(sim, dt);
                    break;
                case BossState.Transition:
                {
                    SetInvulnerable(true);
                    // Settle back to the hover line while the boss transforms.
                    float k = 1f - MathF.Exp(-3f * dt);
                    X += (0f - X) * k; Y += (Def.HoverY - Y) * k;
                    float target = Def.Phases[MathX.Clamp(Phase + 1, 0, Def.Phases.Length - 1)].Scale;
                    Scale = MathX.Approach(Scale, target, dt * 0.8f);
                    if (StateTime >= TransitionTime)
                    {
                        State = BossState.Fight; StateTime = 0f;
                        SetInvulnerable(false);
                        EnterPhase(sim, Phase + 1, true);
                    }
                    break;
                }
                case BossState.Defeat:
                {
                    _defeatFx -= dt;
                    if (_defeatFx <= 0f)
                    {
                        _defeatFx = 0.16f;
                        float r = Def.Radius * Scale;
                        sim.Events.Add(SimEventType.Explosion, X + sim.Rng.Range(-r, r), Y + sim.Rng.Range(-r, r), 0.8f + sim.Rng.NextFloat() * 0.8f, 0f, 1);
                    }
                    Y -= 0.35f * dt;
                    if (StateTime >= DefeatTime) Finish(sim);
                    return;
                }
                case BossState.Done:
                    return;
            }

            SyncParts(sim);
        }

        private void SetInvulnerable(bool v)
        {
            if (Body != null) Body.Invulnerable = v;
            for (int i = 0; i < Modules.Length; i++) if (Modules[i] != null) Modules[i].Invulnerable = v;
        }

        private void SyncParts(GameSim sim)
        {
            if (Body != null && Body.Alive)
            {
                Body.X = X; Body.Y = Y;
                Body.Radius = Def.Radius * Scale;
                if (State != BossState.Fight) Body.StunTime = 0.2f;
            }
            for (int i = 0; i < Modules.Length; i++)
            {
                Enemy m = Modules[i];
                if (m == null) continue;
                if (!m.Alive) { Modules[i] = null; ModuleAlive[i] = false; continue; }
                BossModuleDef md = Def.Modules[i];
                m.X = X + md.OffsetX * Scale; m.Y = Y + md.OffsetY * Scale;
                m.Radius = md.Radius * Scale;
                m.Phase = Body != null ? Body.Phase : 1f;
                if (State != BossState.Fight) m.StunTime = 0.2f;
            }
        }

        private void EnterPhase(GameSim sim, int phase, bool announce)
        {
            Phase = MathX.Clamp(phase, 0, Def.Phases.Length - 1);
            BossPhaseDef ph = PhaseDef;
            Scale = ph.Scale;
            AttackIndex = -1;
            AttackStage = BossAttackStage.Rest;
            AttackTime = 0f;
            AttackStageLength = announce ? 0.9f : 0.6f;
            Shielded = false; Open = false;
            _moveState = 0; _moveTime = 0f; ChargeWarning = false;
            if (announce) sim.Events.Add(SimEventType.BossPhase, X, Y, 0f, 0f, Def.Index, Phase);
        }

        private void BeginTransition(GameSim sim)
        {
            _pendingTransition = false;
            State = BossState.Transition; StateTime = 0f;
            Shielded = false; Open = false; ChargeWarning = false;
            CancelAttacks(sim);
            // A phase change is a breather: everything hostile becomes energy.
            sim.PurifyCircle(_lastHitBy ?? sim.Players[0], 0f, 0f, 40f);
            sim.Lasers.Clear();
            sim.Zones.ClearHostile();
            sim.Events.Add(SimEventType.ScreenShake, X, Y, 0.5f);
            sim.Events.Add(SimEventType.Explosion, X, Y, Def.Radius * 2.5f, 0f, 14);
            sim.Pickups.Spawn(PickupKind.Heart, X, Y, 1, 0f, 1.5f);
        }

        private void CancelAttacks(GameSim sim)
        {
            if (Body != null) sim.Emissions.CancelOwner(Body.Id);
            for (int i = 0; i < Modules.Length; i++) if (Modules[i] != null) sim.Emissions.CancelOwner(Modules[i].Id);
        }

        private void BeginDefeat(GameSim sim)
        {
            if (State == BossState.Defeat || State == BossState.Done) return;
            State = BossState.Defeat; StateTime = 0f;
            Shielded = false; Open = false; ChargeWarning = false;
            CancelAttacks(sim);
            for (int i = 0; i < Modules.Length; i++)
            {
                Enemy m = Modules[i];
                if (m == null) continue;
                m.Alive = false; m.KilledByPlayer = false;
                sim.Events.Add(SimEventType.Explosion, m.X, m.Y, m.Radius * 2f, 0f, 1);
                Modules[i] = null; ModuleAlive[i] = false;
            }
            sim.PurifyCircle(_lastHitBy ?? sim.Players[0], 0f, 0f, 40f);
            sim.Lasers.Clear();
            sim.Zones.ClearHostile();
            sim.SlowMoTime = 0.9f;
            sim.Events.Add(SimEventType.ScreenShake, X, Y, 1f);
            sim.Events.Add(SimEventType.Flash, X, Y, 0.5f);
        }

        private void Finish(GameSim sim)
        {
            State = BossState.Done;
            sim.Bosses.Remove(this);
            sim.Stats.BossesDefeated++;
            sim.Stats.BossesDefeatedIds.Add(Def.Id);
            sim.Stats.BossesDefeatedTimes.Add(FightTime);
            if (sim.Stats.DamageTaken == DamageTakenAtStart) sim.Stats.BossesNoDamageIds.Add(Def.Id);
            sim.Events.Add(SimEventType.BossDefeated, X, Y, FightTime, 0f, Def.Index, Def.IsFinal ? 1 : 0);
            sim.Events.Add(SimEventType.Explosion, X, Y, Def.Radius * 4f, 0f, 1);

            int coinPieces = 10;
            int per = Math.Max(1, (int)(Def.CoinReward * sim.Diff.RewardMul) / coinPieces);
            for (int i = 0; i < coinPieces; i++)
                sim.Pickups.Spawn(PickupKind.Coin, X + sim.DropRng.Range(-1.2f, 1.2f), Y + sim.DropRng.Range(-0.8f, 0.8f), per, sim.DropRng.Range(-2f, 2f), sim.DropRng.Range(0.5f, 3f));
            for (int i = 0; i < 10; i++)
                sim.Pickups.Spawn(PickupKind.XpBig, X + sim.DropRng.Range(-1.2f, 1.2f), Y + sim.DropRng.Range(-0.8f, 0.8f), 5, sim.DropRng.Range(-2f, 2f), sim.DropRng.Range(0.5f, 3f));
            sim.Pickups.Spawn(PickupKind.Heart, X, Y, 1, 0f, 1.5f);
            sim.Pickups.MagnetAllTime = 3.5f;

            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                p.Score += (long)(Def.Score * sim.Diff.ScoreMul / sim.Players.Length);
                if (p.Down) sim.RevivePlayer(p);          // the squadron never leaves a friend behind
                sim.AddZen(p, 25f);
            }
            sim.Director.OnBossDefeated(sim, this);
        }

        // -----------------------------------------------------------------------------------------
        //  Attacks
        // -----------------------------------------------------------------------------------------

        private void StepAttack(GameSim sim, float dt)
        {
            BossPhaseDef ph = PhaseDef;
            if (ph.Attacks.Length == 0) return;
            AttackTime += dt;
            if (AttackTime < AttackStageLength) return;
            AttackTime = 0f;

            switch (AttackStage)
            {
                case BossAttackStage.Rest:
                {
                    // Pick the next attack the difficulty tier allows.
                    Open = false;
                    int guard = 0;
                    do { AttackIndex = (AttackIndex + 1) % ph.Attacks.Length; }
                    while (!EmissionSystem.TierAllows(sim, ph.Attacks[AttackIndex].MinTier, ph.Attacks[AttackIndex].MaxTier) && ++guard < ph.Attacks.Length);
                    if (guard >= ph.Attacks.Length) { AttackStageLength = 1f; return; }
                    BossAttackDef atk = ph.Attacks[AttackIndex];
                    AttackStage = BossAttackStage.Telegraph;
                    AttackStageLength = MathX.Max(0.35f, atk.Telegraph * sim.Diff.TelegraphMul);
                    AttacksStarted++;
                    _moveState = 0; _moveTime = 0f;
                    sim.Events.Add(SimEventType.BossTelegraph, X, Y, AttackStageLength, 0f, Def.Index, Phase * 16 + AttackIndex);
                    break;
                }
                case BossAttackStage.Telegraph:
                {
                    BossAttackDef atk = ph.Attacks[AttackIndex];
                    AttackStage = BossAttackStage.Firing;
                    AttackStageLength = atk.Duration;
                    Shielded = atk.ShieldDuring;
                    Fire(sim, atk);
                    break;
                }
                case BossAttackStage.Firing:
                {
                    BossAttackDef atk = ph.Attacks[AttackIndex];
                    AttackStage = BossAttackStage.Rest;
                    AttackStageLength = MathX.Max(0.5f, atk.Rest * sim.Diff.FireIntervalMul);
                    Shielded = false;
                    Open = true;
                    break;
                }
            }
        }

        private void Fire(GameSim sim, BossAttackDef atk)
        {
            if (Body == null) return;
            for (int i = 0; i < atk.Patterns.Length; i++)
            {
                PatternDef pat = atk.Patterns[i];
                sim.Emissions.Start(sim, pat, Body.Id, X, Y);
                if (!atk.FromModules) continue;
                for (int m = 0; m < Modules.Length; m++)
                {
                    if (Modules[m] == null || Def.Modules[m].WeakPoint) continue;
                    sim.Emissions.Start(sim, pat, Modules[m].Id, Modules[m].X, Modules[m].Y);
                }
            }
            for (int i = 0; i < atk.Zones.Length; i++)
            {
                ZoneSpawn zs = atk.Zones[i];
                if (zs.AttachToBoss) { zs.X += X; zs.Y += Y; }
                Zone z = sim.Zones.Spawn(sim, zs);
                if (z == null) continue;
                if (zs.AttachToBoss && zs.Kind != ZoneKind.Shockwave) z.FollowEnemyId = Body.Id;
                // Shockwave gaps open in a fresh direction each time; the telegraph shows where.
                if (zs.Kind == ZoneKind.Shockwave && zs.Param > 0f) z.Angle = zs.Angle + sim.Rng.Range(0f, MathX.Tau);
            }
            if (atk.SummonEnemyId != null)
            {
                int n = Math.Max(1, MathX.RoundToInt(atk.SummonCount * MathX.Lerp(0.7f, 1f, sim.Diff.DensityMul)));
                for (int i = 0; i < n; i++)
                {
                    float f = n > 1 ? (float)i / (n - 1) - 0.5f : 0f;
                    Enemy e = sim.SpawnEnemy(atk.SummonEnemyId, MathX.Clamp(X + f * 5f, -Field.HalfW + 0.6f, Field.HalfW - 0.6f), Y + 0.5f);
                    if (e != null) { e.TargetX = e.X; sim.Events.Add(SimEventType.WaveSpawn, e.X, e.Y); }
                }
            }
        }

        // -----------------------------------------------------------------------------------------
        //  Movement
        // -----------------------------------------------------------------------------------------

        private void Move(GameSim sim, float dt)
        {
            BossPhaseDef ph = PhaseDef;
            BossAttackDef atk = CurrentAttack;
            BossMoveKind kind = atk != null && atk.MoveOverride.HasValue && AttackStage != BossAttackStage.Rest ? atk.MoveOverride.Value : ph.Move;
            float sp = ph.MoveSpeed;
            MoveT += dt * sp;
            _moveTime += dt;
            float r = Def.Radius * Scale;
            float limX = MathX.Max(0.2f, Field.HalfW - r - 0.2f);
            float tx = X, ty = Def.HoverY;
            bool snap = false;
            ChargeWarning = false;
            if (Body != null && kind != BossMoveKind.TeleportSpots) Body.Phase = MathX.Approach(Body.Phase, 1f, dt * 3f);

            switch (kind)
            {
                case BossMoveKind.Still: tx = 0f; break;
                case BossMoveKind.Hover:
                    tx = MathF.Sin(MoveT * 0.6f) * MathX.Min(limX, 1.2f); ty = Def.HoverY + MathF.Sin(MoveT * 0.9f) * 0.25f; break;
                case BossMoveKind.Sweep:
                    tx = MathF.Sin(MoveT * 0.5f) * limX; break;
                case BossMoveKind.FigureEight:
                    tx = MathF.Sin(MoveT * 0.7f) * MathX.Min(limX, 2.4f); ty = Def.HoverY + MathF.Sin(MoveT * 1.4f) * 0.8f; break;
                case BossMoveKind.Circle:
                    tx = MathF.Cos(MoveT * 0.6f) * MathX.Min(limX, 2f); ty = Def.HoverY + MathF.Sin(MoveT * 0.6f) * 1f; break;
                case BossMoveKind.Chase:
                {
                    Player p = sim.NearestPlayer(X, Y);
                    tx = MathX.Clamp(MathX.Approach(X, p.X, sp * 1.1f * dt), -limX, limX); snap = true; break;
                }
                case BossMoveKind.Bounce:
                {
                    X += _vx * sp * dt; Y += _vy * sp * dt;
                    if (X < -limX) { X = -limX; _vx = MathX.Abs(_vx); }
                    if (X > limX) { X = limX; _vx = -MathX.Abs(_vx); }
                    if (Y < 2.6f) { Y = 2.6f; _vy = MathX.Abs(_vy); }
                    if (Y > Field.HalfH - r - 0.3f) { Y = Field.HalfH - r - 0.3f; _vy = -MathX.Abs(_vy); }
                    return;
                }
                case BossMoveKind.TeleportSpots:
                {
                    // Fade out, relocate (never beside the player), fade in.
                    float period = 3.6f / MathX.Max(0.5f, sp);
                    if (_moveState == 0)
                    {
                        if (Body != null) Body.Phase = MathX.Approach(Body.Phase, 1f, dt * 3f);
                        if (_moveTime > period) { _moveState = 1; _moveTime = 0f; }
                    }
                    else if (_moveState == 1)
                    {
                        if (Body != null) Body.Phase = MathX.Approach(Body.Phase, 0f, dt * 3f);
                        if (_moveTime > 0.4f)
                        {
                            Player p = sim.NearestPlayer(X, Y);
                            for (int tries = 0; tries < 6; tries++)
                            {
                                _spotX = sim.Rng.Range(-limX, limX);
                                _spotY = sim.Rng.Range(3f, Field.HalfH - r - 0.4f);
                                if (MathX.Sqr(_spotX - p.X) + MathX.Sqr(_spotY - p.Y) > 16f && MathX.Abs(_spotX - X) > 1f) break;
                            }
                            sim.Events.Add(SimEventType.Explosion, X, Y, r, 0f, 7);
                            X = _spotX; Y = MathX.Max(_spotY, p.Y + 3.2f > Field.HalfH - r ? _spotY : MathX.Max(_spotY, 3f));
                            sim.Events.Add(SimEventType.Explosion, X, Y, r, 0f, 7);
                            _moveState = 0; _moveTime = 0f;
                        }
                    }
                    return;
                }
                case BossMoveKind.Charge:
                {
                    // Track → telegraphed pause → dive → climb back. Always side-steppable.
                    Player p = sim.NearestPlayer(X, Y);
                    if (_moveState == 0)
                    {
                        X = MathX.Clamp(MathX.Approach(X, p.X, sp * 1.6f * dt), -limX, limX);
                        Y = MathX.Approach(Y, Def.HoverY, 3f * dt);
                        if (_moveTime > 2.2f) { _moveState = 1; _moveTime = 0f; ChargeX = X; sim.Events.Add(SimEventType.HazardWarning, X, 0f, r, 0.9f * sim.Diff.TelegraphMul, -1, Def.Index); }
                    }
                    else if (_moveState == 1)
                    {
                        ChargeWarning = true;
                        X = ChargeX + MathF.Sin(_moveTime * 45f) * 0.04f;
                        if (_moveTime > 0.9f * sim.Diff.TelegraphMul) { _moveState = 2; _moveTime = 0f; X = ChargeX; }
                    }
                    else if (_moveState == 2)
                    {
                        Y -= 15f * dt;
                        if (Y < -Field.HalfH + 2.5f + r) { _moveState = 3; _moveTime = 0f; sim.Events.Add(SimEventType.ScreenShake, X, Y, 0.6f); }
                    }
                    else
                    {
                        Y = MathX.Approach(Y, Def.HoverY, 6f * dt);
                        if (Y >= Def.HoverY - 0.01f) { _moveState = 0; _moveTime = 0f; }
                    }
                    return;
                }
            }

            if (snap) { X = tx; Y += (ty - Y) * (1f - MathF.Exp(-4f * dt)); }
            else
            {
                float k = 1f - MathF.Exp(-3.5f * dt);
                X += (tx - X) * k; Y += (ty - Y) * k;
            }
        }
    }
}
