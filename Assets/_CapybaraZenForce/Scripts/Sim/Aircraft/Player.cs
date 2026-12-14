using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>Per-player loadout and assistance options chosen before a mission.</summary>
    public sealed class PlayerSetup
    {
        public string AircraftId = "orange_fighter";
        public string PilotId = "classic_orange";
        public string PrimaryWeaponId;              // null = the aircraft's default
        public string[] SecondaryIds = Array.Empty<string>();
        public int[] ComponentLevels = new int[5];  // indexed by ComponentKind
        public string SkinId;
        // Accessibility / assistance (individual per player so a parent and child can differ)
        public bool AutoFire = true;
        public bool AutoZen;
        public bool AutoSpecial;
        public bool AimAssist;
        public bool BeginnerProtection;             // extra shield + longer immunity
        public float TouchSensitivity = 1f;
    }

    public enum BeamStage : byte { Idle = 0, Charge = 1, Release = 2, Expansion = 3, Sustain = 4, Dissipate = 5 }

    public enum BeamType : byte
    {
        SolarLance = 0, ArcLightning = 1, MysticVoid = 2, FrostRay = 3, VerdantPulse = 4, PhoenixInferno = 5, PrismNeedle = 6, ZenNova = 7,
        DroneLaser = 8
    }

    /// <summary>One visible friendly beam segment for this step; the presentation maps these onto pooled beam rigs.</summary>
    public struct BeamView
    {
        public BeamType type;
        public BeamStage stage;
        public float x0, y0, x1, y1;
        public float width;
        public float intensity;     // 0..1 lifecycle envelope
        public float stageTime;     // seconds in the current stage
        public int level;           // weapon level (drives extra layers)
        public bool hitting;        // the beam end is touching something (impact layer)
        public int slot;            // stable index within the weapon (main beam = 0, side beams 1..n)
        public int flags;           // weapon specific visual toggles (bit 0 evolved, 1 rings, 2 helix …)
    }

    public enum OrbiterKind : byte { Blade = 0, Drone = 1, Satellite = 2, Illusion = 3, ShieldOrb = 4 }

    /// <summary>A companion object positioned by a weapon this step (blades, drones, satellites, illusions).</summary>
    public struct Orbiter
    {
        public OrbiterKind kind;
        public float x, y, angle;
        public int slot;
    }

    public sealed class Player
    {
        public int Index;
        public PlayerSetup Setup;
        public AircraftDef Aircraft;
        public PilotDef Pilot;
        public RunRules Rules = new RunRules();

        // ---- kinematics
        public float X, Y, Vx, Vy, PrevX, PrevY;
        public float Bank;                  // -1..1 visual roll from lateral motion
        public float SlipperyTime;          // inside an ice zone: movement gains inertia
        public float PushX, PushY;          // environmental push accumulated this step
        public float SpeedBoostTime;        // sugar rush etc.
        public float WeaponsJammedTime;     // EMP
        public float ChilledTime;           // hit by a freeze attack: slower movement
        public bool Focus;

        // ---- survivability
        public int Hp, MaxHp;
        public int Shields, MaxShields;
        public float ShieldRegenTimer;
        public float Invuln;
        public bool Down;
        public float ReviveProgress;
        public int EmergencyCharges;
        public float NoHitTime;
        public int HitsTaken;
        public int ShieldsLost;             // hits absorbed by shield pips
        public float HitFlash;

        // ---- progression inside the run
        public readonly ModifierSet Mods = new ModifierSet();
        public int[] UpgradeStacks;
        public readonly List<UpgradeDef> Owned = new List<UpgradeDef>();
        public int Level = 1;
        public float Xp, XpToNext = 6f;
        public int PendingLevelUps;
        public readonly List<UpgradeDef> Choices = new List<UpgradeDef>(4);
        public int RerollsLeft = 1;
        public int RerollsGranted;
        public Element Elements;
        public int PrimaryUpgradesOwned;    // distinct upgrades of the primary family
        public bool Evolved;
        public int WeaponLevel = 1;         // 1 + stacks of primary upgrades (visual tier)

        // ---- weapons
        public PrimaryWeapon Primary;
        public readonly List<SecondaryWeapon> Secondaries = new List<SecondaryWeapon>(4);
        public readonly List<BeamView> Beams = new List<BeamView>(12);
        public readonly List<Orbiter> Orbiters = new List<Orbiter>(16);
        public bool CoopLink;               // a co-op combination is boosting this player right now
        public CoreEffects Cores;
        public float FireHeldTime;
        public bool Firing;

        // ---- special ability
        public float SpecialCooldown;       // remaining
        public float SpecialCooldownMax = 20f;
        public float SpecialActive;         // remaining active time
        public float SpecialT;              // time since activation
        public int SpecialCharges = 1;
        public float SpecialA, SpecialB;    // ability scratch values
        public int SpecialUses;
        public float SpecialLockout;        // brief re-trigger guard

        // ---- Zen
        public float Zen;
        public bool ZenActive;
        public float ZenTime;               // remaining
        public float ZenDuration;           // total of the current activation
        public float ZenNovaTime;           // remaining ultimate beam time
        public float ZenShockTimer;
        public float ZenTick, ZenFxTimer;   // ultimate damage tick / per-aircraft flourish timers
        public bool ZenNovaStarted;
        public float ZenHeldTime;           // seconds spent with a full meter (auto-Zen patience)
        public bool ZenReadyAnnounced;
        public int ZenUses;
        public int Grazes;
        public float GrazeFlash;

        // ---- derived stats (see RecomputeStats)
        public float DamageMul = 1f, FireRateMul = 1f, MoveSpeed = 6f, PickupRadius = 1.6f;
        public float CritChance = 0.05f, CritMul = 1.8f, ZenGainMul = 1f, XpMul = 1f, SecondaryMul = 1f;
        public float ShieldRegenTime = 12f, HitImmunity = 2f, BlastMul = 1f;
        public float HitboxRadius = 0.11f, GrazeRadius = 0.62f;

        // ---- statistics
        public int Kills;
        public float DamageDealt;
        public int CoinsCollected;
        public int AnimalsRescued;
        public float Healing;
        public long Score;

        public bool IsVulnerable => !Down && Invuln <= 0f && !ZenActive;
        public bool CanAct => !Down;
        public int Stacks(UpgradeDef u) => UpgradeStacks[u.Index];
        public int Stacks(string upgradeId) { var u = Content.Upgrade(upgradeId); return u == null ? 0 : UpgradeStacks[u.Index]; }
        public bool HasElement(Element e) => (Elements & e) != 0;

        public void AddBeam(BeamType type, BeamStage stage, float x0, float y0, float x1, float y1, float width, float intensity, float stageTime, int level, bool hitting, int slot, int flags = 0)
        {
            if (Beams.Count >= 12) return;
            BeamView b;
            b.type = type; b.stage = stage; b.x0 = x0; b.y0 = y0; b.x1 = x1; b.y1 = y1; b.width = width;
            b.intensity = intensity; b.stageTime = stageTime; b.level = level; b.hitting = hitting; b.slot = slot; b.flags = flags;
            Beams.Add(b);
        }

        public void AddOrbiter(OrbiterKind kind, float x, float y, float angle, int slot)
        {
            if (Orbiters.Count >= 16) return;
            Orbiter o; o.kind = kind; o.x = x; o.y = y; o.angle = angle; o.slot = slot;
            Orbiters.Add(o);
        }

        /// <summary>
        /// Rebuilds every derived stat from aircraft attributes, permanent components and run upgrades.
        /// Permanent components are deliberately modest (≈10–15 % in total) — see docs/WEAPON_BALANCE.md.
        /// </summary>
        public void RecomputeStats(DifficultyDef diff)
        {
            AircraftDef a = Aircraft;
            int[] comp = Setup.ComponentLevels ?? new int[5];
            float weaponMod = 1f + 0.02f * Level5(comp, ComponentKind.WeaponModule);
            float engineMod = 1f + 0.015f * Level5(comp, ComponentKind.Engine);
            float armourMod = 1f - 0.04f * Level5(comp, ComponentKind.Armour);
            float coreMod = 1f + 0.02f * Level5(comp, ComponentKind.EnergyCore);
            float droneMod = 1f + 0.03f * Level5(comp, ComponentKind.DroneModule);

            DamageMul = (1f + (a.Attack - 60) / 100f) * weaponMod * (1f + 0.10f * Mods[Stat.Damage]) * Rules.PlayerDamageMul;
            FireRateMul = (1f + (a.FireRate - 60) / 100f) * (1f + 0.10f * Mods[Stat.FireRate]);
            MoveSpeed = (6f + (a.Mobility - 60) * 0.055f) * engineMod * (1f + 0.08f * Mods[Stat.MoveSpeed]);
            PickupRadius = (1.6f + 0.1f * Level5(comp, ComponentKind.Engine)) * (1f + 0.4f * Mods[Stat.PickupRadius]);
            CritChance = 0.05f + 0.08f * Mods[Stat.CritChance] + 0.15f * Mods[Stat.PrismFacet];
            CritMul = 1.8f + 0.3f * Mods[Stat.CritDamage] + 0.25f * Mods[Stat.PrismFacet];
            ZenGainMul = (0.8f + a.Special / 300f) * coreMod * (1f + 0.2f * Mods[Stat.ZenGain]) * Rules.ZenGainMul;
            XpMul = 1f + 0.12f * Mods[Stat.XpGain];
            SecondaryMul = droneMod * (1f + 0.25f * Mods[Stat.DroneBoost]);
            BlastMul = 1f + 0.2f * Mods[Stat.BlastRadius];

            int baseShields = MathX.Clamp((a.Defence - 20) / 25, 0, 3);
            if (diff.Level == Difficulty.Impossible) baseShields = 0;
            int newMaxShields = baseShields + diff.StartShields + Mods.Int(Stat.ExtraShields) + (Setup.BeginnerProtection ? 1 : 0)
                                + (Mods.Has(Stat.ShieldEmitterOwned) ? 1 : 0);
            if (Rules.NoShields) newMaxShields = 0;
            if (newMaxShields > MaxShields) Shields += newMaxShields - MaxShields;
            MaxShields = newMaxShields;
            if (Shields > MaxShields) Shields = MaxShields;

            float regenBase = (15f - a.Defence / 12f) * armourMod * diff.ShieldRegenMul;
            regenBase *= MathF.Pow(0.8f, Mods[Stat.ShieldRegen]) * MathF.Pow(0.75f, Mods[Stat.ShieldEmitterFast]);
            ShieldRegenTime = MathX.Max(3f, regenBase);

            HitImmunity = diff.HitImmunity + 0.75f * Mods[Stat.HitImmunity] + (Setup.BeginnerProtection ? 1f : 0f)
                          + (Level5(comp, ComponentKind.Armour) >= 5 ? 0.25f : 0f);

            int newMaxHp = diff.PlayerHealth + Mods.Int(Stat.MaxHealth);
            if (Rules.MaxHpOverride > 0) newMaxHp = Rules.MaxHpOverride;
            if (newMaxHp > MaxHp) Hp += newMaxHp - MaxHp;
            MaxHp = newMaxHp;
            if (Hp > MaxHp) Hp = MaxHp;

            float cdBase = a.SpecialCooldown * (1.3f - a.Special / 200f) / (1f + 0.015f * Level5(comp, ComponentKind.EnergyCore));
            SpecialCooldownMax = MathX.Max(4f, cdBase * MathF.Pow(0.88f, Mods[Stat.SpecialCooldown]));

            HitboxRadius = a.HitboxRadius;
            GrazeRadius = 0.62f;
        }

        private static int Level5(int[] comp, ComponentKind kind)
        {
            int i = (int)kind;
            return comp != null && i < comp.Length ? MathX.Clamp(comp[i], 0, 5) : 0;
        }
    }
}
