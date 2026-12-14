using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// A deterministic autopilot that plays through the public input interface only (it sees what a
    /// player sees: bullets, enemies, lasers, zones). It is used by the automated balance runs, the
    /// stress scene, the hangar weapon preview and the title-screen demo. It is not a cheat: it never
    /// reads future state and never touches the simulation except through <see cref="InputFrame"/>.
    /// </summary>
    public sealed class AutoPilot
    {
        /// <summary>0 = a beginner (slow reactions, little look-ahead) … 1 = an expert.</summary>
        public float Skill = 1f;
        public bool UseZen = true;
        public bool UseSpecial = true;
        /// <summary>Preferred height above the bottom edge.</summary>
        public float HomeY = -5.2f;

        private readonly Rng _rng;
        private InputFrame _held;
        private int _holdFrames;
        private float _aimX;
        private float _aimTimer;
        private readonly List<int> _near = new List<int>(256);

        private static readonly float[] DirX = { 0f, 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f, 0f, 0.7071f };
        private static readonly float[] DirY = { 0f, 0f, 0.7071f, 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f };

        public AutoPilot(ulong seed = 7UL, float skill = 1f)
        {
            _rng = new Rng(seed, 101UL);
            Skill = MathX.Clamp01(skill);
        }

        /// <summary>Produces this step's input for one player.</summary>
        public InputFrame Think(GameSim sim, int playerIndex)
        {
            Player p = sim.Players[playerIndex];
            InputFrame f = default(InputFrame);
            f.fire = true;
            if (p.Down) return f;

            // Reaction time: a beginner re-plans a few times a second, an expert every step.
            int replan = (int)MathX.Lerp(10f, 1f, Skill);
            if (_holdFrames > 0)
            {
                _holdFrames--;
                f = _held;
            }
            else
            {
                f = Plan(sim, p);
                _held = f;
                _holdFrames = replan - 1;
            }

            f.fire = true;
            f.zen = UseZen && p.Zen >= 100f && !p.ZenActive && WantsPanic(sim, p, 5, 2.2f);
            f.special = UseSpecial && SpecialAbilities.Ready(p) && (sim.BossActive || sim.CountTargetableEnemies() >= 4 || WantsPanic(sim, p, 8, 2.0f));
            if (UseZen && p.Zen >= 100f && !p.ZenActive && sim.BossActive) f.zen = true;
            return f;
        }

        private bool WantsPanic(GameSim sim, Player p, int threshold, float radius)
        {
            return SpecialAbilities.CountBulletsNear(sim, p.X, p.Y, radius) >= threshold;
        }

        private InputFrame Plan(GameSim sim, Player p)
        {
            float dt = Field.Dt;
            float horizon = MathX.Lerp(0.22f, 0.62f, Skill);
            int steps = Math.Max(3, (int)(horizon / (dt * 2f)));
            float margin = MathX.Lerp(0.05f, 0.16f, Skill);

            // ---- gather nearby bullets once
            _near.Clear();
            EnemyBullet[] bullets = sim.Bullets.Items;
            float reach = p.MoveSpeed * horizon + 2.6f;
            float reachSq = reach * reach;
            for (int i = 0; i < sim.Bullets.Count; i++)
            {
                float dx = bullets[i].x - p.X, dy = bullets[i].y - p.Y;
                if (dx * dx + dy * dy <= reachSq) _near.Add(i);
            }

            // ---- where would we like to be? Under the most worthwhile target, near the home line.
            _aimTimer -= dt * Math.Max(1, (int)MathX.Lerp(10f, 1f, Skill));
            if (_aimTimer <= 0f)
            {
                _aimTimer = 0.35f;
                _aimX = ChooseAimX(sim, p);
            }
            float wantX = _aimX, wantY = HomeY;
            Pickup? lure = BestPickup(sim, p);
            if (lure.HasValue) { wantX = lure.Value.x; wantY = MathX.Clamp(lure.Value.y, -7f, 2.5f); }

            float bestCost = float.MaxValue;
            int best = 0; bool bestFocus = false;
            for (int pass = 0; pass < 2; pass++)
            {
                bool focus = pass == 1;
                float speed = p.MoveSpeed * (focus ? 0.45f : 1f);
                for (int d = 0; d < 9; d++)
                {
                    if (focus && d == 0) continue;
                    float cost = Evaluate(sim, p, DirX[d] * speed, DirY[d] * speed, steps, margin, wantX, wantY);
                    if (focus) cost += 0.02f;
                    if (cost < bestCost) { bestCost = cost; best = d; bestFocus = focus; }
                }
            }

            InputFrame f = default(InputFrame);
            f.moveX = DirX[best];
            f.moveY = DirY[best];
            f.focus = bestFocus;
            return f;
        }

        private float Evaluate(GameSim sim, Player p, float vx, float vy, int steps, float margin, float wantX, float wantY)
        {
            float dt2 = Field.Dt * 2f;
            float limX = Field.HalfW - GameSim.PlayerMargin, limTop = Field.HalfH - 1.2f, limBottom = -Field.HalfH + 0.7f;
            EnemyBullet[] bullets = sim.Bullets.Items;
            float cost = 0f;
            float px = p.X, py = p.Y;
            float hit = p.HitboxRadius + margin;

            for (int s = 1; s <= steps; s++)
            {
                float t = s * dt2;
                px = MathX.Clamp(p.X + vx * t, -limX, limX);
                py = MathX.Clamp(p.Y + vy * t, limBottom, limTop);
                float urgency = 1f + (steps - s) * 0.35f;      // near-term collisions matter most

                for (int k = 0; k < _near.Count; k++)
                {
                    int i = _near[k];
                    float bt = t;
                    float bx, by;
                    if (bullets[i].delay > 0f)
                    {
                        bt = t - bullets[i].delay;
                        if (bt <= 0f) { bx = bullets[i].x; by = bullets[i].y; }
                        else { bx = bullets[i].x + bullets[i].dirX * bullets[i].releaseSpeed * bt; by = bullets[i].y + bullets[i].dirY * bullets[i].releaseSpeed * bt; }
                    }
                    else
                    {
                        float sp = bullets[i].speed * (1f - bullets[i].slow * 0.6f);
                        bx = bullets[i].x + bullets[i].dirX * sp * bt;
                        by = bullets[i].y + bullets[i].dirY * sp * bt;
                    }
                    float dx = bx - px, dy = by - py;
                    float r = bullets[i].radius + hit;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < r * r) cost += 1000f * urgency;
                    else if (d2 < (r + 0.5f) * (r + 0.5f)) cost += 2.5f / (0.05f + d2);
                }

                List<Enemy> enemies = sim.Enemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    Enemy e = enemies[i];
                    if (!e.Alive || (e.Def.Flags & EnemyFlags.NoContactDamage) != 0) continue;
                    float ex = e.X + e.Vx * t, ey = e.Y + e.Vy * t;
                    float r = e.Radius + hit + 0.25f;
                    float dx = ex - px, dy = ey - py;
                    if (dx * dx + dy * dy < r * r) cost += 900f * urgency;
                }

                List<EnemyLaser> lasers = sim.Lasers.Items;
                for (int i = 0; i < lasers.Count; i++)
                {
                    EnemyLaser l = lasers[i];
                    float age = l.age + t;
                    if (age < l.telegraph - 0.05f || age > l.telegraph + l.duration) continue;
                    float a = l.angle + (age > l.telegraph ? l.sweep * (age - MathX.Max(l.age, l.telegraph)) : 0f);
                    float ex = l.x + MathF.Cos(a) * l.length, ey = l.y + MathF.Sin(a) * l.length;
                    float r = l.width * 0.5f + hit + 0.2f;
                    if (MathX.DistSqPointSegment(px, py, l.x, l.y, ex, ey) < r * r) cost += 1000f * urgency;
                }

                List<Zone> zones = sim.Zones.Items;
                for (int i = 0; i < zones.Count; i++)
                {
                    Zone z = zones[i];
                    if (z.Dead || !z.Hostile || !ZoneSystem.IsDamaging(z.Kind)) continue;
                    float age = z.Age + t;
                    if (age < z.Telegraph - 0.1f || age > z.Telegraph + z.Duration) continue;
                    if (ZoneSystem.Contains(z, px, py, hit + 0.25f)) cost += 800f * urgency;
                }
            }

            // ---- soft preferences evaluated at the end of the look-ahead
            float ax = px - wantX, ay = py - wantY;
            cost += MathX.Abs(ax) * 0.55f + MathX.Abs(ay) * 0.4f;
            if (py > 1.5f) cost += (py - 1.5f) * 2f;                        // stay out of the enemy half
            float edge = limX - MathX.Abs(px);
            if (edge < 0.6f) cost += (0.6f - edge) * 1.5f;                  // corners are traps
            if (py < limBottom + 0.5f) cost += 0.4f;
            return cost;
        }

        private float ChooseAimX(GameSim sim, Player p)
        {
            Enemy best = null;
            float bestScore = float.MinValue;
            List<Enemy> enemies = sim.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive || e.Invulnerable || (e.Def.Flags & EnemyFlags.Indestructible) != 0) continue;
                if (e.Y < p.Y + 0.5f || e.Y > Field.HalfH + 0.3f) continue;
                float score = -MathX.Abs(e.X - p.X) * 0.6f - (e.Y - p.Y) * 0.15f;
                if (e.IsBossPart) score += e.ModuleIndex >= 0 ? 2.5f : 1.5f;
                if (e.Def.Archetype == EnemyArchetype.RescuePod) score += 2f;
                if (score > bestScore) { bestScore = score; best = e; }
            }
            if (best == null) return MathX.Clamp(p.X * 0.6f, -3f, 3f);
            float wobble = (1f - Skill) * _rng.Range(-0.6f, 0.6f);
            return MathX.Clamp(best.X + wobble, -Field.HalfW + 0.6f, Field.HalfW - 0.6f);
        }

        private Pickup? BestPickup(GameSim sim, Player p)
        {
            // Only detour for things worth the risk, and only when they are close.
            Pickup[] items = sim.Pickups.Items;
            int best = -1; float bestD = 9f;
            for (int i = 0; i < sim.Pickups.Count; i++)
            {
                PickupKind k = items[i].kind;
                bool valuable = k == PickupKind.Heart || k == PickupKind.ZenOrange || k == PickupKind.Fragment || k == PickupKind.Magnet || k == PickupKind.ShieldCell || k == PickupKind.Animal
                                || (k == PickupKind.Xp && p.Level < 6);
                if (!valuable) continue;
                float dx = items[i].x - p.X, dy = items[i].y - p.Y;
                float d = dx * dx + dy * dy;
                if (k == PickupKind.Fragment) d *= 0.1f;
                if (d < bestD && items[i].y < 3f) { bestD = d; best = i; }
            }
            if (best < 0) return null;
            return items[best];
        }

        /// <summary>
        /// Picks one of the offered upgrade cards: evolutions and synergies first, then the primary
        /// family, then anything else. <paramref name="style"/> 0 = sensible, 1 = uniformly random.
        /// </summary>
        public int ChooseUpgrade(GameSim sim, int playerIndex, int style = 0)
        {
            Player p = sim.Players[playerIndex];
            int n = p.Choices.Count;
            if (n == 0) return -1;
            if (style == 1) return _rng.NextInt(n);
            int best = 0; float bestScore = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                UpgradeDef u = p.Choices[i];
                float s = _rng.NextFloat() * 0.5f;
                switch (u.Category)
                {
                    case UpgradeCategory.Evolution: s += 10f; break;
                    case UpgradeCategory.Synergy: s += 6f; break;
                    case UpgradeCategory.Primary: s += 4f; break;
                    case UpgradeCategory.NewSecondary: s += 3.5f; break;
                    case UpgradeCategory.Secondary: s += 3f; break;
                    case UpgradeCategory.Core: s += 3f; break;
                    case UpgradeCategory.Perk: s += 2.5f; break;
                    case UpgradeCategory.Consolation: s -= 2f; break;
                }
                if (p.Hp <= 2 && u.InstantHeal > 0) s += 5f;
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }
    }

    /// <summary>Runs a complete simulation headlessly with autopilots. Used by tests and the balance tool.</summary>
    public static class HeadlessRun
    {
        public sealed class Result
        {
            public SimPhase Phase;
            public float Time;
            public int Frames;
            public int HitsTaken;
            public int ShieldsLost;
            public int PeakBullets;
            public int UpgradesTaken;
            public int HpLeft;
            public int Level;
            public MissionStats Stats;
            public ulong Hash;
        }

        public static Result Play(SimConfig config, float skill, float maxSeconds, int upgradeStyle = 0, Action<GameSim> perStep = null)
        {
            GameSim sim = new GameSim(config);
            return Play(sim, skill, maxSeconds, upgradeStyle, perStep);
        }

        public static Result Play(GameSim sim, float skill, float maxSeconds, int upgradeStyle = 0, Action<GameSim> perStep = null)
        {
            int n = sim.Players.Length;
            AutoPilot[] bots = new AutoPilot[n];
            for (int i = 0; i < n; i++) bots[i] = new AutoPilot(sim.Config.Seed * 31UL + (ulong)i, skill);
            InputFrame[] inputs = new InputFrame[2];
            int maxFrames = (int)(maxSeconds / Field.Dt);
            int guard = 0, upgrades = 0;
            while (!sim.Finished && sim.Frame < maxFrames && guard < maxFrames * 3)
            {
                guard++;
                if (sim.Phase == SimPhase.UpgradeChoice)
                {
                    for (int i = 0; i < n; i++)
                    {
                        int pick = bots[i].ChooseUpgrade(sim, i, upgradeStyle);
                        if (pick >= 0 && sim.ChooseUpgrade(i, pick)) upgrades++;
                    }
                    if (sim.Phase == SimPhase.UpgradeChoice && !AnyChoices(sim)) sim.Step(inputs);
                    continue;
                }
                for (int i = 0; i < n; i++) inputs[i] = bots[i].Think(sim, i);
                sim.Step(inputs);
                sim.Events.Clear();
                perStep?.Invoke(sim);
            }
            int hits = 0, hp = 0, level = 0, shields = 0;
            for (int i = 0; i < n; i++) { hits += sim.Players[i].HitsTaken; shields += sim.Players[i].ShieldsLost; hp += sim.Players[i].Hp; level = Math.Max(level, sim.Players[i].Level); }
            return new Result
            {
                Phase = sim.Phase, Time = sim.Time, Frames = sim.Frame, HitsTaken = hits, ShieldsLost = shields, PeakBullets = sim.Bullets.PeakCount,
                UpgradesTaken = upgrades, HpLeft = hp, Level = level, Stats = sim.Stats, Hash = sim.StateHash()
            };
        }

        private static bool AnyChoices(GameSim sim)
        {
            for (int i = 0; i < sim.Players.Length; i++) if (sim.Players[i].Choices.Count > 0) return true;
            return false;
        }
    }
}
