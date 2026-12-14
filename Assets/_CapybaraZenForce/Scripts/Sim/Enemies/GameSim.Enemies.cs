using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed partial class GameSim
    {
        // =========================================================================================
        //  Spawning
        // =========================================================================================

        public Enemy SpawnEnemy(EnemyDef def, float x, float y, bool elite = false)
        {
            if (def == null || Enemies.Count >= 160) return null;
            Enemy e = _enemyPool.Count > 0 ? _enemyPool.Pop() : new Enemy();
            e.Reset(_nextEnemyId++, def, x, y);
            float hpMul = Diff.EnemyHealthMul * World.EnemyHealthScale * CoopHealthMul * Director.HealthScale * Rules.EnemyHealthMul;
            if ((def.Flags & (EnemyFlags.Indestructible | EnemyFlags.Friendly)) != 0) hpMul = 1f;
            e.Hp = e.MaxHp = def.Health * hpMul;
            if (elite && !e.Elite)
            {
                e.Elite = true;
                e.Hp = e.MaxHp = e.MaxHp * 4.5f;
                e.Radius *= 1.25f;
            }
            if (def.Move == MoveKind.Swoop) e.P2 = MathX.DownAngle - e.P0 * 0.75f;
            if (def.Move == MoveKind.Bounce && e.P0 == 0f) e.P0 = Rng.Sign();
            Enemies.Add(e);
            if (e.CountsForKills) Stats.EnemiesSpawned++;
            if ((def.Flags & EnemyFlags.Friendly) != 0) Stats.AnimalsTotal++;
            return e;
        }

        public Enemy SpawnEnemy(string id, float x, float y, bool elite = false) => SpawnEnemy(Content.Enemy(id), x, y, elite);

        private void ReapEnemies()
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                Enemy e = Enemies[i];
                if (e.Alive) continue;
                Emissions.CancelOwner(e.Id);
                Enemies[i] = Enemies[Enemies.Count - 1];
                Enemies.RemoveAt(Enemies.Count - 1);
                e.Boss = null;
                _enemyPool.Push(e);
            }
        }

        // =========================================================================================
        //  Per-step update
        // =========================================================================================

        private void StepEnemies(float dt)
        {
            bool globalFreeze = EnemyFreezeTime > 0f;

            // Shield generators and healers act on their neighbours.
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].ShieldedByGenerator = false;
            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy g = Enemies[i];
                if (!g.Alive || g.IsFrozen) continue;
                bool shield = (g.Def.Flags & EnemyFlags.Shielded) != 0;
                bool heal = (g.Def.Flags & EnemyFlags.Healer) != 0;
                if (!shield && !heal) continue;
                float r2 = g.Def.ShieldRadius * g.Def.ShieldRadius;
                for (int k = 0; k < Enemies.Count; k++)
                {
                    Enemy o = Enemies[k];
                    if (o == g || !o.Alive || o.IsBossPart) continue;
                    if (MathX.Sqr(o.X - g.X) + MathX.Sqr(o.Y - g.Y) > r2) continue;
                    if (shield) o.ShieldedByGenerator = true;
                    if (heal && o.Hp < o.MaxHp) o.Hp = MathX.Min(o.MaxHp, o.Hp + o.MaxHp * 0.05f * dt);
                }
            }

            for (int i = 0; i < Enemies.Count; i++)
            {
                Enemy e = Enemies[i];
                if (!e.Alive) continue;
                e.PrevX = e.X; e.PrevY = e.Y;
                e.Age += dt;
                if (e.HitFlash > 0f) e.HitFlash -= dt;
                StepStatuses(e, dt);
                if (!e.Alive) continue;

                float k = globalFreeze && !e.IsBossPart ? 0f : e.SpeedMul;
                if (globalFreeze && e.IsBossPart) k *= 0.35f;

                // Gravity displacement requested by weapons during the previous step.
                if (e.Pulled)
                {
                    if ((e.Def.Flags & EnemyFlags.PullImmune) == 0 && !e.IsBossPart)
                    {
                        e.X += e.PullX; e.Y += e.PullY;
                        e.SpawnX += e.PullX; e.TargetX += e.PullX;
                    }
                    e.PullX = e.PullY = 0f; e.Pulled = false;
                }

                if (e.Def.Move != MoveKind.Boss && k > 0f) MoveEnemy(e, dt * k);

                // Stealth enemies phase in and out; they neither shoot nor take hits while phased.
                if ((e.Def.Flags & EnemyFlags.Stealth) != 0)
                {
                    float cycle = (e.Age + e.Id * 0.37f) % 4.2f;
                    float target = cycle < 2.7f ? 1f : 0f;
                    e.Phase = MathX.Approach(e.Phase, target, dt * 2.5f);
                }

                if (k > 0f && e.Phase > 0.9f) StepEmitters(e, dt * MathX.Max(0.4f, k));

                // Despawn once clearly past the bottom or far off to the side.
                if (e.Def.Move != MoveKind.Boss && e.Age > 1.5f && (e.Y < -Field.HalfH - 1.6f || MathX.Abs(e.X) > Field.HalfW + 4f || e.Y > Field.HalfH + 6f))
                {
                    e.Alive = false;
                    e.KilledByPlayer = false;
                }
            }
        }

        private void StepStatuses(Enemy e, float dt)
        {
            if (e.FrozenTime > 0f) e.FrozenTime -= dt;
            if (e.StunTime > 0f) e.StunTime -= dt;
            if (e.ShockTime > 0f) e.ShockTime -= dt;
            if (e.SoakTime > 0f) e.SoakTime -= dt;
            if (e.SteamCooldown > 0f) e.SteamCooldown -= dt;
            if (e.MarkTime > 0f) e.MarkTime -= dt;
            if (e.BladeCooldown0 > 0f) e.BladeCooldown0 -= dt;
            if (e.BladeCooldown1 > 0f) e.BladeCooldown1 -= dt;
            if (e.Chill > 0f && e.FrozenTime <= 0f) e.Chill = MathX.Max(0f, e.Chill - 0.18f * dt);
            if (e.FocusDecay > 0f) { e.FocusDecay -= dt; if (e.FocusDecay <= 0f) e.FocusRamp = 0f; }

            if (e.BurnTime > 0f)
            {
                e.BurnTime -= dt;
                // Burn ticks four times per second (controlled damage ticks, not per-frame damage).
                if (((Frame + e.Id) % 15) == 0)
                {
                    Player src = Players[MathX.Clamp(e.LastHitOwner, 0, Players.Length - 1)];
                    float dps = e.BurnDps + e.BlackFlame;
                    DamageEnemy(e, dps * 0.25f, src, Element.Fire, ShotSource.Core, false, true);
                }
                if (e.BurnTime <= 0f) { e.BurnDps = 0f; e.BlackFlame = 0f; }
            }
        }

        private void MoveEnemy(Enemy e, float dt)
        {
            EnemyDef d = e.Def;
            float sp = d.Speed;
            switch (d.Move)
            {
                case MoveKind.Descend:
                    e.Y -= sp * dt;
                    break;
                case MoveKind.Sine:
                    e.Y -= sp * dt;
                    e.X = e.SpawnX + MathF.Sin(e.Age * e.P1 + e.Id) * e.P0;
                    break;
                case MoveKind.Swoop:
                {
                    // Heading starts diagonally and curves: an arc across the field.
                    e.P2 += e.P0 * e.P1 * dt;
                    e.X += MathF.Cos(e.P2) * sp * dt;
                    e.Y += MathF.Sin(e.P2) * sp * dt;
                    e.Facing = e.P2;
                    break;
                }
                case MoveKind.EnterHover:
                {
                    if (e.State == 0)
                    {
                        float ty = e.P0 != 0f ? e.P0 : 4.5f;
                        float dx = e.TargetX - e.X, dy = ty - e.Y;
                        float dist = MathF.Sqrt(dx * dx + dy * dy);
                        float step = sp * 1.6f * dt;
                        if (dist <= step) { e.X = e.TargetX; e.Y = ty; e.State = 1; e.StateTime = 0f; }
                        else { e.X += dx / dist * step; e.Y += dy / dist * step; }
                    }
                    else if (e.State == 1)
                    {
                        e.StateTime += dt;
                        e.X = e.TargetX + MathF.Sin(e.StateTime * 1.3f + e.Id) * 0.35f;
                        if (e.P1 > 0f && e.StateTime > e.P1) e.State = 2;
                    }
                    else
                    {
                        e.Y -= sp * 1.4f * dt;
                    }
                    break;
                }
                case MoveKind.Strafe:
                {
                    float ty = e.P0 != 0f ? e.P0 : 5f;
                    if (e.State == 0)
                    {
                        e.Y -= sp * 1.4f * dt;
                        if (e.Y <= ty) { e.Y = ty; e.State = 1; e.StateTime = 0f; }
                    }
                    else if (e.State == 1)
                    {
                        e.StateTime += dt;
                        float range = e.P1 != 0f ? e.P1 : 2.5f;
                        float want = MathX.Clamp(e.SpawnX + MathF.Sin(e.StateTime * sp * 0.45f + e.Id) * range, -Field.HalfW + e.Radius, Field.HalfW - e.Radius);
                        e.X = MathX.Approach(e.X, want, sp * 1.5f * dt);
                        if (e.P2 > 0f && e.StateTime > e.P2) e.State = 2;
                    }
                    else e.Y -= sp * 1.6f * dt;
                    break;
                }
                case MoveKind.Dive:
                {
                    float ty = e.P0 != 0f ? e.P0 : 3.5f;
                    if (e.State == 0)
                    {
                        e.Y -= sp * dt;
                        if (e.Y <= ty) { e.State = 1; e.StateTime = 0f; }
                    }
                    else if (e.State == 1)
                    {
                        // Telegraphed pause: the craft wobbles and turns to face its target.
                        e.StateTime += dt;
                        e.X += MathF.Sin(e.StateTime * 40f) * 0.02f;
                        if (e.StateTime > 0.55f * Diff.TelegraphMul)
                        {
                            Vec2 t = NearestPlayerPosition(e.X, e.Y);
                            Vec2 dir = new Vec2(t.x - e.X, t.y - e.Y).Normalized;
                            if (dir.y > -0.3f) dir = new Vec2(dir.x * 0.5f, -1f).Normalized;
                            e.Vx = dir.x * sp * 2.6f; e.Vy = dir.y * sp * 2.6f;
                            e.Facing = MathF.Atan2(dir.y, dir.x);
                            e.State = 2;
                        }
                    }
                    else { e.X += e.Vx * dt; e.Y += e.Vy * dt; }
                    break;
                }
                case MoveKind.Orbit:
                {
                    e.TargetY -= sp * 0.25f * dt;
                    float a = e.Age * (e.P1 != 0f ? e.P1 : 1.6f) + e.Id * 1.7f;
                    float r = e.P0 != 0f ? e.P0 : 1.4f;
                    float settle = MathX.Clamp01(e.Age * 0.8f);
                    float cy = MathX.Lerp(e.SpawnY, e.TargetY != e.SpawnY ? MathX.Min(e.TargetY, 5.5f) : 5f, settle);
                    e.X = e.TargetX + MathF.Cos(a) * r;
                    e.Y = cy + MathF.Sin(a) * r * 0.7f;
                    break;
                }
                case MoveKind.ZigZag:
                {
                    e.StateTime += dt;
                    float period = e.P1 != 0f ? e.P1 : 0.9f;
                    float dir = ((int)(e.StateTime / period) + e.Id) % 2 == 0 ? 1f : -1f;
                    e.Y -= sp * dt;
                    e.X += dir * sp * 1.25f * dt;
                    if (e.X < -Field.HalfW + e.Radius) e.X = -Field.HalfW + e.Radius;
                    if (e.X > Field.HalfW - e.Radius) e.X = Field.HalfW - e.Radius;
                    break;
                }
                case MoveKind.Kamikaze:
                {
                    Vec2 t = NearestPlayerPosition(e.X, e.Y);
                    float want = MathF.Atan2(t.y - e.Y, t.x - e.X);
                    if (e.Age < 0.05f) e.Facing = MathX.DownAngle;
                    // Steering is limited and switches off once the enemy has passed its target, so it can always be side-stepped.
                    if (e.Y > t.y + 1.2f) e.Facing = MathX.RotateTowards(e.Facing, want, 1.5f * dt);
                    float v = sp * (1f + MathX.Min(1.2f, e.Age * 0.6f));
                    e.X += MathF.Cos(e.Facing) * v * dt; e.Y += MathF.Sin(e.Facing) * v * dt;
                    break;
                }
                case MoveKind.Ground:
                    e.Y -= World.ScrollSpeed * dt;
                    break;
                case MoveKind.Bounce:
                    e.Y -= sp * 0.45f * dt;
                    e.X += e.P0 * sp * dt;
                    if (e.X < -Field.HalfW + e.Radius) { e.X = -Field.HalfW + e.Radius; e.P0 = 1f; }
                    if (e.X > Field.HalfW - e.Radius) { e.X = Field.HalfW - e.Radius; e.P0 = -1f; }
                    break;
                case MoveKind.Teleport:
                {
                    if (e.State == 0)
                    {
                        e.Y -= sp * 1.5f * dt;
                        if (e.Y < 5.5f) { e.State = 1; e.StateTime = 0f; }
                    }
                    else
                    {
                        e.StateTime += dt;
                        float period = e.P1 != 0f ? e.P1 : 3f;
                        if (e.StateTime > period)
                        {
                            // Blink through a portal to a new perch (never on top of the player).
                            e.StateTime = 0f;
                            Vec2 pl = NearestPlayerPosition(e.X, e.Y);
                            float nx = Rng.Range(-Field.HalfW + 1f, Field.HalfW - 1f);
                            float ny = Rng.Range(2f, 6.5f);
                            if (MathX.Abs(ny - pl.y) < 2.5f) ny = pl.y + 3.5f;
                            Events.Add(SimEventType.Explosion, e.X, e.Y, 0.6f, 0f, 7);
                            e.X = nx; e.Y = MathX.Min(ny, Field.HalfH - 1f);
                            Events.Add(SimEventType.Explosion, e.X, e.Y, 0.6f, 0f, 7);
                            e.Phase = 0.2f;
                        }
                        e.Phase = MathX.Approach(e.Phase, 1f, dt * 2.5f);
                        if (e.P2 > 0f && e.Age > e.P2) { e.State = 0; e.Y -= sp * 3f * dt; }
                    }
                    break;
                }
                case MoveKind.Drift:
                    e.X += e.P0 * dt;
                    e.Y -= sp * dt;
                    break;
                case MoveKind.Chase:
                {
                    float ty = e.P0 != 0f ? e.P0 : 5.5f;
                    e.Y = MathX.Approach(e.Y, ty, sp * 1.5f * dt);
                    Vec2 t = NearestPlayerPosition(e.X, e.Y);
                    e.X = MathX.Approach(e.X, t.x, sp * 0.6f * dt);
                    if (e.P2 > 0f && e.Age > e.P2) { e.P0 = -Field.HalfH - 3f; }
                    break;
                }
            }
        }

        private void StepEmitters(Enemy e, float dt)
        {
            EnemyDef d = e.Def;
            bool onScreen = e.Y < Field.HalfH - 0.2f && e.Y > -Field.HalfH + 1.5f && MathX.Abs(e.X) < Field.HalfW + 0.2f;
            for (int i = 0; i < d.Emitters.Length && i < e.EmitterTimers.Length; i++)
            {
                EmitterDef em = d.Emitters[i];
                if (em.OnlyWhileOnScreen && !onScreen) continue;
                if (em.MaxActivations > 0 && e.EmitterCounts[i] >= em.MaxActivations) continue;
                e.EmitterTimers[i] -= dt;
                if (e.EmitterTimers[i] > 0f) continue;
                e.EmitterTimers[i] += em.Interval * Diff.FireIntervalMul * Director.FireIntervalScale * Rules.FireIntervalMul;
                e.EmitterCounts[i]++;
                Emissions.Start(this, em.Pattern, e.Id, e.X, e.Y);
            }

            if (e.Elite && !e.IsBossPart && onScreen)
            {
                // Every elite adds a slow ring so it reads as a mini-event whatever its base type.
                e.CarrierTimer -= dt;
                if (e.CarrierTimer <= 0f)
                {
                    e.CarrierTimer = 3.2f * Diff.FireIntervalMul;
                    Emissions.Start(this, Content.ElitePattern, e.Id, e.X, e.Y);
                }
            }
            else if (d.CarrierSpawnId != null && onScreen && e.CarrierSpawned < d.CarrierMax)
            {
                e.CarrierTimer -= dt;
                if (e.CarrierTimer <= 0f)
                {
                    e.CarrierTimer = d.CarrierInterval * Diff.FireIntervalMul;
                    e.CarrierSpawned++;
                    Enemy child = SpawnEnemy(d.CarrierSpawnId, e.X + Rng.Range(-0.4f, 0.4f), e.Y - e.Radius * 0.5f);
                    if (child != null) Events.Add(SimEventType.WaveSpawn, child.X, child.Y);
                }
            }
        }
    }
}
