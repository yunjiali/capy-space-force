using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>Particle looks understood by the shapes shader (mode 2).</summary>
    public enum ParticleKind : byte { Dot = 0, Spark = 1, Ring = 2, Star = 3, Smoke = 4, Shape = 5, Flare = 6 }

    public struct Particle
    {
        public float x, y, vx, vy;
        public float drag;          // per-second velocity damping
        public float gravity;       // world units / s² along −y
        public float age, life;
        public float size0, size1;  // half-size at birth and at death
        public float rot, spin;
        public float param;
        public Vector4 c0, c1;      // linear HDR colour at birth and at death (a = opacity)
        public ParticleKind kind;
        public bool alongVelocity;  // orient local +x along the velocity (sparks, streaks)
    }

    /// <summary>
    /// A pooled CPU particle field. Purely decorative: nothing here ever feeds back into the simulation, so it may
    /// use its own random numbers and drop particles freely when the budget is exhausted.
    /// </summary>
    public sealed class ParticleField
    {
        private Particle[] _items;
        private uint _rng = 0x9E3779B9u;

        public int Count { get; private set; }
        public int Capacity => _items.Length;
        public int Budget;              // soft cap (quality dependent); emits beyond it are skipped
        public int Skipped { get; private set; }

        public ParticleField(int capacity)
        {
            _items = new Particle[capacity];
            Budget = capacity;
        }

        public void Clear() { Count = 0; }

        // ---- tiny deterministic-enough random source (kept private so decorative effects never touch gameplay RNG) ----
        public float Next()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / 16777216f;
        }
        public float Range(float a, float b) => a + (b - a) * Next();

        public bool Emit(in Particle p)
        {
            if (Count >= Budget || Count >= _items.Length) { Skipped++; return false; }
            _items[Count++] = p;
            return true;
        }

        /// <summary>A burst of particles flying outwards from a point.</summary>
        public void Burst(float x, float y, int count, float speedMin, float speedMax, float lifeMin, float lifeMax,
                          float size0, float size1, in Vector4 c0, in Vector4 c1, ParticleKind kind,
                          float drag = 2.5f, float gravity = 0f, float angle = 0f, float spread = 6.2831853f,
                          float param = 0f, float radius = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = angle + (Next() - 0.5f) * spread;
                float s = Range(speedMin, speedMax);
                float r = radius * Mathf.Sqrt(Next());
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                Particle p;
                p.x = x + ca * r; p.y = y + sa * r;
                p.vx = ca * s; p.vy = sa * s;
                p.drag = drag; p.gravity = gravity;
                p.age = 0f; p.life = Range(lifeMin, lifeMax);
                float k = Range(0.75f, 1.25f);
                p.size0 = size0 * k; p.size1 = size1 * k;
                p.rot = Next() * 6.2831853f; p.spin = Range(-4f, 4f);
                p.param = param;
                p.c0 = c0; p.c1 = c1;
                p.kind = kind;
                p.alongVelocity = kind == ParticleKind.Spark;
                if (!Emit(p)) return;
            }
        }

        /// <summary>A single stationary particle (flash, expanding ring, glyph).</summary>
        public void Single(float x, float y, float life, float size0, float size1, in Vector4 c0, in Vector4 c1, ParticleKind kind, float param = 0f, float rot = 0f, float spin = 0f)
        {
            Particle p;
            p.x = x; p.y = y; p.vx = 0f; p.vy = 0f; p.drag = 0f; p.gravity = 0f;
            p.age = 0f; p.life = life; p.size0 = size0; p.size1 = size1;
            p.rot = rot; p.spin = spin; p.param = param;
            p.c0 = c0; p.c1 = c1; p.kind = kind; p.alongVelocity = false;
            Emit(p);
        }

        /// <summary>A particle with an explicit velocity.</summary>
        public void Shoot(float x, float y, float vx, float vy, float life, float size0, float size1, in Vector4 c0, in Vector4 c1, ParticleKind kind, float drag = 0f, float gravity = 0f, float param = 0f)
        {
            Particle p;
            p.x = x; p.y = y; p.vx = vx; p.vy = vy; p.drag = drag; p.gravity = gravity;
            p.age = 0f; p.life = life; p.size0 = size0; p.size1 = size1;
            p.rot = Next() * 6.2831853f; p.spin = 0f; p.param = param;
            p.c0 = c0; p.c1 = c1; p.kind = kind; p.alongVelocity = kind == ParticleKind.Spark;
            Emit(p);
        }

        public void Step(float dt)
        {
            Particle[] items = _items;
            for (int i = Count - 1; i >= 0; i--)
            {
                ref Particle p = ref items[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    Count--;
                    if (i != Count) items[i] = items[Count];
                    continue;
                }
                float damp = 1f - p.drag * dt;
                if (damp < 0f) damp = 0f;
                p.vx *= damp; p.vy = p.vy * damp - p.gravity * dt;
                p.x += p.vx * dt; p.y += p.vy * dt;
                p.rot += p.spin * dt;
            }
        }

        public void Draw(QuadBatch batch)
        {
            Particle[] items = _items;
            Vector4 zero = Vector4.zero;
            for (int i = 0; i < Count; i++)
            {
                ref Particle p = ref items[i];
                float t = p.age / p.life;
                float size = p.size0 + (p.size1 - p.size0) * t;
                if (size <= 0.001f) continue;
                float fade = 1f - t * t;
                Vector4 c = p.c0 + (p.c1 - p.c0) * t;
                c.w *= fade;
                float dx, dy;
                if (p.alongVelocity)
                {
                    float s = Mathf.Sqrt(p.vx * p.vx + p.vy * p.vy);
                    if (s > 1e-4f) { dx = p.vx / s; dy = p.vy / s; } else { dx = 1f; dy = 0f; }
                }
                else { dx = Mathf.Cos(p.rot); dy = Mathf.Sin(p.rot); }
                batch.AddSprite(p.x, p.y, size, dx, dy, 128f + (float)p.kind, p.param, c, zero, zero);
            }
        }
    }
}
