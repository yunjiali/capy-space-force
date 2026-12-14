using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// A persistent area effect: environmental hazards (always telegraphed before they hurt) and the
    /// player's own lingering effects (pools, flowers, singularities, domes …).
    /// </summary>
    public sealed class Zone
    {
        public int Id;
        public ZoneKind Kind;
        public bool Hostile;
        public int Owner = -1;          // player index for friendly zones
        public float X, Y, X2, Y2;      // centre (and second end-point for segment zones)
        public float Radius, Width, Height, Angle, Vx, Vy, Spin;
        public float Telegraph, Duration, Age;
        public float Strength;          // push / pull force, or damage per tick for friendly zones
        public float Param;             // kind specific (gap count, implosion damage …)
        public int Flags;               // kind specific
        public float Tick;
        public bool Dead;
        public int FollowEnemyId;       // attached zones follow an enemy (boss shockwaves, barriers)
        public bool Announced;

        public bool Warning => Age < Telegraph;
        public bool Active => Age >= Telegraph && Age < Telegraph + Duration;
        /// <summary>0..1 fraction of the active time elapsed.</summary>
        public float Progress => Duration <= 0f ? 1f : MathX.Clamp01((Age - Telegraph) / Duration);
        public float Warning01 => Telegraph <= 0f ? 1f : MathX.Clamp01(Age / Telegraph);
    }

    public sealed class ZoneSystem
    {
        public readonly List<Zone> Items = new List<Zone>(48);
        private readonly Stack<Zone> _pool = new Stack<Zone>(48);
        private readonly List<Enemy> _query = new List<Enemy>(48);
        private int _nextId = 1;

        public static bool IsHostileKind(ZoneKind k) => k <= ZoneKind.DarkPulse;

        public Zone Spawn(ZoneKind kind, float x, float y, float radius, float telegraph, float duration, float strength = 0f, int owner = -1)
        {
            if (Items.Count >= 96) return null;
            Zone z = _pool.Count > 0 ? _pool.Pop() : new Zone();
            z.Id = _nextId++;
            z.Kind = kind; z.Hostile = IsHostileKind(kind); z.Owner = owner;
            z.X = x; z.Y = y; z.X2 = x; z.Y2 = y;
            z.Radius = radius; z.Width = 0f; z.Height = 0f; z.Angle = 0f; z.Vx = 0f; z.Vy = 0f; z.Spin = 0f;
            z.Telegraph = telegraph; z.Duration = duration; z.Age = 0f; z.Strength = strength; z.Param = 0f; z.Flags = 0;
            z.Tick = 0f; z.Dead = false; z.FollowEnemyId = 0; z.Announced = false;
            Items.Add(z);
            return z;
        }

        public Zone Spawn(GameSim sim, ZoneSpawn s)
        {
            float x = s.X, y = s.Y;
            if (s.AtPlayer)
            {
                Player p = sim.NearestPlayer(x, y);
                x = p.X; y = p.Y;
            }
            float tele = s.Telegraph * (IsHostileKind(s.Kind) ? sim.Diff.TelegraphMul : 1f);
            Zone z = Spawn(s.Kind, x, y, s.Radius, tele, s.Duration, s.Strength);
            if (z == null) return null;
            z.Width = s.Width; z.Height = s.Height; z.Angle = s.Angle; z.Vx = s.Vx; z.Vy = s.Vy; z.Spin = s.Spin;
            z.Param = s.Param;
            if (s.Kind == ZoneKind.DreamPortal) { z.X2 = s.Width; z.Y2 = s.Height; z.Width = 0f; z.Height = 0f; }   // exit point (see Hz.Portal)
            return z;
        }

        // True while Step is walking Items. A zone can end a boss fight (its damage lands the last blow), and the
        // boss's defeat clears every hostile zone: while stepping, clears only mark zones dead and Step removes them.
        private bool _stepping;

        public void Clear()
        {
            if (_stepping) { for (int i = 0; i < Items.Count; i++) Items[i].Dead = true; return; }
            for (int i = 0; i < Items.Count; i++) _pool.Push(Items[i]);
            Items.Clear();
        }

        public void ClearHostile()
        {
            if (_stepping) { for (int i = 0; i < Items.Count; i++) if (Items[i].Hostile) Items[i].Dead = true; return; }
            for (int i = Items.Count - 1; i >= 0; i--) if (Items[i].Hostile) { _pool.Push(Items[i]); Items.RemoveAt(i); }
        }

        public int CountOf(ZoneKind kind)
        {
            int n = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].Kind == kind && !Items[i].Dead) n++;
            return n;
        }

        // -----------------------------------------------------------------------------------------

        public void Step(GameSim sim, float dt)
        {
            _stepping = true;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (i >= Items.Count) continue;
                Zone z = Items[i];
                z.Age += dt;
                if (z.FollowEnemyId != 0)
                {
                    Enemy host = sim.FindEnemy(z.FollowEnemyId);
                    if (host == null) z.Dead = true; else { z.X = host.X; z.Y = host.Y; }
                }
                z.X += z.Vx * dt; z.Y += z.Vy * dt;
                z.Angle += z.Spin * dt;

                if (!z.Dead)
                {
                    if (z.Hostile) StepHostile(sim, z, dt); else StepFriendly(sim, z, dt);
                }

                if (z.Dead || z.Age >= z.Telegraph + z.Duration || z.Y < -Field.HalfH - 6f)
                {
                    if (!z.Dead && !z.Hostile) OnFriendlyExpired(sim, z);
                    _pool.Push(z);
                    Items[i] = Items[Items.Count - 1];
                    Items.RemoveAt(Items.Count - 1);
                }
            }
            _stepping = false;
        }

        // ---- geometry helpers -------------------------------------------------------------------

        private static bool InCircle(Zone z, float px, float py, float extra)
        {
            float r = z.Radius + extra;
            return MathX.Sqr(px - z.X) + MathX.Sqr(py - z.Y) <= r * r;
        }

        /// <summary>Point inside an oriented rectangle centred on the zone (Width along the local x axis).</summary>
        private static bool InRect(Zone z, float px, float py, float extra)
        {
            float dx = px - z.X, dy = py - z.Y;
            float c = MathF.Cos(-z.Angle), s = MathF.Sin(-z.Angle);
            float lx = dx * c - dy * s, ly = dx * s + dy * c;
            return MathX.Abs(lx) <= z.Width * 0.5f + extra && MathX.Abs(ly) <= z.Height * 0.5f + extra;
        }

        /// <summary>Shockwave ring test with angular safe gaps: Param = gap count, Height = gap half-angle, Width = band thickness.</summary>
        public static bool InShockwaveBand(Zone z, float px, float py, float extra)
        {
            float dx = px - z.X, dy = py - z.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (MathX.Abs(d - z.Radius) > z.Width * 0.5f + extra) return false;
            int gaps = (int)z.Param;
            if (gaps <= 0) return true;
            float a = MathF.Atan2(dy, dx) - z.Angle;
            float step = MathX.Tau / gaps;
            float rel = a - MathF.Round(a / step) * step;      // angle to the nearest gap centre
            return MathX.Abs(rel) > z.Height;                   // outside every gap → inside the wave
        }

        /// <summary>Rotating barrier: Param arms of length Radius and thickness Width starting Height away from the centre.</summary>
        public static bool InRotatingBarrier(Zone z, float px, float py, float extra)
        {
            int arms = Math.Max(1, (int)z.Param);
            for (int k = 0; k < arms; k++)
            {
                float a = z.Angle + k * MathX.Tau / arms;
                float ax = z.X + MathF.Cos(a) * z.Height, ay = z.Y + MathF.Sin(a) * z.Height;
                float bx = z.X + MathF.Cos(a) * z.Radius, by = z.Y + MathF.Sin(a) * z.Radius;
                float r = z.Width * 0.5f + extra;
                if (MathX.DistSqPointSegment(px, py, ax, ay, bx, by) <= r * r) return true;
            }
            return false;
        }

        /// <summary>True when a point is inside the damaging part of a hostile zone (used by collision, bots and tests).</summary>
        public static bool Contains(Zone z, float px, float py, float extra)
        {
            switch (z.Kind)
            {
                case ZoneKind.FireBarrier:
                case ZoneKind.IceBarrier:
                case ZoneKind.LaserGate:
                case ZoneKind.VineSweep:
                case ZoneKind.Current:
                case ZoneKind.WindGust:
                    return InRect(z, px, py, extra);
                case ZoneKind.Shockwave: return InShockwaveBand(z, px, py, extra);
                case ZoneKind.RotatingBarrier: return InRotatingBarrier(z, px, py, extra);
                default: return InCircle(z, px, py, extra);
            }
        }

        public static bool IsDamaging(ZoneKind k)
        {
            switch (k)
            {
                case ZoneKind.LavaEruption:
                case ZoneKind.FireBarrier:
                case ZoneKind.IceBarrier:
                case ZoneKind.Asteroid:
                case ZoneKind.LaserGate:
                case ZoneKind.VineSweep:
                case ZoneKind.RotatingBarrier:
                case ZoneKind.Shockwave:
                case ZoneKind.DarkPulse:
                    return true;
                default: return false;
            }
        }

        // ---- hostile ----------------------------------------------------------------------------

        private void StepHostile(GameSim sim, Zone z, float dt)
        {
            if (!z.Announced)
            {
                z.Announced = true;
                sim.Events.Add(SimEventType.HazardWarning, z.X, z.Y, z.Radius, z.Telegraph, (int)z.Kind, z.Id);
            }
            if (z.Kind == ZoneKind.Shockwave && z.Age >= z.Telegraph) z.Radius += z.Strength * dt;
            if (z.Kind == ZoneKind.LaserGate)
            {
                // Gates blink: on for Param seconds, off for Param*0.6 (Param = 0 → always on once armed).
                if (z.Param > 0f)
                {
                    float cycle = z.Param * 1.6f;
                    float t = (z.Age - z.Telegraph) % cycle;
                    z.Flags = t < z.Param ? 1 : 0;
                }
                else z.Flags = 1;
            }
            if (!z.Active) return;
            if (z.Tick == 0f)
            {
                z.Tick = 1f;
                sim.Events.Add(SimEventType.HazardActive, z.X, z.Y, z.Radius, z.Duration, (int)z.Kind, z.Id);
            }

            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                if (p.Down) continue;
                switch (z.Kind)
                {
                    case ZoneKind.Whirlpool:
                    case ZoneKind.GravityWell:
                    {
                        float dx = z.X - p.X, dy = z.Y - p.Y;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        if (d < z.Radius && d > 0.05f)
                        {
                            float f = z.Strength * (1f - d / z.Radius);
                            p.PushX += dx / d * f; p.PushY += dy / d * f;
                            if (z.Kind == ZoneKind.Whirlpool) { p.PushX += -dy / d * f * 0.6f; p.PushY += dx / d * f * 0.6f; }
                        }
                        break;
                    }
                    case ZoneKind.Current:
                    case ZoneKind.WindGust:
                        if (InRect(z, p.X, p.Y, 0f)) { p.PushX += MathF.Cos(z.Angle + z.Param) * z.Strength; p.PushY += MathF.Sin(z.Angle + z.Param) * z.Strength; }
                        break;
                    case ZoneKind.SlipperyIce:
                        if (InCircle(z, p.X, p.Y, 0f)) p.SlipperyTime = 0.25f;
                        break;
                    case ZoneKind.EmpField:
                        if (InCircle(z, p.X, p.Y, 0f)) p.WeaponsJammedTime = 0.3f;
                        break;
                    case ZoneKind.SugarCloud:
                        if (InCircle(z, p.X, p.Y, 0f)) p.SpeedBoostTime = 2.5f;
                        break;
                    case ZoneKind.LaserGate:
                        if (z.Flags == 1 && InRect(z, p.X, p.Y, p.HitboxRadius)) sim.HurtPlayer(p, z.X, z.Y);
                        break;
                    default:
                        if (IsDamaging(z.Kind) && Contains(z, p.X, p.Y, p.HitboxRadius)) sim.HurtPlayer(p, z.X, z.Y);
                        break;
                }
            }

            if (z.Kind == ZoneKind.GravityWell || z.Kind == ZoneKind.Whirlpool)
            {
                sim.Bullets.Attract(z.X, z.Y, z.Radius * 1.4f, z.Strength * 1.6f, dt, z.Kind == ZoneKind.GravityWell && sim.Diff.ComplexityTier >= 2);
            }
            else if (z.Kind == ZoneKind.DreamPortal)
            {
                // One-way portal: hostile shots that enter the ring leave from the (clearly marked) exit, heading unchanged.
                sim.Bullets.Teleport(z.X, z.Y, z.Radius, z.X2 - z.X, z.Y2 - z.Y);
            }
            else if (z.Kind == ZoneKind.CandyBounce)
            {
                // Candy bumper: hostile shots ricochet off it. Harmless to fly through.
                sim.Bullets.Deflect(z.X, z.Y, z.Radius);
            }
        }

        // ---- friendly ---------------------------------------------------------------------------

        private bool TickReady(Zone z, float dt, float interval)
        {
            z.Tick -= dt;
            if (z.Tick > 0f) return false;
            z.Tick += interval;
            return true;
        }

        private void StepFriendly(GameSim sim, Zone z, float dt)
        {
            Player owner = z.Owner >= 0 && z.Owner < sim.Players.Length ? sim.Players[z.Owner] : sim.Players[0];
            switch (z.Kind)
            {
                case ZoneKind.BubbleDome:
                {
                    int n = sim.Bullets.ClearCircle(z.X, z.Y, z.Radius, false);
                    if (n > 0) sim.Stats.BulletsPurified += n;
                    // Friends inside the dome are protected; the dome also soaks enemies that wander in.
                    if (TickReady(z, dt, 0.4f))
                    {
                        sim.QueryEnemies(z.X, z.Y, z.Radius, _query);
                        for (int i = 0; i < _query.Count; i++) { sim.ApplySoak(_query[i], 3f); sim.DamageEnemy(_query[i], z.Strength, owner, Element.Bubble, ShotSource.Special, false); }
                    }
                    break;
                }
                case ZoneKind.Sanctuary:
                {
                    sim.Bullets.SlowCircle(z.X, z.Y, z.Radius, 0.6f);
                    if (TickReady(z, dt, 1.2f))
                    {
                        for (int i = 0; i < sim.Players.Length; i++)
                        {
                            Player p = sim.Players[i];
                            if (MathX.Sqr(p.X - z.X) + MathX.Sqr(p.Y - z.Y) > z.Radius * z.Radius) continue;
                            if (p.Down) { sim.RevivePlayer(p); continue; }
                            if (z.Flags == 0 && p.Hp < p.MaxHp) { sim.HealPlayer(p, 1); }
                            else sim.RestoreShield(p, 1);
                        }
                        z.Flags = 1;
                        sim.QueryEnemies(z.X, z.Y, z.Radius, _query);
                        for (int i = 0; i < _query.Count; i++) sim.DamageEnemy(_query[i], z.Strength, owner, Element.Nature, ShotSource.Special, false);
                    }
                    break;
                }
                case ZoneKind.SplashPool:
                case ZoneKind.FrostField:
                case ZoneKind.StalkPatch:
                case ZoneKind.BurnGround:
                case ZoneKind.ElectricField:
                {
                    if (z.Kind == ZoneKind.FrostField && z.Flags == 1) sim.Bullets.SlowCircle(z.X, z.Y, z.Radius, 0.5f);
                    if (!TickReady(z, dt, 0.25f)) break;
                    sim.QueryEnemies(z.X, z.Y, z.Radius, _query);
                    for (int i = 0; i < _query.Count; i++)
                    {
                        Enemy e = _query[i];
                        switch (z.Kind)
                        {
                            case ZoneKind.SplashPool:
                                sim.ApplySoak(e, 2f); sim.ApplyChill(e, 0.08f, owner, false);
                                sim.DamageEnemy(e, z.Strength, owner, Element.Bubble, ShotSource.Primary, false);
                                break;
                            case ZoneKind.FrostField:
                                sim.ApplyChill(e, 0.14f, owner, true);
                                sim.DamageEnemy(e, z.Strength, owner, Element.Frost, ShotSource.Secondary, false);
                                break;
                            case ZoneKind.StalkPatch:
                                sim.DamageEnemy(e, z.Strength, owner, Element.Nature, ShotSource.Primary, false);
                                break;
                            case ZoneKind.BurnGround:
                                sim.ApplyBurn(e, z.Strength * 2f, 2f, owner);
                                sim.DamageEnemy(e, z.Strength, owner, Element.Fire, ShotSource.Synergy, false);
                                break;
                            case ZoneKind.ElectricField:
                                sim.ApplyShock(e, 1f);
                                sim.DamageEnemy(e, z.Strength, owner, Element.Lightning, ShotSource.Synergy, false);
                                break;
                        }
                    }
                    break;
                }
                case ZoneKind.BloomFlower:
                {
                    if (!TickReady(z, dt, 0.5f)) break;
                    sim.QueryEnemies(z.X, z.Y, z.Radius, _query);
                    for (int i = 0; i < _query.Count; i++) sim.DamageEnemy(_query[i], z.Strength, owner, Element.Nature, ShotSource.Primary, false);
                    sim.Events.Add(SimEventType.Explosion, z.X, z.Y, z.Radius, 0f, 6);
                    break;
                }
                case ZoneKind.SolarFlower:
                {
                    if (!TickReady(z, dt, 0.55f)) break;
                    Enemy t = sim.NearestEnemy(z.X, z.Y, 6.5f);
                    if (t == null) break;
                    sim.AddArc(z.X, z.Y, t.X, t.Y, 2, 0.18f);
                    sim.DamageEnemy(t, z.Strength, owner, Element.Solar, ShotSource.Synergy, true);
                    break;
                }
                case ZoneKind.Singularity:
                case ZoneKind.VoidOrb:
                {
                    z.Vx *= 1f - 2.2f * dt; z.Vy *= 1f - 2.2f * dt;
                    float pullR = z.Radius * 2.4f;
                    sim.QueryEnemies(z.X, z.Y, pullR, _query);
                    bool tick = TickReady(z, dt, 0.25f);
                    bool storm = owner.Mods.Has(Stat.SynThunderstorm);
                    bool blackFlame = owner.Mods.Has(Stat.SynBlackFlame);
                    for (int i = 0; i < _query.Count; i++)
                    {
                        Enemy e = _query[i];
                        sim.PullEnemy(e, z.X, z.Y, 4.5f + z.Strength * 0.25f, dt);
                        if (!tick) continue;
                        float d2 = MathX.Sqr(e.X - z.X) + MathX.Sqr(e.Y - z.Y);
                        if (d2 < MathX.Sqr(z.Radius + e.Radius)) sim.DamageEnemy(e, z.Strength, owner, Element.Gravity, z.Kind == ZoneKind.VoidOrb ? ShotSource.Secondary : ShotSource.Primary, false);
                        if (blackFlame) sim.ApplyBlackFlame(e, owner);
                    }
                    if (tick && storm && _query.Count > 0 && (z.Flags & 4) == 0)
                    {
                        // Cosmic Thunderstorm: the well calls lightning down on something it is dragging.
                        Enemy t = _query[sim.Rng.NextInt(_query.Count)];
                        sim.AddArc(t.X + sim.Rng.Range(-0.6f, 0.6f), Field.HalfH, t.X, t.Y, 6, 0.2f);
                        sim.ChainLightning(owner, t.X, t.Y, t, 16f * owner.DamageMul, 2, 2.6f, 0.75f, ShotSource.Synergy);
                        sim.Events.Add(SimEventType.Explosion, t.X, t.Y, 0.8f, 0f, 3);
                        sim.NoteSynergy(owner, Stat.SynThunderstorm, "syn_thunderstorm");
                    }
                    if ((z.Flags & 1) != 0)
                    {
                        // Absorbs hostile bullets that touch the core; drags the rest.
                        sim.Bullets.Attract(z.X, z.Y, pullR, 9f, dt, true);
                        int n = sim.Bullets.ClearCircle(z.X, z.Y, z.Radius * 0.7f, false);
                        if (n > 0) { sim.Stats.BulletsPurified += n; sim.AddZen(owner, n * 0.15f); }
                    }
                    break;
                }
                case ZoneKind.FractureLine:
                {
                    if (!TickReady(z, dt, 0.1f)) break;
                    float mx = (z.X + z.X2) * 0.5f, my = (z.Y + z.Y2) * 0.5f;
                    float half = MathF.Sqrt(MathX.Sqr(z.X2 - z.X) + MathX.Sqr(z.Y2 - z.Y)) * 0.5f + 0.3f;
                    sim.QueryEnemies(mx, my, half, _query);
                    for (int i = 0; i < _query.Count; i++)
                    {
                        Enemy e = _query[i];
                        float r = e.Radius + 0.12f;
                        if (MathX.DistSqPointSegment(e.X, e.Y, z.X, z.Y, z.X2, z.Y2) <= r * r)
                            sim.DamageEnemy(e, z.Strength, owner, Element.Prism | Element.Gravity, ShotSource.Synergy, false);
                    }
                    break;
                }
                case ZoneKind.HealingRain:
                {
                    sim.Bullets.SlowCircle(z.X, z.Y, z.Radius, 0.35f);
                    if (!TickReady(z, dt, 1.5f)) break;
                    for (int i = 0; i < sim.Players.Length; i++)
                    {
                        Player p = sim.Players[i];
                        if (p.Down) continue;
                        if (MathX.Sqr(p.X - z.X) + MathX.Sqr(p.Y - z.Y) <= z.Radius * z.Radius) sim.RestoreShield(p, 1);
                    }
                    break;
                }
            }
        }

        private void OnFriendlyExpired(GameSim sim, Zone z)
        {
            Player owner = z.Owner >= 0 && z.Owner < sim.Players.Length ? sim.Players[z.Owner] : sim.Players[0];
            if ((z.Kind == ZoneKind.Singularity || z.Kind == ZoneKind.VoidOrb) && z.Param > 0f)
            {
                // Implosion.
                sim.Explode(z.X, z.Y, z.Radius * 1.8f, z.Param, owner, Element.Gravity, z.Kind == ZoneKind.VoidOrb ? ShotSource.Secondary : ShotSource.Primary, 4);
            }
        }
    }
}
