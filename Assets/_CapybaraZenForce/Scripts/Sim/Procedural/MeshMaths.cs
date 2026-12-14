using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    /// <summary>A tiny engine-free 3D vector (the Sim assembly must not reference UnityEngine).</summary>
    public struct V3
    {
        public float X, Y, Z;

        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static V3 Zero => new V3(0f, 0f, 0f);
        public static V3 UnitX => new V3(1f, 0f, 0f);
        public static V3 UnitY => new V3(0f, 1f, 0f);
        public static V3 UnitZ => new V3(0f, 0f, 1f);

        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator -(V3 a) => new V3(-a.X, -a.Y, -a.Z);
        public static V3 operator *(V3 a, float s) => new V3(a.X * s, a.Y * s, a.Z * s);
        public static V3 operator *(float s, V3 a) => new V3(a.X * s, a.Y * s, a.Z * s);

        public float LengthSquared => X * X + Y * Y + Z * Z;
        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);

        public V3 Normalised()
        {
            float l = Length;
            return l > 1e-12f ? new V3(X / l, Y / l, Z / l) : new V3(0f, 0f, 1f);
        }

        public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static V3 Lerp(V3 a, V3 b, float t) => new V3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);

        /// <summary>Any unit vector perpendicular to this one (prefers the horizontal plane).</summary>
        public V3 Perpendicular()
        {
            V3 n = Normalised();
            V3 reference = MathF.Abs(n.Z) < 0.9f ? UnitZ : UnitX;
            return Cross(reference, n).Normalised();
        }
    }

    /// <summary>A 3×4 affine transform (rotation/scale plus translation).</summary>
    public struct Xf
    {
        public float A00, A01, A02, A10, A11, A12, A20, A21, A22, Tx, Ty, Tz;

        public static Xf Identity
        {
            get
            {
                Xf m = default;
                m.A00 = m.A11 = m.A22 = 1f;
                return m;
            }
        }

        public static Xf Translation(float x, float y, float z)
        {
            Xf m = Identity;
            m.Tx = x; m.Ty = y; m.Tz = z;
            return m;
        }

        public static Xf Scaling(float x, float y, float z)
        {
            Xf m = default;
            m.A00 = x; m.A11 = y; m.A22 = z;
            return m;
        }

        public static Xf RotationX(float degrees)
        {
            float a = degrees * (MathF.PI / 180f), c = MathF.Cos(a), s = MathF.Sin(a);
            Xf m = Identity;
            m.A11 = c; m.A12 = -s; m.A21 = s; m.A22 = c;
            return m;
        }

        public static Xf RotationY(float degrees)
        {
            float a = degrees * (MathF.PI / 180f), c = MathF.Cos(a), s = MathF.Sin(a);
            Xf m = Identity;
            m.A00 = c; m.A02 = s; m.A20 = -s; m.A22 = c;
            return m;
        }

        public static Xf RotationZ(float degrees)
        {
            float a = degrees * (MathF.PI / 180f), c = MathF.Cos(a), s = MathF.Sin(a);
            Xf m = Identity;
            m.A00 = c; m.A01 = -s; m.A10 = s; m.A11 = c;
            return m;
        }

        /// <summary>Returns a∘b: <paramref name="b"/> is applied first, then <paramref name="a"/>.</summary>
        public static Xf Mul(Xf a, Xf b)
        {
            Xf m;
            m.A00 = a.A00 * b.A00 + a.A01 * b.A10 + a.A02 * b.A20;
            m.A01 = a.A00 * b.A01 + a.A01 * b.A11 + a.A02 * b.A21;
            m.A02 = a.A00 * b.A02 + a.A01 * b.A12 + a.A02 * b.A22;
            m.A10 = a.A10 * b.A00 + a.A11 * b.A10 + a.A12 * b.A20;
            m.A11 = a.A10 * b.A01 + a.A11 * b.A11 + a.A12 * b.A21;
            m.A12 = a.A10 * b.A02 + a.A11 * b.A12 + a.A12 * b.A22;
            m.A20 = a.A20 * b.A00 + a.A21 * b.A10 + a.A22 * b.A20;
            m.A21 = a.A20 * b.A01 + a.A21 * b.A11 + a.A22 * b.A21;
            m.A22 = a.A20 * b.A02 + a.A21 * b.A12 + a.A22 * b.A22;
            m.Tx = a.A00 * b.Tx + a.A01 * b.Ty + a.A02 * b.Tz + a.Tx;
            m.Ty = a.A10 * b.Tx + a.A11 * b.Ty + a.A12 * b.Tz + a.Ty;
            m.Tz = a.A20 * b.Tx + a.A21 * b.Ty + a.A22 * b.Tz + a.Tz;
            return m;
        }

        public V3 Apply(V3 p) => new V3(
            A00 * p.X + A01 * p.Y + A02 * p.Z + Tx,
            A10 * p.X + A11 * p.Y + A12 * p.Z + Ty,
            A20 * p.X + A21 * p.Y + A22 * p.Z + Tz);

        /// <summary>The inverse transform (identity when the matrix is singular).</summary>
        public Xf Inverse()
        {
            float det = Determinant;
            if (MathF.Abs(det) < 1e-12f) return Identity;
            float id = 1f / det;
            Xf m;
            m.A00 = (A11 * A22 - A12 * A21) * id;
            m.A01 = (A02 * A21 - A01 * A22) * id;
            m.A02 = (A01 * A12 - A02 * A11) * id;
            m.A10 = (A12 * A20 - A10 * A22) * id;
            m.A11 = (A00 * A22 - A02 * A20) * id;
            m.A12 = (A02 * A10 - A00 * A12) * id;
            m.A20 = (A10 * A21 - A11 * A20) * id;
            m.A21 = (A01 * A20 - A00 * A21) * id;
            m.A22 = (A00 * A11 - A01 * A10) * id;
            m.Tx = -(m.A00 * Tx + m.A01 * Ty + m.A02 * Tz);
            m.Ty = -(m.A10 * Tx + m.A11 * Ty + m.A12 * Tz);
            m.Tz = -(m.A20 * Tx + m.A21 * Ty + m.A22 * Tz);
            return m;
        }

        public float Determinant =>
            A00 * (A11 * A22 - A12 * A21) - A01 * (A10 * A22 - A12 * A20) + A02 * (A10 * A21 - A11 * A20);
    }

    /// <summary>Colour helpers. Colours are 0xAARRGGBB with A used as the emission mask.</summary>
    public static class Tint
    {
        public const uint Fur = 0xB07A4A;
        public const uint FurLight = 0xDDB483;
        public const uint FurDark = 0x8C5C38;
        public const uint Nose = 0x5B3B2A;
        public const uint Ink = 0x221A1C;
        public const uint White = 0xFFFFFF;
        public const uint Cream = 0xFFF3D6;
        public const uint Orange = 0xFF8A1E;
        public const uint OrangeDeep = 0xF06A0A;
        public const uint Leaf = 0x58B947;
        public const uint LeafDark = 0x2F8A3A;
        public const uint Wood = 0x9A6B43;
        public const uint WoodDark = 0x6B4630;
        public const uint Steel = 0xA9B4C0;
        public const uint SteelDark = 0x59636F;
        public const uint Gunmetal = 0x39414C;
        public const uint Gold = 0xFFC83D;
        public const uint Glass = 0xBFEFFF;
        public const uint Red = 0xE5484D;
        public const uint Pink = 0xFF8FB3;
        public const uint Sky = 0x6FC8FF;
        public const uint Stone = 0x9A9484;

        public static uint Rgb(float r, float g, float b, int emission = 0)
        {
            int ri = (int)MathF.Round(Clamp01(r) * 255f), gi = (int)MathF.Round(Clamp01(g) * 255f), bi = (int)MathF.Round(Clamp01(b) * 255f);
            return ((uint)(emission & 255) << 24) | ((uint)ri << 16) | ((uint)gi << 8) | (uint)bi;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        public static float R(uint c) => ((c >> 16) & 255) / 255f;
        public static float G(uint c) => ((c >> 8) & 255) / 255f;
        public static float B(uint c) => (c & 255) / 255f;
        public static int A(uint c) => (int)(c >> 24);

        /// <summary>Linear blend of two colours (the emission mask is blended too).</summary>
        public static uint Mix(uint a, uint b, float t)
        {
            t = Clamp01(t);
            float ea = A(a), eb = A(b);
            return Rgb(R(a) + (R(b) - R(a)) * t, G(a) + (G(b) - G(a)) * t, B(a) + (B(b) - B(a)) * t, (int)MathF.Round(ea + (eb - ea) * t));
        }

        /// <summary>Darkens towards a slightly cool black so shadows never look muddy.</summary>
        public static uint Dark(uint c, float amount)
        {
            float k = 1f - Clamp01(amount);
            return Rgb(R(c) * k, G(c) * k, B(c) * (k + (1f - k) * 0.12f), A(c));
        }

        public static uint Light(uint c, float amount)
        {
            float t = Clamp01(amount);
            return Rgb(R(c) + (1f - R(c)) * t, G(c) + (1f - G(c)) * t, B(c) + (1f - B(c)) * t, A(c));
        }

        /// <summary>The same colour with an emission mask (255 = fully self-lit).</summary>
        public static uint Glow(uint c, int emission = 255) => (c & 0x00FFFFFF) | ((uint)(emission & 255) << 24);

        public static uint Matte(uint c) => c & 0x00FFFFFF;

        public static uint Hsv(float hueDegrees, float s, float v, int emission = 0)
        {
            float h = hueDegrees % 360f;
            if (h < 0f) h += 360f;
            float c = v * s, x = c * (1f - MathF.Abs((h / 60f) % 2f - 1f)), m = v - c;
            float r, g, b;
            if (h < 60f) { r = c; g = x; b = 0f; }
            else if (h < 120f) { r = x; g = c; b = 0f; }
            else if (h < 180f) { r = 0f; g = c; b = x; }
            else if (h < 240f) { r = 0f; g = x; b = c; }
            else if (h < 300f) { r = x; g = 0f; b = c; }
            else { r = c; g = 0f; b = x; }
            return Rgb(r + m, g + m, b + m, emission);
        }

        public static void ToHsv(uint c, out float hueDegrees, out float s, out float v)
        {
            float r = R(c), g = G(c), b = B(c);
            float max = MathF.Max(r, MathF.Max(g, b)), min = MathF.Min(r, MathF.Min(g, b)), d = max - min;
            v = max;
            s = max <= 0f ? 0f : d / max;
            if (d <= 1e-6f) hueDegrees = 0f;
            else if (max == r) hueDegrees = 60f * (((g - b) / d) % 6f);
            else if (max == g) hueDegrees = 60f * ((b - r) / d + 2f);
            else hueDegrees = 60f * ((r - g) / d + 4f);
            if (hueDegrees < 0f) hueDegrees += 360f;
        }

        /// <summary>Rotates the hue and scales saturation/value; keeps the emission mask.</summary>
        public static uint Shift(uint c, float hueDegrees, float saturationMul = 1f, float valueMul = 1f)
        {
            ToHsv(c, out float h, out float s, out float v);
            return Hsv(h + hueDegrees, Clamp01(s * saturationMul), Clamp01(v * valueMul), A(c));
        }

        /// <summary>Perceived brightness, 0..1.</summary>
        public static float Luma(uint c) => 0.299f * R(c) + 0.587f * G(c) + 0.114f * B(c);
    }

    /// <summary>Deterministic hashing and value noise for procedural variation (no System.Random).</summary>
    public static class Hashing
    {
        /// <summary>FNV-1a over the characters of an identifier. Null and empty strings hash to fixed values.</summary>
        public static uint Of(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                if (s != null)
                {
                    for (int i = 0; i < s.Length; i++)
                    {
                        h ^= s[i];
                        h *= 16777619u;
                    }
                }
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return h;
            }
        }

        public static uint Mix(uint a, uint b)
        {
            unchecked
            {
                uint h = a * 2654435761u ^ (b + 0x9E3779B9u + (a << 6) + (a >> 2));
                h ^= h >> 16; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return h;
            }
        }

        /// <summary>Uniform value in [0, 1) for a lattice point.</summary>
        public static float Lattice(int x, int y, int z, uint seed)
        {
            unchecked
            {
                uint h = seed;
                h = Mix(h, (uint)x);
                h = Mix(h, (uint)y);
                h = Mix(h, (uint)z);
                return (h >> 8) * (1f / 16777216f);
            }
        }

        /// <summary>Smooth 3D value noise in [0, 1].</summary>
        public static float Noise(float x, float y, float z, uint seed)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y), iz = (int)MathF.Floor(z);
            float fx = x - ix, fy = y - iy, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float c000 = Lattice(ix, iy, iz, seed), c100 = Lattice(ix + 1, iy, iz, seed);
            float c010 = Lattice(ix, iy + 1, iz, seed), c110 = Lattice(ix + 1, iy + 1, iz, seed);
            float c001 = Lattice(ix, iy, iz + 1, seed), c101 = Lattice(ix + 1, iy, iz + 1, seed);
            float c011 = Lattice(ix, iy + 1, iz + 1, seed), c111 = Lattice(ix + 1, iy + 1, iz + 1, seed);
            float x00 = c000 + (c100 - c000) * fx, x10 = c010 + (c110 - c010) * fx;
            float x01 = c001 + (c101 - c001) * fx, x11 = c011 + (c111 - c011) * fx;
            float y0 = x00 + (x10 - x00) * fy, y1 = x01 + (x11 - x01) * fy;
            return y0 + (y1 - y0) * fz;
        }
    }

    /// <summary>2D outlines (x, y pairs, counter-clockwise) for <see cref="MeshBuilder.Extrude"/>.</summary>
    public static class Shape2D
    {
        public static float[] Circle(float r, int n, float ry = -1f)
        {
            if (ry < 0f) ry = r;
            float[] p = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = MathF.PI * 2f * i / n;
                p[i * 2] = MathF.Cos(a) * r;
                p[i * 2 + 1] = MathF.Sin(a) * ry;
            }
            return p;
        }

        public static float[] Polygon(int sides, float r, float rotationDegrees = 0f)
        {
            float[] p = new float[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                float a = MathF.PI * 2f * i / sides + rotationDegrees * (MathF.PI / 180f);
                p[i * 2] = MathF.Cos(a) * r;
                p[i * 2 + 1] = MathF.Sin(a) * r;
            }
            return p;
        }

        /// <summary>A star with its first point towards +Y.</summary>
        public static float[] Star(int points, float outer, float inner, float rotationDegrees = 0f)
        {
            float[] p = new float[points * 4];
            for (int i = 0; i < points * 2; i++)
            {
                float a = MathF.PI * i / points + MathF.PI * 0.5f + rotationDegrees * (MathF.PI / 180f);
                float r = (i & 1) == 0 ? outer : inner;
                p[i * 2] = MathF.Cos(a) * r;
                p[i * 2 + 1] = MathF.Sin(a) * r;
            }
            return p;
        }

        /// <summary>A plump heart, point towards −Y, roughly <paramref name="size"/> wide.</summary>
        public static float[] Heart(float size, int n = 20)
        {
            float[] p = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float t = MathF.PI * 2f * i / n;
                float s = MathF.Sin(t);
                float x = 16f * s * s * s;
                float y = 13f * MathF.Cos(t) - 5f * MathF.Cos(2f * t) - 2f * MathF.Cos(3f * t) - MathF.Cos(4f * t);
                // The classic curve runs clockwise; negate x to make it counter-clockwise.
                p[i * 2] = -x * size / 32f;
                p[i * 2 + 1] = (y + 2.5f) * size / 32f;
            }
            return p;
        }

        public static float[] Gear(int teeth, float outer, float inner)
        {
            float[] p = new float[teeth * 8];
            for (int i = 0; i < teeth; i++)
            {
                float step = MathF.PI * 2f / teeth, a0 = step * i;
                float[] offs = { 0.0f, 0.18f, 0.5f, 0.68f };
                float[] rad = { inner, outer, outer, inner };
                for (int k = 0; k < 4; k++)
                {
                    float a = a0 + offs[k] * step;
                    p[(i * 4 + k) * 2] = MathF.Cos(a) * rad[k];
                    p[(i * 4 + k) * 2 + 1] = MathF.Sin(a) * rad[k];
                }
            }
            return p;
        }

        /// <summary>A cartoon lightning bolt pointing towards −Y, about <paramref name="w"/> × <paramref name="h"/>.</summary>
        public static float[] Bolt(float w, float h)
        {
            float[] u =
            {
                0.10f, 0.50f, -0.40f, -0.06f, -0.06f, -0.06f, -0.22f, -0.50f, 0.42f, 0.10f, 0.08f, 0.10f, 0.34f, 0.50f
            };
            // Listed clockwise above; reverse to counter-clockwise.
            float[] p = new float[u.Length];
            int n = u.Length / 2;
            for (int i = 0; i < n; i++)
            {
                p[i * 2] = u[(n - 1 - i) * 2] * w;
                p[i * 2 + 1] = u[(n - 1 - i) * 2 + 1] * h;
            }
            return p;
        }

        /// <summary>A leaf / petal outline from the origin along +Y.</summary>
        public static float[] Leaf(float length, float width, int n = 6, float tipSharpness = 0.6f)
        {
            float[] p = new float[n * 4];
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                p[k++] = HalfLeaf(t, width, tipSharpness);
                p[k++] = t * length;
            }
            for (int i = n; i > 0; i--)
            {
                float t = (float)i / n;
                p[k++] = -HalfLeaf(t, width, tipSharpness);
                p[k++] = t * length;
            }
            return p;
        }

        private static float HalfLeaf(float t, float width, float tipSharpness)
        {
            if (t <= 0f) return width * 0.12f;
            if (t >= 1f) return 0f;
            float s = MathF.Sin(MathF.PI * MathF.Pow(t, tipSharpness));
            return MathF.Max(0.0005f, width * 0.5f * s);
        }

        /// <summary>A crescent moon opening towards +X.</summary>
        public static float[] Crescent(float r, float thickness, int n = 10)
        {
            float[] p = new float[n * 4];
            int k = 0;
            float span = MathF.PI * 1.5f, start = MathF.PI * 0.25f;
            for (int i = 0; i <= n - 1; i++)
            {
                float a = start + span * i / (n - 1);
                p[k++] = MathF.Cos(a) * r;
                p[k++] = MathF.Sin(a) * r;
            }
            float rin = r * (1f - thickness), shift = r * thickness * 0.75f;
            for (int i = n - 1; i >= 0; i--)
            {
                float a = start + span * i / (n - 1);
                float f = i == 0 || i == n - 1 ? 0.985f : 1f;
                p[k++] = MathF.Cos(a) * rin * f + shift * (i == 0 || i == n - 1 ? 0.2f : 1f);
                p[k++] = MathF.Sin(a) * rin * f;
            }
            return p;
        }

        public static float[] RoundedRect(float hw, float hh, float r, int perCorner = 3)
        {
            r = MathF.Min(r, MathF.Min(hw, hh));
            List<float> p = new List<float>();
            for (int q = 0; q < 4; q++)
            {
                float cx = (q == 0 || q == 3 ? 1f : -1f) * (hw - r), cy = (q < 2 ? 1f : -1f) * (hh - r);
                for (int i = 0; i <= perCorner; i++)
                {
                    float a = MathF.PI * 0.5f * (q + (float)i / perCorner);
                    p.Add(cx + MathF.Cos(a) * r);
                    p.Add(cy + MathF.Sin(a) * r);
                }
            }
            return p.ToArray();
        }

        /// <summary>A plus sign (a friendly "repair" symbol; deliberately not a red cross).</summary>
        public static float[] Plus(float size, float arm)
        {
            float s = size * 0.5f, a = arm * 0.5f;
            return new[] { a, -s, a, -a, s, -a, s, a, a, a, a, s, -a, s, -a, a, -s, a, -s, -a, -a, -a, -a, -s };
        }

        public static float[] Arrow(float length, float width, float headLength, float shaft)
        {
            float w = width * 0.5f, s = shaft * 0.5f, y1 = length - headLength;
            return new[] { -s, 0f, s, 0f, s, y1, w, y1, 0f, length, -w, y1, -s, y1 };
        }

        /// <summary>A puffy cloud outline made of overlapping lobes.</summary>
        public static float[] Cloud(float w, float h, int lobes, uint seed)
        {
            int per = 4, n = lobes * per;
            float[] p = new float[n * 2];
            for (int i = 0; i < n; i++)
            {
                float a = MathF.PI * 2f * i / n;
                float bump = 0.82f + 0.18f * MathF.Abs(MathF.Cos(a * lobes * 0.5f + Hashing.Lattice(0, 0, 0, seed) * 6f));
                p[i * 2] = MathF.Cos(a) * w * bump;
                p[i * 2 + 1] = MathF.Sin(a) * h * bump;
            }
            return p;
        }
    }
}
