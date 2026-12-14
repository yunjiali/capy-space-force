using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    // =============================================================================================
    //  1. Homing Missiles
    // =============================================================================================
    public sealed class HomingMissiles : SecondaryWeapon
    {
        private int _salvos;

        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            Cooldown -= dt;
            if (!enabled || Cooldown > 0f || sim.CountTargetableEnemies() == 0) return;
            ModifierSet m = p.Mods;
            Cooldown = 1.6f / RateBoost(p);
            _salvos++;
            bool meteor = m.Has(Stat.SynMeteor);
            int n = 2 + 2 * m.Int(Stat.MissileSalvo);
            float dmg = Dmg(p, 12f) * (1f + 0.25f * m[Stat.MissileWarhead]) * (meteor ? 1.3f : 1f);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / Math.Max(1, n - 1) - 0.5f;
                PlayerShot s = NewShot(p, ShotSource.Secondary, meteor ? ShotKind.Meteor : ShotKind.Missile, p.X + f * 0.8f, p.Y - 0.1f, MathX.UpAngle + f * 2.2f, 6f, dmg, meteor ? Element.Missile | Element.Fire : Element.Missile);
                s.homing = 4.5f; s.accel = 14f; s.life = 2.6f; s.radius = 0.14f;
                s.blast = 0.6f * (1f + 0.35f * m[Stat.MissileWarhead]) * (meteor ? 1.4f : 1f);
                s.flags = ShotFlags.Notify | ShotFlags.NoCrit | (meteor ? ShotFlags.Burn : ShotFlags.None);
                s.status = meteor ? 5f * p.DamageMul : 0f;
                s.weaponTag = Tag;
                sim.Shots.Spawn(ref s);
            }
            if (meteor && _salvos % 3 == 0)
            {
                // Meteor Barrage: a big one falls from orbit on a random target.
                Enemy t = RandomEnemy(sim);
                if (t != null)
                {
                    sim.AddArc(t.X + 1.5f, Field.HalfH, t.X, t.Y, 6, 0.25f);
                    sim.Explode(t.X, t.Y, 1.6f, Dmg(p, 40f), p, Element.Fire | Element.Blast, ShotSource.Synergy, 1);
                    BurnGround(sim, p, t.X, t.Y);
                    sim.NoteSynergy(p, Stat.SynMeteor, "syn_meteor");
                }
            }
        }

        private static Enemy RandomEnemy(GameSim sim)
        {
            Enemy pick = null; int seen = 0;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Targetable || !e.OnScreen) continue;
                seen++;
                if (sim.Rng.NextInt(seen) == 0) pick = e;
            }
            return pick;
        }

        private static void BurnGround(GameSim sim, Player p, float x, float y)
        {
            if (sim.Zones.CountOf(ZoneKind.BurnGround) >= 5) return;
            Zone z = sim.Zones.Spawn(ZoneKind.BurnGround, x, y, 0.9f, 0f, 2.5f, 2.5f * p.DamageMul, p.Index);
            if (z != null) z.Vy = -sim.World.ScrollSpeed * 0.3f;
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey)
        {
            if (s.kind == ShotKind.Meteor && sim.Rng.NextFloat() < 0.4f) { BurnGround(sim, p, ex, ey); sim.NoteSynergy(p, Stat.SynMeteor, "syn_meteor"); }
            if (s.kind == ShotKind.MicroMissile || !p.Mods.Has(Stat.MissileSwarm)) return;
            for (int i = 0; i < 3; i++)
            {
                PlayerShot c = NewShot(p, ShotSource.Secondary, ShotKind.MicroMissile, ex, ey, MathX.Tau * i / 3f + s.age, 7f, s.damage * 0.35f, Element.Missile);
                c.homing = 6f; c.accel = 10f; c.life = 1.4f; c.radius = 0.1f; c.blast = 0.35f; c.flags = ShotFlags.NoCrit; c.weaponTag = Tag;
                int idx = sim.Shots.Spawn(ref c);
                if (idx >= 0) sim.Shots.Items[idx].lastHitId = e.Id;
            }
        }
    }

    // =============================================================================================
    //  2. Orbiting Energy Blades
    // =============================================================================================
    public sealed class OrbitingBlades : SecondaryWeapon
    {
        private float _angle;
        private readonly List<Enemy> _near = new List<Enemy>(16);

        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            ModifierSet m = p.Mods;
            int count = 2 + m.Int(Stat.BladeCount);
            float reach = 1f + 0.3f * m[Stat.BladeReach];
            bool sing = m.Has(Stat.SynSingularityBlades);
            float radius = 1.3f * reach * (sing ? 1f + 0.25f * MathF.Sin(sim.Time * 2.2f) : 1f);
            _angle += 3.2f * (1f + 0.25f * m[Stat.BladeReach]) * RateBoost(p) * dt;
            float dmg = Dmg(p, 8f);
            for (int i = 0; i < count; i++)
            {
                float a = _angle + MathX.Tau * i / count;
                float bx = p.X + MathF.Cos(a) * radius, by = p.Y + MathF.Sin(a) * radius;
                p.AddOrbiter(OrbiterKind.Blade, bx, by, a, i);
                if (!enabled) continue;
                sim.QueryEnemies(bx, by, sing ? 2f : 0.34f, _near);
                for (int k = 0; k < _near.Count; k++)
                {
                    Enemy e = _near[k];
                    if (sing)
                    {
                        // Singularity Blades drag enemies into their path.
                        sim.PullEnemy(e, bx, by, 3.5f, dt);
                        sim.NoteSynergy(p, Stat.SynSingularityBlades, "syn_singblades");
                    }
                    float rr = 0.34f + e.Radius;
                    if (MathX.Sqr(e.X - bx) + MathX.Sqr(e.Y - by) > rr * rr) continue;
                    float cd = p.Index == 0 ? e.BladeCooldown0 : e.BladeCooldown1;
                    if (cd > 0f) continue;
                    if (p.Index == 0) e.BladeCooldown0 = 0.25f; else e.BladeCooldown1 = 0.25f;
                    sim.DamageEnemy(e, dmg, p, sing ? Element.Blade | Element.Gravity : Element.Blade, ShotSource.Secondary);
                }
                if (m.Has(Stat.BladeDeflect))
                {
                    int n = sim.Bullets.ClearCircle(bx, by, 0.36f, false);
                    if (n > 0) sim.Stats.BulletsPurified += n;
                }
            }
        }
    }

    // =============================================================================================
    //  3. Companion Drones
    // =============================================================================================
    public sealed class CompanionDrones : SecondaryWeapon
    {
        private readonly float[] _x = new float[4];
        private readonly float[] _y = new float[4];
        private readonly float[] _guard = new float[4];
        private bool _init;
        private float _netTimer;

        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            ModifierSet m = p.Mods;
            int count = MathX.Clamp(1 + m.Int(Stat.DroneCount), 1, 4);
            if (!_init) { _init = true; for (int i = 0; i < 4; i++) { _x[i] = p.X; _y[i] = p.Y; } }
            for (int i = 0; i < count; i++)
            {
                // Drones trail the aircraft in a loose wing formation.
                float side = (i % 2 == 0 ? -1f : 1f) * (1f + i / 2);
                float tx = p.X + side * 0.85f, ty = p.Y - 0.35f - 0.25f * (i / 2);
                float k = 1f - MathF.Exp(-9f * dt);
                _x[i] += (tx - _x[i]) * k; _y[i] += (ty - _y[i]) * k;
                p.AddOrbiter(OrbiterKind.Drone, _x[i], _y[i], MathX.UpAngle, i);
                if (_guard[i] > 0f) _guard[i] -= dt;
                int guard = m.Int(Stat.DroneGuard);
                if (guard > 0 && _guard[i] <= 0f)
                {
                    // Guard Protocol: each drone swats one hostile bullet out of the air.
                    if (sim.Bullets.ClearCircle(_x[i], _y[i], 0.75f, false) > 0)
                    {
                        _guard[i] = 4.5f - guard;
                        sim.Stats.BulletsPurified++;
                        sim.Events.Add(SimEventType.Explosion, _x[i], _y[i], 0.5f, 0f, 13);
                    }
                }
            }
            if (!enabled) return;

            Cooldown -= dt;
            if (Cooldown <= 0f)
            {
                bool laser = m.Has(Stat.DroneLaser);
                Cooldown = (laser ? 0.26f : 0.2f) / RateBoost(p);
                for (int i = 0; i < count; i++)
                {
                    Enemy t = sim.NearestEnemy(_x[i], _y[i], 9f);
                    float a = MathX.UpAngle;
                    if (t != null && t.Y > _y[i]) a = MathX.UpAngle + MathX.Clamp(MathX.AngleDelta(MathX.UpAngle, MathF.Atan2(t.Y - _y[i], t.X - _x[i])), -0.5f, 0.5f);
                    PlayerShot s = NewShot(p, ShotSource.Drone, laser ? ShotKind.DroneLaser : ShotKind.DroneShot, _x[i], _y[i] + 0.2f, a, laser ? 26f : 17f, Dmg(p, laser ? 4.5f : 3.2f), Element.Drone);
                    s.radius = 0.09f; s.life = 1f; s.weaponTag = Tag;
                    if (laser) s.flags |= ShotFlags.PierceAll;
                    sim.Shots.Spawn(ref s);
                }
            }

            if (m.Has(Stat.SynDroneNet))
            {
                // Electric Drone Network: lightning strung between the aircraft and its drones.
                _netTimer -= dt;
                if (_netTimer <= 0f)
                {
                    _netTimer = 0.15f;
                    float px = p.X, py = p.Y;
                    bool any = false;
                    for (int i = 0; i < count; i++)
                    {
                        sim.AddArc(px, py, _x[i], _y[i], 5, 0.16f);
                        if (sim.DamageSegment(px, py, _x[i], _y[i], 0.2f, Dmg(p, 5f), p, Element.Lightning | Element.Drone, ShotSource.Synergy) > 0) any = true;
                        int n = sim.Bullets.ClearSegment(px, py, _x[i], _y[i], 0.12f, 1);
                        if (n > 0) { sim.Stats.BulletsPurified += n; any = true; }
                        if (i + 1 < count && i % 2 == 1) { px = p.X; py = p.Y; } else { px = _x[i]; py = _y[i]; }
                    }
                    if (count >= 2)
                    {
                        sim.AddArc(_x[0], _y[0], _x[1], _y[1], 5, 0.16f);
                        if (sim.DamageSegment(_x[0], _y[0], _x[1], _y[1], 0.2f, Dmg(p, 5f), p, Element.Lightning | Element.Drone, ShotSource.Synergy) > 0) any = true;
                    }
                    if (any) sim.NoteSynergy(p, Stat.SynDroneNet, "syn_dronenet");
                }
            }
        }
    }

    // =============================================================================================
    //  4. Gravity Orbs
    // =============================================================================================
    public sealed class GravityOrbs : SecondaryWeapon
    {
        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            Cooldown -= dt;
            if (!enabled || Cooldown > 0f || sim.CountTargetableEnemies() == 0) return;
            ModifierSet m = p.Mods;
            Cooldown = 5f / RateBoost(p);
            Zone z = sim.Zones.Spawn(ZoneKind.VoidOrb, p.X, p.Y + 0.6f, 0.9f * (1f + 0.3f * m[Stat.GravityMass]), 0f, 3f, Dmg(p, 5f) * (1f + 0.3f * m[Stat.GravityMass]), p.Index);
            if (z == null) return;
            z.Vy = 9f;
            z.Param = Dmg(p, 25f) * m[Stat.GravityCrush];
            z.Flags = m.Has(Stat.GravityBullets) ? 1 : 0;
            sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, 204);
        }
    }

    // =============================================================================================
    //  5. Frost Mines
    // =============================================================================================
    public sealed class FrostMines : SecondaryWeapon
    {
        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            Cooldown -= dt;
            if (!enabled || Cooldown > 0f) return;
            ModifierSet m = p.Mods;
            Cooldown = 3f / RateBoost(p);
            int n = 1 + m.Int(Stat.MineCluster);
            for (int i = 0; i < n; i++)
            {
                float f = n > 1 ? (float)i / (n - 1) - 0.5f : 0f;
                PlayerShot s = NewShot(p, ShotSource.Secondary, ShotKind.FrostMine, p.X + f * 1.6f, p.Y + 0.4f, MathX.UpAngle + f * 0.5f, 2.2f, Dmg(p, 14f), Element.Frost);
                s.radius = 0.3f; s.life = 6f; s.blast = 1.2f * (1f + 0.3f * m[Stat.MineFreeze]);
                s.flags = ShotFlags.Notify | ShotFlags.NoCrit | ShotFlags.ExplodeOnExpire; s.weaponTag = Tag;
                sim.Shots.Spawn(ref s);
            }
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey) { Detonate(sim, p, ref s); }
        public override void OnShotExpired(GameSim sim, Player p, ref PlayerShot s, bool inField) { if (inField) Detonate(sim, p, ref s); }

        private readonly List<Enemy> _near = new List<Enemy>(24);
        private void Detonate(GameSim sim, Player p, ref PlayerShot s)
        {
            ModifierSet m = p.Mods;
            float r = s.blast * p.BlastMul;
            bool freeze = m.Has(Stat.MineFreeze);
            sim.QueryEnemies(s.x, s.y, r, _near);
            for (int i = 0; i < _near.Count; i++)
            {
                if (freeze) sim.ApplyChill(_near[i], 1f, p, true); else sim.ApplyChill(_near[i], 0.5f, p, true);
            }
            if (m.Has(Stat.MineField) && sim.Zones.CountOf(ZoneKind.FrostField) < 5)
            {
                Zone z = sim.Zones.Spawn(ZoneKind.FrostField, s.x, s.y, r, 0f, 3f, Dmg(p, 1.5f), p.Index);
                if (z != null) { z.Flags = 1; z.Vy = -sim.World.ScrollSpeed * 0.3f; }
            }
        }
    }

    // =============================================================================================
    //  6. Thunder Satellites
    // =============================================================================================
    public sealed class ThunderSatellites : SecondaryWeapon
    {
        private float _angle, _storm = 6f;
        private readonly float[] _zap = new float[4];

        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            ModifierSet m = p.Mods;
            int count = MathX.Clamp(2 + m.Int(Stat.SatelliteCount), 2, 4);
            _angle -= 1.1f * dt;
            bool storm = false;
            if (m.Has(Stat.SatelliteStorm) && enabled)
            {
                _storm -= dt * RateBoost(p);
                if (_storm <= 0f) { _storm = 6f; storm = true; }
            }
            for (int i = 0; i < count; i++)
            {
                float a = _angle + MathX.Tau * i / count;
                float sx = p.X + MathF.Cos(a) * 2f, sy = p.Y + MathF.Sin(a) * 1.5f + 0.4f;
                p.AddOrbiter(OrbiterKind.Satellite, sx, sy, a, i);
                if (!enabled) continue;
                _zap[i] -= dt * RateBoost(p);
                if (_zap[i] <= 0f)
                {
                    Enemy t = sim.NearestEnemy(sx, sy, 3.4f);
                    if (t != null)
                    {
                        _zap[i] = 0.8f;
                        sim.ChainLightning(p, sx, sy, t, Dmg(p, 7f), 2 * m.Int(Stat.SatelliteChain), 2.5f, 0.75f, ShotSource.Secondary);
                    }
                }
                if (storm)
                {
                    sim.Explode(sx, sy, 1.5f, Dmg(p, 18f), p, Element.Lightning, ShotSource.Secondary, 3);
                    for (int k = 0; k < sim.Enemies.Count; k++)
                    {
                        Enemy e = sim.Enemies[k];
                        if (e.Targetable && MathX.Sqr(e.X - sx) + MathX.Sqr(e.Y - sy) < 2.25f) sim.ApplyShock(e, 2.5f);
                    }
                }
            }
        }
    }

    // =============================================================================================
    //  7. Bouncing Star Bombs
    // =============================================================================================
    public sealed class BouncingStarBombs : SecondaryWeapon
    {
        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            Cooldown -= dt;
            if (!enabled || Cooldown > 0f) return;
            ModifierSet m = p.Mods;
            Cooldown = 2.5f / RateBoost(p);
            Throw(sim, p, p.X, p.Y + 0.4f, MathX.UpAngle + sim.Rng.Range(-0.7f, 0.7f), 3 + 2 * m.Int(Stat.StarBombBounce), m.Has(Stat.StarBombSplit) ? 1f : 0f);
        }

        private void Throw(GameSim sim, Player p, float x, float y, float angle, int bounces, float canSplit)
        {
            ModifierSet m = p.Mods;
            PlayerShot s = NewShot(p, ShotSource.Secondary, ShotKind.StarBomb, x, y, angle, 7.5f, Dmg(p, 5f), Element.Star | Element.Blast);
            s.radius = 0.28f; s.life = 7f; s.bounces = bounces; s.param = canSplit;
            s.flags = ShotFlags.WallBounce | ShotFlags.PierceAll | ShotFlags.Notify | ShotFlags.NoCrit; s.weaponTag = Tag;
            sim.Shots.Spawn(ref s);
        }

        public override void OnShotBounce(GameSim sim, Player p, ref PlayerShot s)
        {
            ModifierSet m = p.Mods;
            float big = 1f + 0.25f * m[Stat.StarBombBig];
            sim.Explode(s.x, s.y, 0.9f * big, Dmg(p, 10f) * (1f + 0.3f * m[Stat.StarBombBig]), p, Element.Star | Element.Blast, ShotSource.Secondary, 10);
            if (s.param > 0f)
            {
                s.param = 0f;
                Throw(sim, p, s.x, s.y, MathF.Atan2(s.dirY, -s.dirX), s.bounces, 0f);
            }
            if (s.bounces <= 0) s.life = s.age;     // spent
        }
    }

    // =============================================================================================
    //  8. Orange Shield Emitters
    // =============================================================================================
    public sealed class ShieldEmitter : SecondaryWeapon
    {
        private float _angle;

        public override void Step(GameSim sim, Player p, float dt, bool enabled)
        {
            // The extra shield pip and faster recharge are applied in Player.RecomputeStats; here we only
            // publish the orbiting emitter orbs (one per stored shield) for the presentation layer.
            _angle += 1.8f * dt;
            for (int i = 0; i < p.Shields && i < 4; i++)
            {
                float a = _angle + MathX.Tau * i / Math.Max(1, p.Shields);
                p.AddOrbiter(OrbiterKind.ShieldOrb, p.X + MathF.Cos(a) * 0.75f, p.Y + MathF.Sin(a) * 0.75f, a, i);
            }
        }

        /// <summary>Called by the simulation whenever any shield pip breaks.</summary>
        public static void OnShieldBroken(GameSim sim, Player p)
        {
            ModifierSet m = p.Mods;
            if (!m.Has(Stat.ShieldEmitterOwned)) return;
            float nova = m[Stat.ShieldEmitterNova];
            float r = 2f * (1f + 0.3f * nova);
            sim.Explode(p.X, p.Y, r, 25f * (1f + nova) * p.DamageMul * p.SecondaryMul, p, Element.Zen | Element.Shield, ShotSource.Secondary, 14);
            if (nova > 0f) sim.PurifyCircle(p, p.X, p.Y, r);
            if (m.Has(Stat.ShieldEmitterReflect))
            {
                for (int i = 0; i < 8; i++)
                {
                    PlayerShot s = PlayerShotField.Make(p.Index, ShotSource.Secondary, ShotKind.OrangeNovaShot, p.X, p.Y, MathX.Tau * i / 8f, 8f, 12f * p.DamageMul * p.SecondaryMul, Element.Zen);
                    s.homing = 5f; s.accel = 8f; s.life = 2f; s.radius = 0.14f;
                    sim.Shots.Spawn(ref s);
                }
            }
        }
    }

    // =============================================================================================
    //  Elemental cores (general perks with their own timers)
    // =============================================================================================
    public sealed class CoreEffects
    {
        private float _storm = 1f, _sun = 2f, _tidal = 3f;

        public void Step(GameSim sim, Player p, float dt)
        {
            ModifierSet m = p.Mods;
            if (m.Has(Stat.CoreStorm))
            {
                _storm -= dt;
                if (_storm <= 0f)
                {
                    Enemy t = sim.NearestEnemy(p.X, p.Y, 5.5f);
                    if (t != null)
                    {
                        _storm = 2f / m[Stat.CoreStorm];
                        sim.ChainLightning(p, p.X, p.Y, t, 8f * p.DamageMul, 1, 2.5f, 0.75f, ShotSource.Core);
                    }
                }
            }
            if (m.Has(Stat.CoreSunstone))
            {
                _sun -= dt;
                if (_sun <= 0f)
                {
                    Enemy pick = null; int seen = 0;
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (!e.Targetable || !e.OnScreen) continue;
                        seen++;
                        if (sim.Rng.NextInt(seen) == 0) pick = e;
                    }
                    if (pick != null)
                    {
                        _sun = 3f / m[Stat.CoreSunstone];
                        sim.AddArc(pick.X, Field.HalfH, pick.X, pick.Y, 2, 0.22f);
                        sim.Explode(pick.X, pick.Y, 0.8f, 18f * p.DamageMul, p, Element.Solar, ShotSource.Core, 11);
                    }
                }
            }
            if (m.Has(Stat.CoreTidal))
            {
                _tidal -= dt;
                if (_tidal <= 0f)
                {
                    _tidal = 6f / m[Stat.CoreTidal];
                    sim.PurifyCircle(p, p.X, p.Y, 1.3f);
                    sim.Events.Add(SimEventType.Explosion, p.X, p.Y, 1.3f, 0f, 9);
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (e.Targetable && MathX.Sqr(e.X - p.X) + MathX.Sqr(e.Y - p.Y) < 9f) sim.ApplySoak(e, 4f);
                    }
                }
            }
        }
    }
}
