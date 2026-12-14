using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Player aircraft
        //
        //  Twelve airframes, each with its own silhouette (never a recolour): chunky, rounded,
        //  collectible-toy shapes with oversized engines. All three colour slots are used the same
        //  way on every airframe so that skins recolour them predictably:
        //    primary   — the main shell,
        //    secondary — wings / trim / panels,
        //    glow      — engines, lamps and weapon tips (fully self-lit).
        //  Every airframe has an open cockpit; the pilot's bust is mounted at <see cref="Cockpit"/>.
        // =========================================================================================

        /// <summary>The three skin colours plus the tones derived from them.</summary>
        private struct Pal
        {
            public uint P, S, G, PD, PL, SD, Trim, Metal;

            public static Pal Of(uint primary, uint secondary, uint glow)
            {
                Pal x;
                x.P = Tint.Matte(primary);
                x.S = Tint.Matte(secondary);
                x.G = Tint.Glow(glow, 255);
                x.PD = Tint.Dark(x.P, 0.3f);
                x.PL = Tint.Light(x.P, 0.32f);
                x.SD = Tint.Dark(x.S, 0.22f);
                x.Trim = Tint.Mix(Tint.Dark(x.P, 0.74f), 0x2A2D3A, 0.55f);
                x.Metal = Tint.Steel;
                return x;
            }
        }

        /// <summary>Builds an airframe in the given skin colours (0xRRGGBB). The mesh fits a 0.7 radius.</summary>
        public static MeshData Aircraft(AircraftDef def, uint primary, uint secondary, uint glow)
        {
            MeshBuilder b = BuildAircraft(def, Pal.Of(primary, secondary, glow), out _);
            return Finish(b, 0.5f, 0.14f);
        }

        /// <summary>Where the pilot's bust sits on this airframe (the bust's neck origin goes here) and how large it is.</summary>
        public static Mount Cockpit(AircraftDef def)
        {
            Pal pal = def != null ? Pal.Of(def.ColourPrimary, def.ColourSecondary, def.ColourGlow) : Pal.Of(Tint.Orange, Tint.Cream, Tint.Gold);
            BuildAircraft(def, pal, out Mount mount);
            return mount;
        }

        private static int AirframeOf(AircraftDef def)
        {
            if (def == null) return 0;
            string[] t = Tokens(def.Id);
            if (Has(t, "orange", "fighter")) return 0;
            if (Has(t, "bamboo")) return 1;
            if (Has(t, "coconut", "bomber")) return 2;
            if (Has(t, "bubble")) return 3;
            if (Has(t, "thunder", "lightning")) return 4;
            if (Has(t, "rainbow", "phantom", "prism")) return 5;
            if (Has(t, "frost", "glider")) return 6;
            if (Has(t, "phoenix", "flame")) return 7;
            if (Has(t, "nebula", "voyager", "cosmic")) return 8;
            if (Has(t, "forest", "spirit", "leaf")) return 9;
            if (Has(t, "dream", "weaver")) return 10;
            if (Has(t, "solar", "emperor")) return 11;
            return MathX.Clamp((int)def.SpecialAbility, 0, 11);
        }

        private static MeshBuilder BuildAircraft(AircraftDef def, Pal pal, out Mount mount)
        {
            int airframe = AirframeOf(def);
            Mount m = default;
            MeshBuilder b = BuildCapped(AircraftTriangleBudget, mb =>
            {
                switch (airframe)
                {
                    case 1: m = AcBambooStorm(mb, pal); break;
                    case 2: m = AcCoconutBomber(mb, pal); break;
                    case 3: m = AcBubbleGuardian(mb, pal); break;
                    case 4: m = AcThunderCappy(mb, pal); break;
                    case 5: m = AcRainbowPhantom(mb, pal); break;
                    case 6: m = AcFrostGlider(mb, pal); break;
                    case 7: m = AcPhoenixRider(mb, pal); break;
                    case 8: m = AcNebulaVoyager(mb, pal); break;
                    case 9: m = AcForestSpirit(mb, pal); break;
                    case 10: m = AcDreamWeaver(mb, pal); break;
                    case 11: m = AcSolarEmperor(mb, pal); break;
                    default: m = AcOrangeFighter(mb, pal); break;
                }
            });
            float k = b.FitRadius(AircraftRadius);
            mount = new Mount(m.X * k, m.Y * k, m.Z * k, m.Scale * k);
            return b;
        }

        // ---- shared airframe parts ------------------------------------------------------------------

        /// <summary>
        /// An open cockpit: dark padded tub, raised coaming, a low windscreen ahead of the pilot's
        /// muzzle and a headrest. Returns the bust mount.
        /// </summary>
        private static Mount CockpitTub(MeshBuilder b, Pal p, float y, float z, float halfWidth = 0.125f, bool screen = true, bool headrest = true)
        {
            float w = halfWidth, len = halfWidth * 1.5f, k = halfWidth / 0.125f;
            b.Colour = p.Trim;
            using (b.At(0f, y, z - w * 0.12f))
                b.Ellipsoid(0f, 0f, 0f, w * 0.98f, len * 0.98f, w * 0.2f, 12, 3, 'Z', 0f, 90f, Cap.None, Cap.Flat);
            b.Colour = p.S;
            using (b.At(0f, y, z))
            {
                b.Scale(1f, 1.5f, 1f);
                b.Torus(0f, 0f, 0f, w, w * 0.19f, 16, 5, 'Z', w * 0.2f);
            }
            if (screen)
            {
                b.Colour = Tint.Glow(Tint.Glass, 70);
                List<V3> arc = new List<V3>();
                for (int i = 0; i <= 6; i++)
                {
                    float a = (25f + 130f * i / 6f) * MathX.Deg2Rad;
                    arc.Add(P3(MathF.Cos(a) * w * 1.12f, y + MathF.Sin(a) * len * 1.16f, z + w * 0.34f));
                }
                b.Tube(arc, w * 0.055f, w * 0.055f, 4, Cap.Round, Cap.Round, 0, 5.5f);
            }
            if (headrest)
            {
                b.Colour = p.PD;
                b.RBox(0f, y - len * 1.02f, z + w * 0.3f, w * 0.5f, w * 0.2f, w * 0.42f, w * 0.16f, 2, 1);
            }
            return new Mount(0f, y - 0.035f * k, z + 0.005f, 0.46f * k);
        }

        /// <summary>A coloured band wrapped round a fuselage station.</summary>
        private static void Hoop(MeshBuilder b, float y0, float y1, float z, float w, float h, float exp, uint colour, int n = 14)
        {
            b.Colour = colour;
            b.LoftY(n, Cap.None, Cap.None, S(0f, y0, z, w, h, exp), S(0f, (y0 + y1) * 0.5f, z, w * 1.02f, h * 1.02f, exp), S(0f, y1, z, w, h, exp));
        }

        // ---- 1. Orange Fighter: the balanced starter ---------------------------------------------------

        private static Mount AcOrangeFighter(MeshBuilder b, Pal p)
        {
            // Plump orange-segment fuselage with a cream nose.
            int v0 = b.VertexCount;
            b.Colour = p.P;
            b.LoftY(16, Cap.Round, Cap.Round,
                S(0f, -0.48f, 0.02f, 0.1f, 0.09f), S(0f, -0.33f, 0.03f, 0.17f, 0.14f), S(0f, -0.08f, 0.04f, 0.215f, 0.17f, 2.4f),
                S(0f, 0.18f, 0.03f, 0.195f, 0.155f, 2.4f), S(0f, 0.4f, 0.01f, 0.135f, 0.11f), S(0f, 0.53f, 0f, 0.075f, 0.065f).Paint(p.S));
            b.Paint(v0, (q, c) => q.Z < -0.02f ? Tint.Mix(c, p.S, MathX.Clamp01((-0.02f - q.Z) / 0.06f)) : c);
            Hoop(b, -0.19f, -0.13f, 0.04f, 0.214f, 0.171f, 2.4f, p.S);

            b.Sym(() =>
            {
                // Rounded swept wings with cream tip pods.
                b.Colour = p.P;
                b.Wing(8, Cap.None, Cap.Round, 2f,
                    0.15f, -0.05f, 0f, 0.2f, 0.048f, 0.36f, -0.11f, 0f, 0.155f, 0.038f, 0.54f, -0.19f, 0.005f, 0.095f, 0.026f);
                b.Colour = p.S;
                b.Capsule(0.565f, -0.3f, 0.01f, 0.565f, -0.09f, 0.01f, 0.04f, 8);
                b.Colour = p.G;
                b.Ball(0.565f, -0.065f, 0.01f, 0.026f, 6, 3);
                // Twin squeezers: the Orange Vulcan.
                Barrel(b, 0.27f, 0f, 0.0f, 0.3f, 0.038f, p.Metal, p.G);
                b.Colour = p.S;
                b.Torus(0.27f, 0.1f, 0f, 0.04f, 0.016f, 8, 4, 'Y');
                // Engines.
                Engine(b, 0.125f, 0.03f, -0.3f, -0.6f, 0.088f, p.S, p.G);
                // Tail.
                b.Colour = p.P;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0.1f, -0.47f, 0.1f, 0.09f, 0.022f, 0.2f, -0.56f, 0.27f, 0.05f, 0.014f);
                b.Colour = p.S;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0.16f, -0.5f, 0.03f, 0.085f, 0.02f, 0.33f, -0.57f, 0.03f, 0.05f, 0.014f);
            });

            // The orange's stalk and leaf, worn as a dorsal fin.
            b.Colour = Tint.LeafDark;
            b.Cyl(P3(0f, -0.26f, 0.16f), P3(0f, -0.29f, 0.24f), 0.018f, 0.013f, 5, Cap.None, Cap.Flat);
            Leaf(b, P3(0f, -0.28f, 0.22f), P3(0f, -0.47f, 0.27f), 0.12f, Tint.Leaf);
            return CockpitTub(b, p, 0.1f, 0.165f);
        }

        // ---- 2. Bamboo Storm: fans of bamboo canes ----------------------------------------------------

        private static void Cane(MeshBuilder b, V3 a, V3 c, float r0, float r1, uint colour, uint node, int nodes = 2)
        {
            b.Colour = colour;
            b.Cyl(a, c, r0, r1, 7, Cap.Round, Cap.Round);
            V3 d = c - a;
            float len = d.Length;
            if (len < 1e-5f) return;
            V3 t = d * (1f / len);
            b.Colour = node;
            for (int i = 1; i <= nodes; i++)
            {
                float s = (float)i / (nodes + 1);
                V3 q = a + d * s;
                float r = (r0 + (r1 - r0) * s) * 1.1f;
                b.Cyl(q - t * (r * 0.28f), q + t * (r * 0.28f), r * 1.12f, r * 1.12f, 7, Cap.Soft, Cap.Soft);
            }
        }

        private static Mount AcBambooStorm(MeshBuilder b, Pal p)
        {
            Cane(b, P3(0f, -0.5f, 0.01f), P3(0f, 0.38f, 0.01f), 0.095f, 0.105f, p.P, p.PD, 3);
            b.Colour = p.S;
            b.Cyl(P3(0f, 0.4f, 0.01f), P3(0f, 0.62f, -0.03f), 0.098f, 0f, 10, Cap.None, Cap.None);

            b.Sym(() =>
            {
                // Fan membrane with three canes and leaf tips.
                b.Colour = p.S;
                b.Extrude(new[] { 0.06f, 0.11f, 0.06f, -0.2f, 0.42f, -0.35f, 0.47f, -0.23f, 0.61f, -0.17f, 0.56f, -0.03f, 0.6f, 0.1f }, -0.014f, 0.012f, 0.06f, 0.01f);
                float[] ang = { 12f, -16f, -44f };
                float[] len = { 0.56f, 0.58f, 0.5f };
                for (int i = 0; i < 3; i++)
                {
                    float a = ang[i] * MathX.Deg2Rad;
                    V3 root = P3(0.07f, -0.02f, 0.03f), tip = P3(0.07f + MathF.Cos(a) * len[i], -0.02f + MathF.Sin(a) * len[i], 0.035f);
                    Cane(b, root, tip, 0.04f, 0.03f, p.P, p.PD, 2);
                    V3 dir = (tip - root).Normalised();
                    Leaf(b, tip - dir * 0.02f, tip + dir * 0.1f + P3(0f, -0.03f, 0.01f), 0.07f, p.PL, 0.05f);
                }
                // Many streams: a rank of bamboo barrels.
                Barrel(b, 0.2f, 0.035f, 0.02f, 0.4f, 0.03f, p.PD, p.G);
                Barrel(b, 0.33f, 0.035f, 0.0f, 0.3f, 0.027f, p.PD, p.G);
                Barrel(b, 0.45f, 0.035f, -0.03f, 0.2f, 0.024f, p.PD, p.G);
                Engine(b, 0.1f, 0.0f, -0.34f, -0.6f, 0.07f, p.S, p.G, false);
                // V tail.
                Cane(b, P3(0.03f, -0.44f, 0.06f), P3(0.2f, -0.6f, 0.2f), 0.03f, 0.024f, p.P, p.PD, 1);
                Leaf(b, P3(0.19f, -0.59f, 0.19f), P3(0.29f, -0.66f, 0.25f), 0.07f, p.PL, 0.05f);
            });
            return CockpitTub(b, p, 0.08f, 0.105f, 0.108f);
        }

        // ---- 3. Coconut Bomber: slow, heavy, explosive ------------------------------------------------

        private static void Coconut(MeshBuilder b, float x, float y, float z, float r, uint shell)
        {
            b.Colour = shell;
            b.Ellipsoid(x, y, z, r, r * 1.08f, r, 8, 5, 'Y');
            b.Colour = Tint.Dark(shell, 0.45f);
            b.Ball(x, y + r * 1.02f, z + r * 0.2f, r * 0.16f, 4, 2);
            b.Ball(x - r * 0.26f, y + r * 0.98f, z - r * 0.16f, r * 0.16f, 4, 2);
            b.Ball(x + r * 0.26f, y + r * 0.98f, z - r * 0.16f, r * 0.16f, 4, 2);
        }

        private static Mount AcCoconutBomber(MeshBuilder b, Pal p)
        {
            // A flying coconut: fat, blunt, pale underneath.
            int v0 = b.VertexCount;
            b.Colour = p.P;
            b.LoftRounded(V3.UnitX, V3.UnitZ, 16, Cap.Round, Cap.Round, 0.9f, 0.9f,
                S(0f, -0.42f, 0.03f, 0.17f, 0.15f), S(0f, -0.26f, 0.04f, 0.26f, 0.21f, 2.4f), S(0f, 0f, 0.05f, 0.3f, 0.24f, 2.5f),
                S(0f, 0.22f, 0.04f, 0.27f, 0.22f, 2.4f), S(0f, 0.38f, 0.02f, 0.18f, 0.16f));
            b.Paint(v0, (q, c) => q.Z < -0.03f ? Tint.Mix(c, p.S, MathX.Clamp01((-0.03f - q.Z) / 0.07f)) : c);
            // The three "eyes" of the coconut on the nose.
            b.Colour = p.PD;
            b.Ball(0f, 0.49f, 0.1f, 0.036f, 6, 3);
            b.Sym(() => b.Ball(0.075f, 0.5f, 0.02f, 0.036f, 6, 3));
            Hoop(b, -0.2f, -0.13f, 0.045f, 0.283f, 0.228f, 2.45f, p.S, 16);

            b.Sym(() =>
            {
                // Thick straight wings, big nacelles, coconuts on the tips.
                b.Colour = p.P;
                b.Wing(8, Cap.None, Cap.Round, 2.2f, 0.22f, 0.03f, 0f, 0.17f, 0.055f, 0.58f, -0.01f, 0.02f, 0.13f, 0.042f);
                b.Colour = p.S;
                b.Wing(8, Cap.None, Cap.None, 2.2f, 0.3f, 0.025f, 0.002f, 0.166f, 0.056f, 0.35f, 0.02f, 0.005f, 0.161f, 0.055f);
                Engine(b, 0.43f, 0.03f, 0.22f, -0.24f, 0.1f, p.S, p.G);
                Coconut(b, 0.6f, 0.0f, 0.02f, 0.072f, p.PD);
                // H tail.
                b.Colour = p.P;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0.1f, -0.46f, 0.07f, 0.09f, 0.03f, 0.34f, -0.5f, 0.08f, 0.07f, 0.022f);
                b.Colour = p.S;
                b.Wing(6, Cap.Round, Cap.Round, 2f, 0.34f, -0.5f, 0.0f, 0.075f, 0.02f, 0.34f, -0.53f, 0.24f, 0.055f, 0.016f);
                Engine(b, 0.11f, 0.02f, -0.32f, -0.6f, 0.075f, p.S, p.G, false);
            });

            // Coconut mortar on the spine, loaded.
            b.Colour = p.Metal;
            b.Cyl(P3(0f, -0.2f, 0.26f), P3(0f, -0.07f, 0.36f), 0.085f, 0.078f, 10, Cap.Round, Cap.Flat);
            b.Colour = Tint.Gunmetal;
            b.Torus(0f, -0.085f, 0.348f, 0.08f, 0.018f, 10, 4, 'Y');
            Coconut(b, 0f, -0.07f, 0.365f, 0.055f, p.PD);
            return CockpitTub(b, p, 0.2f, 0.25f, 0.128f);
        }

        // ---- 4. Bubble Guardian: the co-op protector --------------------------------------------------

        private static void Bubble(MeshBuilder b, float x, float y, float z, float r, uint colour)
        {
            b.Colour = Tint.Glow(Tint.Light(colour, 0.45f), 105);
            b.Ball(x, y, z, r, 10, 6);
            b.Colour = Tint.Glow(Tint.White, 230);
            b.Ellipsoid(x - r * 0.36f, y + r * 0.3f, z + r * 0.72f, r * 0.24f, r * 0.16f, r * 0.1f, 5, 2);
        }

        private static Mount AcBubbleGuardian(MeshBuilder b, Pal p)
        {
            // Round pod inside a striped life-ring.
            b.Colour = p.P;
            b.Ellipsoid(0f, 0f, 0.02f, 0.33f, 0.36f, 0.17f, 16, 8);
            int v0 = b.VertexCount;
            b.Colour = p.S;
            b.Torus(0f, 0f, 0f, 0.42f, 0.095f, 24, 8, 'Z', 0.085f);
            b.Paint(v0, (q, c) =>
            {
                float a = MathF.Atan2(q.Y, q.X) * MathX.Rad2Deg + 180f + 22.5f;
                return ((int)(a / 45f) & 1) == 0 ? c : p.P;
            });

            // Three bubble emitters.
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + 120f * i + 60f) * MathX.Deg2Rad;
                float x = MathF.Cos(a) * 0.46f, y = MathF.Sin(a) * 0.46f;
                b.Colour = p.PD;
                b.Ellipsoid(x, y, 0.07f, 0.1f, 0.1f, 0.05f, 8, 3);
                Bubble(b, x, y, 0.15f, 0.105f, p.G);
            }
            // Bubble wand on the nose.
            b.Colour = p.Metal;
            b.Cyl(P3(0f, 0.34f, 0.03f), P3(0f, 0.52f, 0.03f), 0.03f, 0.024f, 6, Cap.None, Cap.Round);
            b.Colour = p.G;
            b.Torus(0f, 0.585f, 0.03f, 0.055f, 0.018f, 10, 4, 'Y');

            b.Sym(() =>
            {
                Engine(b, 0.13f, -0.01f, -0.3f, -0.56f, 0.085f, p.S, p.G, false);
                b.Colour = p.P;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0.44f, -0.12f, 0.02f, 0.1f, 0.03f, 0.6f, -0.24f, 0.05f, 0.05f, 0.016f);
            });
            // Dolphin tail.
            b.Colour = p.P;
            b.Wing(6, Cap.None, Cap.Round, 2f, 0f, -0.36f, 0.1f, 0.1f, 0.028f, 0f, -0.5f, 0.3f, 0.05f, 0.016f);
            Mount m = CockpitTub(b, p, 0.04f, 0.175f, 0.128f, false, false);
            // Bubble-canopy hoops (the top stays open so the pilot is always visible).
            b.Colour = p.S;
            List<V3> hoop = new List<V3>();
            for (int i = 0; i <= 6; i++)
            {
                float a = (200f + 140f * i / 6f) * MathX.Deg2Rad;
                hoop.Add(P3(MathF.Cos(a) * 0.15f, 0.04f + MathF.Sin(a) * 0.215f, 0.2f + 0.075f * MathF.Sin(MathF.PI * i / 6f)));
            }
            b.Tube(hoop, 0.016f, 0.016f, 5, Cap.Round, Cap.Round, 0);
            return m;
        }

        // ---- 5. Thunder Cappy: lightning wings ----------------------------------------------------------

        private static Mount AcThunderCappy(MeshBuilder b, Pal p)
        {
            int v0 = b.VertexCount;
            b.Colour = p.P;
            b.LoftRounded(V3.UnitX, V3.UnitZ, 14, Cap.Round, Cap.Point, 1f, 2.2f,
                S(0f, -0.46f, 0.02f, 0.1f, 0.09f), S(0f, -0.28f, 0.03f, 0.16f, 0.13f), S(0f, 0f, 0.035f, 0.175f, 0.145f, 2.3f),
                S(0f, 0.26f, 0.02f, 0.13f, 0.11f), S(0f, 0.46f, 0f, 0.06f, 0.055f));
            b.Paint(v0, (q, c) => q.Z < -0.03f ? Tint.Mix(c, p.PD, 0.6f) : c);

            b.Sym(() =>
            {
                // Zig-zag bolt wings.
                b.Colour = p.S;
                b.Extrude(new[] { 0.1f, 0.18f, 0.1f, -0.16f, 0.36f, -0.08f, 0.3f, -0.17f, 0.64f, -0.22f, 0.34f, -0.02f, 0.41f, 0.05f }, -0.026f, 0.026f, 0.1f, 0.014f, false, true);
                b.Colour = p.G;
                b.Ball(0.625f, -0.215f, 0f, 0.03f, 6, 3);
                // Tesla prongs.
                b.Colour = p.Metal;
                b.Tube(new[] { P3(0.09f, 0.2f, 0.02f), P3(0.13f, 0.36f, 0.02f), P3(0.085f, 0.52f, 0.02f) }, 0.028f, 0.02f, 6, Cap.None, Cap.Round, 2);
                b.Colour = p.G;
                b.Ball(0.08f, 0.55f, 0.02f, 0.036f, 8, 4);
                b.Colour = p.S;
                b.Torus(0.125f, 0.34f, 0.02f, 0.03f, 0.012f, 8, 4, 'Y');
                Engine(b, 0.12f, 0.02f, -0.3f, -0.58f, 0.075f, p.S, p.G);
            });
            Engine(b, 0f, 0.045f, -0.3f, -0.62f, 0.09f, p.PD, p.G, false);
            // Bolt tail fin.
            b.Colour = p.S;
            using (b.At(0f, -0.36f, 0.14f))
            {
                b.RotY(-90f);
                b.RotZ(-64f);
                b.Extrude(Shape2D.Bolt(0.16f, 0.36f), -0.016f, 0.016f);
            }
            return CockpitTub(b, p, 0.04f, 0.145f, 0.115f);
        }

        // ---- 6. Rainbow Phantom: an iridescent sliver ---------------------------------------------------

        private static Mount AcRainbowPhantom(MeshBuilder b, Pal p)
        {
            b.Colour = p.P;
            b.LoftRounded(V3.UnitX, V3.UnitZ, 12, Cap.Round, Cap.Point, 1f, 3f,
                S(0f, -0.4f, 0.01f, 0.06f, 0.055f), S(0f, -0.2f, 0.02f, 0.115f, 0.095f), S(0f, 0.08f, 0.02f, 0.125f, 0.105f),
                S(0f, 0.34f, 0.0f, 0.075f, 0.065f), S(0f, 0.52f, -0.01f, 0.03f, 0.03f).Paint(p.S));

            // Crescent wings shading through the spectrum from root to tip.
            b.Sym(() =>
            {
                int v0 = b.VertexCount;
                b.Colour = p.P;
                b.Wing(8, Cap.None, Cap.Point, 2f,
                    0.08f, 0.02f, 0f, 0.13f, 0.034f, 0.26f, -0.1f, 0f, 0.105f, 0.026f, 0.42f, -0.27f, 0f, 0.07f, 0.018f, 0.5f, -0.42f, 0f, 0.03f, 0.01f);
                b.PaintLocal(v0, (q, c) => Tint.Shift(p.P, 330f * MathX.Clamp01((q.X - 0.08f) / 0.44f), 1.05f, 1.04f));
                b.Colour = p.S;
                b.Wing(6, Cap.None, Cap.Point, 2f, 0.06f, 0.36f, 0f, 0.05f, 0.016f, 0.2f, 0.28f, 0f, 0.02f, 0.008f);
                // Companion drone cradle.
                b.Colour = p.S;
                b.Ellipsoid(0.3f, -0.11f, 0.035f, 0.045f, 0.07f, 0.035f, 8, 4);
                b.Colour = p.G;
                b.Ball(0.3f, -0.05f, 0.04f, 0.022f, 5, 3);
                // Ribbon tail.
                b.Colour = Tint.Shift(p.P, 200f);
                b.Gradient(Tint.Glow(p.G, 200));
                b.Blade(P3(0.04f, -0.36f, 0.02f), P3(0.14f, -0.66f, 0.04f), V3.UnitZ, 0.05f, 0.012f, 3, 5, 0.6f);
            });
            Engine(b, 0f, 0.02f, -0.3f, -0.52f, 0.075f, p.S, p.G, false);
            b.Colour = p.S;
            b.Wing(6, Cap.None, Cap.Point, 2f, 0f, -0.3f, 0.08f, 0.09f, 0.016f, 0f, -0.44f, 0.24f, 0.03f, 0.008f);
            return CockpitTub(b, p, 0.06f, 0.105f, 0.108f);
        }

        // ---- 7. Frost Glider: crystal wings -----------------------------------------------------------

        private static Mount AcFrostGlider(MeshBuilder b, Pal p)
        {
            uint ice = Tint.Glow(Tint.Light(p.G, 0.2f), 130);
            b.Colour = p.P;
            b.LoftY(14, Cap.Round, Cap.None,
                S(0f, -0.56f, 0.04f, 0.03f, 0.03f), S(0f, -0.2f, 0.03f, 0.06f, 0.055f), S(0f, -0.04f, 0.03f, 0.15f, 0.125f), S(0f, 0.2f, 0.03f, 0.155f, 0.13f, 2.3f),
                S(0f, 0.36f, 0.01f, 0.1f, 0.09f));
            // Faceted crystal nose.
            b.Colour = ice;
            b.Spike(P3(0f, 0.33f, 0.01f), P3(0f, 0.6f, -0.01f), 0.105f, 6, 0.25f, 0.9f);

            b.Sym(() =>
            {
                // Long, straight glider wings.
                b.Colour = p.S;
                b.Wing(8, Cap.None, Cap.Round, 2f,
                    0.1f, 0.06f, 0.05f, 0.115f, 0.034f, 0.38f, 0.04f, 0.06f, 0.085f, 0.024f, 0.6f, 0.01f, 0.075f, 0.05f, 0.014f);
                b.Colour = p.P;
                b.Wing(8, Cap.None, Cap.None, 2f, 0.3f, 0.047f, 0.058f, 0.096f, 0.028f, 0.35f, 0.043f, 0.06f, 0.091f, 0.027f);
                // Ice crystals at the tips and icicles along the trailing edge.
                b.Colour = ice;
                b.Spike(P3(0.58f, 0.01f, 0.075f), P3(0.68f, -0.02f, 0.085f), 0.04f, 5);
                b.Spike(P3(0.57f, -0.01f, 0.075f), P3(0.63f, -0.13f, 0.08f), 0.03f, 5);
                b.Spike(P3(0.57f, 0.03f, 0.075f), P3(0.63f, 0.11f, 0.08f), 0.026f, 5);
                b.Spike(P3(0.24f, -0.03f, 0.055f), P3(0.24f, -0.18f, 0.05f), 0.028f, 4);
                b.Spike(P3(0.4f, -0.03f, 0.06f), P3(0.4f, -0.14f, 0.058f), 0.024f, 4);
                // T tail.
                b.Colour = p.S;
                b.Wing(6, Cap.None, Cap.Round, 2f, 0f, -0.53f, 0.2f, 0.055f, 0.014f, 0.2f, -0.55f, 0.2f, 0.035f, 0.01f);
                b.Colour = ice;
                b.Spike(P3(0.19f, -0.55f, 0.2f), P3(0.26f, -0.58f, 0.2f), 0.022f, 4);
            });
            b.Colour = p.P;
            b.Wing(6, Cap.None, Cap.None, 2f, 0f, -0.5f, 0.05f, 0.07f, 0.016f, 0f, -0.535f, 0.2f, 0.05f, 0.012f);
            Engine(b, 0f, -0.035f, -0.04f, -0.3f, 0.07f, p.S, p.G, false);
            // Snowflake badge behind the cockpit.
            b.Colour = ice;
            using (b.At(0f, -0.12f, 0.135f))
                b.Extrude(Shape2D.Star(6, 0.06f, 0.022f), 0f, 0.012f);
            return CockpitTub(b, p, 0.14f, 0.15f, 0.112f);
        }

        // ---- 8. Phoenix Rider: flame wings --------------------------------------------------------------

        private static Mount AcPhoenixRider(MeshBuilder b, Pal p)
        {
            uint tip = Tint.Glow(p.S, 200);
            // Bird body, neck and head.
            int v0 = b.VertexCount;
            b.Colour = p.P;
            b.LoftY(14, Cap.Round, Cap.Round,
                S(0f, -0.34f, 0.02f, 0.09f, 0.08f), S(0f, -0.14f, 0.03f, 0.17f, 0.14f), S(0f, 0.12f, 0.03f, 0.165f, 0.135f), S(0f, 0.3f, 0.04f, 0.085f, 0.085f),
                S(0f, 0.4f, 0.06f, 0.092f, 0.092f), S(0f, 0.47f, 0.055f, 0.06f, 0.06f));
            b.Paint(v0, (q, c) => q.Z < -0.03f ? Tint.Mix(c, p.S, 0.7f) : c);
            b.Colour = p.S;
            b.Cyl(P3(0f, 0.48f, 0.05f), P3(0f, 0.64f, 0.015f), 0.048f, 0f, 8, Cap.None, Cap.None);
            b.Sym(() =>
            {
                b.Colour = p.G;
                b.Ball(0.07f, 0.41f, 0.1f, 0.024f, 6, 3);
            });
            // Crest.
            Flame(b, P3(0f, 0.42f, 0.13f), P3(0f, 0.26f, 0.27f), 0.07f, Tint.Matte(p.P), Tint.Matte(p.S), V3.UnitX);
            Flame(b, P3(0f, 0.36f, 0.12f), P3(0f, 0.17f, 0.2f), 0.06f, Tint.Matte(p.P), Tint.Matte(p.S), V3.UnitX);

            b.Sym(() =>
            {
                // Four flame feathers per wing, cooling from the shell colour to a glowing tip.
                b.Colour = p.PD;
                b.Capsule(P3(0.1f, 0.06f, 0.04f), P3(0.4f, 0.03f, 0.05f), 0.055f, 0.035f, 8);
                float[] ang = { -4f, -26f, -48f, -70f };
                float[] len = { 0.56f, 0.52f, 0.42f, 0.3f };
                for (int i = 0; i < 4; i++)
                {
                    float a = ang[i] * MathX.Deg2Rad;
                    V3 root = P3(0.12f + 0.05f * (3 - i), 0.03f, 0.02f + 0.006f * i);
                    V3 end = P3(0.1f + MathF.Cos(a) * len[i], 0.04f + MathF.Sin(a) * len[i], 0.03f);
                    b.Colour = p.P;
                    b.Gradient(tip);
                    b.Blade(root, end, V3.UnitZ, 0.17f - 0.012f * i, 0.03f, 4, 6, 0.6f, 0.04f);
                }
                // Tail plumes.
                b.Colour = p.P;
                b.Gradient(tip);
                b.Blade(P3(0.04f, -0.26f, 0.02f), P3(0.2f, -0.64f, 0.03f), V3.UnitZ, 0.12f, 0.026f, 4, 6, 0.6f, 0.05f);
                Engine(b, 0.075f, -0.01f, -0.2f, -0.4f, 0.06f, p.PD, p.G, false);
            });
            b.Colour = p.P;
            b.Gradient(tip);
            b.Blade(P3(0f, -0.28f, 0.03f), P3(0f, -0.67f, 0.05f), V3.UnitZ, 0.13f, 0.028f, 4, 6, 0.6f, 0.05f);
            return CockpitTub(b, p, 0.03f, 0.145f, 0.112f);
        }

        // ---- 9. Nebula Voyager: bends space itself -----------------------------------------------------

        private static Mount AcNebulaVoyager(MeshBuilder b, Pal p)
        {
            b.Colour = p.P;
            b.LoftY(14, Cap.Round, Cap.Round,
                S(0f, -0.34f, 0.03f, 0.11f, 0.1f), S(0f, -0.16f, 0.04f, 0.17f, 0.145f, 2.3f), S(0f, 0.1f, 0.04f, 0.18f, 0.15f, 2.3f), S(0f, 0.28f, 0.03f, 0.13f, 0.11f));
            Hoop(b, -0.2f, -0.14f, 0.04f, 0.172f, 0.147f, 2.3f, p.S);

            // Gravity ring.
            using (b.At(0f, -0.1f, 0.03f))
            {
                b.RotX(8f);
                b.Colour = p.S;
                b.Torus(0f, 0f, 0f, 0.44f, 0.042f, 28, 6, 'Z', 0.03f);
                b.Colour = p.PD;
                b.Radial(4, i => b.Capsule(P3(0.14f, 0f, 0f), P3(0.42f, 0f, 0f), 0.03f, 0.022f, 6), 45f);
                b.Colour = p.G;
                b.Radial(6, i => b.Ball(0.44f, 0f, 0.028f, 0.034f, 6, 3), 30f);
            }
            b.Sym(() =>
            {
                // Tuning-fork prongs holding a captive singularity.
                b.Colour = p.P;
                b.Tube(new[] { P3(0.1f, 0.18f, 0.03f), P3(0.17f, 0.34f, 0.03f), P3(0.15f, 0.56f, 0.03f) }, 0.055f, 0.03f, 8, Cap.None, Cap.Round, 2);
                b.Colour = p.G;
                b.Ball(0.147f, 0.6f, 0.03f, 0.03f, 6, 3);
                b.Colour = p.S;
                b.Torus(0.166f, 0.36f, 0.03f, 0.05f, 0.014f, 8, 4, 'Y');
                Engine(b, 0.09f, 0.02f, -0.26f, -0.5f, 0.07f, p.S, p.G, false);
            });
            b.Colour = 0x16122B;
            b.Ball(0f, 0.47f, 0.03f, 0.062f, 10, 6);
            b.Colour = p.G;
            using (b.At(0f, 0.47f, 0.03f))
            {
                b.RotX(20f);
                b.Torus(0f, 0f, 0f, 0.092f, 0.013f, 14, 4, 'Z', 0.008f);
            }
            return CockpitTub(b, p, 0.04f, 0.16f, 0.115f);
        }

        // ---- 10. Forest Spirit: leaf and light ----------------------------------------------------------

        private static void BigLeaf(MeshBuilder b, V3 a, V3 c, float width, uint leaf, uint rib, float curl)
        {
            b.Colour = Tint.Dark(leaf, 0.12f);
            b.Gradient(Tint.Light(leaf, 0.22f));
            b.Blade(a, c, V3.UnitZ, width, width * 0.14f, 5, 8, 0.72f, curl);
            b.Colour = rib;
            V3 lift = P3(0f, 0f, width * 0.075f);
            V3 d = c - a;
            b.Tube(new[] { a + lift, a + d * 0.5f + lift + P3(0f, 0f, curl * d.Length * 0.25f), c + P3(0f, 0f, curl * d.Length) }, width * 0.05f, width * 0.02f, 4, Cap.None, Cap.Point);
        }

        private static Mount AcForestSpirit(MeshBuilder b, Pal p)
        {
            // Acorn body in the pale secondary colour with a leafy cap.
            b.Colour = p.S;
            b.LoftY(14, Cap.Round, Cap.Round,
                S(0f, -0.4f, 0.02f, 0.07f, 0.065f), S(0f, -0.18f, 0.03f, 0.16f, 0.135f), S(0f, 0.12f, 0.035f, 0.175f, 0.145f, 2.3f), S(0f, 0.36f, 0.02f, 0.105f, 0.095f));
            Hoop(b, -0.24f, -0.02f, 0.032f, 0.172f, 0.146f, 2.2f, p.PD);
            b.Colour = p.PD;
            b.Ellipsoid(0f, 0.43f, 0.02f, 0.06f, 0.07f, 0.055f, 8, 4, 'Y');

            b.Sym(() =>
            {
                BigLeaf(b, P3(0.1f, 0.04f, 0.03f), P3(0.64f, -0.04f, 0.03f), 0.34f, p.P, p.S, 0.06f);
                BigLeaf(b, P3(0.08f, -0.16f, 0.025f), P3(0.44f, -0.5f, 0.025f), 0.22f, p.PL, p.S, 0.06f);
                // Twig antennae with glowing buds.
                b.Colour = Tint.WoodDark;
                b.Tube(new[] { P3(0.04f, 0.4f, 0.04f), P3(0.09f, 0.52f, 0.07f), P3(0.16f, 0.6f, 0.08f) }, 0.014f, 0.01f, 4, Cap.None, Cap.None, 2);
                b.Colour = p.G;
                b.Ball(0.165f, 0.61f, 0.08f, 0.03f, 6, 3);
                // Seed pods.
                b.Colour = p.G;
                b.Ellipsoid(0.24f, 0.13f, 0.045f, 0.032f, 0.05f, 0.03f, 6, 3);
                b.Ellipsoid(0.36f, 0.11f, 0.045f, 0.028f, 0.044f, 0.027f, 6, 3);
                Engine(b, 0.075f, 0.01f, -0.3f, -0.5f, 0.06f, p.PD, p.G, false);
                Leaf(b, P3(0.03f, -0.4f, 0.05f), P3(0.16f, -0.62f, 0.14f), 0.1f, p.P, 0.1f);
            });
            return CockpitTub(b, p, 0.08f, 0.155f, 0.115f);
        }

        // ---- 11. Dream Weaver: a crescent moon and a cloud ---------------------------------------------

        private static Mount AcDreamWeaver(MeshBuilder b, Pal p)
        {
            // Crescent-moon wing, horns forward.
            b.Colour = p.S;
            using (b.At(0f, 0.02f, 0f, 90f))
                b.Extrude(Shape2D.Crescent(0.56f, 0.42f, 12), -0.045f, 0.045f, 0.12f, 0.03f, true, true);
            // Cloud pod.
            b.Colour = p.P;
            b.Ellipsoid(0f, -0.06f, 0.05f, 0.2f, 0.25f, 0.16f, 14, 7);
            b.Ellipsoid(0f, 0.2f, 0.03f, 0.14f, 0.16f, 0.12f, 10, 5);
            b.Sym(() =>
            {
                b.Colour = p.P;
                b.Ellipsoid(0.17f, -0.2f, 0.03f, 0.13f, 0.14f, 0.11f, 10, 5);
                b.Colour = p.PL;
                b.Ellipsoid(0.2f, 0.02f, 0.03f, 0.1f, 0.12f, 0.09f, 8, 4);
                // Stars on the horns.
                StarShape(b, 0.415f, 0.5f, 0.02f, 0.075f, 0.02f, p.G, 5, -20f);
                Engine(b, 0.1f, 0f, -0.28f, -0.5f, 0.065f, p.S, p.G, false);
            });
            // Night-cap tail with a dangling star.
            b.Colour = p.P;
            b.Tube(new[] { P3(0f, -0.26f, 0.1f), P3(0f, -0.44f, 0.2f), P3(0.05f, -0.56f, 0.2f), P3(0.09f, -0.6f, 0.1f) }, 0.07f, 0.018f, 8, Cap.None, Cap.Round, 2);
            StarShape(b, 0.095f, -0.6f, 0.05f, 0.06f, 0.016f, p.G, 5, 15f);
            return CockpitTub(b, p, 0.0f, 0.195f, 0.118f);
        }

        // ---- 12. Solar Emperor: the golden flagship ------------------------------------------------------

        private static Mount AcSolarEmperor(MeshBuilder b, Pal p)
        {
            int v0 = b.VertexCount;
            b.Colour = p.P;
            b.LoftY(16, Cap.Round, Cap.Round,
                S(0f, -0.38f, 0.03f, 0.15f, 0.12f), S(0f, -0.14f, 0.05f, 0.24f, 0.18f, 2.5f), S(0f, 0.14f, 0.04f, 0.2f, 0.16f, 2.5f), S(0f, 0.36f, 0.02f, 0.12f, 0.11f));
            b.Paint(v0, (q, c) => q.Z < -0.03f ? Tint.Mix(c, p.S, 0.8f) : c);

            // Sunburst crown of rays round the stern.
            for (int i = 0; i < 9; i++)
            {
                float deg = 180f + 16f + (328f - 180f) * i / 8f - 8f;
                float a = deg * MathX.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a);
                float len = (i & 1) == 0 ? 0.33f : 0.25f;
                V3 root = P3(c * 0.2f, -0.1f + s * 0.2f, 0.02f), end = P3(c * (0.26f + len), -0.1f + s * (0.26f + len), 0.03f);
                b.Colour = p.S;
                b.Gradient(Tint.Glow(p.G, (i & 1) == 0 ? 190 : 110));
                b.Blade(root, end, V3.UnitZ, (i & 1) == 0 ? 0.13f : 0.1f, 0.036f, 3, 6, 0.5f);
            }
            b.Colour = p.PD;
            b.Torus(0f, -0.1f, 0.03f, 0.275f, 0.035f, 20, 5, 'Z', 0.03f);

            // The lance.
            b.Colour = p.S;
            b.Cyl(P3(0f, 0.36f, 0.02f), P3(0f, 0.6f, 0.02f), 0.05f, 0.04f, 8, Cap.None, Cap.Flat);
            b.Colour = p.P;
            b.Torus(0f, 0.46f, 0.02f, 0.05f, 0.018f, 8, 4, 'Y');
            b.Torus(0f, 0.56f, 0.02f, 0.044f, 0.016f, 8, 4, 'Y');
            b.Colour = p.G;
            b.Spike(P3(0f, 0.59f, 0.02f), P3(0f, 0.69f, 0.02f), 0.034f, 6, 0.3f, 0.8f);

            b.Sym(() =>
            {
                // Pauldrons with side lamps.
                b.Colour = p.S;
                b.RBox(0.27f, 0.14f, 0.05f, 0.085f, 0.13f, 0.07f, 0.06f, 3, 2);
                b.Colour = p.P;
                b.RBox(0.3f, 0.14f, 0.095f, 0.05f, 0.09f, 0.04f, 0.03f, 2, 1);
                Barrel(b, 0.3f, 0.03f, 0.2f, 0.36f, 0.032f, p.Metal, p.G);
                Engine(b, 0.16f, 0.02f, -0.3f, -0.54f, 0.075f, p.S, p.G, false);
            });
            Engine(b, 0f, 0.045f, -0.3f, -0.58f, 0.09f, p.S, p.G, false);
            Mount m = CockpitTub(b, p, 0.04f, 0.2f, 0.125f, true, false);
            // A throne back shaped like a small crown.
            b.Colour = p.S;
            b.RBox(0f, -0.165f, 0.28f, 0.085f, 0.03f, 0.075f, 0.025f, 2, 1);
            b.Colour = p.G;
            for (int i = -1; i <= 1; i++) b.Spike(P3(0.055f * i, -0.165f, 0.34f), P3(0.07f * i, -0.175f, i == 0 ? 0.44f : 0.41f), 0.026f, 4, 0.3f, 0.85f);
            return m;
        }
    }
}
