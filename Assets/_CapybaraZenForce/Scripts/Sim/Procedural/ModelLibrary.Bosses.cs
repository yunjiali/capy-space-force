using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.Procedural
{
    public static partial class ModelLibrary
    {
        // =========================================================================================
        //  Bosses
        //
        //  A boss body is authored in "unit space", where BossDef.Radius is 1 and the main mass
        //  reaches about BossFootprint (1.4), nose towards +Y like every other enemy. The simulation
        //  places modules at (OffsetX, OffsetY) in world space with the boss facing down the screen,
        //  so in model space a module sits at (-OffsetX, -OffsetY): the view turns the model half a
        //  turn about Z. Every module gets a visible cradle on the body (or an arm reaching out to
        //  it), and BossModuleMount tells the view where that cradle is.
        //
        //  The phase's Scale is NOT baked in: the simulation already scales the hit radius and the
        //  module offsets, so the view scales the body mesh by the same number.
        //
        //  Figures are posed as upright toy busts seen from above and in front: big head in the
        //  middle, a low apron at the front where the weak point sits, arms out to the sides.
        // =========================================================================================

        private enum BossPlan
        {
            Crab, Harvester, VineSerpent, Croc, Marshmallow, Colossus, JellyQueen, Kraken, Yeti, Dragon, Golem, Phoenix, Griffin,
            Guardian, Enforcer, Mainframe, Asteroid, Starship, WormSerpent, Singularity, Teddy, DreamEater, Emperor, NightmareKing,
            Whale, Tree, Cake, Clown
        }

        private enum Link { Arm, Girder, Tether, Tentacle, None }

        /// <summary>Everything a boss recipe needs to know about what it is building.</summary>
        private sealed class Bx
        {
            public BossDef Def;
            public int Phase, Phases;
            public float Rage;                 // 0 in the first phase … 1 in the last
            public string Form = "";
            public string[] T;
            public uint Seed;
            public uint Main, Accent, Glow, Dark, Light, AccDark, AccLight, Lit, Brow;
            public V3[] M = Array.Empty<V3>(); // module mounts in unit space
            public float[] MR = Array.Empty<float>();
            public float[] MZ = Array.Empty<float>();
            public string[][] MT = Array.Empty<string[]>();
            public bool[] Weak = Array.Empty<bool>();
            public Link Link = Link.Arm;
            public uint LinkColour;
            public bool Cracks = true;

            public bool Final => Phases > 1 && Phase >= Phases - 1;
            public bool FormIs(string form) => Form == form;

            public int Find(params string[] words)
            {
                for (int i = 0; i < MT.Length; i++) if (Has(MT[i], words)) return i;
                return -1;
            }

            public V3 MountOr(int index, float x, float y) => index >= 0 && index < M.Length ? M[index] : new V3(x, y, 0f);
        }

        private static readonly BossDef FallbackBoss = new BossDef { Id = "", MeshId = "", Radius = 1.3f };

        private static readonly Dictionary<string, BossPlan> BossPlanById = new Dictionary<string, BossPlan>
        {
            { "boss_coconut_crusher", BossPlan.Crab }, { "boss_orange_devourer", BossPlan.Harvester },
            { "boss_vine_serpent", BossPlan.VineSerpent }, { "boss_titan_crocodile", BossPlan.Croc },
            { "boss_marshmallow_mech", BossPlan.Marshmallow }, { "boss_candy_colossus", BossPlan.Colossus },
            { "boss_jellyfish_queen", BossPlan.JellyQueen }, { "boss_kraken_nautilus", BossPlan.Kraken },
            { "boss_frostbite_yeti", BossPlan.Yeti }, { "boss_aurora_dragon", BossPlan.Dragon },
            { "boss_magma_golem", BossPlan.Golem }, { "boss_inferno_phoenix", BossPlan.Phoenix },
            { "boss_storm_griffin", BossPlan.Griffin }, { "boss_celestial_guardian", BossPlan.Guardian },
            { "boss_neon_enforcer", BossPlan.Enforcer }, { "boss_cyber_overlord", BossPlan.Mainframe },
            { "boss_asteroid_behemoth", BossPlan.Asteroid }, { "boss_starship_leviathan", BossPlan.Starship },
            { "boss_wormhole_serpent", BossPlan.WormSerpent }, { "boss_singularity_titan", BossPlan.Singularity },
            { "boss_clockwork_teddy", BossPlan.Teddy }, { "boss_dream_eater", BossPlan.DreamEater },
            { "boss_midnight_emperor", BossPlan.Emperor }, { "boss_nightmare_king", BossPlan.NightmareKing }
        };

        private struct BossKw
        {
            public string Word; public BossPlan Plan; public int Weight;
            public BossKw(string word, BossPlan plan, int weight) { Word = word; Plan = plan; Weight = weight; }
        }

        private static readonly BossKw[] BossWords =
        {
            new BossKw("crab", BossPlan.Crab, 3), new BossKw("lobster", BossPlan.Crab, 3), new BossKw("crusher", BossPlan.Crab, 2), new BossKw("scorpion", BossPlan.Crab, 3), new BossKw("spider", BossPlan.Crab, 3),
            new BossKw("harvester", BossPlan.Harvester, 3), new BossKw("devourer", BossPlan.Harvester, 2), new BossKw("tractor", BossPlan.Harvester, 3), new BossKw("thresher", BossPlan.Harvester, 3),
            new BossKw("bulldozer", BossPlan.Harvester, 3), new BossKw("tank", BossPlan.Harvester, 2),
            new BossKw("vine", BossPlan.VineSerpent, 3), new BossKw("thorn", BossPlan.VineSerpent, 3), new BossKw("bramble", BossPlan.VineSerpent, 3),
            new BossKw("croc", BossPlan.Croc, 3), new BossKw("gator", BossPlan.Croc, 3), new BossKw("lizard", BossPlan.Croc, 3), new BossKw("dino", BossPlan.Croc, 3), new BossKw("rex", BossPlan.Croc, 3),
            new BossKw("marshmallow", BossPlan.Marshmallow, 3), new BossKw("mallow", BossPlan.Marshmallow, 3), new BossKw("puff", BossPlan.Marshmallow, 2), new BossKw("pillow", BossPlan.Marshmallow, 3),
            new BossKw("candy", BossPlan.Colossus, 2), new BossKw("colossus", BossPlan.Colossus, 2), new BossKw("gumball", BossPlan.Colossus, 3), new BossKw("sweet", BossPlan.Colossus, 2), new BossKw("lollipop", BossPlan.Colossus, 3),
            new BossKw("cake", BossPlan.Cake, 3), new BossKw("pudding", BossPlan.Cake, 3), new BossKw("dessert", BossPlan.Cake, 3), new BossKw("cupcake", BossPlan.Cake, 3), new BossKw("pie", BossPlan.Cake, 3),
            new BossKw("jellyfish", BossPlan.JellyQueen, 3), new BossKw("jelly", BossPlan.JellyQueen, 2), new BossKw("medusa", BossPlan.JellyQueen, 3),
            new BossKw("kraken", BossPlan.Kraken, 3), new BossKw("nautilus", BossPlan.Kraken, 3), new BossKw("squid", BossPlan.Kraken, 3), new BossKw("octopus", BossPlan.Kraken, 3), new BossKw("snail", BossPlan.Kraken, 3),
            new BossKw("whale", BossPlan.Whale, 3), new BossKw("shark", BossPlan.Whale, 3), new BossKw("fish", BossPlan.Whale, 2), new BossKw("leviathan", BossPlan.Whale, 2), new BossKw("orca", BossPlan.Whale, 3),
            new BossKw("yeti", BossPlan.Yeti, 3), new BossKw("mammoth", BossPlan.Yeti, 3), new BossKw("frost", BossPlan.Yeti, 1), new BossKw("snow", BossPlan.Yeti, 2), new BossKw("ice", BossPlan.Yeti, 1),
            new BossKw("abominable", BossPlan.Yeti, 3), new BossKw("bigfoot", BossPlan.Yeti, 3), new BossKw("ape", BossPlan.Yeti, 3), new BossKw("gorilla", BossPlan.Yeti, 3),
            new BossKw("dragon", BossPlan.Dragon, 3), new BossKw("wyvern", BossPlan.Dragon, 3), new BossKw("drake", BossPlan.Dragon, 3), new BossKw("wyrm", BossPlan.Dragon, 3),
            new BossKw("golem", BossPlan.Golem, 3), new BossKw("titan", BossPlan.Golem, 2), new BossKw("giant", BossPlan.Golem, 2), new BossKw("magma", BossPlan.Golem, 1), new BossKw("lava", BossPlan.Golem, 1),
            new BossKw("ogre", BossPlan.Golem, 3), new BossKw("troll", BossPlan.Golem, 3), new BossKw("juggernaut", BossPlan.Golem, 3),
            new BossKw("phoenix", BossPlan.Phoenix, 3), new BossKw("firebird", BossPlan.Phoenix, 3), new BossKw("peacock", BossPlan.Phoenix, 3),
            new BossKw("griffin", BossPlan.Griffin, 3), new BossKw("bird", BossPlan.Griffin, 2), new BossKw("owl", BossPlan.Griffin, 3), new BossKw("eagle", BossPlan.Griffin, 3), new BossKw("hawk", BossPlan.Griffin, 3),
            new BossKw("raven", BossPlan.Griffin, 3), new BossKw("crow", BossPlan.Griffin, 3),
            new BossKw("guardian", BossPlan.Guardian, 2), new BossKw("statue", BossPlan.Guardian, 3), new BossKw("knight", BossPlan.Guardian, 3), new BossKw("celestial", BossPlan.Guardian, 2),
            new BossKw("angel", BossPlan.Guardian, 3), new BossKw("sphinx", BossPlan.Guardian, 3), new BossKw("sentinel", BossPlan.Guardian, 2), new BossKw("paladin", BossPlan.Guardian, 3),
            new BossKw("enforcer", BossPlan.Enforcer, 3), new BossKw("police", BossPlan.Enforcer, 3), new BossKw("robot", BossPlan.Enforcer, 2), new BossKw("mech", BossPlan.Enforcer, 1), new BossKw("walker", BossPlan.Enforcer, 2),
            new BossKw("android", BossPlan.Enforcer, 3),
            new BossKw("mainframe", BossPlan.Mainframe, 3), new BossKw("core", BossPlan.Mainframe, 2), new BossKw("ai", BossPlan.Mainframe, 3), new BossKw("overlord", BossPlan.Mainframe, 2),
            new BossKw("computer", BossPlan.Mainframe, 3), new BossKw("cyber", BossPlan.Mainframe, 1), new BossKw("server", BossPlan.Mainframe, 3), new BossKw("processor", BossPlan.Mainframe, 3),
            new BossKw("asteroid", BossPlan.Asteroid, 3), new BossKw("behemoth", BossPlan.Asteroid, 2), new BossKw("rock", BossPlan.Asteroid, 2), new BossKw("drill", BossPlan.Asteroid, 2),
            new BossKw("miner", BossPlan.Asteroid, 2), new BossKw("comet", BossPlan.Asteroid, 3), new BossKw("meteor", BossPlan.Asteroid, 3), new BossKw("moon", BossPlan.Asteroid, 2), new BossKw("boulder", BossPlan.Asteroid, 3),
            new BossKw("starship", BossPlan.Starship, 3), new BossKw("ship", BossPlan.Starship, 2), new BossKw("dreadnought", BossPlan.Starship, 3), new BossKw("carrier", BossPlan.Starship, 3),
            new BossKw("cruiser", BossPlan.Starship, 3), new BossKw("fleet", BossPlan.Starship, 3), new BossKw("galleon", BossPlan.Starship, 3), new BossKw("submarine", BossPlan.Starship, 3),
            new BossKw("wormhole", BossPlan.WormSerpent, 3), new BossKw("worm", BossPlan.WormSerpent, 2), new BossKw("serpent", BossPlan.WormSerpent, 2), new BossKw("snake", BossPlan.WormSerpent, 2),
            new BossKw("eel", BossPlan.WormSerpent, 3), new BossKw("centipede", BossPlan.WormSerpent, 3),
            new BossKw("singularity", BossPlan.Singularity, 3), new BossKw("blackhole", BossPlan.Singularity, 3), new BossKw("void", BossPlan.Singularity, 2), new BossKw("gravity", BossPlan.Singularity, 2),
            new BossKw("portal", BossPlan.Singularity, 2), new BossKw("vortex", BossPlan.Singularity, 3),
            new BossKw("teddy", BossPlan.Teddy, 3), new BossKw("bear", BossPlan.Teddy, 3), new BossKw("clockwork", BossPlan.Teddy, 2), new BossKw("windup", BossPlan.Teddy, 2), new BossKw("plush", BossPlan.Teddy, 3),
            new BossKw("clown", BossPlan.Clown, 3), new BossKw("jester", BossPlan.Clown, 3), new BossKw("toy", BossPlan.Clown, 2), new BossKw("jack", BossPlan.Clown, 3), new BossKw("puppet", BossPlan.Clown, 3),
            new BossKw("circus", BossPlan.Clown, 3),
            new BossKw("dream", BossPlan.DreamEater, 2), new BossKw("eater", BossPlan.DreamEater, 2), new BossKw("nightmare", BossPlan.DreamEater, 1), new BossKw("sleep", BossPlan.DreamEater, 2),
            new BossKw("cloud", BossPlan.DreamEater, 2), new BossKw("ghost", BossPlan.DreamEater, 2), new BossKw("phantom", BossPlan.DreamEater, 2),
            new BossKw("queen", BossPlan.Emperor, 2), new BossKw("king", BossPlan.Emperor, 2), new BossKw("emperor", BossPlan.Emperor, 3), new BossKw("baron", BossPlan.Emperor, 3), new BossKw("witch", BossPlan.Emperor, 3),
            new BossKw("wizard", BossPlan.Emperor, 3), new BossKw("lord", BossPlan.Emperor, 2), new BossKw("sovereign", BossPlan.Emperor, 3), new BossKw("duke", BossPlan.Emperor, 3), new BossKw("sorcerer", BossPlan.Emperor, 3),
            new BossKw("empress", BossPlan.Emperor, 3), new BossKw("prince", BossPlan.Emperor, 3),
            new BossKw("tree", BossPlan.Tree, 3), new BossKw("flower", BossPlan.Tree, 3), new BossKw("blossom", BossPlan.Tree, 3), new BossKw("treant", BossPlan.Tree, 3), new BossKw("forest", BossPlan.Tree, 2),
            new BossKw("mushroom", BossPlan.Tree, 3), new BossKw("oak", BossPlan.Tree, 3), new BossKw("grove", BossPlan.Tree, 3)
        };

        private static readonly BossPlan[] BossFallbackPlans =
        {
            BossPlan.Golem, BossPlan.Guardian, BossPlan.Mainframe, BossPlan.Asteroid, BossPlan.Whale, BossPlan.Dragon, BossPlan.Kraken,
            BossPlan.Clown, BossPlan.Tree, BossPlan.Crab, BossPlan.JellyQueen, BossPlan.Yeti, BossPlan.Starship, BossPlan.Emperor
        };

        private static BossPlan BossPlanFor(string meshId, string[] tokens, uint seed)
        {
            if (meshId != null && BossPlanById.TryGetValue(meshId, out BossPlan exact)) return exact;
            BossPlan plan = BossPlan.Golem;
            int best = 0;
            for (int t = 0; t < tokens.Length; t++)
            {
                for (int w = 0; w < BossWords.Length; w++)
                {
                    BossKw k = BossWords[w];
                    bool exactWord = tokens[t] == k.Word;
                    bool partial = !exactWord && k.Word.Length >= 4 && tokens[t].Contains(k.Word);
                    if (!exactWord && !partial) continue;
                    int score = k.Weight * 4 + (exactWord ? 1 : 0);
                    if (score > best) { best = score; plan = k.Plan; }
                }
            }
            return best > 0 ? plan : BossFallbackPlans[Pick(seed, 17, BossFallbackPlans.Length)];
        }

        /// <summary>The name of the body plan a boss resolves to — for tools and tests.</summary>
        public static string BossBodyPlan(BossDef def)
        {
            if (def == null) def = FallbackBoss;
            string id = string.IsNullOrEmpty(def.MeshId) ? (def.Id ?? "") : def.MeshId;
            return BossPlanFor(id, Tokens(id), Hashing.Of(id)).ToString();
        }

        private static Bx NewBx(BossDef def, int phase)
        {
            Bx x = new Bx { Def = def };
            int count = def.Phases != null ? def.Phases.Length : 0;
            x.Phases = Math.Max(count, 1);
            x.Phase = Math.Max(0, phase);
            if (count > 0 && x.Phase > count - 1) x.Phase = count - 1;
            x.Rage = x.Phases > 1 ? MathX.Clamp01(x.Phase / (float)(x.Phases - 1)) : MathX.Clamp01(x.Phase * 0.5f);
            if (count > 0 && def.Phases[x.Phase] != null && def.Phases[x.Phase].FormId != null) x.Form = def.Phases[x.Phase].FormId;
            string id = string.IsNullOrEmpty(def.MeshId) ? (def.Id ?? "") : def.MeshId;
            x.T = Tokens(id);
            x.Seed = Hashing.Of(id);
            uint main = def.Colour & 0xFFFFFF, accent = def.ColourAccent & 0xFFFFFF, glow = def.ColourGlow & 0xFFFFFF;
            if (main == 0 && accent == 0 && glow == 0)
            {
                float hue = Rand(x.Seed, 1) * 360f;
                main = Tint.Hsv(hue, 0.5f, 0.62f);
                accent = Tint.Hsv(hue + 150f, 0.45f, 0.85f);
                glow = Tint.Hsv(hue + 60f, 0.5f, 1f);
            }
            if (accent == 0) accent = Tint.Light(main, 0.4f);
            if (glow == 0) glow = Tint.Light(Tint.Shift(accent, 30f, 1.2f), 0.4f);
            x.Main = main; x.Accent = accent; x.Glow = glow;
            x.Dark = Tint.Dark(main, 0.42f);
            x.Light = Tint.Light(main, 0.3f);
            x.AccDark = Tint.Dark(accent, 0.38f);
            x.AccLight = Tint.Light(accent, 0.35f);
            x.Lit = Tint.Glow(Tint.Luma(glow) < 0.3f ? Tint.Light(glow, 0.5f) : glow, 255);
            x.Brow = Tint.Dark(main, 0.65f);
            x.LinkColour = main;
            float radius = def.Radius > 0.01f ? def.Radius : 1.3f;
            int n = def.Modules != null ? def.Modules.Length : 0;
            x.M = new V3[n]; x.MR = new float[n]; x.MZ = new float[n]; x.MT = new string[n][]; x.Weak = new bool[n];
            for (int i = 0; i < n; i++)
            {
                BossModuleDef m = def.Modules[i];
                if (m == null) { x.MT[i] = Array.Empty<string>(); x.MR[i] = 0.3f; continue; }
                x.M[i] = new V3(-m.OffsetX / radius, -m.OffsetY / radius, 0f);
                x.MR[i] = MathX.Clamp(m.Radius / radius, 0.12f, 0.7f);
                x.MT[i] = Tokens((m.Name ?? "") + " " + (m.MeshId ?? ""));
                x.Weak[i] = m.WeakPoint;
            }
            return x;
        }

        /// <summary>
        /// The body of a boss in the given phase (0-based; clamped to the phases the boss has). Modules
        /// are separate meshes — see <see cref="BossModule"/> and <see cref="BossModuleMount"/>.
        /// The mesh is authored for a phase Scale of 1.
        /// </summary>
        public static MeshData BossBody(BossDef def, int phase)
        {
            MeshBuilder b = BuildBoss(def, phase, out _);
            return b.ToMesh();
        }

        /// <summary>
        /// Where module <paramref name="moduleIndex"/> attaches to the body mesh returned by
        /// <see cref="BossBody"/> for the same phase, in the body's model space (nose +Y, so X and Y
        /// are the module's offsets negated; Z is the top of its cradle). Scale is always 1.
        /// </summary>
        public static Mount BossModuleMount(BossDef def, int moduleIndex, int phase = 0)
        {
            if (def == null || def.Modules == null || moduleIndex < 0 || moduleIndex >= def.Modules.Length) return new Mount(0f, 0f, 0f, 1f);
            BuildBoss(def, phase, out Bx x);
            float radius = def.Radius > 0.01f ? def.Radius : 1.3f;
            return new Mount(x.M[moduleIndex].X * radius, x.M[moduleIndex].Y * radius, x.MZ[moduleIndex] * radius, 1f);
        }

        private static MeshBuilder BuildBoss(BossDef def, int phase, out Bx context)
        {
            if (def == null) def = FallbackBoss;
            Bx last = null;
            MeshBuilder b = BuildCapped(BossTriangleBudget, mb =>
            {
                Bx x = NewBx(def, phase);
                BossRecipe(mb, x);
                last = x;
            });
            b.AmbientOcclusion(0.5f);
            b.GroundShade(0.14f);
            b.ScaleAll(def.Radius > 0.01f ? def.Radius : 1.3f);
            context = last;
            return b;
        }

        private static void BossRecipe(MeshBuilder b, Bx x)
        {
            string id = string.IsNullOrEmpty(x.Def.MeshId) ? (x.Def.Id ?? "") : x.Def.MeshId;
            switch (BossPlanFor(id, x.T, x.Seed))
            {
                case BossPlan.Crab: BsCrab(b, x); break;
                case BossPlan.Harvester: BsHarvester(b, x); break;
                case BossPlan.VineSerpent: BsVineSerpent(b, x); break;
                case BossPlan.Croc: BsCroc(b, x); break;
                case BossPlan.Marshmallow: BsMarshmallow(b, x); break;
                case BossPlan.Colossus: BsColossus(b, x); break;
                case BossPlan.JellyQueen: BsJellyQueen(b, x); break;
                case BossPlan.Kraken: BsKraken(b, x); break;
                case BossPlan.Yeti: BsYeti(b, x); break;
                case BossPlan.Dragon: BsDragon(b, x); break;
                case BossPlan.Golem: BsGolem(b, x); break;
                case BossPlan.Phoenix: BsPhoenix(b, x); break;
                case BossPlan.Griffin: BsGriffin(b, x); break;
                case BossPlan.Guardian: BsGuardian(b, x); break;
                case BossPlan.Enforcer: BsEnforcer(b, x); break;
                case BossPlan.Mainframe: BsMainframe(b, x); break;
                case BossPlan.Asteroid: BsAsteroid(b, x); break;
                case BossPlan.Starship: BsStarship(b, x); break;
                case BossPlan.WormSerpent: BsWormSerpent(b, x); break;
                case BossPlan.Singularity: BsSingularity(b, x); break;
                case BossPlan.Teddy: BsTeddy(b, x); break;
                case BossPlan.DreamEater: BsDreamEater(b, x); break;
                case BossPlan.Emperor: BsEmperor(b, x); break;
                case BossPlan.NightmareKing: BsNightmareKing(b, x); break;
                case BossPlan.Whale: BsWhale(b, x); break;
                case BossPlan.Tree: BsTree(b, x); break;
                case BossPlan.Cake: BsCake(b, x); break;
                default: BsClown(b, x); break;
            }
            // Keep the main mass at about BossFootprint whatever the recipe did.
            float r = b.RadiusXY();
            if (r > 1.5f) b.ScaleAll(1.5f / r);
            else if (r > 1e-4f && r < 1.3f) b.ScaleAll(1.3f / r);
            BossMounts(b, x);
            if (x.Cracks && x.Phase > 0) BossCracks(b, x, 2 + 2 * x.Phase);
        }

        // ---- mounts, links and shared boss parts ----------------------------------------------------

        private static void BossMounts(MeshBuilder b, Bx x)
        {
            int n = x.M.Length;
            float[] h = new float[n];
            V3[] anchor = new V3[n];
            bool[] covered = new bool[n];
            for (int i = 0; i < n; i++)
            {
                V3 p = x.M[i];
                h[i] = b.HeightAt(p.X, p.Y, MathF.Max(0.12f, x.MR[i] * 0.5f), float.NaN);
                covered[i] = !float.IsNaN(h[i]);
                if (covered[i]) continue;
                anchor[i] = V3.Zero;
                for (int s = 19; s >= 1; s--)
                {
                    float t = s / 20f;
                    float hh = b.HeightAt(p.X * t, p.Y * t, 0.1f, float.NaN);
                    if (float.IsNaN(hh)) continue;
                    anchor[i] = new V3(p.X * t * 0.94f, p.Y * t * 0.94f, MathF.Max(0.06f, hh * 0.45f));
                    break;
                }
            }
            for (int i = 0; i < n; i++)
            {
                V3 p = x.M[i];
                float r = x.MR[i];
                float z = covered[i] ? MathF.Max(h[i], 0f) + 0.02f : 0.04f;
                if (!covered[i]) BossLink(b, x, anchor[i], new V3(p.X, p.Y, 0.02f), r);
                b.Colour = x.Dark;
                b.Torus(p.X, p.Y, z, r * 0.98f, r * 0.17f, 14, 4, 'Z', r * 0.12f);
                b.Colour = x.Weak[i] ? Tint.Glow(x.Glow, 190) : x.AccDark;
                b.Ellipsoid(p.X, p.Y, z - r * 0.04f, r * 0.84f, r * 0.84f, r * 0.12f, 10, 2);
                x.MZ[i] = z + r * 0.1f;
            }
        }

        private static void BossLink(MeshBuilder b, Bx x, V3 from, V3 to, float r)
        {
            V3 d = to - from;
            float len = d.Length;
            if (len < 0.05f || x.Link == Link.None) return;
            V3 mid = (from + to) * 0.5f + new V3(0f, 0f, 0.1f + len * 0.16f);
            switch (x.Link)
            {
                case Link.Girder:
                    b.Colour = x.LinkColour;
                    b.Cyl(from, to, r * 0.34f, r * 0.3f, 6, Cap.Round, Cap.Round);
                    b.Colour = x.AccDark;
                    b.Ball(mid.X, mid.Y, (from.Z + to.Z) * 0.5f, r * 0.46f, 8, 5);
                    b.Colour = Tint.Glow(x.Glow, 200);
                    b.Ball(mid.X, mid.Y, (from.Z + to.Z) * 0.5f + r * 0.36f, r * 0.16f, 5, 3);
                    break;
                case Link.Tether:
                    b.Colour = Tint.Glow(x.Glow, 220);
                    int beads = Math.Max(2, (int)(len / 0.16f));
                    for (int i = 1; i <= beads; i++)
                    {
                        V3 q = V3.Lerp(from, to, i / (float)(beads + 1));
                        b.Ball(q.X, q.Y, q.Z + 0.05f, 0.045f, 5, 3);
                    }
                    break;
                case Link.Tentacle:
                    b.Colour = x.LinkColour;
                    b.Gradient(Tint.Light(x.LinkColour, 0.25f));
                    V3 side = new V3(-d.Y, d.X, 0f).Normalised();
                    b.Tube(new[] { from, V3.Lerp(from, to, 0.35f) + side * (len * 0.16f) + new V3(0f, 0f, 0.12f), V3.Lerp(from, to, 0.7f) - side * (len * 0.1f) + new V3(0f, 0f, 0.06f), to },
                        new[] { r * 0.8f, r * 0.7f, r * 0.6f, r * 0.55f }, 8, Cap.Round, Cap.Round, 2);
                    break;
                default:
                    b.Colour = x.LinkColour;
                    b.Tube(new[] { from, mid, to }, new[] { r * 0.62f, r * 0.56f, r * 0.5f }, 8, Cap.Round, Cap.Round, 2);
                    b.Colour = Tint.Dark(x.LinkColour, 0.3f);
                    b.Torus(to.X, to.Y, to.Z + r * 0.22f, r * 0.5f, r * 0.12f, 8, 4);
                    break;
            }
        }

        /// <summary>Glowing seams draped over whatever has been built so far: the classic "it is nearly beaten" look.</summary>
        private static void BossCracks(MeshBuilder b, Bx x, int count)
        {
            List<List<V3>> lines = new List<List<V3>>();
            for (int i = 0; i < count; i++)
            {
                float a = Rand(x.Seed, 200 + i * 7 + x.Phase * 31) * MathX.Tau, rr = 0.15f + 0.45f * Rand(x.Seed, 201 + i * 7);
                float px = MathF.Cos(a) * rr, py = MathF.Sin(a) * rr - 0.1f;
                List<V3> pts = new List<V3>();
                for (int k = 0; k < 5; k++)
                {
                    float hgt = b.HeightAt(px, py, 0.1f, float.NaN);
                    if (!float.IsNaN(hgt)) pts.Add(new V3(px, py, hgt + 0.012f));
                    a += (Rand(x.Seed, 300 + i * 11 + k) - 0.5f) * 1.6f;
                    px += MathF.Cos(a) * 0.17f; py += MathF.Sin(a) * 0.17f;
                }
                if (pts.Count >= 2) lines.Add(pts);
            }
            b.Colour = x.Lit;
            for (int i = 0; i < lines.Count; i++) b.Tube(lines[i], 0.03f, 0.012f, 4, Cap.Point, Cap.Point);
        }

        private static void ArcTube(MeshBuilder b, V3 c, V3 u, V3 v, float radius, float deg0, float deg1, float r0, float r1, int steps, int seg = 5)
        {
            steps = b.Seg(steps, 3);
            List<V3> pts = new List<V3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float a = (deg0 + (deg1 - deg0) * i / steps) * MathX.Deg2Rad;
                pts.Add(c + u * (MathF.Cos(a) * radius) + v * (MathF.Sin(a) * radius));
            }
            b.Tube(pts, r0, r1, seg, Cap.Round, Cap.Round);
        }

        /// <summary>Boss eyes: glowing machine lenses, or white creature eyes with pupils. They flare when the boss is furious.</summary>
        private static void BEyes(MeshBuilder b, Bx x, float half, float y, float z, float r, bool creature = false)
        {
            if (creature) Eyes(b, half, y, z, r, Tint.Glow(Tint.White, 70), x.Brow, true, true, 8);
            else Eyes(b, half, y, z, r, x.Lit, x.Brow, true, false, 8);
            if (x.Rage > 0.6f)
            {
                b.Sym(() =>
                {
                    b.Colour = x.Lit;
                    b.Blade(P3(half + r * 0.6f, y - r * 0.2f, z + r * 0.6f), P3(half + r * 2.3f, y - r * 1.1f, z + r * 1.6f), V3.UnitZ, r * 0.9f, r * 0.24f, 3, 4);
                });
            }
        }

        private static void Horn(MeshBuilder b, V3 root, V3 bend, V3 tip, float r, uint colour)
        {
            b.Colour = colour;
            b.Gradient(Tint.Light(colour, 0.35f));
            b.Tube(new[] { root, bend, tip }, r, r * 0.08f, 6, Cap.None, Cap.Point, 2);
        }

        private static void Crown(MeshBuilder b, float x, float y, float z, float r, float h, int points, uint metal, uint jewel)
        {
            b.Colour = metal;
            b.LatheZ(x, y, 12, Cap.None, Cap.None, z, r, z + h * 0.4f, r * 1.04f, z + h * 0.4f, r * 0.9f, z, r * 0.86f);
            using (b.At(x, y, z + h * 0.36f))
            {
                b.Radial(points, i =>
                {
                    b.Colour = metal;
                    b.Cone(P3(0f, r * 0.96f, 0f), P3(0f, r * 1.08f, h * 0.64f), r * 0.2f, 5, Cap.None);
                    b.Colour = jewel;
                    b.Ball(0f, r * 1.08f, h * 0.68f, r * 0.1f, 5, 3);
                }, 180f / points);
            }
        }

        private static void Rock(MeshBuilder b, float x, float y, float z, float rx, float ry, float rz, uint colour, uint seed, float rough = 0.18f, int seg = 8, int rings = 5)
        {
            int v0 = b.VertexCount, i0 = b.IndexCount;
            b.Colour = colour;
            b.Ellipsoid(x, y, z, rx, ry, rz, seg, rings);
            b.Displace(v0, i0, P3(x, y, z), rough, 1.6f / MathF.Max(0.2f, MathF.Max(rx, ry)), seed, true);
        }

        // =========================================================================================
        //  World 1 — Orange Island
        // =========================================================================================

        private static void BsCrab(MeshBuilder b, Bx x)
        {
            bool coconut = Has(x.T, "coconut") || x.T.Length == 0;
            b.Sym(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.05f - 0.36f * i;
                    b.Colour = x.Dark;
                    b.Tube(new[] { P3(0.85f, y, 0.06f), P3(1.22f, y - 0.1f, 0.34f), P3(1.4f, y - 0.32f, -0.08f) }, 0.14f, 0.05f, 7, Cap.None, Cap.Point, 2);
                }
            });
            b.Colour = x.Main;
            b.Gradient(x.Light);
            b.Ellipsoid(0f, -0.12f, 0.12f, 1.15f, 0.82f, 0.5f, 20, 9);
            using (b.At(0f, -0.12f, 0.03f))
            {
                b.Scale(1f, 0.72f, 1f);
                b.Colour = x.Dark;
                b.Torus(0f, 0f, 0f, 1.12f, 0.1f, 22, 5, 'Z', 0.07f);
            }
            // The husk: a fibrous coconut cap with its three dark "eyes".
            b.Colour = x.Accent;
            b.Dome(0f, -0.3f, 0.4f, 0.82f, 0.56f, 0.3f, 16, 4, 'Z', Cap.None);
            b.Colour = Tint.Dark(x.Accent, 0.5f);
            b.Ellipsoid(0f, -0.02f, 0.63f, 0.1f, 0.09f, 0.05f, 7, 2);
            b.Sym(() => b.Ellipsoid(0.24f, -0.12f, 0.65f, 0.09f, 0.08f, 0.05f, 7, 2));
            if (x.Phase == 0)
            {
                // A jaunty palm sprout — it does not survive the first phase.
                b.Colour = Tint.WoodDark;
                b.Tube(new[] { P3(0.36f, -0.52f, 0.6f), P3(0.42f, -0.56f, 0.84f), P3(0.38f, -0.62f, 1.02f) }, 0.05f, 0.035f, 5, Cap.None, Cap.Round);
                using (b.At(0.38f, -0.62f, 1.02f))
                    b.Radial(6, i => Leaf(b, P3(0f, 0f, 0f), P3(0f, 0.44f, -0.08f), 0.2f, (i & 1) == 0 ? Tint.Leaf : Tint.LeafDark, 0.2f));
                if (coconut)
                {
                    b.Colour = Tint.Orange;
                    b.Ball(-0.42f, -0.5f, 0.7f, 0.15f, 8, 5);
                    Leaf(b, P3(-0.42f, -0.5f, 0.84f), P3(-0.24f, -0.42f, 0.9f), 0.12f, Tint.Leaf);
                }
            }
            else
            {
                b.Colour = Tint.WoodDark;
                b.Cyl(P3(0.36f, -0.52f, 0.6f), P3(0.4f, -0.55f, 0.74f), 0.06f, 0.05f, 5, Cap.None, Cap.Flat);
                // Spikes spring out round the back of the shell.
                using (b.At(0f, -0.12f, 0.2f))
                {
                    b.Scale(1f, 0.72f, 1f);
                    b.Colour = x.AccLight;
                    b.Radial(7, i => b.Spike(P3(0f, 1.02f, 0f), P3(0f, 1.34f, 0.26f), 0.12f, 5), 105f, 150f);
                }
            }
            // Eye stalks and a scowl.
            b.Sym(() =>
            {
                b.Colour = x.Dark;
                b.Capsule(P3(0.32f, 0.52f, 0.3f), P3(0.36f, 0.66f, 0.8f), 0.08f, 0.07f, 6);
            });
            BEyes(b, x, 0.36f, 0.7f, 0.9f, 0.17f, true);
            b.Sym(() =>
            {
                b.Colour = x.Light;
                b.RBox(0.13f, 0.68f, 0.1f, 0.1f, 0.09f, 0.14f, 0.05f, 1, 1);
            });
            x.LinkColour = x.Main;
        }

        private static void BsHarvester(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = x.Dark;
            b.Sym(() =>
            {
                b.Colour = Tint.Gunmetal;
                b.RBox(1.0f, -0.2f, -0.02f, 0.2f, 0.9f, 0.24f, 0.16f, 2, 2);
                b.Colour = Tint.SteelDark;
                for (int i = 0; i < 4; i++) b.Cyl(P3(1.2f, -0.86f + 0.44f * i, -0.02f), P3(1.25f, -0.86f + 0.44f * i, -0.02f), 0.17f, 0.13f, 8, Cap.None, Cap.Flat);
            });
            b.Colour = x.Main;
            b.RBox(0f, -0.2f, 0.16f, 0.85f, 0.82f, 0.34f, 0.2f, 3, 2);
            b.Colour = x.Accent;
            b.RBox(0f, -0.2f, 0.36f, 0.87f, 0.52f, 0.05f, 0.04f, 2, 1);
            b.Colour = x.Dark;
            b.LoftY(10, Cap.None, Cap.Round, S(0f, 0.45f, 0.14f, 0.5f, 0.22f, 3f), S(0f, 0.8f, 0.08f, 0.42f, 0.14f, 3f), S(0f, 1.08f, 0.04f, 0.34f, 0.1f, 3f));
            // Exhaust stacks.
            b.Sym(() =>
            {
                b.Colour = Tint.Steel;
                b.Cyl(P3(0.56f, -0.84f, 0.4f), P3(0.6f, -0.94f, 1.02f), 0.11f, 0.09f, 8, Cap.None, Cap.None);
                b.Colour = Tint.Gunmetal;
                b.Torus(0.6f, -0.94f, 1.02f, 0.1f, 0.035f, 8, 4);
                if (x.Phase > 0) Flame(b, P3(0.6f, -0.94f, 1.0f), P3(0.66f, -1.08f, 1.26f + 0.14f * x.Phase), 0.2f, 0xFF7A1A, x.Glow, V3.UnitY);
            });
            if (x.Phase < 2)
            {
                // The driver's hood.
                b.Colour = x.Light;
                b.Dome(0f, -0.3f, 0.48f, 0.5f, 0.5f, 0.42f, 14, 5, 'Z', Cap.None);
                b.Colour = x.Brow;
                b.LoftY(10, Cap.Flat, Cap.Round, S(0f, -0.02f, 0.62f, 0.36f, 0.11f, 3f), S(0f, 0.2f, 0.56f, 0.3f, 0.09f, 3f));
                BEyes(b, x, 0.15f, 0.2f, 0.6f, 0.085f);
            }
            else
            {
                // Devourer: the hood has burst open round a ravenous core.
                b.Sym(() =>
                {
                    using (b.At(0.3f, -0.3f, 0.5f))
                    {
                        b.RotY(48f);
                        b.Colour = x.Light;
                        b.Ellipsoid(0.1f, 0f, 0f, 0.3f, 0.5f, 0.4f, 8, 5, 'X', 0f, 90f, Cap.None, Cap.Flat);
                    }
                });
                b.Colour = x.Lit;
                b.Ball(0f, -0.3f, 0.58f, 0.36f, 12, 7);
                b.Colour = Tint.Ink;
                b.Ellipsoid(0f, -0.1f, 0.74f, 0.2f, 0.14f, 0.12f, 8, 3);
                using (b.At(0f, -0.3f, 0.52f))
                {
                    b.Colour = Tint.White;
                    b.Radial(10, i => b.Cone(P3(0f, 0.4f, 0f), P3(0f, 0.3f, 0.3f), 0.07f, 4, Cap.None));
                }
                BEyes(b, x, 0.3f, 0.34f, 0.5f, 0.09f);
            }
            if (x.Phase == 0)
            {
                // Harvester: a reel either side of the juice tank.
                b.Sym(() =>
                {
                    b.Colour = x.Dark;
                    b.Capsule(P3(0.9f, 0.5f, 0.2f), P3(0.94f, 1.0f, 0.12f), 0.08f, 0.07f, 6);
                    b.Colour = x.Accent;
                    b.Cyl(P3(0.36f, 1.0f, 0.12f), P3(0.94f, 1.0f, 0.12f), 0.1f, 0.1f, 8, Cap.Flat, Cap.Flat);
                    b.Colour = Tint.Steel;
                    for (int k = 0; k < 6; k++)
                    {
                        using (b.At(0.65f, 1.0f, 0.12f))
                        {
                            b.RotX(60f * k);
                            b.Box(0f, 0f, 0.2f, 0.28f, 0.02f, 0.04f);
                        }
                    }
                });
            }
            else
            {
                // Shredder: circular saws.
                b.Sym(() =>
                {
                    b.Colour = x.Dark;
                    b.Capsule(P3(0.8f, 0.5f, 0.2f), P3(0.66f, 0.98f, 0.14f), 0.09f, 0.08f, 6);
                    using (b.At(0.66f, 1.0f, 0.14f))
                    {
                        b.Colour = Tint.Steel;
                        b.Extrude(Shape2D.Gear(12, 0.38f, 0.29f), -0.03f, 0.03f);
                        b.Colour = x.Accent;
                        b.Coin(0f, 0f, 0f, 0.13f, 0.06f, 8);
                    }
                    if (x.Phase >= 2)
                    {
                        using (b.At(1.0f, 0.5f, 0.22f))
                        {
                            b.Colour = Tint.Steel;
                            b.Extrude(Shape2D.Gear(10, 0.3f, 0.22f), -0.03f, 0.03f);
                            b.Colour = x.Lit;
                            b.Coin(0f, 0f, 0f, 0.1f, 0.05f, 8);
                        }
                    }
                });
            }
            // Warning lamps on the shoulders.
            b.Sym(() =>
            {
                b.Colour = Tint.Glow(x.Phase == 0 ? x.Accent : 0xFF4D3D, 220);
                b.Dome(0.66f, 0.3f, 0.5f, 0.1f, 0.1f, 0.1f, 7, 3);
            });
        }

        // =========================================================================================
        //  World 2 — Emerald Amazon
        // =========================================================================================

        private static void BsVineSerpent(MeshBuilder b, Bx x)
        {
            x.Link = Link.None;
            V3 tail = x.MountOr(x.Find("rattle", "tail"), -1.45f, -0.45f);
            float a0 = MathF.Atan2(tail.Y + 0.1f, tail.X);
            float a1 = MathX.HalfPi + MathX.Tau;
            while (a1 - a0 > MathX.Tau * 1.5f) a0 += MathX.Tau;
            while (a1 - a0 < MathX.Tau * 0.9f) a0 -= MathX.Tau;
            int n = b.Seg(26, 12);
            List<V3> pts = new List<V3>(n + 1);
            List<float> rad = new List<float>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = a0 + (a1 - a0) * t;
                float rho = MathX.Lerp(1.26f, 0.3f, MathF.Pow(t, 0.85f));
                pts.Add(P3(MathF.Cos(a) * rho, MathF.Sin(a) * rho - 0.1f, 0.06f + 0.5f * t * t));
                rad.Add(0.09f + 0.2f * MathX.SmoothStep(0f, 0.3f, t) - 0.03f * MathX.SmoothStep(0.8f, 1f, t));
            }
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.Tube(pts, rad, 10, Cap.Round, Cap.Round);
            uint stripe = Tint.Mix(x.Main, x.Accent, 0.55f);
            b.Paint(v0, (p, c) => Hashing.Noise(p.X * 3f, p.Y * 3f, p.Z * 6f, x.Seed) > 0.56f ? stripe : c);
            // Leaves, buds and (when cross) thorns along the coils.
            for (int i = 2; i < n - 2; i += 2)
            {
                V3 p = pts[i];
                V3 outward = new V3(p.X, p.Y + 0.1f, 0f).Normalised();
                float r = rad[i];
                if ((i / 2) % 2 == 0) Leaf(b, p + outward * (r * 0.6f) + P3(0f, 0f, r * 0.5f), p + outward * (r + 0.3f) + P3(0f, 0f, r * 0.5f + 0.1f), 0.2f, (i & 2) == 0 ? x.Accent : Tint.Leaf);
                else if (x.Phase > 0)
                {
                    b.Colour = x.AccLight;
                    b.Cone(p + P3(0f, 0f, r * 0.7f), p + outward * (r * 0.8f) + P3(0f, 0f, r + 0.22f), 0.06f, 5, Cap.None);
                }
                if (i % 6 == 0)
                {
                    V3 f = p + P3(0f, 0f, r + 0.02f);
                    if (x.Phase == 0)
                    {
                        b.Colour = x.Glow;
                        b.Ball(f.X, f.Y, f.Z + 0.02f, 0.08f, 6, 4);
                    }
                    else
                    {
                        using (b.At(f.X, f.Y, f.Z))
                        {
                            b.Colour = Tint.Glow(x.Glow, 150);
                            b.Radial(5, k => b.Blade(P3(0f, 0.03f, 0f), P3(0f, 0.2f, 0.05f), V3.UnitZ, 0.13f, 0.03f, 3, 4));
                            b.Colour = Tint.Glow(Tint.Gold, 200);
                            b.Ball(0f, 0f, 0.03f, 0.05f, 5, 3);
                        }
                    }
                }
            }
            // The head rests on the top coil, looking at the player.
            b.Colour = x.Main;
            b.Gradient(x.Light);
            b.LoftY(14, Cap.Round, Cap.Round, S(0f, 0.2f, 0.52f, 0.3f, 0.24f), S(0f, 0.55f, 0.52f, 0.42f, 0.28f), S(0f, 0.9f, 0.46f, 0.36f, 0.2f, 2.6f), S(0f, 1.16f, 0.42f, 0.24f, 0.13f, 2.6f));
            b.Sym(() =>
            {
                // Leafy frill behind the jaw.
                for (int i = 0; i < 3; i++)
                    Leaf(b, P3(0.3f, 0.36f, 0.5f), P3(0.72f + 0.06f * i, 0.24f - 0.2f * i, 0.56f + 0.08f * i), 0.24f, i == 1 ? x.Accent : Tint.Leaf, 0.15f);
                b.Colour = Tint.Ink;
                b.Ball(0.1f, 1.3f, 0.47f, 0.03f, 4, 2);
                if (x.Phase > 0)
                {
                    b.Colour = Tint.White;
                    b.Cone(P3(0.16f, 1.22f, 0.36f), P3(0.17f, 1.32f, 0.2f), 0.05f, 4, Cap.None);
                }
            });
            BEyes(b, x, 0.33f, 0.62f, 0.72f, 0.1f);
            b.Colour = Tint.Red;
            b.Blade(P3(0f, 1.34f, 0.38f), P3(0f, 1.52f, 0.34f), V3.UnitZ, 0.08f, 0.02f, 2, 4);
            x.Cracks = false;
        }

        private static void BsCroc(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Main;
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LoftY(16, Cap.Round, Cap.Round,
                S(0f, -0.95f, 0.12f, 0.3f, 0.2f, 2.6f), S(0f, -0.5f, 0.16f, 0.62f, 0.3f, 2.6f), S(0f, 0f, 0.18f, 0.72f, 0.34f, 2.6f), S(0f, 0.4f, 0.2f, 0.6f, 0.32f, 2.6f), S(0f, 0.66f, 0.2f, 0.5f, 0.28f, 2.8f));
            b.Paint(v0, (p, c) => p.Z < 0.02f ? Tint.Mix(c, x.Light, 0.8f) : c);
            // Lower jaw, lined with teeth; the "Open Jaws" module sits on top of it.
            b.Colour = Tint.Mix(x.Main, 0xE8A0A8, 0.6f);
            b.LoftY(12, Cap.None, Cap.Round, S(0f, 0.55f, 0.06f, 0.48f, 0.1f, 3f), S(0f, 1.0f, 0.04f, 0.4f, 0.08f, 3f), S(0f, 1.36f, 0.03f, 0.27f, 0.07f, 3f));
            b.Sym(() =>
            {
                b.Colour = Tint.White;
                for (int i = 0; i < 5; i++) b.Cone(P3(0.44f - 0.04f * i, 0.66f + 0.15f * i, 0.1f), P3(0.45f - 0.04f * i, 0.68f + 0.15f * i, 0.26f), 0.05f, 4, Cap.None);
                // Eye turrets.
                b.Colour = x.Main;
                b.Ball(0.3f, 0.42f, 0.46f, 0.18f, 8, 5);
                b.Colour = x.Lit;
                b.Ball(0.33f, 0.51f, 0.51f, 0.1f, 7, 4);
                b.Colour = Tint.Ink;
                b.Ellipsoid(0.34f, 0.58f, 0.54f, 0.025f, 0.03f, 0.06f, 4, 3);
                b.Colour = x.Brow;
                using (b.At(0.3f, 0.42f, 0.62f))
                {
                    b.RotZ(20f);
                    b.RBox(0f, 0f, 0f, 0.2f, 0.12f, 0.04f, 0.03f, 1, 1);
                }
                // Legs: the fore-paws carry the shoulder weapons.
                b.Colour = x.Dark;
                b.Capsule(P3(0.55f, 0.3f, 0.1f), P3(0.72f, 0.72f, 0.06f), 0.2f, 0.24f, 8);
                b.Capsule(P3(0.58f, -0.5f, 0.1f), P3(0.96f, -0.72f, 0.02f), 0.2f, 0.17f, 8);
                b.Colour = Tint.White;
                for (int i = 0; i < 3; i++) b.Cone(P3(0.92f + 0.07f * i, -0.82f + 0.07f * i, 0f), P3(1.0f + 0.09f * i, -0.94f + 0.06f * i, -0.04f), 0.04f, 4, Cap.None);
            });
            // Armour down the back: plates at first, then spikes, then glowing vents.
            for (int i = 0; i < 5; i++)
            {
                float y = 0.2f - 0.26f * i, w = 0.36f - 0.045f * i, z = 0.5f - 0.035f * i;
                b.Colour = x.Accent;
                b.RBox(0f, y, z, w, 0.1f, 0.06f, 0.04f, 1, 1);
                if (x.Phase >= 1)
                {
                    b.Colour = x.AccLight;
                    b.Spike(P3(0f, y, z + 0.04f), P3(0f, y - 0.1f, z + 0.36f - 0.03f * i), 0.1f, 4);
                }
                if (x.Phase >= 2)
                {
                    b.Colour = x.Lit;
                    b.Box(0f, y + 0.13f, z - 0.01f, w * 0.8f, 0.02f, 0.03f);
                }
                b.Sym(() =>
                {
                    b.Colour = x.AccDark;
                    b.RBox(w + 0.16f, y, z - 0.1f, 0.1f, 0.09f, 0.05f, 0.03f, 1, 1);
                });
            }
            // The tail swings round to carry its cannon.
            V3 t = x.MountOr(x.Find("tail"), -1.36f, -0.32f);
            float sx = t.X < 0f ? -1f : 1f, ax = MathF.Max(0.9f, MathF.Abs(t.X));
            b.Colour = x.Main;
            b.Gradient(x.Dark);
            b.Tube(new[] { P3(0f, -0.86f, 0.14f), P3(sx * ax * 0.34f, -1.24f, 0.12f), P3(sx * ax * 0.8f, -1.06f, 0.1f), P3(sx * ax * 0.96f, t.Y - 0.3f, 0.08f) },
                new[] { 0.3f, 0.26f, 0.2f, 0.13f }, 10, Cap.None, Cap.Round, 3);
        }

        // =========================================================================================
        //  World 3 — Candy Cosmos
        // =========================================================================================

        private static void BsMarshmallow(MeshBuilder b, Bx x)
        {
            bool puffed = x.FormIs("puffed"), toasted = x.FormIs("toasted"), walker = x.FormIs("walker");
            x.Cracks = false;
            x.Link = Link.Girder;
            x.LinkColour = x.Accent;
            float rz = puffed ? 0.86f : 0.6f, rx = puffed ? 1.22f : 1.08f;
            uint toast = 0xC98B4A;
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.Pillow(0f, -0.1f, 0.3f, rx, rx * 0.86f, rz, puffed ? 2.4f : 3.2f, puffed ? 2.2f : 3.4f, 22, 10);
            float toastLevel = toasted ? 0.85f : (puffed ? 0f : x.Rage * 0.3f);
            if (toastLevel > 0f)
                b.Paint(v0, (p, c) =>
                {
                    float k = MathX.Clamp01((p.Z - (0.3f + rz * (0.85f - toastLevel))) * 4f) * (0.6f + 0.4f * Hashing.Noise(p.X * 2f, p.Y * 2f, 0f, x.Seed));
                    return Tint.Mix(c, toast, k);
                });
            // Pink sugar bands.
            b.Colour = x.Accent;
            using (b.At(0f, -0.1f, 0.3f))
            {
                b.Scale(1f, 0.86f, 1f);
                b.Torus(0f, 0f, -rz * 0.45f, rx * 0.97f, 0.05f, 24, 4, 'Z', 0.04f);
            }
            // Legs.
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? 1f : -1f, sy = i < 2 ? 1f : -1f;
                if (walker)
                {
                    b.Colour = x.AccDark;
                    b.Tube(new[] { P3(sx * 0.7f, sy * 0.5f - 0.1f, 0.1f), P3(sx * 1.12f, sy * 0.82f - 0.1f, 0.5f), P3(sx * 1.3f, sy * 0.96f - 0.1f, -0.1f) }, 0.1f, 0.08f, 7, Cap.None, Cap.Round, 2);
                    b.Colour = x.Accent;
                    b.Ball(sx * 1.12f, sy * 0.82f - 0.1f, 0.5f, 0.15f, 8, 5);
                    b.Colour = x.Main;
                    b.Ellipsoid(sx * 1.3f, sy * 0.98f - 0.1f, -0.14f, 0.2f, 0.2f, 0.12f, 8, 4);
                }
                else
                {
                    b.Colour = x.Main;
                    b.Ellipsoid(sx * 0.8f, sy * 0.66f - 0.1f, -0.2f, 0.26f, 0.26f, 0.2f, 10, 5);
                }
            }
            // The face, on the front slope.
            float fz = 0.3f + rz * 0.47f, fy = -0.1f + rx * 0.86f * 0.94f;
            b.Sym(() =>
            {
                b.Colour = Tint.Ink;
                b.Ellipsoid(0.3f, fy, fz, 0.13f, 0.11f, 0.16f, 9, 5);
                b.Colour = Tint.Glow(Tint.White, 160);
                b.Ball(0.34f, fy + 0.07f, fz + 0.1f, 0.045f, 5, 3);
                b.Colour = Tint.Pink;
                b.Ellipsoid(0.56f, fy + 0.02f, fz - 0.14f, 0.13f, 0.08f, 0.08f, 7, 3);
                if (toasted || x.Rage > 0.5f)
                {
                    b.Colour = Tint.Dark(toast, 0.4f);
                    using (b.At(0.3f, fy - 0.02f, fz + 0.2f))
                    {
                        b.RotZ(24f);
                        b.RBox(0f, 0f, 0f, 0.19f, 0.06f, 0.045f, 0.02f, 1, 1);
                    }
                }
            });
            b.Colour = Tint.Ink;
            if (puffed) b.Ellipsoid(0f, fy + 0.1f, fz - 0.2f, 0.1f, 0.06f, 0.1f, 7, 3);
            else b.Tube(new[] { P3(-0.14f, fy + 0.07f, fz - 0.24f), P3(0f, fy + 0.11f, fz - 0.17f), P3(0.14f, fy + 0.07f, fz - 0.24f) }, 0.035f, 0.035f, 5, Cap.Round, Cap.Round);
            if (puffed)
            {
                // Little steam puffs.
                for (int i = 0; i < 5; i++)
                {
                    float a = 2.2f + i * 0.9f;
                    b.Colour = Tint.Glow(Tint.White, 90);
                    b.Ball(MathF.Cos(a) * 0.6f, MathF.Sin(a) * 0.5f - 0.3f, 0.3f + rz + 0.12f + 0.07f * (i % 2), 0.11f - 0.012f * i, 6, 4);
                }
            }
            if (walker)
            {
                b.Sym(() =>
                {
                    b.Colour = x.AccDark;
                    b.RBox(0.62f, -0.2f, 0.3f + rz, 0.16f, 0.3f, 0.12f, 0.06f, 2, 1);
                    Barrel(b, 0.62f, 0.3f + rz, 0.05f, 0.56f, 0.09f, Tint.Gunmetal, x.Glow);
                });
                b.Colour = Tint.Gunmetal;
                b.Cyl(P3(0f, -0.5f, 0.3f + rz * 0.9f), P3(0f, -0.62f, 0.56f + rz), 0.03f, 0.02f, 4, Cap.None, Cap.None);
                b.Colour = x.Lit;
                b.Ball(0f, -0.62f, 0.6f + rz, 0.07f, 6, 4);
            }
            else if (!puffed && !toasted && x.Phase == 0)
            {
                // A little chef's bobble to start with.
                b.Colour = x.Accent;
                b.Ball(0f, -0.3f, 0.3f + rz + 0.08f, 0.16f, 8, 5);
            }
        }

        private static void BsColossus(MeshBuilder b, Bx x)
        {
            x.Link = Link.Girder;
            x.LinkColour = Tint.White;
            x.Cracks = false;
            uint icing = x.Main;
            int flavour = x.Phase % 4;
            if (x.FormIs("strawberry")) flavour = 0; else if (x.FormIs("blue_raspberry")) flavour = 1; else if (x.FormIs("sour_apple")) flavour = 2; else if (x.FormIs("vanilla")) flavour = 3;
            else if (x.Form.Length == 0 && x.Phases <= 1) flavour = -1;
            if (flavour == 0) icing = 0xFF5C8A; else if (flavour == 1) icing = 0x3FA9FF; else if (flavour == 2) icing = 0x8BE04E; else if (flavour == 3) icing = 0xFFF1C9;
            // Striped barrel body.
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LatheZ(0f, -0.1f, 24, Cap.Flat, Cap.None, -0.12f, 0.96f, 0.16f, 1.02f, 0.46f, 0.88f, 0.62f, 0.62f);
            b.Paint(v0, (p, c) => ((int)MathF.Floor((MathF.Atan2(p.Y + 0.1f, p.X) + MathX.Pi) / (MathX.Tau / 12f)) & 1) == 0 ? c : x.Accent);
            // Icing collar with drips, in the flavour of the moment.
            b.Colour = icing;
            b.Torus(0f, -0.1f, 0.6f, 0.62f, 0.12f, 20, 6);
            using (b.At(0f, -0.1f, 0f))
                b.Radial(10, i => b.Capsule(P3(0f, 0.7f, 0.56f), P3(0f, 0.86f + 0.02f * (i % 3), 0.4f - 0.06f * (i % 3)), 0.08f, 0.06f, 6), 18f);
            // Gumball-machine head.
            b.Colour = Tint.Steel;
            b.LatheZ(0f, -0.1f, 14, Cap.None, Cap.None, 0.6f, 0.5f, 0.72f, 0.46f);
            uint[] gum = { 0xFF5A5F, 0xFFE14D, 0x4FA8FF, 0x5FD36A, 0xFF8FB3, 0xB26BFF };
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f, r = 0.1f + 0.2f * Rand(x.Seed, i);
                b.Colour = Tint.Glow(flavour >= 0 && (i & 1) == 0 ? icing : gum[i % gum.Length], 70);
                b.Ball(MathF.Cos(a) * r, -0.1f + MathF.Sin(a) * r, 0.86f + 0.14f * Rand(x.Seed, i + 20), 0.13f, 6, 4);
            }
            b.Colour = Tint.Glow(Tint.Glass, 50);
            b.Ellipsoid(0f, -0.1f, 0.74f, 0.46f, 0.46f, 0.5f, 16, 6, 'Z', 0f, 90f, Cap.None, Cap.Flat);
            b.Colour = icing;
            b.Dome(0f, -0.1f, 1.2f, 0.2f, 0.2f, 0.1f, 10, 3);
            // Topping.
            if (flavour == 0 || flavour < 0)
            {
                b.Colour = Tint.Red;
                b.Ellipsoid(0f, -0.1f, 1.38f, 0.13f, 0.13f, 0.16f, 8, 5);
                Leaf(b, P3(0f, -0.1f, 1.52f), P3(0.16f, -0.04f, 1.56f), 0.1f, Tint.Leaf);
            }
            else if (flavour == 1)
            {
                b.Colour = 0x3559C7;
                for (int i = 0; i < 5; i++) b.Ball(0.07f * MathF.Cos(i * 1.26f), -0.1f + 0.07f * MathF.Sin(i * 1.26f), 1.34f + (i == 0 ? 0.08f : 0f), 0.07f, 5, 3);
            }
            else if (flavour == 2)
            {
                b.Colour = 0x6BD136;
                b.Ball(0f, -0.1f, 1.4f, 0.15f, 8, 5);
                b.Colour = Tint.WoodDark;
                b.Cyl(P3(0f, -0.1f, 1.52f), P3(0.03f, -0.1f, 1.66f), 0.02f, 0.015f, 4, Cap.None, Cap.Flat);
                Leaf(b, P3(0.02f, -0.1f, 1.6f), P3(0.2f, -0.06f, 1.66f), 0.1f, Tint.Leaf);
            }
            else
            {
                b.Colour = 0xD9A766;
                using (b.At(0f, -0.1f, 1.3f))
                {
                    b.RotY(18f);
                    b.RBox(0f, 0f, 0.14f, 0.1f, 0.03f, 0.2f, 0.02f, 1, 1);
                }
            }
            // Eyes on the collar, and lollipop shoulders.
            BEyes(b, x, 0.2f, 0.44f, 0.72f, 0.09f);
            b.Sym(() =>
            {
                int s0 = b.VertexCount;
                b.Colour = Tint.White;
                b.Coin(0.98f, -0.14f, 0.52f, 0.34f, 0.09f, 14, 0.2f);
                b.Paint(s0, (p, c) =>
                {
                    float dx = MathF.Abs(p.X) - 0.98f, dy = p.Y + 0.14f;
                    return MathF.Sin(MathF.Atan2(dy, dx) * 2f + MathF.Sqrt(dx * dx + dy * dy) * 16f) > 0f ? c : icing;
                });
                b.Colour = x.AccDark;
                b.Capsule(P3(0.62f, -0.12f, 0.42f), P3(0.9f, -0.14f, 0.46f), 0.1f, 0.1f, 6);
            });
            // Sprinkles when it is getting desperate.
            if (x.Rage > 0.6f)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 0.63f, r = 0.74f;
                    b.Colour = Tint.Glow(gum[i % gum.Length], 160);
                    b.Capsule(MathF.Cos(a) * r, -0.1f + MathF.Sin(a) * r, 0.58f, MathF.Cos(a + 0.12f) * r, -0.1f + MathF.Sin(a + 0.12f) * r, 0.62f, 0.03f, 4);
                }
            }
        }

        // =========================================================================================
        //  World 4 — Ocean of Dreams
        // =========================================================================================

        private static void BsJellyQueen(MeshBuilder b, Bx x)
        {
            x.Link = Link.Tentacle;
            x.LinkColour = x.Accent;
            x.Cracks = false;
            // Trailing tentacles first, so the bell sits on top.
            for (int i = 0; i < 7; i++)
            {
                float a = MathX.Pi * (1.08f + 0.84f * i / 6f), spread = x.Phase > 0 ? 1.18f : 1f;
                float px = MathF.Cos(a) * 0.74f, py = MathF.Sin(a) * 0.6f;
                b.Colour = Tint.Glow(x.Accent, 90);
                b.Gradient(Tint.Glow(x.Glow, 190));
                b.Tube(new[] { P3(px, py, 0f), P3(px * spread * 1.15f + 0.07f, py - 0.3f, -0.04f), P3(px * spread * 1.2f - 0.07f, py - 0.56f, -0.06f), P3(px * spread * 1.3f + 0.05f, MathF.Max(py - 0.82f, -1.4f), -0.08f) },
                    0.075f, 0.02f, 6, Cap.None, Cap.Point, 2);
            }
            b.Colour = Tint.Glow(x.Main, 60);
            b.Gradient(Tint.Glow(x.Light, 110));
            b.Dome(0f, 0f, 0f, 1.12f, 1.08f, 0.76f, 24, 8, 'Z', Cap.Flat);
            // Scalloped hem.
            b.Radial(16, i =>
            {
                b.Colour = Tint.Glow(i % 2 == 0 ? x.Accent : x.AccLight, 120);
                b.Ellipsoid(0f, 1.08f, 0.0f, 0.2f, 0.12f, 0.11f, 7, 4);
            });
            // The four-leaf glow inside the bell.
            b.Radial(4, i =>
            {
                b.Colour = Tint.Glow(x.Accent, 170);
                b.Ellipsoid(0f, 0.36f, 0.66f, 0.17f, 0.24f, 0.05f, 9, 2);
            }, 45f);
            // Crown.
            Crown(b, 0f, -0.14f, 0.72f, 0.3f, 0.3f + 0.16f * x.Rage, 5, Tint.Gold, x.Lit);
            // A regal, rather cross face.
            b.Sym(() =>
            {
                b.Colour = Tint.Ink;
                b.Ellipsoid(0.26f, 0.62f, 0.5f, 0.07f, 0.06f, 0.1f, 7, 4);
                b.Colour = Tint.Glow(Tint.White, 200);
                b.Ball(0.28f, 0.66f, 0.56f, 0.025f, 4, 2);
                b.Colour = Tint.Ink;
                for (int k = 0; k < 3; k++) b.Capsule(0.31f + 0.03f * k, 0.6f, 0.6f, 0.36f + 0.05f * k, 0.56f, 0.68f, 0.012f, 3);
                b.Colour = Tint.Pink;
                b.Ellipsoid(0.44f, 0.72f, 0.34f, 0.09f, 0.05f, 0.06f, 6, 3);
            });
            b.Colour = Tint.Ink;
            b.Tube(new[] { P3(-0.08f, 0.9f, 0.34f), P3(0f, 0.93f, 0.38f), P3(0.08f, 0.9f, 0.34f) }, 0.018f, 0.018f, 4, Cap.Round, Cap.Round);
            if (x.Phase > 0)
            {
                // Royal Tempest: sparks leap round the hem.
                b.Radial(6, i =>
                {
                    b.Colour = x.Lit;
                    using (b.At(0f, 1.26f, 0.2f))
                    {
                        b.RotX(70f);
                        b.Extrude(Shape2D.Bolt(0.16f, 0.4f), -0.02f, 0.02f);
                    }
                }, 30f);
            }
        }

        private static void BsKraken(MeshBuilder b, Bx x)
        {
            x.Link = Link.Tentacle;
            x.LinkColour = Tint.Mix(x.Main, x.Accent, 0.35f);
            // Spiral shell.
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.Ellipsoid(0f, -0.42f, 0.26f, 0.98f, 0.92f, 0.62f, 22, 9);
            uint band = Tint.Mix(x.Main, x.Accent, 0.75f);
            b.Paint(v0, (p, c) =>
            {
                float dx = p.X, dy = p.Y + 0.42f, r = MathF.Sqrt(dx * dx + dy * dy);
                return MathF.Sin(MathF.Atan2(dy, dx) * 1f + r * 9f) > 0.25f ? band : c;
            });
            int steps = b.Seg(30, 12);
            List<V3> sp = new List<V3>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = 1.2f + t * 9.4f, r = 0.84f * (1f - t * 0.9f);
                float xx = MathF.Cos(a) * r, yy = MathF.Sin(a) * r * 0.94f;
                sp.Add(P3(xx, yy - 0.42f, 0.27f + 0.62f * MathF.Sqrt(MathF.Max(0f, 1f - (xx * xx) / 0.96f - (yy * yy) / 0.85f))));
            }
            b.Colour = x.AccLight;
            b.Tube(sp, 0.06f, 0.03f, 5, Cap.Round, Cap.Round);
            // Hood and mantle at the front, round the great eye.
            b.Colour = x.Accent;
            b.Ellipsoid(0f, 0.3f, 0.3f, 0.74f, 0.4f, 0.4f, 16, 6);
            b.Colour = Tint.Light(x.Main, 0.2f);
            b.LoftY(14, Cap.None, Cap.Round, S(0f, 0.4f, 0.14f, 0.62f, 0.24f), S(0f, 0.8f, 0.1f, 0.56f, 0.2f), S(0f, 1.1f, 0.06f, 0.4f, 0.14f));
            b.Sym(() =>
            {
                // Feeler tentacles under the chin.
                for (int i = 0; i < 2; i++)
                {
                    b.Colour = x.LinkColour;
                    b.Tube(new[] { P3(0.16f + 0.2f * i, 1.04f, 0.04f), P3(0.2f + 0.26f * i, 1.26f, 0.02f), P3(0.12f + 0.3f * i, 1.4f, 0.06f) }, 0.07f, 0.03f, 6, Cap.None, Cap.Round, 2);
                }
                b.Colour = x.Lit;
                b.Ball(0.52f, 0.62f, 0.3f, 0.07f, 6, 4);
                b.Ball(0.6f, 0.44f, 0.34f, 0.05f, 5, 3);
            });
            if (x.Phase > 0)
            {
                // Barnacle spikes on the shell.
                using (b.At(0f, -0.42f, 0.26f))
                {
                    b.Radial(5 + 2 * x.Phase, i =>
                    {
                        b.Colour = x.AccLight;
                        b.Spike(P3(0f, 0.6f, 0.44f), P3(0f, 0.82f, 0.76f), 0.1f, 5);
                    }, 100f, 250f);
                }
            }
        }

        // =========================================================================================
        //  World 5 — Frost Kingdom
        // =========================================================================================

        private static void BsYeti(MeshBuilder b, Bx x)
        {
            x.LinkColour = x.Main;
            x.Cracks = false;
            uint fur = x.Main, face = Tint.Mix(x.Accent, 0x5B7A99, 0.45f);
            // Shaggy tufts round the base.
            b.Radial(16, i =>
            {
                b.Colour = Tint.Dark(fur, 0.08f + 0.05f * (i % 2));
                b.Cone(P3(0f, 0.86f, 0.1f), P3(0f, 1.26f + 0.08f * (i % 3), -0.12f), 0.22f, 6, Cap.None);
            });
            b.Colour = fur;
            b.Gradient(Tint.Dark(fur, 0.14f));
            b.Ellipsoid(0f, -0.08f, 0.22f, 1.08f, 0.94f, 0.66f, 20, 9);
            // Head.
            b.Colour = fur;
            b.Ball(0f, 0.12f, 0.86f, 0.52f, 16, 9);
            b.Colour = face;
            b.Ellipsoid(0f, 0.36f, 1.02f, 0.38f, 0.32f, 0.32f, 12, 6);
            // Mouth with two friendly-ish fangs.
            b.Colour = Tint.Ink;
            b.Ellipsoid(0f, 0.66f, 0.92f, 0.17f + 0.05f * x.Rage, 0.06f, 0.07f + 0.06f * x.Rage, 8, 3);
            b.Sym(() =>
            {
                b.Colour = Tint.White;
                b.Cone(P3(0.11f, 0.7f, 0.9f), P3(0.12f, 0.74f, 1.06f), 0.05f, 4, Cap.None);
                // Curling ice horns.
                Horn(b, P3(0.36f, 0.0f, 1.16f), P3(0.66f, -0.1f, 1.36f), P3(0.72f, 0.2f, 1.56f), 0.13f, x.Accent);
                // Shoulders.
                b.Colour = fur;
                b.Ellipsoid(0.86f, 0.04f, 0.5f, 0.34f, 0.36f, 0.3f, 10, 6);
            });
            BEyes(b, x, 0.17f, 0.5f, 1.23f, 0.12f, true);
            b.Colour = Tint.Dark(face, 0.4f);
            b.Ellipsoid(0f, 0.65f, 1.12f, 0.07f, 0.05f, 0.05f, 6, 3);
            // Tuft on the crown.
            b.Colour = fur;
            for (int i = 0; i < 3; i++) b.Cone(P3(-0.1f + 0.1f * i, 0.0f, 1.3f), P3(-0.16f + 0.16f * i, -0.1f, 1.56f), 0.1f, 5, Cap.None);
            if (x.Phase > 0)
            {
                // Abominable Tantrum: a ridge of icicles bursts out of its back.
                b.Radial(7, i =>
                {
                    b.Colour = Tint.Glow(Tint.Light(x.Accent, 0.4f), 110);
                    b.Spike(P3(0f, 0.7f, 0.5f), P3(0f, 1.16f, 0.96f + 0.1f * (i % 2)), 0.14f, 5);
                }, 120f, 120f);
            }
        }

        private static void BsDragon(MeshBuilder b, Bx x)
        {
            x.Link = Link.None;
            x.Cracks = false;
            uint crystal = Tint.Glow(x.Glow, 150), membrane = Tint.Mix(x.Main, x.Accent, 0.5f);
            // Tail.
            b.Colour = x.Main;
            b.Gradient(x.Accent);
            b.Tube(new[] { P3(0f, -0.5f, 0.2f), P3(0.22f, -0.9f, 0.14f), P3(-0.12f, -1.22f, 0.1f), P3(0.2f, -1.42f, 0.1f) }, new[] { 0.3f, 0.22f, 0.13f, 0.03f }, 10, Cap.None, Cap.Point, 3);
            b.Colour = crystal;
            b.Spike(P3(0.2f, -1.42f, 0.1f), P3(0.38f, -1.5f, 0.2f), 0.1f, 4);
            // Body and chest.
            int v0 = b.VertexCount;
            b.Colour = x.Main;
            b.LoftY(16, Cap.Round, Cap.Round, S(0f, -0.6f, 0.2f, 0.3f, 0.24f), S(0f, -0.1f, 0.24f, 0.5f, 0.34f), S(0f, 0.5f, 0.24f, 0.56f, 0.36f), S(0f, 0.9f, 0.16f, 0.4f, 0.26f));
            b.Paint(v0, (p, c) => p.Z < 0.1f ? Tint.Mix(c, Tint.White, 0.45f) : c);
            // Wings: bone, membrane and crystal fingers.
            V3 wm = x.MountOr(x.Find("wing"), 1.38f, -0.07f);
            float span = MathX.Clamp(MathF.Abs(wm.X), 1.1f, 1.42f);
            b.Sym(() =>
            {
                b.Colour = membrane;
                b.Gradient(Tint.Glow(x.Accent, 90));
                b.Extrude(new[] { 0.3f, 0.3f, 0.36f, -0.36f, 0.62f, -0.2f, 0.8f, -0.62f, 1.02f, -0.3f, 1.26f, -0.66f, span + 0.06f, -0.1f, span - 0.06f, 0.34f, 0.8f, 0.5f }, 0.3f, 0.36f, 0.06f, 0.02f);
                b.Colour = x.Main;
                b.Tube(new[] { P3(0.3f, 0.28f, 0.4f), P3(0.8f, 0.52f, 0.46f), P3(span - 0.04f, 0.34f, 0.4f) }, 0.1f, 0.06f, 7, Cap.Round, Cap.Round, 2);
                b.Colour = crystal;
                b.Spike(P3(span - 0.04f, 0.34f, 0.4f), P3(span + 0.08f, 0.62f, 0.5f), 0.08f, 4);
                b.Spike(P3(0.8f, 0.52f, 0.46f), P3(0.86f, 0.82f, 0.6f), 0.08f, 4);
            });
            // Neck and head, raised and looking down at the player.
            b.Colour = x.Main;
            b.Tube(new[] { P3(0f, 0.3f, 0.5f), P3(0f, 0.2f, 0.86f), P3(0f, 0.42f, 1.1f) }, new[] { 0.3f, 0.24f, 0.24f }, 10, Cap.None, Cap.Round, 2);
            b.LoftY(12, Cap.Round, Cap.Round, S(0f, 0.3f, 1.12f, 0.27f, 0.22f), S(0f, 0.62f, 1.06f, 0.25f, 0.18f, 2.6f), S(0f, 0.92f, 0.98f, 0.16f, 0.11f, 2.6f));
            b.Sym(() =>
            {
                Horn(b, P3(0.16f, 0.26f, 1.26f), P3(0.34f, 0.02f, 1.46f), P3(0.3f, -0.26f, 1.66f), 0.08f, x.Accent);
                b.Colour = Tint.Ink;
                b.Ball(0.08f, 1.04f, 1.0f, 0.025f, 4, 2);
                b.Colour = membrane;
                b.Blade(P3(0.24f, 0.4f, 1.1f), P3(0.52f, 0.26f, 1.2f), V3.UnitZ, 0.2f, 0.03f, 3, 4);
            });
            BEyes(b, x, 0.17f, 0.56f, 1.2f, 0.07f);
            // Crystal spines along the back; more of them as the fight goes on.
            int spines = 4 + 2 * x.Phase;
            for (int i = 0; i < spines; i++)
            {
                float t = i / (float)(spines - 1), y = 0.2f - 1.3f * t;
                b.Colour = (i & 1) == 0 ? crystal : Tint.Glow(x.Accent, 150);
                b.Spike(P3(0f, y, 0.46f - 0.2f * t), P3(0f, y - 0.14f, 0.86f - 0.36f * t + 0.1f * x.Rage), 0.11f - 0.04f * t, 5);
            }
            if (x.Final)
            {
                // Aurora Unbound: ribbons of light between the wings.
                for (int k = 0; k < 3; k++)
                {
                    b.Colour = Tint.Glow(k == 1 ? x.Accent : x.Glow, 220);
                    ArcTube(b, P3(0f, -0.3f - 0.18f * k, 0.3f), V3.UnitX, V3.UnitZ, 1.0f + 0.14f * k, 18f, 162f, 0.035f, 0.035f, 14, 4);
                }
            }
        }

        // =========================================================================================
        //  World 6 — Volcano Realm
        // =========================================================================================

        private static void BsGolem(MeshBuilder b, Bx x)
        {
            bool molten = x.FormIs("molten_core") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.Arm;
            uint rock = molten ? Tint.Mix(x.Main, x.Glow, 0.3f) : x.Main;
            uint plate = Tint.Luma(x.Accent) < 0.2f ? Tint.Light(x.Accent, 0.12f) : x.Accent;
            x.LinkColour = rock;
            int v0 = b.VertexCount;
            Rock(b, 0f, -0.1f, 0.24f, 0.98f, 0.84f, 0.6f, rock, x.Seed, 0.12f, 16, 8);
            b.Sym(() =>
            {
                Rock(b, 0.92f, 0.0f, 0.46f, 0.46f, 0.48f, 0.42f, rock, x.Seed + 5u, 0.16f, 9, 6);
                // Forearms and fists, planted either side of the chest.
                Rock(b, 1.02f, 0.5f, 0.2f, 0.26f, 0.4f, 0.24f, rock, x.Seed + 7u, 0.14f, 8, 5);
                Rock(b, 0.98f, 0.96f, 0.14f, 0.3f, 0.3f, 0.26f, Tint.Dark(rock, 0.15f), x.Seed + 9u, 0.16f, 8, 5);
            });
            if (molten)
            {
                // The shell has gone: what is left glows from the inside.
                b.Paint(v0, (p, c) =>
                {
                    float k = Hashing.Noise(p.X * 2.4f, p.Y * 2.4f, p.Z * 2.4f, x.Seed + 3u);
                    return k > 0.5f ? Tint.Glow(Tint.Mix(x.Glow, 0xFFE27A, (k - 0.5f) * 2f), (int)(120 + 260 * (k - 0.5f))) : c;
                });
                b.Sym(() =>
                {
                    Flame(b, P3(0.9f, -0.1f, 0.8f), P3(1.0f, -0.36f, 1.34f), 0.4f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                    Flame(b, P3(0.5f, -0.5f, 0.7f), P3(0.56f, -0.76f, 1.16f), 0.34f, 0xFF5A1A, 0xFFE27A, V3.UnitY);
                });
            }
            else
            {
                // Obsidian armour: pauldrons, a helm and back plates. Fewer survive each phase.
                b.Sym(() =>
                {
                    b.Colour = plate;
                    b.Faceted(() => b.Dome(0.94f, -0.02f, 0.66f, 0.46f, 0.48f, 0.3f, 7, 2, 'Z', Cap.None));
                    b.Colour = x.Lit;
                    b.Box(0.94f, 0.3f, 0.74f, 0.2f, 0.02f, 0.02f);
                    if (x.Phase == 0)
                    {
                        b.Colour = plate;
                        b.Faceted(() => b.Ellipsoid(0.5f, -0.6f, 0.62f, 0.34f, 0.3f, 0.2f, 6, 3));
                    }
                });
            }
            // Head, sunk between the shoulders.
            Rock(b, 0f, 0.16f, 0.82f, 0.36f, 0.36f, 0.32f, Tint.Light(rock, 0.1f), x.Seed + 11u, 0.1f, 10, 6);
            if (!molten)
            {
                b.Colour = plate;
                b.Faceted(() => b.Dome(0f, 0.1f, 0.96f, 0.4f, 0.4f, 0.26f, 7, 2, 'Z', Cap.None));
                Horn(b, P3(0.3f, 0.06f, 1.06f), P3(0.5f, 0.02f, 1.26f), P3(0.46f, 0.16f, 1.46f), 0.09f, plate);
                Horn(b, P3(-0.3f, 0.06f, 1.06f), P3(-0.5f, 0.02f, 1.26f), P3(-0.46f, 0.16f, 1.46f), 0.09f, plate);
            }
            BEyes(b, x, 0.15f, 0.46f, 0.86f, 0.08f);
            b.Colour = x.Lit;
            b.Ellipsoid(0f, 0.5f, 0.68f, 0.14f, 0.04f, 0.04f + 0.04f * x.Rage, 6, 2);
            // Seams of lava; they widen as the armour comes off.
            for (int i = 0; i < 3 + 2 * x.Phase; i++)
            {
                float a = 3.6f + i * 0.86f;
                b.Colour = x.Lit;
                b.Tube(new[] { P3(MathF.Cos(a) * 0.3f, MathF.Sin(a) * 0.3f - 0.2f, 0.82f), P3(MathF.Cos(a + 0.2f) * 0.62f, MathF.Sin(a + 0.2f) * 0.56f - 0.2f, 0.7f), P3(MathF.Cos(a - 0.1f) * 0.86f, MathF.Sin(a - 0.1f) * 0.76f - 0.14f, 0.5f) },
                    0.035f + 0.012f * x.Phase, 0.015f, 4, Cap.Point, Cap.Point);
            }
            x.Cracks = false;
        }

        private static void BsPhoenix(MeshBuilder b, Bx x)
        {
            bool reborn = x.FormIs("inferno_reborn") || (x.Form.Length == 0 && x.Final);
            x.Link = Link.None;
            x.Cracks = false;
            uint body = reborn ? Tint.Glow(Tint.Mix(x.Main, 0xFFB300, 0.55f), 110) : x.Main;
            uint tip = Tint.Glow(x.Glow, 230), hot = reborn ? 0xFFB300u : 0xFF7A1Au;
            // Tail plumes, sweeping back.
            for (int i = 0; i < (reborn ? 7 : 5); i++)
            {
                float f = reborn ? (i - 3) / 3f : (i - 2) / 2f;
                b.Colour = Tint.Mix(body, x.Accent, 0.5f);
                b.Gradient(tip);
                b.Blade(P3(f * 0.14f, -0.5f, 0.2f), P3(f * (reborn ? 0.9f : 0.62f), -1.42f + 0.22f * MathF.Abs(f), 0.12f), V3.UnitZ, 0.3f, 0.05f, 5, 6, 0.6f, 0.06f);
            }
            // Wings: layered feathers.
            int feathers = reborn ? 8 : 6;
            b.Sym(() =>
            {
                b.Colour = body;
                b.Tube(new[] { P3(0.3f, 0.1f, 0.34f), P3(0.72f, 0.3f, 0.44f), P3(1.12f, 0.12f, 0.36f) }, 0.14f, 0.07f, 8, Cap.Round, Cap.Round, 2);
                for (int i = 0; i < feathers; i++)
                {
                    float t = i / (float)(feathers - 1), ang = (28f - 96f * t) * MathX.Deg2Rad, len = (reborn ? 0.74f : 0.6f) * (1f - 0.28f * t);
                    V3 root = V3.Lerp(P3(1.12f, 0.12f, 0.34f), P3(0.36f, 0.06f, 0.3f), t);
                    b.Colour = t < 0.5f ? Tint.Mix(body, x.Accent, 0.35f) : body;
                    b.Gradient(Tint.Glow(Tint.Mix(hot, x.Glow, 0.5f), 200));
                    b.Blade(root, root + P3(MathF.Cos(ang) * len * 0.5f, -MathF.Abs(MathF.Sin(ang)) * len - 0.2f, 0.02f), V3.UnitZ, 0.3f, 0.05f, 4, 6, 0.6f, 0.05f);
                }
            });
            // Body, breast and head.
            b.Colour = body;
            b.Ellipsoid(0f, 0.04f, 0.24f, 0.46f, 0.66f, 0.4f, 16, 8);
            b.Colour = Tint.Mix(body, x.Glow, 0.6f);
            b.Ellipsoid(0f, 0.42f, 0.2f, 0.36f, 0.4f, 0.3f, 12, 6);
            b.Colour = body;
            b.Ball(0f, 0.2f, 0.78f, 0.3f, 14, 8);
            b.Colour = Tint.Gold;
            b.Cyl(P3(0f, 0.44f, 0.74f), P3(0f, 0.78f, 0.6f), 0.13f, 0f, 8, Cap.None, Cap.None);
            BEyes(b, x, 0.15f, 0.4f, 0.9f, 0.07f);
            // Crest of flame.
            for (int i = 0; i < (reborn ? 5 : 3); i++)
            {
                float f = reborn ? (i - 2) * 0.5f : (i - 1) * 0.7f;
                Flame(b, P3(f * 0.12f, 0.1f, 1.02f), P3(f * 0.34f, -0.24f, 1.4f + (reborn ? 0.24f : 0f) - 0.1f * MathF.Abs(f)), 0.2f, hot, x.Glow, V3.UnitY);
            }
            if (x.Phase > 0)
            {
                // Firestorm: embers circle it.
                b.Radial(8 + 4 * x.Phase, i =>
                {
                    b.Colour = tip;
                    b.Ball(0f, 1.02f + 0.1f * (i % 3), 0.3f + 0.16f * (i % 2), 0.05f, 5, 3);
                }, 12f);
            }
            if (reborn)
            {
                b.Colour = Tint.Glow(0xFFE27A, 230);
                b.Torus(0f, 0.2f, 1.18f, 0.36f, 0.035f, 16, 4);
            }
        }
    }
}
