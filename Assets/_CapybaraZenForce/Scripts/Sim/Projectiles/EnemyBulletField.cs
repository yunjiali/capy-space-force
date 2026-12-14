using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>Compact hostile projectile record. Kept as a plain struct in a pooled array.</summary>
    public struct EnemyBullet
    {
        public float bx, by;            // base position (before wave offset)
        public float x, y;              // actual position used for collision and rendering
        public float dirX, dirY;        // unit heading
        public float speed;
        public float accel;
        public float minSpeed, maxSpeed;
        public float turn;              // rad/s
        public float radius;
        public float age, life;
        public float delay;             // > 0: hanging in place
        public float releaseSpeed;
        public float waveAmp, waveFreq;
        public float homing, homingTime;
        public float slow;              // 0..1 temporary slow applied by player effects (decays)
        public int id;
        public ushort grazeMask;        // bit per player that already grazed this bullet
        public BulletShape shape;
        public byte palette;
        public BulletFlags flags;
        public byte bounces;
        public bool delayReaim;
        public bool reversed;
    }

    public struct BulletSpawn
    {
        public float x, y, angle, speed, accel, turn, radius, life, delay, releaseSpeed, waveAmp, waveFreq, homing, homingTime;
        public bool delayReaim;
        public BulletShape shape;
        public byte palette;
        public BulletFlags flags;
        public int bounces;
    }

    /// <summary>
    /// Centralised simulation of every hostile projectile: one array, one update loop, no per-bullet
    /// objects, no allocations after construction.
    /// </summary>
    public sealed class EnemyBulletField
    {
        public readonly EnemyBullet[] Items;
        public int Count;
        public int PeakCount;
        public int TotalSpawned;
        public int Dropped;             // spawns rejected because the pool was full
        private int _nextId = 1;

        public EnemyBulletField(int capacity = 4096)
        {
            Items = new EnemyBullet[capacity];
        }

        public int Capacity => Items.Length;

        public bool Spawn(ref BulletSpawn s)
        {
            if (Count >= Items.Length) { Dropped++; return false; }
            ref EnemyBullet b = ref Items[Count++];
            b = default(EnemyBullet);
            b.bx = b.x = s.x;
            b.by = b.y = s.y;
            b.dirX = MathF.Cos(s.angle);
            b.dirY = MathF.Sin(s.angle);
            b.speed = s.speed;
            b.accel = s.accel;
            b.minSpeed = 0.4f;
            b.maxSpeed = 14f;
            b.turn = s.turn;
            b.radius = s.radius > 0f ? s.radius : 0.14f;
            b.life = s.life > 0f ? s.life : 9f;
            b.delay = s.delay;
            b.releaseSpeed = s.releaseSpeed;
            b.delayReaim = s.delayReaim;
            b.waveAmp = s.waveAmp;
            b.waveFreq = s.waveFreq;
            b.homing = s.homing;
            b.homingTime = s.homingTime;
            b.shape = s.shape;
            b.palette = s.palette;
            b.flags = s.flags;
            b.bounces = (byte)MathX.Clamp(s.bounces, 0, 255);
            b.id = _nextId++;
            TotalSpawned++;
            if (Count > PeakCount) PeakCount = Count;
            return true;
        }

        public void RemoveAt(int i)
        {
            if (i < 0 || i >= Count) return;
            Count--;
            if (i != Count) Items[i] = Items[Count];
        }

        public void Clear() { Count = 0; }

        /// <summary>Advances every bullet by one step. <paramref name="sim"/> supplies targets for homing and re-aiming.</summary>
        public void Step(GameSim sim, float dt)
        {
            EnemyBullet[] items = Items;
            for (int i = Count - 1; i >= 0; i--)
            {
                ref EnemyBullet b = ref items[i];
                b.age += dt;
                if (b.age >= b.life) { RemoveAt(i); continue; }

                float k = 1f;
                if (b.slow > 0f) { k = 1f - MathX.Clamp01(b.slow); b.slow = MathX.Max(0f, b.slow - dt * 0.8f); }

                if (b.delay > 0f)
                {
                    // Hanging bullet: creep forward slowly so it never looks frozen, then launch.
                    b.delay -= dt * k;
                    b.bx += b.dirX * b.speed * 0.08f * dt;
                    b.by += b.dirY * b.speed * 0.08f * dt;
                    if (b.delay <= 0f)
                    {
                        if (b.delayReaim)
                        {
                            Vec2 t = sim.NearestPlayerPosition(b.bx, b.by);
                            float dx = t.x - b.bx, dy = t.y - b.by;
                            float l = MathF.Sqrt(dx * dx + dy * dy);
                            if (l > 1e-4f) { b.dirX = dx / l; b.dirY = dy / l; }
                        }
                        if (b.releaseSpeed > 0f) b.speed = b.releaseSpeed;
                    }
                    b.x = b.bx; b.y = b.by;
                    continue;
                }

                if (b.accel != 0f) b.speed = MathX.Clamp(b.speed + b.accel * dt, b.minSpeed, b.maxSpeed);

                if (b.turn != 0f)
                {
                    float c = MathF.Cos(b.turn * dt * k), s = MathF.Sin(b.turn * dt * k);
                    float nx = b.dirX * c - b.dirY * s;
                    b.dirY = b.dirX * s + b.dirY * c;
                    b.dirX = nx;
                }

                if (b.homing > 0f && b.age < b.homingTime)
                {
                    Vec2 t = sim.NearestPlayerPosition(b.bx, b.by);
                    float want = MathF.Atan2(t.y - b.by, t.x - b.bx);
                    float cur = MathF.Atan2(b.dirY, b.dirX);
                    float a = MathX.RotateTowards(cur, want, b.homing * dt * k);
                    b.dirX = MathF.Cos(a); b.dirY = MathF.Sin(a);
                }

                float v = b.speed * k * dt;
                b.bx += b.dirX * v;
                b.by += b.dirY * v;

                if ((b.flags & BulletFlags.Bounce) != 0 && b.bounces > 0)
                {
                    if ((b.bx < -Field.HalfW + b.radius && b.dirX < 0f) || (b.bx > Field.HalfW - b.radius && b.dirX > 0f))
                    {
                        b.dirX = -b.dirX; b.bounces--;
                    }
                    else if (b.by > Field.HalfH - b.radius && b.dirY > 0f)
                    {
                        b.dirY = -b.dirY; b.bounces--;
                    }
                }

                if (b.waveAmp != 0f)
                {
                    float w = MathF.Sin(b.age * b.waveFreq) * b.waveAmp;
                    b.x = b.bx - b.dirY * w;
                    b.y = b.by + b.dirX * w;
                }
                else
                {
                    b.x = b.bx; b.y = b.by;
                }

                if (Field.Outside(b.bx, b.by, Field.CullMargin + b.radius + MathX.Abs(b.waveAmp)))
                {
                    RemoveAt(i);
                }
            }
        }

        /// <summary>Reverses the heading of every reversible bullet (Dream Wonderland mechanic). Returns the number affected.</summary>
        public int ReverseAll()
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
            {
                ref EnemyBullet b = ref Items[i];
                if ((b.flags & BulletFlags.Reversible) == 0) continue;
                b.dirX = -b.dirX; b.dirY = -b.dirY;
                b.reversed = !b.reversed;
                b.age = MathX.Min(b.age, b.life * 0.5f);
                n++;
            }
            return n;
        }

        /// <summary>Removes bullets inside a circle. Returns how many were removed; positions are reported through <paramref name="onRemoved"/>.</summary>
        public int ClearCircle(float cx, float cy, float radius, bool includeUnpurifiable, Action<float, float> onRemoved = null)
        {
            int n = 0;
            float r2 = radius * radius;
            for (int i = Count - 1; i >= 0; i--)
            {
                ref EnemyBullet b = ref Items[i];
                float dx = b.x - cx, dy = b.y - cy;
                if (dx * dx + dy * dy > r2) continue;
                if (!includeUnpurifiable && (b.flags & BulletFlags.Unpurifiable) != 0) continue;
                onRemoved?.Invoke(b.x, b.y);
                RemoveAt(i);
                n++;
            }
            return n;
        }

        /// <summary>Removes bullets within <paramref name="halfWidth"/> of a segment (beam purification). Returns the number removed.</summary>
        public int ClearSegment(float ax, float ay, float bx2, float by2, float halfWidth, int max, Action<float, float> onRemoved = null)
        {
            int n = 0;
            for (int i = Count - 1; i >= 0 && n < max; i--)
            {
                ref EnemyBullet b = ref Items[i];
                if ((b.flags & BulletFlags.Unpurifiable) != 0) continue;
                float r = halfWidth + b.radius;
                if (MathX.DistSqPointSegment(b.x, b.y, ax, ay, bx2, by2) > r * r) continue;
                onRemoved?.Invoke(b.x, b.y);
                RemoveAt(i);
                n++;
            }
            return n;
        }

        /// <summary>Applies a temporary slow to bullets inside a circle.</summary>
        public void SlowCircle(float cx, float cy, float radius, float amount)
        {
            float r2 = radius * radius;
            for (int i = 0; i < Count; i++)
            {
                ref EnemyBullet b = ref Items[i];
                float dx = b.x - cx, dy = b.y - cy;
                if (dx * dx + dy * dy <= r2 && b.slow < amount) b.slow = amount;
            }
        }

        /// <summary>Bends gravity-affected bullets towards (or away from) a point.</summary>
        public void Attract(float cx, float cy, float radius, float strength, float dt, bool allBullets)
        {
            float r2 = radius * radius;
            for (int i = 0; i < Count; i++)
            {
                ref EnemyBullet b = ref Items[i];
                if (!allBullets && (b.flags & BulletFlags.GravityAffected) == 0) continue;
                if (b.delay > 0f) continue;
                float dx = cx - b.bx, dy = cy - b.by;
                float d2 = dx * dx + dy * dy;
                if (d2 > r2 || d2 < 1e-4f) continue;
                float d = MathF.Sqrt(d2);
                float pull = strength * (1f - d / radius) * dt / MathX.Max(0.5f, b.speed);
                float nx = b.dirX + dx / d * pull, ny = b.dirY + dy / d * pull;
                float l = MathF.Sqrt(nx * nx + ny * ny);
                if (l > 1e-5f) { b.dirX = nx / l; b.dirY = ny / l; }
            }
        }

        /// <summary>Moves every bullet inside the circle by (dx, dy): the entrance of a one-way portal.</summary>
        public void Teleport(float cx, float cy, float radius, float dx, float dy)
        {
            float r2 = radius * radius;
            for (int i = 0; i < Count; i++)
            {
                ref EnemyBullet b = ref Items[i];
                if (b.delay > 0f) continue;
                float ox = b.x - cx, oy = b.y - cy;
                if (ox * ox + oy * oy > r2) continue;
                b.bx += dx; b.by += dy; b.x += dx; b.y += dy;
                b.grazeMask = 0;
            }
        }

        /// <summary>Reflects bullets that fly into a round bumper back off its surface.</summary>
        public void Deflect(float cx, float cy, float radius)
        {
            for (int i = 0; i < Count; i++)
            {
                ref EnemyBullet b = ref Items[i];
                if (b.delay > 0f) continue;
                float ox = b.x - cx, oy = b.y - cy;
                float r = radius + b.radius;
                float d2 = ox * ox + oy * oy;
                if (d2 > r * r || d2 < 1e-6f) continue;
                float d = MathF.Sqrt(d2);
                float nx = ox / d, ny = oy / d;
                float dot = b.dirX * nx + b.dirY * ny;
                if (dot >= 0f) continue;                    // already leaving
                b.dirX -= 2f * dot * nx; b.dirY -= 2f * dot * ny;
                b.waveAmp = 0f; b.turn = 0f; b.homing = 0f; // a ricochet flies straight
                float push = r - d + 0.01f;
                b.bx += nx * push; b.by += ny * push; b.x += nx * push; b.y += ny * push;
            }
        }
    }
}
