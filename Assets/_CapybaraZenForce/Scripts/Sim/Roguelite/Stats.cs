using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Every tunable a roguelite upgrade can modify. Upgrades add to these values (one "stack" at a
    /// time) and gameplay systems read them, so an upgrade is functional exactly when the stat it
    /// writes is read by a system — which the test-suite verifies for every definition.
    /// </summary>
    public enum Stat
    {
        // ---- General perks: offence
        FireRate, Damage, CritChance, CritDamage, ArmourPierce, BlastRadius, ExtraProjectiles,
        // ---- General perks: defence
        ExtraShields, HitImmunity, MaxHealth, ShieldRegen, EmergencyRecovery, CollisionGuard,
        // ---- General perks: utility
        MoveSpeed, PickupRadius, XpGain, SpecialCooldown, DroneBoost, Rerolls,
        // ---- General perks: Zen
        ZenGain, ZenDuration, ZenRadius, ZenShockwaves, ZenUltimateDamage, ZenShieldRestore,
        // ---- Elemental cores
        CoreEmber, CoreFrost, CoreStorm, CoreSprout, CoreSunstone, CorePrism, CoreTidal,

        // ---- Orange Vulcan
        VulcanTwin, VulcanZest, VulcanPeel, VulcanPulp, VulcanOverjuice, VulcanEvo,
        // ---- Bamboo Burst
        BambooGrove, BambooSharp, BambooRear, BambooSplinter, BambooRapid, BambooEvo,
        // ---- Coconut Mortar
        CoconutCluster, CoconutBig, CoconutDouble, CoconutMilk, CoconutBounce, CoconutEvo,
        // ---- Bubble Blaster
        BubbleBig, BubbleBounce, BubbleFoam, BubblePop, BubbleSoap, BubbleEvo,
        // ---- Star Seeker
        StarMore, StarNova, StarComet, StarOrbit, StarWish, StarEvo,
        // ---- Solar Lance
        SolarPierce, SolarTwin, SolarRings, SolarFlare, SolarFocus, SolarEvo,
        // ---- Arc Lightning
        ArcChain, ArcFork, ArcStatic, ArcOvercharge, ArcBall, ArcEvo,
        // ---- Mystic Void
        VoidPull, VoidOrbs, VoidRift, VoidCollapse, VoidHelix, VoidEvo,
        // ---- Frost Ray
        FrostDeep, FrostShatter, FrostWide, FrostCrystal, FrostAura, FrostEvo,
        // ---- Verdant Pulse
        VerdantLeech, VerdantSeeds, VerdantHelix, VerdantBloom, VerdantTempo, VerdantEvo,
        // ---- Phoenix Inferno
        PhoenixWildfire, PhoenixBlast, PhoenixWings, PhoenixEmber, PhoenixHeat, PhoenixEvo,
        // ---- Prism Needle
        PrismRefract, PrismPulse, PrismFacet, PrismThrough, PrismSpectrum, PrismEvo,

        // ---- Secondary weapons: "Owned" is the weapon itself (0 = not equipped)
        MissileOwned, MissileSalvo, MissileWarhead, MissileSwarm,
        BladeOwned, BladeCount, BladeReach, BladeDeflect,
        DroneOwned, DroneCount, DroneLaser, DroneGuard,
        GravityOwned, GravityMass, GravityCrush, GravityBullets,
        MineOwned, MineCluster, MineFreeze, MineField,
        SatelliteOwned, SatelliteCount, SatelliteChain, SatelliteStorm,
        StarBombOwned, StarBombBounce, StarBombSplit, StarBombBig,
        ShieldEmitterOwned, ShieldEmitterFast, ShieldEmitterNova, ShieldEmitterReflect,

        // ---- Synergies
        SynSteam, SynConductive, SynThunderstorm, SynBlackFlame, SynCrystal, SynSolarBloom,
        SynHealingRain, SynFracture, SynMeteor, SynDroneNet, SynSingularityBlades, SynCelestial,

        // ---- Survival-only combinations
        SurvivalOverdrive, SurvivalScavenger, SurvivalLastStand,

        Count
    }

    /// <summary>Accumulated upgrade values for one player during one run.</summary>
    public sealed class ModifierSet
    {
        private readonly float[] _values = new float[(int)Stat.Count];

        public float this[Stat s]
        {
            get { return _values[(int)s]; }
            set { _values[(int)s] = value; }
        }

        public int Int(Stat s) => (int)Math.Round(_values[(int)s]);
        public bool Has(Stat s) => _values[(int)s] > 0.0001f;
        public void Add(Stat s, float v) { _values[(int)s] += v; }
        public void Clear() { Array.Clear(_values, 0, _values.Length); }

        public void CopyFrom(ModifierSet other) { Array.Copy(other._values, _values, _values.Length); }
    }

    public struct StatMod
    {
        public Stat stat;
        public float value;
        public StatMod(Stat stat, float value) { this.stat = stat; this.value = value; }
    }
}
