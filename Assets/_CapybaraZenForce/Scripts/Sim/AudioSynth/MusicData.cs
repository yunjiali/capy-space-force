using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    internal enum ScaleKind { Major, Dorian, Phrygian, Lydian, Mixolydian, Minor, HarmonicMinor }

    /// <summary>Arrangement layers. <see cref="MusicEngine.Intensity"/> and <see cref="MusicEngine.ZenBlend"/> fade these in and out.</summary>
    internal static class MusicLayer
    {
        public const int Pad = 0;
        public const int Bass = 1;
        public const int Lead = 2;
        public const int LeadOctave = 3;   // the melody doubled an octave up at high intensity
        public const int Arp = 4;
        public const int Counter = 5;      // counter-melody
        public const int DrumsLight = 6;   // kick and closed hat
        public const int DrumsFull = 7;    // snare, open hat, percussion
        public const int ZenPad = 8;
        public const int ZenBell = 9;
        public const int Count = 10;
    }

    /// <summary>A soft-synth instrument: one or two band-limited oscillators (or a two-operator FM pair), filter and envelopes.</summary>
    internal sealed class MusicPatch
    {
        public Wave Wave = Wave.Saw;
        public float PulseWidth = 0.5f;
        public float Detune;                // cents; non-zero adds a second, detuned oscillator
        public float Osc2Mix = 0.5f;
        public float SubMix;                // sine one octave down

        public bool Fm;                     // two-operator phase modulation instead of the oscillators above
        public float FmRatio = 2f;
        public float FmIndex = 1f;          // peak modulation index (radians)
        public float FmIndexDecay = 0.2f;   // seconds for the index to fall towards its floor
        public float FmIndexFloor = 0.1f;   // fraction of the peak index that remains

        public float Attack = 0.005f, Decay = 0.2f, Sustain = 0.6f, Release = 0.15f;

        public bool Filter;
        public float Cutoff = 4000f;        // Hz at middle C
        public float CutoffEnv;             // octaves added at the start of the note
        public float CutoffDecay = 0.2f;    // seconds
        public float KeyTrack = 0.5f;       // 0 = fixed cut-off, 1 = follows pitch
        public float Q = 0.75f;

        public float VibRate = 5.3f, VibDepth, VibDelay = 0.18f; // depth in semitones

        public float Gain = 0.2f;
        public float VelSense = 0.5f;
        public float Gate = 0.9f;           // fraction of the written length that is held
        public float Reverb = 0.25f;        // send levels
        public float Delay;
    }

    /// <summary>A synthesised drum: a pitch-swept sine "body" plus a filtered noise burst.</summary>
    internal sealed class DrumPatch
    {
        public float ToneStart, ToneEnd, PitchTau = 0.03f, ToneTau = 0.1f, ToneLevel;
        public float NoiseLevel, NoiseTau = 0.05f, NoiseHz = 4000f, NoiseQ = 0.8f;
        public FilterMode NoiseMode = FilterMode.BandPass;
        public float Attack = 0.001f;
        public float Gain = 0.3f;
        public float Pan;
        public float Reverb = 0.08f;
    }

    internal static class Drum
    {
        public const int Kick = 0, Snare = 1, Hat = 2, OpenHat = 3, PercA = 4, PercB = 5, Count = 6;
    }

    /// <summary>One eight-bar section of a track.</summary>
    internal sealed class SectionDef
    {
        public char Name;
        /// <summary>Eight bars of chords as scale degrees, e.g. "1 5 6 4 1 5 4 5". "4,5" puts two chords in a bar;
        /// suffix 7 adds the seventh, M/m force a major/minor third, s is sus4, a leading b flattens the root.</summary>
        public string Chords;
        // Patterns are one or two bars of step characters and repeat across the section.
        public string Kick, Snare, Hat, Perc;
        public string Bass;   // r root, R root an octave up, f fifth, t third, a approach note, - hold, . rest
        public string Arp;    // 0..5 chord tone index (3..5 are an octave up), - hold, . rest
    }

    /// <summary>Everything that defines a music track. Tracks are data; the engine and composer are shared.</summary>
    internal sealed class TrackDef
    {
        public string Id;
        public float Bpm = 120f;            // crotchets per minute; one step is a semiquaver
        public int StepsPerBar = 16;        // 16 = 4/4, 12 = 3/4 or 6/8
        public int BeatSteps = 4;           // steps per felt beat (6 for 6/8)
        public float Swing;                 // 0..0.3: delays every second semiquaver
        public int Key;                     // pitch class of the tonic, 0 = C
        public ScaleKind Scale;
        public bool Pentatonic;             // melody avoids the two tension degrees of the scale on weak beats
        public string Form;                 // one letter per eight bars; lower case = lighter "breakdown" arrangement
        public SectionDef[] Sections;
        public string Fill = "..x.x.xx";    // snare fill for the second half of each section's last bar (half a bar of steps)

        public MusicPatch Lead, Counter, Arp, Pad, Bass, ZenBell, ZenPad;
        public DrumPatch[] Kit;

        public int LeadShift;               // semitones added to the melody register (12 for music boxes and bells)
        public int LeadCentre = 4;          // scale degrees above the tonic around which the melody sits
        public int LeadLow = 60, LeadHigh = 86; // MIDI limits of the melody after LeadShift (C4 .. D6)
        public int ArpBase = 64;            // lowest arpeggio note (MIDI)
        public int PadCentre = 60;
        public int BassLow = 31;            // bass roots are folded into [BassLow, BassLow + 11]
        public float Density = 0.5f;        // melody: how busy
        public float Syncopation = 0.3f;    // melody: how often off the beat
        public float Leap = 0.3f;           // melody: appetite for intervals wider than a step

        public float DelaySteps = 3f;       // echo time in steps (3 = dotted quaver)
        public float DelayFeedback = 0.32f;
        public float ReverbLevel = 1f;
        public float Level = 1f;            // overall trim
        public float DrumLevel = 1f, BassLevel = 1f, PadLevel = 1f, ArpLevel = 1f, LeadLevel = 1f;

        public SectionDef Section(char name)
        {
            char upper = char.ToUpperInvariant(name);
            for (int i = 0; i < Sections.Length; i++)
                if (Sections[i].Name == upper) return Sections[i];
            return Sections[0];
        }
    }

    internal struct NoteEvent
    {
        public byte Layer;
        public byte Note;       // MIDI note, or drum index when IsDrum
        public byte Velocity;   // 1..127
        public bool IsDrum;
        public short Length;    // steps
        public sbyte Pan;       // −100..100
    }

    /// <summary>A track flattened into per-step event lists, ready for the real-time sequencer.</summary>
    internal sealed class CompiledTrack
    {
        public TrackDef Def;
        public int Steps;
        public float StepSeconds;
        public int[] StepStart;     // Steps + 1 offsets into Events
        public NoteEvent[] Events;

        public float LoopSeconds => Steps * StepSeconds;
    }

    internal static class MusicTheory
    {
        private static readonly int[][] Scales =
        {
            new[] { 0, 2, 4, 5, 7, 9, 11 }, // Major
            new[] { 0, 2, 3, 5, 7, 9, 10 }, // Dorian
            new[] { 0, 1, 3, 5, 7, 8, 10 }, // Phrygian
            new[] { 0, 2, 4, 6, 7, 9, 11 }, // Lydian
            new[] { 0, 2, 4, 5, 7, 9, 10 }, // Mixolydian
            new[] { 0, 2, 3, 5, 7, 8, 10 }, // Minor (Aeolian)
            new[] { 0, 2, 3, 5, 7, 8, 11 }  // Harmonic minor
        };

        public static int[] Scale(ScaleKind kind) => Scales[(int)kind];

        public static bool IsMinorish(ScaleKind kind)
            => kind == ScaleKind.Dorian || kind == ScaleKind.Phrygian || kind == ScaleKind.Minor || kind == ScaleKind.HarmonicMinor;

        public static int FloorDiv(int a, int b) { int q = a / b; if ((a % b != 0) && ((a < 0) != (b < 0))) q--; return q; }
        public static int Mod(int a, int b) { int m = a % b; return m < 0 ? m + b : m; }

        /// <summary>Semitones above the tonic of scale degree <paramref name="degree"/> (0 = tonic, 7 = the octave, negatives allowed).</summary>
        public static int DegreeToSemitone(ScaleKind kind, int degree)
        {
            int[] s = Scales[(int)kind];
            return 12 * FloorDiv(degree, 7) + s[Mod(degree, 7)];
        }
    }

    /// <summary>A chord of the progression, in semitones relative to the tonic.</summary>
    internal struct Chord
    {
        public int RootDegree;  // 0..6
        public int Root;        // semitones above the tonic, 0..11
        public int Third, Fifth, Seventh; // semitones above the root; Seventh is 0 when absent
        public int Delta0, Delta1, Delta2; // how far root / third / fifth sit from the plain scale (borrowed chords)

        public int Tone(int index)
        {
            switch (index)
            {
                case 0: return Root;
                case 1: return Root + Third;
                case 2: return Root + Fifth;
                default: return Seventh > 0 ? Root + Seventh : Root + 12;
            }
        }

        public static Chord Parse(string token, ScaleKind scale)
        {
            int[] s = MusicTheory.Scale(scale);
            int i = 0;
            bool flat = false;
            if (token[i] == 'b') { flat = true; i++; }
            int degree = token[i] - '1';
            if (degree < 0 || degree > 6) throw new ArgumentException("Bad chord token: " + token);
            i++;
            Chord c = new Chord { RootDegree = degree };
            c.Root = MusicTheory.Mod(s[degree] - (flat ? 1 : 0), 12);
            c.Third = MusicTheory.Mod(s[(degree + 2) % 7] - s[degree], 12);
            c.Fifth = MusicTheory.Mod(s[(degree + 4) % 7] - s[degree], 12);
            int seventh = MusicTheory.Mod(s[(degree + 6) % 7] - s[degree], 12);
            if (flat) { c.Third = 4; c.Fifth = 7; seventh = 10; }
            for (; i < token.Length; i++)
            {
                switch (token[i])
                {
                    case 'M': c.Third = 4; if (c.Fifth == 6) c.Fifth = 7; break;
                    case 'm': c.Third = 3; break;
                    case 's': c.Third = 5; break;
                    case '7': c.Seventh = seventh; break;
                    default: throw new ArgumentException("Bad chord token: " + token);
                }
            }
            c.Delta0 = Signed(c.Root - s[degree]);
            c.Delta1 = Signed(c.Root + c.Third - s[(degree + 2) % 7]);
            c.Delta2 = Signed(c.Root + c.Fifth - s[(degree + 4) % 7]);
            return c;
        }

        private static int Signed(int semitones)
        {
            int m = MusicTheory.Mod(semitones, 12);
            return m > 6 ? m - 12 : m;
        }

        /// <summary>Alteration (in semitones) that a melody note on scale degree <paramref name="degree"/> needs to agree with this chord.</summary>
        public int Alteration(int degree)
        {
            int rel = MusicTheory.Mod(degree - RootDegree, 7);
            if (rel == 0) return Delta0;
            if (rel == 2) return Delta1;
            if (rel == 4) return Delta2;
            return 0;
        }

        public bool SameAs(Chord o)
        {
            return Root == o.Root && Third == o.Third && Fifth == o.Fifth && Seventh == o.Seventh;
        }
    }
}
