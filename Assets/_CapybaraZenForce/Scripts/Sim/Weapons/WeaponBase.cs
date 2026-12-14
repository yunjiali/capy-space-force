using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public struct RayHit
    {
        public Enemy enemy;
        public float t;         // distance along the ray to the entry point
        public bool blocker;    // indestructible obstacle: beams stop here
    }

    public abstract class Weapon
    {
        public WeaponDef Def;
        /// <summary>Discriminator stored on shots so callbacks reach the weapon that fired them.</summary>
        public int Tag;

        public virtual void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey) { }
        public virtual void OnShotExpired(GameSim sim, Player p, ref PlayerShot s, bool inField) { }
        public virtual void OnShotBounce(GameSim sim, Player p, ref PlayerShot s) { }
        public virtual void OnKill(GameSim sim, Player p, Enemy e) { }

        // Per-instance scratch list (never static: several simulations may run on different threads).
        protected readonly List<RayHit> Hits = new List<RayHit>(32);

        /// <summary>The player's firing direction, nudged towards the nearest target when aim assist is on.</summary>
        protected static float AimAngle(GameSim sim, Player p, float maxAssist = 0.2f)
        {
            if (!p.Setup.AimAssist) return MathX.UpAngle;
            Enemy best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Targetable || !e.OnScreen || e.Y < p.Y + 0.5f) continue;
                float a = MathX.Abs(MathX.AngleDelta(MathX.UpAngle, MathF.Atan2(e.Y - p.Y, e.X - p.X)));
                if (a > 0.6f) continue;
                float score = a * 6f + (e.Y - p.Y) * 0.1f;
                if (score < bestScore) { bestScore = score; best = e; }
            }
            if (best == null) return MathX.UpAngle;
            float want = MathF.Atan2(best.Y - p.Y, best.X - p.X);
            return MathX.UpAngle + MathX.Clamp(MathX.AngleDelta(MathX.UpAngle, want), -maxAssist, maxAssist);
        }

        /// <summary>Global weapon output bonus from temporary states (Zen is applied in the damage pipeline).</summary>
        protected static float RateBoost(Player p)
        {
            float k = 1f;
            if (p.ZenActive) k *= 1.25f;
            if (p.SpecialActive > 0f && p.Aircraft.SpecialAbility == AircraftSpecial.BambooBulletStorm) k *= 2.5f;
            if (p.Mods.Has(Stat.SurvivalOverdrive)) k *= 1.15f;
            if (p.Mods.Has(Stat.SurvivalLastStand) && p.Hp <= 1) k *= 1.3f;
            return k;
        }

        protected static PlayerShot NewShot(Player p, ShotSource source, ShotKind kind, float x, float y, float angle, float speed, float damage, Element element)
        {
            return PlayerShotField.Make(p.Index, source, kind, x, y, angle, speed, damage, element);
        }
    }

    public abstract class PrimaryWeapon : Weapon
    {
        protected float Cooldown;
        protected int Volley;

        public abstract void Step(GameSim sim, Player p, float dt, bool firing);

        /// <summary>Number of extra projectiles granted by general perks.</summary>
        protected static int Extra(Player p) => p.Mods.Int(Stat.ExtraProjectiles);

        /// <summary>Muzzle position.</summary>
        protected static float MuzzleY(Player p) => p.Y + 0.55f;
    }

    public abstract class SecondaryWeapon : Weapon
    {
        protected float Cooldown;
        public abstract void Step(GameSim sim, Player p, float dt, bool enabled);
        protected static float Dmg(Player p, float baseDamage) => baseDamage * p.DamageMul * p.SecondaryMul;
    }

    /// <summary>
    /// Shared behaviour of the sustained energy beams: the lifecycle (charge → release → expansion →
    /// sustain → dissipate) and fixed-rate damage ticks that are independent of frame rate.
    /// </summary>
    public abstract class BeamWeapon : PrimaryWeapon
    {
        public BeamStage Stage = BeamStage.Idle;
        public float StageTime;
        public float Intensity;         // 0..1 envelope shared by visuals and damage
        protected float TickTimer;
        protected float AimNow = MathX.UpAngle;
        protected float EndT = 16f;     // current visible length of the main beam
        protected bool Hitting;

        protected virtual float ChargeTime => 0.22f;
        protected virtual float ReleaseTime => 0.07f;
        protected virtual float ExpansionTime => 0.16f;
        protected virtual float DissipateTime => 0.28f;
        protected virtual float TicksPerSecond => 10f;
        protected abstract BeamType Type { get; }

        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            StageTime += dt;
            switch (Stage)
            {
                case BeamStage.Idle:
                    Intensity = 0f;
                    if (firing) { Stage = BeamStage.Charge; StageTime = 0f; }
                    break;
                case BeamStage.Charge:
                    Intensity = 0f;
                    if (!firing) { Stage = BeamStage.Idle; StageTime = 0f; }
                    else if (StageTime >= ChargeTime) { Stage = BeamStage.Release; StageTime = 0f; TickTimer = 0f; sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, (int)Type); }
                    break;
                case BeamStage.Release:
                    Intensity = MathX.Clamp01(StageTime / ReleaseTime) * 0.6f;
                    if (StageTime >= ReleaseTime) { Stage = BeamStage.Expansion; StageTime = 0f; }
                    break;
                case BeamStage.Expansion:
                    Intensity = 0.6f + 0.4f * MathX.EaseOutCubic(StageTime / ExpansionTime);
                    if (!firing) { Stage = BeamStage.Dissipate; StageTime = 0f; }
                    else if (StageTime >= ExpansionTime) { Stage = BeamStage.Sustain; StageTime = 0f; }
                    break;
                case BeamStage.Sustain:
                    Intensity = 1f;
                    if (!firing) { Stage = BeamStage.Dissipate; StageTime = 0f; }
                    break;
                case BeamStage.Dissipate:
                    Intensity = 1f - MathX.EaseInCubic(StageTime / DissipateTime);
                    if (StageTime >= DissipateTime) { Stage = BeamStage.Idle; StageTime = 0f; Intensity = 0f; }
                    else if (firing && StageTime > 0.08f) { Stage = BeamStage.Expansion; StageTime = ExpansionTime * 0.5f; }
                    break;
            }

            AimNow = MathX.RotateTowards(AimNow, AimAngle(sim, p, 0.14f), 1.6f * dt);
            bool live = Stage == BeamStage.Release || Stage == BeamStage.Expansion || Stage == BeamStage.Sustain;
            if (live)
            {
                TickTimer -= dt;
                float interval = 1f / (TicksPerSecond * MathX.Max(0.2f, p.FireRateMul * RateBoost(p)));
                int guard = 0;
                while (TickTimer <= 0f && guard++ < 4)
                {
                    TickTimer += interval;
                    Volley++;
                    int outerArea = sim.BeginAreaHit();     // one beam tick = one area attack (see GameSim.AreaHitId)
                    BeamTick(sim, p, Intensity);
                    sim.EndAreaHit(outerArea);
                }
                Sustain(sim, p, dt);
            }
            else Hitting = false;

            if (Stage != BeamStage.Idle) EmitViews(sim, p);
        }

        /// <summary>One controlled damage tick.</summary>
        protected abstract void BeamTick(GameSim sim, Player p, float intensity);
        /// <summary>Per-step (non-damaging) upkeep such as pulling or slowing.</summary>
        protected virtual void Sustain(GameSim sim, Player p, float dt) { }
        /// <summary>Publishes this step's beam segments for the presentation layer.</summary>
        protected abstract void EmitViews(GameSim sim, Player p);

        protected int ViewFlags(Player p) => p.Evolved ? 1 : 0;

        protected void MainView(Player p, float width, int flags)
        {
            float ox = p.X, oy = MuzzleY(p);
            float len = Stage == BeamStage.Charge ? 0.01f : EndT * (Stage == BeamStage.Release ? MathX.Clamp01(StageTime / ReleaseTime) : 1f);
            p.AddBeam(Type, Stage, ox, oy, ox + MathF.Cos(AimNow) * len, oy + MathF.Sin(AimNow) * len, width, Stage == BeamStage.Charge ? MathX.Clamp01(StageTime / ChargeTime) : Intensity,
                StageTime, p.WeaponLevel, Hitting, 0, flags | ViewFlags(p));
        }

        /// <summary>Distance from the muzzle to the top of the field along the aim direction.</summary>
        protected static float MaxLength(float oy, float angle)
        {
            float s = MathF.Sin(angle);
            return s > 0.2f ? (Field.HalfH + 0.5f - oy) / s : 16f;
        }
    }

    public static class WeaponFactory
    {
        public static PrimaryWeapon CreatePrimary(string id)
        {
            WeaponDef def = Content.Weapon(id);
            if (def == null || def.Slot != WeaponSlot.Primary) return null;
            PrimaryWeapon w;
            switch (id)
            {
                case "orange_vulcan": w = new OrangeVulcan(); break;
                case "bamboo_burst": w = new BambooBurst(); break;
                case "coconut_mortar": w = new CoconutMortar(); break;
                case "bubble_blaster": w = new BubbleBlaster(); break;
                case "star_seeker": w = new StarSeeker(); break;
                case "solar_lance": w = new SolarLance(); break;
                case "arc_lightning": w = new ArcLightning(); break;
                case "mystic_void": w = new MysticVoid(); break;
                case "frost_ray": w = new FrostRay(); break;
                case "verdant_pulse": w = new VerdantPulse(); break;
                case "phoenix_inferno": w = new PhoenixInferno(); break;
                case "prism_needle": w = new PrismNeedle(); break;
                default: return null;
            }
            w.Def = def;
            w.Tag = def.Index + 1;
            return w;
        }

        public static SecondaryWeapon CreateSecondary(string id)
        {
            WeaponDef def = Content.Weapon(id);
            if (def == null || def.Slot != WeaponSlot.Secondary) return null;
            SecondaryWeapon w;
            switch (id)
            {
                case "homing_missiles": w = new HomingMissiles(); break;
                case "orbiting_blades": w = new OrbitingBlades(); break;
                case "companion_drones": w = new CompanionDrones(); break;
                case "gravity_orbs": w = new GravityOrbs(); break;
                case "frost_mines": w = new FrostMines(); break;
                case "thunder_satellites": w = new ThunderSatellites(); break;
                case "star_bombs": w = new BouncingStarBombs(); break;
                case "orange_shield": w = new ShieldEmitter(); break;
                default: return null;
            }
            w.Def = def;
            w.Tag = def.Index + 1;
            return w;
        }
    }
}
