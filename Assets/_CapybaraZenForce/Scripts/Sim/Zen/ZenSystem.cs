using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Zen Mode: at 100 energy the pilot closes their eyes, hostile bullets become collectible
    /// energy, the aircraft is invulnerable and its ultimate fires. The squadron signature is the
    /// Zen Nova Cannon; every aircraft bends it to its own style.
    /// </summary>
    public static class ZenSystem
    {
        public const float BaseDuration = 6f;
        public const float ChargeTime = 0.7f;
        public const float FadeTime = 0.35f;

        /// <summary>Heuristic for the auto-Zen assistance option (on by default on Easy) and for test bots.</summary>
        public static bool AutoWants(GameSim sim, Player p)
        {
            if (p.Zen < 100f || p.ZenActive || p.Down) return false;
            int danger = SpecialAbilities.CountBulletsNear(sim, p.X, p.Y, 1.5f);
            if (danger >= 5) return true;
            if (p.Hp <= 1 && danger >= 2) return true;
            if (sim.BossActive && danger >= 3) return true;
            // Never sit on a full meter for long: young players should see the spectacle.
            return p.ZenHeldTime > 6f && sim.CountTargetableEnemies() > 0;
        }

        public static float PurifyRadius(Player p)
        {
            float r = 1.6f * (1f + 0.3f * p.Mods[Stat.ZenRadius]);
            if (p.Aircraft.SpecialAbility == AircraftSpecial.GuardianBubbleDome) r *= 1.5f;
            return r;
        }

        public static float NovaWidth(Player p)
        {
            float w;
            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.OrangeBurst: w = 2.2f; break;
                case AircraftSpecial.BambooBulletStorm: w = 1.5f; break;
                case AircraftSpecial.ThunderOverload: w = 1.6f; break;
                case AircraftSpecial.RainbowDash: w = 1.1f; break;
                case AircraftSpecial.CosmicSingularity: w = 1.6f; break;
                case AircraftSpecial.DreamscapeShift: w = 1.6f; break;
                case AircraftSpecial.SolarDominion: w = 2.6f; break;
                default: w = 1.8f; break;
            }
            if (p.Mods.Has(Stat.SynCelestial)) w *= 1.35f;
            return w;
        }

        public static void Step(GameSim sim, Player p, float dt, bool pressed)
        {
            if (!p.ZenActive)
            {
                if (p.Zen >= 100f)
                {
                    p.ZenHeldTime += dt;
                    if (pressed || (p.Setup.AutoZen && AutoWants(sim, p))) Activate(sim, p);
                }
                else p.ZenHeldTime = 0f;
                return;
            }

            p.ZenTime -= dt;
            float elapsed = p.ZenDuration - p.ZenTime;
            p.Zen = 100f * MathX.Clamp01(p.ZenTime / p.ZenDuration);

            // Bullets that drift close are purified into energy.
            sim.PurifyCircle(p, p.X, p.Y, PurifyRadius(p));

            // Expanding shockwaves.
            p.ZenShockTimer -= dt;
            if (p.ZenShockTimer <= 0f)
            {
                int waves = 2 + p.Mods.Int(Stat.ZenShockwaves);
                p.ZenShockTimer = p.ZenDuration / waves;
                Shockwave(sim, p, 3.4f);
            }

            StepNova(sim, p, dt, elapsed);

            if (p.ZenTime <= 0f) End(sim, p);
        }

        private static void Activate(GameSim sim, Player p)
        {
            p.ZenActive = true;
            p.ZenDuration = BaseDuration + 1f * p.Mods[Stat.ZenDuration];
            p.ZenTime = p.ZenDuration;
            p.ZenNovaTime = 0f;
            p.ZenNovaStarted = false;
            p.ZenTick = 0f; p.ZenFxTimer = 0f;
            p.ZenShockTimer = p.ZenDuration / (2 + p.Mods.Int(Stat.ZenShockwaves));
            p.ZenReadyAnnounced = false;
            p.ZenHeldTime = 0f;
            p.ZenUses++;
            sim.Events.Add(SimEventType.ZenActivated, p.X, p.Y, p.ZenDuration, 0f, p.Index, p.Aircraft.Index);

            // The first breath: a wide purification wave.
            Shockwave(sim, p, 4.2f * (1f + 0.3f * p.Mods[Stat.ZenRadius]));
            int restore = p.Mods.Int(Stat.ZenShieldRestore);
            if (restore > 0) sim.RestoreShield(p, restore);

            switch (p.Aircraft.SpecialAbility)
            {
                case AircraftSpecial.GuardianBubbleDome:
                    // Tidal Serenity: every friend's shields are refilled.
                    for (int i = 0; i < sim.Players.Length; i++) sim.RestoreShield(sim.Players[i], 9);
                    break;
                case AircraftSpecial.AbsoluteZero:
                    sim.Bullets.SlowCircle(0f, 0f, 40f, 0.9f);
                    break;
                case AircraftSpecial.PhoenixAscension:
                    sim.HealPlayer(p, 1);
                    break;
                case AircraftSpecial.CosmicSingularity:
                {
                    Zone z = sim.Zones.Spawn(ZoneKind.Singularity, p.X, MathX.Min(Field.HalfH - 2.5f, p.Y + 5f), 1.3f, 0f, p.ZenDuration - 0.5f, 7f * p.DamageMul, p.Index);
                    if (z != null) { z.Flags = 1; z.Param = 60f * p.DamageMul; }
                    break;
                }
                case AircraftSpecial.EmeraldSanctuary:
                    for (int i = 0; i < sim.Players.Length; i++) sim.HealPlayer(sim.Players[i], 1);
                    break;
                case AircraftSpecial.DreamscapeShift:
                    // Lucid Dream: everything hostile on screen dissolves at once.
                    sim.PurifyCircle(p, 0f, 0f, 40f);
                    break;
            }
        }

        private static void Shockwave(GameSim sim, Player p, float radius)
        {
            sim.PurifyCircle(p, p.X, p.Y, radius);
            sim.Explode(p.X, p.Y, radius, 22f * p.DamageMul, p, Element.Zen, ShotSource.Zen, 14, false);
        }

        private static void StepNova(GameSim sim, Player p, float dt, float elapsed)
        {
            float oy = p.Y + 0.55f;
            float top = Field.HalfH + 0.6f;
            float width = NovaWidth(p);
            bool celestial = p.Mods.Has(Stat.SynCelestial);
            int flags = (celestial ? 1 : 0) | (p.Aircraft.Index << 8);
            AircraftSpecial style = p.Aircraft.SpecialAbility;

            if (elapsed < ChargeTime)
            {
                // Charge: energy gathers at the nose; no damage yet.
                p.ZenNovaTime = 0f;
                p.AddBeam(BeamType.ZenNova, BeamStage.Charge, p.X, oy, p.X, oy + 0.01f, width, MathX.Clamp01(elapsed / ChargeTime), elapsed, 6, false, 8, flags);
                return;
            }

            if (!p.ZenNovaStarted)
            {
                p.ZenNovaStarted = true;
                sim.Events.Add(SimEventType.ZenNovaFired, p.X, oy, width, 0f, p.Index, p.Aircraft.Index);
                sim.Events.Add(SimEventType.ScreenShake, p.X, oy, 0.5f);
                if (celestial) sim.NoteSynergy(p, Stat.SynCelestial, "syn_celestial");
            }

            float live = elapsed - ChargeTime;
            p.ZenNovaTime = MathX.Max(0f, p.ZenTime);
            BeamStage stage; float env;
            if (live < 0.08f) { stage = BeamStage.Release; env = 0.6f * MathX.Clamp01(live / 0.08f); }
            else if (live < 0.3f) { stage = BeamStage.Expansion; env = 0.6f + 0.4f * MathX.EaseOutCubic((live - 0.08f) / 0.22f); }
            else if (p.ZenTime < FadeTime) { stage = BeamStage.Dissipate; env = MathX.Clamp01(p.ZenTime / FadeTime); }
            else { stage = BeamStage.Sustain; env = 1f; }

            float len = top - oy;
            if (stage == BeamStage.Release) len *= MathX.Clamp01(live / 0.08f);

            int beams = style == AircraftSpecial.RainbowDash ? 3 : 1;
            for (int i = 0; i < beams; i++)
            {
                float a = MathX.UpAngle + (beams == 1 ? 0f : (i - 1) * 0.24f);
                p.AddBeam(BeamType.ZenNova, stage, p.X, oy, p.X + MathF.Cos(a) * len, oy + MathF.Sin(a) * len, width, env, live, 6, true, 8 + i, flags);
            }
            if (style == AircraftSpecial.DreamscapeShift)
            {
                // Dream doubles fire thinner echoes of the cannon.
                for (int i = 0; i < 2; i++)
                {
                    float x = MathX.Clamp(p.X + (i == 0 ? -1.9f : 1.9f), -Field.HalfW + 0.3f, Field.HalfW - 0.3f);
                    p.AddBeam(BeamType.ZenNova, stage, x, oy, x, oy + len, width * 0.45f, env * 0.8f, live, 4, true, 9 + i, flags);
                    p.AddOrbiter(OrbiterKind.Illusion, x, p.Y, MathX.UpAngle, i);
                }
            }

            // ---- fixed-rate damage ticks (10 Hz, independent of frame rate)
            List<Enemy> hits = sim.ScratchEnemies;
            p.ZenTick -= dt;
            int guard = 0;
            while (p.ZenTick <= 0f && guard++ < 3)
            {
                p.ZenTick += 0.1f;
                float dmg = 10f * p.DamageMul * env * (celestial ? 1.5f : 1f);
                Element el = Element.Zen | (celestial ? Element.Solar : Element.None);
                for (int i = 0; i < beams; i++)
                {
                    float a = MathX.UpAngle + (beams == 1 ? 0f : (i - 1) * 0.24f);
                    float ex = p.X + MathF.Cos(a) * len, ey = oy + MathF.Sin(a) * len;
                    hits.Clear();
                    sim.DamageSegment(p.X, oy, ex, ey, width * 0.5f, dmg * (beams == 1 ? 1f : 0.55f), p, el, ShotSource.Zen, hits);
                    int n = sim.Bullets.ClearSegment(p.X, oy, ex, ey, width * 0.5f + 0.15f, 96, null);
                    if (n > 0) { sim.Stats.BulletsPurified += n; sim.Pickups.Spawn(PickupKind.Energy, p.X, oy + 1.5f, Math.Min(n, 6), 0f, 0f, true); }
                    for (int k = 0; k < hits.Count; k++)
                    {
                        Enemy e = hits[k];
                        if (!e.Alive) continue;
                        if (style == AircraftSpecial.AbsoluteZero) sim.ApplyChill(e, 0.25f, p, true);
                        else if (style == AircraftSpecial.PhoenixAscension) sim.ApplyBurn(e, 8f * p.DamageMul, 3f, p);
                    }
                }
                if (style == AircraftSpecial.DreamscapeShift)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float x = MathX.Clamp(p.X + (i == 0 ? -1.9f : 1.9f), -Field.HalfW + 0.3f, Field.HalfW - 0.3f);
                        sim.DamageSegment(x, oy, x, oy + len, width * 0.22f, dmg * 0.35f, p, el, ShotSource.Zen);
                        int n = sim.Bullets.ClearSegment(x, oy, x, oy + len, width * 0.25f, 48, null);
                        if (n > 0) sim.Stats.BulletsPurified += n;
                    }
                }
            }

            // ---- per-aircraft flourish
            p.ZenFxTimer -= dt;
            if (p.ZenFxTimer > 0f) return;
            float dm = p.DamageMul;
            switch (style)
            {
                case AircraftSpecial.BambooBulletStorm:
                    p.ZenFxTimer = 0.12f;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        PlayerShot s = PlayerShotField.Make(p.Index, ShotSource.Zen, ShotKind.BambooJavelin, p.X + i * 0.6f, p.Y + 0.2f, MathX.UpAngle - i * (0.25f + 0.35f * MathF.Sin(elapsed * 5f)), 20f, 9f * dm, Element.Nature);
                        s.flags = ShotFlags.PierceAll | ShotFlags.NoCrit; s.life = 1.2f; s.radius = 0.14f;
                        sim.Shots.Spawn(ref s);
                    }
                    break;
                case AircraftSpecial.TropicalCarpetBomb:
                {
                    p.ZenFxTimer = 0.3f;
                    Enemy t = RandomEnemy(sim);
                    if (t != null) sim.Explode(t.X, t.Y, 1.3f, 28f * dm, p, Element.Blast, ShotSource.Zen, 1);
                    break;
                }
                case AircraftSpecial.ThunderOverload:
                {
                    p.ZenFxTimer = 0.25f;
                    Enemy t = RandomEnemy(sim);
                    if (t != null) sim.ChainLightning(p, p.X, oy + 2f, t, 14f * dm, 4, 3f, 0.8f, ShotSource.Zen, 6);
                    break;
                }
                case AircraftSpecial.SolarDominion:
                {
                    p.ZenFxTimer = 0.3f;
                    Enemy t = RandomEnemy(sim);
                    if (t != null)
                    {
                        sim.AddArc(t.X, Field.HalfH, t.X, t.Y, 2, 0.22f);
                        sim.Explode(t.X, t.Y, 0.9f, 20f * dm, p, Element.Solar, ShotSource.Zen, 11);
                    }
                    break;
                }
                case AircraftSpecial.EmeraldSanctuary:
                {
                    p.ZenFxTimer = 0.8f;
                    Enemy t = RandomEnemy(sim);
                    if (t != null && sim.Zones.CountOf(ZoneKind.BloomFlower) < 6) sim.Zones.Spawn(ZoneKind.BloomFlower, t.X, t.Y, 1.1f, 0f, 2.5f, 9f * dm, p.Index);
                    break;
                }
                default:
                    p.ZenFxTimer = 0.25f;
                    if (celestial)
                    {
                        // Celestial Orange Cannon: golden oranges peel off the beam and seek targets.
                        for (int i = -1; i <= 1; i += 2)
                        {
                            PlayerShot s = PlayerShotField.Make(p.Index, ShotSource.Zen, ShotKind.CelestialOrange, p.X + i * width * 0.5f, oy + 1f, MathX.UpAngle - i * 0.9f, 8f, 18f * dm, Element.Zen | Element.Solar);
                            s.homing = 5f; s.accel = 10f; s.life = 2f; s.radius = 0.2f; s.blast = 0.7f; s.flags = ShotFlags.NoCrit;
                            sim.Shots.Spawn(ref s);
                        }
                    }
                    break;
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

        private static void End(GameSim sim, Player p)
        {
            p.ZenActive = false;
            p.ZenTime = 0f;
            p.ZenNovaTime = 0f;
            p.Zen = 0f;
            p.Invuln = MathX.Max(p.Invuln, 1.2f);   // a calm moment to re-orient after the spectacle
            Shockwave(sim, p, 2.6f);
            sim.Events.Add(SimEventType.ZenEnded, p.X, p.Y, 0f, 0f, p.Index);
        }
    }
}
