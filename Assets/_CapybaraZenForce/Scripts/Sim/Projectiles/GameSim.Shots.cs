using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public sealed partial class GameSim
    {
        private Weapon WeaponFor(Player p, ref PlayerShot s)
        {
            if (s.source == ShotSource.Primary) return p.Primary;
            if (s.source == ShotSource.Secondary || s.source == ShotSource.Drone)
            {
                for (int i = 0; i < p.Secondaries.Count; i++) if (p.Secondaries[i].Tag == s.weaponTag) return p.Secondaries[i];
            }
            return null;
        }

        /// <summary>Moves every friendly projectile and resolves its collisions against the enemy grid.</summary>
        private void StepShots(float dt)
        {
            PlayerShot[] items = Shots.Items;
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                ref PlayerShot s = ref items[i];
                Player owner = Players[s.owner < Players.Length ? s.owner : 0];
                s.age += dt;
                s.lastHitAge += dt; s.hitAge1 += dt; s.hitAge2 += dt; s.hitAge3 += dt;

                // ---- steering
                if (s.homing > 0f)
                {
                    Enemy t = s.targetId != 0 ? FindEnemy(s.targetId) : null;
                    if (t == null || !t.Targetable)
                    {
                        t = NearestEnemy(s.x, s.y, 12f);
                        s.targetId = t != null ? t.Id : 0;
                    }
                    if (t != null)
                    {
                        float want = MathF.Atan2(t.Y - s.y, t.X - s.x);
                        float cur = MathF.Atan2(s.dirY, s.dirX);
                        float a = MathX.RotateTowards(cur, want, s.homing * dt);
                        s.dirX = MathF.Cos(a); s.dirY = MathF.Sin(a);
                    }
                }
                else if (s.turn != 0f)
                {
                    float c = MathF.Cos(s.turn * dt), sn = MathF.Sin(s.turn * dt);
                    float nx = s.dirX * c - s.dirY * sn;
                    s.dirY = s.dirX * sn + s.dirY * c;
                    s.dirX = nx;
                }
                if ((s.flags & ShotFlags.Boomerang) != 0 && s.age > s.life * 0.45f)
                {
                    // Curve back towards the owner.
                    float want = MathF.Atan2(owner.Y - s.y, owner.X - s.x);
                    float cur = MathF.Atan2(s.dirY, s.dirX);
                    float a = MathX.RotateTowards(cur, want, 9f * dt);
                    s.dirX = MathF.Cos(a); s.dirY = MathF.Sin(a);
                }
                if (s.accel != 0f) s.speed = MathX.Clamp(s.speed + s.accel * dt, 1f, 40f);

                float px = s.x, py = s.y;
                s.x += s.dirX * s.speed * dt;
                s.y += s.dirY * s.speed * dt;

                if ((s.flags & ShotFlags.WallBounce) != 0 && s.bounces > 0)
                {
                    bool bounced = false;
                    if ((s.x < -Field.HalfW + s.radius && s.dirX < 0f) || (s.x > Field.HalfW - s.radius && s.dirX > 0f)) { s.dirX = -s.dirX; bounced = true; }
                    if ((s.y > Field.HalfH - s.radius && s.dirY > 0f) || (s.y < -Field.HalfH + s.radius && s.dirY < 0f)) { s.dirY = -s.dirY; bounced = true; }
                    if (bounced)
                    {
                        s.bounces--;
                        s.ForgetHits();
                        if ((s.flags & ShotFlags.Notify) != 0)
                        {
                            Weapon w = WeaponFor(owner, ref s);
                            if (w != null) w.OnShotBounce(this, owner, ref s);
                        }
                    }
                }

                // ---- soak up hostile bullets
                if ((s.flags & ShotFlags.AbsorbBullets) != 0 && s.param > 0f)
                {
                    int n = Bullets.ClearCircle(s.x, s.y, s.radius + 0.12f, false);
                    if (n > 0) { s.param -= n; Stats.BulletsPurified += n; if (s.param <= 0f && s.kind != ShotKind.TidalBubble) { ExpireShot(owner, ref s, i); continue; } }
                }

                // ---- collisions (swept: test the segment travelled this step so fast shots cannot tunnel)
                bool removed = false;
                float reach = s.radius + s.speed * dt * 0.5f;
                float mx = (px + s.x) * 0.5f, my = (py + s.y) * 0.5f;
                _query.Clear();
                Grid.Query(mx, my, reach + 0.6f, _query, ++_queryStamp);
                for (int k = 0; k < _query.Count; k++)
                {
                    Enemy e = _query[k];
                    if (!e.Alive) continue;
                    bool friendlyPod = (e.Def.Flags & EnemyFlags.Friendly) != 0;
                    if (!friendlyPod && !e.Targetable && (e.Def.Flags & EnemyFlags.Indestructible) == 0) continue;
                    if (s.RecentlyHit(e.Id)) continue;
                    float r = s.radius + e.Radius;
                    if (MathX.DistSqPointSegment(e.X, e.Y, px, py, s.x, s.y) > r * r) continue;

                    if (friendlyPod)
                    {
                        // Rescue pods open after a few hits from anything.
                        e.Hp -= 1f; e.HitFlash = 0.09f;
                        if (e.Hp <= 0f) KillEnemy(e, owner);
                    }
                    else if ((e.Def.Flags & EnemyFlags.Indestructible) != 0)
                    {
                        // Solid obstacle: the shot is stopped (explosives still go off).
                    }
                    else HitEnemyWithShot(owner, ref s, e);

                    s.RememberHit(e.Id);
                    bool solid = (e.Def.Flags & EnemyFlags.Indestructible) != 0;
                    if (!solid && ((s.flags & ShotFlags.PierceAll) != 0 || s.pierce > 0))
                    {
                        if (s.pierce > 0) s.pierce--;
                        if ((s.flags & ShotFlags.Retarget) != 0) s.targetId = 0;
                        continue;
                    }
                    // Shot is consumed.
                    if (s.blast > 0f) Explode(s.x, s.y, s.blast, s.damage, owner, s.element, s.source, BlastStyle(s.kind));
                    Shots.RemoveAt(i);
                    removed = true;
                    break;
                }
                if (removed) continue;

                if (s.age >= s.life || Field.Outside(s.x, s.y, 0.8f))
                {
                    ExpireShot(owner, ref s, i);
                }
            }
        }

        private static int BlastStyle(ShotKind k)
        {
            switch (k)
            {
                case ShotKind.Coconut:
                case ShotKind.MiniCoconut: return 2;
                case ShotKind.BubbleShot:
                case ShotKind.MiniBubble:
                case ShotKind.TidalBubble: return 9;
                case ShotKind.Meteor: return 1;
                case ShotKind.StarShot:
                case ShotKind.WishStar:
                case ShotKind.StarBomb: return 10;
                default: return 0;
            }
        }

        private void ExpireShot(Player owner, ref PlayerShot s, int index)
        {
            bool inField = !Field.Outside(s.x, s.y, 0.2f);
            if ((s.flags & ShotFlags.ExplodeOnExpire) != 0 && s.blast > 0f && inField)
                Explode(s.x, s.y, s.blast, s.damage, owner, s.element, s.source, BlastStyle(s.kind));
            if ((s.flags & ShotFlags.Notify) != 0)
            {
                Weapon w = WeaponFor(owner, ref s);
                if (w != null) w.OnShotExpired(this, owner, ref s, inField);
            }
            Shots.RemoveAt(index);
        }

        private void HitEnemyWithShot(Player owner, ref PlayerShot s, Enemy e)
        {
            bool canCrit = (s.flags & ShotFlags.NoCrit) == 0;
            // Explosive shots deal their damage through the blast (so the direct target is not hit twice).
            bool directDamage = s.blast <= 0f || (s.flags & ShotFlags.PierceAll) != 0 || s.pierce > 0;
            float ex = e.X, ey = e.Y;
            if ((s.flags & ShotFlags.Burn) != 0) ApplyBurn(e, s.status, 3f, owner);
            if ((s.flags & ShotFlags.Chill) != 0) ApplyChill(e, s.status, owner, true);
            if ((s.flags & ShotFlags.Soak) != 0) ApplySoak(e, s.status > 0f ? s.status : 3f);
            if ((s.flags & ShotFlags.Shock) != 0) ApplyShock(e, 2f);
            if ((s.flags & ShotFlags.Pull) != 0) PullEnemy(e, s.x, s.y, 6f, 0.05f);
            if (directDamage) DamageEnemy(e, s.damage, owner, s.element, s.source, canCrit);
            if ((s.flags & ShotFlags.Notify) != 0)
            {
                Weapon w = WeaponFor(owner, ref s);
                if (w != null) w.OnShotHit(this, owner, ref s, e, ex, ey);
            }
        }
    }
}
