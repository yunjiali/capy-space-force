using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// A hostile (or neutral) entity on the field: fighters, turrets, obstacles, rescue pods, boss
    /// bodies and boss modules all share this record so that every weapon targets them uniformly.
    /// Instances are pooled by <see cref="GameSim"/>.
    /// </summary>
    public sealed class Enemy
    {
        public int Id;
        public EnemyDef Def;
        public bool Alive;

        public float X, Y, Vx, Vy, PrevX, PrevY;
        public float Radius;
        public float Hp, MaxHp;
        public float Age;
        public int State;
        public float StateTime;
        public float P0, P1, P2;
        public float TargetX, TargetY;
        public float SpawnX, SpawnY;
        public float Facing = MathX.DownAngle;

        public readonly float[] EmitterTimers = new float[6];
        public readonly int[] EmitterCounts = new int[6];
        public float CarrierTimer;
        public int CarrierSpawned;

        // ---- status effects --------------------------------------------------------------------
        public float BurnTime, BurnDps;
        public float BlackFlame;        // stacking burn from Black Flame Vortex
        public float Chill;             // 0..1 → slows; reaching 1 freezes
        public float FrozenTime;
        public float ShockTime;
        public float SoakTime;
        public float StunTime;
        public float PullX, PullY;      // displacement requested by gravity effects this step
        public bool Pulled;             // was inside a gravity effect this step
        public float SteamCooldown;
        public float FocusRamp;         // Solar Lance "Sun Focus"
        public float FocusDecay;
        public float BladeCooldown0, BladeCooldown1;  // per player orbiting-blade hit cooldown
        public float MarkTime;          // generic "marked" timer (static field, crystal refraction)
        public int LastBeamFrame;

        // ---- presentation helpers --------------------------------------------------------------
        public float HitFlash;
        public float Phase;             // 0..1 stealth visibility (1 = solid)

        // ---- flags -----------------------------------------------------------------------------
        public bool Elite;
        public bool ShieldedByGenerator;
        public bool Invulnerable;
        public float DamageTakenMul = 1f;
        public bool CountsForKills = true;
        public bool KilledByPlayer;
        public int LastHitOwner;
        public Element LastHitElement;

        // ---- boss linkage ----------------------------------------------------------------------
        public Boss Boss;
        public int ModuleIndex = -1;

        public bool IsBossPart => Boss != null;
        public bool IsFrozen => FrozenTime > 0f;
        public bool IsBurning => BurnTime > 0f;
        public bool IsSoaked => SoakTime > 0f;
        public bool IsShocked => ShockTime > 0f;
        public bool Targetable => Alive && !Invulnerable && Phase > 0.5f && (Def.Flags & (EnemyFlags.Indestructible | EnemyFlags.Friendly)) == 0;
        public bool OnScreen => X > -Field.HalfW - 0.2f && X < Field.HalfW + 0.2f && Y > -Field.HalfH - 0.2f && Y < Field.HalfH + 0.2f;

        public float SpeedMul
        {
            get
            {
                if (FrozenTime > 0f || StunTime > 0f) return 0f;
                return 1f - 0.6f * MathX.Clamp01(Chill);
            }
        }

        public void Reset(int id, EnemyDef def, float x, float y)
        {
            Id = id; Def = def; Alive = true;
            X = PrevX = SpawnX = x; Y = PrevY = SpawnY = y; Vx = Vy = 0f;
            Radius = def.Radius;
            Hp = MaxHp = def.Health;
            Age = 0f; State = 0; StateTime = 0f;
            P0 = def.P0; P1 = def.P1; P2 = def.P2;
            TargetX = x; TargetY = y;
            Facing = MathX.DownAngle;
            for (int i = 0; i < EmitterTimers.Length; i++) { EmitterTimers[i] = 0f; EmitterCounts[i] = 0; }
            for (int i = 0; i < def.Emitters.Length && i < EmitterTimers.Length; i++) EmitterTimers[i] = def.Emitters[i].FirstDelay;
            CarrierTimer = def.CarrierInterval; CarrierSpawned = 0;
            BurnTime = BurnDps = BlackFlame = Chill = FrozenTime = ShockTime = SoakTime = StunTime = 0f;
            PullX = PullY = 0f; Pulled = false;
            SteamCooldown = FocusRamp = FocusDecay = BladeCooldown0 = BladeCooldown1 = MarkTime = 0f;
            LastBeamFrame = 0;
            HitFlash = 0f; Phase = 1f;
            Elite = (def.Flags & EnemyFlags.Elite) != 0;
            ShieldedByGenerator = false; Invulnerable = false; DamageTakenMul = 1f;
            CountsForKills = (def.Flags & (EnemyFlags.Indestructible | EnemyFlags.Destructible | EnemyFlags.Friendly)) == 0;
            KilledByPlayer = false; LastHitOwner = 0; LastHitElement = Element.None;
            Boss = null; ModuleIndex = -1;
        }
    }
}
