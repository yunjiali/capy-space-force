using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Capybara pilots
        //
        //  The capybara has to read as a capybara at a glance: a barrel body, a long head with a big
        //  blunt rectangular muzzle, small round ears set far back, tiny half-lidded eyes set high,
        //  warm brown fur with a paler muzzle and belly, and no visible tail.
        //
        //  Head space: origin at the neck, facing +Y, Z up. The crown of the head is at z ≈ 0.47,
        //  the muzzle tip at y ≈ 0.47 and the ears at (±0.15, −0.13, 0.46).
        // =========================================================================================

        /// <summary>Where the head joins the body in <see cref="Pilot"/> space (origin at the hips).</summary>
        public static Mount PilotNeck => new Mount(0f, 0.03f, 0.34f, 1f);

        private static readonly float[] HeadY = { -0.20f, -0.08f, 0.07f, 0.20f, 0.33f, 0.42f, 0.465f };
        private static readonly float[] HeadZ = { 0.270f, 0.275f, 0.270f, 0.255f, 0.245f, 0.240f, 0.236f };
        private static readonly float[] HeadW = { 0.175f, 0.230f, 0.225f, 0.200f, 0.185f, 0.170f, 0.125f };
        private static readonly float[] HeadH = { 0.160f, 0.200f, 0.195f, 0.170f, 0.155f, 0.140f, 0.100f };
        private static readonly float[] HeadE = { 2.6f, 2.8f, 3.0f, 3.4f, 3.8f, 4.0f, 3.4f };

        private struct Look
        {
            public uint Fur, FurLight, FurDark;
            public bool EyesClosed, BigSmile;
            public int Outfit;
        }

        private const int OutfitOrange = 0, OutfitBamboo = 1, OutfitCoconut = 2, OutfitMedic = 3, OutfitAviator = 4, OutfitRainbow = 5,
            OutfitFrost = 6, OutfitPhoenix = 7, OutfitNebula = 8, OutfitGardener = 9, OutfitDream = 10, OutfitMonarch = 11, OutfitGuardian = 12,
            OutfitCount = 13;

        private static Look LookFor(PilotDef def)
        {
            string id = def != null ? def.Id : null;
            string[] t = Tokens(id);
            Look l;
            l.Fur = Tint.Fur; l.FurLight = Tint.FurLight; l.FurDark = Tint.FurDark;
            l.EyesClosed = false; l.BigSmile = false;
            if (t.Length == 0 || Has(t, "classic", "orange", "clementine")) l.Outfit = OutfitOrange;
            else if (Has(t, "bamboo", "scout", "ninja")) l.Outfit = OutfitBamboo;
            else if (Has(t, "coconut", "chief", "pirate")) l.Outfit = OutfitCoconut;
            else if (Has(t, "bubble", "medic", "scientist")) l.Outfit = OutfitMedic;
            else if (Has(t, "thunder", "aviator", "cyber", "spark")) l.Outfit = OutfitAviator;
            else if (Has(t, "rainbow", "dancer", "prism")) l.Outfit = OutfitRainbow;
            else if (Has(t, "frost", "arctic", "snow", "sage")) l.Outfit = OutfitFrost;
            else if (Has(t, "phoenix", "daredevil", "dragon", "flame")) l.Outfit = OutfitPhoenix;
            else if (Has(t, "nebula", "astronaut", "cosmic", "space")) l.Outfit = OutfitNebula;
            else if (Has(t, "forest", "gardener", "leaf")) l.Outfit = OutfitGardener;
            else if (Has(t, "dream", "weaver", "wizard", "luna")) l.Outfit = OutfitDream;
            else if (Has(t, "solar", "monarch", "royal", "king", "queen")) l.Outfit = OutfitMonarch;
            else if (Has(t, "golden", "guardian", "zen")) l.Outfit = OutfitGuardian;
            else l.Outfit = Pick(Hashing.Of(id), 1, OutfitCount);

            if (l.Outfit == OutfitDream) l.EyesClosed = true;
            if (l.Outfit == OutfitMonarch) l.BigSmile = true;
            if (l.Outfit == OutfitGuardian) { l.Fur = 0xC89A58; l.FurLight = 0xEFD3A0; l.FurDark = 0x9C7040; }
            if (l.Outfit == OutfitFrost) { l.Fur = 0xB9875A; l.FurLight = 0xE6C39A; }
            if (l.Outfit == OutfitPhoenix) { l.Fur = 0xA86E42; }
            if (l.Outfit == OutfitMonarch) { l.Fur = 0xA57650; l.FurLight = 0xE0BE96; }
            return l;
        }

        /// <summary>A whole seated chibi capybara in this pilot's outfit; origin at the hips, about one unit tall, facing +Y.</summary>
        public static MeshData Pilot(PilotDef def)
        {
            Look look = LookFor(def);
            MeshBuilder b = BuildCapped(PilotTriangleBudget, mb =>
            {
                CapyBody(mb, look);
                Mount neck = PilotNeck;
                using (mb.At(neck.X, neck.Y, neck.Z))
                {
                    CapyHead(mb, look);
                    OutfitHead(mb, look);
                    OutfitNeck(mb, look, true);
                }
                OutfitBody(mb, look);
            });
            return Finish(b, 0.55f, 0.2f);
        }

        /// <summary>Head and shoulders only, for the cockpit; origin at the neck, facing +Y.</summary>
        public static MeshData PilotBust(PilotDef def)
        {
            Look look = LookFor(def);
            MeshBuilder b = BuildCapped(BustTriangleBudget, mb =>
            {
                mb.Colour = look.Fur;
                mb.Ellipsoid(0f, -0.03f, -0.10f, 0.27f, 0.22f, 0.16f, 12, 5, 'Z', -40f, 90f, Cap.Flat, Cap.Flat);
                CapyHead(mb, look);
                OutfitHead(mb, look);
                OutfitNeck(mb, look, false);
            });
            return Finish(b, 0.55f, 0.1f);
        }

        // ---- anatomy --------------------------------------------------------------------------------

        /// <summary>A point on the head surface at depth <paramref name="y"/> and angle (degrees from +X towards +Z), pushed out by <paramref name="lift"/>.</summary>
        private static V3 HeadSurface(float y, float degrees, float lift = 0f)
        {
            int n = HeadY.Length, i = 0;
            while (i < n - 2 && y > HeadY[i + 1]) i++;
            float t = MathX.Clamp01((y - HeadY[i]) / (HeadY[i + 1] - HeadY[i]));
            float w = MathX.Lerp(HeadW[i], HeadW[i + 1], t) + lift, h = MathX.Lerp(HeadH[i], HeadH[i + 1], t) + lift;
            float zc = MathX.Lerp(HeadZ[i], HeadZ[i + 1], t), e = 2f / MathX.Lerp(HeadE[i], HeadE[i + 1], t);
            float a = degrees * MathX.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a);
            return new V3(w * MathX.Sign(c) * MathF.Pow(MathF.Abs(c), e), y, zc + h * MathX.Sign(s) * MathF.Pow(MathF.Abs(s), e));
        }

        private static void CapyHead(MeshBuilder b, Look l)
        {
            // Skull and muzzle in one loft: long, deep and blunt, paler towards the nose.
            Sec[] secs = new Sec[HeadY.Length];
            for (int i = 0; i < secs.Length; i++)
            {
                float pale = MathX.Clamp01((HeadY[i] - 0.14f) / 0.2f);
                secs[i] = S(0f, HeadY[i], HeadZ[i], HeadW[i], HeadH[i], HeadE[i]).Paint(Tint.Mix(l.Fur, l.FurLight, pale));
            }
            b.Colour = l.Fur;
            b.LoftRounded(V3.UnitX, V3.UnitZ, 14, Cap.Round, Cap.Soft, 0.5f, 1f, secs);

            // Nose pad with nostrils, and the cleft that runs down into a small contented smile.
            b.Colour = Tint.Nose;
            b.Ellipsoid(0f, 0.452f, 0.292f, 0.082f, 0.034f, 0.05f, 8, 4);
            b.Colour = Tint.Ink;
            b.Sym(() => b.Ball(0.04f, 0.478f, 0.305f, 0.016f, 5, 2));
            float smile = l.BigSmile ? 1.5f : 1f;
            b.Tube(new[]
            {
                P3(-0.07f * smile, 0.452f, 0.19f + 0.012f * smile), P3(-0.035f * smile, 0.468f, 0.172f), P3(0f, 0.472f, 0.186f),
                P3(0.035f * smile, 0.468f, 0.172f), P3(0.07f * smile, 0.452f, 0.19f + 0.012f * smile)
            }, 0.0075f, 0.0075f, 4, Cap.Point, Cap.Point);
            b.Capsule(0f, 0.474f, 0.19f, 0f, 0.476f, 0.25f, 0.0065f, 4);

            // Small round ears set far back, with a darker hollow.
            b.Sym(() =>
            {
                using (b.At(0.15f, -0.13f, 0.455f))
                {
                    b.RotZ(-18f);
                    b.RotY(18f);
                    b.Colour = l.FurDark;
                    b.Ellipsoid(0f, 0f, 0.012f, 0.064f, 0.032f, 0.066f, 8, 4);
                    b.Colour = Tint.Mix(l.FurDark, 0x5A3328, 0.6f);
                    b.Ellipsoid(0f, 0.02f, 0.014f, 0.04f, 0.018f, 0.042f, 6, 3);
                }
            });

            // Tiny bright eyes set high, with a heavy, thoroughly relaxed eyelid.
            b.Sym(() =>
            {
                if (l.EyesClosed)
                {
                    b.Colour = Tint.Ink;
                    b.Tube(new[] { P3(0.172f, 0.062f, 0.392f), P3(0.196f, 0.1f, 0.372f), P3(0.184f, 0.142f, 0.392f) }, 0.009f, 0.009f, 4, Cap.Point, Cap.Point, 2);
                }
                else
                {
                    b.Colour = Tint.Ink;
                    b.Ellipsoid(0.186f, 0.1f, 0.382f, 0.034f, 0.042f, 0.042f, 6, 4);
                    b.Colour = Tint.Glow(Tint.White, 110);
                    b.Ball(0.203f, 0.118f, 0.4f, 0.013f, 5, 2);
                    b.Colour = Tint.Mix(l.Fur, l.FurDark, 0.55f);
                    using (b.At(0.184f, 0.098f, 0.412f))
                    {
                        b.RotY(-28f);
                        b.Ellipsoid(0f, 0f, 0f, 0.046f, 0.052f, 0.02f, 6, 3);
                    }
                }
            });
        }

        private static void CapyBody(MeshBuilder b, Look l)
        {
            // Barrel body, widest low down, seated.
            b.Colour = l.Fur;
            b.LoftRounded(V3.UnitX, V3.UnitY, 16, Cap.Round, Cap.Round, 0.35f, 1f,
                S(0f, -0.02f, -0.19f, 0.22f, 0.2f), S(0f, -0.02f, -0.08f, 0.31f, 0.29f), S(0f, -0.02f, 0.1f, 0.3f, 0.27f),
                S(0f, -0.01f, 0.26f, 0.235f, 0.21f), S(0f, 0f, 0.36f, 0.17f, 0.15f));
            b.Colour = l.FurLight;
            b.Ellipsoid(0f, 0.15f, 0.03f, 0.2f, 0.13f, 0.22f, 10, 5);

            b.Sym(() =>
            {
                // Front paws resting on the belly.
                b.Colour = l.Fur;
                b.Capsule(P3(0.24f, 0.08f, 0.2f), P3(0.16f, 0.27f, 0.06f), 0.07f, 0.058f, 8);
                b.Colour = l.FurDark;
                b.Ellipsoid(0.155f, 0.295f, 0.045f, 0.05f, 0.04f, 0.045f, 6, 3);
                // Short hind legs sticking out in front.
                b.Colour = l.Fur;
                b.Ellipsoid(0.22f, 0.06f, -0.13f, 0.13f, 0.16f, 0.12f, 8, 4);
                b.Capsule(P3(0.2f, 0.14f, -0.16f), P3(0.215f, 0.33f, -0.175f), 0.075f, 0.068f, 8);
                b.Colour = l.FurDark;
                b.Ellipsoid(0.215f, 0.375f, -0.17f, 0.06f, 0.04f, 0.062f, 6, 3);
            });
        }

        // ---- outfits --------------------------------------------------------------------------------

        private static void Scarf(MeshBuilder b, uint colour, float thickness = 0.05f)
        {
            b.Colour = colour;
            using (b.At(0f, 0.02f, 0.03f))
            {
                b.Scale(1f, 0.92f, 1f);
                b.Torus(0f, 0f, 0f, 0.2f, thickness, 12, 5, 'Z', thickness * 0.8f);
            }
        }

        private static void Goggles(MeshBuilder b, float y, float z, uint lens, uint rim)
        {
            b.Sym(() =>
            {
                b.Colour = rim;
                b.Cyl(P3(0.085f, y - 0.03f, z), P3(0.085f, y + 0.035f, z), 0.062f, 0.066f, 8, Cap.None, Cap.Flat);
                b.Colour = lens;
                b.Ellipsoid(0.085f, y + 0.03f, z, 0.052f, 0.03f, 0.052f, 8, 3, 'Y', 0f, 90f, Cap.None, Cap.None);
            });
            b.Colour = rim;
            b.Capsule(-0.03f, y, z, 0.03f, y, z, 0.016f, 4);
        }

        private static void OutfitHead(MeshBuilder b, Look l)
        {
            switch (l.Outfit)
            {
                case OutfitOrange:
                {
                    // The squadron mascot touch: a perfectly balanced orange.
                    b.Colour = Tint.Orange;
                    b.Ellipsoid(0f, -0.03f, 0.572f, 0.128f, 0.128f, 0.114f, 12, 6);
                    b.Colour = Tint.OrangeDeep;
                    b.Ellipsoid(0f, -0.03f, 0.682f, 0.03f, 0.03f, 0.008f, 6, 2);
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(0f, -0.03f, 0.68f), P3(0.004f, -0.034f, 0.722f), 0.014f, 0.01f, 5, Cap.None, Cap.Flat);
                    Leaf(b, P3(0f, -0.03f, 0.7f), P3(0.13f, -0.07f, 0.715f), 0.08f, Tint.Leaf);
                    break;
                }
                case OutfitBamboo:
                {
                    // Conical bamboo hat, perched so the ears still show behind the rim.
                    b.Colour = 0xDCC680;
                    b.LatheZ(0f, 0.02f, 14, Cap.Flat, Cap.None, 0.445f, 0.2f, 0.465f, 0.205f, 0.465f, 0.205f, 0.6f, 0.03f, 0.615f, 0f);
                    b.Colour = Tint.Leaf;
                    b.Torus(0f, 0.02f, 0.505f, 0.15f, 0.016f, 12, 4);
                    b.Colour = Tint.LeafDark;
                    b.Ball(0f, 0.02f, 0.615f, 0.022f, 5, 3);
                    // A lucky bamboo stalk to chew.
                    b.Colour = 0x8CCB5E;
                    b.Cyl(P3(-0.13f, 0.455f, 0.205f), P3(0.24f, 0.475f, 0.235f), 0.016f, 0.014f, 5, Cap.Flat, Cap.Flat);
                    b.Colour = Tint.LeafDark;
                    b.Torus(0.12f, 0.468f, 0.225f, 0.017f, 0.006f, 6, 4, 'X');
                    Leaf(b, P3(0.24f, 0.475f, 0.235f), P3(0.34f, 0.44f, 0.29f), 0.06f, Tint.Leaf);
                    break;
                }
                case OutfitCoconut:
                {
                    // Half a coconut shell for a helmet, white flesh showing at the rim, goggles pushed up.
                    b.Colour = 0x6E4A32;
                    b.Dome(0f, -0.04f, 0.395f, 0.222f, 0.235f, 0.135f, 12, 4, 'Z', Cap.None);
                    b.Colour = 0xFFF6E3;
                    using (b.At(0f, -0.04f, 0.4f))
                    {
                        b.Scale(1f, 1.06f, 1f);
                        b.Torus(0f, 0f, 0f, 0.213f, 0.02f, 14, 4);
                    }
                    // A tuft of husk fibre on the crown.
                    b.Colour = 0x8A6548;
                    for (int i = 0; i < 3; i++) b.Cone(P3(-0.03f + 0.03f * i, -0.07f, 0.52f), P3(-0.06f + 0.06f * i, -0.11f, 0.585f), 0.022f, 4, Cap.None);
                    Goggles(b, 0.19f, 0.455f, Tint.Glow(Tint.Glass, 70), Tint.Gunmetal);
                    break;
                }
                case OutfitMedic:
                {
                    // Neat white cap with a friendly aqua plus, and a few stray bubbles.
                    b.Colour = Tint.White;
                    b.LatheZ(0f, 0.01f, 12, Cap.None, Cap.Soft, 0.44f, 0.15f, 0.47f, 0.158f, 0.52f, 0.15f, 0.535f, 0.12f);
                    b.Colour = 0x39C2D7;
                    using (b.At(0f, 0.01f, 0.535f))
                        b.Extrude(Shape2D.Plus(0.16f, 0.055f), 0f, 0.012f);
                    b.Colour = Tint.Glow(0xC8F4FF, 90);
                    b.Ball(0.215f, -0.08f, 0.575f, 0.05f, 8, 4);
                    b.Ball(0.285f, 0.01f, 0.51f, 0.032f, 6, 3);
                    b.Ball(0.15f, -0.19f, 0.635f, 0.024f, 6, 3);
                    b.Colour = Tint.Glow(Tint.White, 200);
                    b.Ball(0.235f, -0.065f, 0.605f, 0.013f, 5, 2);
                    break;
                }
                case OutfitAviator:
                {
                    // Leather flying cap, amber goggles, and a lightning bolt for luck.
                    b.Colour = 0x34518A;
                    b.Dome(0f, -0.04f, 0.4f, 0.224f, 0.236f, 0.115f, 12, 4, 'Z', Cap.None);
                    b.Colour = 0x243A66;
                    using (b.At(0f, -0.04f, 0.404f))
                    {
                        b.Scale(1f, 1.06f, 1f);
                        b.Torus(0f, 0f, 0f, 0.216f, 0.018f, 14, 4);
                    }
                    Goggles(b, 0.19f, 0.455f, Tint.Glow(0xFFD84D, 150), 0x4A3B2E);
                    b.Colour = Tint.Glow(0xFFE14D, 170);
                    using (b.At(0f, -0.07f, 0.522f, 180f))
                        b.Extrude(Shape2D.Bolt(0.13f, 0.24f), -0.012f, 0.012f);
                    // Whiskers permanently frizzy.
                    b.Colour = 0xFFF2C4;
                    b.Sym(() =>
                    {
                        b.Cone(P3(0.175f, 0.33f, 0.25f), P3(0.3f, 0.36f, 0.3f), 0.011f, 4, Cap.None);
                        b.Cone(P3(0.178f, 0.33f, 0.225f), P3(0.31f, 0.33f, 0.21f), 0.011f, 4, Cap.None);
                        b.Cone(P3(0.175f, 0.33f, 0.2f), P3(0.29f, 0.36f, 0.14f), 0.011f, 4, Cap.None);
                    });
                    break;
                }
                case OutfitRainbow:
                {
                    // A rainbow headband, stripe after stripe from brow to crown, and a bow by one ear.
                    uint[] stripes = { 0xFF5A5F, 0xFFB03A, 0xFFE75C, 0x5FD36A, 0x4FA8FF, 0xA56BFF };
                    for (int k = 0; k < stripes.Length; k++)
                    {
                        float y = 0.135f - k * 0.04f;
                        List<V3> arc = new List<V3>();
                        for (int i = 0; i <= 6; i++) arc.Add(HeadSurface(y, 18f + 144f * i / 6f, 0.008f));
                        b.Colour = stripes[k];
                        b.Tube(arc, 0.022f, 0.022f, 4, Cap.Point, Cap.Point, 0, 0.55f);
                    }
                    b.Colour = Tint.Pink;
                    using (b.At(-0.19f, -0.1f, 0.5f))
                    {
                        b.RotZ(20f);
                        b.Ellipsoid(-0.055f, 0f, 0.01f, 0.06f, 0.03f, 0.045f, 6, 3);
                        b.Ellipsoid(0.055f, 0f, 0.01f, 0.06f, 0.03f, 0.045f, 6, 3);
                        b.Colour = 0xFF5C93;
                        b.Ball(0f, 0f, 0.01f, 0.026f, 6, 3);
                    }
                    break;
                }
                case OutfitFrost:
                {
                    // Bobble hat perched between the ears.
                    b.Colour = 0x86D2F2;
                    b.LatheZ(0f, 0.01f, 12, Cap.None, Cap.Round, 0.43f, 0.17f, 0.5f, 0.165f, 0.57f, 0.125f, 0.615f, 0.07f);
                    b.Colour = Tint.White;
                    b.Torus(0f, 0.01f, 0.45f, 0.168f, 0.034f, 12, 5);
                    b.Ball(0f, 0.01f, 0.68f, 0.058f, 8, 4);
                    b.Colour = Tint.Glow(0xD9F6FF, 120);
                    b.Spike(P3(0.1f, 0.1f, 0.55f), P3(0.16f, 0.17f, 0.6f), 0.022f, 4);
                    break;
                }
                case OutfitPhoenix:
                {
                    // Scarlet daredevil helmet with a crest of flame; the ears poke through.
                    b.Colour = 0xE5412F;
                    b.Dome(0f, -0.04f, 0.4f, 0.224f, 0.236f, 0.118f, 12, 4, 'Z', Cap.None);
                    b.Colour = 0xFFD24D;
                    b.Capsule(0f, 0.17f, 0.425f, 0f, -0.25f, 0.425f, 0.03f, 6);
                    b.Colour = 0x2B2F3A;
                    b.Tube(new[] { HeadSurface(0.16f, 28f, 0.012f), HeadSurface(0.16f, 62f, 0.014f), HeadSurface(0.16f, 90f, 0.016f), HeadSurface(0.16f, 118f, 0.014f), HeadSurface(0.16f, 152f, 0.012f) },
                        0.024f, 0.024f, 4, Cap.Point, Cap.Point, 0, 0.5f);
                    Flame(b, P3(0f, 0.1f, 0.5f), P3(0f, -0.02f, 0.72f), 0.1f, 0xFF7A1A, 0xFFE066, V3.UnitX);
                    Flame(b, P3(0f, -0.03f, 0.5f), P3(0f, -0.18f, 0.69f), 0.09f, 0xFF7A1A, 0xFFE066, V3.UnitX);
                    Flame(b, P3(0f, -0.15f, 0.48f), P3(0f, -0.31f, 0.61f), 0.08f, 0xFF5A1A, 0xFFD24D, V3.UnitX);
                    break;
                }
                case OutfitNebula:
                {
                    // Deely-bopper antennae tipped with little stars, and a ringed planet riding on top.
                    b.Colour = 0x7E57C2;
                    b.Ellipsoid(0f, -0.03f, 0.525f, 0.075f, 0.075f, 0.068f, 8, 5);
                    b.Colour = Tint.Glow(0x80DEEA, 150);
                    using (b.At(0f, -0.03f, 0.525f))
                    {
                        b.RotX(18f);
                        b.RotY(12f);
                        b.Torus(0f, 0f, 0f, 0.118f, 0.014f, 12, 4, 'Z', 0.008f);
                    }
                    b.Sym(() =>
                    {
                        b.Colour = Tint.SteelDark;
                        b.Tube(new[] { P3(0.09f, 0.06f, 0.455f), P3(0.13f, 0.1f, 0.56f), P3(0.19f, 0.12f, 0.62f) }, 0.009f, 0.009f, 4, Cap.None, Cap.None, 2);
                        StarShape(b, 0.2f, 0.125f, 0.635f, 0.045f, 0.012f, Tint.Glow(0xFFF3A0, 255));
                    });
                    break;
                }
                case OutfitGardener:
                {
                    // Straw sun hat with a flower and a new sprout.
                    b.Colour = 0xE6CB80;
                    b.LatheZ(0f, 0.035f, 14, Cap.Flat, Cap.Round, 0.455f, 0.235f, 0.47f, 0.232f, 0.47f, 0.232f, 0.478f, 0.14f, 0.54f, 0.125f, 0.57f, 0.08f);
                    b.Colour = Tint.Leaf;
                    b.Torus(0f, 0.035f, 0.488f, 0.138f, 0.014f, 12, 4);
                    using (b.At(0.13f, 0.12f, 0.488f))
                    {
                        b.Colour = 0xFF8FB3;
                        b.Radial(5, i => b.Ellipsoid(0.04f, 0f, 0f, 0.032f, 0.022f, 0.012f, 5, 2));
                        b.Colour = Tint.Glow(0xFFE14D, 90);
                        b.Ball(0f, 0f, 0.008f, 0.02f, 5, 2);
                    }
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(-0.04f, 0f, 0.56f), P3(-0.05f, -0.01f, 0.63f), 0.01f, 0.008f, 4, Cap.None, Cap.None);
                    Leaf(b, P3(-0.05f, -0.01f, 0.63f), P3(-0.14f, 0.03f, 0.67f), 0.06f, Tint.Leaf);
                    Leaf(b, P3(-0.05f, -0.01f, 0.63f), P3(0.02f, -0.07f, 0.69f), 0.055f, 0x7BD44A);
                    break;
                }
                case OutfitDream:
                {
                    // A floppy night-cap that droops to one side, ending in a little star.
                    b.Colour = 0x7C68C8;
                    b.Tube(new[] { P3(0f, 0.01f, 0.43f), P3(0f, 0f, 0.53f), P3(0.06f, -0.04f, 0.63f), P3(0.17f, -0.1f, 0.68f), P3(0.28f, -0.15f, 0.63f), P3(0.33f, -0.17f, 0.55f) },
                        new[] { 0.172f, 0.15f, 0.105f, 0.068f, 0.04f, 0.022f }, 10, Cap.None, Cap.Round, 2);
                    b.Colour = 0xFFF3C4;
                    b.Torus(0f, 0.01f, 0.445f, 0.166f, 0.03f, 12, 5);
                    StarShape(b, 0.335f, -0.172f, 0.5f, 0.058f, 0.014f, Tint.Glow(0xFFF3A0, 255), 5, 20f);
                    b.Colour = Tint.Glow(0xFFF3A0, 160);
                    b.Sym(() => b.Ball(0.07f, 0.07f, 0.535f, 0.014f, 4, 2));
                    break;
                }
                case OutfitMonarch:
                {
                    // A tiny crown, worn with enormous dignity.
                    uint gold = Tint.Glow(Tint.Gold, 40);
                    b.Colour = gold;
                    b.LatheZ(0f, -0.02f, 10, Cap.None, Cap.None, 0.452f, 0.105f, 0.47f, 0.112f, 0.52f, 0.108f, 0.52f, 0.108f, 0.515f, 0.085f, 0.47f, 0.085f);
                    using (b.At(0f, -0.02f, 0f))
                    {
                        b.Radial(5, i =>
                        {
                            b.Colour = gold;
                            b.Cone(P3(0f, 0.098f, 0.515f), P3(0f, 0.11f, 0.6f), 0.034f, 5, Cap.None);
                            b.Colour = Tint.Glow(i % 2 == 0 ? 0xFF4D6Du : 0x4DD2FFu, 180);
                            b.Ball(0f, 0.112f, 0.602f, 0.017f, 5, 2);
                        }, 0f);
                    }
                    b.Colour = 0xB3263A;
                    b.Ellipsoid(0f, -0.02f, 0.5f, 0.088f, 0.088f, 0.05f, 8, 3);
                    break;
                }
                default:
                {
                    // Keeper of the Great Zen Orange: a golden orange under a quiet halo.
                    b.Colour = Tint.Glow(0xFFC23D, 120);
                    b.Ellipsoid(0f, -0.03f, 0.548f, 0.1f, 0.1f, 0.09f, 10, 5);
                    Leaf(b, P3(0f, -0.03f, 0.63f), P3(0.1f, -0.06f, 0.65f), 0.065f, 0xD9B84A);
                    b.Colour = Tint.Glow(0xFFE89A, 235);
                    b.Torus(0f, -0.03f, 0.7f, 0.17f, 0.016f, 16, 4, 'Z', 0.012f);
                    break;
                }
            }
        }

        /// <summary>Things worn round the neck. The full figure gets the longer, more theatrical versions.</summary>
        private static void OutfitNeck(MeshBuilder b, Look l, bool full)
        {
            switch (l.Outfit)
            {
                case OutfitOrange:
                    Scarf(b, Tint.Cream);
                    b.Colour = Tint.Cream;
                    b.Blade(P3(-0.1f, -0.16f, 0.03f), P3(-0.2f, -0.4f, -0.03f), V3.UnitZ, 0.11f, 0.025f, 3, 5);
                    break;
                case OutfitBamboo:
                    Scarf(b, 0x5FB85A, 0.045f);
                    break;
                case OutfitCoconut:
                    Scarf(b, 0xF2E2C0, 0.04f);
                    break;
                case OutfitMedic:
                    Scarf(b, 0x39C2D7, 0.045f);
                    break;
                case OutfitAviator:
                    Scarf(b, 0xFFE14D);
                    b.Colour = 0xFFE14D;
                    using (b.At(0.02f, -0.17f, 0.02f, 8f))
                        b.Extrude(Shape2D.Bolt(0.2f, 0.4f), -0.012f, 0.012f);
                    break;
                case OutfitRainbow:
                    Scarf(b, 0xFFF3F8, 0.04f);
                    break;
                case OutfitFrost:
                    Scarf(b, Tint.White, 0.062f);
                    b.Colour = 0x86D2F2;
                    b.Capsule(P3(0.1f, 0.19f, 0.02f), P3(0.13f, 0.22f, -0.16f), 0.05f, 0.045f, 6);
                    break;
                case OutfitPhoenix:
                    Scarf(b, 0xFFD24D, 0.04f);
                    break;
                case OutfitNebula:
                    b.Colour = Tint.White;
                    b.Torus(0f, 0.02f, 0.02f, 0.235f, 0.05f, 14, 5, 'Z', 0.04f);
                    b.Colour = 0x7E57C2;
                    b.Torus(0f, 0.02f, 0.05f, 0.21f, 0.022f, 14, 4);
                    break;
                case OutfitGardener:
                    Scarf(b, 0x4FA65B, 0.045f);
                    break;
                case OutfitDream:
                    Scarf(b, 0xFFF3C4, 0.04f);
                    b.Colour = Tint.Glow(0xFFE89A, 150);
                    using (b.At(0f, 0.215f, -0.03f))
                    {
                        b.RotX(70f);
                        b.Extrude(Shape2D.Crescent(0.05f, 0.5f, 6), -0.01f, 0.01f);
                    }
                    break;
                case OutfitMonarch:
                    // Ermine collar.
                    b.Colour = Tint.White;
                    b.Torus(0f, 0.02f, 0.02f, 0.215f, 0.065f, 14, 5, 'Z', 0.05f);
                    b.Colour = Tint.Ink;
                    using (b.At(0f, 0.02f, 0.02f))
                        b.Radial(6, i => b.Ball(0f, 0.262f, 0.034f, 0.016f, 4, 2), 15f);
                    break;
                default:
                    Scarf(b, 0xFFF6DC, 0.05f);
                    b.Colour = Tint.Glow(Tint.Gold, 60);
                    b.Torus(0f, 0.02f, 0.06f, 0.2f, 0.016f, 14, 4);
                    break;
            }
        }

        /// <summary>Whole-figure extras, in hips space.</summary>
        private static void OutfitBody(MeshBuilder b, Look l)
        {
            switch (l.Outfit)
            {
                case OutfitOrange:
                {
                    // A tall glass of orange juice with a straw: stay calm.
                    using (b.At(-0.13f, 0.34f, 0.07f))
                    {
                        b.Colour = Tint.Glow(0xE8F6FF, 30);
                        b.LatheZ(0f, 0f, 8, Cap.Flat, Cap.None, -0.07f, 0.04f, 0.07f, 0.052f);
                        b.Colour = Tint.Glow(Tint.Orange, 60);
                        b.LatheZ(0f, 0f, 8, Cap.None, Cap.Flat, 0.02f, 0.05f, 0.058f, 0.05f);
                        b.Colour = Tint.Red;
                        b.Cyl(P3(0.01f, 0f, 0.02f), P3(0.05f, 0.01f, 0.16f), 0.008f, 0.008f, 4, Cap.None, Cap.Flat);
                    }
                    break;
                }
                case OutfitBamboo:
                    b.Colour = 0x8CCB5E;
                    b.Cyl(P3(0.3f, -0.12f, -0.2f), P3(0.36f, -0.2f, 0.62f), 0.022f, 0.02f, 5, Cap.Flat, Cap.Flat);
                    Leaf(b, P3(0.355f, -0.19f, 0.5f), P3(0.47f, -0.22f, 0.56f), 0.07f, Tint.Leaf);
                    break;
                case OutfitCoconut:
                    b.Colour = 0x6E4A32;
                    b.Ball(-0.14f, 0.33f, 0.08f, 0.075f, 8, 5);
                    b.Colour = 0x4A2F20;
                    b.Ball(-0.14f, 0.385f, 0.12f, 0.016f, 4, 2);
                    break;
                case OutfitMedic:
                    b.Colour = Tint.White;
                    b.RBox(0f, 0.26f, 0.0f, 0.085f, 0.03f, 0.07f, 0.02f, 2, 1);
                    b.Colour = 0x39C2D7;
                    using (b.At(0f, 0.292f, 0f))
                    {
                        b.RotX(90f);
                        b.Extrude(Shape2D.Plus(0.09f, 0.03f), -0.004f, 0.006f);
                    }
                    break;
                case OutfitFrost:
                    b.Colour = Tint.Glow(0xCFF4FF, 110);
                    b.Spike(P3(-0.15f, 0.31f, 0.0f), P3(-0.15f, 0.33f, 0.2f), 0.035f, 5);
                    break;
                case OutfitGardener:
                    b.Colour = 0xC56B3E;
                    b.LatheZ(-0.14f, 0.33f, 8, Cap.Flat, Cap.Flat, -0.02f, 0.045f, 0.07f, 0.062f);
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(-0.14f, 0.33f, 0.07f), P3(-0.14f, 0.33f, 0.15f), 0.008f, 0.006f, 4, Cap.None, Cap.None);
                    Leaf(b, P3(-0.14f, 0.33f, 0.14f), P3(-0.2f, 0.36f, 0.19f), 0.05f, Tint.Leaf);
                    Leaf(b, P3(-0.14f, 0.33f, 0.14f), P3(-0.08f, 0.3f, 0.2f), 0.05f, 0x7BD44A);
                    break;
                case OutfitDream:
                    // A pillow to lean on.
                    b.Colour = 0xFFF3F8;
                    b.Pillow(0f, -0.33f, -0.08f, 0.24f, 0.1f, 0.16f, 3.4f, 2.6f, 8, 4);
                    break;
                case OutfitMonarch:
                    b.Colour = 0xB3263A;
                    b.LoftZ(10, Cap.None, Cap.None,
                        S(0f, -0.2f, 0.33f, 0.2f, 0.07f), S(0f, -0.3f, 0.1f, 0.3f, 0.07f), S(0f, -0.36f, -0.2f, 0.37f, 0.06f));
                    break;
                case OutfitGuardian:
                    b.Colour = Tint.Glow(0xFFC23D, 150);
                    b.Ellipsoid(0f, 0.3f, 0.07f, 0.075f, 0.075f, 0.068f, 8, 5);
                    Leaf(b, P3(0f, 0.3f, 0.135f), P3(0.07f, 0.29f, 0.16f), 0.05f, 0xD9B84A);
                    break;
                case OutfitNebula:
                    b.Colour = Tint.White;
                    b.RBox(0f, -0.27f, 0.12f, 0.14f, 0.07f, 0.16f, 0.05f, 2, 1);
                    b.Colour = Tint.Glow(0x80DEEA, 200);
                    b.Sym(() => b.Ball(0.07f, -0.32f, 0.2f, 0.022f, 5, 2));
                    break;
                case OutfitAviator:
                case OutfitRainbow:
                case OutfitPhoenix:
                default:
                    break;
            }
        }
    }
}
