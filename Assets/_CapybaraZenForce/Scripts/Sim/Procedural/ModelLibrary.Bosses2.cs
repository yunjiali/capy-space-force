using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  World 7 — Sky Temple
        // =========================================================================================

        private static void FeatherWing(MeshBuilder b, V3 shoulder, float span, int feathers, uint bone, uint near, uint far, float sweep = 1f)
        {
            V3 elbow = shoulder + P3(span * 0.45f, 0.24f, 0.12f), wrist = shoulder + P3(span, 0.02f, 0.04f);
            b.Colour = bone;
            b.Tube(new[] { shoulder, elbow, wrist }, 0.13f, 0.06f, 8, Cap.Round, Cap.Round, 2);
            for (int i = 0; i < feathers; i++)
            {
                float t = i / (float)(feathers - 1), ang = (20f - 100f * t * sweep) * MathX.Deg2Rad, len = span * 0.62f * (1f - 0.3f * t);
                V3 root = V3.Lerp(wrist, shoulder + P3(0.06f, -0.04f, -0.02f), t);
                b.Colour = near;
                b.Gradient(far);
                b.Blade(root, root + P3(MathF.Cos(ang) * len * 0.55f, MathF.Sin(ang) * len - len * 0.25f, 0f), V3.UnitZ, span * 0.26f, 0.05f, 4, 6, 0.62f, 0.05f);
            }
        }

        private static void BsGriffin(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Main;
            x.Cracks = false;
            uint cream = Tint.Mix(x.Main, Tint.White, 0.7f);
            // Lion hindquarters and tail.
            b.Colour = x.Main;
            b.LoftY(14, Cap.Round, Cap.Round, S(0f, -0.86f, 0.16f, 0.3f, 0.24f), S(0f, -0.4f, 0.2f, 0.46f, 0.32f), S(0f, 0.2f, 0.24f, 0.5f, 0.36f), S(0f, 0.6f, 0.2f, 0.4f, 0.3f));
            b.Sym(() =>
            {
                b.Colour = x.Main;
                b.Ellipsoid(0.42f, -0.6f, 0.12f, 0.24f, 0.32f, 0.22f, 8, 5);
                b.Colour = x.Dark;
                b.Ellipsoid(0.5f, -0.9f, 0.02f, 0.14f, 0.18f, 0.09f, 7, 3);
            });
            b.Colour = x.Main;
            b.Tube(new[] { P3(0f, -0.86f, 0.2f), P3(0.3f, -1.16f, 0.3f), P3(0.6f, -1.2f, 0.5f), P3(0.66f, -1.0f, 0.66f) }, 0.07f, 0.05f, 6, Cap.None, Cap.Round, 2);
            b.Colour = x.Accent;
            b.Ellipsoid(0.68f, -0.94f, 0.74f, 0.12f, 0.14f, 0.14f, 7, 4);
            // Wings.
            b.Sym(() => FeatherWing(b, P3(0.3f, 0.06f, 0.44f), 1.06f, 7, x.Main, x.Accent, x.Phase > 0 ? Tint.Glow(x.Glow, 150) : x.AccLight));
            // Feather mane and eagle head.
            using (b.At(0f, 0.3f, 0.5f))
            {
                b.Radial(10, i =>
                {
                    b.Colour = (i & 1) == 0 ? cream : x.AccLight;
                    b.Blade(P3(0f, 0.2f, 0f), P3(0f, 0.56f, -0.12f), V3.UnitZ, 0.22f, 0.05f, 3, 5, 0.6f, 0.1f);
                });
            }
            b.Colour = cream;
            b.Ball(0f, 0.34f, 0.84f, 0.32f, 14, 8);
            b.Colour = Tint.Gold;
            b.LoftY(8, Cap.None, Cap.Point, S(0f, 0.58f, 0.82f, 0.14f, 0.13f), S(0f, 0.8f, 0.74f, 0.1f, 0.1f), S(0f, 0.96f, 0.58f, 0.02f, 0.03f));
            b.Sym(() =>
            {
                b.Colour = x.Accent;
                b.Blade(P3(0.16f, 0.2f, 1.06f), P3(0.34f, -0.06f, 1.36f), V3.UnitY, 0.14f, 0.04f, 3, 4);
            });
            BEyes(b, x, 0.17f, 0.52f, 0.96f, 0.075f);
            if (x.Phase > 0)
            {
                // Thunderhead: storm clouds and lightning ride on its wings.
                b.Sym(() =>
                {
                    b.Colour = Tint.Mix(x.Accent, 0x8E9AB8, 0.5f);
                    b.Ball(0.9f, -0.2f, 0.62f, 0.2f, 7, 4);
                    b.Ball(1.08f, -0.12f, 0.6f, 0.15f, 6, 4);
                    b.Ball(0.74f, -0.12f, 0.6f, 0.15f, 6, 4);
                    b.Colour = x.Lit;
                    using (b.At(0.9f, -0.34f, 0.46f))
                    {
                        b.RotX(60f);
                        b.Extrude(Shape2D.Bolt(0.2f, 0.5f), -0.02f, 0.02f);
                    }
                });
            }
        }

        private static void BsGuardian(MeshBuilder b, Bx x)
        {
            bool judgement = x.FormIs("final_judgement") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.Tether;
            x.Cracks = false;
            uint gold = Tint.Luma(x.Accent) > 0.25f ? x.Accent : Tint.Gold;
            // Robed base with gilded hems.
            b.Colour = x.Main;
            b.Gradient(x.Light);
            b.LatheZ(0f, -0.1f, 22, Cap.Flat, Cap.None, -0.12f, 1.0f, 0.1f, 0.92f, 0.4f, 0.66f, 0.62f, 0.44f);
            b.Colour = gold;
            b.Torus(0f, -0.1f, -0.06f, 1.0f, 0.06f, 22, 4);
            b.Torus(0f, -0.1f, 0.4f, 0.67f, 0.045f, 18, 4);
            using (b.At(0f, -0.1f, 0f))
                b.Radial(8, i => b.Capsule(P3(0f, 0.96f, 0f), P3(0f, 0.68f, 0.38f), 0.03f, 0.03f, 4), 22.5f);
            // Pauldrons and head.
            b.Sym(() =>
            {
                b.Colour = gold;
                b.Ellipsoid(0.66f, -0.06f, 0.56f, 0.32f, 0.3f, 0.22f, 10, 5);
                b.Colour = x.Light;
                b.Ball(0.66f, -0.06f, 0.7f, 0.12f, 7, 4);
                // Folded stone wings; they open for the final judgement.
                for (int i = 0; i < 3; i++)
                {
                    float open = judgement ? 1f : 0.45f;
                    b.Colour = i == 1 ? x.Light : x.Main;
                    b.Blade(P3(0.4f, -0.4f, 0.5f), P3(0.4f + (0.5f + 0.24f * i) * open + 0.2f, -0.66f - 0.28f * i, 0.56f + 0.2f * (2 - i) * open), V3.UnitZ, 0.34f, 0.07f, 4, 6, 0.6f);
                }
            });
            b.Colour = x.Light;
            b.Ellipsoid(0f, 0.0f, 0.9f, 0.3f, 0.3f, 0.34f, 14, 8);
            // A serene mask with one glowing slit — pompous rather than fierce.
            b.Colour = gold;
            b.Ellipsoid(0f, 0.2f, 0.9f, 0.24f, 0.14f, 0.28f, 10, 5);
            b.Colour = x.Lit;
            b.RBox(0f, 0.34f, 0.96f, 0.16f, 0.03f, 0.03f + 0.02f * x.Rage, 0.02f, 1, 1);
            // Mitre.
            b.Colour = x.Main;
            b.LatheZ(0f, -0.04f, 10, Cap.None, Cap.Point, 1.14f, 0.26f, 1.4f, 0.2f, 1.62f, 0.02f);
            b.Colour = gold;
            b.Torus(0f, -0.04f, 1.16f, 0.27f, 0.04f, 12, 4);
            // Halos: one, two, then three.
            int halos = 1 + x.Phase;
            if (halos > 3) halos = 3;
            for (int i = 0; i < halos; i++)
            {
                using (b.At(0f, -0.16f, 0.96f + 0.04f * i))
                {
                    b.RotX(i == 0 ? 0f : (i == 1 ? 24f : -24f));
                    b.RotY(i == 2 ? 20f : 0f);
                    b.Colour = Tint.Glow(i == 0 ? gold : x.Glow, 220);
                    b.Torus(0f, 0f, 0f, 0.58f + 0.2f * i, 0.035f, 22, 4);
                    if (i > 0)
                    {
                        b.Colour = x.Lit;
                        b.Radial(4, k => b.Ball(0f, 0.58f + 0.2f * i, 0f, 0.06f, 5, 3), 45f * i);
                    }
                }
            }
        }

        // =========================================================================================
        //  World 8 — Cyber City
        // =========================================================================================

        private static void BsEnforcer(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = x.Dark;
            uint white = Tint.Luma(x.Accent) > 0.5f ? x.Accent : Tint.White;
            uint red = Tint.Glow(0xFF3D3D, 230), blue = Tint.Glow(0x3D8BFF, 230);
            if (x.FormIs("pursuit_cruiser"))
            {
                // A pursuit cruiser: long, low and very official.
                b.Colour = x.Main;
                b.LoftY(14, Cap.Round, Cap.Round, S(0f, -1.3f, 0.12f, 0.5f, 0.2f, 3f), S(0f, -0.6f, 0.16f, 0.6f, 0.26f, 3f), S(0f, 0.5f, 0.16f, 0.6f, 0.26f, 3f), S(0f, 1.3f, 0.1f, 0.46f, 0.18f, 3f));
                b.Colour = white;
                b.RBox(0f, -0.1f, 0.3f, 0.62f, 0.42f, 0.14f, 0.08f, 2, 1);
                b.Colour = Tint.Glow(0x9FE8FF, 80);
                b.RBox(0f, -0.1f, 0.46f, 0.46f, 0.5f, 0.14f, 0.1f, 2, 1);
                b.Sym(() =>
                {
                    b.Colour = Tint.Gunmetal;
                    for (int i = 0; i < 2; i++) b.Cyl(P3(0.56f, -0.8f + 1.6f * i, 0.02f), P3(0.74f, -0.8f + 1.6f * i, 0.02f), 0.24f, 0.24f, 10, Cap.Flat, Cap.Flat);
                    b.Colour = x.Lit;
                    b.Ellipsoid(0.34f, 1.36f, 0.12f, 0.12f, 0.05f, 0.07f, 6, 3);
                    b.Colour = red;
                    b.RBox(0.3f, -1.38f, 0.14f, 0.14f, 0.03f, 0.05f, 0.02f, 1, 1);
                });
                b.Colour = Tint.Gunmetal;
                b.RBox(0f, -0.1f, 0.62f, 0.36f, 0.07f, 0.04f, 0.03f, 1, 1);
                b.Colour = red;
                b.RBox(-0.2f, -0.1f, 0.68f, 0.14f, 0.06f, 0.05f, 0.03f, 1, 1);
                b.Colour = blue;
                b.RBox(0.2f, -0.1f, 0.68f, 0.14f, 0.06f, 0.05f, 0.03f, 1, 1);
                BEyes(b, x, 0.2f, 0.4f, 0.5f, 0.08f);
                StarShape(b, 0f, 0.86f, 0.3f, 0.16f, 0.02f, Tint.Gold);
                return;
            }
            bool riot = x.FormIs("riot_walker") || (x.Form.Length == 0 && x.Final);
            // Torso.
            b.Colour = x.Main;
            b.RBox(0f, -0.1f, 0.26f, riot ? 0.92f : 0.76f, 0.6f, 0.4f, 0.2f, 3, 2);
            b.Colour = white;
            b.RBox(0f, 0.34f, 0.3f, 0.46f, 0.2f, 0.26f, 0.1f, 2, 1);
            StarShape(b, 0.26f, 0.46f, 0.58f, 0.12f, 0.02f, Tint.Gold);
            // Head: helmet, visor and a peaked cap.
            b.Colour = white;
            b.Dome(0f, -0.06f, 0.64f, 0.36f, 0.36f, 0.34f, 14, 5, 'Z', Cap.None);
            b.Colour = Tint.Ink;
            b.LoftY(10, Cap.Flat, Cap.Round, S(0f, 0.14f, 0.76f, 0.28f, 0.09f, 3f), S(0f, 0.32f, 0.72f, 0.24f, 0.08f, 3f));
            BEyes(b, x, 0.12f, 0.33f, 0.75f, 0.06f);
            b.Colour = x.Main;
            b.LatheZ(0f, -0.08f, 14, Cap.None, Cap.Flat, 0.92f, 0.38f, 0.98f, 0.4f, 1.1f, 0.34f);
            b.Colour = Tint.Ink;
            b.Ellipsoid(0f, 0.22f, 0.92f, 0.3f, 0.24f, 0.03f, 10, 2);
            b.Colour = Tint.Gold;
            b.Ball(0f, 0.3f, 1.02f, 0.06f, 5, 3);
            // Shoulders with warning lights.
            b.Sym(() =>
            {
                b.Colour = x.Dark;
                b.RBox(riot ? 1.02f : 0.88f, -0.1f, 0.44f, 0.26f, 0.34f, 0.22f, 0.1f, 2, 1);
            });
            b.Colour = red;
            b.Dome(-(riot ? 1.02f : 0.88f), -0.1f, 0.66f, 0.12f, 0.12f, 0.12f, 7, 3);
            b.Colour = blue;
            b.Dome(riot ? 1.02f : 0.88f, -0.1f, 0.66f, 0.12f, 0.12f, 0.12f, 7, 3);
            // Backpack mast for the siren.
            b.Colour = x.Dark;
            b.RBox(0f, -0.8f, 0.3f, 0.36f, 0.3f, 0.24f, 0.1f, 2, 1);
            if (riot)
            {
                // Riot Mode: great stomping feet and a pair of shields.
                b.Sym(() =>
                {
                    b.Colour = x.Dark;
                    b.Capsule(P3(0.7f, 0.1f, 0.2f), P3(0.94f, 0.7f, 0.1f), 0.22f, 0.2f, 8);
                    b.Colour = x.Main;
                    b.RBox(0.96f, 0.86f, 0.04f, 0.3f, 0.3f, 0.2f, 0.12f, 2, 2);
                    b.Colour = Tint.Glow(x.Glow, 120);
                    using (b.At(1.2f, 0.4f, 0.4f))
                    {
                        b.RotZ(-28f);
                        b.RotX(-20f);
                        b.RBox(0f, 0f, 0f, 0.05f, 0.4f, 0.32f, 0.04f, 1, 1);
                    }
                });
            }
            else
            {
                // Patrol Mode: arms folded behind a regulation baton.
                b.Sym(() =>
                {
                    b.Colour = x.Main;
                    b.Capsule(P3(0.86f, 0f, 0.3f), P3(0.6f, 0.62f, 0.2f), 0.16f, 0.14f, 8);
                    b.Colour = white;
                    b.Ball(0.56f, 0.7f, 0.2f, 0.16f, 8, 5);
                });
            }
        }

        private static void BsMainframe(MeshBuilder b, Bx x)
        {
            bool overload = x.FormIs("overload_core") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.Girder;
            x.LinkColour = x.Dark;
            uint neon = Tint.Glow(x.Accent, 230);
            // Platform with a neon edge.
            b.Colour = x.Dark;
            b.Extrude(Shape2D.Polygon(8, 1.34f, 22.5f), -0.12f, 0.08f, 0.08f, 0.04f);
            b.Colour = neon;
            using (b.At(0f, 0f, 0.09f)) b.Extrude(Shape2D.Polygon(8, 1.16f, 22.5f), 0f, 0.015f);
            b.Colour = x.Main;
            using (b.At(0f, 0f, 0.1f)) b.Extrude(Shape2D.Polygon(8, 1.1f, 22.5f), 0f, 0.03f);
            // Server tower. When it overloads, the casing splits round the core.
            float gap = overload ? 0.3f : 0f;
            b.Sym(() =>
            {
                using (b.At(gap, -0.16f, 0.14f))
                {
                    if (overload) b.RotY(16f);
                    b.Colour = x.Main;
                    b.RBox(0.28f, 0f, 0.46f, 0.28f, 0.5f, 0.46f, 0.08f, 2, 1);
                    b.Colour = x.AccDark;
                    for (int i = 0; i < 4; i++) b.Box(0.3f, 0.51f, 0.2f + 0.18f * i, 0.2f, 0.01f, 0.05f);
                    for (int i = 0; i < 4; i++)
                    {
                        b.Colour = (i + x.Phase) % 2 == 0 ? neon : x.Lit;
                        b.Box(0.44f, 0.52f, 0.2f + 0.18f * i, 0.03f, 0.012f, 0.03f);
                        b.Box(0.3f, -0.1f + 0.14f * i, 0.925f, 0.14f, 0.035f, 0.012f);
                    }
                }
                // Cables.
                b.Colour = x.AccDark;
                b.Tube(new[] { P3(0.5f, -0.5f, 0.5f), P3(0.86f, -0.7f, 0.5f), P3(1.0f, -0.74f, 0.12f) }, 0.05f, 0.05f, 6, Cap.None, Cap.None, 2);
                b.Tube(new[] { P3(0.56f, 0.1f, 0.4f), P3(0.94f, 0.06f, 0.44f), P3(1.06f, 0.1f, 0.12f) }, 0.04f, 0.04f, 6, Cap.None, Cap.None, 2);
                // Antenna spires.
                b.Colour = Tint.Steel;
                b.Cyl(P3(0.44f + gap, -0.56f, 1.04f), P3(0.5f + gap, -0.62f, 1.5f), 0.025f, 0.015f, 4, Cap.None, Cap.None);
                b.Colour = x.Lit;
                b.Ball(0.5f + gap, -0.62f, 1.52f, 0.05f, 5, 3);
            });
            if (overload)
            {
                b.Colour = x.Lit;
                b.Ball(0f, -0.16f, 0.66f, 0.36f, 14, 8);
                b.Colour = neon;
                b.Torus(0f, -0.16f, 0.66f, 0.46f, 0.03f, 16, 4, 'Y');
                b.Radial(5, i =>
                {
                    b.Colour = x.Lit;
                    using (b.At(0f, 0.5f, 1.0f))
                    {
                        b.RotX(60f);
                        b.Extrude(Shape2D.Bolt(0.14f, 0.36f), -0.015f, 0.015f);
                    }
                }, 36f);
            }
            // The face: a tilted monitor with a scowl.
            using (b.At(0f, 0.3f, overload ? 1.18f : 0.98f))
            {
                b.RotX(-38f);
                b.Colour = x.Dark;
                b.RBox(0f, 0f, 0f, 0.5f, 0.07f, 0.32f, 0.06f, 2, 1);
                b.Colour = Tint.Glow(overload ? 0xFF4D5E : x.Accent, 150);
                b.RBox(0f, 0.06f, 0f, 0.43f, 0.02f, 0.25f, 0.03f, 1, 1);
                b.Colour = Tint.Ink;
                b.Sym(() =>
                {
                    using (b.At(0.2f, 0.085f, 0.06f))
                    {
                        b.RotY(overload ? -28f : -16f);
                        b.Box(0f, 0f, 0f, 0.11f, 0.01f, 0.05f);
                    }
                });
                b.Box(0f, 0.085f, -0.12f, 0.16f, 0.01f, 0.02f);
                b.Sym(() => b.Box(0.19f, 0.085f, -0.15f, 0.02f, 0.01f, 0.04f));
            }
            b.Colour = x.Dark;
            b.Cyl(P3(0f, 0.1f, 0.9f), P3(0f, 0.26f, overload ? 1.14f : 0.96f), 0.06f, 0.05f, 6, Cap.None, Cap.None);
            if (x.Phase > 0 && !overload)
            {
                // Drone Network: docked helper drones.
                b.Radial(4, i =>
                {
                    b.Colour = x.Main;
                    b.Ellipsoid(0f, 1.02f, 0.26f, 0.14f, 0.14f, 0.1f, 8, 4);
                    b.Colour = x.Lit;
                    b.Ball(0f, 1.1f, 0.3f, 0.05f, 5, 3);
                }, 45f);
            }
        }

        // =========================================================================================
        //  World 9 — Asteroid Frontier
        // =========================================================================================

        private static void BsAsteroid(MeshBuilder b, Bx x)
        {
            bool cracked = x.FormIs("cracked_crust") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.Tether;
            int v0 = b.VertexCount;
            Rock(b, 0f, -0.08f, 0.2f, 1.22f, 1.12f, 0.72f, x.Main, x.Seed, 0.13f, 18, 9);
            b.Paint(v0, (p, c) =>
            {
                float k = Hashing.Noise(p.X * 1.7f, p.Y * 1.7f, p.Z * 1.7f, x.Seed + 4u);
                if (cracked && k > 0.62f) return Tint.Glow(x.Glow, 200);
                return k < 0.36f ? x.Accent : c;
            });
            // Craters.
            for (int i = 0; i < 4; i++)
            {
                float a = 2.6f + i * 1.3f, r = 0.5f + 0.2f * Rand(x.Seed, i);
                float cx = MathF.Cos(a) * r, cy = MathF.Sin(a) * r - 0.2f;
                b.Colour = x.AccDark;
                b.Ellipsoid(cx, cy, 0.24f + 0.7f * MathF.Sqrt(MathF.Max(0.05f, 1f - (cx * cx) / 1.5f - (cy * cy) / 1.25f)), 0.17f, 0.17f, 0.04f, 8, 2);
            }
            // A craggy brow and deep-set eyes.
            b.Sym(() =>
            {
                b.Colour = x.AccDark;
                b.Ellipsoid(0.34f, 0.6f, 0.72f, 0.2f, 0.14f, 0.12f, 8, 3);
                Rock(b, 0.36f, 0.5f, 0.92f, 0.28f, 0.15f, 0.1f, Tint.Dark(x.Main, 0.2f), x.Seed + 8u, 0.2f, 6, 3);
            });
            BEyes(b, x, 0.34f, 0.74f, 0.72f, 0.15f);
            b.Colour = x.AccDark;
            b.Tube(new[] { P3(-0.34f, 0.98f, 0.4f), P3(-0.1f, 1.03f, 0.47f), P3(0.1f, 0.99f, 0.43f), P3(0.34f, 1.01f, 0.38f) }, 0.055f, 0.055f, 5, Cap.Point, Cap.Point);
            // Crystals: a few at first, a forest of them once the crust cracks.
            int clusters = 3 + 2 * x.Phase + (cracked ? 2 : 0);
            for (int i = 0; i < clusters; i++)
            {
                float a = 3.4f + i * 2.4f, r = 0.5f + 0.45f * Rand(x.Seed, 30 + i);
                float cx = MathF.Cos(a) * r, cy = MathF.Sin(a) * r * 0.9f - 0.3f;
                float cz = 0.2f + 0.66f * MathF.Sqrt(MathF.Max(0.05f, 1f - (cx * cx) / 1.5f - (cy * cy) / 1.25f));
                for (int k = 0; k < 3; k++)
                {
                    b.Colour = Tint.Glow(k == 1 ? Tint.Light(x.Glow, 0.4f) : x.Glow, 190);
                    b.Spike(P3(cx + 0.07f * (k - 1), cy, cz - 0.05f), P3(cx + 0.16f * (k - 1), cy - 0.05f, cz + 0.3f - 0.08f * MathF.Abs(k - 1)), 0.08f, 5);
                }
            }
            // Its own little moons.
            for (int i = 0; i < 3; i++)
            {
                float a = 2.2f + i * 1.0f + 0.4f * x.Phase;
                Rock(b, MathF.Cos(a) * 1.36f, MathF.Sin(a) * 1.3f, 0.3f + 0.1f * i, 0.13f, 0.12f, 0.11f, x.Accent, x.Seed + 20u + (uint)i, 0.25f, 6, 3);
            }
        }

        private static void BsStarship(MeshBuilder b, Bx x)
        {
            bool alert = x.FormIs("red_alert") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.Girder;
            x.LinkColour = x.Dark;
            uint lamp = alert ? Tint.Glow(0xFF3D3D, 255) : x.Lit;
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LoftY(16, Cap.Round, Cap.Round,
                S(0f, -1.28f, 0.12f, 0.44f, 0.2f, 3f), S(0f, -0.7f, 0.16f, 0.7f, 0.28f, 3f), S(0f, 0.2f, 0.16f, 0.64f, 0.28f, 3f), S(0f, 0.9f, 0.12f, 0.42f, 0.2f, 3f), S(0f, 1.34f, 0.08f, 0.2f, 0.12f, 2.4f));
            // Bolted together from a dozen wrecks: mismatched hull panels.
            uint patchA = Tint.Mix(x.Main, 0x8A6B52, 0.5f), patchB = Tint.Light(x.Main, 0.22f);
            b.Paint(v0, (p, c) =>
            {
                float k = Hashing.Lattice((int)MathF.Floor(p.X * 3.2f + 20f), (int)MathF.Floor(p.Y * 2.6f + 20f), 0, x.Seed);
                return k > 0.72f ? patchA : (k < 0.22f ? patchB : c);
            });
            // Bridge tower with lit windows.
            b.Colour = x.Light;
            b.RBox(0f, -0.62f, 0.5f, 0.3f, 0.26f, 0.22f, 0.08f, 2, 1);
            b.RBox(0f, -0.66f, 0.78f, 0.2f, 0.16f, 0.1f, 0.05f, 2, 1);
            b.Colour = lamp;
            b.RBox(0f, -0.36f, 0.56f, 0.22f, 0.02f, 0.05f, 0.02f, 1, 1);
            b.RBox(0f, -0.5f, 0.8f, 0.14f, 0.02f, 0.035f, 0.015f, 1, 1);
            // Pirate colours.
            b.Colour = Tint.Steel;
            b.Cyl(P3(0f, -0.9f, 0.4f), P3(0f, -1.0f, 1.26f), 0.03f, 0.02f, 5, Cap.None, Cap.Round);
            b.Colour = x.Accent;
            b.Extrude(new[] { 0.02f, -1.0f, 0.5f, -1.06f, 0.34f, -1.16f, 0.5f, -1.28f, 0.02f, -1.3f }, 1.0f, 1.03f);
            // Sponsons, deck guns and running lights.
            b.Sym(() =>
            {
                b.Colour = x.Dark;
                b.RBox(0.74f, -0.2f, 0.08f, 0.2f, 0.52f, 0.16f, 0.08f, 2, 1);
                b.Colour = x.Accent;
                b.RBox(0.86f, -0.2f, 0.12f, 0.09f, 0.4f, 0.05f, 0.03f, 1, 1);
                for (int i = 0; i < 2; i++)
                {
                    b.Colour = Tint.Gunmetal;
                    b.Dome(0.3f, 0.36f + 0.34f * i, 0.4f, 0.11f, 0.11f, 0.09f, 7, 3);
                    Barrel(b, 0.3f, 0.45f, 0.4f + 0.34f * i, 0.66f + 0.34f * i, 0.035f, Tint.Gunmetal, x.Glow);
                }
                for (int i = 0; i < 4; i++)
                {
                    b.Colour = lamp;
                    b.Ball(0.6f - 0.06f * i, -0.5f + 0.42f * i, 0.4f - 0.02f * i, 0.04f, 4, 3);
                }
                Engine(b, 0.3f, 0.14f, -1.1f, -1.44f, 0.16f, x.Dark, x.Glow, false);
            });
            b.Colour = x.Light;
            b.RBox(0f, 0.6f, 0.34f, 0.1f, 0.5f, 0.05f, 0.03f, 1, 1);
            if (x.Phase > 0)
            {
                // Launch bays open along the flanks.
                b.Sym(() =>
                {
                    b.Colour = Tint.Ink;
                    b.RBox(0.66f, 0.3f, 0.2f, 0.05f, 0.2f, 0.09f, 0.03f, 1, 1);
                    b.Colour = lamp;
                    b.Box(0.69f, 0.3f, 0.3f, 0.02f, 0.2f, 0.012f);
                });
            }
            if (alert)
            {
                b.Sym(() =>
                {
                    b.Colour = lamp;
                    b.Dome(0.24f, -0.62f, 0.72f, 0.07f, 0.07f, 0.07f, 6, 3);
                    Flame(b, P3(0.5f, -0.9f, 0.34f), P3(0.62f, -1.1f, 0.74f), 0.22f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                });
            }
        }

        // =========================================================================================
        //  World 10 — Gravity Galaxy
        // =========================================================================================

        private static void Portal(MeshBuilder b, float x, float y, float z, float r, uint rim, uint glow)
        {
            b.Colour = Tint.Glow(rim, 230);
            b.Torus(x, y, z, r, r * 0.14f, 18, 5, 'Z', r * 0.1f);
            b.Colour = 0x0B0718;
            b.Ellipsoid(x, y, z, r * 0.92f, r * 0.92f, r * 0.08f, 12, 2);
            b.Colour = Tint.Glow(glow, 255);
            List<V3> swirl = new List<V3>();
            int steps = b.Seg(10, 5);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = t * 7f;
                swirl.Add(P3(x + MathF.Cos(a) * r * 0.8f * (1f - t), y + MathF.Sin(a) * r * 0.8f * (1f - t), z + r * 0.1f));
            }
            b.Tube(swirl, r * 0.05f, r * 0.02f, 4, Cap.Point, Cap.Point);
        }

        private static void BsWormSerpent(MeshBuilder b, Bx x)
        {
            x.Link = Link.None;
            x.Cracks = false;
            // Every tail piece pokes out of a little wormhole of its own.
            for (int i = 0; i < x.M.Length; i++)
                if (!x.Weak[i]) Portal(b, x.M[i].X, x.M[i].Y, -0.04f, x.MR[i] * 1.35f, x.Accent, x.Glow);
            Portal(b, -0.92f, -0.86f, -0.02f, 0.44f, x.Accent, x.Glow);
            if (x.Phase > 0) Portal(b, 0.92f, -0.86f, -0.02f, 0.44f, x.Accent, x.Glow);
            // The body loops out of the big portal and round to the front.
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            List<V3> path = new List<V3> { P3(-0.92f, -0.86f, -0.1f), P3(-0.96f, -0.4f, 0.4f), P3(-0.56f, 0.16f, 0.36f), P3(0.1f, 0.02f, 0.3f), P3(0.6f, -0.36f, 0.32f), P3(0.4f, -0.84f, 0.4f), P3(-0.12f, -0.7f, 0.52f), P3(0f, -0.1f, 0.66f), P3(0f, 0.4f, 0.64f) };
            if (x.Phase > 0) path[0] = P3(0.92f, -0.86f, -0.1f);
            if (x.Phase > 0) { path[1] = P3(1.0f, -0.4f, 0.4f); path[2] = P3(0.6f, 0.2f, 0.36f); path[3] = P3(-0.1f, 0.02f, 0.3f); path[4] = P3(-0.62f, -0.36f, 0.32f); path[5] = P3(-0.4f, -0.84f, 0.4f); path[6] = P3(0.12f, -0.7f, 0.52f); }
            b.Tube(path, new[] { 0.22f, 0.24f, 0.26f, 0.27f, 0.27f, 0.26f, 0.25f, 0.25f, 0.24f }, 10, Cap.None, Cap.Round, 3);
            // Head.
            b.LoftY(14, Cap.Round, Cap.Round, S(0f, 0.3f, 0.64f, 0.3f, 0.24f), S(0f, 0.62f, 0.62f, 0.4f, 0.26f), S(0f, 0.96f, 0.54f, 0.32f, 0.18f, 2.6f), S(0f, 1.2f, 0.5f, 0.2f, 0.11f, 2.6f));
            // Star scales.
            b.Paint(v0, (p, c) =>
            {
                float k = Hashing.Noise(p.X * 7f, p.Y * 7f, p.Z * 7f, x.Seed);
                if (k > 0.78f) return Tint.Glow(x.Glow, 230);
                return p.Z < 0.2f && k < 0.5f ? Tint.Mix(c, x.Accent, 0.4f) : c;
            });
            b.Sym(() =>
            {
                // Fins like comet tails.
                for (int i = 0; i < 2 + x.Phase; i++)
                {
                    b.Colour = Tint.Glow(x.Accent, 120);
                    b.Blade(P3(0.3f, 0.5f - 0.1f * i, 0.66f), P3(0.72f + 0.1f * i, 0.26f - 0.24f * i, 0.8f + 0.1f * i), V3.UnitZ, 0.22f, 0.04f, 3, 5, 0.6f);
                }
            });
            BEyes(b, x, 0.3f, 0.68f, 0.84f, 0.09f);
        }

        private static void BsSingularity(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = x.Light;
            x.Cracks = false;
            uint metal = Tint.Light(x.Main, 0.16f);
            bool collapse = x.Final && x.Phases > 1;
            // The caged black hole.
            b.Colour = 0x06040C;
            b.Ball(0f, -0.1f, 0.4f, 0.4f, 16, 9);
            using (b.At(0f, -0.1f, 0.4f))
            {
                b.RotX(-18f);
                b.Colour = x.Lit;
                b.Torus(0f, 0f, 0f, 0.62f + 0.1f * x.Rage, 0.09f, 26, 5, 'Z', 0.03f);
                b.Colour = Tint.Glow(x.Accent, 220);
                b.Torus(0f, 0f, 0f, 0.8f + 0.14f * x.Rage, 0.05f, 26, 4, 'Z', 0.02f);
            }
            // Cage hoops: whole at first, broken arcs by the end.
            for (int i = 0; i < 3; i++)
            {
                V3 u = i == 0 ? V3.UnitX : (i == 1 ? P3(0.7f, 0.7f, 0f) : P3(-0.7f, 0.7f, 0f));
                b.Colour = metal;
                if (collapse) { ArcTube(b, P3(0f, -0.1f, 0.4f), u, V3.UnitZ, 0.98f, -10f + 30f * i, 70f + 20f * i, 0.06f, 0.06f, 8, 6); ArcTube(b, P3(0f, -0.1f, 0.4f), u, V3.UnitZ, 0.98f, 110f, 190f - 20f * i, 0.06f, 0.06f, 8, 6); }
                else ArcTube(b, P3(0f, -0.1f, 0.4f), u, V3.UnitZ, 0.98f, -14f, 194f, 0.06f, 0.06f, 16, 6);
            }
            // The colossus frame: a base ring, four pylons, shoulders and a small stern head.
            b.Colour = x.Main;
            b.Torus(0f, -0.1f, 0.02f, 1.06f, 0.16f, 28, 6, 'Z', 0.12f);
            using (b.At(0f, -0.1f, 0f))
            {
                b.Radial(4, i =>
                {
                    b.Colour = metal;
                    b.RBox(0f, 1.06f, 0.2f, 0.16f, 0.16f, 0.3f, 0.06f, 2, 1);
                    b.Colour = Tint.Glow(x.Accent, 220);
                    b.Box(0f, 1.2f, 0.26f, 0.08f, 0.03f, 0.16f);
                    b.Ball(0f, 1.06f, 0.54f, 0.07f, 5, 3);
                }, 45f);
            }
            b.Sym(() =>
            {
                b.Colour = x.Main;
                b.RBox(1.1f, -0.16f, 0.4f, 0.24f, 0.36f, 0.26f, 0.1f, 2, 1);
                b.Colour = Tint.Glow(x.Accent, 200);
                b.Box(1.1f, 0.2f, 0.46f, 0.16f, 0.012f, 0.04f);
                b.Box(1.1f, 0.2f, 0.34f, 0.16f, 0.012f, 0.04f);
            });
            b.Colour = metal;
            b.RBox(0f, -0.82f, 0.82f, 0.26f, 0.22f, 0.2f, 0.08f, 2, 1);
            b.Colour = x.Main;
            b.Cyl(P3(0f, -0.94f, 0.2f), P3(0f, -0.84f, 0.66f), 0.16f, 0.12f, 8, Cap.None, Cap.None);
            b.Colour = x.Lit;
            b.RBox(0f, -0.6f, 0.86f, 0.18f, 0.02f, 0.035f, 0.02f, 1, 1);
            if (x.Phase > 0)
            {
                // Twin Singularities: a second, smaller one in orbit.
                b.Colour = 0x06040C;
                b.Ball(0.94f, -0.7f, 0.8f, 0.17f, 10, 6);
                b.Colour = x.Lit;
                b.Torus(0.94f, -0.7f, 0.8f, 0.27f, 0.035f, 14, 4);
                if (collapse)
                {
                    b.Colour = 0x06040C;
                    b.Ball(-0.94f, -0.7f, 0.8f, 0.17f, 10, 6);
                    b.Colour = x.Lit;
                    b.Torus(-0.94f, -0.7f, 0.8f, 0.27f, 0.035f, 14, 4);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.05f + 0.3f;
                        b.Colour = metal;
                        b.Faceted(() => b.Ellipsoid(MathF.Cos(a) * 1.34f, MathF.Sin(a) * 1.3f - 0.1f, 0.5f + 0.14f * (i % 3), 0.09f, 0.07f, 0.06f, 5, 3));
                    }
                }
            }
        }

        // =========================================================================================
        //  World 11 — Dream Wonderland
        // =========================================================================================

        private static void BsTeddy(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Main;
            x.Cracks = false;
            uint fur = x.Main, pad = Tint.Light(fur, 0.4f), brass = Tint.Gold;
            bool over = x.Phase > 0;
            // The wind-up key in its back.
            b.Colour = brass;
            b.Cyl(P3(0f, -0.7f, 0.5f), P3(0f, -1.12f, 0.7f), 0.07f, 0.07f, 6, Cap.None, Cap.None);
            using (b.At(0f, -1.16f, 0.72f))
            {
                b.RotX(-25f);
                b.RotY(over ? 30f : 0f);
                b.Sym(() => b.Torus(0.22f, 0f, 0f, 0.18f, 0.06f, 10, 5, 'Y'));
            }
            // Body, tummy and feet.
            b.Colour = fur;
            b.Ellipsoid(0f, -0.16f, 0.22f, 0.86f, 0.76f, 0.56f, 18, 9);
            b.Colour = pad;
            b.Ellipsoid(0f, 0.3f, 0.26f, 0.5f, 0.4f, 0.36f, 12, 6);
            b.Sym(() =>
            {
                b.Colour = fur;
                b.Ellipsoid(0.62f, 0.72f, 0.08f, 0.26f, 0.3f, 0.22f, 10, 6);
                b.Colour = pad;
                b.Ellipsoid(0.64f, 0.92f, 0.12f, 0.15f, 0.1f, 0.15f, 8, 4);
                b.Colour = fur;
                b.Ellipsoid(0.82f, -0.04f, 0.44f, 0.26f, 0.28f, 0.24f, 10, 6);
            });
            // Head.
            b.Colour = fur;
            b.Ball(0f, 0.0f, 0.9f, 0.56f, 18, 10);
            b.Colour = pad;
            b.Ellipsoid(0f, 0.46f, 0.78f, 0.24f, 0.18f, 0.18f, 10, 5);
            b.Colour = Tint.Ink;
            b.Ellipsoid(0f, 0.62f, 0.86f, 0.07f, 0.05f, 0.05f, 6, 3);
            b.Tube(new[] { P3(-0.1f, 0.62f, 0.7f), P3(0f, 0.65f, 0.74f), P3(0.1f, 0.62f, 0.7f) }, 0.016f, 0.016f, 4, Cap.Round, Cap.Round);
            b.Sym(() =>
            {
                b.Colour = fur;
                b.Ball(0.44f, -0.14f, 1.3f, 0.2f, 10, 6);
                b.Colour = pad;
                b.Ball(0.45f, -0.06f, 1.32f, 0.11f, 8, 4);
            });
            // Mismatched button eyes.
            b.Colour = x.Lit;
            b.Coin(0.2f, 0.42f, 1.12f, 0.1f, 0.03f, 10);
            b.Colour = Tint.Ink;
            b.Coin(-0.2f, 0.42f, 1.12f, 0.08f, 0.03f, 10);
            b.Colour = x.Brow;
            b.Sym(() =>
            {
                using (b.At(0.2f, 0.34f, 1.25f))
                {
                    b.RotZ(over ? 30f : 18f);
                    b.RBox(0f, 0f, 0f, 0.14f, 0.045f, 0.035f, 0.02f, 1, 1);
                }
            });
            // Stitches and a patch.
            b.Colour = Tint.Dark(fur, 0.5f);
            for (int i = 0; i < 5; i++) b.Capsule(-0.03f, -0.3f + 0.14f * i, 1.44f - 0.012f * (i - 2) * (i - 2), 0.03f, -0.3f + 0.14f * i, 1.44f - 0.012f * (i - 2) * (i - 2), 0.014f, 3);
            b.Colour = x.Accent;
            b.RBox(-0.5f, -0.3f, 0.66f, 0.14f, 0.14f, 0.03f, 0.02f, 1, 1);
            // Bow tie.
            b.Sym(() =>
            {
                b.Colour = Tint.Glow(x.Glow, 60);
                b.Blade(P3(0f, 0.5f, 0.52f), P3(0.3f, 0.56f, 0.52f), V3.UnitY, 0.24f, 0.08f, 3, 5, 0.5f);
            });
            b.Colour = Tint.Glow(x.Glow, 60);
            b.Ball(0f, 0.54f, 0.52f, 0.07f, 6, 4);
            if (over)
            {
                // Overwound: springs and stuffing burst out.
                for (int k = 0; k < 2; k++)
                {
                    List<V3> spring = new List<V3>();
                    float sx = k == 0 ? 0.5f : -0.34f, sy = k == 0 ? -0.36f : -0.5f, sz = k == 0 ? 0.76f : 1.3f;
                    int steps = b.Seg(18, 9);
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, a = t * 22f;
                        spring.Add(P3(sx + MathF.Cos(a) * 0.09f + t * 0.16f * (k == 0 ? 1f : -1f), sy + MathF.Sin(a) * 0.09f - t * 0.1f, sz + t * 0.4f));
                    }
                    b.Colour = Tint.Steel;
                    b.Tube(spring, 0.022f, 0.022f, 4, Cap.None, Cap.None);
                    b.Colour = brass;
                    using (b.At(spring[steps].X, spring[steps].Y, spring[steps].Z)) b.Extrude(Shape2D.Gear(8, 0.12f, 0.08f), 0f, 0.03f);
                    b.Colour = Tint.White;
                    b.Ball(sx, sy, sz, 0.1f, 6, 4);
                    b.Ball(sx + 0.1f, sy + 0.04f, sz - 0.02f, 0.07f, 5, 3);
                }
            }
        }

        private static void BsDreamEater(MeshBuilder b, Bx x)
        {
            x.Link = Link.Tether;
            x.Cracks = false;
            int form = x.Phase % 4;
            if (x.FormIs("cloud")) form = 0; else if (x.FormIs("toybox")) form = 1; else if (x.FormIs("orchestra")) form = 2; else if (x.FormIs("true_form")) form = 3;
            if (form == 0)
            {
                // The Cuddly Cloud: fluffy, smug, in a nightcap.
                float[] px = { 0f, 0.62f, -0.62f, 0.3f, -0.34f, 0.92f, -0.94f, 0f, 0.56f, -0.56f };
                float[] py = { -0.1f, 0f, -0.04f, -0.6f, -0.56f, -0.4f, -0.36f, 0.5f, 0.52f, 0.5f };
                float[] pr = { 0.66f, 0.52f, 0.52f, 0.5f, 0.5f, 0.38f, 0.38f, 0.5f, 0.4f, 0.4f };
                uint fluff = Tint.Mix(x.Main, Tint.White, 0.8f);
                for (int i = 0; i < px.Length; i++)
                {
                    b.Colour = i % 3 == 0 ? fluff : Tint.Mix(fluff, x.Main, 0.14f);
                    b.Ellipsoid(px[i], py[i], 0.2f + (i == 0 ? 0.14f : 0f), pr[i], pr[i], pr[i] * 0.8f, 12, 7);
                }
                b.Sym(() =>
                {
                    // Sleepy half-closed eyes.
                    b.Colour = Tint.Ink;
                    b.Tube(new[] { P3(0.16f, 0.5f, 0.66f), P3(0.26f, 0.54f, 0.62f), P3(0.36f, 0.5f, 0.66f) }, 0.025f, 0.025f, 4, Cap.Round, Cap.Round);
                    b.Colour = Tint.Pink;
                    b.Ellipsoid(0.46f, 0.66f, 0.46f, 0.1f, 0.06f, 0.07f, 6, 3);
                });
                b.Colour = Tint.Ink;
                b.Tube(new[] { P3(-0.1f, 0.78f, 0.44f), P3(0f, 0.76f, 0.4f), P3(0.1f, 0.78f, 0.44f) }, 0.02f, 0.02f, 4, Cap.Round, Cap.Round);
                b.Colour = x.Accent;
                b.Tube(new[] { P3(0f, -0.2f, 0.86f), P3(0.2f, -0.4f, 1.26f), P3(0.56f, -0.56f, 1.2f), P3(0.7f, -0.6f, 0.96f) }, new[] { 0.36f, 0.24f, 0.12f, 0.06f }, 10, Cap.None, Cap.Round, 2);
                b.Colour = Tint.White;
                b.Torus(0f, -0.2f, 0.84f, 0.36f, 0.08f, 14, 5);
                b.Ball(0.72f, -0.6f, 0.9f, 0.12f, 7, 4);
                for (int i = 0; i < 3; i++) StarShape(b, -0.7f + 0.2f * i, -0.2f - 0.3f * i, 0.9f + 0.1f * i, 0.11f, 0.02f, x.Lit);
            }
            else if (form == 1)
            {
                // The Toy-Box Tyrant.
                b.Colour = x.Main;
                b.RBox(0f, -0.1f, 0.2f, 1.0f, 0.8f, 0.4f, 0.1f, 2, 1);
                b.Colour = x.Accent;
                b.Sym(() => b.RBox(0.86f, -0.1f, 0.2f, 0.07f, 0.82f, 0.42f, 0.04f, 1, 1));
                b.RBox(0f, -0.1f, 0.2f, 0.1f, 0.82f, 0.42f, 0.04f, 1, 1);
                b.Colour = x.Dark;
                using (b.At(0f, -0.9f, 0.6f))
                {
                    b.RotX(62f);
                    b.RBox(0f, -0.76f, 0f, 1.0f, 0.76f, 0.06f, 0.04f, 1, 1);
                }
                StarShape(b, 0f, 0.74f, 0.2f, 0.22f, 0.03f, Tint.Gold);
                // The tyrant: a jester on a spring.
                List<V3> spring = new List<V3>();
                int steps = b.Seg(22, 10);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, a = t * 26f;
                    spring.Add(P3(MathF.Cos(a) * 0.24f, -0.2f + MathF.Sin(a) * 0.24f + 0.2f * t, 0.56f + 0.5f * t));
                }
                b.Colour = Tint.Steel;
                b.Tube(spring, 0.045f, 0.045f, 5, Cap.None, Cap.None);
                b.Colour = 0xFFE9D6;
                b.Ball(0f, 0.06f, 1.2f, 0.42f, 14, 8);
                b.Colour = Tint.Red;
                b.Ball(0f, 0.48f, 1.2f, 0.1f, 7, 4);
                Eyes(b, 0.18f, 0.36f, 1.36f, 0.09f, x.Lit, Tint.Ink, true, false, 8);
                b.Colour = Tint.Ink;
                b.Tube(new[] { P3(-0.16f, 0.42f, 1.04f), P3(0f, 0.46f, 1.0f), P3(0.16f, 0.42f, 1.04f) }, 0.022f, 0.022f, 4, Cap.Round, Cap.Round);
                b.Sym(() =>
                {
                    b.Colour = x.Accent;
                    b.Tube(new[] { P3(0.2f, -0.06f, 1.5f), P3(0.6f, -0.14f, 1.72f), P3(0.9f, -0.1f, 1.5f) }, 0.2f, 0.05f, 8, Cap.None, Cap.Round, 2);
                    b.Colour = Tint.Gold;
                    b.Ball(0.92f, -0.1f, 1.44f, 0.09f, 6, 4);
                });
                // Toys spilling out.
                b.Colour = 0x4FA8FF;
                b.RBox(0.6f, 0.4f, 0.66f, 0.14f, 0.14f, 0.14f, 0.03f, 1, 1);
                b.Colour = 0xFFE14D;
                b.RBox(-0.56f, 0.3f, 0.66f, 0.13f, 0.13f, 0.13f, 0.03f, 1, 1);
                b.Colour = Tint.Red;
                b.Ball(-0.3f, 0.52f, 0.68f, 0.13f, 8, 5);
            }
            else if (form == 2)
            {
                // The Midnight Orchestra: a keyboard grin under a fan of organ pipes.
                b.Colour = x.Main;
                b.Ellipsoid(0f, -0.16f, 0.2f, 1.14f, 0.9f, 0.46f, 20, 7);
                int pipes = 9;
                for (int i = 0; i < pipes; i++)
                {
                    float f = (i - (pipes - 1) * 0.5f) / ((pipes - 1) * 0.5f), h = 1.5f - 0.66f * f * f;
                    float px = f * 0.96f, py = -0.74f + 0.36f * f * f;
                    b.Colour = (i & 1) == 0 ? Tint.Gold : Tint.Light(Tint.Gold, 0.3f);
                    b.Cyl(P3(px, py, 0.3f), P3(px, py - 0.06f, h), 0.1f, 0.1f, 8, Cap.None, Cap.None);
                    b.Colour = Tint.Ink;
                    b.Ellipsoid(px, py - 0.06f, h, 0.075f, 0.075f, 0.02f, 6, 2);
                    b.Colour = x.Lit;
                    b.Box(px, py + 0.1f, 0.54f, 0.04f, 0.012f, 0.06f);
                }
                // Keys.
                for (int i = 0; i < 13; i++)
                {
                    float a = (-66f + 11f * i) * MathX.Deg2Rad;
                    using (b.At(MathF.Sin(a) * 1.04f, MathF.Cos(a) * 0.86f - 0.16f, 0.36f))
                    {
                        b.RotZ(-a * MathX.Rad2Deg);
                        b.RotX(-14f);
                        b.Colour = Tint.White;
                        b.RBox(0f, 0.1f, 0f, 0.055f, 0.17f, 0.04f, 0.02f, 1, 1);
                        if (i % 7 != 2 && i % 7 != 6 && i < 12)
                        {
                            b.Colour = Tint.Ink;
                            b.RBox(0.066f, 0.02f, 0.05f, 0.03f, 0.1f, 0.035f, 0.015f, 1, 1);
                        }
                    }
                }
                // A conductor's mask.
                b.Colour = x.AccLight;
                b.Ellipsoid(0f, 0.1f, 0.7f, 0.36f, 0.3f, 0.3f, 12, 6);
                Eyes(b, 0.15f, 0.3f, 0.86f, 0.08f, x.Lit, Tint.Ink, true, false, 8);
                b.Colour = Tint.Ink;
                b.Cyl(P3(0.5f, 0.2f, 0.6f), P3(0.86f, 0.5f, 1.0f), 0.02f, 0.012f, 4, Cap.Round, Cap.Round);
                // Notes.
                for (int i = 0; i < 4; i++)
                {
                    float nx = -1.0f + 0.66f * i, ny = 0.1f - 0.3f * (i % 2), nz = 1.0f + 0.16f * (i % 3);
                    b.Colour = x.Lit;
                    b.Ellipsoid(nx, ny, nz, 0.09f, 0.07f, 0.06f, 6, 3);
                    b.Cyl(P3(nx + 0.07f, ny, nz), P3(nx + 0.07f, ny - 0.04f, nz + 0.3f), 0.016f, 0.016f, 4, Cap.None, Cap.Round);
                }
            }
            else
            {
                // The Hungry Dark: its own true shape, mostly mouth.
                uint dark = Tint.Dark(x.Main, 0.5f);
                b.Radial(14, i =>
                {
                    b.Colour = dark;
                    b.Gradient(x.Main);
                    b.Cone(P3(0f, 0.8f, 0.1f), P3(0.1f * ((i % 2) * 2 - 1), 1.3f + 0.16f * (i % 3), 0.0f + 0.16f * (i % 2)), 0.26f, 6, Cap.None);
                });
                b.Colour = dark;
                b.Gradient(x.Main);
                b.Ellipsoid(0f, -0.08f, 0.26f, 1.1f, 1.0f, 0.7f, 22, 9);
                // The maw.
                b.Colour = x.Lit;
                b.Ellipsoid(0f, 0.34f, 0.6f, 0.62f, 0.34f, 0.3f, 14, 5);
                b.Colour = 0x12091F;
                b.Ellipsoid(0f, 0.42f, 0.7f, 0.5f, 0.24f, 0.24f, 12, 4);
                b.Colour = Tint.White;
                for (int i = 0; i < 7; i++)
                {
                    float f = (i - 3) / 3f;
                    b.Cone(P3(f * 0.5f, 0.2f + 0.06f * (1f - f * f), 0.86f - 0.1f * f * f), P3(f * 0.5f, 0.36f, 0.72f - 0.1f * f * f), 0.07f, 4, Cap.None);
                    if (i % 2 == 1) b.Cone(P3(f * 0.48f, 0.62f, 0.5f), P3(f * 0.48f, 0.46f, 0.66f), 0.06f, 4, Cap.None);
                }
                // Too many eyes.
                for (int i = 0; i < 6; i++)
                {
                    float f = (i - 2.5f) / 2.5f, ex = f * 0.74f, ey = -0.06f - 0.2f * (1f - f * f) + 0.3f * (i % 2), er = 0.11f - 0.03f * (i % 2);
                    b.Colour = Tint.Glow(x.Accent, 255);
                    b.Ellipsoid(ex, ey, 0.88f - 0.2f * f * f, er, er, er * 0.7f, 7, 4);
                    b.Colour = Tint.Ink;
                    b.Ellipsoid(ex, ey + er * 0.4f, 0.93f - 0.2f * f * f, er * 0.3f, er * 0.5f, er * 0.5f, 5, 3);
                }
                b.Sym(() => Horn(b, P3(0.6f, -0.5f, 0.7f), P3(1.0f, -0.7f, 1.0f), P3(0.86f, -0.4f, 1.4f), 0.14f, dark));
            }
        }

        // =========================================================================================
        //  World 12 — Nightmare Citadel
        // =========================================================================================

        /// <summary>A robed, crowned sovereign: shared by the Midnight Emperor and the Nightmare King.</summary>
        private static void Sovereign(MeshBuilder b, Bx x, float grandeur, bool cape, bool crownWhole, uint gold)
        {
            // Robe.
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LatheZ(0f, -0.1f, 22, Cap.Flat, Cap.None, -0.12f, 1.0f, 0.12f, 0.9f, 0.4f, 0.62f, 0.62f, 0.4f);
            b.Paint(v0, (p, c) => Hashing.Noise(p.X * 9f, p.Y * 9f, p.Z * 9f, x.Seed) > 0.8f ? Tint.Glow(x.Accent, 200) : c);
            b.Colour = gold;
            b.Torus(0f, -0.1f, -0.06f, 1.0f, 0.055f, 22, 4);
            b.Colour = x.Dark;
            b.LoftY(10, Cap.None, Cap.Round, S(0f, 0.5f, 0.14f, 0.34f, 0.2f, 2.6f), S(0f, 0.9f, 0.08f, 0.3f, 0.14f, 2.6f));
            if (cape)
            {
                // High collar and cape.
                b.Sym(() =>
                {
                    for (int i = 0; i < 3 + (int)(grandeur * 2f); i++)
                    {
                        float a = (110f + 26f * i) * MathX.Deg2Rad, len = 0.7f + 0.3f * grandeur;
                        b.Colour = i % 2 == 0 ? x.Dark : Tint.Mix(x.Dark, x.Glow, 0.35f);
                        b.Blade(P3(0.2f, -0.3f, 0.6f), P3(0.2f + MathF.Sin(a) * len * 1.1f, -0.3f + MathF.Cos(a) * len, 0.56f + 0.5f * grandeur - 0.1f * i), V3.UnitZ, 0.5f, 0.06f, 4, 6, 0.6f, 0.12f);
                    }
                });
            }
            // Pauldrons.
            b.Sym(() =>
            {
                b.Colour = x.Dark;
                b.Ellipsoid(0.62f, -0.08f, 0.56f, 0.3f, 0.3f, 0.22f, 10, 5);
                b.Colour = gold;
                b.Torus(0.62f, -0.08f, 0.52f, 0.3f, 0.04f, 12, 4, 'Z', 0.03f);
                b.Spike(P3(0.7f, -0.1f, 0.7f), P3(0.96f, -0.2f, 0.94f + 0.2f * grandeur), 0.1f, 5);
            });
            // Head: a pale mask under the crown.
            b.Colour = Tint.Mix(x.Accent, 0xE8E2F4, 0.6f);
            b.Ellipsoid(0f, 0.02f, 0.88f, 0.3f, 0.3f, 0.34f, 14, 8);
            b.Colour = x.Dark;
            b.Ellipsoid(0f, -0.1f, 0.94f, 0.33f, 0.3f, 0.34f, 12, 6, 'Y', -90f, 10f, Cap.None, Cap.None);
            BEyes(b, x, 0.13f, 0.27f, 0.96f, 0.06f);
            b.Colour = Tint.Ink;
            b.Tube(new[] { P3(-0.08f, 0.3f, 0.74f), P3(0f, 0.32f, 0.77f), P3(0.08f, 0.3f, 0.74f) }, 0.016f, 0.016f, 4, Cap.Round, Cap.Round);
            if (crownWhole) Crown(b, 0f, -0.02f, 1.14f, 0.26f, 0.3f + 0.3f * grandeur, 5 + (int)(grandeur * 2f), gold, x.Lit);
            else
            {
                // A cracked crown: two points left.
                b.Colour = gold;
                b.LatheZ(0f, -0.02f, 10, Cap.None, Cap.None, 1.14f, 0.26f, 1.24f, 0.27f, 1.24f, 0.23f, 1.14f, 0.22f);
                b.Cone(P3(-0.2f, 0.12f, 1.22f), P3(-0.24f, 0.14f, 1.46f), 0.06f, 5, Cap.None);
                b.Cone(P3(0.22f, -0.1f, 1.22f), P3(0.3f, -0.14f, 1.4f), 0.06f, 5, Cap.None);
            }
        }

        private static void BsEmperor(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Dark;
            x.Cracks = false;
            uint gold = Tint.Luma(x.Accent) > 0.4f ? x.Accent : Tint.Gold;
            Sovereign(b, x, 0.3f + 0.5f * x.Rage, true, true, gold);
            // Crescent moon behind the crown.
            using (b.At(0f, -0.3f, 1.36f))
            {
                b.RotX(70f);
                b.RotZ(90f);
                b.Colour = Tint.Glow(gold, 170);
                b.Extrude(Shape2D.Crescent(0.34f, 0.5f, 12), -0.03f, 0.03f);
            }
            if (x.Phase > 0)
            {
                // Midnight Storm: one shoulder burns, the other freezes.
                Flame(b, P3(-0.66f, -0.1f, 0.74f), P3(-0.8f, -0.3f, 1.34f), 0.34f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                Flame(b, P3(-0.5f, -0.2f, 0.74f), P3(-0.5f, -0.44f, 1.16f), 0.26f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                b.Colour = Tint.Glow(0xBFEFFF, 150);
                b.Spike(P3(0.66f, -0.1f, 0.7f), P3(0.84f, -0.3f, 1.34f), 0.13f, 5);
                b.Spike(P3(0.5f, -0.2f, 0.7f), P3(0.5f, -0.44f, 1.14f), 0.1f, 5);
                b.Spike(P3(0.84f, 0.0f, 0.66f), P3(1.1f, -0.06f, 1.0f), 0.09f, 5);
            }
        }

        private static void BsNightmareKing(MeshBuilder b, Bx x)
        {
            x.Cracks = false;
            x.LinkColour = x.Dark;
            uint gold = 0xD9B45A;
            int form = x.Phase % 4;
            if (x.FormIs("sovereign")) form = 0; else if (x.FormIs("cosmic_creature")) form = 1; else if (x.FormIs("elemental")) form = 2; else if (x.FormIs("zen_duel")) form = 3;
            if (form == 0)
            {
                Sovereign(b, x, 1f, true, true, gold);
                b.Sym(() => Horn(b, P3(0.24f, -0.1f, 1.1f), P3(0.6f, -0.3f, 1.3f), P3(0.66f, 0.0f, 1.66f), 0.1f, x.Dark));
                // A shadow of the stolen orange hangs behind the throne.
                b.Colour = Tint.Glow(0x6A3FA8, 120);
                b.Torus(0f, -0.5f, 1.0f, 0.8f, 0.04f, 24, 4, 'Y');
            }
            else if (form == 1)
            {
                // The Cosmic Leviathan: a starry beast with a crown lost among its horns.
                x.Link = Link.Tether;
                int v0 = b.VertexCount;
                b.Colour = x.Main;
                b.LoftY(18, Cap.Round, Cap.Round, S(0f, -0.9f, 0.2f, 0.3f, 0.22f), S(0f, -0.3f, 0.26f, 0.7f, 0.4f), S(0f, 0.4f, 0.26f, 0.8f, 0.42f), S(0f, 1.0f, 0.2f, 0.5f, 0.28f, 2.6f), S(0f, 1.3f, 0.16f, 0.3f, 0.16f, 2.6f));
                b.Sym(() =>
                {
                    b.Colour = x.Main;
                    b.Gradient(Tint.Mix(x.Main, x.Accent, 0.5f));
                    b.Wing(10, Cap.None, Cap.Point, 2f, 0.56f, 0.1f, 0.24f, 0.56f, 0.14f, 1.0f, -0.1f, 0.3f, 0.36f, 0.07f, 1.42f, -0.4f, 0.4f, 0.08f, 0.02f);
                    Horn(b, P3(0.36f, 0.5f, 0.6f), P3(0.7f, 0.5f, 0.96f), P3(0.6f, 0.9f, 1.2f), 0.12f, x.Dark);
                });
                b.Tube(new[] { P3(0f, -0.9f, 0.2f), P3(0.3f, -1.2f, 0.2f), P3(0f, -1.44f, 0.26f) }, 0.24f, 0.04f, 8, Cap.None, Cap.Point, 2);
                b.Paint(v0, (p, c) => Hashing.Noise(p.X * 8f, p.Y * 8f, p.Z * 8f, x.Seed) > 0.76f ? Tint.Glow(x.Accent, 240) : c);
                for (int i = 0; i < 5; i++)
                {
                    float f = (i - 2) / 2f;
                    b.Colour = Tint.Glow(x.Glow, 255);
                    b.Ellipsoid(f * 0.5f, 0.86f - 0.16f * f * f, 0.5f - 0.04f * f * f, 0.08f, 0.07f, 0.06f, 7, 4);
                }
                b.Colour = 0x12091F;
                b.Ellipsoid(0f, 1.24f, 0.2f, 0.26f, 0.12f, 0.1f, 8, 3);
                Teeth(b, 1.26f, 0.3f, 0.2f, 5, 0.09f);
                Crown(b, 0f, 0.3f, 0.66f, 0.2f, 0.3f, 5, gold, x.Lit);
            }
            else if (form == 2)
            {
                // Elemental Wrath: the king inside a wheel of the four elements.
                Sovereign(b, x, 0.7f, false, true, gold);
                uint[] element = { 0xFF6A1A, 0x8FE3FF, 0xFFE14D, 0x7CFFCB };
                using (b.At(0f, -0.1f, 0.5f))
                {
                    b.Colour = Tint.Glow(x.Accent, 150);
                    b.Torus(0f, 0f, 0f, 1.2f, 0.035f, 28, 4);
                    b.Radial(4, i =>
                    {
                        b.Colour = Tint.Glow(element[i], 230);
                        b.Ball(0f, 1.2f, 0f, 0.2f, 10, 6);
                        if (i == 0) Flame(b, P3(0f, 1.2f, 0.1f), P3(0f, 1.24f, 0.56f), 0.28f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                        else if (i == 1) for (int k = 0; k < 3; k++) b.Spike(P3(0.1f * (k - 1), 1.2f, 0.1f), P3(0.2f * (k - 1), 1.24f, 0.5f - 0.1f * MathF.Abs(k - 1)), 0.08f, 5);
                        else if (i == 2)
                        {
                            using (b.At(0f, 1.2f, 0.4f))
                            {
                                b.RotX(90f);
                                b.Extrude(Shape2D.Bolt(0.2f, 0.5f), -0.02f, 0.02f);
                            }
                        }
                        else b.Radial(4, k => Leaf(b, P3(0f, 0.1f, 0.16f), P3(0f, 0.36f, 0.3f), 0.16f, 0x4FD08A), 45f);
                    }, 135f);
                }
            }
            else
            {
                // The Zen Confrontation: no cape, a cracked crown, and the light of the Great Zen Orange behind him.
                Sovereign(b, x, 0f, false, false, gold);
                using (b.At(0f, -0.56f, 0.9f))
                {
                    b.Colour = Tint.Glow(Tint.Orange, 230);
                    b.Ball(0f, 0f, 0f, 0.44f, 16, 9);
                    b.Colour = Tint.Glow(0xFFE9B0, 255);
                    b.Torus(0f, 0f, 0f, 0.62f, 0.03f, 24, 4, 'Y');
                    b.Torus(0f, 0f, 0f, 0.8f, 0.02f, 24, 4, 'Y');
                    Leaf(b, P3(0f, 0f, 0.44f), P3(0.3f, 0.06f, 0.62f), 0.2f, Tint.Glow(Tint.Leaf, 120));
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(0f, 0f, 0.42f), P3(0.02f, 0f, 0.56f), 0.03f, 0.025f, 5, Cap.None, Cap.Flat);
                }
                // Lotus petals round his feet.
                using (b.At(0f, -0.1f, -0.06f))
                    b.Radial(10, i => b.Blade(P3(0f, 0.76f, 0f), P3(0f, 1.26f, 0.22f), V3.UnitZ, 0.4f, 0.06f, 4, 6, 0.7f, 0.2f), 18f);
            }
        }

        // =========================================================================================
        //  Extra body plans reached through keywords (ids that do not exist yet)
        // =========================================================================================

        private static void BsWhale(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Main;
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LoftY(18, Cap.Round, Cap.Round, S(0f, -0.9f, 0.2f, 0.2f, 0.2f), S(0f, -0.3f, 0.3f, 0.66f, 0.46f), S(0f, 0.4f, 0.32f, 0.78f, 0.52f), S(0f, 1.0f, 0.26f, 0.62f, 0.4f, 2.4f), S(0f, 1.3f, 0.2f, 0.36f, 0.22f, 2.4f));
            b.Paint(v0, (p, c) => p.Z < 0.12f ? Tint.Mix(c, Tint.White, 0.7f) : c);
            b.Sym(() =>
            {
                b.Colour = x.Dark;
                b.Blade(P3(0f, -0.84f, 0.2f), P3(0.6f, -1.4f, 0.24f), V3.UnitZ, 0.44f, 0.08f, 4, 6, 0.6f);
                b.Wing(8, Cap.None, Cap.Round, 2f, 0.66f, 0.2f, 0.14f, 0.26f, 0.07f, 1.3f, -0.2f, 0.1f, 0.1f, 0.03f);
                b.Colour = Tint.Mix(x.Main, Tint.White, 0.6f);
                for (int i = 0; i < 4; i++) b.Capsule(0.14f + 0.12f * i, 1.18f - 0.05f * i, 0.06f, 0.16f + 0.13f * i, 0.6f, 0.02f, 0.022f, 4);
            });
            BEyes(b, x, 0.6f, 0.86f, 0.5f, 0.09f, true);
            b.Colour = x.Dark;
            b.Ellipsoid(0f, 0.3f, 0.82f, 0.1f, 0.08f, 0.03f, 7, 2);
            for (int i = 0; i < 3 + x.Phase; i++)
            {
                b.Colour = Tint.Glow(x.Glow, 150);
                b.Tube(new[] { P3(0f, 0.3f, 0.84f), P3(0.16f * (i - 1), 0.26f, 1.2f), P3(0.4f * (i - 1), 0.2f, 1.3f) }, 0.05f, 0.03f, 5, Cap.None, Cap.Round, 2);
            }
            for (int i = 0; i < 3 + 2 * x.Phase; i++)
            {
                b.Colour = x.Accent;
                b.Ellipsoid(0.3f * MathF.Cos(i * 2.2f), -0.2f + 0.26f * i - 0.3f * x.Phase, 0.74f - 0.04f * i, 0.1f, 0.1f, 0.04f, 6, 2);
            }
        }

        private static void BsTree(MeshBuilder b, Bx x)
        {
            x.LinkColour = Tint.Wood;
            uint bark = Tint.Luma(x.Main) < 0.45f && Tint.R(x.Main) > Tint.G(x.Main) ? x.Main : Tint.Wood;
            uint leaf = Tint.G(x.Main) > Tint.R(x.Main) ? x.Main : Tint.Leaf;
            // Roots.
            b.Radial(7, i =>
            {
                b.Colour = Tint.Dark(bark, 0.2f);
                b.Tube(new[] { P3(0f, 0.4f, 0.2f), P3(0.1f, 0.9f, 0.1f), P3(-0.06f, 1.32f, -0.06f) }, 0.2f, 0.06f, 7, Cap.None, Cap.Round, 2);
            }, 25f);
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = bark;
            b.LatheZ(0f, 0f, 16, Cap.Flat, Cap.None, -0.1f, 0.74f, 0.3f, 0.56f, 0.8f, 0.5f, 1.0f, 0.58f);
            b.Displace(v0, i0, P3(0f, 0f, 0.4f), 0.07f, 3f, x.Seed);
            // Canopy.
            float[] cx = { 0f, 0.56f, -0.56f, 0.2f, -0.26f, 0f };
            float[] cy = { -0.1f, -0.16f, -0.12f, -0.6f, -0.56f, 0.36f };
            for (int i = 0; i < cx.Length; i++)
            {
                b.Colour = i % 2 == 0 ? leaf : Tint.Dark(leaf, 0.16f);
                b.Ball(cx[i], cy[i], 1.2f + (i == 0 ? 0.24f : 0f), i == 0 ? 0.62f : 0.46f, 12, 7);
            }
            // A knotty face.
            b.Colour = Tint.Dark(bark, 0.55f);
            b.Ellipsoid(0f, 0.52f, 0.36f, 0.17f, 0.06f, 0.1f + 0.06f * x.Rage, 8, 3);
            BEyes(b, x, 0.2f, 0.5f, 0.66f, 0.085f);
            for (int i = 0; i < 4 + 3 * x.Phase; i++)
            {
                float a = i * 1.9f + 0.4f;
                b.Colour = Tint.Glow(x.Glow, 120);
                b.Ball(MathF.Cos(a) * 0.6f, -0.1f + MathF.Sin(a) * 0.5f, 1.56f - 0.08f * (i % 3), 0.1f, 6, 4);
            }
        }

        private static void BsCake(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = Tint.White;
            x.Cracks = false;
            uint sponge = 0xE9C58A, icing = x.Main;
            b.Colour = Tint.White;
            b.Coin(0f, 0f, -0.1f, 1.36f, 0.04f, 24, 0.08f);
            for (int tier = 0; tier < 3; tier++)
            {
                float r = 1.1f - 0.3f * tier, z = 0f + 0.36f * tier;
                b.Colour = sponge;
                b.LatheZ(0f, 0f, 24, Cap.None, Cap.None, z, r, z + 0.3f, r);
                b.Colour = tier == 1 ? x.Accent : icing;
                b.LatheZ(0f, 0f, 24, Cap.None, Cap.Flat, z + 0.2f, r + 0.02f, z + 0.32f, r + 0.02f, z + 0.37f, r - 0.06f);
                int drips = 12 - 2 * tier;
                b.Radial(drips, i => b.Capsule(P3(0f, r + 0.01f, z + 0.26f), P3(0f, r + 0.02f, z + 0.1f + 0.05f * (i % 3)), 0.06f, 0.05f, 5), 10f * tier);
            }
            // Candles: more of them, burning higher, as the fight goes on.
            int candles = 3 + 2 * x.Phase;
            b.Radial(candles, i =>
            {
                b.Colour = i % 2 == 0 ? Tint.White : x.Accent;
                b.Cyl(P3(0f, 0.34f, 1.08f), P3(0f, 0.34f, 1.4f), 0.045f, 0.045f, 6, Cap.None, Cap.Flat);
                Flame(b, P3(0f, 0.34f, 1.4f), P3(0f, 0.34f, 1.62f + 0.1f * x.Phase), 0.12f, 0xFF7A1A, 0xFFE27A, V3.UnitY);
            });
            b.Colour = Tint.Red;
            b.Ball(0f, 0f, 1.24f, 0.17f, 10, 6);
            // The face is piped onto the middle tier.
            BEyes(b, x, 0.26f, 0.8f, 0.52f, 0.09f);
            b.Colour = Tint.Ink;
            b.Tube(new[] { P3(-0.16f, 0.84f, 0.38f), P3(0f, 0.88f, 0.42f), P3(0.16f, 0.84f, 0.38f) }, 0.022f, 0.022f, 4, Cap.Round, Cap.Round);
        }

        private static void BsClown(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = x.Dark;
            x.Cracks = false;
            b.Colour = x.Main;
            b.RBox(0f, -0.1f, 0.14f, 0.96f, 0.86f, 0.4f, 0.1f, 2, 1);
            b.Colour = x.Accent;
            b.Sym(() => b.RBox(0.9f, -0.1f, 0.14f, 0.08f, 0.6f, 0.3f, 0.04f, 1, 1));
            b.RBox(0f, 0.74f, 0.14f, 0.6f, 0.04f, 0.3f, 0.03f, 1, 1);
            b.Sym(() => StarShape(b, 0.46f, 0.4f, 0.56f, 0.18f, 0.02f, Tint.Gold));
            b.Colour = x.Dark;
            using (b.At(0f, -0.96f, 0.5f))
            {
                b.RotX(58f);
                b.RBox(0f, -0.8f, 0f, 0.96f, 0.8f, 0.06f, 0.04f, 1, 1);
            }
            List<V3> spring = new List<V3>();
            int steps = b.Seg(22, 10);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = t * 26f;
                spring.Add(P3(MathF.Cos(a) * 0.26f, -0.2f + MathF.Sin(a) * 0.26f + 0.16f * t, 0.5f + (0.44f + 0.2f * x.Rage) * t));
            }
            b.Colour = Tint.Steel;
            b.Tube(spring, 0.05f, 0.05f, 5, Cap.None, Cap.None);
            float hz = 1.16f + 0.2f * x.Rage;
            b.Colour = 0xFFE9D6;
            b.Ball(0f, 0.0f, hz, 0.46f, 16, 9);
            b.Colour = Tint.Red;
            b.Ball(0f, 0.46f, hz, 0.11f, 8, 5);
            Eyes(b, 0.19f, 0.32f, hz + 0.18f, 0.1f, x.Lit, Tint.Ink, true, false, 8);
            b.Colour = Tint.Red;
            b.Tube(new[] { P3(-0.2f, 0.4f, hz - 0.2f), P3(0f, 0.44f, hz - 0.26f + 0.12f * x.Rage), P3(0.2f, 0.4f, hz - 0.2f) }, 0.035f, 0.035f, 5, Cap.Round, Cap.Round);
            b.Sym(() =>
            {
                b.Colour = x.Accent;
                b.Tube(new[] { P3(0.2f, -0.1f, hz + 0.34f), P3(0.62f, -0.18f, hz + 0.56f), P3(0.94f, -0.14f, hz + 0.3f) }, 0.22f, 0.05f, 8, Cap.None, Cap.Round, 2);
                b.Colour = Tint.Gold;
                b.Ball(0.96f, -0.14f, hz + 0.24f, 0.1f, 6, 4);
                b.Colour = x.Glow;
                b.Ball(0.5f, -0.1f, hz - 0.1f, 0.2f, 8, 5);
            });
            if (x.Phase > 0)
            {
                b.Radial(5, i =>
                {
                    b.Colour = Tint.Glow(i % 2 == 0 ? x.Glow : x.Accent, 160);
                    b.Ball(0f, 1.2f, 0.6f + 0.1f * (i % 2), 0.12f, 7, 4);
                }, 20f, 320f);
            }
        }
    }
}
