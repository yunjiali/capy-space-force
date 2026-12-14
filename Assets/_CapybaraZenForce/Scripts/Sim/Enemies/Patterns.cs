using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>A telegraphed hostile beam. It never deals damage during its warning phase.</summary>
    public struct EnemyLaser
    {
        public int ownerId;
        public float x, y, offX, offY;
        public float angle, sweep, width, length;
        public float telegraph, duration, age;
        public byte palette;
        public bool Active => age >= telegraph && age < telegraph + duration;
        public bool Warning => age < telegraph;
    }

    public sealed class LaserField
    {
        public readonly List<EnemyLaser> Items = new List<EnemyLaser>(16);

        public void Spawn(int ownerId, float x, float y, float offX, float offY, float angle, float sweep, float width, float length, float telegraph, float duration, byte palette)
        {
            if (Items.Count >= 32) return;
            EnemyLaser l;
            l.ownerId = ownerId; l.x = x; l.y = y; l.offX = offX; l.offY = offY; l.angle = angle; l.sweep = sweep;
            l.width = width; l.length = length; l.telegraph = telegraph; l.duration = duration; l.age = 0f; l.palette = palette;
            Items.Add(l);
        }

        public void Clear() { Items.Clear(); }

        public void Step(GameSim sim, float dt)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                EnemyLaser l = Items[i];
                l.age += dt;
                bool dead = l.age >= l.telegraph + l.duration;
                if (l.ownerId != 0)
                {
                    Enemy o = sim.FindEnemy(l.ownerId);
                    if (o == null) dead = true; else { l.x = o.X + l.offX; l.y = o.Y + l.offY; }
                }
                if (l.Active)
                {
                    l.angle += l.sweep * dt;
                    float ex = l.x + MathF.Cos(l.angle) * l.length, ey = l.y + MathF.Sin(l.angle) * l.length;
                    for (int k = 0; k < sim.Players.Length; k++)
                    {
                        Player p = sim.Players[k];
                        if (!p.IsVulnerable) continue;
                        float r = l.width * 0.5f * 0.8f + p.HitboxRadius;   // the visual edge is slightly forgiving
                        if (MathX.DistSqPointSegment(p.X, p.Y, l.x, l.y, ex, ey) <= r * r) sim.HurtPlayer(p, l.x, l.y);
                    }
                }
                if (dead) { Items[i] = Items[Items.Count - 1]; Items.RemoveAt(Items.Count - 1); }
                else Items[i] = l;
            }
        }
    }

    /// <summary>A pattern in progress (bursts spread over time).</summary>
    public sealed class Emission
    {
        public PatternDef Def;
        public int OwnerId;
        public float X, Y, OffX, OffY;
        public float Timer;
        public int Burst;
        public float BaseAngle;
        public bool AngleLocked;
        public int ChildIndex;
        public float WallGapX;
        public bool WallInit;
        public float AngleBias;        // extra rotation supplied by the caller (boss modules, mirrored attacks)
    }

    /// <summary>
    /// Executes <see cref="PatternDef"/> data. Every hostile bullet in the game is produced here, so
    /// difficulty scaling (density, speed, telegraphs, safe-gap width) is applied in exactly one place.
    /// </summary>
    public sealed class EmissionSystem
    {
        private readonly List<Emission> _active = new List<Emission>(64);
        private readonly Stack<Emission> _pool = new Stack<Emission>(64);
        public int ActiveCount => _active.Count;

        public void Clear()
        {
            for (int i = 0; i < _active.Count; i++) _pool.Push(_active[i]);
            _active.Clear();
        }

        public static bool TierAllows(GameSim sim, int minTier, int maxTier)
        {
            int t = sim.Diff.ComplexityTier;
            return t >= minTier && t <= maxTier;
        }

        /// <summary>Starts a pattern from an enemy (ownerId != 0) or from a fixed point.</summary>
        public void Start(GameSim sim, PatternDef def, int ownerId, float x, float y, float offX = 0f, float offY = 0f, float angleBias = 0f)
        {
            if (def == null || !TierAllows(sim, def.MinTier, def.MaxTier)) return;
            if (_active.Count >= 256) return;
            Emission e = _pool.Count > 0 ? _pool.Pop() : new Emission();
            e.Def = def; e.OwnerId = ownerId; e.X = x; e.Y = y;
            e.OffX = offX + def.OffsetX; e.OffY = offY + def.OffsetY;
            e.Timer = def.Telegraph * sim.Diff.TelegraphMul;
            e.Burst = 0; e.BaseAngle = def.Angle; e.AngleLocked = false; e.ChildIndex = 0; e.WallInit = false; e.WallGapX = 0f;
            e.AngleBias = angleBias;
            _active.Add(e);
        }

        public void CancelOwner(int ownerId)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].OwnerId != ownerId) continue;
                _pool.Push(_active[i]);
                _active[i] = _active[_active.Count - 1];
                _active.RemoveAt(_active.Count - 1);
            }
        }

        public void Step(GameSim sim, float dt)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Emission e = _active[i];
                bool done = false;
                float ox = e.X, oy = e.Y;
                if (e.OwnerId != 0)
                {
                    Enemy o = sim.FindEnemy(e.OwnerId);
                    if (o == null || o.IsFrozen) { if (o == null) done = true; }
                    else { ox = o.X; oy = o.Y; }
                    if (o != null && (o.IsFrozen || o.StunTime > 0f)) { continue; }   // frozen emitters hold their fire
                }
                if (!done)
                {
                    e.Timer -= dt;
                    int guard = 0;
                    while (e.Timer <= 0f && !done && guard++ < 8)
                    {
                        PatternDef d = e.Def;
                        if (d.Kind == PatternKind.Sequence)
                        {
                            if (d.Children == null || e.ChildIndex >= d.Children.Length) { done = true; break; }
                            Start(sim, d.Children[e.ChildIndex], e.OwnerId, e.X, e.Y, e.OffX - d.OffsetX, e.OffY - d.OffsetY, e.AngleBias);
                            e.ChildIndex++;
                            e.Timer += d.ChildInterval;
                            if (e.ChildIndex >= d.Children.Length) done = true;
                        }
                        else
                        {
                            EmitBurst(sim, e, ox + e.OffX, oy + e.OffY);
                            e.Burst++;
                            e.Timer += MathX.Max(0.02f, d.BurstInterval * (d.Bursts > 6 ? 1f : sim.Diff.FireIntervalMul));
                            if (e.Burst >= d.Bursts) done = true;
                        }
                    }
                }
                if (done)
                {
                    _pool.Push(e);
                    _active[i] = _active[_active.Count - 1];
                    _active.RemoveAt(_active.Count - 1);
                }
            }
        }

        private static int ScaledCount(GameSim sim, PatternDef d, int min)
        {
            if (d.FixedCount) return d.Count;
            return Math.Max(min, MathX.RoundToInt(d.Count * sim.Diff.DensityMul));
        }

        private static float DefaultRadius(BulletShape s)
        {
            switch (s)
            {
                case BulletShape.Needle: return 0.10f;
                case BulletShape.Diamond: return 0.19f;
                case BulletShape.Bubble: return 0.22f;
                case BulletShape.Star: return 0.17f;
                case BulletShape.Ring: return 0.18f;
                default: return 0.14f;
            }
        }

        private void EmitBurst(GameSim sim, Emission e, float x, float y)
        {
            PatternDef d = e.Def;
            float speedMul = sim.Diff.BulletSpeedMul * sim.World.BulletSpeedScale * sim.Rules.BulletSpeedMul;
            float speed = (d.Speed + d.SpeedStep * e.Burst) * speedMul;

            // Resolve the base direction.
            float baseAngle;
            bool reaimEveryBurst = d.Kind == PatternKind.Aimed || d.Kind == PatternKind.Homing;
            if ((d.AimAtPlayer || reaimEveryBurst) && (!e.AngleLocked || reaimEveryBurst))
            {
                Vec2 t = sim.NearestPlayerPosition(x, y);
                e.BaseAngle = MathF.Atan2(t.y - y, t.x - x) + (d.AimAtPlayer && !reaimEveryBurst ? d.Angle - MathX.DownAngle : 0f);
                e.AngleLocked = true;
            }
            baseAngle = e.BaseAngle + e.AngleBias + d.Spin * e.Burst;

            BulletSpawn s = default(BulletSpawn);
            s.x = x; s.y = y; s.speed = speed; s.accel = d.Accel; s.turn = d.Turn;
            s.radius = d.Radius > 0f && d.Radius != 0.14f ? d.Radius : DefaultRadius(d.Shape);
            s.life = d.Life; s.delay = d.Delay; s.releaseSpeed = d.ReleaseSpeed * speedMul; s.delayReaim = d.DelayReaim;
            s.waveAmp = d.WaveAmp; s.waveFreq = d.WaveFreq; s.homing = d.Homing; s.homingTime = d.HomingTime;
            s.shape = d.Shape; s.palette = d.Palette; s.flags = d.Flags; s.bounces = d.Bounces;
            if (d.Bounces > 0) s.flags |= BulletFlags.Bounce;
            if (d.Homing > 0f) s.flags |= BulletFlags.Homing;

            switch (d.Kind)
            {
                case PatternKind.Aimed:
                case PatternKind.Fan:
                case PatternKind.Wave:
                case PatternKind.Homing:
                case PatternKind.Alternating:
                case PatternKind.Curved:
                case PatternKind.Delayed:
                {
                    int n = ScaledCount(sim, d, 1);
                    // Keep aimed fans odd/even parity stable so "stand still" safety does not flip with difficulty.
                    if (!d.FixedCount && d.Count % 2 != n % 2 && n > 1) n++;
                    float spread = n > 1 ? d.Spread : 0f;
                    float half = d.Kind == PatternKind.Alternating && (e.Burst & 1) == 1 && n > 1 ? spread / (n - 1) * 0.5f : 0f;
                    for (int k = 0; k < n; k++)
                    {
                        float f = n > 1 ? (float)k / (n - 1) - 0.5f : 0f;
                        s.angle = baseAngle + f * spread + half;
                        if (d.Kind == PatternKind.Curved) s.turn = d.Turn * ((k & 1) == 0 ? 1f : -1f);
                        if (d.Kind == PatternKind.Wave) s.waveAmp = d.WaveAmp * ((k & 1) == 0 ? 1f : -1f);
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Line:
                {
                    int n = ScaledCount(sim, d, 1);
                    s.angle = baseAngle;
                    for (int k = 0; k < n; k++)
                    {
                        s.speed = speed * (1f + 0.12f * k);
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Ring:
                case PatternKind.ExpandingRing:
                case PatternKind.RotatingFormation:
                {
                    int n = ScaledCount(sim, d, 6);
                    for (int k = 0; k < n; k++)
                    {
                        s.angle = baseAngle + MathX.Tau * k / n;
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Spiral:
                case PatternKind.DoubleSpiral:
                {
                    int arms = Math.Max(1, d.FixedCount ? d.Count : Math.Max(1, MathX.RoundToInt(d.Count * MathX.Lerp(1f, sim.Diff.DensityMul, 0.6f))));
                    for (int k = 0; k < arms; k++)
                    {
                        s.angle = baseAngle + MathX.Tau * k / arms;
                        sim.Bullets.Spawn(ref s);
                        if (d.Kind == PatternKind.DoubleSpiral)
                        {
                            s.angle = e.BaseAngle + e.AngleBias - d.Spin * e.Burst + MathX.Tau * k / arms + MathX.Pi / arms;
                            sim.Bullets.Spawn(ref s);
                        }
                    }
                    break;
                }
                case PatternKind.Cross:
                {
                    int n = Math.Max(2, d.Count);
                    for (int k = 0; k < n; k++)
                    {
                        s.angle = baseAngle + MathX.Tau * k / n;
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Burst:
                {
                    int n = ScaledCount(sim, d, 1);
                    for (int k = 0; k < n; k++)
                    {
                        s.angle = baseAngle + sim.Rng.Range(-0.5f, 0.5f) * d.Spread;
                        s.speed = speed * sim.Rng.Range(0.75f, 1.2f);
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Rain:
                {
                    int n = ScaledCount(sim, d, 1);
                    for (int k = 0; k < n; k++)
                    {
                        s.x = sim.Rng.Range(-Field.HalfW + 0.3f, Field.HalfW - 0.3f);
                        s.y = Field.HalfH + 0.4f;
                        s.angle = MathX.DownAngle + sim.Rng.Range(-0.5f, 0.5f) * d.Spread;
                        s.speed = speed * sim.Rng.Range(0.8f, 1.15f);
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Wall:
                {
                    // A row across the whole field with guaranteed gaps. Successive rows move each gap by a
                    // bounded amount so the opening is always reachable.
                    float gapW = d.GapWidth * sim.Diff.SafeGapMul;
                    int gaps = Math.Max(1, d.Gaps + (sim.Diff.ComplexityTier == 0 ? 1 : 0));
                    float limit = Field.HalfW - gapW * 0.5f - 0.2f;
                    if (!e.WallInit)
                    {
                        e.WallInit = true;
                        e.WallGapX = sim.Rng.Range(-limit, limit);
                    }
                    else
                    {
                        e.WallGapX = MathX.Clamp(e.WallGapX + sim.Rng.Range(-2.2f, 2.2f), -limit, limit);
                    }
                    const float step = 0.52f;
                    s.angle = d.AimAtPlayer ? MathX.DownAngle : d.Angle;
                    float span = Field.Width / gaps;
                    for (float bx = -Field.HalfW + 0.26f; bx <= Field.HalfW - 0.2f; bx += step)
                    {
                        bool inGap = false;
                        for (int g = 0; g < gaps; g++)
                        {
                            float gx = e.WallGapX + g * span;
                            while (gx > Field.HalfW) gx -= Field.Width;
                            if (MathX.Abs(bx - gx) < gapW * 0.5f) { inGap = true; break; }
                        }
                        if (inGap) continue;
                        s.x = bx; s.y = y;
                        sim.Bullets.Spawn(ref s);
                    }
                    break;
                }
                case PatternKind.Laser:
                {
                    float tele = MathX.Max(0.45f, 0.9f * sim.Diff.TelegraphMul);
                    float sweep = d.LaserSweep * ((e.Burst & 1) == 0 ? 1f : -1f);
                    sim.Lasers.Spawn(e.OwnerId, x, y, e.OffX, e.OffY, baseAngle - sweep * d.LaserDuration * 0.5f, sweep,
                        d.LaserWidth, d.LaserLength, tele, d.LaserDuration, d.Palette);
                    break;
                }
            }
        }
    }
}
