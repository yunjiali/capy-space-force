using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>Instrument presets for the music soft-synth. Each call returns a fresh patch so tracks may tweak their copy.</summary>
    internal static class Patches
    {
        // ---- struck and plucked (FM)
        public static MusicPatch Marimba() => new MusicPatch
        {
            Fm = true, FmRatio = 4f, FmIndex = 1.5f, FmIndexDecay = 0.035f, FmIndexFloor = 0.02f,
            Attack = 0.002f, Decay = 0.28f, Sustain = 0f, Release = 0.2f, Gain = 0.26f, Gate = 1f, Reverb = 0.3f, Delay = 0.1f
        };

        public static MusicPatch SteelPan() => new MusicPatch
        {
            Fm = true, FmRatio = 2f, FmIndex = 1.7f, FmIndexDecay = 0.22f, FmIndexFloor = 0.2f,
            Attack = 0.003f, Decay = 0.55f, Sustain = 0f, Release = 0.3f, Gain = 0.25f, Gate = 1f, Reverb = 0.35f, Delay = 0.15f
        };

        public static MusicPatch Kalimba() => new MusicPatch
        {
            Fm = true, FmRatio = 3f, FmIndex = 1.6f, FmIndexDecay = 0.06f, FmIndexFloor = 0.04f,
            Attack = 0.002f, Decay = 0.4f, Sustain = 0f, Release = 0.3f, Gain = 0.24f, Gate = 1f, Reverb = 0.35f, Delay = 0.18f
        };

        public static MusicPatch Glock() => new MusicPatch
        {
            Fm = true, FmRatio = 3.5f, FmIndex = 1.4f, FmIndexDecay = 0.12f, FmIndexFloor = 0.05f,
            Attack = 0.002f, Decay = 0.7f, Sustain = 0f, Release = 0.5f, Gain = 0.2f, Gate = 1f, Reverb = 0.45f, Delay = 0.15f
        };

        public static MusicPatch MusicBox() => new MusicPatch
        {
            Fm = true, FmRatio = 5f, FmIndex = 1.1f, FmIndexDecay = 0.1f, FmIndexFloor = 0.08f,
            Attack = 0.002f, Decay = 0.55f, Sustain = 0f, Release = 0.45f, Gain = 0.21f, Gate = 1f, Reverb = 0.4f, Delay = 0.15f
        };

        public static MusicPatch EPiano() => new MusicPatch
        {
            Fm = true, FmRatio = 1f, FmIndex = 1.9f, FmIndexDecay = 0.3f, FmIndexFloor = 0.2f,
            Attack = 0.003f, Decay = 1.1f, Sustain = 0f, Release = 0.25f, Gain = 0.24f, Gate = 1f, Reverb = 0.3f, Delay = 0.1f
        };

        public static MusicPatch Harp() => new MusicPatch
        {
            Fm = true, FmRatio = 2f, FmIndex = 2.3f, FmIndexDecay = 0.16f, FmIndexFloor = 0.05f,
            Attack = 0.002f, Decay = 0.5f, Sustain = 0f, Release = 0.4f, Gain = 0.2f, Gate = 1f, Reverb = 0.4f, Delay = 0.2f
        };

        public static MusicPatch Organ() => new MusicPatch
        {
            Fm = true, FmRatio = 2f, FmIndex = 0.9f, FmIndexDecay = 1f, FmIndexFloor = 1f,
            Attack = 0.008f, Decay = 0.1f, Sustain = 0.9f, Release = 0.07f, Gain = 0.13f, Gate = 0.8f, Reverb = 0.25f, Delay = 0.1f
        };

        // ---- sustained leads
        public static MusicPatch Flute() => new MusicPatch
        {
            Wave = Wave.Triangle, Filter = true, Cutoff = 4500f, KeyTrack = 0.6f, Q = 0.7f,
            Attack = 0.035f, Decay = 0.2f, Sustain = 0.85f, Release = 0.14f, VibDepth = 0.14f, VibDelay = 0.2f,
            Gain = 0.24f, Gate = 0.92f, Reverb = 0.35f, Delay = 0.15f
        };

        public static MusicPatch Whistle() => new MusicPatch
        {
            // A sine "whistle" with a little steady 1:1 FM so that it keeps some upper harmonics.
            Fm = true, FmRatio = 1f, FmIndex = 0.95f, FmIndexDecay = 1f, FmIndexFloor = 1f,
            Attack = 0.03f, Decay = 0.2f, Sustain = 0.9f, Release = 0.12f,
            VibRate = 5.8f, VibDepth = 0.18f, VibDelay = 0.15f, Gain = 0.21f, Gate = 0.9f, Reverb = 0.4f, Delay = 0.2f
        };

        public static MusicPatch SoftSquare() => new MusicPatch
        {
            Wave = Wave.Square, Filter = true, Cutoff = 3000f, KeyTrack = 0.5f, Q = 0.7f,
            Attack = 0.008f, Decay = 0.15f, Sustain = 0.7f, Release = 0.1f, VibDepth = 0.1f,
            Gain = 0.17f, Gate = 0.88f, Reverb = 0.3f, Delay = 0.2f
        };

        public static MusicPatch PulseLead() => new MusicPatch
        {
            Wave = Wave.Pulse, PulseWidth = 0.28f, Filter = true, Cutoff = 2800f, CutoffEnv = 1f, CutoffDecay = 0.15f, Q = 0.8f,
            Attack = 0.006f, Decay = 0.15f, Sustain = 0.65f, Release = 0.1f, VibDepth = 0.1f,
            Gain = 0.17f, Gate = 0.85f, Reverb = 0.3f, Delay = 0.22f
        };

        public static MusicPatch SawLead() => new MusicPatch
        {
            Wave = Wave.Saw, Detune = 9f, Osc2Mix = 0.6f, Filter = true, Cutoff = 2400f, CutoffEnv = 1.4f, CutoffDecay = 0.25f, Q = 1.1f,
            Attack = 0.012f, Decay = 0.25f, Sustain = 0.7f, Release = 0.16f, VibRate = 5.5f, VibDepth = 0.12f, VibDelay = 0.22f,
            Gain = 0.17f, Gate = 0.9f, Reverb = 0.3f, Delay = 0.22f
        };

        public static MusicPatch Brass() => new MusicPatch
        {
            Wave = Wave.Saw, Detune = 7f, Osc2Mix = 0.6f, Filter = true, Cutoff = 1700f, CutoffEnv = 2f, CutoffDecay = 0.18f, Q = 0.9f,
            Attack = 0.03f, Decay = 0.2f, Sustain = 0.8f, Release = 0.15f, VibDepth = 0.08f, VibDelay = 0.25f,
            Gain = 0.18f, Gate = 0.9f, Reverb = 0.3f, Delay = 0.12f
        };

        // ---- pads
        public static MusicPatch WarmPad() => new MusicPatch
        {
            Wave = Wave.Saw, Detune = 11f, Osc2Mix = 0.7f, Filter = true, Cutoff = 1300f, KeyTrack = 0.3f, Q = 0.7f,
            Attack = 0.3f, Decay = 0.6f, Sustain = 0.8f, Release = 0.55f, Gain = 0.06f, Gate = 1f, VelSense = 0.2f, Reverb = 0.4f
        };

        public static MusicPatch GlassPad() => new MusicPatch
        {
            Fm = true, FmRatio = 2f, FmIndex = 0.8f, FmIndexDecay = 1.5f, FmIndexFloor = 0.5f,
            Attack = 0.35f, Decay = 0.8f, Sustain = 0.8f, Release = 0.6f, Gain = 0.07f, Gate = 1f, VelSense = 0.2f, Reverb = 0.5f
        };

        public static MusicPatch SoftPad() => new MusicPatch
        {
            Wave = Wave.Triangle, Detune = 8f, Osc2Mix = 0.7f, Filter = true, Cutoff = 1500f, KeyTrack = 0.3f,
            Attack = 0.4f, Decay = 0.6f, Sustain = 0.85f, Release = 0.6f, Gain = 0.085f, Gate = 1f, VelSense = 0.2f, Reverb = 0.45f
        };

        public static MusicPatch StringPad() => new MusicPatch
        {
            Wave = Wave.Saw, Detune = 16f, Osc2Mix = 0.8f, Filter = true, Cutoff = 2200f, KeyTrack = 0.4f, Q = 0.7f,
            Attack = 0.25f, Decay = 0.6f, Sustain = 0.8f, Release = 0.5f, Gain = 0.05f, Gate = 1f, VelSense = 0.2f, Reverb = 0.45f
        };

        // ---- basses (all carry harmonics so that they survive small speakers)
        public static MusicPatch SubBass() => new MusicPatch
        {
            Wave = Wave.Triangle, SubMix = 0.25f, Filter = true, Cutoff = 1200f, KeyTrack = 0.3f,
            Attack = 0.006f, Decay = 0.25f, Sustain = 0.75f, Release = 0.08f, Gain = 0.2f, Gate = 0.85f, Reverb = 0f
        };

        public static MusicPatch SawBass() => new MusicPatch
        {
            Wave = Wave.Saw, SubMix = 0.3f, Filter = true, Cutoff = 650f, CutoffEnv = 2.2f, CutoffDecay = 0.13f, KeyTrack = 0.3f, Q = 1.3f,
            Attack = 0.004f, Decay = 0.2f, Sustain = 0.7f, Release = 0.07f, Gain = 0.15f, Gate = 0.8f, Reverb = 0f
        };

        public static MusicPatch SquareBass() => new MusicPatch
        {
            Wave = Wave.Square, Filter = true, Cutoff = 800f, CutoffEnv = 1.5f, CutoffDecay = 0.1f, KeyTrack = 0.3f, Q = 1f,
            Attack = 0.004f, Decay = 0.2f, Sustain = 0.7f, Release = 0.07f, Gain = 0.13f, Gate = 0.8f, Reverb = 0f
        };

        public static MusicPatch PluckBass() => new MusicPatch
        {
            Fm = true, FmRatio = 1f, FmIndex = 2.6f, FmIndexDecay = 0.07f, FmIndexFloor = 0.12f,
            Attack = 0.003f, Decay = 0.35f, Sustain = 0.25f, Release = 0.1f, Gain = 0.2f, Gate = 0.9f, Reverb = 0.03f
        };

        // ---- arpeggio synths
        public static MusicPatch PluckArp() => new MusicPatch
        {
            Wave = Wave.Saw, Filter = true, Cutoff = 1200f, CutoffEnv = 3f, CutoffDecay = 0.07f, KeyTrack = 0.5f, Q = 1.2f,
            Attack = 0.003f, Decay = 0.16f, Sustain = 0f, Release = 0.12f, Gain = 0.15f, Gate = 1f, Reverb = 0.25f, Delay = 0.3f
        };

        public static MusicPatch SquareArp() => new MusicPatch
        {
            Wave = Wave.Square, Filter = true, Cutoff = 2200f, CutoffEnv = 1.2f, CutoffDecay = 0.08f, KeyTrack = 0.5f, Q = 0.8f,
            Attack = 0.003f, Decay = 0.12f, Sustain = 0.15f, Release = 0.08f, Gain = 0.1f, Gate = 0.8f, Reverb = 0.2f, Delay = 0.3f
        };

        // ---- Zen Mode
        public static MusicPatch ZenBell() => new MusicPatch
        {
            Fm = true, FmRatio = 3.5f, FmIndex = 1f, FmIndexDecay = 0.3f, FmIndexFloor = 0.03f,
            Attack = 0.006f, Decay = 1.3f, Sustain = 0f, Release = 1f, Gain = 0.14f, Gate = 1f, VelSense = 0.6f, Reverb = 0.7f, Delay = 0.2f
        };

        public static MusicPatch ZenPad() => new MusicPatch
        {
            Wave = Wave.Sine, Detune = 5f, Osc2Mix = 1f, Attack = 0.9f, Decay = 1f, Sustain = 1f, Release = 0.9f,
            Gain = 0.085f, Gate = 1f, VelSense = 0.3f, Reverb = 0.5f
        };

        /// <summary>A quieter copy of a lead preset for counter-melodies and arpeggios.</summary>
        public static MusicPatch Soft(MusicPatch p, float gainScale = 0.6f)
        {
            p.Gain *= gainScale;
            return p;
        }
    }

    /// <summary>Synthesised drum sounds and the kits built from them.</summary>
    internal static class Kits
    {
        private static DrumPatch SoftKick() => new DrumPatch
        {
            ToneStart = 125f, ToneEnd = 56f, PitchTau = 0.035f, ToneTau = 0.12f, ToneLevel = 1f,
            NoiseLevel = 0.25f, NoiseTau = 0.01f, NoiseHz = 3000f, NoiseMode = FilterMode.LowPass, Gain = 0.3f, Reverb = 0f
        };

        private static DrumPatch PunchKick() => new DrumPatch
        {
            ToneStart = 175f, ToneEnd = 58f, PitchTau = 0.025f, ToneTau = 0.11f, ToneLevel = 1f,
            NoiseLevel = 0.32f, NoiseTau = 0.008f, NoiseHz = 3200f, NoiseMode = FilterMode.LowPass, Gain = 0.34f, Reverb = 0f
        };

        private static DrumPatch SoftSnare() => new DrumPatch
        {
            ToneStart = 195f, ToneEnd = 172f, ToneTau = 0.07f, ToneLevel = 0.5f,
            NoiseLevel = 0.7f, NoiseTau = 0.09f, NoiseHz = 2600f, NoiseQ = 0.7f, Gain = 0.26f, Reverb = 0.16f
        };

        private static DrumPatch TightSnare() => new DrumPatch
        {
            ToneStart = 225f, ToneEnd = 182f, ToneTau = 0.05f, ToneLevel = 0.45f,
            NoiseLevel = 0.9f, NoiseTau = 0.07f, NoiseHz = 3200f, NoiseQ = 0.6f, Gain = 0.28f, Reverb = 0.12f
        };

        private static DrumPatch Clap() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.09f, NoiseHz = 1500f, NoiseQ = 1.2f, Attack = 0.004f, Gain = 0.26f, Reverb = 0.22f
        };

        private static DrumPatch Rim() => new DrumPatch
        {
            ToneStart = 1720f, ToneEnd = 1650f, ToneTau = 0.018f, ToneLevel = 1f,
            NoiseLevel = 0.3f, NoiseTau = 0.01f, NoiseHz = 3000f, Gain = 0.16f, Reverb = 0.2f
        };

        private static DrumPatch Hat() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.022f, NoiseHz = 7000f, NoiseQ = 0.9f, Gain = 0.13f, Pan = 0.25f, Reverb = 0.04f
        };

        /// <summary>A longer, airier closed hat for the gentle kits, which have little else above 4 kHz.</summary>
        private static DrumPatch SoftHat() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.03f, NoiseHz = 6500f, NoiseQ = 0.8f, Attack = 0.002f, Gain = 0.17f, Pan = 0.25f, Reverb = 0.06f
        };

        private static DrumPatch OpenHat() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.13f, NoiseHz = 6500f, NoiseQ = 0.9f, Gain = 0.1f, Pan = 0.25f, Reverb = 0.06f
        };

        private static DrumPatch Shaker() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.035f, NoiseHz = 5000f, NoiseQ = 1.2f, Attack = 0.008f, Gain = 0.16f, Pan = -0.3f, Reverb = 0.06f
        };

        private static DrumPatch Conga(float hz, float pan) => new DrumPatch
        {
            ToneStart = hz * 1.12f, ToneEnd = hz, PitchTau = 0.02f, ToneTau = 0.11f, ToneLevel = 1f,
            NoiseLevel = 0.18f, NoiseTau = 0.01f, NoiseHz = 2500f, Gain = 0.2f, Pan = pan, Reverb = 0.2f
        };

        private static DrumPatch Tom(float hz, float pan) => new DrumPatch
        {
            ToneStart = hz * 1.5f, ToneEnd = hz, PitchTau = 0.06f, ToneTau = 0.16f, ToneLevel = 1f,
            NoiseLevel = 0.1f, NoiseTau = 0.02f, NoiseHz = 1800f, Gain = 0.3f, Pan = pan, Reverb = 0.15f
        };

        private static DrumPatch Clave() => new DrumPatch
        {
            ToneStart = 1280f, ToneEnd = 1250f, ToneTau = 0.03f, ToneLevel = 1f, Gain = 0.1f, Pan = -0.3f, Reverb = 0.25f
        };

        private static DrumPatch Tambourine() => new DrumPatch
        {
            NoiseLevel = 1f, NoiseTau = 0.06f, NoiseHz = 6000f, NoiseQ = 1.5f, Attack = 0.003f, Gain = 0.15f, Pan = -0.3f, Reverb = 0.1f
        };

        private static DrumPatch[] Make(DrumPatch kick, DrumPatch snare, DrumPatch hat, DrumPatch open, DrumPatch a, DrumPatch b)
            => new[] { kick, snare, hat, open, a, b };

        /// <summary>Gentle kit for menus and calm worlds: soft kick, rim-ish snare, shaker.</summary>
        public static DrumPatch[] Soft() => Make(SoftKick(), SoftSnare(), SoftHat(), OpenHat(), Shaker(), Tom(110f, 0.2f));

        /// <summary>Hand percussion for the island and jungle worlds.</summary>
        public static DrumPatch[] Tropical() => Make(SoftKick(), Rim(), Shaker(), OpenHat(), Conga(250f, -0.35f), Conga(170f, 0.35f));

        /// <summary>Tight electronic kit for upbeat and synthetic worlds.</summary>
        public static DrumPatch[] Electro() => Make(PunchKick(), Clap(), Hat(), OpenHat(), Clave(), Tom(120f, 0.2f));

        /// <summary>Driving kit for bosses and intense worlds.</summary>
        public static DrumPatch[] Power() => Make(PunchKick(), TightSnare(), Hat(), OpenHat(), Tom(150f, -0.25f), Tom(100f, 0.25f));

        /// <summary>Light, glittering kit for dreamy and icy worlds.</summary>
        public static DrumPatch[] Sparkle() => Make(SoftKick(), Rim(), SoftHat(), OpenHat(), Tambourine(), Clave());
    }

    /// <summary>
    /// The nineteen music tracks as data. Chords are scale degrees, drums / bass / arpeggios are step
    /// patterns, and the melodies are composed from each track's identifier by <see cref="MusicComposer"/>.
    /// </summary>
    internal static class MusicTracks
    {
        public static readonly TrackDef[] All = Build();

        private static SectionDef Sec(char name, string chords, string kick, string snare, string hat, string perc, string bass, string arp)
            => new SectionDef { Name = name, Chords = chords, Kick = kick, Snare = snare, Hat = hat, Perc = perc, Bass = bass, Arp = arp };

        private static TrackDef[] Build()
        {
            TrackDef[] tracks =
            {
                Menu(), Hangar(),
                OrangeIsland(), EmeraldAmazon(), CandyCosmos(), OceanOfDreams(), FrostKingdom(), VolcanoRealm(),
                SkyTemple(), CyberCity(), AsteroidFrontier(), GravityGalaxy(), DreamWonderland(), NightmareCitadel(),
                Boss(), BossFinal(), Survival(), BossRush(), Results()
            };
            foreach (TrackDef t in tracks) Validate(t);
            return tracks;
        }

        private static void Validate(TrackDef t)
        {
            int S = t.StepsPerBar;
            if (string.IsNullOrEmpty(t.Form)) throw new InvalidOperationException(t.Id + ": no form");
            if (t.Fill != null && t.Fill.Length != S / 2) throw new InvalidOperationException(t.Id + ": fill must be half a bar");
            foreach (SectionDef s in t.Sections)
            {
                foreach (string pattern in new[] { s.Kick, s.Snare, s.Hat, s.Perc, s.Bass, s.Arp })
                {
                    if (string.IsNullOrEmpty(pattern)) continue;
                    if (pattern.Length != S && pattern.Length != 2 * S)
                        throw new InvalidOperationException(t.Id + "/" + s.Name + ": pattern '" + pattern + "' is not one or two bars long");
                }
            }
            foreach (char c in t.Form)
            {
                bool found = false;
                foreach (SectionDef s in t.Sections) found |= s.Name == char.ToUpperInvariant(c);
                if (!found) throw new InvalidOperationException(t.Id + ": form uses unknown section " + c);
            }
        }

        // ------------------------------------------------------------------ front end

        private static TrackDef Menu() => new TrackDef
        {
            // Warm and unhurried: the capybaras at home. F major with a gentle lilt.
            Id = "menu", Bpm = 96f, Key = 5, Scale = ScaleKind.Major, Swing = 0.08f, Form = "ABAC",
            Sections = new[]
            {
                Sec('A', "1 6 4 5 1 6 2 5", "x.....x.x.......", "....x.......x...", "x.x.x.x.x.x.x.x.", "..a...a...a...a.", "r..r....f..r....", "0.2.1.2.3.2.1.2."),
                Sec('B', "4 5 3 6 4 5 1 1", "x.......x.x.....", "....x.......x...", "x.x.x.x.x.x.x.x.", "..a...a...a...a.", "r.....r.f.....a.", "0.1.2.1.3.1.2.1."),
                Sec('C', "6 4 1 5 2 5 1 1", "x.....x.x.......", "....x.......x...", "x.x.x.x.x.x.x.x.", "..a...a...a...a.", "r..r....f..r....", "0.2.3.2.4.2.3.2.")
            },
            Lead = Patches.Flute(), Counter = Patches.Soft(Patches.EPiano()), Arp = Patches.Soft(Patches.Harp(), 0.7f),
            Pad = Patches.WarmPad(), Bass = Patches.PluckBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Soft(), Density = 0.42f, Syncopation = 0.2f, Leap = 0.35f, DelaySteps = 3f, DrumLevel = 0.8f
        };

        private static TrackDef Hangar() => new TrackDef
        {
            // Tinkering in the workshop: a laid-back D Mixolydian shuffle on electric piano.
            Id = "hangar", Bpm = 88f, Key = 2, Scale = ScaleKind.Mixolydian, Swing = 0.16f, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 7 4 1 1 7 4 4", "x..x......x.....", "....x.......x...", "x.x.x.xxx.x.x.xx", "......a.......a.", "r..r..r...r.R...", "..1.2...1.3.2..."),
                Sec('B', "4 4 1 1 2 4 5 5", "x.....x...x.....", "....x.......x..g", "x.x.x.xxx.x.x.xx", "......a.......a.", "r.....r.f...r.a.", "0...2.1...3.2...")
            },
            Lead = Patches.EPiano(), Counter = Patches.Soft(Patches.Flute(), 0.5f), Arp = Patches.Soft(Patches.EPiano(), 0.6f),
            Pad = Patches.SoftPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Electro(), Density = 0.5f, Syncopation = 0.45f, Leap = 0.3f, DelaySteps = 3f, DrumLevel = 0.75f
        };

        // ------------------------------------------------------------------ the twelve worlds

        private static TrackDef OrangeIsland() => new TrackDef
        {
            // Sunny C major with a 3-3-2 pulse: marimba plucks, a pan-like lead and hand drums.
            Id = "orange_island", Bpm = 112f, Key = 0, Scale = ScaleKind.Major, Swing = 0.1f, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 4 5 1 6 4 5 5", "x..x..x.x..x..x.", "....x.......x...", "x.xxx.xxx.xxx.xx", "..a..a....b..a..", "r..r..f.r..r..f.", "0.2.1.2.3.2.1.2."),
                Sec('B', "4 5 3 6 2 5 1 1", "x..x..x.x..x..x.", "....x.......x...", "x.xxx.xxx.xxx.xx", "a..a..b.a..ab.b.", "r..r..R.r..r..a.", "0.1.2.3.2.1.2.3.")
            },
            Lead = Patches.SteelPan(), Counter = Patches.Soft(Patches.Flute(), 0.5f), Arp = Patches.Soft(Patches.Marimba(), 0.75f),
            Pad = Patches.WarmPad(), Bass = Patches.PluckBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Tropical(), Density = 0.62f, Syncopation = 0.5f, Leap = 0.35f, DelaySteps = 3f, PadLevel = 0.8f
        };

        private static TrackDef EmeraldAmazon() => new TrackDef
        {
            // Jungle canopy: A Dorian pentatonic flute over kalimba and congas.
            Id = "emerald_amazon", Bpm = 104f, Key = 9, Scale = ScaleKind.Dorian, Pentatonic = true, Swing = 0.06f, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 4 1 4 1 7 3 4", "x.....x...x.....", "....x.......x...", "x.xxx.xxx.xxx.xx", "a..a..b.a..ab.b.", "r.....r.f..r....", "0.1.2.3.2.1.2.1."),
                Sec('B', "3 7 4 1 3 7 5 5", "x..x....x.x.....", "....x.......x...", "x.xxx.xxx.xxx.xx", "a.ba..b.a.ba.bb.", "r..r....f..r..a.", "0.2.3.2.4.2.3.2.")
            },
            Lead = Patches.Flute(), Counter = Patches.Soft(Patches.Whistle(), 0.45f), Arp = Patches.Soft(Patches.Kalimba(), 0.8f),
            Pad = Patches.SoftPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Tropical(), Density = 0.5f, Syncopation = 0.35f, Leap = 0.4f, DelaySteps = 3f, LeadCentre = 4
        };

        private static TrackDef CandyCosmos() => new TrackDef
        {
            // Bubble-gum bounce in G major: pulse lead, glockenspiel arpeggios, octave-hopping bass.
            Id = "candy_cosmos", Bpm = 132f, Key = 7, Scale = ScaleKind.Major, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 5 6 4 1 5 4 5", "x...x...x...x...", "....x.......x...", "x.X.x.X.x.X.x.X.", "..........a.a...", "r.R.r.R.r.R.r.R.", "0.1.2.3.4.3.2.1."),
                Sec('B', "6 4 1 5 6 4 5 5", "x...x...x..xx...", "....x.......x...", "x.X.x.X.x.X.x.X.", "......a.......a.", "r.R.r.R.r.R.r.a.", "0.2.3.2.4.2.3.2.")
            },
            Lead = Patches.PulseLead(), Counter = Patches.Soft(Patches.SoftSquare(), 0.55f), Arp = Patches.Soft(Patches.Glock(), 0.7f),
            Pad = Patches.SoftPad(), Bass = Patches.SquareBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Electro(), Density = 0.68f, Syncopation = 0.4f, Leap = 0.45f, DelaySteps = 3f, LeadCentre = 5
        };

        private static TrackDef OceanOfDreams() => new TrackDef
        {
            // A rocking 6/8 barcarolle in E-flat Lydian: whistle melody over harp ripples.
            Id = "ocean_of_dreams", Bpm = 100f, StepsPerBar = 12, BeatSteps = 6, Key = 3, Scale = ScaleKind.Lydian, Form = "AABA",
            Fill = "..x.xx",
            Sections = new[]
            {
                Sec('A', "1 2 1 6 1 2 5 1", "x.........x.", "......x.....", "x.x.x.x.x.x.", "..........a.", "r.....r..f..", "0.1.2.3.2.1."),
                Sec('B', "6 2 1 5 6 2 5 5", "x.....x.....", "......x.....", "x.x.x.x.x.x.", "....a.....a.", "r.....f..r..", "0.2.3.4.3.2.")
            },
            Lead = Patches.Whistle(), Counter = Patches.Soft(Patches.EPiano(), 0.55f), Arp = Patches.Soft(Patches.Harp(), 0.8f),
            Pad = Patches.GlassPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Sparkle(), Density = 0.5f, Syncopation = 0.15f, Leap = 0.4f, DelaySteps = 4f, DrumLevel = 0.85f, ReverbLevel = 1.2f
        };

        private static TrackDef FrostKingdom() => new TrackDef
        {
            // Still, glittering B minor: bell melody an octave up, glassy pad, sparse drums.
            Id = "frost_kingdom", Bpm = 100f, Key = 11, Scale = ScaleKind.Minor, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 6 3 7 1 6 7 1", "x.........x.....", "....x.......x...", "x...x...x...x.x.", "..........a.....", "r-------r---f---", "0.2.3.2.4.2.3.2."),
                Sec('B', "6 7 1 1 4 6 5M 5M", "x.....x...x.....", "....x.......x...", "x...x...x...x.x.", "......b.......a.", "r-----r-f---r-a.", "0.1.2.3.4.3.2.1.")
            },
            Lead = Patches.Glock(), LeadShift = 12, LeadLow = 71, LeadHigh = 93, LeadCentre = 2, Counter = Patches.Soft(Patches.Flute(), 0.5f), Arp = Patches.Soft(Patches.MusicBox(), 0.7f),
            Pad = Patches.GlassPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Sparkle(), Density = 0.45f, Syncopation = 0.2f, Leap = 0.35f, DelaySteps = 3f, DrumLevel = 0.75f, ReverbLevel = 1.25f
        };

        private static TrackDef VolcanoRealm() => new TrackDef
        {
            // Hot and driving: E Phrygian, galloping saw bass, brassy lead, tom accents.
            Id = "volcano_realm", Bpm = 140f, Key = 4, Scale = ScaleKind.Phrygian, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 2 1 2 1 2 3 2", "x..x..x.x..x..x.", "....x.......x...", "x.x.x.x.x.x.x.x.", "......b.......bb", "r.rrr.rrr.rrr.rr", "0.0.2.0.3.0.2.0."),
                Sec('B', "4 3 2 1 4 3 2 2", "x..x..x.x.x...x.", "....x.......x..x", "x.x.x.x.x.x.x.x.", "..a...b...a..bb.", "r.rrr.rrR.rrr.ra", "0.2.3.2.0.2.3.2.")
            },
            Lead = Patches.Brass(), Counter = Patches.Soft(Patches.SawLead(), 0.5f), Arp = Patches.PluckArp(),
            Pad = Patches.StringPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.6f, Syncopation = 0.4f, Leap = 0.3f, DelaySteps = 3f, LeadCentre = 4
        };

        private static TrackDef SkyTemple() => new TrackDef
        {
            // Lofty and ceremonial: D major pentatonic flute, harp arpeggios, half-time drums.
            Id = "sky_temple", Bpm = 92f, Key = 2, Scale = ScaleKind.Major, Pentatonic = true, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 3 4 1 6 4 5s 5", "x.....x.........", "........x.......", "x...x...x...x...", "....a.......a...", "r-------f---r---", "0.2.4.2.3.2.4.2."),
                Sec('B', "4 5 6 6 4 5 1 1", "x.....x...x.....", "........x.......", "x...x...x...x.x.", "....a.......a.b.", "r-----r-f---r-a.", "0.1.3.1.4.1.3.1.")
            },
            Lead = Patches.Flute(), Counter = Patches.Soft(Patches.Glock(), 0.5f), Arp = Patches.Soft(Patches.Harp(), 0.85f),
            Pad = Patches.StringPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Sparkle(), Density = 0.45f, Syncopation = 0.15f, Leap = 0.5f, DelaySteps = 3f, ReverbLevel = 1.3f, LeadCentre = 5
        };

        private static TrackDef CyberCity() => new TrackDef
        {
            // Neon F-sharp minor: square-wave arpeggios, four-on-the-floor kick, off-beat open hats.
            Id = "cyber_city", Bpm = 128f, Key = 6, Scale = ScaleKind.Minor, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 1 6 7 1 1 6 5M", "x...x...x...x...", "....x.......x...", "x.o.x.o.x.o.x.o.", "...a..a....a..a.", "r.r.R.r.r.r.R.r.", "0231023102310231"),
                Sec('B', "6 7 1 3 6 7 5M 5M", "x...x...x...x.x.", "....x.......x...", "x.o.x.o.x.o.x.o.", "...a..a....a..a.", "r.r.R.r.r.R.r.a.", "0234023402340234")
            },
            Lead = Patches.SawLead(), Counter = Patches.Soft(Patches.PulseLead(), 0.55f), Arp = Patches.SquareArp(),
            Pad = Patches.StringPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Electro(), Density = 0.55f, Syncopation = 0.5f, Leap = 0.35f, DelaySteps = 3f
        };

        private static TrackDef AsteroidFrontier() => new TrackDef
        {
            // Open-range adventure in E Dorian: a galloping bass under a broad saw melody.
            Id = "asteroid_frontier", Bpm = 124f, Key = 4, Scale = ScaleKind.Dorian, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 4 1 7 1 4 3 7", "x.....x.x.x.....", "....x.......x...", "x.x.x.x.x.x.x.x.", "..............b.", "r..rr.r.r..rr.f.", "0.2.3.2.0.2.3.2."),
                Sec('B', "3 7 4 1 3 7 5 5", "x..x..x.x.x.....", "....x.......x.x.", "x.x.x.x.x.x.x.x.", "......a.......b.", "r..rr.R.r..rr.a.", "0.1.2.3.2.1.2.3.")
            },
            Lead = Patches.SawLead(), Counter = Patches.Soft(Patches.Brass(), 0.5f), Arp = Patches.PluckArp(),
            Pad = Patches.WarmPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.55f, Syncopation = 0.3f, Leap = 0.5f, DelaySteps = 3f, LeadCentre = 4
        };

        private static TrackDef GravityGalaxy() => new TrackDef
        {
            // Weightless A-flat Lydian: long pads, a dotted arpeggio that drifts against the beat.
            Id = "gravity_galaxy", Bpm = 108f, Key = 8, Scale = ScaleKind.Lydian, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 2 1 2 6 2 5 1", "x.....x...x.....", "....x.......x...", "..x...x...x..x..", "................", "r..r....r..r..f.", "0..2..3..2..4.2."),
                Sec('B', "6 5 2 1 6 5 2 2", "x.....x.....x...", "....x.......x...", "..x...x...x..x..", "..........a.....", "r..r..f.r..r..a.", "0..1..3..1..4.1.")
            },
            Lead = Patches.SoftSquare(), Counter = Patches.Soft(Patches.Whistle(), 0.5f), Arp = Patches.Soft(Patches.Kalimba(), 0.75f),
            Pad = Patches.StringPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Electro(), Density = 0.45f, Syncopation = 0.5f, Leap = 0.55f, DelaySteps = 3f, ReverbLevel = 1.3f, DrumLevel = 0.8f
        };

        private static TrackDef DreamWonderland() => new TrackDef
        {
            // A music-box waltz in C major.
            Id = "dream_wonderland", Bpm = 120f, StepsPerBar = 12, BeatSteps = 4, Key = 0, Scale = ScaleKind.Major, Form = "AABAB",
            Fill = "....g.",
            Sections = new[]
            {
                Sec('A', "1 6 4 5 1 3 4 5", "x...........", "....g...g...", "x...x...x...", "............", "r-------....", "0.2.4.2.3.2."),
                Sec('B', "4 5 1 6 2 5 1 1", "x...........", "....g...g...", "x...x...x...", "........a...", "r-------f...", "0.1.3.1.4.1.")
            },
            Lead = Patches.MusicBox(), LeadShift = 12, LeadLow = 72, LeadHigh = 93, LeadCentre = 2, Counter = Patches.Soft(Patches.Flute(), 0.45f), Arp = Patches.Soft(Patches.Harp(), 0.75f),
            Pad = Patches.SoftPad(), Bass = Patches.SubBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Sparkle(), Density = 0.55f, Syncopation = 0.1f, Leap = 0.45f, DelaySteps = 4f, DrumLevel = 0.6f, ReverbLevel = 1.25f
        };

        private static TrackDef NightmareCitadel() => new TrackDef
        {
            // Spooky rather than scary: C harmonic minor with a haunted-fairground organ.
            Id = "nightmare_citadel", Bpm = 138f, Key = 0, Scale = ScaleKind.HarmonicMinor, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 4 5 1 1 6 5 5", "x..x..x...x.x...", "....x.......x...", "x.x.x.x.x.x.x.x.", "..............b.", "r.r.R.r.r.r.f.r.", "0.2.1.2.0.2.1.2."),
                Sec('B', "6 4 1 5 6 4 5 5", "x..x..x.x..x..x.", "....x.......x..g", "x.x.x.x.x.x.x.x.", "......a.......b.", "r.r.R.r.r.R.r.a.", "0.1.2.3.2.1.2.3.")
            },
            Lead = Patches.SoftSquare(), Counter = Patches.Soft(Patches.Brass(), 0.5f), Arp = Patches.Organ(),
            Pad = Patches.StringPad(), Bass = Patches.SquareBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.58f, Syncopation = 0.35f, Leap = 0.4f, DelaySteps = 3f
        };

        // ------------------------------------------------------------------ bosses and modes

        private static TrackDef Boss() => new TrackDef
        {
            // Mid-boss: urgent D minor, brass over a galloping bass.
            Id = "boss", Bpm = 150f, Key = 2, Scale = ScaleKind.Minor, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 1 6 7 1 1 4 5M", "x..x..x.x..x..x.", "....x.......x...", "x.x.x.x.x.x.x.x.", "..............bb", "r.rrr.rrr.rrr.rr", "0.3.2.0.3.2.0.3."),
                Sec('B', "6 6 7 7 4 4 5M 5M", "x.x...x.x.x...x.", "....x.......x..x", "x.x.x.x.x.x.x.x.", "......a.......b.", "r.rrR.rrr.rrR.ra", "0.2.3.2.4.2.3.2.")
            },
            Lead = Patches.Brass(), Counter = Patches.Soft(Patches.SawLead(), 0.55f), Arp = Patches.PluckArp(),
            Pad = Patches.StringPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.6f, Syncopation = 0.4f, Leap = 0.4f, DelaySteps = 3f, Fill = "x.x.xxxx"
        };

        private static TrackDef BossFinal() => new TrackDef
        {
            // World-ending stakes, capybara style: E minor (major dominants) at full gallop with a third section.
            Id = "boss_final", Bpm = 164f, Key = 4, Scale = ScaleKind.Minor, Form = "AABAC",
            Sections = new[]
            {
                Sec('A', "1 6 7 5M 1 6 4 5M", "x.x...x.x.x...x.", "....x.......x...", "x.x.x.x.x.x.x.x.", "..............bb", "rrr.rrr.rrr.rrf.", "0231023102310231"),
                Sec('B', "4 7 3 6 4 5M 1 1", "x..x..x.x..x..x.", "....x.......x..x", "x.x.x.x.x.x.x.x.", "......a...a...b.", "r.rrr.rrR.rrr.ra", "0234023402340234"),
                Sec('C', "6 7 1 1 6 7 5M 5M", "x...x...x...x...", "....x.......x.xx", "x.o.x.o.x.o.x.o.", "..a...b...a...b.", "r.r.R.r.r.r.R.ra", "0.2.3.2.4.2.3.2.")
            },
            Lead = Patches.SawLead(), Counter = Patches.Soft(Patches.Brass(), 0.6f), Arp = Patches.SquareArp(),
            Pad = Patches.StringPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.62f, Syncopation = 0.4f, Leap = 0.45f, DelaySteps = 3f, Fill = "x.xxxxxx", LeadCentre = 5
        };

        private static TrackDef Survival() => new TrackDef
        {
            // Endless mode: a hypnotic A Dorian engine of running arpeggios.
            Id = "survival", Bpm = 136f, Key = 9, Scale = ScaleKind.Dorian, Form = "AABA",
            Sections = new[]
            {
                Sec('A', "1 1 4 4 1 1 7 7", "x...x...x...x...", "....x.......x...", "x.o.x.o.x.o.x.o.", "................", "r.r.r.r.r.r.r.r.", "0123432101234321"),
                Sec('B', "3 3 4 4 3 3 5 5", "x...x...x...x.x.", "....x.......x...", "x.o.x.o.x.o.x.o.", "......a.......a.", "r.r.R.r.r.r.R.a.", "0124210201242102")
            },
            Lead = Patches.PulseLead(), Counter = Patches.Soft(Patches.SawLead(), 0.5f), Arp = Patches.PluckArp(),
            Pad = Patches.WarmPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Electro(), Density = 0.5f, Syncopation = 0.45f, Leap = 0.4f, DelaySteps = 3f, ArpLevel = 0.85f
        };

        private static TrackDef BossRush() => new TrackDef
        {
            // The fastest track: G minor with a broken-beat kick and ghosted snares.
            Id = "boss_rush", Bpm = 172f, Key = 7, Scale = ScaleKind.Minor, Form = "AABAB",
            Sections = new[]
            {
                Sec('A', "1 7 6 7 1 7 6 5M", "x.........x.....", "....x..g.g..x...", "x.x.x.x.x.x.x.x.", "..............b.", "r..r..r.r..r.R..", "0.2.3.2.0.2.3.2."),
                Sec('B', "6 7 1 1 4 6 5M 5M", "x.....x...x..x..", "....x..g.g..x..g", "x.x.x.x.x.x.x.x.", "......a.......b.", "r..r..R.r..r..a.", "0.1.2.3.4.3.2.1.")
            },
            Lead = Patches.SawLead(), Counter = Patches.Soft(Patches.PulseLead(), 0.55f), Arp = Patches.SquareArp(),
            Pad = Patches.StringPad(), Bass = Patches.SawBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Power(), Density = 0.55f, Syncopation = 0.45f, Leap = 0.4f, DelaySteps = 3f, Fill = "x.x.xxxx"
        };

        private static TrackDef Results() => new TrackDef
        {
            // Job done: an easy B-flat major stroll with glockenspiel sparkle.
            Id = "results", Bpm = 92f, Key = 10, Scale = ScaleKind.Major, Swing = 0.1f, Form = "ABA",
            Sections = new[]
            {
                Sec('A', "1 4 1 5 6 4 5 1", "x.....x.x.......", "....x.......x...", "x.x.x.x.x.x.x.x.", "....a.......a...", "r..r....f..r....", "0.2.3.2.4.2.3.2."),
                Sec('B', "4 5 6 6 2 5 1 1", "x.......x.x.....", "....x.......x...", "x.x.x.x.x.x.x.x.", "....a.......a...", "r.....r.f.....a.", "0.1.2.1.3.1.2.1.")
            },
            Lead = Patches.Whistle(), Counter = Patches.Soft(Patches.EPiano(), 0.6f), Arp = Patches.Soft(Patches.Glock(), 0.6f),
            Pad = Patches.WarmPad(), Bass = Patches.PluckBass(), ZenBell = Patches.ZenBell(), ZenPad = Patches.ZenPad(),
            Kit = Kits.Sparkle(), Density = 0.48f, Syncopation = 0.25f, Leap = 0.4f, DelaySteps = 3f, DrumLevel = 0.8f
        };
    }
}
