using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed partial class GameSim
    {
        /// <summary>
        /// Collects every enemy a ray of the given half-width passes through, nearest first.
        /// Indestructible obstacles are reported as blockers. Returns the number of hits.
        /// </summary>
        public int RayEnemies(float ox, float oy, float angle, float maxLen, float halfWidth, List<RayHit> hits)
        {
            hits.Clear();
            float dx = MathF.Cos(angle), dy = MathF.Sin(angle);
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (!e.Alive || e.Phase < 0.5f) continue;
                bool blocker = (e.Def.Flags & EnemyFlags.Indestructible) != 0;
                if (!blocker && !e.Targetable) continue;
                float rx = e.X - ox, ry = e.Y - oy;
                float t = rx * dx + ry * dy;
                float r = halfWidth + e.Radius;
                if (t < -r || t > maxLen + r) continue;
                float perp = MathX.Abs(rx * dy - ry * dx);
                if (perp > r) continue;
                RayHit h;
                h.enemy = e; h.blocker = blocker;
                h.t = MathX.Max(0f, t - MathF.Sqrt(MathX.Max(0f, r * r - perp * perp)));
                // Insertion sort by distance (lists are tiny).
                int k = hits.Count;
                hits.Add(h);
                while (k > 0 && hits[k - 1].t > h.t) { hits[k] = hits[k - 1]; k--; }
                hits[k] = h;
            }
            return hits.Count;
        }
    }

    // =============================================================================================
    //  6. Solar Lance — sustained golden piercing beam
    // =============================================================================================
    public sealed class SolarLance : BeamWeapon
    {
        protected override BeamType Type => BeamType.SolarLance;
        private float _ringTimer, _flareTimer, _eruptTimer, _celestialTimer;

        private float Width(Player p)
        {
            ModifierSet m = p.Mods;
            return 0.36f * (1f + 0.15f * m[Stat.ExtraProjectiles]) * (1f + 0.2f * m[Stat.SolarRings]) * (m.Has(Stat.SolarEvo) ? 1.8f : 1f);
        }

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            float w = Width(p);
            float dmg = 5f * p.DamageMul * intensity * (m.Has(Stat.SolarEvo) ? 1.5f : 1f);
            bool pierceAll = m.Has(Stat.SolarPierce);
            int focus = m.Int(Stat.SolarFocus);

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; Hitting = false;
            float falloff = 1f;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                Enemy e = h.enemy;
                float d = dmg * falloff;
                if (focus > 0)
                {
                    // Sun Focus: damage climbs while the lance stays on the same target.
                    e.FocusRamp = MathX.Min(1f * focus, e.FocusRamp + 0.05f * focus);
                    e.FocusDecay = 0.4f;
                    d *= 1f + e.FocusRamp;
                }
                sim.DamageEnemy(e, d, p, Element.Solar, ShotSource.Primary);
                Hitting = true;
                if (!pierceAll) falloff *= 0.75f;
            }
            EndT = end;

            // Twin Streams.
            int twin = m.Int(Stat.SolarTwin);
            for (int k = 0; k < twin; k++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = ox + side * (0.45f + 0.45f * k), a = AimNow + side * 0.1f * k;
                    sim.DamageSegment(sx, oy - 0.1f, sx + MathF.Cos(a) * maxLen, oy - 0.1f + MathF.Sin(a) * maxLen, 0.09f, dmg * 0.45f, p, Element.Solar, ShotSource.Primary);
                }
            }

            float tick = 1f / TicksPerSecond;
            // Solar Rings: pulses that ride the beam and strike a wider corridor.
            if (m.Has(Stat.SolarRings))
            {
                _ringTimer -= tick;
                if (_ringTimer <= 0f)
                {
                    _ringTimer = 0.8f;
                    sim.DamageSegment(ox, oy, ox + MathF.Cos(AimNow) * end, oy + MathF.Sin(AimNow) * end, w * 1.1f, 12f * m[Stat.SolarRings] * p.DamageMul, p, Element.Solar, ShotSource.Primary);
                }
            }
            // Impact Flares.
            if (m.Has(Stat.SolarFlare))
            {
                _flareTimer -= tick;
                if (_flareTimer <= 0f && n > 0)
                {
                    _flareTimer = 0.7f;
                    for (int i = 0; i < n && i < 3; i++)
                    {
                        if (Hits[i].blocker || !Hits[i].enemy.Alive) continue;
                        sim.Explode(Hits[i].enemy.X, Hits[i].enemy.Y, 0.9f, 10f * m[Stat.SolarFlare] * p.DamageMul, p, Element.Solar, ShotSource.Primary, 11);
                    }
                }
            }
            // Solar Eruption: prominences lash out at enemies near the beam.
            if (m.Has(Stat.SolarEvo))
            {
                _eruptTimer -= tick;
                if (_eruptTimer <= 0f)
                {
                    _eruptTimer = 0.35f;
                    Enemy best = null; float bestD = 9f; float bx = 0f, by = 0f;
                    float ex = ox + MathF.Cos(AimNow) * end, ey = oy + MathF.Sin(AimNow) * end;
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (!e.Targetable || !e.OnScreen) continue;
                        float d2 = MathX.DistSqPointSegment(e.X, e.Y, ox, oy, ex, ey);
                        float rr = w * 0.5f + e.Radius;
                        if (d2 <= rr * rr || d2 > bestD) continue;
                        bestD = d2; best = e;
                        float t = MathX.ClosestTOnSegment(e.X, e.Y, ox, oy, ex, ey);
                        bx = ox + (ex - ox) * t; by = oy + (ey - oy) * t;
                    }
                    if (best != null)
                    {
                        sim.AddArc(bx, by, best.X, best.Y, 2, 0.2f);
                        sim.ApplyBurn(best, 6f * p.DamageMul, 2.5f, p);
                        sim.DamageEnemy(best, 14f * p.DamageMul, p, Element.Solar | Element.Fire, ShotSource.Primary);
                    }
                }
            }
            // Celestial Orange Cannon (Zen + Solar Lance): a charged meter makes the lance spit celestial oranges.
            if (m.Has(Stat.SynCelestial) && p.Zen >= 50f)
            {
                _celestialTimer -= tick;
                if (_celestialTimer <= 0f)
                {
                    _celestialTimer = 0.9f;
                    PlayerShot s = NewShot(p, ShotSource.Synergy, ShotKind.CelestialOrange, ox, oy, AimNow, 12f, 30f * p.DamageMul, Element.Solar | Element.Zen);
                    s.radius = 0.4f; s.flags = ShotFlags.PierceAll | ShotFlags.AbsorbBullets; s.param = 20f; s.life = 1.6f; s.blast = 0f;
                    sim.Shots.Spawn(ref s);
                    sim.NoteSynergy(p, Stat.SynCelestial, "syn_celestial");
                }
            }
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            int flags = (m.Has(Stat.SolarRings) ? 2 : 0) | (m.Has(Stat.SolarFlare) ? 4 : 0);
            MainView(p, Width(p), flags);
            if (Stage == BeamStage.Charge) return;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            int twin = m.Int(Stat.SolarTwin);
            int slot = 1;
            for (int k = 0; k < twin; k++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = ox + side * (0.45f + 0.45f * k), a = AimNow + side * 0.1f * k;
                    p.AddBeam(Type, Stage, sx, oy - 0.1f, sx + MathF.Cos(a) * maxLen, oy - 0.1f + MathF.Sin(a) * maxLen, 0.18f, Intensity, StageTime, p.WeaponLevel, false, slot++, 8 | ViewFlags(p));
                }
            }
        }
    }

    // =============================================================================================
    //  7. Arc Lightning — auto-targeting chain lightning
    // =============================================================================================
    public sealed class ArcLightning : BeamWeapon
    {
        protected override BeamType Type => BeamType.ArcLightning;
        protected override float TicksPerSecond => 5f;
        protected override float ChargeTime => 0.12f;
        private Enemy _target, _target2;
        private float _ballTimer = 2f, _netTimer;
        private int _strikes;

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            bool evo = m.Has(Stat.ArcEvo);
            int chains = evo ? 10 : 2 + 2 * m.Int(Stat.ArcChain);
            float range = evo ? 3.6f : 2.7f;
            float falloff = evo ? 0.8f : 0.68f;
            float dmg = 9f * p.DamageMul * intensity;

            // Acquire the nearest target in the forward arc.
            _target = Pick(sim, p, null);
            _target2 = m.Has(Stat.ArcFork) ? Pick(sim, p, _target) : null;
            Hitting = _target != null;
            if (_target == null) { EndT = 2.2f; return; }

            _strikes++;
            int over = m.Int(Stat.ArcOvercharge);
            bool bolt = over > 0 && _strikes % (5 - over) == 0;
            Strike(sim, p, ox, oy, _target, dmg, chains, range, falloff, bolt);
            if (_target2 != null && _target2.Alive) Strike(sim, p, ox, oy, _target2, dmg * 0.6f, chains / 2, range, falloff, false);
            if (m.Has(Stat.ArcFork) && m.Int(Stat.ArcFork) >= 2)
            {
                Enemy third = Pick(sim, p, _target, _target2);
                if (third != null) Strike(sim, p, ox, oy, third, dmg * 0.45f, chains / 2, range, falloff, false);
            }

            float tick = 1f / TicksPerSecond;
            if (m.Has(Stat.ArcBall))
            {
                _ballTimer -= tick;
                if (_ballTimer <= 0f)
                {
                    _ballTimer = 4f / m[Stat.ArcBall];
                    PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.BallLightning, ox, oy, MathX.UpAngle, 3.2f, 6f * p.DamageMul, Element.Lightning);
                    s.radius = 0.5f; s.life = 4f; s.flags = ShotFlags.PierceAll | ShotFlags.Shock | ShotFlags.NoCrit; s.weaponTag = Tag;
                    sim.Shots.Spawn(ref s);
                }
            }
            if (evo)
            {
                // Storm Network: every shocked enemy is wired into a damaging web.
                _netTimer -= tick;
                if (_netTimer <= 0f)
                {
                    _netTimer = 0.5f;
                    Enemy prev = null;
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (!e.Targetable || !e.IsShocked || !e.OnScreen) continue;
                        if (prev != null) sim.AddArc(prev.X, prev.Y, e.X, e.Y, 0, 0.3f);
                        sim.DamageEnemy(e, 6f * p.DamageMul, p, Element.Lightning, ShotSource.Primary, false, true);
                        if (e.Alive) prev = e;
                    }
                }
            }
        }

        private void Strike(GameSim sim, Player p, float ox, float oy, Enemy t, float dmg, int chains, float range, float falloff, bool bolt)
        {
            ModifierSet m = p.Mods;
            bool wasShocked = t.IsShocked;
            float tx = t.X, ty = t.Y;
            if (bolt)
            {
                sim.Explode(tx, ty, 1.2f, dmg * 2f, p, Element.Lightning, ShotSource.Primary, 3);
                sim.Stun(t, 0.5f);
            }
            sim.ChainLightning(p, ox, oy, t, dmg * (bolt ? 1.5f : 1f), chains, range, falloff, ShotSource.Primary);
            if (wasShocked && m.Has(Stat.ArcStatic))
            {
                // Static Field: sparks leap from charged targets to anything beside them.
                sim.Explode(tx, ty, 1.2f, 3f * m[Stat.ArcStatic] * p.DamageMul, p, Element.Lightning, ShotSource.Primary, 12, false);
            }
        }

        private Enemy Pick(GameSim sim, Player p, Enemy exclude, Enemy exclude2 = null)
        {
            Enemy best = null; float bestD = 9.5f * 9.5f;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Targetable || !e.OnScreen || e == exclude || e == exclude2) continue;
                float dx = e.X - p.X, dy = e.Y - p.Y;
                if (dy < -1f) continue;                                   // forward hemisphere only
                float d = dx * dx * 1.6f + dy * dy;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            float ox = p.X, oy = MuzzleY(p);
            int flags = ViewFlags(p);
            if (Stage == BeamStage.Charge) { p.AddBeam(Type, Stage, ox, oy, ox, oy + 0.01f, 0.3f, MathX.Clamp01(StageTime / ChargeTime), StageTime, p.WeaponLevel, false, 0, flags); return; }
            if (_target != null && _target.Alive)
                p.AddBeam(Type, Stage, ox, oy, _target.X, _target.Y, 0.3f, Intensity, StageTime, p.WeaponLevel, true, 0, flags);
            else
                p.AddBeam(Type, Stage, ox, oy, ox, oy + 2.2f, 0.3f, Intensity * 0.6f, StageTime, p.WeaponLevel, false, 0, flags | 16);
            if (_target2 != null && _target2.Alive)
                p.AddBeam(Type, Stage, ox, oy, _target2.X, _target2.Y, 0.24f, Intensity, StageTime, p.WeaponLevel, true, 1, flags);
        }
    }

    // =============================================================================================
    //  8. Mystic Void — gravity beam
    // =============================================================================================
    public sealed class MysticVoid : BeamWeapon
    {
        protected override BeamType Type => BeamType.MysticVoid;
        private float _orbTimer = 2f;
        private float _endX, _endY;

        private float Width(Player p) => 0.42f * (1f + 0.15f * p.Mods[Stat.ExtraProjectiles]) * (1f + 0.35f * p.Mods[Stat.VoidRift]);

        protected override void Sustain(GameSim sim, Player p, float dt)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float ex = ox + MathF.Cos(AimNow) * EndT, ey = oy + MathF.Sin(AimNow) * EndT;
            float pullW = 1.6f + 0.8f * m[Stat.VoidPull];
            float pullSpeed = 1.5f + 1.2f * m[Stat.VoidPull];
            // Drag enemies towards the beam's centre line.
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Targetable || !e.OnScreen) continue;
                float t = MathX.ClosestTOnSegment(e.X, e.Y, ox, oy, ex, ey);
                float cx = ox + (ex - ox) * t, cy = oy + (ey - oy) * t;
                float d2 = MathX.Sqr(e.X - cx) + MathX.Sqr(e.Y - cy);
                if (d2 > MathX.Sqr(pullW + e.Radius)) continue;
                sim.PullEnemy(e, cx, e.Y, pullSpeed, dt);
            }
            int rift = m.Int(Stat.VoidRift);
            if (rift > 0)
            {
                // Rift Edge: hostile bullets crossing the beam are slowed, then erased outright.
                float hw = Width(p) * 0.5f;
                if (rift >= 2) { int n = sim.Bullets.ClearSegment(ox, oy, ex, ey, hw, 2); if (n > 0) sim.Stats.BulletsPurified += n; }
                else if ((sim.Frame & 3) == 0) SlowAlong(sim, ox, oy, ex, ey, hw + 0.3f);
            }
        }

        private static void SlowAlong(GameSim sim, float ax, float ay, float bx, float by, float hw)
        {
            EnemyBullet[] items = sim.Bullets.Items;
            for (int i = 0; i < sim.Bullets.Count; i++)
            {
                ref EnemyBullet b = ref items[i];
                float r = hw + b.radius;
                if (MathX.DistSqPointSegment(b.x, b.y, ax, ay, bx, by) <= r * r && b.slow < 0.6f) b.slow = 0.6f;
            }
        }

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            float w = Width(p);
            float dmg = 3.8f * p.DamageMul * intensity;
            bool evo = m.Has(Stat.VoidEvo);
            float dx = MathF.Cos(AimNow), dy = MathF.Sin(AimNow);

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; Hitting = false;
            Enemy first = null;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                Enemy e = h.enemy;
                if (first == null) first = e;
                float d = dmg;
                if (m.Has(Stat.VoidPull))
                {
                    // Event Horizon: bonus damage at the very centre of the beam.
                    float perp = MathX.Abs((e.X - ox) * dy - (e.Y - oy) * dx);
                    if (perp < 0.25f + e.Radius * 0.5f) d *= 1f + 0.25f * m[Stat.VoidPull];
                }
                sim.ApplyChill(e, 0.02f, p, false);
                sim.DamageEnemy(e, d, p, Element.Gravity, ShotSource.Primary);
                Hitting = true;
            }
            // The singularity caps the beam: it ends at the first large target or two thirds up the field.
            if (evo)
            {
                float capT = first != null ? MathX.Min(end, Hits[0].t + 0.4f) : MathX.Min(end, 8f);
                end = MathX.Min(end, capT + 0.2f);
            }
            EndT = end;
            _endX = ox + dx * end; _endY = oy + dy * end;

            int helix = m.Int(Stat.VoidHelix);
            if (helix > 0)
            {
                // Helix Strands widen the corridor.
                float nx = -dy, ny = dx;
                for (int side = -1; side <= 1; side += 2)
                {
                    float sx = ox + nx * side * 0.5f, sy = oy + ny * side * 0.5f;
                    sim.DamageSegment(sx, sy, sx + dx * end, sy + dy * end, 0.16f, dmg * 0.4f * helix, p, Element.Gravity, ShotSource.Primary);
                }
            }

            float tick = 1f / TicksPerSecond;
            if (m.Has(Stat.VoidOrbs))
            {
                _orbTimer -= tick;
                if (_orbTimer <= 0f && sim.Zones.CountOf(ZoneKind.VoidOrb) < 4)
                {
                    _orbTimer = 3.5f - 0.75f * m[Stat.VoidOrbs];
                    float px = first != null ? first.X : ox + dx * MathX.Min(end, 6f);
                    float py = first != null ? first.Y : oy + dy * MathX.Min(end, 6f);
                    Zone z = sim.Zones.Spawn(ZoneKind.VoidOrb, px, py, 0.8f, 0f, 2.5f, 4f * p.DamageMul, p.Index);
                    if (z != null) { z.Flags = 2; z.Param = 12f * p.DamageMul; }
                }
            }
            if (evo)
            {
                // Singularity: one sustained well rides the end of the beam while it fires.
                Zone well = null;
                for (int i = 0; i < sim.Zones.Items.Count; i++)
                {
                    Zone z = sim.Zones.Items[i];
                    if (z.Kind == ZoneKind.Singularity && z.Owner == p.Index && (z.Flags & 8) != 0) { well = z; break; }
                }
                if (well == null)
                {
                    well = sim.Zones.Spawn(ZoneKind.Singularity, _endX, _endY, 1.1f, 0f, 0.6f, 8f * p.DamageMul, p.Index);
                    if (well != null) { well.Flags = 1 | 8; well.Param = 60f * p.DamageMul; }
                }
                else
                {
                    well.X = MathX.Lerp(well.X, _endX, 0.25f); well.Y = MathX.Lerp(well.Y, _endY, 0.25f);
                    well.Duration = well.Age + 0.5f;     // kept alive while the beam holds
                    well.Strength = 8f * p.DamageMul;
                }
            }
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            int flags = (m.Has(Stat.VoidHelix) ? 4 : 0) | (m.Has(Stat.VoidRift) ? 2 : 0);
            MainView(p, Width(p), flags);
        }
    }

    // =============================================================================================
    //  9. Frost Ray — chilling, freezing beam
    // =============================================================================================
    public sealed class FrostRay : BeamWeapon
    {
        protected override BeamType Type => BeamType.FrostRay;
        private float _fieldTimer = 1f, _crystalTimer = 0.6f;

        private float Width(Player p) => 0.36f * (1f + 0.15f * p.Mods[Stat.ExtraProjectiles]) * (1f + 0.3f * p.Mods[Stat.FrostWide]);

        protected override void Sustain(GameSim sim, Player p, float dt)
        {
            int aura = p.Mods.Int(Stat.FrostAura);
            if (aura > 0 && (sim.Frame & 1) == 0) sim.Bullets.SlowCircle(p.X, p.Y, 1.3f + 0.4f * aura, 0.45f);
        }

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            float w = Width(p);
            bool evo = m.Has(Stat.FrostEvo);
            float dmg = 3.8f * p.DamageMul * intensity;
            float chill = (evo ? 0.3f : 0.075f) * intensity;

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; Hitting = false;
            Enemy first = null;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                Enemy e = h.enemy;
                if (first == null) first = e;
                sim.ApplyChill(e, chill, p, true);
                sim.DamageEnemy(e, dmg, p, Element.Frost, ShotSource.Primary);
                Hitting = true;
            }
            EndT = end;

            float tick = 1f / TicksPerSecond;
            int wide = m.Int(Stat.FrostWide);
            if (wide > 0)
            {
                _fieldTimer -= tick;
                if (_fieldTimer <= 0f && sim.Zones.CountOf(ZoneKind.FrostField) < 4)
                {
                    _fieldTimer = 2f;
                    float px = first != null ? first.X : ox + MathF.Cos(AimNow) * 6f;
                    float py = first != null ? first.Y : oy + MathF.Sin(AimNow) * 6f;
                    Zone z = sim.Zones.Spawn(ZoneKind.FrostField, px, py, 1.25f, 0f, 2.5f, 3f * p.DamageMul, p.Index);
                    if (z != null) { z.Flags = wide >= 2 ? 1 : 0; z.Vy = -sim.World.ScrollSpeed * 0.3f; }
                }
            }
            int crystal = m.Int(Stat.FrostCrystal);
            if (crystal > 0)
            {
                _crystalTimer -= tick;
                if (_crystalTimer <= 0f)
                {
                    _crystalTimer = 1.2f / crystal;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.IceCrystal, ox + side * 0.5f, oy - 0.1f, AimNow + side * 0.07f, 15f, 16f * p.DamageMul, Element.Frost);
                        s.flags = ShotFlags.Chill; s.status = 0.3f; s.pierce = 1; s.life = 1.1f; s.weaponTag = Tag;
                        sim.Shots.Spawn(ref s);
                    }
                }
            }
        }

        public override void OnKill(GameSim sim, Player p, Enemy e)
        {
            if (!p.Mods.Has(Stat.FrostEvo) || !e.IsFrozen) return;
            // Absolute Glacier: a frozen enemy that breaks flash-freezes its neighbours.
            sim.Events.Add(SimEventType.Shatter, e.X, e.Y, 1.6f);
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy o = sim.Enemies[i];
                if (o == e || !o.Targetable) continue;
                if (MathX.Sqr(o.X - e.X) + MathX.Sqr(o.Y - e.Y) > 1.6f * 1.6f) continue;
                sim.Freeze(o, 1.2f);
                sim.DamageEnemy(o, 10f * p.DamageMul, p, Element.Frost, ShotSource.Primary, false, true);
            }
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            MainView(p, Width(p), p.Mods.Has(Stat.FrostWide) ? 2 : 0);
        }
    }

    // =============================================================================================
    //  10. Verdant Pulse — pulsing, life-stealing nature beam
    // =============================================================================================
    public sealed class VerdantPulse : BeamWeapon
    {
        protected override BeamType Type => BeamType.VerdantPulse;
        private float _cycle;
        private bool _pulseOn;
        private int _pulses;
        private float _pulseGlow;

        private float Width(Player p) => 0.4f * (1f + 0.15f * p.Mods[Stat.ExtraProjectiles]) * (1f + 0.35f * p.Mods[Stat.VerdantHelix]);

        protected override void Sustain(GameSim sim, Player p, float dt)
        {
            ModifierSet m = p.Mods;
            float period = 0.52f * MathF.Pow(0.82f, m[Stat.VerdantTempo]) / MathX.Max(0.2f, p.FireRateMul * RateBoost(p));
            _cycle += dt;
            if (_pulseGlow > 0f) _pulseGlow -= dt;
            if (_cycle >= period)
            {
                _cycle -= period;
                Pulse(sim, p);
            }
            _pulseOn = _cycle < period * 0.58f;
        }

        private void Pulse(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            _pulses++;
            _pulseGlow = 0.18f;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            float w = Width(p);
            float dmg = 18f * p.DamageMul * Intensity * (1f + 0.6f * m[Stat.VerdantHelix]);
            bool evo = m.Has(Stat.VerdantEvo);

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; int hit = 0; Hitting = false;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                bool wasAlive = h.enemy.Alive;
                sim.DamageEnemy(h.enemy, dmg, p, Element.Nature, ShotSource.Primary);
                if (wasAlive && !h.enemy.Alive && m.Has(Stat.VerdantLeech) && sim.Rng.NextFloat() < 0.06f * m[Stat.VerdantLeech])
                    sim.Pickups.Spawn(PickupKind.ShieldCell, h.enemy.X, h.enemy.Y, 1, 0f, 1.2f);
                hit++; Hitting = true;
            }
            EndT = end;
            if (hit > 0)
            {
                // Energy steal: every pulse that connects feeds the shields and the Zen meter.
                sim.RestoreShieldEnergy(p, 0.02f * (1f + m[Stat.VerdantLeech]));
                sim.AddZen(p, 0.15f);
            }

            int seeds = 2 * m.Int(Stat.VerdantSeeds);
            for (int i = 0; i < seeds; i++)
            {
                float f = (float)i / Math.Max(1, seeds - 1) - 0.5f;
                PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.Seed, ox + f * 0.6f, oy - 0.2f, AimNow + f * 1.6f, 8f, 6f * p.DamageMul, Element.Nature);
                s.homing = 5f; s.life = 1.8f; s.accel = 6f; s.radius = 0.12f; s.weaponTag = Tag;
                sim.Shots.Spawn(ref s);
            }
            if (evo)
            {
                // World Tree: roots spread the pulse to everything near the trunk.
                float ex = ox + MathF.Cos(AimNow) * end, ey = oy + MathF.Sin(AimNow) * end;
                int roots = 0;
                for (int i = 0; i < sim.Enemies.Count && roots < 8; i++)
                {
                    Enemy e = sim.Enemies[i];
                    if (!e.Targetable || !e.OnScreen) continue;
                    float d2 = MathX.DistSqPointSegment(e.X, e.Y, ox, oy, ex, ey);
                    float rr = w * 0.5f + e.Radius;
                    if (d2 <= rr * rr || d2 > 2.5f * 2.5f) continue;
                    float t = MathX.ClosestTOnSegment(e.X, e.Y, ox, oy, ex, ey);
                    sim.AddArc(ox + (ex - ox) * t, oy + (ey - oy) * t, e.X, e.Y, 7, 0.2f);
                    sim.DamageEnemy(e, dmg * 0.5f, p, Element.Nature, ShotSource.Primary, false);
                    roots++;
                }
                if (_pulses % 12 == 0) sim.RestoreShield(p, 1);
            }
        }

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            if (!p.Mods.Has(Stat.VerdantEvo)) return;
            // World Tree keeps a gentle continuous beam between pulses.
            float ox = p.X, oy = MuzzleY(p);
            sim.DamageSegment(ox, oy, ox + MathF.Cos(AimNow) * EndT, oy + MathF.Sin(AimNow) * EndT, Width(p) * 0.5f, 2f * p.DamageMul * intensity, p, Element.Nature, ShotSource.Primary);
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            int flags = (m.Has(Stat.VerdantHelix) ? 4 : 0) | (_pulseGlow > 0f ? 32 : 0);
            bool evo = m.Has(Stat.VerdantEvo);
            float save = Intensity;
            // The beam visibly breathes: bright while a pulse is travelling, dim between pulses.
            if (Stage != BeamStage.Charge) Intensity *= _pulseOn ? 1f : (evo ? 0.55f : 0.22f);
            MainView(p, Width(p), flags);
            Intensity = save;
        }
    }

    // =============================================================================================
    //  11. Phoenix Inferno — short-range flame beam with burning
    // =============================================================================================
    public sealed class PhoenixInferno : BeamWeapon
    {
        protected override BeamType Type => BeamType.PhoenixInferno;
        private float _blastTimer = 0.5f, _emberTimer, _waveTimer = 3f, _wingPhase;
        private const float Range = 9.5f;

        private float Width(Player p) => 0.5f * (1f + 0.15f * p.Mods[Stat.ExtraProjectiles]);

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MathX.Min(Range, MaxLength(oy, AimNow));
            float w = Width(p);
            bool evo = m.Has(Stat.PhoenixEvo);
            // Rising Heat: the fire grows hotter the longer the pilot keeps calm and keeps firing.
            float heat = m.Has(Stat.PhoenixHeat) ? MathX.Min(0.4f * m[Stat.PhoenixHeat], p.FireHeldTime * 0.08f * m[Stat.PhoenixHeat]) : 0f;
            float dmg = 4f * p.DamageMul * intensity * (1f + heat) * (evo ? 1.3f : 1f);
            float burn = 5f * p.DamageMul * (1f + heat);
            float dx = MathF.Cos(AimNow), dy = MathF.Sin(AimNow);

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; Hitting = false;
            Enemy first = null;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                if (first == null) first = h.enemy;
                sim.ApplyBurn(h.enemy, burn, 3f, p);
                sim.DamageEnemy(h.enemy, dmg, p, Element.Fire, ShotSource.Primary);
                Hitting = true;
            }
            EndT = end;
            float tick = 1f / TicksPerSecond;
            _wingPhase += tick * 3f;

            int wings = m.Int(Stat.PhoenixWings);
            if (wings > 0)
            {
                float sway = MathF.Sin(_wingPhase) * 0.1f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float a = AimNow + side * (0.32f + sway);
                    sim.DamageSegment(ox, oy, ox + MathF.Cos(a) * 5f, oy + MathF.Sin(a) * 5f, 0.2f, dmg * 0.45f * wings, p, Element.Fire, ShotSource.Primary);
                }
            }
            int blast = m.Int(Stat.PhoenixBlast);
            if (blast > 0)
            {
                _blastTimer -= tick;
                if (_blastTimer <= 0f)
                {
                    _blastTimer = 0.8f - 0.15f * blast;
                    float bx = first != null ? first.X : ox + dx * end, by = first != null ? first.Y : oy + dy * end;
                    sim.Explode(bx, by, 1.0f, 14f * blast * p.DamageMul, p, Element.Fire | Element.Blast, ShotSource.Primary, 1);
                }
            }
            int ember = m.Int(Stat.PhoenixEmber);
            if (ember > 0)
            {
                _emberTimer -= tick;
                while (_emberTimer <= 0f)
                {
                    _emberTimer += 0.14f / ember;
                    float t = sim.Rng.Range(0.15f, 1f) * end;
                    float side = sim.Rng.Sign();
                    PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.Ember, ox + dx * t, oy + dy * t, AimNow + side * sim.Rng.Range(0.5f, 1.3f), 7f, 4f * p.DamageMul, Element.Fire);
                    s.flags = ShotFlags.Burn | ShotFlags.NoCrit; s.status = burn * 0.6f; s.life = 0.55f; s.radius = 0.1f; s.weaponTag = Tag;
                    sim.Shots.Spawn(ref s);
                }
            }
            if (evo)
            {
                _waveTimer -= tick;
                if (_waveTimer <= 0f)
                {
                    _waveTimer = 3f;
                    // Phoenix Form: a firebird tears up the screen.
                    PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.PhoenixWave, ox, oy + 0.5f, AimNow, 9f, 40f * p.DamageMul, Element.Fire);
                    s.radius = 1.1f; s.flags = ShotFlags.PierceAll | ShotFlags.Burn; s.status = 10f * p.DamageMul; s.life = 2.2f; s.weaponTag = Tag;
                    sim.Shots.Spawn(ref s);
                    sim.Events.Add(SimEventType.WeaponEvolved, ox, oy, 1f, 0f, p.Index, 5);
                }
            }
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            MainView(p, Width(p), m.Has(Stat.PhoenixBlast) ? 2 : 0);
            if (Stage == BeamStage.Charge) return;
            int wings = m.Int(Stat.PhoenixWings);
            if (wings <= 0) return;
            float ox = p.X, oy = MuzzleY(p);
            float sway = MathF.Sin(_wingPhase) * 0.1f;
            int slot = 1;
            for (int side = -1; side <= 1; side += 2)
            {
                float a = AimNow + side * (0.32f + sway);
                p.AddBeam(Type, Stage, ox, oy, ox + MathF.Cos(a) * 5f, oy + MathF.Sin(a) * 5f, 0.3f, Intensity * 0.85f, StageTime, p.WeaponLevel, false, slot++, 8 | ViewFlags(p));
            }
        }
    }

    // =============================================================================================
    //  12. Prism Needle — precise single-target beam that refracts
    // =============================================================================================
    public sealed class PrismNeedle : BeamWeapon
    {
        protected override BeamType Type => BeamType.PrismNeedle;
        protected override float ChargeTime => 0.14f;
        private float _pulseTimer = 0.5f;
        private int _colour;
        private float _colourTimer;
        private readonly List<BeamView> _refracted = new List<BeamView>(12);
        private readonly List<RayHit> _hits2 = new List<RayHit>(16);

        private float Width(Player p) => 0.14f * (1f + 0.15f * p.Mods[Stat.ExtraProjectiles]);

        protected override void BeamTick(GameSim sim, Player p, float intensity)
        {
            ModifierSet m = p.Mods;
            float ox = p.X, oy = MuzzleY(p);
            float maxLen = MaxLength(oy, AimNow);
            float w = Width(p);
            float dmg = 6.2f * p.DamageMul * intensity;
            int through = m.Int(Stat.PrismThrough);
            bool evo = m.Has(Stat.PrismEvo);
            int refract = m.Int(Stat.PrismRefract) + (evo ? 1 : 0);     // Kaleidoscope always refracts, even without the Refraction card
            float tick = 1f / TicksPerSecond;
            _refracted.Clear();

            // Spectrum: the needle cycles colour, each adding its own status.
            int spectrum = m.Int(Stat.PrismSpectrum);
            if (spectrum > 0) { _colourTimer += tick; if (_colourTimer >= 1f) { _colourTimer = 0f; _colour = (_colour + 1) % 3; } }

            bool pulse = false;
            if (m.Has(Stat.PrismPulse))
            {
                _pulseTimer -= tick;
                if (_pulseTimer <= 0f) { _pulseTimer = 0.5f; pulse = true; }
            }

            int n = sim.RayEnemies(ox, oy, AimNow, maxLen, w * 0.5f, Hits);
            float end = maxLen; Hitting = false;
            int struck = 0;
            for (int i = 0; i < n; i++)
            {
                RayHit h = Hits[i];
                if (h.blocker) { end = h.t; Hitting = true; break; }
                Enemy e = h.enemy;
                float ex = e.X, ey = e.Y;
                ApplySpectrum(sim, p, e, spectrum);
                sim.DamageEnemy(e, dmg, p, Element.Prism, ShotSource.Primary);
                if (pulse && e.Alive) sim.DamageEnemy(e, 24f * m[Stat.PrismPulse] * p.DamageMul, p, Element.Prism, ShotSource.Primary, false);
                Hitting = true;
                if (refract > 0) Refract(sim, p, e, ex, ey, AimNow, dmg * (evo ? 0.7f : 0.45f), refract, evo ? 2 : 1);
                struck++;
                if (struck > through) { end = h.t + 0.1f; break; }
            }
            EndT = end;
        }

        private void ApplySpectrum(GameSim sim, Player p, Enemy e, int spectrum)
        {
            if (spectrum <= 0) return;
            for (int k = 0; k < spectrum && k < 2; k++)
            {
                int c = (_colour + k) % 3;
                if (c == 0) sim.ApplyBurn(e, 4f * p.DamageMul, 2f, p);
                else if (c == 1) sim.ApplyChill(e, 0.1f, p, true);
                else sim.ApplyShock(e, 1.5f);
            }
        }

        /// <summary>Secondary beams fan out from the struck enemy; Kaleidoscope lets them refract once more.</summary>
        private void Refract(GameSim sim, Player p, Enemy from, float fx, float fy, float baseAngle, float dmg, int stacks, int depth)
        {
            for (int k = 0; k < stacks; k++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float a = baseAngle + side * (0.6f + 0.6f * k);
                    const float len = 4f;
                    int n = sim.RayEnemies(fx, fy, a, len, 0.06f, _hits2);
                    float end = len; Enemy hit = null;
                    for (int i = 0; i < n; i++)
                    {
                        if (_hits2[i].enemy == from) continue;
                        if (_hits2[i].blocker) { end = _hits2[i].t; break; }
                        hit = _hits2[i].enemy; end = _hits2[i].t + 0.1f; break;
                    }
                    if (_refracted.Count < 10)
                    {
                        BeamView v;
                        v.type = Type; v.stage = Stage; v.x0 = fx; v.y0 = fy; v.x1 = fx + MathF.Cos(a) * end; v.y1 = fy + MathF.Sin(a) * end;
                        v.width = 0.09f; v.intensity = Intensity * 0.85f; v.stageTime = StageTime; v.level = p.WeaponLevel; v.hitting = hit != null;
                        v.slot = 1 + _refracted.Count; v.flags = 8 | ViewFlags(p);
                        _refracted.Add(v);
                    }
                    if (hit == null) continue;
                    float hx = hit.X, hy = hit.Y;
                    sim.DamageEnemy(hit, dmg, p, Element.Prism, ShotSource.Primary);
                    if (depth > 1) Refract(sim, p, hit, hx, hy, a, dmg * 0.7f, 1, depth - 1);
                }
            }
        }

        protected override void EmitViews(GameSim sim, Player p)
        {
            int flags = (p.Mods.Has(Stat.PrismSpectrum) ? 2 : 0) | (_colour << 8);
            MainView(p, Width(p), flags);
            if (Stage == BeamStage.Charge || Stage == BeamStage.Dissipate) return;
            for (int i = 0; i < _refracted.Count; i++)
            {
                BeamView v = _refracted[i];
                p.AddBeam(v.type, Stage, v.x0, v.y0, v.x1, v.y1, v.width, Intensity * 0.85f, StageTime, v.level, v.hitting, v.slot, v.flags);
            }
        }
    }
}
