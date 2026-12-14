using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Scenery props
        //
        //  Each world has eight props (variant 0..7) put together from a shared kit of trees, rocks,
        //  towers, pools and so on, coloured for that world. Props stand on Z = 0 and rise towards
        //  the camera; their footprint radius is between 1 and 3 units. Unknown environment ids are
        //  matched by keyword, then by a stable hash, so they always give something sensible.
        // =========================================================================================

        private enum PropTheme { Island, Jungle, Candy, Ocean, Frost, Volcano, Sky, Cyber, Asteroid, Gravity, Dream, Citadel }

        private struct ThemeKw
        {
            public string Word; public PropTheme Theme;
            public ThemeKw(string word, PropTheme theme) { Word = word; Theme = theme; }
        }

        private static readonly ThemeKw[] PropWords =
        {
            new ThemeKw("orange", PropTheme.Island), new ThemeKw("island", PropTheme.Island), new ThemeKw("beach", PropTheme.Island), new ThemeKw("tropic", PropTheme.Island),
            new ThemeKw("emerald", PropTheme.Jungle), new ThemeKw("amazon", PropTheme.Jungle), new ThemeKw("jungle", PropTheme.Jungle), new ThemeKw("forest", PropTheme.Jungle), new ThemeKw("swamp", PropTheme.Jungle),
            new ThemeKw("candy", PropTheme.Candy), new ThemeKw("sweet", PropTheme.Candy), new ThemeKw("sugar", PropTheme.Candy), new ThemeKw("dessert", PropTheme.Candy), new ThemeKw("choc", PropTheme.Candy),
            new ThemeKw("ocean", PropTheme.Ocean), new ThemeKw("reef", PropTheme.Ocean), new ThemeKw("coral", PropTheme.Ocean), new ThemeKw("water", PropTheme.Ocean), new ThemeKw("lagoon", PropTheme.Ocean),
            new ThemeKw("frost", PropTheme.Frost), new ThemeKw("ice", PropTheme.Frost), new ThemeKw("snow", PropTheme.Frost), new ThemeKw("glacier", PropTheme.Frost), new ThemeKw("arctic", PropTheme.Frost),
            new ThemeKw("volcano", PropTheme.Volcano), new ThemeKw("lava", PropTheme.Volcano), new ThemeKw("magma", PropTheme.Volcano), new ThemeKw("fire", PropTheme.Volcano), new ThemeKw("ember", PropTheme.Volcano),
            new ThemeKw("sky", PropTheme.Sky), new ThemeKw("temple", PropTheme.Sky), new ThemeKw("cloud", PropTheme.Sky), new ThemeKw("heaven", PropTheme.Sky), new ThemeKw("wind", PropTheme.Sky),
            new ThemeKw("cyber", PropTheme.Cyber), new ThemeKw("city", PropTheme.Cyber), new ThemeKw("neon", PropTheme.Cyber), new ThemeKw("tech", PropTheme.Cyber), new ThemeKw("factory", PropTheme.Cyber),
            new ThemeKw("asteroid", PropTheme.Asteroid), new ThemeKw("frontier", PropTheme.Asteroid), new ThemeKw("space", PropTheme.Asteroid), new ThemeKw("station", PropTheme.Asteroid), new ThemeKw("moon", PropTheme.Asteroid),
            new ThemeKw("gravity", PropTheme.Gravity), new ThemeKw("galaxy", PropTheme.Gravity), new ThemeKw("void", PropTheme.Gravity), new ThemeKw("wormhole", PropTheme.Gravity), new ThemeKw("nebula", PropTheme.Gravity),
            new ThemeKw("dream", PropTheme.Dream), new ThemeKw("wonderland", PropTheme.Dream), new ThemeKw("toy", PropTheme.Dream), new ThemeKw("library", PropTheme.Dream), new ThemeKw("sleep", PropTheme.Dream),
            new ThemeKw("nightmare", PropTheme.Citadel), new ThemeKw("citadel", PropTheme.Citadel), new ThemeKw("castle", PropTheme.Citadel), new ThemeKw("fortress", PropTheme.Citadel), new ThemeKw("dark", PropTheme.Citadel)
        };

        private static PropTheme PropThemeFor(string environmentId)
        {
            string[] tokens = Tokens(environmentId);
            for (int t = 0; t < tokens.Length; t++)
                for (int w = 0; w < PropWords.Length; w++)
                    if (tokens[t] == PropWords[w].Word || tokens[t].Contains(PropWords[w].Word)) return PropWords[w].Theme;
            return (PropTheme)Pick(Hashing.Of(environmentId ?? ""), 5, 12);
        }

        /// <summary>
        /// A piece of scenery for a world. <paramref name="variant"/> 0..7 selects the prop (other
        /// values wrap round). Stands on Z = 0; footprint radius between 1 and 3.
        /// </summary>
        public static MeshData Prop(string environmentId, int variant)
        {
            PropTheme theme = PropThemeFor(environmentId);
            int v = ((variant % 8) + 8) % 8;
            uint seed = Hashing.Mix(Hashing.Of(environmentId ?? ""), (uint)v + 77u);
            float size = 1f;
            MeshBuilder b = BuildCapped(PropTriangleBudget, mb =>
            {
                // Props are authored with their front towards +Y, then turned to face the camera, which
                // sits towards −Y (the bottom of the screen) and sees the top and the −Y side of things.
                mb.Push();
                mb.RotZ(180f);
                size = PropRecipe(mb, theme, v, seed);
                mb.Pop();
                // Tall, thin props get a patch of ground so that their footprint is in proportion.
                mb.Bounds(0, out V3 min, out V3 max);
                float need = max.Z / 2.8f;
                if (mb.RadiusXY() < need) PropGround(mb, theme, need, seed);
            });
            b.AmbientOcclusion(0.5f);
            b.GroundShade(0.2f);
            b.FitRadius(MathX.Clamp(size, 1f, 3f));
            return b.ToMesh();
        }

        private static readonly uint[] GroundColours =
        {
            0xE8D5A0, 0x3F8F3A, 0xFFD6E6, 0xE6D9B0, 0xF2F8FF, 0x3A2F2C, 0xF4F8FF, 0x2A2F52, 0x5E5568, 0x3D2C8D, 0xF4ECFF, 0x3A2F5B
        };

        private static void PropGround(MeshBuilder b, PropTheme theme, float r, uint seed)
        {
            uint ground = GroundColours[(int)theme];
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = ground;
            b.Gradient(Tint.Dark(ground, 0.12f));
            b.Ellipsoid(0f, 0f, 0f, r, r * 0.94f, r * 0.09f, 14, 3, 'Z', 0f, 90f, Cap.Flat, Cap.Flat);
            b.Displace(v0, i0, P3(0f, 0f, 0f), 0.05f, 2.4f / r, seed + 3u);
            for (int i = 0; i < 4; i++)
            {
                float a = 0.9f + i * 1.7f + Rand(seed, 40 + i), d = r * (0.62f + 0.2f * Rand(seed, 50 + i));
                b.Colour = theme == PropTheme.Cyber ? Tint.Glow(0x62E6FF, 200) : Tint.Dark(ground, 0.22f);
                b.Ball(MathF.Cos(a) * d, MathF.Sin(a) * d, r * 0.07f, r * 0.07f, 5, 3);
            }
        }

        // ---- the kit ---------------------------------------------------------------------------------

        private static void KitRock(MeshBuilder b, float x, float y, float r, float h, uint colour, uint seed, uint top = 0, float rough = 0.2f)
        {
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = colour;
            b.Ellipsoid(x, y, h * 0.3f, r, r * 0.86f, h, 9, 5, 'Z', -30f, 90f, Cap.Flat, Cap.Flat);
            b.Displace(v0, i0, P3(x, y, 0f), rough, 1.8f / MathF.Max(0.3f, r), seed, true);
            if (top != 0) b.PaintLocal(v0, (p, c) => p.Z > h * 0.72f ? top : c);
        }

        private static void KitRoundTree(MeshBuilder b, float x, float y, float h, uint trunk, uint leaf, uint fruit, uint seed)
        {
            b.Colour = trunk;
            b.Cyl(P3(x, y, 0f), P3(x, y, h * 0.6f), h * 0.12f, h * 0.08f, 7, Cap.None, Cap.None);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + Rand(seed, i), r = i == 0 ? 0f : h * 0.28f;
                b.Colour = i % 2 == 0 ? leaf : Tint.Dark(leaf, 0.14f);
                b.Ball(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, h * (i == 0 ? 0.92f : 0.72f), h * (i == 0 ? 0.42f : 0.32f), 9, 5);
            }
            if (fruit != 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.26f + 0.5f, r = h * 0.36f;
                    b.Colour = fruit;
                    b.Ball(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, h * (0.86f + 0.1f * (i % 2)), h * 0.08f, 5, 3);
                }
            }
        }

        private static void KitPalm(MeshBuilder b, float x, float y, float h, uint trunk, uint leaf, uint nut)
        {
            b.Colour = trunk;
            b.Tube(new[] { P3(x, y, 0f), P3(x + h * 0.1f, y, h * 0.5f), P3(x + h * 0.04f, y + h * 0.04f, h) }, h * 0.09f, h * 0.06f, 7, Cap.None, Cap.Round, 2);
            using (b.At(x + h * 0.04f, y + h * 0.04f, h))
            {
                b.Radial(7, i => Leaf(b, P3(0f, 0.04f, 0f), P3(0f, h * 0.7f, -h * 0.22f), h * 0.26f, (i & 1) == 0 ? leaf : Tint.Dark(leaf, 0.16f), 0.3f));
                if (nut != 0)
                {
                    b.Colour = nut;
                    b.Radial(3, i => b.Ball(0f, h * 0.09f, -h * 0.07f, h * 0.075f, 6, 4), 40f);
                }
            }
        }

        private static void KitPine(MeshBuilder b, float x, float y, float h, uint trunk, uint leaf, uint snow)
        {
            b.Colour = trunk;
            b.Cyl(P3(x, y, 0f), P3(x, y, h * 0.3f), h * 0.07f, h * 0.06f, 6, Cap.None, Cap.None);
            for (int i = 0; i < 3; i++)
            {
                float z0 = h * (0.2f + 0.24f * i), r = h * (0.36f - 0.08f * i);
                b.Colour = leaf;
                b.Cone(P3(x, y, z0), P3(x, y, z0 + h * 0.36f), r, 8, Cap.Flat);
                if (snow != 0)
                {
                    b.Colour = snow;
                    b.Cone(P3(x, y, z0 + h * 0.2f), P3(x, y, z0 + h * 0.37f), r * 0.5f, 8, Cap.None);
                }
            }
        }

        private static void KitSpire(MeshBuilder b, float x, float y, float r, float h, uint colour, uint glow, uint seed, int shards = 3)
        {
            b.Colour = colour;
            b.Spike(P3(x, y, 0f), P3(x + r * 0.2f, y, h), r, 6, 0.3f, 0.9f);
            for (int i = 0; i < shards; i++)
            {
                float a = i * 2.2f + Rand(seed, i) * 2f, d = r * 0.9f;
                b.Colour = glow != 0 ? Tint.Glow(glow, 170) : Tint.Light(colour, 0.2f);
                b.Spike(P3(x + MathF.Cos(a) * d, y + MathF.Sin(a) * d, 0f), P3(x + MathF.Cos(a) * d * 1.7f, y + MathF.Sin(a) * d * 1.7f, h * (0.34f + 0.2f * Rand(seed, i + 9))), r * 0.5f, 5, 0.3f, 0.9f);
            }
        }

        private static void KitPillar(MeshBuilder b, float x, float y, float r, float h, uint stone, uint trim, bool broken, uint glow = 0)
        {
            b.Colour = Tint.Dark(stone, 0.12f);
            b.RBox(x, y, r * 0.2f, r * 1.4f, r * 1.4f, r * 0.2f, r * 0.08f, 1, 1);
            b.Colour = stone;
            b.Cyl(P3(x, y, r * 0.4f), P3(x + (broken ? r * 0.1f : 0f), y, h), r, r * 0.9f, 10, Cap.None, Cap.Flat);
            b.Colour = trim;
            b.Torus(x, y, r * 0.5f, r * 1.04f, r * 0.14f, 10, 4);
            if (!broken)
            {
                b.Torus(x, y, h - r * 0.1f, r * 0.98f, r * 0.14f, 10, 4);
                b.Colour = Tint.Dark(stone, 0.06f);
                b.RBox(x, y, h + r * 0.16f, r * 1.3f, r * 1.3f, r * 0.16f, r * 0.08f, 1, 1);
            }
            if (glow != 0)
            {
                b.Colour = Tint.Glow(glow, 230);
                b.Ball(x, y, h + (broken ? r * 0.5f : r * 0.9f), r * 0.5f, 8, 5);
            }
        }

        private static void KitMound(MeshBuilder b, float x, float y, float r, float h, uint colour, uint top, uint dots, uint seed)
        {
            int v0 = b.VertexCount;
            b.Colour = colour;
            b.Dome(x, y, 0f, r, r * 0.9f, h, 14, 5, 'Z', Cap.Flat);
            if (top != 0) b.PaintLocal(v0, (p, c) => p.Z > h * (0.5f + 0.16f * Hashing.Noise(p.X * 3f, p.Y * 3f, 0f, seed)) ? top : c);
            if (dots != 0)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f + Rand(seed, i), d = r * (0.3f + 0.4f * Rand(seed, i + 7));
                    float px = MathF.Cos(a) * d, py = MathF.Sin(a) * d * 0.9f;
                    b.Colour = dots;
                    b.Ball(x + px, y + py, h * MathF.Sqrt(MathF.Max(0.05f, 1f - (px * px) / (r * r) - (py * py) / (r * r * 0.81f))), r * 0.09f, 5, 3);
                }
            }
        }

        private static void KitPool(MeshBuilder b, float r, uint rim, uint liquid, int emission, uint seed, bool steam)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = MathX.Tau * i / 9f, d = r * 0.92f;
                KitRock(b, MathF.Cos(a) * d, MathF.Sin(a) * d, r * (0.2f + 0.08f * Rand(seed, i)), r * (0.16f + 0.1f * Rand(seed, i + 20)), rim, seed + (uint)i, 0, 0.16f);
            }
            b.Colour = Tint.Glow(liquid, emission);
            b.Ellipsoid(0f, 0f, r * 0.06f, r * 0.9f, r * 0.9f, r * 0.06f, 16, 2);
            b.Colour = Tint.Glow(Tint.Light(liquid, 0.5f), Math.Min(255, emission + 60));
            b.Torus(r * 0.2f, -r * 0.1f, r * 0.11f, r * 0.3f, r * 0.02f, 10, 3, 'Z', r * 0.01f);
            b.Torus(-r * 0.3f, r * 0.2f, r * 0.11f, r * 0.16f, r * 0.02f, 8, 3, 'Z', r * 0.01f);
            if (steam)
            {
                for (int i = 0; i < 3; i++)
                {
                    b.Colour = Tint.Glow(Tint.White, 100);
                    b.Ball(-r * 0.2f + r * 0.2f * i, r * 0.1f * (i - 1), r * (0.3f + 0.16f * i), r * (0.16f - 0.03f * i), 6, 4);
                }
            }
        }

        private static void KitHut(MeshBuilder b, float r, uint wall, uint roof, uint door)
        {
            b.Colour = wall;
            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, r * 0.7f), r * 0.8f, r * 0.76f, 12, Cap.None, Cap.None);
            // Three overlapping layers of thatch, so the roof reads as a roof from directly above.
            for (int i = 0; i < 3; i++)
            {
                float z0 = r * (0.6f + 0.27f * i), r0 = r * (1.06f - 0.3f * i), r1 = r * (0.66f - 0.3f * i);
                b.Colour = (i & 1) == 0 ? roof : Tint.Light(roof, 0.25f);
                b.Cyl(P3(0f, 0f, z0), P3(0f, 0f, z0 + r * 0.36f), r0, MathF.Max(r1, 0.02f), 12, Cap.Flat, Cap.Flat);
            }
            b.Colour = Tint.Red;
            b.Ball(0f, 0f, r * 1.52f, r * 0.1f, 6, 3);
            b.Colour = door;
            b.RBox(0f, r * 0.8f, r * 0.26f, r * 0.24f, r * 0.34f, r * 0.26f, r * 0.08f, 1, 1);
            b.Colour = Tint.Dark(door, 0.4f);
            b.RBox(0f, r * 1.13f, r * 0.2f, r * 0.14f, r * 0.03f, r * 0.2f, r * 0.05f, 1, 1);
            b.Colour = Tint.Glow(0xFFE9A8, 160);
            b.Sym(() => b.Ball(r * 0.52f, r * 0.58f, r * 0.42f, r * 0.09f, 5, 3));
        }

        private static void KitTower(MeshBuilder b, float r, float h, uint wall, uint trim, uint window, bool battlements, bool spire)
        {
            b.Colour = wall;
            b.LatheZ(0f, 0f, 12, Cap.None, Cap.Flat, 0f, r * 1.08f, h * 0.1f, r, h * 0.86f, r * 0.94f, h * 0.9f, r * 1.14f, h, r * 1.14f);
            b.Colour = trim;
            b.Torus(0f, 0f, h * 0.88f, r * 1.1f, r * 0.08f, 12, 4);
            if (battlements) b.Radial(8, i => b.RBox(0f, r * 1.04f, h + r * 0.12f, r * 0.2f, r * 0.12f, r * 0.14f, r * 0.03f, 1, 1));
            if (spire)
            {
                b.Colour = trim;
                b.Cone(P3(0f, 0f, h), P3(0f, 0f, h + r * 1.6f), r * 1.0f, 10, Cap.None);
            }
            b.Colour = Tint.Glow(window, 220);
            b.Radial(4, i =>
            {
                b.RBox(0f, r * 0.98f, h * 0.6f, r * 0.14f, r * 0.04f, r * 0.2f, r * 0.04f, 1, 1);
                b.RBox(0f, r * 1.0f, h * 0.28f, r * 0.12f, r * 0.04f, r * 0.16f, r * 0.04f, 1, 1);
            }, 45f);
        }

        private static void KitArch(MeshBuilder b, float r, float h, uint stone, uint trim, uint glow)
        {
            b.Sym(() =>
            {
                b.Colour = stone;
                b.RBox(r * 0.8f, 0f, h * 0.36f, r * 0.2f, r * 0.24f, h * 0.36f, r * 0.05f, 1, 1);
                b.Colour = trim;
                b.RBox(r * 0.8f, 0f, h * 0.74f, r * 0.26f, r * 0.3f, r * 0.06f, r * 0.03f, 1, 1);
            });
            b.Colour = stone;
            ArcTube(b, P3(0f, 0f, h * 0.76f), V3.UnitX, V3.UnitZ, r * 0.8f, 0f, 180f, r * 0.2f, r * 0.2f, 10, 6);
            if (glow != 0)
            {
                b.Colour = Tint.Glow(glow, 200);
                b.Ellipsoid(0f, 0f, h * 0.6f, r * 0.58f, r * 0.04f, h * 0.6f, 10, 5);
            }
        }

        private static void KitIslet(MeshBuilder b, float r, uint turf, uint rock, uint seed)
        {
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = rock;
            b.LatheZ(0f, 0f, 10, Cap.Point, Cap.None, -r * 0.9f, r * 0.1f, -r * 0.5f, r * 0.46f, -r * 0.1f, r * 0.86f, 0f, r * 0.96f);
            b.Displace(v0, i0, P3(0f, 0f, -r * 0.3f), 0.12f, 2.2f / r, seed, true);
            b.Colour = turf;
            b.Ellipsoid(0f, 0f, 0f, r, r * 0.96f, r * 0.14f, 14, 3, 'Z', 0f, 90f, Cap.Flat, Cap.Flat);
        }

        private static void KitCloud(MeshBuilder b, float r, uint colour, uint seed)
        {
            float[] px = { 0f, 0.5f, -0.52f, 0.24f, -0.28f, 0.74f, -0.76f };
            float[] py = { 0f, 0.06f, 0.02f, -0.3f, -0.26f, -0.16f, -0.14f };
            float[] pr = { 0.5f, 0.4f, 0.4f, 0.38f, 0.38f, 0.26f, 0.26f };
            for (int i = 0; i < px.Length; i++)
            {
                b.Colour = i < 3 ? colour : Tint.Dark(colour, 0.08f);
                b.Ellipsoid(px[i] * r, py[i] * r, pr[i] * r * 0.5f, pr[i] * r, pr[i] * r, pr[i] * r * 0.7f, 9, 5);
            }
        }

        private static void KitCoral(MeshBuilder b, float r, uint colour, uint tip, uint seed)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + Rand(seed, i), d = i == 0 ? 0f : r * 0.4f, h = r * (0.7f + 0.6f * Rand(seed, i + 10));
                V3 root = P3(MathF.Cos(a) * d, MathF.Sin(a) * d, 0f), top = root + P3(MathF.Cos(a) * d * 0.9f, MathF.Sin(a) * d * 0.9f, h);
                b.Colour = colour;
                b.Gradient(tip);
                b.Tube(new[] { root, V3.Lerp(root, top, 0.5f) + P3(0.06f * r, 0.04f * r, 0f), top }, r * 0.14f, r * 0.08f, 6, Cap.None, Cap.Round, 2);
                b.Colour = tip;
                b.Ball(top.X, top.Y, top.Z, r * 0.11f, 5, 3);
            }
            b.Colour = Tint.Dark(colour, 0.3f);
            b.Dome(0f, 0f, 0f, r * 0.7f, r * 0.7f, r * 0.16f, 10, 2, 'Z', Cap.None);
        }

        private static void KitCandyCane(MeshBuilder b, float h, uint a, uint c)
        {
            int v0 = b.VertexCount;
            List<V3> pts = new List<V3> { P3(0f, 0f, 0f), P3(0f, 0f, h * 0.7f) };
            int steps = b.Seg(8, 5);
            for (int i = 1; i <= steps; i++)
            {
                float t = MathX.Pi * i / steps;
                pts.Add(P3(h * 0.22f * (1f - MathF.Cos(t)), 0f, h * 0.7f + h * 0.22f * MathF.Sin(t)));
            }
            b.Colour = a;
            b.Tube(pts, h * 0.09f, h * 0.09f, 8, Cap.Flat, Cap.Round);
            b.Paint(v0, (p, col) => ((int)MathF.Floor((p.Z + p.X * 0.6f + 10f) / (h * 0.12f)) & 1) == 0 ? col : c);
        }

        private static void KitBook(MeshBuilder b, float x, float y, float z, float w, float d, float t, uint cover, float turn)
        {
            using (b.At(x, y, z, turn))
            {
                b.Colour = cover;
                b.RBox(0f, 0f, t, w, d, t, t * 0.2f, 1, 1);
                b.Colour = 0xFFF8E7;
                b.Box(w * 0.04f, 0f, t, w * 0.98f, d * 0.94f, t * 0.72f);
                b.Colour = Tint.Gold;
                b.Box(0f, 0f, t * 2.02f, w * 0.5f, d * 0.08f, t * 0.03f);
            }
        }

        private static void KitDish(MeshBuilder b, float r, uint metal, uint glow)
        {
            b.Colour = Tint.Dark(metal, 0.3f);
            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, r * 0.9f), r * 0.14f, r * 0.1f, 6, Cap.None, Cap.None);
            using (b.At(0f, 0f, r * 0.9f))
            {
                b.RotX(-40f);
                b.Colour = metal;
                // Outside of the bowl, over the rim and back down the inside, so that it is a closed shell.
                b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.Flat, 0f, r * 0.1f, r * 0.16f, r * 0.66f, r * 0.3f, r * 0.9f, r * 0.31f, r * 0.84f, r * 0.2f, r * 0.6f, r * 0.08f, r * 0.08f);
                b.Colour = Tint.Light(metal, 0.3f);
                b.Torus(0f, 0f, r * 0.2f, r * 0.6f, r * 0.02f, 12, 3);
                b.Colour = Tint.Dark(metal, 0.3f);
                b.Cyl(P3(0f, 0f, 0.02f), P3(0f, 0f, r * 0.6f), r * 0.03f, r * 0.02f, 4, Cap.None, Cap.None);
                b.Colour = Tint.Glow(glow, 240);
                b.Ball(0f, 0f, r * 0.62f, r * 0.08f, 5, 3);
            }
        }

        private static void KitWreck(MeshBuilder b, float r, uint metal, uint accent, uint glow, uint seed)
        {
            b.Colour = metal;
            using (b.Sub())
            {
                b.RotX(14f);
                b.RotY(-10f);
                b.RBox(0f, 0f, r * 0.24f, r * 0.8f, r * 0.5f, r * 0.2f, r * 0.08f, 2, 1);
                b.Colour = accent;
                b.RBox(r * 0.3f, 0f, r * 0.46f, r * 0.3f, r * 0.36f, r * 0.05f, r * 0.03f, 1, 1);
                b.Colour = Tint.Dark(metal, 0.4f);
                b.Cyl(P3(-r * 0.8f, 0f, r * 0.24f), P3(-r * 1.2f, r * 0.1f, r * 0.4f), r * 0.14f, r * 0.1f, 6, Cap.None, Cap.Flat);
                b.Colour = Tint.Glow(glow, 200);
                b.Box(r * 0.3f, r * 0.51f, r * 0.26f, r * 0.2f, r * 0.012f, r * 0.04f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = 1f + i * 2.1f;
                b.Colour = Tint.Dark(metal, 0.2f);
                using (b.At(MathF.Cos(a) * r * 0.9f, MathF.Sin(a) * r * 0.8f, r * 0.1f, 40f * i))
                {
                    b.RotX(30f * i);
                    b.Box(0f, 0f, 0f, r * 0.2f, r * 0.12f, r * 0.02f);
                }
            }
        }

        private static void KitPlanetoid(MeshBuilder b, float r, uint colour, uint ring, uint seed, bool broken)
        {
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = colour;
            if (broken) b.Ellipsoid(0f, 0f, r * 0.7f, r * 0.7f, r * 0.7f, r * 0.7f, 12, 7, 'X', -90f, 30f, Cap.Flat, Cap.Flat);
            else b.Ball(0f, 0f, r * 0.7f, r * 0.7f, 12, 7);
            b.Displace(v0, i0, P3(0f, 0f, r * 0.7f), 0.08f, 2f / r, seed, true);
            if (broken)
            {
                b.Colour = Tint.Glow(ring, 220);
                b.Ellipsoid(r * 0.3f, 0f, r * 0.7f, r * 0.1f, r * 0.56f, r * 0.56f, 10, 4);
                for (int i = 0; i < 3; i++) KitRockFloating(b, r * (0.8f + 0.2f * i), r * (0.3f - 0.3f * i), r * (0.6f + 0.2f * i), r * (0.16f - 0.03f * i), colour, seed + (uint)i);
            }
            using (b.At(0f, 0f, r * 0.7f))
            {
                b.RotX(20f);
                b.RotY(12f);
                b.Colour = Tint.Glow(ring, 130);
                b.Torus(0f, 0f, 0f, r * 0.98f, r * 0.08f, 22, 3, 'Z', r * 0.015f);
            }
        }

        private static void KitRockFloating(MeshBuilder b, float x, float y, float z, float r, uint colour, uint seed)
        {
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = colour;
            b.Ellipsoid(x, y, z, r, r * 0.8f, r * 0.7f, 6, 4);
            b.Displace(v0, i0, P3(x, y, z), 0.24f, 2f / MathF.Max(0.05f, r), seed, true);
        }

        private static void KitBrazier(MeshBuilder b, float r, uint metal, uint hot, uint tip)
        {
            b.Colour = metal;
            b.LatheZ(0f, 0f, 10, Cap.Flat, Cap.None, 0f, r * 0.5f, r * 0.1f, r * 0.2f, r * 0.9f, r * 0.16f, r * 1.1f, r * 0.6f, r * 1.3f, r * 0.7f);
            b.Colour = Tint.Glow(hot, 200);
            b.Ellipsoid(0f, 0f, r * 1.28f, r * 0.6f, r * 0.6f, r * 0.14f, 8, 2);
            Flame(b, P3(0f, 0f, r * 1.3f), P3(r * 0.06f, 0f, r * 2.2f), r * 0.7f, hot, tip, V3.UnitY);
            Flame(b, P3(r * 0.2f, 0f, r * 1.3f), P3(r * 0.4f, 0.1f, r * 1.84f), r * 0.44f, hot, tip, V3.UnitY);
            Flame(b, P3(-r * 0.2f, 0f, r * 1.3f), P3(-r * 0.36f, -0.1f, r * 1.76f), r * 0.4f, hot, tip, V3.UnitY);
        }

        private static void KitSkyscraper(MeshBuilder b, float r, float h, uint wall, uint neon, uint seed)
        {
            b.Colour = wall;
            b.RBox(0f, 0f, h * 0.5f, r, r, h * 0.5f, r * 0.08f, 1, 1);
            b.RBox(0f, 0f, h + r * 0.2f, r * 0.7f, r * 0.7f, r * 0.2f, r * 0.06f, 1, 1);
            for (int side = 0; side < 4; side++)
            {
                using (b.At(0f, 0f, 0f, 90f * side))
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (Rand(seed, side * 7 + i) < 0.25f) continue;
                        b.Colour = Tint.Glow(i % 2 == 0 ? neon : Tint.Light(neon, 0.5f), 220);
                        b.Box(0f, r * 1.005f, h * (0.2f + 0.2f * i), r * 0.7f, r * 0.012f, h * 0.035f);
                    }
                }
            }
            b.Colour = Tint.Glow(neon, 255);
            b.Torus(0f, 0f, h + r * 0.42f, r * 0.5f, r * 0.05f, 4, 3);
            b.Colour = Tint.Steel;
            b.Cyl(P3(r * 0.3f, r * 0.3f, h + r * 0.4f), P3(r * 0.3f, r * 0.3f, h + r * 1.4f), r * 0.04f, r * 0.02f, 4, Cap.None, Cap.None);
        }

        private static void KitWindmill(MeshBuilder b, float r, uint wall, uint roof, uint sail)
        {
            b.Colour = wall;
            b.LatheZ(0f, 0f, 10, Cap.None, Cap.None, 0f, r * 0.6f, r * 1.4f, r * 0.4f);
            b.Colour = roof;
            b.Cone(P3(0f, 0f, r * 1.4f), P3(0f, 0f, r * 1.9f), r * 0.5f, 10, Cap.None);
            using (b.At(0f, r * 0.5f, r * 1.3f))
            {
                b.RotX(-90f);
                b.Colour = Tint.WoodDark;
                b.Ball(0f, 0f, 0f, r * 0.1f, 6, 4);
                b.Colour = sail;
                b.Radial(4, i => b.Extrude(new[] { r * 0.03f, r * 0.08f, r * 0.24f, r * 0.14f, r * 0.24f, r * 0.9f, r * 0.03f, r * 0.9f }, -r * 0.015f, r * 0.015f), 22f);
            }
        }

        // ---- the worlds ------------------------------------------------------------------------------

        /// <summary>Builds the prop at unit scale and returns the footprint radius it should be fitted to.</summary>
        private static float PropRecipe(MeshBuilder b, PropTheme theme, int v, uint seed)
        {
            switch (theme)
            {
                case PropTheme.Island:
                    switch (v)
                    {
                        case 0: KitPalm(b, 0f, 0f, 2f, Tint.Wood, Tint.Leaf, 0x6E4A32); KitRock(b, 0.5f, -0.3f, 0.3f, 0.2f, 0xD9C7A0, seed); return 1.6f;
                        case 1: KitRoundTree(b, 0f, 0f, 1.8f, Tint.WoodDark, 0x4FAE4A, Tint.Orange, seed); return 1.4f;
                        case 2: KitHut(b, 1f, 0xE9D5A8, 0xC9862E, Tint.WoodDark); return 1.3f;
                        case 3: KitRock(b, 0f, 0f, 0.9f, 0.6f, 0xB9AE98, seed, 0x7BC65A); KitRock(b, 0.7f, -0.5f, 0.4f, 0.3f, 0xB9AE98, seed + 1u); return 1.5f;
                        case 4: KitPool(b, 1f, 0xB9AE98, 0x7FE0F0, 60, seed, true); return 1.6f;
                        case 5: KitMound(b, 0f, 0f, 1f, 0.5f, 0x5DB85A, 0x7BC65A, Tint.Orange, seed); return 1.5f;
                        case 6: KitPalm(b, -0.5f, 0f, 1.7f, Tint.Wood, Tint.Leaf, 0); KitPalm(b, 0.6f, 0.3f, 2.1f, Tint.Wood, 0x6CC65A, 0x6E4A32); return 2f;
                        default:
                            // A crate of oranges by a signpost.
                            b.Colour = Tint.Wood;
                            b.RBox(0f, 0f, 0.3f, 0.5f, 0.5f, 0.3f, 0.04f, 1, 1);
                            for (int i = 0; i < 5; i++) { b.Colour = Tint.Orange; b.Ball(0.24f * MathF.Cos(i * 1.26f), 0.24f * MathF.Sin(i * 1.26f), 0.7f, 0.2f, 7, 4); }
                            b.Colour = Tint.WoodDark;
                            b.Cyl(P3(0.9f, 0f, 0f), P3(0.9f, 0f, 1.2f), 0.06f, 0.05f, 5, Cap.None, Cap.Flat);
                            b.Colour = 0xE9D5A8;
                            b.RBox(0.9f, 0.04f, 1.0f, 0.34f, 0.04f, 0.16f, 0.03f, 1, 1);
                            return 1.2f;
                    }

                case PropTheme.Jungle:
                    switch (v)
                    {
                        case 0: KitRoundTree(b, 0f, 0f, 2.4f, 0x5A3D2B, 0x2E8B3A, 0, seed); return 1.8f;
                        case 1: KitPillar(b, 0f, 0f, 0.4f, 1.6f, 0x9AA38A, 0x6F8F5A, true); Leaf(b, P3(0.3f, 0f, 0.3f), P3(1.0f, 0.2f, 0.5f), 0.4f, 0x4FAE4A); return 1.2f;
                        case 2:
                            b.Radial(7, i => Leaf(b, P3(0f, 0.1f, 0.1f), P3(0f, 1.3f, 0.5f), 0.6f, (i & 1) == 0 ? 0x3FA34Au : 0x2E8B3Au, 0.25f));
                            b.Colour = Tint.Glow(0xF06292, 110);
                            b.Ball(0f, 0f, 0.3f, 0.26f, 8, 5);
                            return 1.5f;
                        case 3: KitArch(b, 1f, 1.6f, 0x8E9A7C, 0x6F8F5A, 0); Leaf(b, P3(0f, 0f, 2.0f), P3(0.5f, 0.3f, 1.4f), 0.3f, 0x4FAE4A); return 1.4f;
                        case 4: KitRock(b, 0f, 0f, 1f, 0.7f, 0x7F8A76, seed, 0x4FAE4A); return 1.3f;
                        case 5:
                            for (int i = 0; i < 4; i++)
                            {
                                float a = i * 1.7f, d = i == 0 ? 0f : 0.7f;
                                b.Colour = i % 2 == 0 ? 0x3FA34Au : 0x57B85Au;
                                b.Coin(MathF.Cos(a) * d, MathF.Sin(a) * d, 0.04f, 0.5f - 0.06f * i, 0.04f, 12, 0.1f);
                            }
                            b.Colour = Tint.Glow(0xFFB7D5, 90);
                            using (b.At(0f, 0f, 0.1f)) b.Radial(6, i => b.Blade(P3(0f, 0.04f, 0f), P3(0f, 0.3f, 0.14f), V3.UnitZ, 0.2f, 0.04f, 3, 4));
                            return 1.3f;
                        case 6: KitPalm(b, 0f, 0f, 2.2f, 0x5A3D2B, 0x2E8B3A, 0); KitMound(b, 0.6f, 0.2f, 0.5f, 0.3f, 0x3FA34A, 0, 0xF06292, seed); return 1.8f;
                        default:
                            // A mossy temple head.
                            KitRock(b, 0f, 0f, 0.9f, 1.0f, 0x8E9A7C, seed, 0x4FAE4A, 0.08f);
                            Eyes(b, 0.3f, 0.66f, 0.7f, 0.12f, Tint.Glow(0xC6FF00, 200), 0x5E6A50, true, false, 6);
                            b.Colour = 0x5E6A50;
                            b.RBox(0f, 0.74f, 0.36f, 0.3f, 0.06f, 0.08f, 0.03f, 1, 1);
                            return 1.3f;
                    }

                case PropTheme.Candy:
                    switch (v)
                    {
                        case 0: KitCandyCane(b, 2.2f, Tint.White, 0xE5484D); return 1.1f;
                        case 1:
                            b.Colour = Tint.White;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 1.4f), 0.07f, 0.07f, 6, Cap.None, Cap.None);
                            {
                                int v0 = b.VertexCount;
                                using (b.At(0f, 0f, 1.9f))
                                {
                                    b.RotX(-90f);
                                    b.Colour = 0xFF6FB1;
                                    b.Coin(0f, 0f, 0f, 0.7f, 0.12f, 16, 0.2f);
                                }
                                b.Paint(v0, (p, c) => MathF.Sin(MathF.Atan2(p.Z - 1.9f, p.X) * 2f + MathF.Sqrt(p.X * p.X + (p.Z - 1.9f) * (p.Z - 1.9f)) * 10f) > 0f ? c : Tint.White);
                            }
                            return 1f;
                        case 2:
                            b.Colour = 0xD9A766;
                            b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, 0f, 0.7f, 0.7f, 1.0f);
                            using (b.At(0f, 0f, 0.96f)) KitMound(b, 0f, 0f, 1.06f, 0.8f, 0xFFB7D5, 0xFFF1F6, 0x6FD3FF, seed);
                            b.Colour = Tint.Red;
                            b.Ball(0f, 0f, 1.9f, 0.2f, 8, 5);
                            return 1.3f;
                        case 3: KitMound(b, 0f, 0f, 1f, 0.9f, 0x8BE04E, 0, Tint.White, seed); KitMound(b, 0.9f, -0.3f, 0.6f, 0.6f, 0xFF8FB3, 0, Tint.White, seed + 1u); return 1.6f;
                        case 4:
                            b.Colour = 0x6B3F2A;
                            b.RBox(0f, 0f, 0.14f, 1.0f, 0.7f, 0.14f, 0.05f, 1, 1);
                            b.Colour = 0x8A5236;
                            for (int i = 0; i < 6; i++) b.RBox(-0.64f + 0.64f * (i % 3), -0.32f + 0.64f * (i / 3), 0.3f, 0.26f, 0.26f, 0.06f, 0.04f, 1, 1);
                            return 1.3f;
                        case 5:
                            b.Colour = 0xE2B274;
                            b.Torus(0f, 0f, 0.3f, 0.7f, 0.32f, 18, 7, 'Z', 0.28f);
                            b.Colour = 0xFF8FB3;
                            b.Torus(0f, 0f, 0.38f, 0.7f, 0.28f, 18, 5, 'Z', 0.24f);
                            return 1.1f;
                        case 6:
                            b.Colour = 0xD9A766;
                            b.Cone(P3(0f, 0f, 1.2f), P3(0f, 0f, 0f), 0.6f, 10, Cap.None);
                            b.Colour = 0xFFF1C9;
                            b.Ball(0f, 0f, 1.4f, 0.62f, 10, 6);
                            b.Colour = 0xFF8FB3;
                            b.Ball(0.2f, 0.1f, 2.0f, 0.46f, 9, 5);
                            b.Colour = Tint.Red;
                            b.Ball(0.26f, 0.12f, 2.5f, 0.14f, 6, 4);
                            return 1f;
                        default:
                            for (int i = 0; i < 4; i++)
                            {
                                b.Colour = i % 2 == 0 ? 0xE2B274u : 0xFFF1C9u;
                                b.RBox(0f, 0f, 0.14f + 0.28f * i, 0.8f - 0.1f * i, 0.5f - 0.04f * i, 0.14f, 0.03f, 1, 1);
                            }
                            KitCandyCane(b, 1.0f, Tint.White, 0xE5484D);
                            return 1.1f;
                    }

                case PropTheme.Ocean:
                    switch (v)
                    {
                        case 0: KitCoral(b, 1f, 0xFF7D92, 0xFFD0DA, seed); return 1.3f;
                        case 1:
                            // A scallop shell with a pearl.
                            b.Radial(7, i =>
                            {
                                b.Colour = (i & 1) == 0 ? 0xFFD6E6u : 0xFFB7D5u;
                                b.Blade(P3(0f, 0f, 0.06f), P3(0f, 1.2f, 0.5f), V3.UnitZ, 0.5f, 0.12f, 4, 5, 0.9f, 0.1f);
                            }, -60f, 140f);
                            b.Colour = Tint.Glow(Tint.White, 150);
                            b.Ball(0f, 0.4f, 0.26f, 0.22f, 8, 5);
                            return 1.3f;
                        case 2: KitIslet(b, 1f, 0x6CC6A0, 0x7F8AA6, seed); KitPalm(b, 0.1f, 0f, 1.3f, Tint.Wood, 0x4FAE8A, 0); return 1.6f;
                        case 3:
                            for (int i = 0; i < 5; i++)
                            {
                                float a = i * 1.26f, d = 0.3f + 0.2f * (i % 2);
                                b.Colour = (i & 1) == 0 ? 0x2E9E7Au : 0x3FB88Au;
                                b.Tube(new[] { P3(MathF.Cos(a) * d, MathF.Sin(a) * d, 0f), P3(MathF.Cos(a) * d + 0.16f, MathF.Sin(a) * d, 0.7f), P3(MathF.Cos(a) * d - 0.1f, MathF.Sin(a) * d + 0.1f, 1.4f), P3(MathF.Cos(a) * d + 0.1f, MathF.Sin(a) * d, 2.0f + 0.2f * i) },
                                    0.12f, 0.03f, 5, Cap.None, Cap.Point, 2, 0.4f);
                            }
                            return 1f;
                        case 4: KitPillar(b, 0f, 0f, 0.4f, 1.7f, 0xBFD3DA, 0x7FB0BC, true); KitCoral(b, 0.4f, 0xFF9E6A, 0xFFD9B0, seed); return 1.2f;
                        case 5:
                            for (int i = 0; i < 6; i++)
                            {
                                b.Colour = Tint.Glow(0xC8F4FF, 90);
                                b.Ball(0.5f * MathF.Cos(i * 1.4f), 0.5f * MathF.Sin(i * 1.4f), 0.4f + 0.3f * i, 0.36f - 0.04f * i, 8, 5);
                            }
                            return 1f;
                        case 6:
                            KitRock(b, 0f, 0f, 0.9f, 0.5f, 0x7F8AA6, seed);
                            b.Colour = 0xFF9E6A;
                            using (b.At(0.1f, 0.2f, 0.56f)) b.Extrude(Shape2D.Star(5, 0.5f, 0.22f), 0f, 0.1f, 0.3f, 0.06f);
                            return 1.3f;
                        default: KitArch(b, 1f, 1.6f, 0xBFD3DA, 0x7FB0BC, 0x7FE0F0); return 1.4f;
                    }

                case PropTheme.Frost:
                    switch (v)
                    {
                        case 0: KitSpire(b, 0f, 0f, 0.5f, 2.2f, 0xBFEFFF, 0x8FE3FF, seed); return 1.1f;
                        case 1: KitPine(b, 0f, 0f, 2.2f, Tint.WoodDark, 0x3E8E7E, 0xF2F8FF); return 1.1f;
                        case 2:
                            b.Colour = 0xF2F8FF;
                            b.Dome(0f, 0f, 0f, 1f, 1f, 0.8f, 14, 5, 'Z', Cap.Flat);
                            b.Colour = 0xD6E8F5;
                            b.Dome(0f, 0.86f, 0f, 0.36f, 0.4f, 0.4f, 8, 3, 'Z', Cap.Flat);
                            b.Colour = 0x34406B;
                            b.Ellipsoid(0f, 1.2f, 0.16f, 0.2f, 0.06f, 0.22f, 6, 3);
                            return 1.4f;
                        case 3: KitMound(b, 0f, 0f, 1f, 0.5f, 0xF2F8FF, 0, 0, seed); KitMound(b, 0.8f, 0.3f, 0.6f, 0.36f, 0xE2F0FA, 0, 0, seed + 1u); return 1.5f;
                        case 4: KitTower(b, 0.6f, 1.8f, 0xCFE6F7, 0x8FC7EA, 0xFFE9A8, true, true); return 1.1f;
                        case 5: KitRock(b, 0f, 0f, 1f, 0.6f, 0x8FA6BA, seed, 0xF2F8FF); return 1.3f;
                        case 6:
                            for (int i = 0; i < 5; i++)
                            {
                                float a = i * 1.26f, d = i == 0 ? 0f : 0.5f;
                                b.Colour = Tint.Glow(i % 2 == 0 ? 0x8FE3FFu : 0xE0B0FFu, 150);
                                b.Spike(P3(MathF.Cos(a) * d, MathF.Sin(a) * d, 0f), P3(MathF.Cos(a) * d * 1.8f, MathF.Sin(a) * d * 1.8f, i == 0 ? 1.6f : 0.9f), 0.26f, 5, 0.3f, 0.8f);
                            }
                            return 1.2f;
                        default:
                            // A friendly snowman.
                            b.Colour = 0xF2F8FF;
                            b.Ball(0f, 0f, 0.5f, 0.6f, 10, 6);
                            b.Ball(0f, 0f, 1.3f, 0.42f, 10, 6);
                            b.Colour = Tint.Orange;
                            b.Cone(P3(0f, 0.4f, 1.3f), P3(0f, 0.74f, 1.26f), 0.07f, 5, Cap.None);
                            b.Colour = Tint.Ink;
                            b.Sym(() => b.Ball(0.15f, 0.36f, 1.44f, 0.05f, 4, 3));
                            b.Colour = Tint.Red;
                            b.Torus(0f, 0f, 0.98f, 0.36f, 0.09f, 10, 4);
                            b.Colour = Tint.WoodDark;
                            b.Sym(() => b.Cyl(P3(0.5f, 0f, 0.7f), P3(1.0f, 0.1f, 1.1f), 0.03f, 0.02f, 4, Cap.None, Cap.None));
                            return 1.1f;
                    }

                case PropTheme.Volcano:
                    switch (v)
                    {
                        case 0:
                            // A little volcano.
                            b.Colour = 0x4A3A36;
                            b.LatheZ(0f, 0f, 14, Cap.None, Cap.None, 0f, 1.0f, 0.5f, 0.62f, 0.9f, 0.36f, 0.86f, 0.26f, 0.6f, 0.2f);
                            b.Colour = Tint.Glow(0xFF6A2B, 240);
                            b.Ellipsoid(0f, 0f, 0.74f, 0.26f, 0.26f, 0.06f, 8, 2);
                            b.Radial(4, i => b.Tube(new[] { P3(0f, 0.3f, 0.86f), P3(0.06f, 0.5f, 0.6f), P3(-0.04f, 0.74f, 0.3f) }, 0.05f, 0.03f, 4, Cap.Round, Cap.Point), 20f);
                            return 1.6f;
                        case 1: KitSpire(b, 0f, 0f, 0.5f, 2.0f, 0x2A2433, 0xFF6A2B, seed); return 1.1f;
                        case 2: KitPool(b, 1f, 0x3A2F2C, 0xFF6A2B, 230, seed, false); return 1.5f;
                        case 3:
                            b.Colour = 0x2B2220;
                            b.Tube(new[] { P3(0f, 0f, 0f), P3(0.1f, 0f, 0.8f), P3(-0.06f, 0f, 1.5f) }, 0.14f, 0.07f, 6, Cap.None, Cap.None, 2);
                            b.Tube(new[] { P3(0.06f, 0f, 0.8f), P3(0.5f, 0.1f, 1.3f), P3(0.6f, 0f, 1.8f) }, 0.07f, 0.02f, 5, Cap.None, Cap.Point, 2);
                            b.Tube(new[] { P3(0f, 0f, 1.1f), P3(-0.4f, -0.1f, 1.5f), P3(-0.5f, 0f, 2.0f) }, 0.06f, 0.02f, 5, Cap.None, Cap.Point, 2);
                            b.Colour = Tint.Glow(0xFF9A3D, 200);
                            b.Ball(0.6f, 0f, 1.84f, 0.06f, 4, 3);
                            return 1f;
                        case 4: KitPillar(b, 0f, 0f, 0.42f, 1.7f, 0x4A3A36, 0x8A3A22, false, 0xFF6A2B); return 1.1f;
                        case 5:
                            for (int i = 0; i < 6; i++)
                            {
                                float a = i * 1.05f, d = i == 0 ? 0f : 0.56f;
                                b.Colour = i % 2 == 0 ? 0x3A2F2Cu : 0x4A3A36u;
                                b.Cyl(P3(MathF.Cos(a) * d, MathF.Sin(a) * d, 0f), P3(MathF.Cos(a) * d, MathF.Sin(a) * d, 0.5f + 0.3f * Rand(seed, i) + (i == 0 ? 0.5f : 0f)), 0.34f, 0.34f, 6, Cap.None, Cap.Flat);
                            }
                            return 1.2f;
                        case 6:
                            KitRock(b, 0f, 0f, 1f, 0.7f, 0x3A2F2C, seed);
                            b.Colour = Tint.Glow(0xFF6A2B, 230);
                            b.Tube(new[] { P3(-0.5f, -0.2f, 0.56f), P3(-0.1f, 0.1f, 0.84f), P3(0.3f, -0.1f, 0.74f), P3(0.6f, 0.2f, 0.44f) }, 0.05f, 0.03f, 4, Cap.Point, Cap.Point);
                            return 1.3f;
                        default: KitBrazier(b, 0.7f, 0x3A2F2C, 0xFF5A1A, 0xFFE27A); return 1f;
                    }

                case PropTheme.Sky:
                    switch (v)
                    {
                        case 0: KitIslet(b, 1f, 0x8ED17A, 0xB9AE98, seed); KitPillar(b, 0f, 0f, 0.2f, 1.0f, 0xF1E4B8, 0xC99A2E, false, 0xFFFBE6); return 1.6f;
                        case 1: KitPillar(b, 0f, 0f, 0.4f, 2.0f, 0xF1E4B8, 0xC99A2E, false); return 1.1f;
                        case 2: KitWindmill(b, 1f, 0xF1E4B8, 0xC9562E, Tint.White); return 1.3f;
                        case 3: KitCloud(b, 1.3f, Tint.White, seed); return 1.6f;
                        case 4: KitArch(b, 1f, 1.7f, 0xF1E4B8, 0xC99A2E, 0xFFFBE6); return 1.4f;
                        case 5:
                            // A little shrine with a bell.
                            b.Colour = 0xF1E4B8;
                            b.RBox(0f, 0f, 0.12f, 0.9f, 0.9f, 0.12f, 0.04f, 1, 1);
                            b.Radial(4, i => { b.Colour = 0xC9562E; b.Cyl(P3(0.62f, 0.62f, 0.24f), P3(0.62f, 0.62f, 1.2f), 0.08f, 0.08f, 6, Cap.None, Cap.None); });
                            b.Colour = 0xC99A2E;
                            b.LatheZ(0f, 0f, 4, Cap.None, Cap.Point, 1.2f, 1.2f, 1.5f, 0.6f, 1.8f, 0.02f);
                            b.Colour = Tint.Glow(Tint.Gold, 140);
                            b.LatheZ(0f, 0f, 8, Cap.Flat, Cap.Round, 0.56f, 0.26f, 0.7f, 0.2f, 0.9f, 0.12f);
                            return 1.4f;
                        case 6:
                            b.Colour = Tint.WoodDark;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 2.4f), 0.06f, 0.05f, 5, Cap.None, Cap.Round);
                            // The pennant flies level from the top of the pole, so that it reads from above.
                            b.Colour = 0xC9562E;
                            using (b.At(0f, 0f, 2.2f))
                            {
                                b.RotY(8f);
                                b.Extrude(new[] { 0.05f, -0.38f, 1.1f, -0.3f, 0.8f, 0f, 1.1f, 0.3f, 0.05f, 0.38f }, -0.025f, 0.025f);
                                b.Colour = Tint.Gold;
                                b.Box(0.2f, 0f, 0.03f, 0.03f, 0.36f, 0.008f);
                            }
                            KitRock(b, 0f, 0f, 0.4f, 0.24f, 0xB9AE98, seed);
                            return 1f;
                        default: KitTower(b, 0.56f, 1.9f, 0xF1E4B8, 0xC99A2E, 0xFFFBE6, false, true); return 1.1f;
                    }

                case PropTheme.Cyber:
                    switch (v)
                    {
                        case 0: KitSkyscraper(b, 0.6f, 2.2f, 0x1E2440, 0x62E6FF, seed); return 1.1f;
                        case 1: KitSkyscraper(b, 0.8f, 1.4f, 0x2A2F52, 0xFF2E88, seed); return 1.3f;
                        case 2: KitDish(b, 1f, 0x8E9AB8, 0xB6FF3A); return 1.2f;
                        case 3:
                            // A holo-billboard.
                            b.Colour = 0x2A2F52;
                            b.Sym(() => b.Cyl(P3(0.7f, 0f, 0f), P3(0.7f, 0f, 1.0f), 0.07f, 0.07f, 5, Cap.None, Cap.None));
                            b.RBox(0f, 0f, 1.5f, 1.0f, 0.06f, 0.5f, 0.04f, 1, 1);
                            b.Colour = Tint.Glow(0x62E6FF, 200);
                            b.RBox(0f, 0.06f, 1.5f, 0.9f, 0.02f, 0.42f, 0.03f, 1, 1);
                            b.Colour = Tint.Glow(0xFF2E88, 255);
                            using (b.At(0f, 0.1f, 1.5f))
                            {
                                b.RotX(-90f);
                                b.Extrude(Shape2D.Star(5, 0.3f, 0.14f), 0f, 0.02f);
                            }
                            return 1.2f;
                        case 4:
                            b.Colour = 0x2A2F52;
                            b.Coin(0f, 0f, 0.1f, 1.0f, 0.1f, 8, 0.06f);
                            b.Colour = Tint.Glow(0xB6FF3A, 230);
                            b.Torus(0f, 0f, 0.21f, 0.7f, 0.04f, 16, 3);
                            b.Box(0f, 0f, 0.21f, 0.4f, 0.06f, 0.01f);
                            b.Box(0f, 0f, 0.21f, 0.06f, 0.4f, 0.01f);
                            return 1.3f;
                        case 5:
                            b.Colour = 0x1E2440;
                            for (int i = 0; i < 3; i++) b.RBox(-0.6f + 0.6f * i, 0f, 0.5f, 0.24f, 0.4f, 0.5f, 0.04f, 1, 1);
                            for (int i = 0; i < 9; i++)
                            {
                                b.Colour = Tint.Glow(i % 2 == 0 ? 0x62E6FFu : 0xB6FF3Au, 230);
                                b.Box(-0.6f + 0.6f * (i % 3), 0.41f, 0.24f + 0.26f * (i / 3), 0.16f, 0.01f, 0.04f);
                            }
                            return 1.2f;
                        case 6:
                            b.Colour = Tint.Steel;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 2.6f), 0.08f, 0.03f, 5, Cap.None, Cap.None);
                            for (int i = 0; i < 3; i++) { b.Colour = Tint.SteelDark; b.Torus(0f, 0f, 0.8f + 0.6f * i, 0.3f - 0.07f * i, 0.03f, 8, 3); }
                            b.Colour = Tint.Glow(0xFF2E88, 255);
                            b.Ball(0f, 0f, 2.64f, 0.09f, 5, 3);
                            b.Colour = 0x2A2F52;
                            b.RBox(0f, 0f, 0.14f, 0.5f, 0.5f, 0.14f, 0.05f, 1, 1);
                            return 1f;
                        default: KitSkyscraper(b, 0.5f, 2.6f, 0x243B8F, 0xB6FF3A, seed); return 1f;
                    }

                case PropTheme.Asteroid:
                    switch (v)
                    {
                        case 0: KitRockFloating(b, 0f, 0f, 0.6f, 1.0f, 0x5E5568, seed); return 1.4f;
                        case 1:
                            KitRockFloating(b, 0f, 0f, 0.6f, 0.9f, 0x4A4F63, seed);
                            for (int i = 0; i < 4; i++)
                            {
                                b.Colour = Tint.Glow(0x7FD8FF, 190);
                                b.Spike(P3(0.3f * MathF.Cos(i * 1.6f), 0.3f * MathF.Sin(i * 1.6f), 1.0f), P3(0.6f * MathF.Cos(i * 1.6f), 0.6f * MathF.Sin(i * 1.6f), 1.6f), 0.14f, 5);
                            }
                            return 1.3f;
                        case 2: KitWreck(b, 1f, 0x7C8794, 0xFF3D8B, 0x7FD8FF, seed); return 1.6f;
                        case 3: KitDish(b, 1f, 0x7C8794, 0xFF3D8B); return 1.2f;
                        case 4:
                            b.Colour = 0x7C8794;
                            ArcTube(b, P3(0f, 0f, 0.3f), V3.UnitX, V3.UnitY, 1.0f, 20f, 200f, 0.16f, 0.16f, 12, 6);
                            b.Colour = Tint.Glow(0x7FD8FF, 220);
                            ArcTube(b, P3(0f, 0f, 0.3f), V3.UnitX, V3.UnitY, 0.82f, 30f, 190f, 0.04f, 0.04f, 10, 4);
                            return 1.3f;
                        case 5:
                            b.Colour = 0xC9862E;
                            b.RBox(0f, 0f, 0.4f, 0.9f, 0.5f, 0.4f, 0.06f, 1, 1);
                            b.Colour = 0x7C8794;
                            for (int i = 0; i < 4; i++) b.Box(-0.66f + 0.44f * i, 0f, 0.4f, 0.04f, 0.52f, 0.42f);
                            b.Colour = Tint.Glow(0xFF3D8B, 220);
                            b.Box(0f, 0.51f, 0.6f, 0.2f, 0.01f, 0.06f);
                            return 1.2f;
                        case 6:
                            b.Colour = 0x4A4F63;
                            b.RBox(0f, 0f, 0.3f, 0.2f, 0.2f, 0.3f, 0.05f, 1, 1);
                            b.Sym(() =>
                            {
                                b.Colour = 0x27408B;
                                using (b.At(0.8f, 0f, 0.4f))
                                {
                                    b.RotY(-20f);
                                    b.Box(0f, 0f, 0f, 0.56f, 0.36f, 0.02f);
                                    b.Colour = Tint.Glow(0x7FD8FF, 170);
                                    b.Box(0f, 0f, 0.022f, 0.56f, 0.02f, 0.004f);
                                }
                            });
                            return 1.5f;
                        default: KitPlanetoid(b, 1f, 0x8A6B52, 0xFFD9A0, seed, false); return 1.4f;
                    }

                case PropTheme.Gravity:
                    switch (v)
                    {
                        case 0: KitPlanetoid(b, 1f, 0x3D2C8D, 0x7CFFCB, seed, true); return 1.6f;
                        case 1: KitPlanetoid(b, 1f, 0x5A4FB3, 0xB4FF3A, seed, false); return 1.4f;
                        case 2:
                            b.Colour = 0x1E1B3A;
                            b.Spike(P3(0f, 0f, 0f), P3(0f, 0f, 2.4f), 0.5f, 4, 0.5f, 0.9f);
                            b.Colour = Tint.Glow(0x9D7BFF, 230);
                            for (int i = 0; i < 4; i++) b.Box(0f, 0.36f, 0.5f + 0.34f * i, 0.16f - 0.03f * i, 0.012f, 0.05f);
                            return 1f;
                        case 3:
                            b.Colour = 0x06040C;
                            b.Ball(0f, 0f, 0.8f, 0.4f, 12, 7);
                            using (b.At(0f, 0f, 0.8f))
                            {
                                b.RotX(-24f);
                                b.Colour = Tint.Glow(0xB4FF3A, 255);
                                b.Torus(0f, 0f, 0f, 0.7f, 0.08f, 22, 4, 'Z', 0.03f);
                                b.Colour = Tint.Glow(0x9D7BFF, 220);
                                b.Torus(0f, 0f, 0f, 0.96f, 0.04f, 22, 3, 'Z', 0.02f);
                            }
                            return 1.3f;
                        case 4: KitSpire(b, 0f, 0f, 0.5f, 2.0f, 0x3D2C8D, 0x7CFFCB, seed, 4); return 1.1f;
                        case 5: KitArch(b, 1f, 1.7f, 0x3D2C8D, 0x9D7BFF, 0x7CFFCB); return 1.4f;
                        case 6:
                            for (int i = 0; i < 5; i++) KitRockFloating(b, MathF.Cos(i * 1.26f) * 0.8f, MathF.Sin(i * 1.26f) * 0.8f, 0.4f + 0.2f * (i % 3), 0.3f - 0.03f * i, 0x5A4FB3, seed + (uint)i);
                            b.Colour = Tint.Glow(0x7CFFCB, 230);
                            b.Ball(0f, 0f, 0.6f, 0.2f, 8, 5);
                            return 1.3f;
                        default: KitPillar(b, 0f, 0f, 0.36f, 1.6f, 0x3D2C8D, 0x9D7BFF, false, 0x7CFFCB); return 1f;
                    }

                case PropTheme.Dream:
                    switch (v)
                    {
                        case 0:
                            KitBook(b, 0f, 0f, 0f, 1.0f, 0.74f, 0.14f, 0x6B4FA8, 8f);
                            KitBook(b, 0.06f, 0.04f, 0.28f, 0.86f, 0.64f, 0.12f, 0xD64550, -12f);
                            KitBook(b, -0.04f, 0f, 0.52f, 0.7f, 0.54f, 0.1f, 0x4F9DDE, 20f);
                            return 1.4f;
                        case 1:
                            {
                                uint[] cols = { 0xD64550, 0x4F9DDE, 0xF2C14E, 0x5FB85A };
                                for (int i = 0; i < 4; i++)
                                {
                                    using (b.At(i < 2 ? -0.42f + 0.84f * i : (i == 2 ? 0f : 0.04f), i < 2 ? 0f : 0.02f, i < 2 ? 0.4f : (i == 2 ? 1.2f : 2.0f), 12f * i))
                                    {
                                        b.Colour = cols[i];
                                        b.RBox(0f, 0f, 0f, 0.4f, 0.4f, 0.4f, 0.06f, 1, 1);
                                        b.Colour = Tint.White;
                                        b.RBox(0f, 0f, 0.4f, 0.26f, 0.26f, 0.02f, 0.02f, 1, 1);
                                    }
                                }
                            }
                            return 1.2f;
                        case 2:
                            b.Colour = 0xFFF8E7;
                            b.Pillow(0f, 0f, 0.26f, 1.0f, 0.7f, 0.26f, 4f, 2.2f, 14, 5);
                            b.Colour = 0xB7C8FF;
                            b.Pillow(0.1f, 0.06f, 0.7f, 0.8f, 0.56f, 0.22f, 4f, 2.2f, 14, 5);
                            StarShape(b, 0.1f, 0.06f, 0.93f, 0.2f, 0.02f, Tint.Glow(Tint.Gold, 160));
                            return 1.4f;
                        case 3:
                            // A grandfather clock.
                            b.Colour = 0x6B4630;
                            b.RBox(0f, 0f, 1.0f, 0.4f, 0.3f, 1.0f, 0.06f, 1, 1);
                            b.Colour = 0xFFF8E7;
                            using (b.At(0f, 0.3f, 1.56f))
                            {
                                b.RotX(-90f);
                                b.Coin(0f, 0f, 0f, 0.3f, 0.03f, 12);
                                b.Colour = Tint.Ink;
                                b.Capsule(0f, 0f, 0.04f, 0.14f, 0.1f, 0.04f, 0.02f, 3);
                                b.Capsule(0f, 0f, 0.04f, -0.06f, 0.2f, 0.04f, 0.016f, 3);
                            }
                            b.Colour = Tint.Glow(Tint.Gold, 120);
                            b.Ball(0f, 0.3f, 0.7f, 0.12f, 6, 4);
                            b.Colour = 0x6B4630;
                            b.Cone(P3(0f, 0f, 2.0f), P3(0f, 0f, 2.4f), 0.46f, 4, Cap.None);
                            return 1f;
                        case 4:
                            // A music-note statue.
                            b.Colour = Tint.Glow(0xFF6FB1, 120);
                            b.Ellipsoid(0f, 0f, 0.3f, 0.5f, 0.4f, 0.3f, 10, 5);
                            b.Cyl(P3(0.42f, 0f, 0.3f), P3(0.42f, 0f, 2.0f), 0.07f, 0.07f, 6, Cap.None, Cap.Round);
                            b.Blade(P3(0.42f, 0f, 2.0f), P3(1.0f, 0f, 1.4f), V3.UnitY, 0.4f, 0.08f, 4, 5, 0.6f);
                            return 1.1f;
                        case 5:
                            b.Colour = Tint.Wood;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 1.6f), 0.22f, 0.22f, 6, Cap.Flat, Cap.None);
                            b.Colour = 0xD64550;
                            b.Cone(P3(0f, 0f, 1.6f), P3(0f, 0f, 2.3f), 0.22f, 6, Cap.None);
                            b.Colour = 0xFFE9D6;
                            b.Cyl(P3(0f, 0f, 1.4f), P3(0f, 0f, 1.6f), 0.225f, 0.225f, 6, Cap.None, Cap.None);
                            return 1f;
                        case 6: KitCloud(b, 1.2f, 0xF4ECFF, seed); StarShape(b, 0.2f, 0f, 1.0f, 0.3f, 0.03f, Tint.Glow(Tint.Gold, 200)); return 1.5f;
                        default:
                            // A toy drum.
                            b.Colour = 0xD64550;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 0.8f), 0.9f, 0.9f, 14, Cap.Flat, Cap.None);
                            b.Colour = 0xFFF8E7;
                            b.Coin(0f, 0f, 0.82f, 0.86f, 0.03f, 14);
                            b.Colour = Tint.Gold;
                            b.Torus(0f, 0f, 0.8f, 0.92f, 0.06f, 16, 4);
                            b.Torus(0f, 0f, 0.04f, 0.92f, 0.06f, 16, 4);
                            b.Colour = Tint.White;
                            b.Radial(8, i => b.Cyl(P3(0f, 0.92f, 0.06f), P3(0.34f, 0.86f, 0.78f), 0.02f, 0.02f, 3, Cap.None, Cap.None));
                            return 1.2f;
                    }

                default:
                    switch (v)
                    {
                        case 0: KitTower(b, 0.6f, 2.0f, 0x3A2F5B, 0x6A4FB3, 0xFF3B5C, true, false); return 1.1f;
                        case 1: KitTower(b, 0.5f, 1.8f, 0x2E2459, 0x6A4FB3, 0xF4FF7A, false, true); return 1f;
                        case 2:
                            b.Colour = 0x3A2F5B;
                            b.RBox(0f, 0f, 0.5f, 1.2f, 0.3f, 0.5f, 0.05f, 1, 1);
                            for (int i = 0; i < 4; i++) b.RBox(-0.9f + 0.6f * i, 0f, 1.12f, 0.18f, 0.3f, 0.12f, 0.03f, 1, 1);
                            b.Colour = Tint.Glow(0xFF3B5C, 200);
                            b.RBox(0f, 0.31f, 0.46f, 0.16f, 0.01f, 0.2f, 0.02f, 1, 1);
                            return 1.4f;
                        case 3: KitArch(b, 1f, 1.8f, 0x3A2F5B, 0x6A4FB3, 0xD6B0FF); return 1.4f;
                        case 4: KitSpire(b, 0f, 0f, 0.5f, 2.4f, 0x2E2459, 0xD6B0FF, seed); return 1.1f;
                        case 5: KitBrazier(b, 0.7f, 0x2E2459, 0x9D5CFF, 0xF4ECFF); return 1f;
                        case 6:
                            // A stern (never frightening) guardian statue.
                            KitPillar(b, 0f, 0f, 0.5f, 0.5f, 0x3A2F5B, 0x6A4FB3, true);
                            b.Colour = 0x4A3F6B;
                            b.Ellipsoid(0f, 0f, 1.0f, 0.4f, 0.36f, 0.5f, 10, 6);
                            b.Ball(0f, 0.04f, 1.7f, 0.3f, 10, 6);
                            Eyes(b, 0.12f, 0.26f, 1.76f, 0.06f, Tint.Glow(0xFF3B5C, 220), 0x2E2459, true, false, 5);
                            b.Sym(() => Horn(b, P3(0.2f, 0f, 1.9f), P3(0.4f, -0.1f, 2.1f), P3(0.36f, 0.1f, 2.3f), 0.07f, 0x6A4FB3));
                            return 1f;
                        default:
                            b.Colour = Tint.Gunmetal;
                            b.Cyl(P3(0f, 0f, 0f), P3(0f, 0f, 2.6f), 0.06f, 0.05f, 5, Cap.None, Cap.Round);
                            // The banner flies level from the top of the pole, so that it reads from above.
                            using (b.At(0f, 0f, 2.3f))
                            {
                                b.RotY(8f);
                                b.Colour = 0x6A4FB3;
                                b.Extrude(new[] { 0.05f, -0.5f, 1.3f, -0.5f, 1.05f, -0.17f, 1.3f, 0.17f, 1.05f, 0.5f, 0.05f, 0.5f }, -0.025f, 0.025f);
                                b.Colour = Tint.Glow(0xF4FF7A, 180);
                                using (b.At(0.5f, 0f, 0.025f)) b.Extrude(Shape2D.Crescent(0.26f, 0.5f, 8), 0f, 0.02f);
                            }
                            KitRock(b, 0f, 0f, 0.4f, 0.24f, 0x3A2F5B, seed);
                            return 1f;
                    }
            }
        }
    }
}
