using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Boss modules: claws, cannons, weak points, armour plates …
        //
        //  A module's shape comes from the words in its name ("Left Claw", "Juice Tank", "Tail
        //  Cannon"), then from its mesh id, so new bosses get sensible parts without new code.
        //  Modules are authored at unit radius with their business end towards +Y, centred on the
        //  origin, then fitted to the module's collision radius. One-sided parts (claws, wings,
        //  mittens) are authored for the model's +X side and mirrored for the other.
        // =========================================================================================

        private enum ModKind
        {
            Claw, Talon, Saw, Tank, Belly, Rattle, Coil, Flower, Gatling, Cannon, Mortar, Rack, Jaws, Plate, Shield, Stinger, Crystal, Jewel,
            Heart, Core, Processor, Reactor, Fragment, Singularity, Eye, Tentacle, Fist, Wing, Plume, Collar, SunDisc, MoonDisc, Cymbal, Siren,
            Pod, Engine, Emitter, Bubble, Sceptre, Orb, Turret
        }

        private struct ModKw
        {
            public string Word; public ModKind Kind;
            public ModKw(string word, ModKind kind) { Word = word; Kind = kind; }
        }

        // Checked in order: the most specific words come first.
        private static readonly ModKw[] ModWords =
        {
            new ModKw("claw", ModKind.Claw), new ModKw("pincer", ModKind.Claw), new ModKw("talon", ModKind.Talon),
            new ModKw("thresher", ModKind.Saw), new ModKw("saw", ModKind.Saw), new ModKw("shredder", ModKind.Saw), new ModKw("drill", ModKind.Saw),
            new ModKw("gatling", ModKind.Gatling), new ModKw("mortar", ModKind.Mortar), new ModKw("rack", ModKind.Rack), new ModKw("missile", ModKind.Rack), new ModKw("launcher", ModKind.Rack),
            new ModKw("cannon", ModKind.Cannon), new ModKw("battery", ModKind.Cannon), new ModKw("gun", ModKind.Cannon),
            new ModKw("plume", ModKind.Plume), new ModKw("feather", ModKind.Plume),
            new ModKw("rattle", ModKind.Rattle), new ModKw("coil", ModKind.Coil), new ModKw("tail", ModKind.Coil),
            new ModKw("blossom", ModKind.Flower), new ModKw("crest", ModKind.Flower), new ModKw("flower", ModKind.Flower), new ModKw("petal", ModKind.Flower),
            new ModKw("jaws", ModKind.Jaws), new ModKw("maw", ModKind.Jaws), new ModKw("mouth", ModKind.Jaws), new ModKw("jaw", ModKind.Jaws),
            new ModKw("shield", ModKind.Shield), new ModKw("plate", ModKind.Plate), new ModKw("breastplate", ModKind.Plate), new ModKw("armour", ModKind.Plate), new ModKw("armor", ModKind.Plate),
            new ModKw("wafer", ModKind.Plate), new ModKw("biscuit", ModKind.Plate),
            new ModKw("stinger", ModKind.Stinger), new ModKw("singularity", ModKind.Singularity), new ModKw("fragment", ModKind.Fragment),
            new ModKw("processor", ModKind.Processor), new ModKw("chip", ModKind.Processor), new ModKw("reactor", ModKind.Reactor),
            new ModKw("eye", ModKind.Eye),
            new ModKw("tank", ModKind.Tank), new ModKw("belly", ModKind.Belly), new ModKw("tummy", ModKind.Belly), new ModKw("jam", ModKind.Belly),
            new ModKw("tentacle", ModKind.Tentacle), new ModKw("mitten", ModKind.Fist), new ModKw("fist", ModKind.Fist), new ModKw("gauntlet", ModKind.Fist), new ModKw("hand", ModKind.Fist),
            new ModKw("collar", ModKind.Collar),
            new ModKw("sun", ModKind.SunDisc), new ModKw("moon", ModKind.MoonDisc), new ModKw("cymbal", ModKind.Cymbal), new ModKw("disc", ModKind.Cymbal), new ModKw("gong", ModKind.Cymbal),
            new ModKw("siren", ModKind.Siren), new ModKw("lamp", ModKind.Siren), new ModKw("beacon", ModKind.Siren),
            new ModKw("engine", ModKind.Engine), new ModKw("thruster", ModKind.Engine), new ModKw("emitter", ModKind.Emitter), new ModKw("projector", ModKind.Emitter),
            new ModKw("bubble", ModKind.Bubble), new ModKw("sceptre", ModKind.Sceptre), new ModKw("staff", ModKind.Sceptre), new ModKw("wand", ModKind.Sceptre),
            new ModKw("orb", ModKind.Orb), new ModKw("pod", ModKind.Pod),
            new ModKw("jewel", ModKind.Jewel), new ModKw("gem", ModKind.Jewel), new ModKw("shard", ModKind.Crystal), new ModKw("crystal", ModKind.Crystal),
            new ModKw("heart", ModKind.Heart), new ModKw("core", ModKind.Core), new ModKw("centre", ModKind.Belly), new ModKw("center", ModKind.Belly),
            new ModKw("wing", ModKind.Wing), new ModKw("light", ModKind.Siren), new ModKw("turret", ModKind.Turret)
        };

        /// <summary>Colours and facts for one module.</summary>
        private struct Mp
        {
            public uint Main, Glow, Lit, Dark, Light, Body;
            public string[] T;
            public uint Seed;
            public bool Weak, Armour;
            public bool Word(params string[] words) => Has(T, words);
        }

        private static ModKind ModKindFor(string[] tokens, string meshId, bool weak, bool armour)
        {
            for (int w = 0; w < ModWords.Length; w++)
                for (int t = 0; t < tokens.Length; t++)
                    if (tokens[t] == ModWords[w].Word)
                    {
                        // "Heart Crystal" / "Crystal Heart" are gems, not hearts.
                        if (ModWords[w].Kind == ModKind.Crystal && Has(tokens, "heart")) return ModKind.Jewel;
                        return ModWords[w].Kind;
                    }
            if (meshId == "module_core" || weak) return ModKind.Core;
            if (meshId == "module_armour" || armour) return ModKind.Plate;
            return ModKind.Turret;
        }

        /// <summary>
        /// The mesh for module <paramref name="moduleIndex"/> of a boss: origin at the module's centre,
        /// footprint about its collision radius, facing +Y like the body.
        /// </summary>
        public static MeshData BossModule(BossDef def, int moduleIndex)
        {
            if (def == null) def = FallbackBoss;
            BossModuleDef m = def.Modules != null && moduleIndex >= 0 && moduleIndex < def.Modules.Length ? def.Modules[moduleIndex] : null;
            string name = m != null ? m.Name : "";
            string meshId = m != null ? (m.MeshId ?? (m.WeakPoint ? "module_core" : (m.Armour ? "module_armour" : "module_turret"))) : "module_turret";
            float radius = m != null && m.Radius > 0.01f ? m.Radius : 0.4f;
            float side = m != null && m.OffsetX > 0.01f ? -1f : 1f;   // model space is the world turned half a turn
            Bx x = NewBx(def, 0);
            return BuildModule(name, meshId, x.Accent, x.Glow, x.Main, radius, side, m != null && m.WeakPoint, m != null && m.Armour,
                Hashing.Mix(x.Seed, (uint)(moduleIndex + 1)));
        }

        /// <summary>The names of the module shape — for tools and tests.</summary>
        public static string BossModuleKind(BossDef def, int moduleIndex)
        {
            BossModuleDef m = def != null && def.Modules != null && moduleIndex >= 0 && moduleIndex < def.Modules.Length ? def.Modules[moduleIndex] : null;
            if (m == null) return ModKind.Turret.ToString();
            return ModKindFor(Tokens(m.Name), m.MeshId ?? "", m.WeakPoint, m.Armour).ToString();
        }

        /// <summary>Routes the enemy records the content database creates for boss bodies and modules ("boss:id", "boss:id:m0").</summary>
        private static MeshData BossPartForEnemy(EnemyDef def)
        {
            string id = def.Id ?? "";
            if (id.StartsWith("boss:", StringComparison.Ordinal))
            {
                string rest = id.Substring(5);
                int module = -1;
                int cut = rest.LastIndexOf(":m", StringComparison.Ordinal);
                if (cut >= 0 && int.TryParse(rest.Substring(cut + 2), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int index))
                {
                    module = index;
                    rest = rest.Substring(0, cut);
                }
                BossDef boss = Content.Boss(rest);
                if (boss != null) return module >= 0 ? BossModule(boss, module) : BossBody(boss, 0);
            }
            if (def.Archetype == EnemyArchetype.BossModule)
            {
                float radius = def.Radius > 0.01f ? def.Radius : 0.4f;
                return BuildModule(def.Name ?? "", def.MeshId ?? "", def.Colour, def.ColourAccent, Tint.Dark(def.Colour, 0.3f), radius, 1f,
                    def.MeshId == "module_core", (def.Flags & EnemyFlags.Armoured) != 0, Hashing.Of(def.Id ?? def.MeshId ?? ""));
            }
            BossDef synthetic = new BossDef { Id = def.Id, MeshId = def.MeshId, Radius = def.Radius > 0.01f ? def.Radius : 1.3f, Colour = def.Colour, ColourAccent = def.ColourAccent };
            return BossBody(synthetic, 0);
        }

        private static MeshData BuildModule(string name, string meshId, uint main, uint glow, uint body, float radius, float side, bool weak, bool armour, uint seed)
        {
            Mp p;
            p.T = Tokens(name);
            p.Seed = seed;
            p.Main = main & 0xFFFFFF;
            p.Glow = glow & 0xFFFFFF;
            if (p.Main == 0) p.Main = Tint.Steel;
            if (p.Glow == 0) p.Glow = Tint.Light(Tint.Shift(p.Main, 40f, 1.2f), 0.5f);
            p.Body = body & 0xFFFFFF;
            p.Lit = Tint.Glow(Tint.Luma(p.Glow) < 0.3f ? Tint.Light(p.Glow, 0.5f) : p.Glow, 255);
            p.Dark = Tint.Dark(p.Main, 0.4f);
            p.Light = Tint.Light(p.Main, 0.3f);
            p.Weak = weak; p.Armour = armour;
            ModKind kind = ModKindFor(p.T, meshId ?? "", weak, armour);
            MeshBuilder b = BuildCapped(ModuleTriangleBudget, mb =>
            {
                if (side < 0f) { mb.Push(); mb.Scale(-1f, 1f, 1f); }
                ModuleRecipe(mb, kind, p);
                if (side < 0f) mb.Pop();
            });
            b.AmbientOcclusion(0.45f);
            b.GroundShade(0.12f);
            b.FitRadius(radius * 1.05f);
            return b.ToMesh();
        }

        private static void GlowRing(MeshBuilder b, Mp p, float r, float z)
        {
            b.Colour = p.Lit;
            b.Torus(0f, 0f, z, r, 0.05f, 14, 4, 'Z', 0.035f);
        }

        private static void ModuleRecipe(MeshBuilder b, ModKind kind, Mp p)
        {
            switch (kind)
            {
                case ModKind.Claw:
                    // A great crab pincer, opening towards +Y and curving inwards (-X).
                    b.Colour = p.Body;
                    b.Ellipsoid(0.1f, -0.5f, 0.1f, 0.42f, 0.46f, 0.34f, 10, 6);
                    b.Colour = Tint.Light(p.Body, 0.2f);
                    b.Tube(new[] { P3(0.3f, -0.3f, 0.1f), P3(0.52f, 0.3f, 0.12f), P3(0.3f, 0.78f, 0.1f), P3(-0.12f, 0.94f, 0.1f) }, new[] { 0.3f, 0.3f, 0.2f, 0.04f }, 8, Cap.Round, Cap.Point, 2);
                    b.Colour = p.Main;
                    b.Tube(new[] { P3(-0.14f, -0.34f, 0.1f), P3(-0.42f, 0.1f, 0.1f), P3(-0.4f, 0.5f, 0.1f), P3(-0.2f, 0.72f, 0.1f) }, new[] { 0.22f, 0.2f, 0.13f, 0.03f }, 8, Cap.Round, Cap.Point, 2);
                    b.Colour = Tint.White;
                    for (int i = 0; i < 3; i++) b.Cone(P3(0.3f - 0.03f * i, 0.1f + 0.22f * i, 0.14f), P3(0.1f - 0.04f * i, 0.16f + 0.22f * i, 0.16f), 0.07f, 4, Cap.None);
                    b.Colour = p.Lit;
                    b.Ball(0.14f, -0.5f, 0.42f, 0.11f, 6, 4);
                    break;

                case ModKind.Talon:
                    b.Colour = p.Body;
                    b.Ellipsoid(0f, -0.4f, 0.14f, 0.44f, 0.46f, 0.32f, 10, 6);
                    for (int i = 0; i < 3; i++)
                    {
                        float f = i - 1;
                        b.Colour = Tint.Light(p.Body, 0.15f);
                        b.Capsule(P3(f * 0.24f, -0.2f, 0.14f), P3(f * 0.5f, 0.4f, 0.16f), 0.15f, 0.12f, 7);
                        b.Colour = p.Main;
                        b.Tube(new[] { P3(f * 0.5f, 0.4f, 0.16f), P3(f * 0.56f, 0.74f, 0.22f), P3(f * 0.44f, 0.98f, 0.02f) }, 0.11f, 0.01f, 6, Cap.None, Cap.Point, 2);
                    }
                    b.Colour = p.Lit;
                    b.Torus(0f, -0.4f, 0.3f, 0.3f, 0.05f, 10, 4);
                    break;

                case ModKind.Saw:
                    b.Colour = Tint.Steel;
                    b.Extrude(Shape2D.Gear(12, 1.0f, 0.78f), -0.05f, 0.05f, 0.06f, 0.03f, false, true);
                    b.Colour = p.Main;
                    b.Coin(0f, 0f, 0f, 0.5f, 0.12f, 12);
                    b.Colour = p.Dark;
                    b.Radial(4, i => b.Box(0f, 0.32f, 0.125f, 0.05f, 0.16f, 0.012f), 45f);
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.1f, 0.16f, 8, 5);
                    break;

                case ModKind.Tank:
                    // A glass tank of something precious, with a pressure gauge.
                    b.Colour = p.Dark;
                    b.LatheZ(0f, 0f, 14, Cap.Flat, Cap.None, -0.2f, 0.96f, 0f, 1.0f, 0.1f, 0.86f);
                    b.Colour = Tint.Glow(p.Main, 200);
                    b.Dome(0f, 0f, 0.08f, 0.78f, 0.78f, 0.5f, 14, 5, 'Z', Cap.None);
                    b.Colour = Tint.Glow(Tint.Light(p.Main, 0.5f), 255);
                    for (int i = 0; i < 4; i++) b.Ball(0.4f * MathF.Cos(i * 1.7f), 0.36f * MathF.Sin(i * 1.7f), 0.52f - 0.06f * i, 0.09f - 0.012f * i, 5, 3);
                    b.Colour = Tint.Glow(Tint.Glass, 60);
                    b.Ellipsoid(-0.3f, -0.2f, 0.5f, 0.2f, 0.14f, 0.06f, 6, 2);
                    b.Colour = Tint.Steel;
                    b.Radial(3, i => b.Capsule(P3(0f, 0.86f, 0.06f), P3(0f, 0.3f, 0.64f), 0.045f, 0.045f, 4), 60f);
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.66f, 0.12f, 6, 4);
                    break;

                case ModKind.Belly:
                    // A soft, inviting target.
                    b.Colour = Tint.Light(p.Main, 0.3f);
                    b.Gradient(Tint.Glow(p.Glow, 130));
                    b.Dome(0f, 0f, -0.05f, 1.0f, 1.0f, 0.56f, 16, 6, 'Z', Cap.Flat);
                    b.Colour = p.Lit;
                    b.Torus(0f, 0f, 0.36f, 0.5f, 0.05f, 14, 4, 'Z', 0.03f);
                    b.Torus(0f, 0f, 0.5f, 0.24f, 0.04f, 10, 4, 'Z', 0.03f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ball(0f, 0f, 0.52f, 0.1f, 7, 4);
                    break;

                case ModKind.Rattle:
                    for (int i = 0; i < 4; i++)
                    {
                        b.Colour = (i & 1) == 0 ? p.Main : p.Light;
                        b.Ellipsoid(0.14f * MathF.Sin(i * 0.9f), -0.66f + 0.44f * i, 0.1f + 0.04f * i, 0.5f - 0.08f * i, 0.3f - 0.03f * i, 0.4f - 0.06f * i, 10, 5);
                    }
                    b.Colour = p.Lit;
                    b.Spike(P3(0.12f, 0.76f, 0.22f), P3(0.16f, 1.0f, 0.3f), 0.13f, 5);
                    b.Torus(0f, -0.66f, 0.1f, 0.5f, 0.05f, 12, 4, 'Y');
                    break;

                case ModKind.Coil:
                {
                    int steps = b.Seg(16, 8);
                    List<V3> pts = new List<V3>(steps + 1);
                    List<float> rad = new List<float>(steps + 1);
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, a = t * 8.4f, r = 0.74f * (1f - 0.7f * t);
                        pts.Add(P3(MathF.Cos(a) * r, MathF.Sin(a) * r, 0.1f + 0.5f * t));
                        rad.Add(0.26f - 0.16f * t);
                    }
                    b.Colour = p.Body;
                    b.Gradient(p.Main);
                    b.Tube(pts, rad, 8, Cap.Round, Cap.Round);
                    b.Colour = p.Lit;
                    b.Spike(pts[steps], pts[steps] + P3(0.04f, 0.1f, 0.34f), 0.12f, 5);
                    break;
                }

                case ModKind.Flower:
                    b.Radial(7, i =>
                    {
                        b.Colour = Tint.Glow((i & 1) == 0 ? p.Glow : Tint.Light(p.Glow, 0.3f), 100);
                        b.Blade(P3(0f, 0.2f, 0.1f), P3(0f, 1.0f, 0.3f), V3.UnitZ, 0.56f, 0.08f, 4, 6, 0.9f, 0.14f);
                    });
                    b.Colour = Tint.Glow(Tint.Gold, 200);
                    b.Ellipsoid(0f, 0f, 0.16f, 0.36f, 0.36f, 0.26f, 10, 5);
                    b.Colour = Tint.Leaf;
                    b.Radial(3, i => b.Blade(P3(0f, 0.2f, 0f), P3(0f, 0.9f, -0.04f), V3.UnitZ, 0.36f, 0.05f, 3, 5, 0.7f), 25f);
                    break;

                case ModKind.Gatling:
                    b.Colour = p.Dark;
                    b.RBox(0f, -0.5f, 0.1f, 0.5f, 0.42f, 0.36f, 0.14f, 2, 1);
                    b.Colour = p.Main;
                    b.Cyl(P3(0f, -0.14f, 0.14f), P3(0f, 0.2f, 0.14f), 0.4f, 0.4f, 10, Cap.Flat, Cap.Flat);
                    using (b.At(0f, 0f, 0.14f))
                    {
                        b.RotX(-90f);
                        b.Radial(6, i =>
                        {
                            b.Colour = Tint.Gunmetal;
                            b.Cyl(P3(0f, 0.24f, 0.1f), P3(0f, 0.24f, 0.94f), 0.09f, 0.085f, 6, Cap.None, Cap.Flat);
                            b.Colour = p.Lit;
                            b.Ball(0f, 0.24f, 0.95f, 0.05f, 4, 2);
                        });
                    }
                    b.Colour = Tint.Steel;
                    b.Torus(0f, 0.74f, 0.14f, 0.34f, 0.05f, 10, 4, 'Y');
                    break;

                case ModKind.Cannon:
                {
                    bool gumball = p.Word("gumball");
                    b.Colour = p.Dark;
                    b.Ellipsoid(0f, -0.4f, 0.1f, 0.6f, 0.56f, 0.44f, 12, 6);
                    Barrel(b, 0f, 0.14f, -0.2f, 0.96f, 0.3f, p.Main, p.Glow);
                    b.Colour = p.Light;
                    b.Torus(0f, 0.2f, 0.14f, 0.32f, 0.07f, 10, 4, 'Y');
                    if (gumball)
                    {
                        b.Colour = Tint.Glow(Tint.Glass, 60);
                        b.Ball(0f, -0.44f, 0.6f, 0.36f, 10, 6);
                        uint[] gum = { 0xFF5A5F, 0xFFE14D, 0x4FA8FF, 0x5FD36A };
                        for (int i = 0; i < 4; i++)
                        {
                            b.Colour = Tint.Glow(gum[i], 80);
                            b.Ball(0.14f * MathF.Cos(i * 1.6f), -0.44f + 0.14f * MathF.Sin(i * 1.6f), 0.54f + 0.05f * i, 0.12f, 5, 3);
                        }
                    }
                    else
                    {
                        b.Colour = p.Lit;
                        b.Ball(0f, -0.5f, 0.52f, 0.13f, 6, 4);
                    }
                    break;
                }

                case ModKind.Mortar:
                    b.Colour = p.Dark;
                    b.LatheZ(0f, -0.1f, 12, Cap.Flat, Cap.None, -0.2f, 0.9f, 0.0f, 0.94f, 0.14f, 0.7f);
                    using (b.At(0f, -0.1f, 0.14f))
                    {
                        b.RotX(-50f);
                        b.Colour = p.Main;
                        b.LatheZ(0f, 0f, 12, Cap.None, Cap.None, 0f, 0.5f, 0.6f, 0.56f, 0.9f, 0.62f, 0.9f, 0.5f, 0.3f, 0.4f);
                        b.Colour = p.Lit;
                        b.Ellipsoid(0f, 0f, 0.34f, 0.4f, 0.4f, 0.1f, 10, 2);
                        b.Colour = Tint.Leaf;
                        b.Ball(0f, 0f, 0.86f, 0.3f, 8, 5);
                    }
                    break;

                case ModKind.Rack:
                    b.Colour = p.Dark;
                    b.RBox(0f, -0.1f, 0.06f, 0.72f, 0.66f, 0.3f, 0.12f, 2, 1);
                    for (int i = 0; i < 6; i++)
                    {
                        float px = -0.44f + 0.44f * (i % 3), pz = i < 3 ? 0.0f : 0.3f;
                        b.Colour = Tint.Gunmetal;
                        b.Cyl(P3(px, 0.4f, pz), P3(px, 0.6f, pz), 0.17f, 0.17f, 7, Cap.None, Cap.Flat);
                        b.Colour = i % 2 == 0 ? p.Main : p.Light;
                        b.Cyl(P3(px, 0.58f, pz), P3(px, 0.96f, pz), 0.12f, 0f, 6, Cap.None, Cap.None);
                    }
                    b.Colour = p.Lit;
                    b.RBox(0f, -0.3f, 0.38f, 0.4f, 0.1f, 0.04f, 0.03f, 1, 1);
                    break;

                case ModKind.Jaws:
                {
                    // An open mouth seen from above: gums, a ring of teeth and a glowing throat.
                    b.Colour = Tint.Mix(p.Body, 0xD9667A, 0.6f);
                    b.LoftY(12, Cap.Round, Cap.Round, S(0f, -0.9f, 0.06f, 0.7f, 0.2f, 2.6f), S(0f, 0f, 0.06f, 0.78f, 0.2f, 2.6f), S(0f, 0.9f, 0.04f, 0.5f, 0.16f, 2.6f));
                    b.Colour = p.Lit;
                    b.Ellipsoid(0f, -0.3f, 0.2f, 0.4f, 0.36f, 0.14f, 10, 3);
                    b.Colour = 0x2A0E1A;
                    b.Ellipsoid(0f, -0.34f, 0.26f, 0.24f, 0.22f, 0.1f, 8, 3);
                    b.Colour = 0xFF7D92;
                    b.Tube(new[] { P3(0f, -0.1f, 0.2f), P3(0.06f, 0.4f, 0.2f), P3(0f, 0.78f, 0.16f) }, new[] { 0.24f, 0.22f, 0.12f }, 7, Cap.Round, Cap.Round, 2, 0.4f);
                    b.Sym(() =>
                    {
                        b.Colour = Tint.White;
                        for (int i = 0; i < 6; i++)
                        {
                            float t = i / 5f;
                            b.Cone(P3(0.66f - 0.22f * t * t, -0.7f + 1.5f * t, 0.16f), P3(0.6f - 0.22f * t * t, -0.68f + 1.5f * t, 0.46f - 0.1f * t), 0.1f, 4, Cap.None);
                        }
                    });
                    break;
                }

                case ModKind.Plate:
                {
                    bool wafer = p.Word("wafer", "biscuit");
                    uint col = wafer ? 0xE2B274u : p.Main;
                    b.Colour = col;
                    b.Extrude(new[] { -0.8f, -0.56f, -0.9f, 0.3f, -0.4f, 0.8f, 0.4f, 0.8f, 0.9f, 0.3f, 0.8f, -0.56f, 0f, -0.86f }, 0f, 0.26f, 0.14f, 0.1f);
                    b.Colour = wafer ? 0xC98B4Au : Tint.Light(col, 0.25f);
                    if (wafer)
                    {
                        for (int i = 0; i < 4; i++) { b.Box(-0.5f + 0.33f * i, 0f, 0.27f, 0.03f, 0.6f, 0.015f); b.Box(0f, -0.45f + 0.3f * i, 0.27f, 0.6f, 0.03f, 0.015f); }
                    }
                    else
                    {
                        b.Extrude(new[] { -0.5f, -0.3f, -0.56f, 0.2f, -0.24f, 0.5f, 0.24f, 0.5f, 0.56f, 0.2f, 0.5f, -0.3f, 0f, -0.52f }, 0.26f, 0.34f, 0.2f, 0.05f);
                        b.Colour = p.Lit;
                        b.Box(0f, 0f, 0.345f, 0.03f, 0.34f, 0.012f);
                    }
                    b.Colour = Tint.Steel;
                    b.Sym(() => { b.Ball(0.68f, 0.26f, 0.26f, 0.07f, 5, 3); b.Ball(0.62f, -0.4f, 0.26f, 0.07f, 5, 3); });
                    break;
                }

                case ModKind.Shield:
                    b.Colour = p.Main;
                    b.Ellipsoid(0f, -0.2f, 0f, 1.0f, 0.7f, 0.5f, 14, 5, 'Y', 0f, 90f, Cap.Flat, Cap.Flat);
                    b.Colour = Tint.Glow(p.Glow, 170);
                    b.Ellipsoid(0f, -0.14f, 0f, 0.8f, 0.66f, 0.4f, 12, 4, 'Y', 20f, 90f, Cap.None, Cap.Flat);
                    b.Colour = p.Dark;
                    b.Sym(() => b.RBox(0.84f, -0.3f, 0f, 0.14f, 0.2f, 0.3f, 0.06f, 1, 1));
                    break;

                case ModKind.Stinger:
                    b.Colour = p.Body;
                    b.Ellipsoid(0f, -0.5f, 0.1f, 0.44f, 0.44f, 0.36f, 10, 6);
                    b.Colour = p.Main;
                    b.Gradient(p.Lit);
                    b.Tube(new[] { P3(0f, -0.3f, 0.1f), P3(0.1f, 0.2f, 0.2f), P3(0f, 0.6f, 0.16f), P3(0f, 1.0f, 0.04f) }, new[] { 0.3f, 0.24f, 0.16f, 0.01f }, 8, Cap.None, Cap.Point, 2);
                    b.Colour = p.Lit;
                    b.Torus(0f, 0.2f, 0.2f, 0.27f, 0.045f, 10, 4, 'Y');
                    break;

                case ModKind.Crystal:
                    b.Colour = p.Dark;
                    b.Faceted(() => b.Ellipsoid(0f, 0f, -0.06f, 0.8f, 0.8f, 0.24f, 7, 3));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 1.257f, r = i == 0 ? 0f : 0.46f, h = i == 0 ? 1.0f : 0.5f + 0.2f * Rand(p.Seed, i);
                        b.Colour = Tint.Glow(i % 2 == 0 ? p.Glow : p.Main, 180);
                        b.Spike(P3(MathF.Cos(a) * r, MathF.Sin(a) * r, 0f), P3(MathF.Cos(a) * r * 1.7f, MathF.Sin(a) * r * 1.7f, h), i == 0 ? 0.3f : 0.2f, 5, 0.4f);
                    }
                    break;

                case ModKind.Jewel:
                    b.Colour = Tint.Gold;
                    b.Torus(0f, 0f, 0.04f, 0.86f, 0.14f, 14, 5, 'Z', 0.1f);
                    b.Radial(4, i => b.Cone(P3(0f, 0.8f, 0.08f), P3(0f, 0.58f, 0.44f), 0.1f, 4, Cap.None), 45f);
                    b.Colour = p.Lit;
                    b.Faceted(() => b.LatheZ(0f, 0f, 8, Cap.Point, Cap.Flat, -0.1f, 0.02f, 0.2f, 0.7f, 0.5f, 0.42f));
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ellipsoid(-0.2f, 0.16f, 0.48f, 0.12f, 0.08f, 0.03f, 5, 2);
                    break;

                case ModKind.Heart:
                {
                    bool ticking = p.Word("ticking", "clock");
                    b.Colour = p.Dark;
                    b.Coin(0f, 0f, -0.06f, 1.0f, 0.08f, 14);
                    b.Colour = p.Lit;
                    using (b.At(0f, -0.06f, 0.04f)) b.Extrude(Shape2D.Heart(1.5f, 16), 0f, 0.34f, 0.3f, 0.2f, true);
                    if (ticking)
                    {
                        b.Colour = Tint.Ink;
                        b.Capsule(0f, 0f, 0.4f, 0.26f, 0.2f, 0.4f, 0.035f, 4);
                        b.Capsule(0f, 0f, 0.4f, -0.1f, 0.36f, 0.4f, 0.03f, 4);
                        b.Colour = Tint.Gold;
                        b.Ball(0f, 0f, 0.4f, 0.07f, 6, 3);
                    }
                    else
                    {
                        b.Colour = Tint.Glow(Tint.White, 255);
                        b.Ellipsoid(-0.3f, 0.3f, 0.36f, 0.14f, 0.1f, 0.04f, 6, 2);
                    }
                    break;
                }

                case ModKind.Processor:
                    b.Colour = p.Dark;
                    b.RBox(0f, 0f, 0f, 0.74f, 0.74f, 0.14f, 0.06f, 1, 1);
                    b.Colour = Tint.Gold;
                    b.Radial(4, i => { for (int k = 0; k < 4; k++) b.Box(-0.42f + 0.28f * k, 0.86f, 0f, 0.05f, 0.14f, 0.03f); });
                    b.Colour = p.Lit;
                    b.RBox(0f, 0f, 0.16f, 0.42f, 0.42f, 0.06f, 0.04f, 1, 1);
                    b.Colour = p.Dark;
                    b.Sym(() => b.Box(0.16f, 0.06f, 0.225f, 0.07f, 0.035f, 0.01f));
                    b.Box(0f, -0.2f, 0.225f, 0.2f, 0.025f, 0.01f);
                    break;

                case ModKind.Reactor:
                    b.Colour = p.Dark;
                    b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.16f, 1.0f, 0.06f, 0.94f, 0.12f, 0.6f);
                    b.Colour = p.Lit;
                    b.Cyl(P3(0f, 0f, 0.08f), P3(0f, 0f, 0.62f), 0.44f, 0.44f, 10, Cap.None, Cap.Flat);
                    b.Colour = Tint.Steel;
                    b.Radial(4, i => b.RBox(0f, 0.6f, 0.34f, 0.11f, 0.14f, 0.34f, 0.05f, 1, 1));
                    b.Torus(0f, 0f, 0.64f, 0.5f, 0.07f, 12, 4);
                    break;

                case ModKind.Fragment:
                    // A wedge of the Great Zen Orange, glowing.
                    b.Colour = Tint.Glow(Tint.Orange, 230);
                    b.Ellipsoid(0f, 0f, 0f, 0.96f, 0.96f, 0.7f, 14, 7, 'Z', 0f, 90f, Cap.Flat, Cap.Flat);
                    b.Colour = Tint.Glow(0xFFE9B0, 255);
                    b.Radial(8, i => b.Box(0f, 0.46f, 0.02f, 0.02f, 0.44f, 0.72f * 0.02f));
                    b.Torus(0f, 0f, 0.02f, 0.96f, 0.05f, 16, 4);
                    Leaf(b, P3(0f, 0f, 0.7f), P3(0.4f, 0.14f, 0.9f), 0.26f, Tint.Glow(Tint.Leaf, 120));
                    b.Colour = Tint.LeafDark;
                    b.Cyl(P3(0f, 0f, 0.66f), P3(0.03f, 0f, 0.86f), 0.045f, 0.035f, 5, Cap.None, Cap.Flat);
                    break;

                case ModKind.Singularity:
                    b.Colour = 0x06040C;
                    b.Ball(0f, 0f, 0.2f, 0.56f, 12, 7);
                    using (b.At(0f, 0f, 0.2f))
                    {
                        b.RotX(-20f);
                        b.Colour = p.Lit;
                        b.Torus(0f, 0f, 0f, 0.84f, 0.11f, 20, 5, 'Z', 0.04f);
                        b.Colour = Tint.Glow(p.Main, 220);
                        b.Torus(0f, 0f, 0f, 0.62f, 0.04f, 16, 4, 'Z', 0.02f);
                    }
                    break;

                case ModKind.Eye:
                    b.Colour = p.Dark;
                    b.Torus(0f, 0f, 0f, 0.86f, 0.18f, 16, 5, 'Z', 0.16f);
                    b.Colour = Tint.White;
                    b.Dome(0f, 0f, 0f, 0.8f, 0.8f, 0.6f, 14, 5, 'Z', Cap.None);
                    b.Colour = p.Lit;
                    b.Ellipsoid(0f, 0.2f, 0.34f, 0.44f, 0.44f, 0.34f, 10, 5);
                    b.Colour = Tint.Ink;
                    b.Ellipsoid(0f, 0.3f, 0.52f, 0.12f, 0.24f, 0.2f, 7, 4);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ball(0.16f, 0.36f, 0.66f, 0.07f, 5, 3);
                    b.Colour = p.Dark;
                    b.Ellipsoid(0f, -0.2f, 0.06f, 0.86f, 0.8f, 0.64f, 12, 4, 'Y', -90f, -30f, Cap.None, Cap.None);
                    break;

                case ModKind.Tentacle:
                {
                    int curl = (int)(p.Seed % 3u);
                    b.Colour = p.Body;
                    b.Gradient(p.Main);
                    V3[] path = curl == 0
                        ? new[] { P3(0f, -0.9f, 0.1f), P3(0.2f, -0.3f, 0.2f), P3(-0.1f, 0.3f, 0.2f), P3(0.3f, 0.7f, 0.2f), P3(0.6f, 0.4f, 0.3f) }
                        : (curl == 1 ? new[] { P3(0f, -0.9f, 0.1f), P3(-0.24f, -0.3f, 0.2f), P3(0.16f, 0.2f, 0.26f), P3(-0.1f, 0.74f, 0.2f), P3(-0.5f, 0.74f, 0.3f) }
                            : new[] { P3(0f, -0.9f, 0.1f), P3(0.1f, -0.2f, 0.3f), P3(0.34f, 0.4f, 0.2f), P3(0.1f, 0.84f, 0.2f), P3(-0.3f, 0.6f, 0.36f) });
                    b.Tube(path, new[] { 0.34f, 0.3f, 0.24f, 0.17f, 0.07f }, 8, Cap.Round, Cap.Round, 3);
                    b.Colour = p.Light;
                    for (int i = 1; i < 4; i++) b.Ellipsoid(path[i].X, path[i].Y, path[i].Z + 0.26f - 0.04f * i, 0.09f, 0.09f, 0.05f, 6, 2);
                    b.Colour = p.Lit;
                    b.Ball(path[4].X, path[4].Y, path[4].Z + 0.02f, 0.11f, 6, 4);
                    break;
                }

                case ModKind.Fist:
                {
                    bool mitten = p.Word("mitten"), boulder = p.Word("boulder", "rock"), gauntlet = p.Word("gauntlet");
                    if (boulder)
                    {
                        Rock(b, 0f, 0f, 0.2f, 0.9f, 0.86f, 0.66f, p.Body, p.Seed, 0.16f, 10, 6);
                        b.Colour = p.Lit;
                        for (int i = 0; i < 3; i++) b.Spike(P3(-0.3f + 0.3f * i, 0.2f, 0.6f), P3(-0.4f + 0.4f * i, 0.3f, 1.0f - 0.1f * MathF.Abs(i - 1)), 0.1f, 5);
                    }
                    else
                    {
                        b.Colour = mitten ? p.Main : (gauntlet ? p.Body : p.Main);
                        b.Ellipsoid(0f, 0.06f, 0.2f, 0.8f, 0.84f, 0.56f, 14, 7);
                        b.Ellipsoid(-0.74f, 0.2f, 0.16f, 0.3f, 0.4f, 0.3f, 8, 5);
                        b.Colour = mitten ? Tint.White : Tint.Gold;
                        b.Torus(0f, -0.66f, 0.2f, 0.56f, 0.2f, 12, 5, 'Y');
                        if (mitten)
                        {
                            b.Colour = p.Lit;
                            using (b.At(0f, 0.1f, 0.74f)) b.Radial(6, i => b.RBox(0f, 0.16f, 0f, 0.04f, 0.16f, 0.03f, 0.02f, 1, 1));
                        }
                        else
                        {
                            b.Colour = gauntlet ? Tint.Gold : p.Dark;
                            for (int i = 0; i < 4; i++) b.Ellipsoid(-0.44f + 0.3f * i, 0.66f, 0.4f, 0.15f, 0.22f, 0.2f, 6, 4);
                            b.Colour = p.Lit;
                            b.Spike(P3(0f, 0f, 0.7f), P3(0f, 0.06f, 1.0f), 0.16f, 4, 0.4f);
                        }
                    }
                    break;
                }

                case ModKind.Wing:
                    b.Colour = p.Body;
                    b.Tube(new[] { P3(-0.86f, 0.1f, 0.1f), P3(-0.2f, 0.4f, 0.2f), P3(0.6f, 0.2f, 0.1f) }, 0.2f, 0.1f, 7, Cap.Round, Cap.Round, 2);
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 5f, ang = (40f - 110f * t) * MathX.Deg2Rad;
                        V3 root = V3.Lerp(P3(0.6f, 0.2f, 0.1f), P3(-0.7f, 0.1f, 0.1f), t);
                        b.Colour = p.Main;
                        b.Gradient(p.Lit);
                        b.Blade(root, root + P3(MathF.Cos(ang) * 0.5f, MathF.Sin(ang) * 0.7f - 0.3f, 0f), V3.UnitZ, 0.34f, 0.06f, 4, 5, 0.6f, 0.05f);
                    }
                    break;

                case ModKind.Plume:
                    for (int i = 0; i < 3; i++)
                    {
                        float f = i - 1;
                        b.Colour = p.Main;
                        b.Gradient(p.Lit);
                        b.Blade(P3(f * 0.14f, -0.9f, 0.1f), P3(f * 0.6f, 0.9f - 0.2f * MathF.Abs(f), 0.2f), V3.UnitZ, 0.6f, 0.08f, 5, 6, 0.6f, 0.08f);
                        b.Colour = p.Lit;
                        b.Ellipsoid(f * 0.5f, 0.5f - 0.2f * MathF.Abs(f), 0.24f, 0.13f, 0.18f, 0.05f, 7, 2);
                    }
                    b.Colour = p.Body;
                    b.Ball(0f, -0.84f, 0.1f, 0.24f, 8, 5);
                    break;

                case ModKind.Collar:
                    b.Colour = p.Main;
                    b.Torus(0f, 0f, 0.1f, 0.74f, 0.26f, 18, 6, 'Z', 0.22f);
                    b.Radial(6, i =>
                    {
                        b.Colour = Tint.Gold;
                        b.Spike(P3(0f, 0.74f, 0.26f), P3(0f, 0.9f, 0.6f), 0.12f, 4);
                    });
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.2f, 0.4f, 10, 6);
                    using (b.At(0f, 0f, 0.6f)) b.Extrude(Shape2D.Bolt(0.3f, 0.6f), -0.03f, 0.03f);
                    break;

                case ModKind.SunDisc:
                    b.Colour = Tint.Gold;
                    b.Radial(10, i => b.Spike(P3(0f, 0.6f, 0f), P3(0f, 1.0f, 0.04f), 0.14f, 4, 0.3f));
                    b.Colour = Tint.Glow(0xFFD96A, 200);
                    b.Coin(0f, 0f, 0f, 0.66f, 0.12f, 16, 0.14f);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ellipsoid(0f, 0f, 0.12f, 0.34f, 0.34f, 0.08f, 10, 3);
                    Eyes(b, 0.14f, 0.08f, 0.18f, 0.06f, Tint.Ink, Tint.Dark(Tint.Gold, 0.5f), true, false, 5);
                    break;

                case ModKind.MoonDisc:
                    b.Colour = Tint.Dark(p.Main, 0.3f);
                    b.Coin(0f, 0f, -0.04f, 0.94f, 0.07f, 16, 0.1f);
                    b.Colour = Tint.Glow(0xDCE8FF, 210);
                    using (b.At(0.1f, 0f, 0.02f)) b.Extrude(Shape2D.Crescent(0.84f, 0.5f, 12), 0f, 0.14f, 0.1f, 0.05f, true);
                    for (int i = 0; i < 3; i++) StarShape(b, 0.36f + 0.16f * (i % 2), -0.4f + 0.4f * i, 0.08f, 0.11f, 0.02f, Tint.Glow(Tint.White, 255));
                    break;

                case ModKind.Cymbal:
                    b.Colour = Tint.Gold;
                    b.LatheZ(0f, 0f, 18, Cap.None, Cap.Round, 0f, 1.0f, 0.04f, 0.96f, 0.12f, 0.4f, 0.3f, 0.2f);
                    b.Colour = Tint.Dark(Tint.Gold, 0.25f);
                    b.Torus(0f, 0f, 0.06f, 0.72f, 0.02f, 16, 3);
                    b.Torus(0f, 0f, 0.1f, 0.5f, 0.02f, 14, 3);
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.4f, 0.1f, 6, 4);
                    b.Colour = p.Main;
                    b.Torus(0f, 0f, 0.42f, 0.16f, 0.05f, 8, 4, 'X');
                    break;

                case ModKind.Siren:
                    b.Colour = Tint.Gunmetal;
                    b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.2f, 0.94f, 0.0f, 1.0f, 0.1f, 0.8f);
                    b.Colour = Tint.Glow(0xFF3D3D, 255);
                    b.Ellipsoid(0f, 0f, 0.08f, 0.76f, 0.76f, 0.7f, 12, 5, 'Z', 0f, 90f, Cap.None, Cap.Flat);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ellipsoid(0.24f, 0.2f, 0.56f, 0.2f, 0.1f, 0.06f, 6, 2);
                    b.Colour = Tint.Glow(0x3D8BFF, 255);
                    b.Sym(() => b.Blade(P3(0.6f, 0f, 0.3f), P3(1.0f, 0f, 0.44f), V3.UnitZ, 0.3f, 0.04f, 3, 4));
                    break;

                case ModKind.Pod:
                    b.Colour = p.Dark;
                    b.Ellipsoid(0f, -0.1f, 0.1f, 0.74f, 0.86f, 0.5f, 12, 6);
                    b.Colour = p.Lit;
                    b.Ellipsoid(0f, 0.3f, 0.3f, 0.44f, 0.5f, 0.34f, 10, 5);
                    b.Colour = p.Main;
                    b.Sym(() => b.Wing(6, Cap.None, Cap.Round, 2f, 0.5f, -0.3f, 0.2f, 0.4f, 0.08f, 0.96f, -0.56f, 0.3f, 0.16f, 0.04f));
                    b.Torus(0f, 0.3f, 0.3f, 0.46f, 0.07f, 12, 4, 'Y');
                    break;

                case ModKind.Engine:
                    Engine(b, 0f, 0.16f, 0.8f, -0.9f, 0.62f, p.Dark, p.Glow, true);
                    b.Colour = p.Main;
                    b.Sym(() => b.Wing(6, Cap.None, Cap.Round, 2f, 0.5f, 0.1f, 0.16f, 0.5f, 0.07f, 0.96f, -0.3f, 0.16f, 0.2f, 0.03f));
                    b.Colour = p.Lit;
                    b.RBox(0f, 0.3f, 0.76f, 0.1f, 0.3f, 0.04f, 0.03f, 1, 1);
                    break;

                case ModKind.Emitter:
                    b.Colour = p.Dark;
                    b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.2f, 0.8f, 0f, 0.86f, 0.16f, 0.5f, 0.3f, 0.36f);
                    b.Colour = Tint.Light(p.Body, 0.2f);
                    b.LatheZ(0f, 0f, 12, Cap.None, Cap.None, 0.3f, 0.36f, 0.5f, 0.9f, 0.56f, 1.0f, 0.56f, 0.9f, 0.4f, 0.3f);
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.56f, 0.3f, 10, 6);
                    b.Radial(3, i => b.Ball(0f, 0.94f, 0.6f, 0.08f, 5, 3), 30f);
                    break;

                case ModKind.Bubble:
                    b.Colour = Tint.Glow(Tint.Mix(Tint.Glass, p.Glow, 0.3f), 90);
                    b.Ball(0f, 0f, 0.3f, 1.0f, 16, 9);
                    b.Colour = Tint.Glow(Tint.White, 230);
                    b.Ellipsoid(-0.4f, 0.3f, 1.0f, 0.24f, 0.16f, 0.06f, 7, 2);
                    b.Ball(-0.1f, 0.56f, 1.06f, 0.07f, 5, 3);
                    StarShape(b, 0.2f, -0.1f, 1.3f, 0.26f, 0.03f, p.Lit);
                    break;

                case ModKind.Sceptre:
                    b.Colour = Tint.Gold;
                    b.Cyl(P3(0f, -1.0f, 0.1f), P3(0f, 0.2f, 0.14f), 0.1f, 0.1f, 6, Cap.Round, Cap.None);
                    b.Torus(0f, 0.2f, 0.14f, 0.2f, 0.08f, 8, 4, 'Y');
                    b.Colour = Tint.Glow(0xFF6A1A, 240);
                    b.Ball(0f, 0.52f, 0.16f, 0.36f, 10, 6);
                    Flame(b, P3(0f, 0.6f, 0.3f), P3(0f, 0.9f, 0.9f), 0.5f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                    b.Sym(() => Flame(b, P3(0.2f, 0.56f, 0.24f), P3(0.5f, 0.74f, 0.66f), 0.34f, 0xFF5A1A, 0xFFE27A, V3.UnitY));
                    break;

                case ModKind.Orb:
                    b.Colour = Tint.Gold;
                    b.LatheZ(0f, 0f, 10, Cap.Flat, Cap.None, -0.2f, 0.6f, -0.06f, 0.66f, 0.06f, 0.4f);
                    b.Radial(4, i => b.Tube(new[] { P3(0f, 0.5f, 0f), P3(0f, 0.86f, 0.3f), P3(0f, 0.6f, 0.66f) }, 0.07f, 0.02f, 5, Cap.None, Cap.Point, 2), 45f);
                    b.Colour = Tint.Glow(0xBFEFFF, 220);
                    b.Ball(0f, 0f, 0.4f, 0.56f, 12, 7);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    using (b.At(0f, 0f, 0.98f))
                        b.Radial(6, i => b.RBox(0f, 0.14f, 0f, 0.035f, 0.14f, 0.025f, 0.02f, 1, 1));
                    break;

                case ModKind.Core:
                    b.Colour = p.Dark;
                    b.Torus(0f, 0f, 0f, 0.84f, 0.18f, 14, 5, 'Z', 0.14f);
                    b.Radial(4, i =>
                    {
                        b.Colour = p.Main;
                        b.RBox(0f, 0.84f, 0.04f, 0.14f, 0.12f, 0.16f, 0.05f, 1, 1);
                    }, 45f);
                    b.Colour = p.Lit;
                    b.Ball(0f, 0f, 0.14f, 0.62f, 12, 7);
                    b.Colour = Tint.Glow(Tint.White, 255);
                    b.Ellipsoid(-0.2f, 0.2f, 0.66f, 0.16f, 0.1f, 0.05f, 6, 2);
                    break;

                default:
                    // A plain turret: base, dome, twin barrels.
                    b.Colour = p.Dark;
                    b.LatheZ(0f, 0f, 12, Cap.Flat, Cap.None, -0.2f, 0.86f, 0f, 0.9f, 0.08f, 0.7f);
                    b.Colour = p.Main;
                    b.Dome(0f, -0.06f, 0.06f, 0.66f, 0.66f, 0.5f, 12, 4, 'Z', Cap.None);
                    b.Sym(() => Barrel(b, 0.24f, 0.26f, 0.1f, 0.98f, 0.13f, Tint.Gunmetal, p.Glow));
                    b.Colour = p.Lit;
                    b.Ellipsoid(0f, 0.34f, 0.4f, 0.16f, 0.12f, 0.12f, 7, 4);
                    break;
            }
        }
    }
}
