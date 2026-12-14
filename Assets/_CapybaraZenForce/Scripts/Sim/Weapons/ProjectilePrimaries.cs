using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    // =============================================================================================
    //  1. Orange Vulcan — rapid-fire energy pellets
    // =============================================================================================
    public sealed class OrangeVulcan : PrimaryWeapon
    {
        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            Cooldown -= dt;
            if (!firing || Cooldown > 0f) return;
            ModifierSet m = p.Mods;
            // Overjuiced: staying calm (firing without being hit) spins the squeezers up.
            float ramp = m.Has(Stat.VulcanOverjuice) ? MathX.Min(0.3f * m[Stat.VulcanOverjuice], p.FireHeldTime * 0.075f * m[Stat.VulcanOverjuice]) : 0f;
            Cooldown += 1f / (8f * p.FireRateMul * RateBoost(p) * (1f + ramp));
            if (Cooldown < 0f) Cooldown = 0f;
            Volley++;

            float aim = AimAngle(sim, p);
            float dmg = 3.6f * p.DamageMul;
            int barrels = 2 + 2 * m.Int(Stat.VulcanTwin) + Extra(p);
            int pierce = m.Int(Stat.VulcanZest);
            bool evo = m.Has(Stat.VulcanEvo);
            float y = MuzzleY(p);
            for (int i = 0; i < barrels; i++)
            {
                float off = (i - (barrels - 1) * 0.5f) * 0.2f;
                PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.OrangePellet, p.X + off, y - MathX.Abs(off) * 0.4f, aim, 19f, dmg, Element.Zen);
                s.pierce = pierce; s.life = 1.1f; s.radius = 0.11f; s.weaponTag = Tag;
                if (evo) s.flags |= ShotFlags.Notify;
                sim.Shots.Spawn(ref s);
            }
            int peel = m.Int(Stat.VulcanPeel);
            for (int i = 0; i < peel; i++)
            {
                float a = 0.2f + 0.18f * i;
                for (int side = -1; side <= 1; side += 2)
                {
                    PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.OrangePellet, p.X + side * 0.3f, y - 0.2f, aim + side * a, 18f, dmg * 0.7f, Element.Zen);
                    s.pierce = pierce; s.life = 1.0f; s.radius = 0.1f; s.weaponTag = Tag;
                    sim.Shots.Spawn(ref s);
                }
            }
            int pulp = m.Int(Stat.VulcanPulp);
            if (pulp > 0 && Volley % (9 - 2 * pulp) == 0)
            {
                PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.PulpShot, p.X, y, aim, 13f, dmg * 4.5f, Element.Zen | Element.Blast);
                s.radius = 0.28f; s.blast = 0.9f + 0.25f * pulp; s.life = 1.4f; s.flags = ShotFlags.ExplodeOnExpire; s.weaponTag = Tag;
                sim.Shots.Spawn(ref s);
            }
            if (evo && (Volley & 1) == 0)
            {
                // Citrus Cyclone: boomerang slices carve outward arcs and return.
                for (int side = -1; side <= 1; side += 2)
                {
                    PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.OrangeSlice, p.X + side * 0.35f, y - 0.1f, aim + side * 0.55f, 11f, dmg * 0.9f, Element.Zen);
                    s.turn = -side * 1.5f; s.flags = ShotFlags.PierceAll | ShotFlags.Boomerang; s.radius = 0.3f; s.life = 1.7f; s.weaponTag = Tag;
                    sim.Shots.Spawn(ref s);
                }
            }
            sim.Events.Add(SimEventType.ShotFired, p.X, y, 0f, 0f, p.Index, 100);
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey)
        {
            // Evolved pellets burst into three zest shards (shards never split again).
            if (s.kind != ShotKind.OrangePellet || s.param != 0f) return;
            float baseA = MathF.Atan2(s.dirY, s.dirX);
            for (int i = -1; i <= 1; i++)
            {
                PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.OrangePellet, ex, ey, baseA + i * 0.55f, 15f, s.damage * 0.3f, Element.Zen);
                c.param = 1f; c.life = 0.35f; c.radius = 0.08f; c.lastHitId = e.Id; c.flags = ShotFlags.NoCrit;
                int idx = sim.Shots.Spawn(ref c);
                if (idx >= 0) sim.Shots.Items[idx].lastHitId = e.Id;
            }
        }
    }

    // =============================================================================================
    //  2. Bamboo Burst — piercing multi-directional needles
    // =============================================================================================
    public sealed class BambooBurst : PrimaryWeapon
    {
        private int _repeats;
        private float _repeatTimer;
        private float _ringTimer = 3f;

        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            ModifierSet m = p.Mods;
            Cooldown -= dt;
            if (_repeats > 0)
            {
                _repeatTimer -= dt;
                if (_repeatTimer <= 0f) { _repeats--; _repeatTimer = 0.085f; FireVolley(sim, p, 0.8f); }
            }
            if (m.Has(Stat.BambooEvo) && firing)
            {
                _ringTimer -= dt;
                if (_ringTimer <= 0f)
                {
                    _ringTimer = 3f / RateBoost(p);
                    // Bamboo Forest: a full ring of javelins.
                    for (int i = 0; i < 14; i++) Needle(sim, p, p.X, p.Y, MathX.Tau * i / 14f, 5.5f * p.DamageMul, true);
                }
            }
            if (!firing || Cooldown > 0f) return;
            Cooldown += 1f / (4f * p.FireRateMul * RateBoost(p));
            if (Cooldown < 0f) Cooldown = 0f;
            Volley++;
            FireVolley(sim, p, 1f);
            _repeats = m.Int(Stat.BambooRapid);
            _repeatTimer = 0.085f;
            sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, 101);
        }

        private void FireVolley(GameSim sim, Player p, float dmgMul)
        {
            ModifierSet m = p.Mods;
            float aim = AimAngle(sim, p);
            int ways = 3 + 2 * m.Int(Stat.BambooGrove) + Extra(p);
            float spread = 0.42f + 0.2f * m[Stat.BambooGrove];
            float dmg = 5.5f * p.DamageMul * (1f + 0.1f * m[Stat.BambooSharp]) * dmgMul;
            bool evo = m.Has(Stat.BambooEvo);
            float y = MuzzleY(p);
            for (int i = 0; i < ways; i++)
            {
                float f = ways > 1 ? (float)i / (ways - 1) - 0.5f : 0f;
                Needle(sim, p, p.X + f * 0.5f, y, aim + f * spread, dmg, evo);
            }
            if (m.Has(Stat.BambooRear))
            {
                Needle(sim, p, p.X - 0.2f, p.Y - 0.3f, MathX.DownAngle - 0.35f, dmg, false);
                Needle(sim, p, p.X + 0.2f, p.Y - 0.3f, MathX.DownAngle + 0.35f, dmg, false);
                Needle(sim, p, p.X - 0.3f, p.Y, MathX.Pi, dmg, false);
                Needle(sim, p, p.X + 0.3f, p.Y, 0f, dmg, false);
            }
        }

        private void Needle(GameSim sim, Player p, float x, float y, float angle, float dmg, bool javelin)
        {
            ModifierSet m = p.Mods;
            PlayerShot s = NewShot(p, ShotSource.Primary, javelin ? ShotKind.BambooJavelin : ShotKind.BambooNeedle, x, y, angle, 16f, dmg, Element.Nature);
            s.pierce = 2 + 2 * m.Int(Stat.BambooSharp);
            s.life = javelin ? 1.5f : 0.95f; s.radius = 0.1f; s.weaponTag = Tag;
            if (javelin) s.flags |= ShotFlags.PierceAll | ShotFlags.Boomerang | ShotFlags.Notify;
            if (m.Has(Stat.BambooSplinter)) s.flags |= ShotFlags.Notify;
            sim.Shots.Spawn(ref s);
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey)
        {
            if (s.kind == ShotKind.BambooJavelin && s.param == 0f && sim.Zones.CountOf(ZoneKind.StalkPatch) < 10)
            {
                // The first thing a javelin strikes sprouts a bamboo thicket.
                s.param = 1f;
                Zone z = sim.Zones.Spawn(ZoneKind.StalkPatch, ex, ey, 0.6f, 0f, 2.6f, 3f * p.DamageMul, p.Index);
                if (z != null) z.Vy = -sim.World.ScrollSpeed * 0.3f;
            }
            if (s.kind != ShotKind.BambooSplinter && p.Mods.Has(Stat.BambooSplinter) && s.pierce == 0 && (s.flags & ShotFlags.PierceAll) == 0) Splinter(sim, p, ref s, e.Id);
        }

        public override void OnShotExpired(GameSim sim, Player p, ref PlayerShot s, bool inField)
        {
            if (inField && s.kind == ShotKind.BambooNeedle && p.Mods.Has(Stat.BambooSplinter)) Splinter(sim, p, ref s, 0);
        }

        private void Splinter(GameSim sim, Player p, ref PlayerShot s, int ignoreId)
        {
            int n = 2 * p.Mods.Int(Stat.BambooSplinter);
            float baseA = MathF.Atan2(s.dirY, s.dirX);
            for (int i = 0; i < n; i++)
            {
                float f = (float)i / (n - 1) - 0.5f;
                PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.BambooSplinter, s.x, s.y, baseA + f * 1.3f, 14f, s.damage * 0.5f, Element.Nature);
                c.life = 0.45f; c.radius = 0.08f; c.pierce = 1; c.flags = ShotFlags.NoCrit;
                int idx = sim.Shots.Spawn(ref c);
                if (idx >= 0) sim.Shots.Items[idx].lastHitId = ignoreId;
            }
        }
    }

    // =============================================================================================
    //  3. Coconut Mortar — lobbed explosives
    // =============================================================================================
    public sealed class CoconutMortar : PrimaryWeapon
    {
        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            Cooldown -= dt;
            if (!firing || Cooldown > 0f) return;
            ModifierSet m = p.Mods;
            Cooldown += 1f / (1.3f * p.FireRateMul * RateBoost(p));
            if (Cooldown < 0f) Cooldown = 0f;
            Volley++;

            // Range finder: the shell is fused to burst at the nearest target ahead.
            Enemy target = null; float best = float.MaxValue;
            for (int i = 0; i < sim.Enemies.Count; i++)
            {
                Enemy e = sim.Enemies[i];
                if (!e.Targetable || !e.OnScreen || e.Y < p.Y + 0.8f) continue;
                float d = MathX.Abs(e.X - p.X) * 2.2f + (e.Y - p.Y);
                if (d < best) { best = d; target = e; }
            }
            float aim = MathX.UpAngle, range = 7f;
            if (target != null)
            {
                float want = MathF.Atan2(target.Y - p.Y, target.X - p.X);
                aim = MathX.UpAngle + MathX.Clamp(MathX.AngleDelta(MathX.UpAngle, want), -0.5f, 0.5f);
                range = MathX.Clamp(MathF.Sqrt(MathX.Sqr(target.X - p.X) + MathX.Sqr(target.Y - p.Y)), 2.5f, 12f);
            }

            int count = 1 + m.Int(Stat.CoconutDouble) + Extra(p);
            bool giant = m.Has(Stat.CoconutEvo) && Volley % 4 == 0;
            for (int i = 0; i < count; i++)
            {
                float f = count > 1 ? (float)i / (count - 1) - 0.5f : 0f;
                Lob(sim, p, p.X + f * 0.6f, MuzzleY(p), aim + f * 0.45f, range, (count > 1 ? 22f : 28f) * p.DamageMul, giant && i == count / 2, m.Int(Stat.CoconutBounce));
            }
            sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, 102);
        }

        private void Lob(GameSim sim, Player p, float x, float y, float angle, float range, float dmg, bool giant, int bounces)
        {
            const float speed = 10f;
            PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.Coconut, x, y, angle, speed, dmg * (giant ? 2.5f : 1f), Element.Blast);
            s.blast = 1.1f * (1f + 0.3f * p.Mods[Stat.CoconutBig]) * (giant ? 1.8f : 1f);
            s.radius = giant ? 0.4f : 0.24f;
            s.life = range / speed;
            s.flags = ShotFlags.ExplodeOnExpire | ShotFlags.Notify | ShotFlags.NoCrit;
            s.param = giant ? 2f : 0f;
            s.bounces = bounces;
            s.weaponTag = Tag;
            sim.Shots.Spawn(ref s);
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey) { if (s.kind == ShotKind.Coconut) Burst(sim, p, ref s, e); }
        public override void OnShotExpired(GameSim sim, Player p, ref PlayerShot s, bool inField) { if (inField && s.kind == ShotKind.Coconut) Burst(sim, p, ref s, null); }

        private void Burst(GameSim sim, Player p, ref PlayerShot s, Enemy hit)
        {
            ModifierSet m = p.Mods;
            float x = s.x, y = s.y, dmg = s.damage, blast = s.blast * p.BlastMul;
            bool giant = s.param >= 2f;
            int cluster = m.Int(Stat.CoconutCluster);
            if (cluster > 0)
            {
                int n = 2 + 2 * cluster;
                for (int i = 0; i < n; i++)
                {
                    float a = MathX.Tau * i / n + 0.4f;
                    PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.MiniCoconut, x, y, a, 6.5f, dmg * 0.22f, Element.Blast);
                    c.blast = 0.6f; c.life = 0.28f; c.radius = 0.14f; c.flags = ShotFlags.ExplodeOnExpire | ShotFlags.NoCrit;
                    int idx = sim.Shots.Spawn(ref c);
                    if (idx >= 0 && hit != null) sim.Shots.Items[idx].lastHitId = hit.Id;
                }
            }
            if (m.Has(Stat.CoconutMilk) && sim.Zones.CountOf(ZoneKind.SplashPool) < 6)
            {
                Zone z = sim.Zones.Spawn(ZoneKind.SplashPool, x, y, blast * 0.9f, 0f, 3f, 2.2f * m[Stat.CoconutMilk] * p.DamageMul, p.Index);
                if (z != null) z.Vy = -sim.World.ScrollSpeed * 0.3f;
            }
            if (giant)
            {
                // Tropical Thunder Nut: the shockwave sweeps hostile bullets away and rattles survivors.
                sim.PurifyCircle(p, x, y, blast);
                sim.Events.Add(SimEventType.ScreenShake, x, y, 0.35f);
                for (int i = 0; i < sim.Enemies.Count; i++)
                {
                    Enemy o = sim.Enemies[i];
                    if (o.Targetable && MathX.Sqr(o.X - x) + MathX.Sqr(o.Y - y) < blast * blast) sim.Stun(o, 0.6f);
                }
            }
            if (s.bounces > 0)
            {
                Enemy next = sim.NearestEnemy(x, y, 6f, hit);
                if (next != null)
                {
                    float a = MathF.Atan2(next.Y - y, next.X - x);
                    float range = MathF.Sqrt(MathX.Sqr(next.X - x) + MathX.Sqr(next.Y - y));
                    PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.Coconut, x, y, a, 10f, dmg * 0.55f, Element.Blast);
                    c.blast = s.blast; c.radius = 0.22f; c.life = MathX.Max(0.15f, range / 10f);
                    c.flags = ShotFlags.ExplodeOnExpire | ShotFlags.Notify | ShotFlags.NoCrit;
                    c.bounces = s.bounces - 1; c.weaponTag = Tag;
                    int idx = sim.Shots.Spawn(ref c);
                    if (idx >= 0 && hit != null) sim.Shots.Items[idx].lastHitId = hit.Id;
                }
            }
        }
    }

    // =============================================================================================
    //  4. Bubble Blaster — bouncing, bursting bubbles
    // =============================================================================================
    public sealed class BubbleBlaster : PrimaryWeapon
    {
        private float _tidal = 3.5f;

        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            ModifierSet m = p.Mods;
            Cooldown -= dt;
            if (m.Has(Stat.BubbleEvo) && firing)
            {
                _tidal -= dt;
                if (_tidal <= 0f)
                {
                    _tidal = 3.5f;
                    // Tidal Bubble: a slow wall of giant bubbles that drinks hostile fire.
                    for (int i = -2; i <= 2; i++)
                    {
                        PlayerShot s = NewShot(p, ShotSource.Primary, ShotKind.TidalBubble, p.X + i * 0.95f, p.Y + 0.4f, MathX.UpAngle, 4f, 16f * p.DamageMul, Element.Bubble);
                        s.radius = 0.5f; s.life = 4f; s.flags = ShotFlags.PierceAll | ShotFlags.AbsorbBullets | ShotFlags.Soak | ShotFlags.NoCrit; s.param = 12f; s.status = 4f; s.weaponTag = Tag;
                        sim.Shots.Spawn(ref s);
                    }
                    sim.Events.Add(SimEventType.Explosion, p.X, p.Y, 2.5f, 0f, 9);
                }
            }
            if (!firing || Cooldown > 0f) return;
            Cooldown += 1f / (3f * p.FireRateMul * RateBoost(p));
            if (Cooldown < 0f) Cooldown = 0f;
            Volley++;
            float aim = AimAngle(sim, p);
            int main = 1 + Extra(p);
            for (int i = 0; i < main; i++)
            {
                float f = main > 1 ? (float)i / (main - 1) - 0.5f : 0f;
                Bubble(sim, p, p.X + f * 0.5f, MuzzleY(p), aim + f * 0.3f + ((Volley & 1) == 0 ? 0.06f : -0.06f), 1f, false);
            }
            int foam = 2 * m.Int(Stat.BubbleFoam);
            for (int i = 0; i < foam; i++)
            {
                float f = (float)i / (foam - 1) - 0.5f;
                Bubble(sim, p, p.X + f * 0.4f, MuzzleY(p), aim + f * 0.7f, 0.5f, true);
            }
            sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, 103);
        }

        private void Bubble(GameSim sim, Player p, float x, float y, float angle, float scale, bool mini)
        {
            ModifierSet m = p.Mods;
            float big = 1f + 0.25f * m[Stat.BubbleBig];
            PlayerShot s = NewShot(p, ShotSource.Primary, mini ? ShotKind.MiniBubble : ShotKind.BubbleShot, x, y, angle, mini ? 9f : 7.5f, 13f * p.DamageMul * scale, Element.Bubble);
            s.radius = (mini ? 0.15f : 0.26f) * big;
            s.blast = (mini ? 0.35f : 0.55f) * big;
            s.life = 2.6f; s.bounces = 1 + 2 * m.Int(Stat.BubbleBounce);
            s.flags = ShotFlags.WallBounce | ShotFlags.Soak | ShotFlags.ExplodeOnExpire | ShotFlags.Notify | ShotFlags.NoCrit;
            s.status = 3f;
            if (m.Has(Stat.BubbleSoap) && !mini) { s.flags |= ShotFlags.AbsorbBullets; s.param = 2f * m[Stat.BubbleSoap]; }
            // Seeking bubbles bunch up on one target, which costs spread; the evolved bubble hits harder to make up for it.
            if (m.Has(Stat.BubbleEvo)) { s.homing = 2.6f; s.damage *= 1.45f; }
            s.weaponTag = Tag;
            sim.Shots.Spawn(ref s);
        }

        public override void OnShotBounce(GameSim sim, Player p, ref PlayerShot s) { s.damage *= 1.25f; }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey)
        {
            if (s.kind == ShotKind.TidalBubble) return;
            // Big Bubbles briefly trap what they hit (a slow, never a hard freeze).
            if (p.Mods.Has(Stat.BubbleBig) && e.Chill < 0.45f) sim.ApplyChill(e, 0.15f * p.Mods[Stat.BubbleBig], p, false);
            Pop(sim, p, ref s, e.Id);
        }

        public override void OnShotExpired(GameSim sim, Player p, ref PlayerShot s, bool inField) { if (inField && s.kind != ShotKind.TidalBubble) Pop(sim, p, ref s, 0); }

        private void Pop(GameSim sim, Player p, ref PlayerShot s, int ignoreId)
        {
            int pop = p.Mods.Int(Stat.BubblePop);
            if (pop <= 0 || s.kind != ShotKind.BubbleShot) return;
            int n = 1 + 2 * pop;
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n + 0.3f;
                PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.MiniBubble, s.x, s.y, a, 6f, s.damage * 0.5f, Element.Bubble);
                c.radius = 0.14f; c.blast = 0.35f; c.life = 0.5f; c.status = 3f;
                c.flags = ShotFlags.Soak | ShotFlags.ExplodeOnExpire | ShotFlags.NoCrit;
                int idx = sim.Shots.Spawn(ref c);
                if (idx >= 0) sim.Shots.Items[idx].lastHitId = ignoreId;
            }
        }
    }

    // =============================================================================================
    //  5. Star Seeker — homing celestial projectiles
    // =============================================================================================
    public sealed class StarSeeker : PrimaryWeapon
    {
        private int _starCount;
        private float _nova = 5f;

        public override void Step(GameSim sim, Player p, float dt, bool firing)
        {
            ModifierSet m = p.Mods;
            Cooldown -= dt;
            if (m.Has(Stat.StarEvo) && firing)
            {
                _nova -= dt;
                if (_nova <= 0f)
                {
                    _nova = 5f;
                    for (int i = 0; i < 12; i++) Star(sim, p, MathX.Tau * i / 12f, 8f * p.DamageMul, false, 1f);
                    sim.Events.Add(SimEventType.Explosion, p.X, p.Y, 1.6f, 0f, 10);
                }
            }
            if (!firing || Cooldown > 0f) return;
            Cooldown += 1f / (2.5f * p.FireRateMul * RateBoost(p));
            if (Cooldown < 0f) Cooldown = 0f;
            Volley++;
            int stars = 2 + m.Int(Stat.StarMore) + Extra(p);
            int wish = m.Int(Stat.StarWish);
            for (int i = 0; i < stars; i++)
            {
                float f = stars > 1 ? (float)i / (stars - 1) - 0.5f : 0f;
                _starCount++;
                bool big = wish > 0 && _starCount % (14 - 4 * wish) == 0;
                Star(sim, p, MathX.UpAngle + f * 1.1f, 8.5f * p.DamageMul, big, 0f);
            }
            sim.Events.Add(SimEventType.ShotFired, p.X, p.Y, 0f, 0f, p.Index, 104);
        }

        private void Star(GameSim sim, Player p, float angle, float dmg, bool wish, float childMark)
        {
            ModifierSet m = p.Mods;
            PlayerShot s = NewShot(p, ShotSource.Primary, wish ? ShotKind.WishStar : ShotKind.StarShot, p.X, p.Y + 0.3f, angle, 10f * (1f + 0.1f * m[Stat.StarComet]), dmg * (wish ? 3f : 1f), Element.Star);
            s.homing = 5.5f; s.life = 2.3f; s.radius = wish ? 0.26f : 0.15f; s.accel = 6f;
            s.blast = wish ? 0.9f : (m.Has(Stat.StarNova) ? 0.45f + 0.2f * m[Stat.StarNova] : 0f);
            s.pierce = m.Int(Stat.StarComet);
            s.flags = ShotFlags.Retarget | ShotFlags.Notify;
            s.param = childMark;
            s.weaponTag = Tag;
            sim.Shots.Spawn(ref s);
        }

        public override void OnShotHit(GameSim sim, Player p, ref PlayerShot s, Enemy e, float ex, float ey)
        {
            ModifierSet m = p.Mods;
            if (m.Has(Stat.StarOrbit))
            {
                // Gravity Assist: the longer a star has flown, the harder it lands.
                float bonus = 0.6f * m[Stat.StarOrbit] * MathX.Clamp01(s.age / 1.2f);
                if (bonus > 0.01f) sim.DamageEnemy(e, s.damage * bonus, p, Element.Star, ShotSource.Primary, false, true);
            }
            if (m.Has(Stat.StarEvo) && s.param == 0f && s.kind == ShotKind.StarShot)
            {
                // Supernova Swarm: the first impact scatters three smaller seekers.
                float baseA = MathF.Atan2(s.dirY, s.dirX);
                for (int i = -1; i <= 1; i++)
                {
                    PlayerShot c = NewShot(p, ShotSource.Primary, ShotKind.StarShot, ex, ey, baseA + MathX.Pi + i * 0.9f, 9f, s.damage * 0.5f, Element.Star);
                    c.homing = 6f; c.life = 1.5f; c.radius = 0.11f; c.param = 1f; c.accel = 8f; c.flags = ShotFlags.NoCrit;
                    int idx = sim.Shots.Spawn(ref c);
                    if (idx >= 0) sim.Shots.Items[idx].lastHitId = e.Id;
                }
            }
        }
    }
}
