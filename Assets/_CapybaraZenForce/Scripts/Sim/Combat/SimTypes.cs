using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>The fixed combat rectangle. Identical on every platform so no display gains an advantage.</summary>
    public static class Field
    {
        public const float HalfW = 4.5f;
        public const float HalfH = 8f;
        public const float Width = HalfW * 2f;
        public const float Height = HalfH * 2f;
        /// <summary>Distance beyond the visible field at which projectiles are recycled.</summary>
        public const float CullMargin = 1.25f;
        /// <summary>Fixed simulation step (seconds).</summary>
        public const float Dt = 1f / 60f;

        public static bool Outside(float x, float y, float margin)
        {
            return x < -HalfW - margin || x > HalfW + margin || y < -HalfH - margin || y > HalfH + margin;
        }
    }

    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2, Impossible = 3 }

    public enum GameMode { Campaign = 0, Survival = 1, BossRush = 2, Practice = 3, StressTest = 4, Sandbox = 5 }

    /// <summary>Elemental tags used by weapons, statuses and synergies.</summary>
    [Flags]
    public enum Element
    {
        None = 0,
        Zen = 1 << 0,
        Fire = 1 << 1,
        Frost = 1 << 2,
        Lightning = 1 << 3,
        Gravity = 1 << 4,   // also "Void"
        Bubble = 1 << 5,    // also "Water"
        Nature = 1 << 6,
        Solar = 1 << 7,
        Prism = 1 << 8,
        Blast = 1 << 9,
        Star = 1 << 10,
        Missile = 1 << 11,
        Drone = 1 << 12,
        Blade = 1 << 13,
        Shield = 1 << 14
    }

    /// <summary>
    /// Enemy projectile silhouettes. Shape (not colour) carries meaning so that colour-blind and
    /// high-contrast modes stay readable: every hostile shape has a dark outline and a bright rim.
    /// </summary>
    public enum BulletShape : byte
    {
        Orb = 0,        // standard round shot
        Needle = 1,     // fast aimed shot
        Diamond = 2,    // slow, heavy shot
        Star = 3,       // bouncing / candy shot
        Ring = 4,       // hollow ring: delayed or reversible shot
        Shard = 5,      // crystal / ice
        Flame = 6,      // fire teardrop
        Bubble = 7,     // slow bubble
        Square = 8,     // cyber / block shot
        Bolt = 9,       // lightning shot
        Petal = 10,     // nature / seed
        Skull = 11      // nightmare shot (cute, not scary)
    }

    [Flags]
    public enum BulletFlags : byte
    {
        None = 0,
        Bounce = 1 << 0,          // bounces off the side walls
        GravityAffected = 1 << 1, // bent by gravity zones
        Reversible = 1 << 2,      // may reverse direction when a "reverse" event fires (Dream Wonderland)
        Unpurifiable = 1 << 3,    // survives Zen purification (rare, boss specials only)
        Destructible = 1 << 4,    // can be shot down by player fire
        Homing = 1 << 5,
        Big = 1 << 6,
        Chill = 1 << 7            // freeze attack: a hit costs no heart but chills the aircraft (slower for a moment)
    }

    /// <summary>Per-step player input, produced by the input layer, a bot, or a recorded replay.</summary>
    public struct InputFrame
    {
        /// <summary>Desired movement direction/strength, each axis in [-1, 1] (keyboard / stick).</summary>
        public float moveX, moveY;
        /// <summary>When true the aircraft is dragged by a pointer: <see cref="dragX"/>/<see cref="dragY"/> hold this step's relative delta in world units.</summary>
        public bool dragging;
        public float dragX, dragY;
        public bool fire;
        public bool special;
        public bool zen;
        /// <summary>Precision movement (slower, shows the hit-box) for expert play.</summary>
        public bool focus;
    }

    public enum SimEventType : byte
    {
        None = 0,
        ShotFired,          // i0 = player, i1 = weapon visual id
        EnemyHit,           // a = damage, i0 = enemy id, i1 = element flags
        EnemyKilled,        // i0 = enemy def index, i1 = flags (1 elite, 2 boss part)
        Explosion,          // a = radius, i0 = style
        PlayerHit,          // i0 = player, i1 = remaining hp
        PlayerShieldBreak,  // i0 = player
        PlayerShieldRegen,  // i0 = player
        PlayerDown,         // i0 = player
        PlayerRevived,      // i0 = player
        Graze,              // i0 = player
        PickupCollected,    // i0 = player, i1 = pickup kind
        LevelUp,            // i0 = player, i1 = new level
        UpgradeChosen,      // i0 = player, i1 = upgrade index
        SynergyDiscovered,  // i0 = player, i1 = synergy upgrade index
        WeaponEvolved,      // i0 = player
        ZenReady,           // i0 = player
        ZenActivated,       // i0 = player
        ZenEnded,           // i0 = player
        ZenNovaFired,       // i0 = player
        BulletsPurified,    // a = count
        SpecialUsed,        // i0 = player, i1 = aircraft index
        BossWarning,        // i0 = boss index
        BossIntro,          // i0 = boss index
        BossPhase,          // i0 = boss index, i1 = phase
        BossTelegraph,      // i0 = boss index, i1 = attack index
        BossDefeated,       // i0 = boss index
        ModuleDestroyed,    // i0 = boss index, i1 = module index
        HazardWarning,      // i0 = zone kind
        HazardActive,       // i0 = zone kind
        Story,              // i0 = story line index
        AnimalRescued,      // i0 = player
        ObjectiveComplete,  // i0 = objective index
        MissionComplete,
        MissionFailed,
        ChainLightning,     // x,y → a,b (segment), i0 = style
        Freeze,             // enemy frozen
        Shatter,
        SteamExplosion,
        BulletReverse,
        WaveSpawn,
        Heal,               // i0 = player
        ComboMilestone,     // i1 = combo
        CoopAbility,        // i0 = ability kind
        Checkpoint,
        ScreenShake,        // a = strength
        Flash,              // a = strength (respect reduced-flash setting in presentation)
        PlayerChilled       // i0 = player, a = seconds
    }

    public struct SimEvent
    {
        public SimEventType type;
        public float x, y, a, b;
        public int i0, i1;
    }

    /// <summary>Events emitted by the simulation for the presentation layer (VFX, audio, UI). Purely informational.</summary>
    public sealed class EventBuffer
    {
        private readonly List<SimEvent> _events = new List<SimEvent>(256);
        public int Count => _events.Count;
        public SimEvent this[int i] => _events[i];
        public bool Enabled = true;

        public void Add(SimEventType type, float x = 0f, float y = 0f, float a = 0f, float b = 0f, int i0 = 0, int i1 = 0)
        {
            if (!Enabled || _events.Count >= 4096) return;
            SimEvent e;
            e.type = type; e.x = x; e.y = y; e.a = a; e.b = b; e.i0 = i0; e.i1 = i1;
            _events.Add(e);
        }

        public void Clear() => _events.Clear();

        public int CountOf(SimEventType type)
        {
            int n = 0;
            for (int i = 0; i < _events.Count; i++) if (_events[i].type == type) n++;
            return n;
        }
    }

    public enum PickupKind : byte
    {
        Xp = 0,          // glowing mini orange
        XpBig = 1,       // star
        Coin = 2,        // orange coin
        Heart = 3,       // heals 1
        ShieldCell = 4,  // restores a shield pip
        ZenOrange = 5,   // special orange: big Zen boost
        Magnet = 6,      // vacuums every pickup
        Animal = 7,      // rescued friend
        Energy = 8,      // purified bullet → small xp + zen
        Bomb = 9,        // clears bullets
        SugarRush = 10,  // Candy Cosmos speed bonus
        Fragment = 11    // Zen Orange fragment (end of world)
    }

    public enum SimPhase : byte
    {
        Intro = 0,
        Playing = 1,
        UpgradeChoice = 2,
        Victory = 3,
        Defeat = 4
    }
}
