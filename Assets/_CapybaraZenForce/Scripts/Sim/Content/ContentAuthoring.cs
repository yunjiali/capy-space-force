using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>Terse factories for bullet patterns so that content tables read like a design sheet.</summary>
    internal static class Pat
    {
        private const float Down = -MathX.Pi * 0.5f;

        /// <summary>A stream of <paramref name="stack"/> shots straight at the player (re-aimed each shot).</summary>
        public static PatternDef Aimed(float speed, int stack = 1, float interval = 0.12f)
            => new PatternDef { Kind = PatternKind.Aimed, Count = 1, Bursts = stack, BurstInterval = interval, Speed = speed, Shape = BulletShape.Needle, FixedCount = true };

        /// <summary>A fan centred on the player (or straight down when <paramref name="aim"/> is false).</summary>
        public static PatternDef Fan(int count, float spread, float speed, bool aim = true)
            => new PatternDef { Kind = PatternKind.Fan, Count = count, Spread = spread, Speed = speed, AimAtPlayer = aim, Angle = Down };

        public static PatternDef Line(int count, float speed, float angle = Down)
            => new PatternDef { Kind = PatternKind.Line, Count = count, Speed = speed, Angle = angle, Shape = BulletShape.Needle };

        public static PatternDef Ring(int count, float speed)
            => new PatternDef { Kind = PatternKind.Ring, Count = count, Speed = speed };

        public static PatternDef Spiral(int arms, int bursts, float interval, float spin, float speed)
            => new PatternDef { Kind = PatternKind.Spiral, Count = arms, Bursts = bursts, BurstInterval = interval, Spin = spin, Speed = speed, FixedCount = true };

        public static PatternDef DoubleSpiral(int arms, int bursts, float interval, float spin, float speed)
            => new PatternDef { Kind = PatternKind.DoubleSpiral, Count = arms, Bursts = bursts, BurstInterval = interval, Spin = spin, Speed = speed, FixedCount = true };

        public static PatternDef Wave(int count, float spread, float speed, float amp, float freq)
            => new PatternDef { Kind = PatternKind.Wave, Count = count, Spread = spread, Speed = speed, WaveAmp = amp, WaveFreq = freq, Angle = Down };

        public static PatternDef Alternating(int count, float spread, float speed, int bursts, float interval)
            => new PatternDef { Kind = PatternKind.Alternating, Count = count, Spread = spread, Speed = speed, Bursts = bursts, BurstInterval = interval, Angle = Down };

        /// <summary>Shots that hang in a fan, then launch (optionally re-aimed at the player).</summary>
        public static PatternDef Delayed(int count, float spread, float placeSpeed, float delay, float releaseSpeed, bool reaim)
            => new PatternDef { Kind = PatternKind.Delayed, Count = count, Spread = spread, Speed = placeSpeed, Delay = delay, ReleaseSpeed = releaseSpeed, DelayReaim = reaim, Shape = BulletShape.Ring, Angle = Down };

        /// <summary>Slow seekers that track for a limited time, then fly straight.</summary>
        public static PatternDef Homing(int count, float speed, float turnRate, float trackTime)
            => new PatternDef { Kind = PatternKind.Homing, Count = count, Spread = 0.9f, Speed = speed, Homing = turnRate, HomingTime = trackTime, Shape = BulletShape.Diamond };

        /// <summary>A ring whose bullets curve, so the formation spins as it expands.</summary>
        public static PatternDef Rotating(int count, float speed, float turn)
            => new PatternDef { Kind = PatternKind.RotatingFormation, Count = count, Speed = speed, Turn = turn };

        public static PatternDef Expanding(int count, float speed, float accel)
            => new PatternDef { Kind = PatternKind.ExpandingRing, Count = count, Speed = speed, Accel = accel };

        /// <summary>Rows across the whole field with guaranteed, reachable gaps.</summary>
        public static PatternDef Wall(float speed, int rows, float rowInterval, int gaps = 1, float gapWidth = 1.7f)
            => new PatternDef { Kind = PatternKind.Wall, Speed = speed, Bursts = rows, BurstInterval = rowInterval, Gaps = gaps, GapWidth = gapWidth, Angle = Down, Shape = BulletShape.Square, OffsetY = 0f };

        public static PatternDef Curved(int count, float spread, float speed, float turn)
            => new PatternDef { Kind = PatternKind.Curved, Count = count, Spread = spread, Speed = speed, Turn = turn, Angle = Down };

        public static PatternDef Rain(int perBurst, float speed, int bursts, float interval)
            => new PatternDef { Kind = PatternKind.Rain, Count = perBurst, Speed = speed, Bursts = bursts, BurstInterval = interval, Spread = 0.25f };

        public static PatternDef Cross(int directions, float speed, int bursts = 1, float interval = 0.2f, float spin = 0f)
            => new PatternDef { Kind = PatternKind.Cross, Count = directions, Speed = speed, Bursts = bursts, BurstInterval = interval, Spin = spin, FixedCount = true };

        public static PatternDef Burst(int count, float cone, float speed, bool aim = true)
            => new PatternDef { Kind = PatternKind.Burst, Count = count, Spread = cone, Speed = speed, AimAtPlayer = aim, Angle = Down };

        /// <summary>A telegraphed beam. <paramref name="sweep"/> is radians per second (0 = fixed).</summary>
        public static PatternDef Laser(float width, float duration, float sweep = 0f, bool aim = false, float angle = Down)
            => new PatternDef { Kind = PatternKind.Laser, LaserWidth = width, LaserDuration = duration, LaserSweep = sweep, AimAtPlayer = aim, Angle = angle, FixedCount = true };

        public static PatternDef Seq(float interval, params PatternDef[] children)
            => new PatternDef { Kind = PatternKind.Sequence, Children = children, ChildInterval = interval };

        // ---- fluent modifiers --------------------------------------------------------------------
        public static PatternDef Look(this PatternDef p, BulletShape shape, int palette) { p.Shape = shape; p.Palette = (byte)palette; return p; }
        public static PatternDef Tier(this PatternDef p, int min, int max = 3) { p.MinTier = min; p.MaxTier = max; return p; }
        public static PatternDef Tele(this PatternDef p, float seconds) { p.Telegraph = seconds; return p; }
        public static PatternDef Rep(this PatternDef p, int bursts, float interval) { p.Bursts = bursts; p.BurstInterval = interval; return p; }
        public static PatternDef Spun(this PatternDef p, float spinPerBurst) { p.Spin = spinPerBurst; return p; }
        public static PatternDef Acc(this PatternDef p, float accel) { p.Accel = accel; return p; }
        public static PatternDef Off(this PatternDef p, float x, float y) { p.OffsetX = x; p.OffsetY = y; return p; }
        public static PatternDef Fixed(this PatternDef p) { p.FixedCount = true; return p; }
        public static PatternDef Flag(this PatternDef p, BulletFlags f) { p.Flags |= f; return p; }
        public static PatternDef Bouncy(this PatternDef p, int bounces) { p.Bounces = bounces; p.Flags |= BulletFlags.Bounce; return p; }
        /// <summary>Freeze attack: a hit chills (slows) the aircraft instead of costing a heart.</summary>
        public static PatternDef Chilling(this PatternDef p) { p.Flags |= BulletFlags.Chill; return p; }
        /// <summary>Bent by gravity wells on every difficulty.</summary>
        public static PatternDef Heavy(this PatternDef p) { p.Flags |= BulletFlags.GravityAffected; return p; }
        /// <summary>Turns around when the mission script fires a (telegraphed) Reverse event.</summary>
        public static PatternDef Reversing(this PatternDef p) { p.Flags |= BulletFlags.Reversible; return p; }
        public static PatternDef At(this PatternDef p, float angle) { p.Angle = angle; p.AimAtPlayer = false; return p; }
        public static PatternDef Step(this PatternDef p, float speedStep) { p.SpeedStep = speedStep; return p; }
        public static PatternDef Size(this PatternDef p, float radius) { p.Radius = radius; return p; }
        public static PatternDef Turn(this PatternDef p, float radPerSec) { p.Turn = radPerSec; return p; }
        public static PatternDef Weave(this PatternDef p, float amp, float freq) { p.WaveAmp = amp; p.WaveFreq = freq; return p; }

        public static EmitterDef Every(this PatternDef p, float interval, float firstDelay = 1.2f, int max = 0)
            => new EmitterDef { Pattern = p, Interval = interval, FirstDelay = firstDelay, MaxActivations = max };
    }

    /// <summary>Factories for hazard zones.</summary>
    internal static class Hz
    {
        public static ZoneSpawn Circle(ZoneKind kind, float x, float y, float radius, float telegraph, float duration, float strength = 0f)
            => new ZoneSpawn { Kind = kind, X = x, Y = y, Radius = radius, Telegraph = telegraph, Duration = duration, Strength = strength };

        public static ZoneSpawn AtPlayer(ZoneKind kind, float radius, float telegraph, float duration, float strength = 0f)
            => new ZoneSpawn { Kind = kind, AtPlayer = true, Radius = radius, Telegraph = telegraph, Duration = duration, Strength = strength };

        /// <summary>An oriented rectangle (barriers, gates, currents, gusts). Angle 0 = Width runs left–right.</summary>
        public static ZoneSpawn Rect(ZoneKind kind, float x, float y, float width, float height, float telegraph, float duration, float angle = 0f, float vx = 0f, float vy = 0f, float strength = 0f, float param = 0f)
            => new ZoneSpawn { Kind = kind, X = x, Y = y, Width = width, Height = height, Radius = MathX.Max(width, height) * 0.5f, Telegraph = telegraph, Duration = duration, Angle = angle, Vx = vx, Vy = vy, Strength = strength, Param = param };

        /// <summary>An expanding ring with <paramref name="gaps"/> safe openings, centred on the boss.</summary>
        public static ZoneSpawn Shockwave(float expandSpeed, int gaps, float gapHalfAngle, float telegraph, float duration, float band = 0.5f)
            => new ZoneSpawn { Kind = ZoneKind.Shockwave, AttachToBoss = true, Radius = 0.6f, Width = band, Height = gapHalfAngle, Param = gaps, Strength = expandSpeed, Telegraph = telegraph, Duration = duration };

        /// <summary>Rotating arms around the boss. Arms start <paramref name="inner"/> from the centre and reach <paramref name="outer"/>.</summary>
        public static ZoneSpawn Barrier(int arms, float inner, float outer, float thickness, float spin, float telegraph, float duration)
            => new ZoneSpawn { Kind = ZoneKind.RotatingBarrier, AttachToBoss = true, Radius = outer, Height = inner, Width = thickness, Param = arms, Spin = spin, Telegraph = telegraph, Duration = duration };

        /// <summary>A one-way portal for hostile shots: anything entering the ring at (x, y) leaves from (exitX, exitY).</summary>
        public static ZoneSpawn Portal(float x, float y, float exitX, float exitY, float radius, float telegraph, float duration)
            => new ZoneSpawn { Kind = ZoneKind.DreamPortal, X = x, Y = y, Width = exitX, Height = exitY, Radius = radius, Telegraph = telegraph, Duration = duration };

        /// <summary>A round candy bumper that hostile shots ricochet off (harmless to aircraft). Drifts with (vx, vy).</summary>
        public static ZoneSpawn Bumper(float x, float y, float radius, float telegraph, float duration, float vx = 0f, float vy = 0f)
            => new ZoneSpawn { Kind = ZoneKind.CandyBounce, X = x, Y = y, Radius = radius, Telegraph = telegraph, Duration = duration, Vx = vx, Vy = vy };

        /// <summary>A free-standing rotating barrier (world hazard).</summary>
        public static ZoneSpawn BarrierAt(float x, float y, int arms, float inner, float outer, float thickness, float spin, float telegraph, float duration, float vy = 0f)
            => new ZoneSpawn { Kind = ZoneKind.RotatingBarrier, X = x, Y = y, Radius = outer, Height = inner, Width = thickness, Param = arms, Spin = spin, Telegraph = telegraph, Duration = duration, Vy = vy };
    }

    /// <summary>Timeline builder: keeps a running clock so missions are authored as a readable script.</summary>
    internal sealed class Script
    {
        public readonly List<TimelineEvent> Events = new List<TimelineEvent>();
        private float _t;
        private int _min, _max = 3;

        public float Now => _t;
        public Script At(float time) { _t = time; return this; }
        public Script Wait(float seconds) { _t += seconds; return this; }
        /// <summary>Restricts the following events to a difficulty tier range until <see cref="AllTiers"/>.</summary>
        public Script Tiers(int min, int max = 3) { _min = min; _max = max; return this; }
        public Script AllTiers() { _min = 0; _max = 3; return this; }

        private TimelineEvent New(TimelineKind kind)
        {
            TimelineEvent e = new TimelineEvent { Time = _t, Kind = kind, MinTier = _min, MaxTier = _max };
            Events.Add(e);
            return e;
        }

        public Script Wave(string enemy, Formation formation, int count, float x = 0f, float spacing = 1.15f, float interval = 0.38f, float param = 0f)
        {
            TimelineEvent e = New(TimelineKind.Wave);
            e.EnemyId = enemy; e.Formation = formation; e.Count = count; e.X = x; e.Spacing = spacing; e.Interval = interval; e.Param = param;
            return this;
        }

        public Script Elite(string enemy, float x = 0f) { TimelineEvent e = New(TimelineKind.Elite); e.EnemyId = enemy; e.X = x; return this; }
        public Script Zone(ZoneSpawn zone) { New(TimelineKind.Zone).Zone = zone; return this; }
        public Script Pickup(PickupKind kind, float x) { TimelineEvent e = New(TimelineKind.Pickup); e.Pickup = kind; e.X = x; e.Y = Field.HalfH + 0.5f; return this; }
        public Script Rescue(float x) { TimelineEvent e = New(TimelineKind.Rescue); e.EnemyId = "rescue_pod"; e.X = x; return this; }
        public Script Story(int line) { New(TimelineKind.Story).StoryIndex = line; return this; }
        public Script Checkpoint(int index = 0) { New(TimelineKind.Checkpoint).StoryIndex = index; return this; }
        public Script Clear(float maxWait = 8f) { New(TimelineKind.WaitClear).Param = maxWait; return this; }
        public Script Reverse() { New(TimelineKind.Reverse); return this; }
        public Script MidBoss() { New(TimelineKind.MidBoss); return this; }
        public Script FinalBoss() { New(TimelineKind.FinalBoss); return this; }
    }

    public static partial class Content
    {
        // ---- shared helpers used by every world table ----------------------------------------------

        private static BossAttackDef Attack(string name, float telegraph, float duration, float rest, params PatternDef[] patterns)
            => new BossAttackDef { Name = name, Telegraph = telegraph, Duration = duration, Rest = rest, Patterns = patterns };

        private static BossAttackDef Tier(this BossAttackDef a, int min, int max = 3) { a.MinTier = min; a.MaxTier = max; return a; }
        private static BossAttackDef Zones(this BossAttackDef a, params ZoneSpawn[] zones) { a.Zones = zones; return a; }
        private static BossAttackDef Summon(this BossAttackDef a, string enemyId, int count) { a.SummonEnemyId = enemyId; a.SummonCount = count; return a; }
        private static BossAttackDef Moving(this BossAttackDef a, BossMoveKind move) { a.MoveOverride = move; return a; }
        private static BossAttackDef Shielded(this BossAttackDef a) { a.ShieldDuring = true; return a; }
        private static BossAttackDef Modules(this BossAttackDef a) { a.FromModules = true; return a; }

        private static BossPhaseDef Phase(string name, float healthShare, BossMoveKind move, float moveSpeed, string line, params BossAttackDef[] attacks)
            => new BossPhaseDef { Name = name, HealthFraction = healthShare, Move = move, MoveSpeed = moveSpeed, TransitionLine = line, Attacks = attacks };

        private static BossModuleDef Turret(string name, float x, float y, float radius, float healthShare, params EmitterDef[] emitters)
            => new BossModuleDef { Name = name, OffsetX = x, OffsetY = y, Radius = radius, HealthFraction = healthShare, Emitters = emitters };

        private static BossModuleDef ArmourPlate(string name, float x, float y, float radius, float healthShare)
            => new BossModuleDef { Name = name, OffsetX = x, OffsetY = y, Radius = radius, HealthFraction = healthShare, Armour = true };

        private static BossModuleDef WeakPoint(string name, float x, float y, float radius)
            => new BossModuleDef { Name = name, OffsetX = x, OffsetY = y, Radius = radius, HealthFraction = 1f, WeakPoint = true };

        private static ObjectiveDef Obj(ObjectiveKind kind, float target, string text) => new ObjectiveDef { Kind = kind, Target = target, Text = text };

        private static void BuildSharedEnemies()
        {
            // A cage with a stranded animal inside. Shooting it open frees the friend (never hurts them).
            Add(new EnemyDef
            {
                Id = "rescue_pod", Name = "Rescue Pod", Archetype = EnemyArchetype.RescuePod, Health = 16f, Radius = 0.5f, Speed = 1.25f, Move = MoveKind.Descend,
                Flags = EnemyFlags.Friendly | EnemyFlags.NoContactDamage | EnemyFlags.FreezeImmune | EnemyFlags.PullImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "rescue_pod", Colour = 0xFFE9B0, ColourAccent = 0xFF9A1F
            });
            // Practice target: a harmless balloon for the tutorial range.
            Add(new EnemyDef
            {
                Id = "target_balloon", Name = "Target Balloon", Archetype = EnemyArchetype.BasicFighter, Health = 30f, Radius = 0.42f, Speed = 1.2f, Move = MoveKind.Sine, P0 = 0.5f, P1 = 1.4f,
                Flags = EnemyFlags.NoContactDamage, Xp = 1, Score = 50, MeshId = "balloon", Colour = 0xFF6F91, ColourAccent = 0xFFFFFF
            });
            // The Beam Lab / hangar preview / balance-tool target: it never moves, never attacks and cannot be destroyed in practice.
            Add(new EnemyDef
            {
                Id = "training_dummy", Name = "Training Dummy", Archetype = EnemyArchetype.Obstacle, Health = 1e9f, Radius = 0.5f, Speed = 0f, Move = MoveKind.Still,
                Flags = EnemyFlags.NoContactDamage | EnemyFlags.PullImmune, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                MeshId = "dummy", Colour = 0xC9B79C, ColourAccent = 0xFF6F91
            });
        }

        private static void BuildWorlds()
        {
            // Campaign order. Each world lives in its own file under Content/Worlds and implements its hook.
            BuildWorld01();
            BuildWorld02();
            BuildWorld03();
            BuildWorld04();
            BuildWorld05();
            BuildWorld06();
            BuildWorld07();
            BuildWorld08();
            BuildWorld09();
            BuildWorld10();
            BuildWorld11();
            BuildWorld12();
        }

        static partial void BuildWorld02();   // emerald_amazon
        static partial void BuildWorld03();   // candy_cosmos
        static partial void BuildWorld04();   // ocean_of_dreams
        static partial void BuildWorld05();   // frost_kingdom
        static partial void BuildWorld06();   // volcano_realm
        static partial void BuildWorld07();   // sky_temple
        static partial void BuildWorld08();   // cyber_city
        static partial void BuildWorld09();   // asteroid_frontier
        static partial void BuildWorld10();   // gravity_galaxy
        static partial void BuildWorld11();   // dream_wonderland
        static partial void BuildWorld12();   // nightmare_citadel
    }
}
