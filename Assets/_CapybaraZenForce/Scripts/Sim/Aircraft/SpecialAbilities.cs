using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// The twelve aircraft special abilities. Each is on a cooldown derived from the aircraft's
    /// Special attribute; abilities are deliberately different in *kind* (burst, zone, dash, support,
    /// crowd control, beam) so that an aircraft is a playstyle rather than a stat bundle.
    /// </summary>
    public static class SpecialAbilities
    {
        public static int MaxCharges(Player p) => p.Aircraft.SpecialAbility == AircraftSpecial.RainbowDash ? 2 : 1;

        public static bool Ready(Player p) => !p.Down && p.SpecialCharges > 0 && p.SpecialActive <= 0f && p.SpecialLockout <= 0f;

        /// <summary>0..1 progress towards the next charge (1 = a charge is stored).</summary>
        public static float Readiness(Player p)
        {
            if (p.SpecialCharges > 0) return 1f;
            return 1f - MathX.Clamp01(p.SpecialCooldown / MathX.Max(0.01f, p.SpecialCooldownMax));
        }

        /// <summary>Heuristic used by the auto-special assistance option and by test bots.</summary>
        public static bool AutoWants(GameSim sim, Player p)
        {
            if (!Ready(p)) return false;
            int danger = CountBulletsNear(sim, p.X, p.Y, 1.7f);
            int targets = 0;
            for (int i = 0; i < sim.Enemies.Count; i++) if (sim.Enemies[i].Targetable && sim.Enemies[i].OnScreen) targets++;
            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.GuardianBubbleDome:
                case AircraftSpecial.RainbowDash:
                case AircraftSpecial.DreamscapeShift:
                    return danger >= 5;
                case AircraftSpecial.EmeraldSanctuary:
                    return danger >= 6 || p.Hp < p.MaxHp || (sim.OtherPlayer(p) != null && sim.OtherPlayer(p).Down);
                case AircraftSpecial.OrangeBurst:
                case AircraftSpecial.AbsoluteZero:
                    return danger >= 6 || targets >= 7;
                default:
                    return targets >= 6 || (sim.BossActive && targets >= 1) || danger >= 9;
            }
        }

        public static int CountBulletsNear(GameSim sim, float x, float y, float radius)
        {
            int n = 0; float r2 = radius * radius;
            EnemyBullet[] b = sim.Bullets.Items;
            for (int i = 0; i < sim.Bullets.Count; i++) if (MathX.Sqr(b[i].x - x) + MathX.Sqr(b[i].y - y) < r2) n++;
            return n;
        }

        public static void Step(GameSim sim, Player p, float dt, bool pressed)
        {
            int max = MaxCharges(p);
            if (p.SpecialLockout > 0f) p.SpecialLockout -= dt;
            if (p.SpecialCharges < max)
            {
                p.SpecialCooldown -= dt;
                if (p.SpecialCooldown <= 0f)
                {
                    p.SpecialCharges++;
                    p.SpecialCooldown = p.SpecialCharges < max ? p.SpecialCooldownMax : 0f;
                }
            }

            if (p.SpecialActive > 0f)
            {
                p.SpecialT += dt;
                p.SpecialActive -= dt;
                Sustain(sim, p, dt);
                if (p.SpecialActive <= 0f) { p.SpecialActive = 0f; End(sim, p); }
            }

            if (pressed && Ready(p)) Activate(sim, p);
        }

        private static void Activate(GameSim sim, Player p)
        {
            if (p.SpecialCharges == MaxCharges(p)) p.SpecialCooldown = p.SpecialCooldownMax;
            p.SpecialCharges--;
            p.SpecialT = 0f; p.SpecialA = 0f; p.SpecialB = 0f;
            p.SpecialLockout = 0.5f;
            p.SpecialUses++;
            sim.Events.Add(SimEventType.SpecialUsed, p.X, p.Y, 0f, 0f, p.Index, p.Aircraft.Index);
            float dm = p.DamageMul;

            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.OrangeBurst:
                {
                    // A ring of zesty seekers plus a purifying pulse around the aircraft.
                    sim.PurifyCircle(p, p.X, p.Y, 2.6f);
                    sim.Explode(p.X, p.Y, 2.6f, 45f * dm, p, Element.Zen, ShotSource.Special, 14, false);
                    for (int i = 0; i < 24; i++)
                    {
                        PlayerShot s = PlayerShotField.Make(p.Index, ShotSource.Special, ShotKind.OrangeNovaShot, p.X, p.Y, MathX.Tau * i / 24f, 9f, 14f * dm, Element.Zen);
                        s.homing = 3.5f; s.life = 2.2f; s.radius = 0.16f; s.pierce = 1;
                        sim.Shots.Spawn(ref s);
                    }
                    break;
                }
                case AircraftSpecial.BambooBulletStorm:
                    // The primary weapon's rate is multiplied in Weapon.RateBoost while this is active.
                    p.SpecialActive = 4f;
                    break;
                case AircraftSpecial.TropicalCarpetBomb:
                    p.SpecialActive = 2.4f;
                    p.SpecialA = p.Y + 1.2f;      // marching row
                    p.SpecialB = 0f;              // timer
                    break;
                case AircraftSpecial.GuardianBubbleDome:
                {
                    Zone z = sim.Zones.Spawn(ZoneKind.BubbleDome, p.X, p.Y, 2.3f, 0f, 5f, 6f * dm, p.Index);
                    if (z != null) z.Flags = 1;
                    // Everyone inside the dome gets a brief guard so lasers and rams cannot pierce it either.
                    for (int i = 0; i < sim.Players.Length; i++)
                    {
                        Player q = sim.Players[i];
                        if (!q.Down && MathX.Sqr(q.X - p.X) + MathX.Sqr(q.Y - p.Y) < 2.3f * 2.3f) q.Invuln = MathX.Max(q.Invuln, 1.5f);
                    }
                    sim.RestoreShield(p, 1);
                    break;
                }
                case AircraftSpecial.ThunderOverload:
                {
                    int struck = 0;
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (!e.Targetable || !e.OnScreen) continue;
                        sim.AddArc(e.X + sim.Rng.Range(-0.8f, 0.8f), Field.HalfH, e.X, e.Y, 0, 0.3f);
                        sim.ApplyShock(e, 4f);
                        sim.Stun(e, 0.8f);
                        sim.DamageEnemy(e, 55f * dm, p, Element.Lightning, ShotSource.Special, false);
                        struck++;
                    }
                    if (struck > 0) sim.Events.Add(SimEventType.Flash, p.X, p.Y, 0.35f);
                    break;
                }
                case AircraftSpecial.RainbowDash:
                {
                    // An invulnerable dash in the direction of travel (straight up when hovering).
                    float dx = p.Vx, dy = p.Vy;
                    float len = MathF.Sqrt(dx * dx + dy * dy);
                    if (len < 0.5f) { dx = 0f; dy = 1f; } else { dx /= len; dy /= len; }
                    p.SpecialA = dx; p.SpecialB = dy;
                    p.SpecialActive = 0.32f;
                    p.SpecialLockout = 0.6f;
                    break;
                }
                case AircraftSpecial.AbsoluteZero:
                {
                    sim.EnemyFreezeTime = 3f;
                    sim.Bullets.SlowCircle(0f, 0f, 40f, 0.9f);
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (!e.Targetable || !e.OnScreen) continue;
                        sim.Freeze(e, 3f);
                        sim.DamageEnemy(e, 18f * dm, p, Element.Frost, ShotSource.Special, false);
                    }
                    sim.Events.Add(SimEventType.Explosion, p.X, p.Y, 12f, 0f, 7);
                    break;
                }
                case AircraftSpecial.PhoenixAscension:
                    p.SpecialActive = 4f;
                    p.SpecialB = 0f;
                    break;
                case AircraftSpecial.CosmicSingularity:
                {
                    Zone z = sim.Zones.Spawn(ZoneKind.Singularity, p.X, MathX.Min(Field.HalfH - 2.5f, p.Y + 4.5f), 1.6f, 0f, 5f, 9f * dm, p.Index);
                    if (z != null) { z.Flags = 1; z.Param = 110f * dm; }
                    break;
                }
                case AircraftSpecial.EmeraldSanctuary:
                    sim.Zones.Spawn(ZoneKind.Sanctuary, p.X, p.Y, 2.7f, 0f, 6f, 8f * dm, p.Index);
                    break;
                case AircraftSpecial.DreamscapeShift:
                    p.SpecialActive = 5f;
                    p.SpecialB = 0f;
                    // Slipping into the dream turns the nearest bullets into harmless energy.
                    sim.PurifyCircle(p, p.X, p.Y, 2.2f);
                    break;
                case AircraftSpecial.SolarDominion:
                    p.SpecialActive = 3f;
                    p.SpecialB = 0f;
                    break;
            }
        }

        private static void Sustain(GameSim sim, Player p, float dt)
        {
            float dm = p.DamageMul;
            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.TropicalCarpetBomb:
                {
                    p.SpecialB -= dt;
                    if (p.SpecialB > 0f) break;
                    p.SpecialB = 0.16f;
                    float y = p.SpecialA;
                    p.SpecialA += 0.95f;
                    if (y > Field.HalfH + 0.5f) break;
                    for (int c = -1; c <= 1; c++)
                    {
                        float x = MathX.Clamp(p.X + c * 2.1f + sim.Rng.Range(-0.3f, 0.3f), -Field.HalfW + 0.4f, Field.HalfW - 0.4f);
                        sim.Explode(x, y, 1.15f, 32f * dm, p, Element.Blast, ShotSource.Special, 1);
                        int n = sim.Bullets.ClearCircle(x, y, 1.0f, false);
                        if (n > 0) sim.Stats.BulletsPurified += n;
                    }
                    sim.Events.Add(SimEventType.ScreenShake, p.X, y, 0.2f);
                    break;
                }
                case AircraftSpecial.RainbowDash:
                {
                    // Movement is applied through the push accumulator on the next movement step.
                    p.PushX += p.SpecialA * 22f; p.PushY += p.SpecialB * 22f;
                    float x0 = p.PrevX, y0 = p.PrevY;
                    sim.DamageSegment(x0, y0, p.X, p.Y, 0.55f, 9f * dm, p, Element.Prism, ShotSource.Special);
                    int n = sim.Bullets.ClearSegment(x0, y0, p.X, p.Y, 0.6f, 64);
                    if (n > 0) { sim.Stats.BulletsPurified += n; sim.AddZen(p, n * 0.2f); }
                    sim.AddArc(x0, y0, p.X, p.Y, 1, 0.35f);
                    break;
                }
                case AircraftSpecial.PhoenixAscension:
                {
                    p.SpecialB -= dt;
                    if (p.SpecialB > 0f) break;
                    p.SpecialB = 0.12f;
                    sim.Explode(p.X, p.Y, 1.05f, 11f * dm, p, Element.Fire, ShotSource.Special, 2, false);
                    for (int i = 0; i < sim.Enemies.Count; i++)
                    {
                        Enemy e = sim.Enemies[i];
                        if (e.Targetable && MathX.Sqr(e.X - p.X) + MathX.Sqr(e.Y - p.Y) < MathX.Sqr(1.1f + e.Radius)) sim.ApplyBurn(e, 6f * dm, 3f, p);
                    }
                    int n = sim.Bullets.ClearCircle(p.X, p.Y, 0.9f, false);
                    if (n > 0) sim.Stats.BulletsPurified += n;
                    break;
                }
                case AircraftSpecial.DreamscapeShift:
                {
                    // Two dream doubles mirror the aircraft, fire with it and dissolve the bullets they touch.
                    float off = 1.7f + 0.3f * MathF.Sin(p.SpecialT * 3f);
                    float lx = MathX.Clamp(p.X - off, -Field.HalfW + 0.4f, Field.HalfW - 0.4f);
                    float rx = MathX.Clamp(p.X + off, -Field.HalfW + 0.4f, Field.HalfW - 0.4f);
                    p.AddOrbiter(OrbiterKind.Illusion, lx, p.Y, MathX.UpAngle, 0);
                    p.AddOrbiter(OrbiterKind.Illusion, rx, p.Y, MathX.UpAngle, 1);
                    p.SpecialB -= dt;
                    if (p.SpecialB > 0f) break;
                    p.SpecialB = 0.14f;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i == 0 ? lx : rx;
                        PlayerShot s = PlayerShotField.Make(p.Index, ShotSource.Special, ShotKind.Sparkle, x, p.Y + 0.4f, MathX.UpAngle, 15f, 6f * dm, Element.Prism);
                        s.homing = 2.5f; s.life = 1.4f; s.radius = 0.13f;
                        sim.Shots.Spawn(ref s);
                        int n = sim.Bullets.ClearCircle(x, p.Y, 0.55f, false);
                        if (n > 0) sim.Stats.BulletsPurified += n;
                    }
                    break;
                }
                case AircraftSpecial.SolarDominion:
                {
                    float oy = p.Y + 0.55f;
                    float env = MathX.Clamp01(p.SpecialT / 0.25f) * MathX.Clamp01(p.SpecialActive / 0.3f);
                    p.AddBeam(BeamType.SolarLance, p.SpecialT < 0.25f ? BeamStage.Expansion : (p.SpecialActive < 0.3f ? BeamStage.Dissipate : BeamStage.Sustain),
                        p.X, oy, p.X, Field.HalfH + 0.5f, 1.9f, env, p.SpecialT, 6, true, 9, 1 | 2 | 64);
                    p.SpecialB -= dt;
                    if (p.SpecialB > 0f) break;
                    p.SpecialB = 0.1f;
                    sim.DamageSegment(p.X, oy, p.X, Field.HalfH + 0.5f, 0.95f, 20f * dm * env, p, Element.Solar, ShotSource.Special);
                    int n = sim.Bullets.ClearSegment(p.X, oy, p.X, Field.HalfH + 0.5f, 0.9f, 48);
                    if (n > 0) sim.Stats.BulletsPurified += n;
                    break;
                }
            }
        }

        private static void End(GameSim sim, Player p)
        {
            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.PhoenixAscension:
                    // The landing: a wide blast that also purifies nearby bullets.
                    sim.Explode(p.X, p.Y, 3f, 60f * p.DamageMul, p, Element.Fire, ShotSource.Special, 2, false);
                    sim.PurifyCircle(p, p.X, p.Y, 3f);
                    p.Invuln = MathX.Max(p.Invuln, 0.8f);
                    break;
                case AircraftSpecial.RainbowDash:
                    p.Invuln = MathX.Max(p.Invuln, 0.35f);
                    break;
                case AircraftSpecial.DreamscapeShift:
                    p.Invuln = MathX.Max(p.Invuln, 0.3f);
                    break;
            }
        }
    }
}
