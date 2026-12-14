using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Pickups and orbiters: tiny, bright, readable at a glance
        // =========================================================================================

        public const float OrbiterRadius = 0.2f;

        /// <summary>A collectable. Lies flat facing the camera (+Z); footprint radius <see cref="PickupRadius"/>.</summary>
        public static MeshData Pickup(PickupKind kind)
        {
            MeshBuilder b = BuildCapped(PickupTriangleBudget, mb => PickupRecipe(mb, kind));
            b.AmbientOcclusion(0.35f);
            b.FitRadius(PickupRadius);
            return b.ToMesh();
        }

        private static void Sparkle(MeshBuilder b, float x, float y, float z, float r)
        {
            b.Colour = Tint.Glow(Tint.White, 255);
            using (b.At(x, y, z))
                b.Extrude(Shape2D.Star(4, r, r * 0.3f), -r * 0.08f, r * 0.08f);
        }

        private static void PickupRecipe(MeshBuilder b, PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Xp:
                    b.Colour = Tint.Glow(Tint.Orange, 150);
                    b.Ellipsoid(0f, 0f, 0f, 0.82f, 0.82f, 0.72f, 12, 6);
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(0f, 0f, 0.68f), P3(0.02f, 0f, 0.86f), 0.06f, 0.05f, 5, Cap.None, Cap.Flat);
                    Leaf(b, P3(0.02f, 0f, 0.8f), P3(0.62f, 0.3f, 0.86f), 0.4f, Tint.Glow(Tint.Leaf, 60));
                    b.Colour = Tint.Glow(Tint.White, 230);
                    b.Ellipsoid(-0.34f, 0.3f, 0.52f, 0.16f, 0.1f, 0.05f, 5, 2);
                    break;

                case PickupKind.XpBig:
                    b.Colour = Tint.Glow(Tint.Gold, 190);
                    b.Extrude(Shape2D.Star(5, 1.0f, 0.5f, 0f), -0.16f, 0.16f, 0.5f, 0.16f, false, true);
                    b.Colour = Tint.Glow(0xFFF3B0, 255);
                    b.Extrude(Shape2D.Star(5, 0.5f, 0.25f, 0f), 0.16f, 0.2f, 0.4f, 0.03f);
                    Sparkle(b, 0.5f, 0.5f, 0.3f, 0.22f);
                    break;

                case PickupKind.Coin:
                    b.Colour = Tint.Glow(Tint.Gold, 110);
                    b.Coin(0f, 0f, 0f, 1.0f, 0.14f, 18, 0.12f);
                    b.Colour = Tint.Glow(Tint.Orange, 170);
                    b.Coin(0f, 0f, 0.14f, 0.7f, 0.04f, 14, 0.1f);
                    b.Colour = Tint.Glow(0xFFE9B0, 220);
                    using (b.At(0f, 0f, 0.185f))
                        b.Radial(6, i => b.Box(0f, 0.3f, 0f, 0.035f, 0.3f, 0.01f));
                    Leaf(b, P3(0f, 0.6f, 0.16f), P3(0.36f, 0.9f, 0.2f), 0.26f, Tint.Leaf);
                    break;

                case PickupKind.Heart:
                    b.Colour = Tint.Glow(0xFF4D6D, 150);
                    using (b.At(0f, -0.06f, 0f))
                        b.Extrude(Shape2D.Heart(1.6f, 18), -0.26f, 0.26f, 0.42f, 0.24f, true, true);
                    b.Colour = Tint.Glow(Tint.White, 240);
                    b.Ellipsoid(-0.36f, 0.3f, 0.26f, 0.18f, 0.12f, 0.04f, 6, 2);
                    break;

                case PickupKind.ShieldCell:
                    b.Colour = Tint.Steel;
                    b.Extrude(Shape2D.Polygon(6, 1.0f, 30f), -0.14f, 0.14f, 0.16f, 0.08f, false, true);
                    b.Colour = Tint.Glow(0x4DD2FF, 220);
                    b.Extrude(Shape2D.Polygon(6, 0.7f, 30f), 0.14f, 0.24f, 0.3f, 0.08f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    using (b.At(0f, 0f, 0.25f))
                        b.Extrude(new[] { -0.3f, 0.26f, 0f, 0.36f, 0.3f, 0.26f, 0.26f, -0.1f, 0f, -0.4f, -0.26f, -0.1f }, 0f, 0.03f);
                    break;

                case PickupKind.ZenOrange:
                    b.Colour = Tint.Glow(Tint.Orange, 220);
                    b.Ellipsoid(0f, 0f, 0f, 0.66f, 0.66f, 0.6f, 12, 6);
                    b.Colour = Tint.Glow(0xFFF3B0, 255);
                    b.Torus(0f, 0f, 0.05f, 0.9f, 0.06f, 18, 4, 'Z', 0.04f);
                    Leaf(b, P3(0f, 0f, 0.6f), P3(0.5f, 0.24f, 0.74f), 0.34f, Tint.Glow(Tint.Leaf, 120));
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(0f, 0f, 0.56f), P3(0.02f, 0f, 0.74f), 0.05f, 0.04f, 5, Cap.None, Cap.Flat);
                    // A serene little face: this one is special.
                    b.Colour = Tint.Ink;
                    b.Sym(() => b.Tube(new[] { P3(0.14f, 0.36f, 0.48f), P3(0.24f, 0.4f, 0.44f), P3(0.34f, 0.34f, 0.42f) }, 0.03f, 0.03f, 3, Cap.None, Cap.None));
                    Sparkle(b, -0.7f, 0.66f, 0.2f, 0.2f);
                    break;

                case PickupKind.Magnet:
                {
                    List<V3> arc = new List<V3>();
                    int steps = b.Seg(10, 6);
                    for (int i = 0; i <= steps; i++)
                    {
                        float a = MathX.Pi * (1f + i / (float)steps);
                        arc.Add(P3(MathF.Cos(a) * 0.62f, MathF.Sin(a) * 0.62f + 0.1f, 0f));
                    }
                    b.Colour = Tint.Glow(Tint.Red, 90);
                    b.Tube(arc, 0.26f, 0.26f, 8, Cap.Flat, Cap.Flat);
                    b.Sym(() =>
                    {
                        b.Colour = Tint.Glow(Tint.Red, 90);
                        b.Cyl(P3(0.62f, 0.1f, 0f), P3(0.62f, 0.5f, 0f), 0.26f, 0.26f, 8, Cap.None, Cap.None);
                        b.Colour = Tint.Steel;
                        b.Cyl(P3(0.62f, 0.5f, 0f), P3(0.62f, 0.86f, 0f), 0.26f, 0.26f, 8, Cap.None, Cap.Flat);
                        b.Colour = Tint.Glow(0x9FE8FF, 255);
                        using (b.At(0.62f, 1.0f, 0f, 180f)) b.Extrude(Shape2D.Bolt(0.2f, 0.3f), -0.03f, 0.03f);
                    });
                    break;
                }

                case PickupKind.Animal:
                    // A rescued friend: a round little chick, delighted to see you.
                    b.Colour = Tint.Glow(0xFFE27A, 70);
                    b.Ellipsoid(0f, -0.1f, 0f, 0.8f, 0.8f, 0.7f, 12, 6);
                    b.Colour = Tint.Orange;
                    b.Cyl(P3(0f, 0.5f, 0.3f), P3(0f, 0.86f, 0.2f), 0.14f, 0f, 6, Cap.None, Cap.None);
                    b.Sym(() =>
                    {
                        b.Colour = Tint.Ink;
                        b.Ball(0.26f, 0.34f, 0.5f, 0.09f, 6, 3);
                        b.Colour = Tint.Pink;
                        b.Ellipsoid(0.46f, 0.36f, 0.26f, 0.12f, 0.08f, 0.08f, 5, 2);
                        b.Colour = 0xFFD24D;
                        b.Ellipsoid(0.76f, -0.2f, 0f, 0.24f, 0.34f, 0.2f, 6, 3);
                    });
                    b.Colour = 0xFFD24D;
                    for (int i = 0; i < 3; i++) b.Cone(P3(-0.1f + 0.1f * i, -0.2f, 0.62f), P3(-0.2f + 0.2f * i, -0.34f, 0.96f), 0.08f, 4, Cap.None);
                    break;

                case PickupKind.Energy:
                    b.Colour = Tint.Glow(0x7CFFCB, 230);
                    b.Faceted(() => b.LatheZ(0f, 0f, 6, Cap.Point, Cap.Point, -0.9f, 0.01f, 0f, 0.6f, 0.9f, 0.01f));
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Torus(0f, 0f, 0f, 0.86f, 0.05f, 14, 3, 'Z', 0.04f);
                    Sparkle(b, 0.5f, 0.5f, 0.2f, 0.2f);
                    break;

                case PickupKind.Bomb:
                    b.Colour = 0x34406B;
                    b.Ellipsoid(0f, -0.1f, 0f, 0.78f, 0.78f, 0.7f, 12, 6);
                    b.Colour = Tint.Steel;
                    b.Cyl(P3(0f, -0.1f, 0.64f), P3(0f, -0.1f, 0.84f), 0.22f, 0.22f, 8, Cap.None, Cap.Flat);
                    b.Colour = Tint.Wood;
                    b.Tube(new[] { P3(0f, -0.1f, 0.84f), P3(0.16f, 0.06f, 1.02f), P3(0.4f, 0.14f, 1.0f) }, 0.04f, 0.04f, 4, Cap.None, Cap.None);
                    Sparkle(b, 0.46f, 0.16f, 1.0f, 0.24f);
                    b.Colour = Tint.Glow(Tint.Gold, 200);
                    using (b.At(0f, 0.36f, 0.56f))
                    {
                        b.RotX(-40f);
                        b.Extrude(Shape2D.Star(5, 0.26f, 0.12f), 0f, 0.03f);
                    }
                    break;

                case PickupKind.SugarRush:
                {
                    int v0 = b.VertexCount;
                    b.Colour = Tint.Glow(0xFF6FB1, 110);
                    b.Ellipsoid(0f, 0f, 0f, 0.56f, 0.5f, 0.46f, 12, 6, 'X');
                    b.Paint(v0, (p, c) => ((int)MathF.Floor((p.X + p.Y + 4f) / 0.26f) & 1) == 0 ? c : Tint.Glow(Tint.White, 110));
                    b.Sym(() =>
                    {
                        b.Colour = Tint.Glow(0xFFD0E6, 90);
                        b.Cyl(P3(0.5f, 0f, 0f), P3(1.0f, 0f, 0f), 0.08f, 0.44f, 8, Cap.None, Cap.Flat);
                    });
                    Sparkle(b, 0.2f, 0.4f, 0.5f, 0.2f);
                    break;
                }

                default:
                    // Fragment: a glowing wedge of the Great Zen Orange.
                    b.Colour = Tint.Glow(Tint.Orange, 230);
                    b.Extrude(new[] { -0.9f, -0.3f, -0.6f, 0.3f, 0f, 0.6f, 0.6f, 0.3f, 0.9f, -0.3f, 0.5f, -0.56f, 0f, -0.66f, -0.5f, -0.56f }, -0.2f, 0.2f, 0.2f, 0.12f, true, true);
                    b.Colour = Tint.Glow(0xFFF3B0, 255);
                    b.Extrude(new[] { -0.6f, -0.26f, -0.36f, 0.16f, 0f, 0.34f, 0.36f, 0.16f, 0.6f, -0.26f, 0f, -0.44f }, 0.2f, 0.26f, 0.2f, 0.03f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Torus(0f, 0f, 0f, 0.96f, 0.035f, 16, 3, 'Z', 0.03f);
                    Sparkle(b, 0.6f, 0.6f, 0.3f, 0.24f);
                    Sparkle(b, -0.66f, 0.5f, 0.3f, 0.16f);
                    break;
            }
        }

        /// <summary>A companion that circles the player; <paramref name="colour"/> is 0xRRGGBB. Footprint radius <see cref="OrbiterRadius"/>.</summary>
        public static MeshData Orbiter(OrbiterKind kind, uint colour)
        {
            uint c = colour & 0xFFFFFF;
            if (c == 0) c = Tint.Sky;
            MeshBuilder b = BuildCapped(OrbiterTriangleBudget, mb => OrbiterRecipe(mb, kind, c));
            b.AmbientOcclusion(0.4f);
            b.FitRadius(OrbiterRadius);
            return b.ToMesh();
        }

        private static void OrbiterRecipe(MeshBuilder b, OrbiterKind kind, uint c)
        {
            uint lit = Tint.Glow(Tint.Light(c, 0.3f), 255), dark = Tint.Dark(c, 0.45f);
            switch (kind)
            {
                case OrbiterKind.Blade:
                    b.Radial(3, i =>
                    {
                        b.Colour = Tint.Steel;
                        b.Gradient(Tint.Glow(c, 220));
                        b.Extrude(new[] { 0.1f, 0.1f, 0.3f, 0.2f, 0.56f, 0.6f, 0.34f, 1.0f, 0.06f, 0.6f, -0.1f, 0.2f }, -0.04f, 0.04f, 0.3f, 0.035f, false, true);
                    });
                    b.Colour = dark;
                    b.Coin(0f, 0f, 0f, 0.3f, 0.09f, 10);
                    b.Colour = lit;
                    b.Ball(0f, 0f, 0.08f, 0.13f, 6, 4);
                    break;

                case OrbiterKind.Drone:
                    b.Colour = c;
                    b.Ellipsoid(0f, 0f, 0f, 0.6f, 0.66f, 0.5f, 12, 6);
                    CyclopsEye(b, 0.4f, 0.3f, 0.22f, Tint.Light(c, 0.6f), dark);
                    b.Sym(() =>
                    {
                        b.Colour = Tint.Light(c, 0.3f);
                        b.Ellipsoid(0.78f, -0.06f, 0f, 0.2f, 0.34f, 0.16f, 7, 4);
                        b.Colour = lit;
                        b.Ball(0.78f, -0.4f, 0f, 0.1f, 5, 3);
                    });
                    b.Colour = Tint.Orange;
                    b.Ball(0f, -0.2f, 0.56f, 0.16f, 6, 4);
                    break;

                case OrbiterKind.Satellite:
                    b.Colour = Tint.Steel;
                    b.RBox(0f, 0f, 0f, 0.3f, 0.34f, 0.26f, 0.1f, 2, 1);
                    b.Sym(() =>
                    {
                        b.Colour = dark;
                        b.Box(0.74f, 0f, 0f, 0.36f, 0.26f, 0.025f);
                        b.Colour = lit;
                        b.Box(0.74f, 0f, 0.03f, 0.03f, 0.26f, 0.006f);
                        b.Box(0.74f, 0f, 0.03f, 0.36f, 0.025f, 0.006f);
                    });
                    b.Colour = c;
                    b.LatheY(0f, 0.06f, 10, Cap.None, Cap.None, 0.34f, 0.05f, 0.52f, 0.3f, 0.52f, 0.3f, 0.46f, 0.24f, 0.36f, 0.04f);
                    b.Colour = lit;
                    b.Ball(0f, 0.56f, 0.06f, 0.09f, 5, 3);
                    break;

                case OrbiterKind.Illusion:
                    // A shimmering after-image of a little fighter: all light, no substance.
                    b.Colour = Tint.Glow(c, 170);
                    b.Gradient(Tint.Glow(Tint.Light(c, 0.6f), 255));
                    b.LoftY(8, Cap.Round, Cap.Round, S(0f, -0.7f, 0f, 0.14f, 0.1f), S(0f, -0.1f, 0f, 0.26f, 0.18f), S(0f, 0.9f, 0f, 0.08f, 0.06f));
                    b.Sym(() =>
                    {
                        b.Colour = Tint.Glow(c, 140);
                        b.Wing(6, Cap.None, Cap.Round, 2f, 0.16f, -0.1f, 0f, 0.36f, 0.05f, 0.96f, -0.56f, 0f, 0.1f, 0.02f);
                    });
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Torus(0f, 0f, 0f, 0.96f, 0.025f, 16, 3, 'Z', 0.02f);
                    break;

                default:
                    b.Colour = Tint.Glow(Tint.Light(c, 0.2f), 150);
                    b.Ball(0f, 0f, 0f, 0.56f, 12, 7);
                    b.Colour = lit;
                    b.Torus(0f, 0f, 0f, 0.92f, 0.08f, 6, 4, 'Z', 0.06f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ellipsoid(-0.2f, 0.2f, 0.46f, 0.16f, 0.1f, 0.05f, 5, 2);
                    break;
            }
        }
    }
}
