using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    // =============================================================================================
    //  Data definitions. All content is addressed by a stable string Id; Index is the position in
    //  the content database table and is only valid for the lifetime of the process.
    // =============================================================================================

    public sealed class DifficultyDef
    {
        public Difficulty Level;
        public string Id, Name, Audience, Description;
        public int PlayerHealth;
        public float BulletSpeedMul;      // enemy projectile speed
        public float DensityMul;          // bullets per pattern
        public float FireIntervalMul;     // enemy attack frequency (>1 = slower)
        public int ComplexityTier;        // 0..3 gates the harder attack patterns
        public float TelegraphMul;        // warning duration
        public float EnemyHealthMul;      // deliberately close to 1: difficulty is about patterns, not sponges
        public float HeartDropMul;        // recovery opportunities
        public int StartShields;          // bonus shield pips
        public float ShieldRegenMul;      // shield availability (>1 = slower)
        public float HitImmunity;         // seconds of invulnerability after a hit
        public bool HitClearsBullets;     // beginner protection: a hit clears nearby bullets
        public float GrazeZenMul;
        public float ScoreMul;
        public float RewardMul;
        public float SafeGapMul;          // widens the safe gaps in walls and rings
        public bool AssistsDefaultOn;     // auto-Zen / aim-assist defaults
    }

    public enum AircraftSpecial
    {
        OrangeBurst, BambooBulletStorm, TropicalCarpetBomb, GuardianBubbleDome, ThunderOverload, RainbowDash,
        AbsoluteZero, PhoenixAscension, CosmicSingularity, EmeraldSanctuary, DreamscapeShift, SolarDominion
    }

    public sealed class AircraftDef
    {
        public int Index;
        public string Id, Name, Tagline, Description;
        public int Attack, FireRate, Mobility, Defence, Special;
        public string PrimaryWeaponId;          // default primary family
        public string[] AltPrimaryIds;          // other families this airframe may mount
        public string DefaultSecondaryId;       // may be null
        public AircraftSpecial SpecialAbility;
        public string SpecialName, SpecialDescription;
        public float SpecialCooldown;           // seconds at Special = 60
        public string ZenStyleId;               // Zen presentation + ultimate variant
        public string ZenUltimateName;
        public int UnlockCost;                  // Orange Coins (0 = starter)
        public string UnlockWorldId;            // must have cleared this world (null = none)
        public string DefaultPilotId;
        public float HitboxRadius = 0.11f;
        public uint ColourPrimary, ColourSecondary, ColourGlow; // 0xRRGGBB
        public int TotalPoints => Attack + FireRate + Mobility + Defence + Special;
    }

    public sealed class PilotDef
    {
        public int Index;
        public string Id, Name, Description, Quip;
        public int UnlockCost;              // coins
        public int UnlockCrystals;          // zen crystals
        public string UnlockAchievementId;  // alternative unlock (null = purchase only)
    }

    public enum WeaponSlot { Primary, Secondary }

    public sealed class WeaponDef
    {
        public int Index;
        public string Id, Name, Description;
        public WeaponSlot Slot;
        public Element Elements;
        public bool IsBeam;
        public string BeamId;               // premium beam visual (null for projectile weapons)
        public Stat OwnedStat;              // secondaries: stat that marks ownership
        public Stat EvoStat;                // primaries: evolution stat
        public string EvolutionName;
        public string[] UpgradeIds;         // the family's upgrade ids (filled by the content DB)
        public uint Colour;
    }

    public enum UpgradeCategory { Primary, Secondary, NewSecondary, Perk, Core, Synergy, Evolution, Survival, Consolation }
    public enum Rarity { Common = 0, Rare = 1, Epic = 2, Legendary = 3 }
    public enum PerkGroup { None, Offence, Defence, Utility, Zen }

    public sealed class UpgradeDef
    {
        public int Index;
        public string Id, Name, Description, Detail, Icon;
        public UpgradeCategory Category;
        public PerkGroup Group;
        public Rarity Rarity;
        public float Weight = 1f;
        public int MaxStacks = 1;
        public string WeaponId;                 // compatible weapon family (null = any)
        public string[] Requires = Array.Empty<string>();      // all of these upgrade ids
        public string[] Incompatible = Array.Empty<string>();  // none of these may be owned
        public int RequiresFamilyUpgrades;      // evolution: distinct upgrades of WeaponId that must be owned
        public Element NeedsElementA, NeedsElementB;           // synergy: one of each set must be present
        public string NeedsWeaponId;            // synergy that needs a specific weapon (Celestial Orange Cannon)
        public string UnlockCondition;          // profile unlock id (null = always available)
        public bool SurvivalOnly;
        public Element GrantsElements;
        public StatMod[] Mods = Array.Empty<StatMod>();
        public int MinPlayerLevel;
        // Instant effects (consolation cards offered only when the real pool is exhausted)
        public int InstantHeal, InstantCoins;
        public float InstantZen;
        public Stat[] RelevantStats = Array.Empty<Stat>();   // filled by the content DB: the stats this card writes
    }

    // ---------------------------------------------------------------------------------------------
    //  Bullet patterns
    // ---------------------------------------------------------------------------------------------

    public enum PatternKind
    {
        Aimed,          // one or more shots straight at the player
        Line,           // shots along a fixed direction
        Fan,            // spread centred on a direction
        Ring,           // full circle burst
        Spiral,         // rotating stream
        DoubleSpiral,   // two counter-rotating streams
        Wave,           // sine-weaving shots
        Alternating,    // odd/even offsets on successive bursts
        Delayed,        // shots that hang, then launch
        Homing,         // slow seekers (limited tracking time)
        RotatingFormation, // ring that spins as it expands
        ExpandingRing,  // accelerating ring
        Wall,           // row of shots with guaranteed safe gaps
        Curved,         // shots with angular velocity
        Rain,           // random drops from the top
        Cross,          // 4 / 8 fixed directions
        Burst,          // random cone
        Laser,          // telegraphed (optionally sweeping) beam
        Sequence        // child patterns executed in order
    }

    public sealed class PatternDef
    {
        public PatternKind Kind = PatternKind.Aimed;
        public int Count = 1;               // bullets per burst (scaled by difficulty density)
        public int Bursts = 1;              // bursts per activation
        public float BurstInterval = 0.12f;
        public float Speed = 4f;
        public float SpeedStep;             // added per burst (or per bullet for Aimed stacks)
        public float Spread = 0.6f;         // total arc (radians) for fans; cone for Burst
        public float Angle = MathX.DownAngle;
        public bool AimAtPlayer;            // base angle tracks the player at activation
        public float Spin;                  // radians added to the base angle per burst
        public float Accel;
        public float Turn;                  // bullet angular velocity (rad/s)
        public float Radius = 0.14f;
        public float Life = 9f;
        public float WaveAmp, WaveFreq;
        public float Delay;                 // hang time for Delayed
        public bool DelayReaim;             // re-aim at the player on release
        public float ReleaseSpeed;
        public float Homing, HomingTime;
        public BulletShape Shape = BulletShape.Orb;
        public byte Palette;                // index into the world's hostile palette
        public BulletFlags Flags;
        public int Bounces;
        public int Gaps = 1;                // Wall: number of safe gaps
        public float GapWidth = 1.5f;       // Wall: gap width in world units (scaled by SafeGapMul)
        public float OffsetX, OffsetY;      // muzzle offset from the emitter
        public int MinTier;                 // only used at ComplexityTier >= MinTier
        public int MaxTier = 3;             // and <= MaxTier
        public bool FixedCount;             // do not scale Count with difficulty (keeps safe gaps exact)
        public float Telegraph;             // seconds of warning before firing (scaled by TelegraphMul)
        // Laser specific
        public float LaserWidth = 0.5f, LaserLength = 20f, LaserDuration = 1.2f, LaserSweep;
        public PatternDef[] Children;       // Sequence
        public float ChildInterval = 0.4f;

        public PatternDef Clone() => (PatternDef)MemberwiseClone();
    }

    /// <summary>A pattern on a timer attached to an enemy.</summary>
    public sealed class EmitterDef
    {
        public PatternDef Pattern;
        public float FirstDelay = 1f;
        public float Interval = 2f;
        public int MaxActivations;          // 0 = unlimited
        public bool OnlyWhileOnScreen = true;
    }

    // ---------------------------------------------------------------------------------------------
    //  Enemies
    // ---------------------------------------------------------------------------------------------

    public enum EnemyArchetype
    {
        BasicFighter, FastInterceptor, HeavyFighter, Armoured, Sniper, ShieldGenerator, MissileLauncher,
        SupportDrone, BeamEmitter, Turret, Carrier, FormationLeader, Elite, EnvironmentalCreature,
        Obstacle, RescuePod, Generator, BossBody, BossModule
    }

    public enum MoveKind
    {
        Descend,        // straight down at Speed
        Sine,           // descend while weaving (P0 amplitude, P1 frequency)
        Swoop,          // enter from a side, arc across, leave (P0 direction)
        EnterHover,     // fly to (targetX, P0 = hover y) and hold, drifting (P1 hover time, then leave)
        Strafe,         // hover and slide side to side (P0 hover y, P1 range)
        Dive,           // approach, pause, then dive at the player
        Orbit,          // circle a point (P0 radius, P1 angular speed)
        ZigZag,         // sharp diagonal steps (P0 width)
        Kamikaze,       // accelerate towards the player
        Ground,         // scrolls with the terrain (turrets, obstacles)
        Bounce,         // bounces between the side walls while descending
        Teleport,       // blinks between positions (portals)
        Drift,          // slow drifting obstacle with constant velocity (P0 = vx)
        Chase,          // keeps a set distance above the player's x
        Boss,           // driven by the boss controller
        Still           // never moves (training dummies)
    }

    [Flags]
    public enum EnemyFlags
    {
        None = 0,
        Elite = 1 << 0,
        Armoured = 1 << 1,          // takes reduced damage unless pierced
        Shielded = 1 << 2,          // projects a shield to neighbours (shield generator)
        Ground = 1 << 3,
        NoContactDamage = 1 << 4,
        Indestructible = 1 << 5,    // moving obstacle
        Destructible = 1 << 6,      // counts as debris: no kill credit penalties
        Healer = 1 << 7,            // support drone: repairs neighbours
        Stealth = 1 << 8,           // hologram: phases in and out (untargetable while phased)
        FreezeImmune = 1 << 9,
        PullImmune = 1 << 10,
        Friendly = 1 << 11,         // rescue pod: destroying it frees an animal
        Objective = 1 << 12,        // generator etc.
        Large = 1 << 13
    }

    public sealed class EnemyDef
    {
        public int Index;
        public string Id, Name;
        public EnemyArchetype Archetype;
        public float Health = 10f;
        public float Radius = 0.4f;
        public float Speed = 2f;
        public MoveKind Move = MoveKind.Descend;
        public float P0, P1, P2;
        public EnemyFlags Flags;
        public float Armour;                 // fraction of damage ignored when Armoured (0..0.8)
        public EmitterDef[] Emitters = Array.Empty<EmitterDef>();
        public PatternDef DeathPattern;      // revenge bullets (Hard and above unless MinTier says otherwise)
        public string SpawnOnDeathId;        // splitting enemies
        public int SpawnOnDeathCount;
        public string CarrierSpawnId;        // carriers launch these
        public float CarrierInterval = 3f;
        public int CarrierMax = 4;
        public int Xp = 1;
        public int Score = 100;
        public float CoinChance = 0.08f;
        public float HeartChance = 0.01f;
        public string MeshId;                // procedural model id
        public uint Colour = 0xCC5544;
        public uint ColourAccent = 0xFFDD66;
        public float ContactDamage = 1f;
        public float ShieldRadius = 2.2f;    // shield generator / healer range
        public string WorldId;               // owning world (null = shared)
    }

    // ---------------------------------------------------------------------------------------------
    //  Bosses
    // ---------------------------------------------------------------------------------------------

    public enum BossMoveKind { Hover, Sweep, FigureEight, Charge, Circle, TeleportSpots, Bounce, Still, Chase }

    public sealed class BossAttackDef
    {
        public string Name;
        public PatternDef[] Patterns = Array.Empty<PatternDef>();
        public float Telegraph = 0.8f;      // warning before the first pattern
        public float Duration = 3f;         // time the attack occupies
        public float Rest = 1.2f;           // breathing room afterwards (a tactical opening)
        public int MinTier, MaxTier = 3;
        public string SummonEnemyId; public int SummonCount;
        public ZoneSpawn[] Zones = Array.Empty<ZoneSpawn>();
        public bool ShieldDuring;           // boss is shielded while this attack runs
        public BossMoveKind? MoveOverride;
        public bool FromModules;            // patterns also fire from living weapon modules
    }

    public sealed class BossModuleDef
    {
        public string Name;
        public float OffsetX, OffsetY;
        public float Radius = 0.5f;
        public float HealthFraction = 0.12f; // of boss total health
        public bool WeakPoint;               // takes bonus damage
        public bool Armour;                  // must be destroyed before the body is fully vulnerable
        public EmitterDef[] Emitters = Array.Empty<EmitterDef>();
        public string MeshId;
    }

    public sealed class BossPhaseDef
    {
        public string Name;
        public float HealthFraction = 0.5f;  // share of the boss's total health spent in this phase
        public BossMoveKind Move = BossMoveKind.Hover;
        public float MoveSpeed = 1.5f;
        public BossAttackDef[] Attacks = Array.Empty<BossAttackDef>();
        public string TransitionLine;        // short quip shown at phase start
        public float Scale = 1f;             // visual transformation
        public string FormId;                // visual form (transforming bosses)
    }

    public sealed class BossDef
    {
        public int Index;
        public string Id, Name, Title, WorldId, IntroLine, DefeatLine, Description;
        public bool IsFinal;
        public float Health = 1500f;
        public float Radius = 1.3f;
        public float HoverY = 4.6f;
        public BossPhaseDef[] Phases = Array.Empty<BossPhaseDef>();
        public BossModuleDef[] Modules = Array.Empty<BossModuleDef>();
        public string MeshId;
        public uint Colour, ColourAccent, ColourGlow;
        public string IntroStyle;            // unique introduction animation id
        public string SoundSet;
        public int CoinReward = 60;
        public int Score = 20000;
        // Filled by the content database: the enemy records used for the body and each module.
        public EnemyDef BodyDef;
        public EnemyDef[] ModuleDefs = Array.Empty<EnemyDef>();
    }

    // ---------------------------------------------------------------------------------------------
    //  Zones (hazards and persistent player effects)
    // ---------------------------------------------------------------------------------------------

    public enum ZoneKind
    {
        // Hostile / environmental
        LavaEruption, FireBarrier, Whirlpool, Current, WindGust, SlipperyIce, IceBarrier, LaserGate, EmpField,
        GravityWell, VineSweep, CandyBounce, DreamPortal, RotatingBarrier, Shockwave, Asteroid, SugarCloud, DarkPulse,
        // Friendly
        BubbleDome, Sanctuary, SplashPool, FrostField, BloomFlower, Singularity, VoidOrb, FractureLine, StalkPatch,
        BurnGround, ElectricField, HealingRain, SolarFlower, DroneLink
    }

    public struct ZoneSpawn
    {
        public ZoneKind Kind;
        public float X, Y, Radius, Width, Height, Angle, Vx, Vy, Telegraph, Duration, Spin, Strength;
        public float Param;                 // kind specific: shockwave gap count, barrier arm count, gate blink time …
        public bool AtPlayer;
        public bool AttachToBoss;           // X/Y are offsets from the boss and the zone follows it
    }

    // ---------------------------------------------------------------------------------------------
    //  Worlds
    // ---------------------------------------------------------------------------------------------

    public enum Formation { Single, Line, Column, V, InvertedV, Arc, Pincer, Stream, Grid, Circle, Staggered, Random }

    public enum TimelineKind { Wave, Zone, Pickup, Rescue, Story, MidBoss, FinalBoss, WaitClear, Checkpoint, Reverse, Elite }

    public sealed class TimelineEvent
    {
        public float Time;
        public TimelineKind Kind;
        public string EnemyId;
        public Formation Formation;
        public int Count = 1;
        public float X, Y = Field.HalfH + 1f, Spacing = 1.1f, Interval = 0.35f;
        public float Param;                 // formation specific (side, radius …)
        public ZoneSpawn Zone;
        public PickupKind Pickup;
        public int StoryIndex;
        public int MinTier, MaxTier = 3;
    }

    public enum ObjectiveKind { RescueAnimals, NoDamage, KillPercent, GrazeCount, UnderTime, UseZen, DestroyTargets, ComboReach, CollectCoins, NoSpecial }

    public sealed class ObjectiveDef
    {
        public ObjectiveKind Kind;
        public float Target;
        public string Text;
    }

    public sealed class WorldDef
    {
        public int Index;
        public string Id, Name, Subtitle, Description;
        public string[] EnemyIds = Array.Empty<string>();
        public string MidBossId, FinalBossId;
        public List<TimelineEvent> Timeline = new List<TimelineEvent>();
        public ObjectiveDef[] Objectives = Array.Empty<ObjectiveDef>();
        public string[] Story = Array.Empty<string>();      // short lines; index used by Story events
        public string[] MechanicNotes = Array.Empty<string>();
        public string FragmentName;
        public string MusicId;
        public string EnvironmentId;
        public uint[] HostilePalette = Array.Empty<uint>(); // bullet colours (shape still carries meaning)
        public uint SkyTop, SkyBottom, Ground, Accent, Fog;
        public float ScrollSpeed = 2.2f;
        public int CoinReward = 120;
        public string UnlocksAircraftId;
        public float EnemyHealthScale = 1f;                 // world progression
        public float BulletSpeedScale = 1f;
        public ZoneSpawn[] Hazards = Array.Empty<ZoneSpawn>();   // this world's signature hazards (Survival draws from these)
        public PickupKind BonusPickup = PickupKind.ZenOrange;     // world flavoured bonus drop
        public float Duration;                              // seconds of scripted timeline (filled by the content DB)
    }

    // ---------------------------------------------------------------------------------------------
    //  Permanent progression
    // ---------------------------------------------------------------------------------------------

    public enum ComponentKind { WeaponModule = 0, Engine = 1, Armour = 2, EnergyCore = 3, DroneModule = 4 }

    public sealed class ComponentDef
    {
        public ComponentKind Kind;
        public string Id, Name, Description;
        public int MaxLevel = 5;
        public int[] Costs;                 // coins per level (length MaxLevel)
        public string[] LevelNotes;
    }

    public enum AchievementKind
    {
        ClearWorld, ClearAllWorlds, DefeatBoss, DefeatAllBosses, NoDamageBoss, DiscoverSynergies, RescueAnimals,
        GrazeTotal, ZenActivations, SurvivalTime, BossRushClear, CoopClear, UnlockAircraft, EvolveWeapons, ComboReach,
        ClearOnDifficulty, CollectCoins, PlayAllAircraft
    }

    public sealed class AchievementDef
    {
        public int Index;
        public string Id, Name, Description;
        public AchievementKind Kind;
        public string TargetId;
        public int Target = 1;
        public int CoinReward, CrystalReward;
    }

    public sealed class SkinDef
    {
        public int Index;
        public string Id, Name, AircraftId;
        public uint ColourPrimary, ColourSecondary, ColourGlow;
        public int CostCoins, CostCrystals;
    }

    public sealed class BeamSkinDef
    {
        public string Id, Name, Description;
        public int CostCrystals;
        public float HueShift;
    }

    /// <summary>An optional challenge modifier for Survival and Boss Rush. Harder rules pay a reward bonus.</summary>
    public sealed class ModifierDef
    {
        public int Index;
        public string Id, Name, Description;
        public float RewardBonus;           // added to the run's reward multiplier (0.2 = +20 %)
        public float BulletSpeedMul = 1f, EnemyHealthMul = 1f, PlayerDamageMul = 1f, ZenGainMul = 1f, EliteChanceMul = 1f, FireIntervalMul = 1f;
        public int MaxHpOverride;           // 0 = unchanged
        public bool NoShields;
    }

    /// <summary>The combined effect of the active challenge modifiers for one run.</summary>
    public sealed class RunRules
    {
        public float BulletSpeedMul = 1f, EnemyHealthMul = 1f, PlayerDamageMul = 1f, ZenGainMul = 1f, EliteChanceMul = 1f, FireIntervalMul = 1f;
        public float RewardMul = 1f;
        public int MaxHpOverride;
        public bool NoShields;

        public static RunRules From(string[] modifierIds)
        {
            RunRules r = new RunRules();
            if (modifierIds == null) return r;
            for (int i = 0; i < modifierIds.Length; i++)
            {
                ModifierDef m = Content.Modifier(modifierIds[i]);
                if (m == null) continue;
                r.BulletSpeedMul *= m.BulletSpeedMul; r.EnemyHealthMul *= m.EnemyHealthMul; r.PlayerDamageMul *= m.PlayerDamageMul;
                r.ZenGainMul *= m.ZenGainMul; r.EliteChanceMul *= m.EliteChanceMul; r.FireIntervalMul *= m.FireIntervalMul;
                r.RewardMul += m.RewardBonus;
                if (m.MaxHpOverride > 0) r.MaxHpOverride = r.MaxHpOverride > 0 ? Math.Min(r.MaxHpOverride, m.MaxHpOverride) : m.MaxHpOverride;
                if (m.NoShields) r.NoShields = true;
            }
            return r;
        }
    }
}
