using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Deterministic PCG32 random number generator. Every simulation, upgrade roll and procedural
    /// asset draws from an explicitly seeded instance so that runs are reproducible in tests.
    /// </summary>
    public sealed class Rng
    {
        private ulong _state;
        private readonly ulong _inc;

        public Rng(ulong seed, ulong stream = 54UL)
        {
            _state = 0UL;
            _inc = (stream << 1) | 1UL;
            NextU32();
            _state += seed;
            NextU32();
        }

        public uint NextU32()
        {
            ulong old = _state;
            _state = unchecked(old * 6364136223846793005UL + _inc);
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextU32() >> 8) * (1f / 16777216f);

        /// <summary>Uniform float in [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Uniform integer in [0, n).</summary>
        public int NextInt(int n)
        {
            if (n <= 1) return 0;
            return (int)(NextU32() % (uint)n);
        }

        /// <summary>Uniform integer in [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive) => min + NextInt(maxExclusive - min);

        public bool Chance(float probability) => NextFloat() < probability;
        public float Sign() => (NextU32() & 1u) == 0u ? -1f : 1f;
        public float Angle() => NextFloat() * MathX.Tau;

        /// <summary>Derives an independent generator (used so that e.g. upgrade rolls do not perturb enemy spawning).</summary>
        public Rng Fork(ulong salt) => new Rng(unchecked(((ulong)NextU32() << 32 | NextU32()) ^ (salt * 0x9E3779B97F4A7C15UL)), salt + 1UL);

        public void Shuffle<T>(System.Collections.Generic.IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
        }

        /// <summary>Stable 64-bit hash of a string (FNV-1a) for deriving seeds from identifiers.</summary>
        public static ulong Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h = unchecked(h * 1099511628211UL); }
            return h;
        }
    }
}
