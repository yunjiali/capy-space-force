using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed partial class GameSim
    {
        private readonly List<Enemy> _aoe = new List<Enemy>(64);
        private readonly List<Enemy> _chainVisited = new List<Enemy>(32);
        private int _reactionDepth;

        // =========================================================================================
        //  Damage
        // =========================================================================================

        /// <summary>
        /// Applies damage from a player to an enemy, resolving crits, armour, statuses, boss rules
        /// and synergy reactions. Returns the damage actually dealt.
        /// </summary>
        private int _thunderFrame = -1000;

        public float DamageEnemy(Enemy e, float amount, Player src, Element element, ShotSource source, bool canCrit = true, bool silent = false)
        {
            if (e == null || !e.Alive || e.Invulnerable || amount <= 0f) return 0f;
            if ((e.Def.Flags & EnemyFlags.Indestructible) != 0) return 0f;
            if (e.Phase < 0.5f) return 0f;

            bool crit = false;
            if (src != null)
            {
                if (canCrit && src.CritChance > 0f && Rng.NextFloat() < src.CritChance) { crit = true; amount *= src.CritMul; }
                if (src.ZenActive) amount *= 1.5f;
                if (src.CoopLink) amount *= 1.25f;
                if (source == ShotSource.Zen) amount *= 1f + 0.25f * src.Mods[Stat.ZenUltimateDamage];
                // Diminishing returns: every primary-weapon card adds projectiles, blasts or chains of its own, so each
                // individual hit is trimmed slightly as the weapon grows. Keeps a fully built weapon near 4-5x its base
                // output instead of 8x, which narrows the gap between a careful build and a child's random picks.
                if (source == ShotSource.Primary) amount *= PrimaryEfficiency(src.WeaponLevel - (src.Evolved ? 2 : 0));   // the evolution itself is free
            }

            EnemyFlags flags = e.Def.Flags;
            if ((flags & EnemyFlags.Armoured) != 0)
            {
                float pierce = src != null ? MathX.Clamp01(0.34f * src.Mods[Stat.ArmourPierce] + 0.5f * (source == ShotSource.Primary ? src.Mods[Stat.SolarPierce] : 0f)) : 0f;
                amount *= 1f - e.Def.Armour * (1f - pierce);
            }
            if (src != null && src.Mods.Has(Stat.ArmourPierce) && (e.Elite || e.IsBossPart || (flags & EnemyFlags.Armoured) != 0))
                amount *= 1f + 0.08f * src.Mods[Stat.ArmourPierce];
            if (e.ShieldedByGenerator) amount *= 0.2f;
            if (src != null)
            {
                if (e.IsFrozen) amount *= 1f + 0.25f * src.Mods[Stat.FrostDeep];
                if (e.IsShocked) amount *= 1f + 0.2f * src.Mods[Stat.ArcStatic];
                if (e.IsSoaked && (element & Element.Lightning) != 0 && src.Mods.Has(Stat.SynConductive)) amount *= 1.5f;
                if (e.Pulled && src.Mods.Has(Stat.SynSingularityBlades) && (element & Element.Blade) != 0) amount *= 1.6f;
            }
            amount *= e.DamageTakenMul;
            if (e.Boss != null)
            {
                Boss boss = e.Boss;
                amount = boss.FilterDamage(this, e, amount, src);
                if (boss.PassedThrough > 0f)
                {
                    // A weak point took the hit on the body's behalf: credit it like any other damage.
                    if (src != null) src.DamageDealt += boss.PassedThrough;
                    if (!silent) Events.Add(SimEventType.EnemyHit, e.X, e.Y, boss.PassedThrough, 2f, e.Id, (int)element);
                    boss.PassedThrough = 0f;
                }
            }
            if (amount <= 0f) return 0f;

            e.Hp -= amount;
            if (src != null) { src.DamageDealt += amount; e.LastHitOwner = src.Index; }
            e.LastHitElement = element;
            if (!silent && e.HitFlash <= 0f)
            {
                Events.Add(SimEventType.EnemyHit, e.X, e.Y, amount, crit ? 1f : 0f, e.Id, (int)element);
            }
            e.HitFlash = 0.09f;

            if (src != null && !silent && _reactionDepth < 2)
            {
                _reactionDepth++;
                React(e, amount, src, element, source, crit);
                _reactionDepth--;
            }

            if (e.Hp <= 0f && e.Alive) KillEnemy(e, src);
            return amount;
        }

        /// <summary>Per-hit damage factor of a primary weapon at a given weapon level (1 = no upgrades).</summary>
        public static float PrimaryEfficiency(int weaponLevel) => 1f / (1f + 0.05f * Math.Max(0, weaponLevel - 1));

        /// <summary>Elemental reactions and "on hit" perks. Guarded against recursion by the caller.</summary>
        private void React(Enemy e, float amount, Player src, Element element, ShotSource source, bool crit)
        {
            ModifierSet m = src.Mods;
            bool cold = e.Chill > 0.2f || e.IsFrozen;

            // --- Steam Explosion: fire meets ice.
            if (m.Has(Stat.SynSteam) && e.SteamCooldown <= 0f)
            {
                if (((element & Element.Fire) != 0 && cold) || ((element & Element.Frost) != 0 && e.IsBurning))
                    TriggerSteam(e, src);
            }

            // --- Crystal Refraction: light through ice.
            if (m.Has(Stat.SynCrystal) && cold && e.MarkTime <= 0f && ((element & Element.Prism) != 0 || crit))
            {
                e.MarkTime = 0.35f;
                int rays = 0;
                for (int i = 0; i < Enemies.Count && rays < 3; i++)
                {
                    Enemy o = Enemies[i];
                    if (o == e || !o.Targetable || !o.OnScreen) continue;
                    if (MathX.Sqr(o.X - e.X) + MathX.Sqr(o.Y - e.Y) > 20f) continue;
                    AddArc(e.X, e.Y, o.X, o.Y, 4, 0.16f);
                    ApplyChill(o, 0.2f, src, false);
                    DamageEnemy(o, amount * 0.6f + 4f, src, Element.Prism | Element.Frost, ShotSource.Synergy, false);
                    rays++;
                }
                if (rays > 0) NoteSynergy(src, Stat.SynCrystal, "syn_crystal");
            }

            // --- Dimensional Fracture: void + prism tear a rift between two enemies.
            if (m.Has(Stat.SynFracture) && e.MarkTime <= 0f && (crit || (element & (Element.Prism | Element.Gravity)) != 0) && Zones.CountOf(ZoneKind.FractureLine) < 4)
            {
                Enemy o = NearestEnemy(e.X, e.Y, 5f, e);
                if (o != null && ((Frame + e.Id) % 20) == 0)
                {
                    e.MarkTime = 0.6f;
                    Zone z = Zones.Spawn(ZoneKind.FractureLine, e.X, e.Y, 0.2f, 0f, 1.6f, 5f * src.DamageMul, src.Index);
                    if (z != null) { z.X2 = o.X; z.Y2 = o.Y; }
                    NoteSynergy(src, Stat.SynFracture, "syn_fracture");
                }
            }

            // --- Cosmic Thunderstorm: gravity calls lightning down (also fed by gravity wells, see ZoneSystem).
            if (m.Has(Stat.SynThunderstorm) && Frame - _thunderFrame > 36 &&
                ((element & Element.Gravity) != 0 || (e.Pulled && (element & Element.Lightning) != 0)))
            {
                _thunderFrame = Frame;
                AddArc(e.X + Rng.Range(-0.6f, 0.6f), Field.HalfH, e.X, e.Y, 6, 0.2f);
                ChainLightning(src, e.X, e.Y, e, 14f * src.DamageMul, 2, 2.6f, 0.75f, ShotSource.Synergy);
                NoteSynergy(src, Stat.SynThunderstorm, "syn_thunderstorm");
            }

            // --- Black Flame Vortex: fire caught in gravity burns black and stacks.
            if (m.Has(Stat.SynBlackFlame) && source != ShotSource.Core &&
                (((element & Element.Gravity) != 0 && e.IsBurning) || ((element & Element.Fire) != 0 && (e.Pulled || (e.LastHitElement & Element.Gravity) != 0))))
            {
                if (((Frame + e.Id) % 6) == 0) ApplyBlackFlame(e, src);
            }

            if (source != ShotSource.Primary) return;

            // --- Elemental cores (primary weapon hits only, so they cannot feed themselves).
            if (m.Has(Stat.CoreEmber) && Rng.NextFloat() < 0.12f * m[Stat.CoreEmber]) ApplyBurn(e, 5f * src.DamageMul, 3f, src);
            if (m.Has(Stat.CoreFrost)) ApplyChill(e, 0.035f * m[Stat.CoreFrost], src, true);
            if (m.Has(Stat.CorePrism) && crit)
            {
                Enemy o = NearestEnemy(e.X, e.Y, 4.5f, e);
                if (o != null)
                {
                    AddArc(e.X, e.Y, o.X, o.Y, 1, 0.14f);
                    DamageEnemy(o, amount * 0.5f * m[Stat.CorePrism], src, Element.Prism, ShotSource.Core, false);
                }
            }
        }

        private void TriggerSteam(Enemy e, Player src)
        {
            e.SteamCooldown = 1.1f;
            e.Chill = 0f; e.FrozenTime = 0f; e.BurnTime = MathX.Min(e.BurnTime, 0.5f);
            Events.Add(SimEventType.SteamExplosion, e.X, e.Y, 1.6f);
            Explode(e.X, e.Y, 1.6f, 26f * src.DamageMul, src, Element.Fire | Element.Frost, ShotSource.Synergy, 5);
            NoteSynergy(src, Stat.SynSteam, "syn_steam");
        }

        /// <summary>Records that a synergy actually fired this run (feeds the hangar collection).</summary>
        public void NoteSynergy(Player src, Stat stat, string id)
        {
            if (Stats.SynergiesDiscovered.Contains(id)) return;
            Stats.SynergiesDiscovered.Add(id);
            UpgradeDef u = Content.Upgrade(id);
            Events.Add(SimEventType.SynergyDiscovered, src.X, src.Y, 0f, 0f, src.Index, u != null ? u.Index : 0);
        }

        // =========================================================================================
        //  Statuses
        // =========================================================================================

        public void ApplyBurn(Enemy e, float dps, float time, Player src)
        {
            if (e == null || !e.Alive || e.Invulnerable) return;
            if (dps > e.BurnDps) e.BurnDps = dps;
            if (time > e.BurnTime) e.BurnTime = time;
            if (src != null)
            {
                e.LastHitOwner = src.Index;
                if (src.Mods.Has(Stat.SynSteam) && e.SteamCooldown <= 0f && (e.Chill > 0.2f || e.IsFrozen)) TriggerSteam(e, src);
            }
        }

        public void ApplyBlackFlame(Enemy e, Player src)
        {
            if (e == null || !e.Alive) return;
            e.BlackFlame = MathX.Min(30f, e.BlackFlame + 2.5f * src.DamageMul);
            if (e.BurnTime < 2.5f) e.BurnTime = 2.5f;
            if (e.BurnDps < 3f) e.BurnDps = 3f;
            e.LastHitOwner = src.Index;
            NoteSynergy(src, Stat.SynBlackFlame, "syn_blackflame");
        }

        /// <summary>Adds chill; a fully chilled enemy freezes. Bosses can be slowed but not frozen solid.</summary>
        public void ApplyChill(Enemy e, float amount, Player src, bool canFreeze)
        {
            if (e == null || !e.Alive || e.Invulnerable || e.IsFrozen) return;
            bool immune = (e.Def.Flags & EnemyFlags.FreezeImmune) != 0 || e.IsBossPart;
            e.Chill += amount;
            if (immune) { if (e.Chill > 0.5f) e.Chill = 0.5f; }
            else if (e.Chill >= 1f && canFreeze)
            {
                float deep = src != null ? src.Mods[Stat.FrostDeep] : 0f;
                Freeze(e, 1.5f + 0.75f * deep);
            }
            else if (e.Chill > 1f) e.Chill = 1f;
            if (src != null && src.Mods.Has(Stat.SynSteam) && e.SteamCooldown <= 0f && e.IsBurning && amount >= 0.05f) TriggerSteam(e, src);
        }

        public void Freeze(Enemy e, float time)
        {
            if (e == null || !e.Alive) return;
            if ((e.Def.Flags & EnemyFlags.FreezeImmune) != 0 || e.IsBossPart) { e.Chill = 0.5f; return; }
            e.FrozenTime = MathX.Max(e.FrozenTime, time);
            e.Chill = 0f;
            Events.Add(SimEventType.Freeze, e.X, e.Y, e.Radius);
        }

        public void ApplySoak(Enemy e, float time) { if (e != null && e.Alive && time > e.SoakTime) e.SoakTime = time; }
        public void ApplyShock(Enemy e, float time) { if (e != null && e.Alive && time > e.ShockTime) e.ShockTime = time; }

        public void Stun(Enemy e, float time)
        {
            if (e == null || !e.Alive || e.IsBossPart) return;
            if (time > e.StunTime) e.StunTime = time;
        }

        /// <summary>Requests a gravity displacement towards a point (applied during the next enemy update).</summary>
        public void PullEnemy(Enemy e, float tx, float ty, float speed, float dt)
        {
            if (e == null || !e.Alive) return;
            e.Pulled = true;
            if (e.IsBossPart || (e.Def.Flags & (EnemyFlags.PullImmune | EnemyFlags.Ground)) != 0) return;
            float dx = tx - e.X, dy = ty - e.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < 0.05f) return;
            float mass = e.Radius < 0.6f ? 1f : (e.Radius < 1f ? 0.5f : 0.2f);
            float step = MathX.Min(d, speed * mass * dt);
            e.PullX += dx / d * step; e.PullY += dy / d * step;
        }

        // =========================================================================================
        //  Area effects
        // =========================================================================================

        /// <summary>Circular area damage. Explosion radius perks are applied here.</summary>
        public int Explode(float x, float y, float radius, float damage, Player src, Element element, ShotSource source, int style, bool applyBlastPerk = true)
        {
            if (src != null && applyBlastPerk) radius *= src.BlastMul;
            Events.Add(SimEventType.Explosion, x, y, radius, damage, style, src != null ? src.Index : 0);
            QueryEnemies(x, y, radius, _aoe);
            int hits = 0;
            // Copy: damage may kill and trigger nested explosions that reuse _aoe.
            int n = _aoe.Count;
            if (n == 0) return 0;
            Enemy[] tmp = RentTemp(n);
            for (int i = 0; i < n; i++) tmp[i] = _aoe[i];
            int outer = BeginAreaHit();
            for (int i = 0; i < n; i++)
            {
                if (DamageEnemy(tmp[i], damage, src, element, source, false) > 0f) hits++;
                tmp[i] = null;
            }
            EndAreaHit(outer);
            ReturnTemp(tmp);
            return hits;
        }

        /// <summary>
        /// Identifies the area attack in progress (0 = none). One explosion, beam tick or sweep can touch
        /// several parts of the same boss; the boss uses this id to take the strongest of those hits
        /// rather than their sum, so area weapons are not multiplied by the number of modules.
        /// </summary>
        public int AreaHitId;
        private int _areaHitSerial;

        public int BeginAreaHit()
        {
            int outer = AreaHitId;
            AreaHitId = ++_areaHitSerial;
            return outer;
        }

        public void EndAreaHit(int outer) { AreaHitId = outer; }

        private readonly Stack<Enemy[]> _tempPool = new Stack<Enemy[]>();
        private Enemy[] RentTemp(int n)
        {
            if (_tempPool.Count > 0)
            {
                Enemy[] a = _tempPool.Pop();
                if (a.Length >= n) return a;
            }
            return new Enemy[Math.Max(64, n)];
        }
        private void ReturnTemp(Enemy[] a) { if (_tempPool.Count < 8) _tempPool.Push(a); }

        /// <summary>
        /// Lightning that jumps between enemies. Returns the number of enemies struck.
        /// Conductive Storm: soaked targets take bonus damage and the bolt forks to every soaked enemy nearby.
        /// </summary>
        public int ChainLightning(Player src, float fromX, float fromY, Enemy first, float damage, int chains, float range, float falloff, ShotSource source, byte arcStyle = 0)
        {
            if (first == null || !first.Targetable) return 0;
            _chainVisited.Clear();
            Enemy cur = first;
            float px = fromX, py = fromY;
            float dmg = damage;
            int struck = 0;
            bool conductive = src != null && src.Mods.Has(Stat.SynConductive);
            for (int c = 0; c <= chains && cur != null; c++)
            {
                AddArc(px, py, cur.X, cur.Y, arcStyle, 0.13f);
                Events.Add(SimEventType.ChainLightning, px, py, cur.X, cur.Y, arcStyle);
                _chainVisited.Add(cur);
                ApplyShock(cur, 2f);
                bool wasSoaked = cur.IsSoaked;
                float cx = cur.X, cy = cur.Y;
                DamageEnemy(cur, dmg, src, Element.Lightning, source, c == 0);
                struck++;
                if (conductive && wasSoaked)
                {
                    NoteSynergy(src, Stat.SynConductive, "syn_conductive");
                    for (int i = 0; i < Enemies.Count; i++)
                    {
                        Enemy o = Enemies[i];
                        if (!o.Targetable || !o.IsSoaked || _chainVisited.Contains(o)) continue;
                        if (MathX.Sqr(o.X - cx) + MathX.Sqr(o.Y - cy) > 9f) continue;
                        AddArc(cx, cy, o.X, o.Y, arcStyle, 0.13f);
                        _chainVisited.Add(o);
                        ApplyShock(o, 2f);
                        DamageEnemy(o, dmg * 0.8f, src, Element.Lightning, ShotSource.Synergy, false);
                        struck++;
                    }
                }
                px = cx; py = cy;
                dmg *= falloff;
                // Next link: nearest unvisited enemy in range.
                Enemy next = null; float best = range * range;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    Enemy o = Enemies[i];
                    if (!o.Targetable || !o.OnScreen || _chainVisited.Contains(o)) continue;
                    float d = MathX.Sqr(o.X - px) + MathX.Sqr(o.Y - py);
                    if (d < best) { best = d; next = o; }
                }
                cur = next;
            }
            return struck;
        }

        /// <summary>Damages every enemy within <paramref name="halfWidth"/> of a segment. Returns hits; reports the farthest reach used.</summary>
        public int DamageSegment(float ax, float ay, float bx, float by, float halfWidth, float damage, Player src, Element element, ShotSource source, List<Enemy> hitList = null)
        {
            float mx = (ax + bx) * 0.5f, my = (ay + by) * 0.5f;
            float half = MathF.Sqrt(MathX.Sqr(bx - ax) + MathX.Sqr(by - ay)) * 0.5f + halfWidth;
            QueryEnemies(mx, my, half, _aoe);
            int n = _aoe.Count;
            if (n == 0) return 0;
            Enemy[] tmp = RentTemp(n);
            for (int i = 0; i < n; i++) tmp[i] = _aoe[i];
            int hits = 0;
            int outer = BeginAreaHit();
            for (int i = 0; i < n; i++)
            {
                Enemy e = tmp[i];
                tmp[i] = null;
                float r = halfWidth + e.Radius;
                if (MathX.DistSqPointSegment(e.X, e.Y, ax, ay, bx, by) > r * r) continue;
                if (hitList != null) hitList.Add(e);
                if (damage > 0f && DamageEnemy(e, damage, src, element, source, true) > 0f) hits++;
                else if (damage <= 0f) hits++;
            }
            EndAreaHit(outer);
            ReturnTemp(tmp);
            return hits;
        }

        // =========================================================================================
        //  Kills and drops
        // =========================================================================================

        public void KillEnemy(Enemy e, Player src)
        {
            if (!e.Alive) return;
            e.Alive = false;
            e.KilledByPlayer = true;
            EnemyDef d = e.Def;

            if (e.Boss != null)
            {
                e.Boss.OnPartKilled(this, e, src);
                return;
            }

            if ((d.Flags & EnemyFlags.Friendly) != 0)
            {
                // A rescue pod: the trapped animal floats free.
                Pickups.Spawn(PickupKind.Animal, e.X, e.Y, 1, 0f, 1.5f);
                Events.Add(SimEventType.Explosion, e.X, e.Y, 0.7f, 0f, 8);
                return;
            }

            if (e.CountsForKills)
            {
                Stats.EnemiesKilled++;
                Combo++;
                ComboTimer = 2.6f;
                if (Combo > Stats.MaxCombo) Stats.MaxCombo = Combo;
                if (Combo % 25 == 0) Events.Add(SimEventType.ComboMilestone, e.X, e.Y, 0f, 0f, 0, Combo);
            }
            if ((d.Flags & EnemyFlags.Objective) != 0) Stats.TargetsDestroyed++;

            Player credit = src ?? Players[0];
            long score = (long)(d.Score * (e.Elite ? 5 : 1) * ComboMultiplier * Diff.ScoreMul);
            credit.Score += score;
            credit.Kills++;
            AddZen(credit, e.Elite ? 7f : 0.55f + MathX.Min(Combo, 40) * 0.01f);

            DropLoot(e, d);
            Events.Add(SimEventType.EnemyKilled, e.X, e.Y, e.Radius, 0f, d.Index, e.Elite ? 1 : 0);

            // Revenge bullets and splitting.
            if (d.DeathPattern != null) Emissions.Start(this, d.DeathPattern, 0, e.X, e.Y);
            if (d.SpawnOnDeathId != null)
            {
                for (int i = 0; i < d.SpawnOnDeathCount; i++)
                    SpawnEnemy(d.SpawnOnDeathId, e.X + Rng.Range(-0.4f, 0.4f), e.Y + Rng.Range(-0.2f, 0.4f));
            }

            if (src != null) OnKillEffects(e, src);
        }

        private void DropLoot(Enemy e, EnemyDef d)
        {
            int xp = d.Xp * (e.Elite ? 6 : 1);
            int gems = MathX.Clamp(xp, 1, e.Elite ? 6 : 3);
            int per = Math.Max(1, xp / gems);
            for (int i = 0; i < gems; i++)
            {
                Pickups.Spawn(per >= 5 ? PickupKind.XpBig : PickupKind.Xp, e.X + DropRng.Range(-0.25f, 0.25f), e.Y + DropRng.Range(-0.25f, 0.25f), per,
                    DropRng.Range(-1.6f, 1.6f), DropRng.Range(0.5f, 2.4f));
            }
            float coinChance = d.CoinChance * (e.Elite ? 10f : 1f);
            if (DropRng.NextFloat() < coinChance) Pickups.Spawn(PickupKind.Coin, e.X, e.Y, e.Elite ? 8 : DropRng.Range(1, 4), DropRng.Range(-1f, 1f), 2f);

            bool anyHurt = false, anyUnshielded = false;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Hp < Players[i].MaxHp) anyHurt = true;
                if (Players[i].Shields < Players[i].MaxShields) anyUnshielded = true;
            }
            if (anyHurt && DropRng.NextFloat() < d.HeartChance * Diff.HeartDropMul * (e.Elite ? 12f : 1f))
                Pickups.Spawn(PickupKind.Heart, e.X, e.Y, 1, 0f, 1.5f);
            else if (anyUnshielded && DropRng.NextFloat() < 0.012f * Diff.HeartDropMul)
                Pickups.Spawn(PickupKind.ShieldCell, e.X, e.Y, 1, 0f, 1.5f);
            if (e.Elite && DropRng.NextFloat() < 0.6f) Pickups.Spawn(PickupKind.ZenOrange, e.X, e.Y, 1, 0f, 1.8f);
        }

        /// <summary>Upgrade-driven "on kill" behaviour (wildfire, shatter, collapse, bloom, seeds …).</summary>
        private void OnKillEffects(Enemy e, Player src)
        {
            ModifierSet m = src.Mods;
            if (_reactionDepth >= 2) return;
            _reactionDepth++;

            if (e.IsBurning && m.Has(Stat.PhoenixWildfire))
            {
                // Wildfire: the burn jumps to neighbours.
                float r = 1.6f + 0.6f * m[Stat.PhoenixWildfire];
                QueryEnemies(e.X, e.Y, r, _aoe);
                for (int i = 0; i < _aoe.Count; i++) ApplyBurn(_aoe[i], e.BurnDps, 3f, src);
                Events.Add(SimEventType.Explosion, e.X, e.Y, r, 0f, 1);
            }
            if (e.IsFrozen && m.Has(Stat.FrostShatter))
            {
                int shards = 4 + 2 * m.Int(Stat.FrostShatter);
                for (int i = 0; i < shards; i++)
                {
                    float a = MathX.Tau * i / shards + e.Id;
                    PlayerShot s = PlayerShotField.Make(src.Index, ShotSource.Primary, ShotKind.IceShard, e.X, e.Y, a, 9f, 7f * src.DamageMul, Element.Frost);
                    s.flags = ShotFlags.Chill | ShotFlags.NoCrit; s.status = 0.35f; s.life = 0.7f; s.pierce = 1;
                    Shots.Spawn(ref s);
                }
                Events.Add(SimEventType.Shatter, e.X, e.Y, e.Radius);
            }
            if ((e.LastHitElement & Element.Gravity) != 0 && m.Has(Stat.VoidCollapse))
            {
                float r = 1.5f + 0.5f * m[Stat.VoidCollapse];
                QueryEnemies(e.X, e.Y, r * 1.6f, _aoe);
                for (int i = 0; i < _aoe.Count; i++) PullEnemy(_aoe[i], e.X, e.Y, 30f, 0.05f);
                Explode(e.X, e.Y, r, 14f * m[Stat.VoidCollapse] * src.DamageMul, src, Element.Gravity, ShotSource.Primary, 4);
            }
            if ((e.LastHitElement & Element.Nature) != 0 && m.Has(Stat.VerdantBloom) && Zones.CountOf(ZoneKind.BloomFlower) < 8)
            {
                Zone z = Zones.Spawn(ZoneKind.BloomFlower, e.X, e.Y, 1.3f + 0.3f * m[Stat.VerdantBloom], 0f, 3f, 5f * m[Stat.VerdantBloom] * src.DamageMul, src.Index);
                if (z != null) z.Vy = -World.ScrollSpeed * 0.3f;
            }
            if (m.Has(Stat.SynSolarBloom) && (e.LastHitElement & (Element.Nature | Element.Solar)) != 0 && Zones.CountOf(ZoneKind.SolarFlower) < 5 && Rng.NextFloat() < 0.35f)
            {
                Zone z = Zones.Spawn(ZoneKind.SolarFlower, e.X, e.Y, 0.6f, 0f, 4.5f, 9f * src.DamageMul, src.Index);
                if (z != null) { z.Vy = -World.ScrollSpeed * 0.3f; RestoreShieldEnergy(src, 0.12f); NoteSynergy(src, Stat.SynSolarBloom, "syn_solarbloom"); }
            }
            if (m.Has(Stat.SynHealingRain) && (e.IsSoaked || (e.LastHitElement & (Element.Bubble | Element.Nature)) != 0) && Rng.NextFloat() < 0.14f)
            {
                Pickups.Spawn(PickupKind.ShieldCell, e.X, e.Y, 1, 0f, 1.2f);
                if (Zones.CountOf(ZoneKind.HealingRain) < 2)
                {
                    Zone z = Zones.Spawn(ZoneKind.HealingRain, e.X, e.Y, 1.8f, 0f, 4f, 0f, src.Index);
                    if (z != null) z.Vy = -World.ScrollSpeed * 0.3f;
                }
                NoteSynergy(src, Stat.SynHealingRain, "syn_healingrain");
            }
            if (m.Has(Stat.CoreSprout) && Rng.NextFloat() < 0.06f * m[Stat.CoreSprout])
                Pickups.Spawn(PickupKind.ShieldCell, e.X, e.Y, 1, 0f, 1.2f);
            if (m.Has(Stat.StarWish) && (e.LastHitElement & Element.Star) != 0 && Rng.NextFloat() < 0.12f * m[Stat.StarWish])
                Pickups.Spawn(PickupKind.XpBig, e.X, e.Y, 5, 0f, 2f);
            if (m.Has(Stat.SurvivalScavenger) && Rng.NextFloat() < 0.05f)
                Pickups.Spawn(PickupKind.Coin, e.X, e.Y, 2, 0f, 2f);

            if (src.Primary != null) src.Primary.OnKill(this, src, e);
            _reactionDepth--;
        }
    }
}
