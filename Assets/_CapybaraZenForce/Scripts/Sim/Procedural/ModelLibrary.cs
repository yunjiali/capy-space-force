using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    /// <summary>
    /// Every 3D model in the game, generated in code: aircraft, capybara pilots, enemies, bosses,
    /// pickups, orbiters and scenery. The models are deterministic (the same inputs always give
    /// bit-identical meshes), engine-free, and coloured per vertex for the toon shader.
    ///
    /// Shared conventions: X = right, Y = forward (noses point to +Y, enemies included — the view
    /// turns them round), Z = up towards the camera. Colours are 0xAARRGGBB with A as the emission
    /// mask. See <see cref="MeshData"/>.
    /// </summary>
    public static partial class ModelLibrary
    {
        // ---- triangle budgets (hard caps, enforced by the test-suite) ------------------------------
        public const int AircraftTriangleBudget = 3000;
        public const int PilotTriangleBudget = 2200;
        public const int BustTriangleBudget = 1200;
        public const int EnemyTriangleBudget = 900;
        public const int BossTriangleBudget = 7000;
        public const int ModuleTriangleBudget = 600;
        public const int PickupTriangleBudget = 300;
        public const int OrbiterTriangleBudget = 400;
        public const int PropTriangleBudget = 900;

        /// <summary>XY footprint radius every player aircraft is fitted to (the contract allows 0.7).</summary>
        public const float AircraftRadius = 0.68f;
        /// <summary>Enemy meshes are fitted to this multiple of <see cref="EnemyDef.Radius"/>.</summary>
        public const float EnemyFootprint = 1.2f;
        /// <summary>Boss bodies are authored so their main mass reaches about this multiple of <see cref="BossDef.Radius"/>.</summary>
        public const float BossFootprint = 1.4f;
        public const float PickupRadius = 0.22f;

        private static readonly float[] LodSteps = { 1f, 0.84f, 0.7f, 0.58f, 0.46f, 0.36f, 0.28f };

        /// <summary>
        /// Runs a recipe at decreasing levels of detail until it fits the triangle budget, so even an
        /// unexpected combination of keywords can never exceed a hard cap.
        /// </summary>
        private static MeshBuilder BuildCapped(int budget, Action<MeshBuilder> recipe)
        {
            MeshBuilder b = null;
            for (int i = 0; i < LodSteps.Length; i++)
            {
                b = new MeshBuilder { Lod = LodSteps[i] };
                recipe(b);
                if (b.TriangleCount <= budget) break;
            }
            return b;
        }

        private static MeshData Finish(MeshBuilder b, float ao = 0.5f, float ground = 0.16f)
        {
            b.AmbientOcclusion(ao);
            b.GroundShade(ground);
            return b.ToMesh();
        }

        // ---- identifier helpers --------------------------------------------------------------------

        private static readonly char[] Separators = { '_', '-', ':', ' ', '.', '/' };

        private static string[] Tokens(string id)
        {
            if (string.IsNullOrEmpty(id)) return Array.Empty<string>();
            return id.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool Has(string[] tokens, params string[] words)
        {
            for (int t = 0; t < tokens.Length; t++)
                for (int w = 0; w < words.Length; w++)
                    if (tokens[t] == words[w] || (words[w].Length >= 4 && tokens[t].Contains(words[w]))) return true;
            return false;
        }

        /// <summary>Deterministic value in [0, 1) for an identifier hash and a salt.</summary>
        private static float Rand(uint seed, int salt) => (Hashing.Mix(seed, (uint)salt * 7919u + 13u) >> 8) * (1f / 16777216f);

        private static float Rand(uint seed, int salt, float min, float max) => min + (max - min) * Rand(seed, salt);

        private static int Pick(uint seed, int salt, int count) => count <= 1 ? 0 : (int)(Hashing.Mix(seed, (uint)salt * 104729u + 7u) % (uint)count);

        private static Sec S(float x, float y, float z, float w, float h, float exp = 2f) => new Sec(x, y, z, w, h, exp);
        private static V3 P3(float x, float y, float z) => new V3(x, y, z);

        // ---- small shared parts --------------------------------------------------------------------

        /// <summary>A jet engine pod along Y from <paramref name="yFront"/> back to <paramref name="yBack"/>, with a dark nozzle and a self-lit exhaust.</summary>
        private static void Engine(MeshBuilder b, float x, float z, float yFront, float yBack, float r, uint shell, uint glow, bool intake = true)
        {
            float len = yFront - yBack;
            b.Colour = shell;
            b.LatheY(x, z, 10, Cap.Round, Cap.None,
                yFront, r * 0.62f, yFront - len * 0.22f, r * 0.94f, yFront - len * 0.55f, r, yBack + len * 0.12f, r * 0.9f, yBack, r * 0.74f);
            if (intake)
            {
                b.Colour = Tint.Dark(shell, 0.45f);
                b.Torus(x, yFront - len * 0.24f, z, r * 0.9f, r * 0.09f, 10, 4, 'Y');
            }
            b.Colour = Tint.Gunmetal;
            b.Torus(x, yBack, z, r * 0.74f, r * 0.16f, 10, 5, 'Y');
            b.Colour = Tint.Glow(glow);
            b.Ellipsoid(x, yBack + r * 0.02f, z, r * 0.64f, r * 0.7f, r * 0.64f, 8, 3, 'Y', -90f, 0f, Cap.None, Cap.None);
        }

        /// <summary>A cannon barrel pointing to +Y with a bright muzzle.</summary>
        private static void Barrel(MeshBuilder b, float x, float z, float y0, float y1, float r, uint metal, uint glow)
        {
            b.Colour = metal;
            b.Cyl(P3(x, y0, z), P3(x, y1, z), r, r * 0.86f, 8, Cap.Round, Cap.Flat);
            b.Colour = Tint.Dark(metal, 0.35f);
            b.Torus(x, y1 - r * 0.5f, z, r * 0.98f, r * 0.26f, 8, 4, 'Y');
            b.Colour = Tint.Glow(glow);
            b.Ellipsoid(x, y1, z, r * 0.6f, r * 0.55f, r * 0.6f, 6, 3, 'Y', 0f, 90f, Cap.None, Cap.None);
        }

        /// <summary>A pair of round eyes with highlights and optional grumpy brows, looking along +Y and up.</summary>
        private static void Eyes(MeshBuilder b, float halfSpacing, float y, float z, float r, uint eye, uint brow, bool grumpy = true, bool pupils = false, int seg = 8)
        {
            b.Sym(() =>
            {
                b.Colour = eye;
                b.Ellipsoid(halfSpacing, y, z, r, r * 0.92f, r * 0.9f, seg, 4);
                if (pupils)
                {
                    b.Colour = Tint.Ink;
                    b.Ellipsoid(halfSpacing * 0.94f, y + r * 0.55f, z + r * 0.3f, r * 0.5f, r * 0.5f, r * 0.52f, 6, 3);
                    b.Colour = Tint.Glow(Tint.White, 120);
                    b.Ball(halfSpacing * 0.94f + r * 0.2f, y + r * 0.82f, z + r * 0.62f, r * 0.2f, 5, 2);
                }
                else
                {
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ball(halfSpacing + r * 0.3f, y + r * 0.45f, z + r * 0.62f, r * 0.26f, 5, 2);
                }
                if (grumpy)
                {
                    b.Colour = brow;
                    using (b.At(halfSpacing * 0.96f, y - r * 0.28f, z + r * 0.78f))
                    {
                        b.RotZ(24f);
                        b.RotY(-12f);
                        b.RBox(0f, 0f, 0f, r * 1.15f, r * 0.42f, r * 0.3f, r * 0.2f, 1, 1);
                    }
                }
            });
        }

        /// <summary>A single big machine eye: dark socket, glowing lens, highlight.</summary>
        private static void CyclopsEye(MeshBuilder b, float y, float z, float r, uint glow, uint socket)
        {
            b.Colour = socket;
            b.Ellipsoid(0f, y, z, r * 1.22f, r * 1.1f, r * 0.9f, 10, 4);
            b.Colour = Tint.Glow(glow);
            b.Ellipsoid(0f, y + r * 0.22f, z + r * 0.22f, r * 0.86f, r * 0.8f, r * 0.74f, 10, 4);
            b.Colour = Tint.Glow(Tint.White);
            b.Ball(r * 0.3f, y + r * 0.62f, z + r * 0.7f, r * 0.22f, 5, 2);
        }

        private static void Leaf(MeshBuilder b, V3 from, V3 to, float width, uint colour, float curl = 0.12f)
        {
            b.Colour = colour;
            b.Blade(from, to, V3.UnitZ, width, width * 0.18f, 4, 6, 0.7f, curl);
        }

        /// <summary>A flame tongue: hot at the root, bright and self-lit at the tip.</summary>
        private static void Flame(MeshBuilder b, V3 from, V3 to, float width, uint hot, uint tip, V3 up)
        {
            b.Colour = Tint.Glow(hot, 150);
            b.Gradient(Tint.Glow(tip, 255));
            b.Blade(from, to, up, width, width * 0.45f, 4, 6, 0.55f, 0.1f);
        }

        private static void StarShape(MeshBuilder b, float x, float y, float z, float r, float thickness, uint colour, int points = 5, float turn = 0f)
        {
            b.Colour = colour;
            using (b.At(x, y, z, turn))
                b.Extrude(Shape2D.Star(points, r, r * 0.5f), -thickness, thickness, 0.45f, thickness * 0.8f, false, true);
        }
    }
}
