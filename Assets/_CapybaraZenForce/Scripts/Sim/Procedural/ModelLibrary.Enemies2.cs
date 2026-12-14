using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Enemies — further body plans (see ModelLibrary.Enemies.cs for how ids are resolved)
        // =========================================================================================

        /// <summary>A glossy sweet that rolls along: gumballs, gobstoppers and jawbreakers.</summary>
        private static Anchor EnRoller(MeshBuilder b, Style s)
        {
            bool layered = s.Word("jawbreaker", "gobstopper", "obstacle");
            int v0 = b.VertexCount;
            b.Colour = s.Main;
            b.Ball(0f, 0f, 0f, 0.82f, 18, 10);
            if (layered)
            {
                // Concentric sugar layers, as if it had been licked down on one side.
                uint a = s.Light, c = s.Accent, d = Tint.White;
                b.Paint(v0, (p, col) =>
                {
                    float t = p.Y * 0.8f - p.X * 0.5f + p.Z * 0.2f;
                    int band = (int)MathF.Floor((t + 2f) * 3.4f) & 3;
                    return band == 0 ? col : band == 1 ? a : band == 2 ? d : c;
                });
            }
            else
            {
                uint a = s.Light;
                b.Paint(v0, (p, col) => MathF.Sin(MathF.Atan2(p.Z, p.X) * 3f + p.Y * 3.6f) > 0.3f ? a : col);
            }
            b.Colour = Tint.Glow(Tint.White, 130);
            b.Ellipsoid(-0.34f, -0.06f, 0.7f, 0.2f, 0.12f, 0.05f, 7, 3);
            b.Ellipsoid(-0.12f, -0.26f, 0.76f, 0.07f, 0.05f, 0.03f, 5, 2);
            CreatureEyes(b, s, 0.25f, 0.58f, 0.44f, 0.17f);
            b.Colour = s.Brow;
            b.Capsule(-0.12f, 0.76f, 0.16f, 0.12f, 0.76f, 0.16f, 0.035f, 4);
            if (!layered)
            {
                // Speed streaks behind it.
                b.Colour = Tint.Glow(s.Accent, 150);
                b.Sym(() => b.Blade(P3(0.4f, -0.6f, 0.1f), P3(0.5f, -1.0f, 0.1f), V3.UnitZ, 0.16f, 0.04f, 3, 4));
                b.Blade(P3(0f, -0.74f, 0.2f), P3(0f, -1.06f, 0.2f), V3.UnitZ, 0.14f, 0.04f, 3, 4);
            }
            return new Anchor(0f, 0.82f, -0.8f, 0f, 0.82f, false);
        }

        /// <summary>A bobbing marker buoy with a lamp on top; used by shield and support units.</summary>
        private static Anchor EnBuoy(MeshBuilder b, Style s)
        {
            int v0 = b.VertexCount;
            uint stripe = s.Main;
            b.Colour = Tint.White;
            b.Torus(0f, 0f, 0f, 0.6f, 0.26f, 18, 7);
            b.Paint(v0, (p, col) => ((int)MathF.Floor((MathF.Atan2(p.Y, p.X) + MathX.Pi) / MathX.Tau * 8f + 0.5f) & 1) == 0 ? col : stripe);
            b.Colour = s.Main;
            b.Gradient(s.Light);
            b.LatheZ(0f, 0f, 14, Cap.Flat, Cap.None, -0.12f, 0.52f, 0.34f, 0.4f, 0.62f, 0.22f);
            b.Colour = s.Dark;
            b.Torus(0f, 0f, 0.62f, 0.22f, 0.06f, 12, 4);
            b.Colour = s.Eye;
            b.Ball(0f, 0f, 0.82f, 0.21f, 10, 6);
            b.Colour = s.MetalDark;
            b.Radial(4, i => b.Capsule(0f, 0.22f, 0.64f, 0f, 0.04f, 1.08f, 0.03f, 4), 45f);
            b.Colour = s.Metal;
            b.Ball(0f, 0f, 1.1f, 0.06f, 5, 3);
            MachineEyes(b, s, 0.17f, 0.42f, 0.3f, 0.09f);
            // A ring of bubbles shows what it projects.
            b.Colour = Tint.Glow(Tint.Light(s.Accent, 0.5f), 150);
            b.Radial(6, i => b.Ball(0f, 0.98f, 0.1f + 0.08f * (i & 1), 0.07f + 0.02f * (i % 3), 5, 3), 30f);
            return new Anchor(0f, 1.1f, -0.7f, 0f, 0.8f);
        }

        /// <summary>A hovering standard: crossbar, swallow-tailed cloth and a glowing emblem.</summary>
        private static Anchor EnBanner(MeshBuilder b, Style s)
        {
            // The cloth lies back from the crossbar so it reads from above.
            using (b.Sub())
            {
                b.RotX(14f);
                b.Colour = s.Main;
                b.Gradient(s.Dark);
                b.Extrude(new[] { -0.6f, 0.52f, -0.6f, -0.78f, -0.3f, -0.56f, 0f, -0.84f, 0.3f, -0.56f, 0.6f, -0.78f, 0.6f, 0.52f }, -0.035f, 0.035f);
                b.Colour = s.Accent;
                b.Box(0f, 0.36f, 0.04f, 0.6f, 0.05f, 0.012f);
                b.Sym(() => b.Box(0.54f, -0.1f, 0.04f, 0.04f, 0.5f, 0.012f));
                // Emblem: a grumpy eye inside a crescent.
                b.Colour = s.Eye;
                using (b.At(0f, -0.08f, 0.04f))
                {
                    b.Extrude(Shape2D.Crescent(0.32f, 0.5f, 10), 0f, 0.03f);
                    b.Ball(0.02f, 0f, 0.03f, 0.11f, 7, 3);
                }
                b.Colour = s.Brow;
                b.Capsule(-0.14f, 0.12f, 0.09f, 0.14f, 0.04f, 0.09f, 0.035f, 4);
            }
            b.Colour = Tint.Gold;
            b.Capsule(-0.76f, 0.56f, 0.16f, 0.76f, 0.56f, 0.16f, 0.07f, 7);
            b.Sym(() =>
            {
                b.Colour = s.Eye;
                b.Ball(0.82f, 0.56f, 0.16f, 0.12f, 7, 4);
                b.Colour = Tint.Gold;
                b.Cone(P3(0.82f, 0.64f, 0.16f), P3(0.82f, 0.9f, 0.16f), 0.07f, 5, Cap.None);
            });
            b.Colour = s.MetalDark;
            b.Cyl(P3(0f, 0.56f, 0.16f), P3(0f, 0.56f, -0.3f), 0.06f, 0.05f, 6, Cap.None, Cap.Flat);
            Thruster(b, 0f, 0.5f, -0.34f, 0.14f, s.Eye);
            return new Anchor(0.56f, 0.24f, -0.7f, 0f, 0.8f);
        }

        /// <summary>A chunk of broken space station: bent hull plates, a snapped truss and a flickering light.</summary>
        private static Anchor EnWreck(MeshBuilder b, Style s)
        {
            using (b.Sub())
            {
                b.RotZ(18f);
                b.RotX(10f);
                b.Colour = s.Main;
                b.RBox(0f, 0f, 0f, 0.62f, 0.4f, 0.2f, 0.08f, 2, 1);
                b.Colour = s.Light;
                b.RBox(-0.16f, 0.04f, 0.2f, 0.34f, 0.3f, 0.04f, 0.03f, 1, 1);
                b.Colour = s.Dark;
                b.Box(0.36f, 0f, 0.21f, 0.2f, 0.34f, 0.012f);
                b.Colour = Tint.Glow(s.Accent, 220);
                b.Box(0.36f, 0.12f, 0.225f, 0.14f, 0.03f, 0.008f);
                b.Box(0.36f, -0.06f, 0.225f, 0.14f, 0.03f, 0.008f);
                // Torn end: jagged plates.
                b.Colour = s.MetalDark;
                for (int i = 0; i < 4; i++)
                {
                    float y = -0.3f + 0.2f * i;
                    b.Spike(P3(0.6f, y, 0f), P3(0.8f + 0.12f * Rand(s.Seed, i), y + 0.06f, 0.06f * (i - 1.5f)), 0.1f, 4, 0.2f, 0.8f);
                }
                // Snapped truss.
                b.Colour = s.Metal;
                b.Capsule(-0.6f, 0.2f, 0.06f, -1.0f, 0.3f, 0.1f, 0.04f, 4);
                b.Capsule(-0.6f, -0.2f, 0.06f, -0.96f, -0.14f, 0.1f, 0.04f, 4);
                b.Capsule(-0.74f, 0.24f, 0.07f, -0.86f, -0.16f, 0.09f, 0.03f, 4);
                b.Capsule(-0.98f, 0.3f, 0.1f, -0.94f, -0.14f, 0.1f, 0.03f, 4);
                // Solar panel hanging by a hinge.
                using (b.At(-0.1f, 0.62f, 0.02f))
                {
                    b.RotY(18f);
                    b.Colour = 0x27408B;
                    b.Box(0f, 0f, 0f, 0.34f, 0.2f, 0.018f);
                    b.Colour = Tint.Glow(s.Accent, 120);
                    b.Box(0f, 0f, 0.02f, 0.34f, 0.012f, 0.004f);
                    b.Box(0f, 0f, 0.02f, 0.012f, 0.2f, 0.004f);
                }
            }
            // Loose rubble drifting nearby.
            for (int i = 0; i < 3; i++)
            {
                float a = 2.2f + i * 1.3f;
                int v0 = b.VertexCount, i0 = b.IndexCount;
                b.Colour = i == 1 ? s.Light : s.Dark;
                V3 c = P3(MathF.Cos(a) * 0.74f, MathF.Sin(a) * 0.62f, 0.05f * i);
                b.Ellipsoid(c.X, c.Y, c.Z, 0.12f, 0.09f, 0.08f, 5, 3);
                b.Displace(v0, i0, c, 0.3f, 9f, s.Seed + (uint)i, true);
            }
            return new Anchor(0f, 0.26f, -0.5f, 0f, 0.7f);
        }
    }
}
