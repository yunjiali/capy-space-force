using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>Visual + behavioural family of a friendly projectile.</summary>
    public enum ShotKind : byte
    {
        OrangePellet = 0, OrangeSlice, PulpShot,
        BambooNeedle, BambooSplinter, BambooJavelin,
        Coconut, MiniCoconut,
        BubbleShot, MiniBubble, TidalBubble,
        StarShot, WishStar,
        Missile, MicroMissile, Meteor,
        DroneShot, DroneLaser,
        IceCrystal, IceShard,
        Seed, Ember, BallLightning, StarBomb,
        OrangeNovaShot, PhoenixWave, CelestialOrange, SunRay, PrismRay, Sparkle, FrostMine
    }

    [Flags]
    public enum ShotFlags : ushort
    {
        None = 0,
        ExplodeOnExpire = 1 << 0,
        Boomerang = 1 << 1,       // returns to its owner after half its life
        AbsorbBullets = 1 << 2,   // removes hostile bullets it touches (uses param as remaining capacity)
        WallBounce = 1 << 3,
        Burn = 1 << 4,
        Chill = 1 << 5,
        Soak = 1 << 6,
        Shock = 1 << 7,
        Notify = 1 << 8,          // the owning weapon receives OnShotHit / OnShotExpired callbacks
        PierceAll = 1 << 9,
        Pull = 1 << 10,           // drags small enemies along
        NoCrit = 1 << 11,
        Retarget = 1 << 12        // homing shots pick a new target after a hit
    }

    /// <summary>Which of the player's systems fired the shot (routes callbacks and damage bonuses).</summary>
    public enum ShotSource : byte { Primary = 0, Secondary = 1, Drone = 2, Special = 3, Core = 4, Synergy = 5, Zen = 6 }

    public struct PlayerShot
    {
        public float x, y, dirX, dirY, speed, accel, turn, radius, age, life, damage;
        public float homing;        // rad/s steering
        public float blast;         // explosion radius on impact (and on expiry with ExplodeOnExpire)
        public float status;        // burn dps / chill amount / soak time
        public float param;         // weapon specific
        public int pierce;          // further enemies this shot may pass through
        public int bounces;
        public int lastHitId;       // most recent enemy struck (slot 0 of the hit memory)
        public float lastHitAge;
        public int hitId1, hitId2, hitId3;          // older entries of the hit memory
        public float hitAge1, hitAge2, hitAge3;
        public int targetId;
        public int weaponTag;       // weapon specific discriminator
        public Element element;
        public ShotKind kind;
        public ShotFlags flags;
        public ShotSource source;
        public byte owner;

        /// <summary>A piercing shot may not strike the same enemy again for this long.</summary>
        public const float RehitDelay = 0.3f;

        /// <summary>True when this shot struck the enemy recently (a four-entry memory, so a shot passing through a cluster cannot ping-pong between targets).</summary>
        public bool RecentlyHit(int enemyId)
        {
            return (enemyId == lastHitId && lastHitAge < RehitDelay) || (enemyId == hitId1 && hitAge1 < RehitDelay)
                || (enemyId == hitId2 && hitAge2 < RehitDelay) || (enemyId == hitId3 && hitAge3 < RehitDelay);
        }

        public void RememberHit(int enemyId)
        {
            if (enemyId == lastHitId) { lastHitAge = 0f; return; }
            if (enemyId == hitId1) { hitAge1 = 0f; return; }
            if (enemyId == hitId2) { hitAge2 = 0f; return; }
            if (enemyId == hitId3) { hitAge3 = 0f; return; }
            hitId3 = hitId2; hitAge3 = hitAge2;
            hitId2 = hitId1; hitAge2 = hitAge1;
            hitId1 = lastHitId; hitAge1 = lastHitAge;
            lastHitId = enemyId; lastHitAge = 0f;
        }

        public void ForgetHits() { lastHitId = 0; hitId1 = 0; hitId2 = 0; hitId3 = 0; }

    }

    /// <summary>Pooled, centrally simulated friendly projectiles.</summary>
    public sealed class PlayerShotField
    {
        public readonly PlayerShot[] Items;
        public int Count;
        public int PeakCount;
        public int TotalSpawned;
        public int Dropped;

        public PlayerShotField(int capacity = 2048) { Items = new PlayerShot[capacity]; }
        public int Capacity => Items.Length;

        /// <summary>Adds a shot. The returned index is only valid until the next removal.</summary>
        public int Spawn(ref PlayerShot s)
        {
            if (Count >= Items.Length) { Dropped++; return -1; }
            if (s.radius <= 0f) s.radius = 0.12f;
            if (s.life <= 0f) s.life = 2.5f;
            s.age = 0f;
            s.lastHitId = 0; s.hitId1 = 0; s.hitId2 = 0; s.hitId3 = 0;
            Items[Count] = s;
            TotalSpawned++;
            Count++;
            if (Count > PeakCount) PeakCount = Count;
            return Count - 1;
        }

        public void RemoveAt(int i)
        {
            Count--;
            if (i != Count) Items[i] = Items[Count];
        }

        public void Clear() { Count = 0; }

        public static PlayerShot Make(int owner, ShotSource source, ShotKind kind, float x, float y, float angle, float speed, float damage, Element element)
        {
            PlayerShot s = default(PlayerShot);
            s.owner = (byte)owner;
            s.source = source;
            s.kind = kind;
            s.x = x; s.y = y;
            s.dirX = MathF.Cos(angle);
            s.dirY = MathF.Sin(angle);
            s.speed = speed;
            s.damage = damage;
            s.element = element;
            s.radius = 0.12f;
            s.life = 2.5f;
            return s;
        }
    }
}
