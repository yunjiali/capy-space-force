using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>Playback hints for one sound effect. The Unity layer owns pooling and mixing; this is advice.</summary>
    public sealed class SfxInfo
    {
        public string Id;
        public float Volume = 1f;        // suggested mix level 0..1
        public float PitchJitter;        // ± fraction the player may randomise pitch by (0 = none)
        public int MaxVoices = 4;        // simultaneous instances allowed
        public float MinInterval;        // seconds between retriggers (rate limit for rapid-fire sounds)
        public int Priority = 128;       // 0 = most important (Unity convention)
        public bool Loop;                // sustained beam / engine loops: the rendered buffer loops seamlessly
        public string Bus = "sfx";       // "sfx", "ui", "voice" (capybara chirps), "ambience"
    }

    /// <summary>
    /// Every sound effect in the game, synthesised from first principles. Each identifier maps to a
    /// small recipe that paints layers on a <see cref="Canvas"/>; the result is mastered (roll-off,
    /// DC removal, de-click fades, peak normalisation to 0.9) and returned as mono float samples.
    /// Rendering is a pure function of (id, sample rate).
    /// </summary>
    public static partial class SfxLibrary
    {
        private sealed class Entry
        {
            public SfxInfo Info;
            public float Seconds;
            public float RollOffHz;
            public Action<Canvas> Build;
        }

        /// <summary>Peak level every rendered sound is normalised to.</summary>
        public const float TargetPeak = 0.9f;

        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();
        private static readonly List<string> IdList = new List<string>();

        static SfxLibrary()
        {
            RegisterWeapons();
            RegisterBeams();
            RegisterSecondaries();
            RegisterCombat();
            RegisterPlayer();
            RegisterSpecials();
            RegisterZen();
            RegisterPickups();
            RegisterProgression();
            RegisterBosses();
            RegisterVoices();
            RegisterUi();
            RegisterStingers();
        }

        /// <summary>All sound identifiers, in registration order.</summary>
        public static IReadOnlyList<string> Ids => IdList;

        /// <summary>Playback hints for <paramref name="id"/>, or null when the id is unknown. Treat the result as read-only.</summary>
        public static SfxInfo Info(string id)
        {
            if (id == null) return null;
            return Entries.TryGetValue(id, out Entry e) ? e.Info : null;
        }

        /// <summary>Nominal design length in seconds (the rendered buffer may be slightly shorter once its silent tail is trimmed); 0 for unknown ids.</summary>
        public static float NominalSeconds(string id)
        {
            if (id == null) return 0f;
            return Entries.TryGetValue(id, out Entry e) ? e.Seconds : 0f;
        }

        /// <summary>
        /// Renders a sound as mono samples in [−1, 1]. Deterministic. An unknown id yields a short,
        /// soft click so that a typo is audible in development but never harmful.
        /// </summary>
        public static float[] Render(string id, int sampleRate)
        {
            if (sampleRate < 8000) sampleRate = 8000;
            if (sampleRate > 192000) sampleRate = 192000;
            if (id == null || !Entries.TryGetValue(id, out Entry e)) return FallbackClick(sampleRate);

            Canvas canvas = new Canvas(sampleRate, e.Seconds, Rng.Hash(id), e.Info.Loop);
            e.Build(canvas);
            return canvas.Finish(e.RollOffHz, TargetPeak);
        }

        private static float[] FallbackClick(int sampleRate)
        {
            Canvas c = new Canvas(sampleRate, 0.03f, 1UL);
            c.Tone(Wave.Sine, 0f, 0.03f, Curve.Exp(900f, 600f), Env.Hann, 1f);
            return c.Finish(6000f, 0.25f);
        }

        private static void Add(string id, float seconds, Action<Canvas> build, float volume, string bus = "sfx", int priority = 128,
            int maxVoices = 4, float minInterval = 0f, float jitter = 0f, bool loop = false, float rollOff = 11000f)
        {
            Entry e = new Entry
            {
                Info = new SfxInfo
                {
                    Id = id, Volume = volume, PitchJitter = jitter, MaxVoices = maxVoices, MinInterval = minInterval,
                    Priority = priority, Loop = loop, Bus = bus
                },
                Seconds = seconds, RollOffHz = rollOff, Build = build
            };
            Entries.Add(id, e);
            IdList.Add(id);
        }

        // ------------------------------------------------------------------ shared instrument helpers

        private static readonly float[] GlockRatios = { 1f, 2.76f, 5.4f };
        private static readonly float[] BowlRatios = { 1f, 2.71f, 5.15f, 8.1f };
        private static readonly float[] BowlGains = { 1f, 0.5f, 0.22f, 0.08f };
        private static readonly float[] MalletRatios = { 1f, 3.93f, 9.5f };
        private static readonly float[] MalletGains = { 1f, 0.28f, 0.07f };
        private static readonly float[] GlassRatios = { 1f, 2.32f, 4.25f, 6.63f };
        private static readonly float[] GlassGains = { 1f, 0.55f, 0.3f, 0.15f };
        private static readonly float[] MetalRatios = { 1f, 1.58f, 2.24f, 2.92f, 3.76f };
        private static readonly float[] MetalGains = { 1f, 0.7f, 0.5f, 0.35f, 0.25f };
        private static readonly float[] WoodRatios = { 1f, 2.57f, 4.9f };
        private static readonly float[] WoodGains = { 1f, 0.4f, 0.15f };

        /// <summary>Equal-tempered note frequency (MIDI 60 = middle C).</summary>
        private static float N(float midi) => Dsp.MidiToHz(midi);

        /// <summary>Glockenspiel-like bell with a clear pitch.</summary>
        private static void Bell(Canvas c, float at, float hz, float dur, float amp, float bright = 1f)
            => c.Modal(at, dur, hz, GlockRatios, new[] { 1f, 0.4f * bright, 0.14f * bright }, dur / 4.5f, 0.6f, amp);

        /// <summary>Glassy FM chime: sparkle that mellows as it rings.</summary>
        private static void Chime(Canvas c, float at, float hz, float dur, float amp, float index = 1.6f)
            => c.Fm(at, dur, hz, 3.5f, Curve.Exp(index, 0.05f), Env.Perc(0.002f, dur / 5f), amp);

        /// <summary>Marimba-like mallet note.</summary>
        private static void Mallet(Canvas c, float at, float hz, float dur, float amp)
            => c.Modal(at, dur, hz, MalletRatios, MalletGains, dur / 5f, 1.2f, amp);

        /// <summary>Singing bowl: slowly beating inharmonic partials with a long, even decay.</summary>
        private static void Bowl(Canvas c, float at, float hz, float dur, float amp, float beat = 1.3f)
            => c.Modal(at, dur, hz, BowlRatios, BowlGains, dur / 3.2f, 0.35f, amp, beat, 0.012f);

        /// <summary>Quick pitched blip with a percussive envelope.</summary>
        private static void Blip(Canvas c, float at, float dur, float f0, float f1, float amp, Wave wave = Wave.Sine)
            => c.Tone(wave, at, dur, Curve.Exp(f0, f1), Env.Perc(0.004f, dur / 4f), amp);

        /// <summary>Soft held note (sine with a little triangle an octave up) for chords and swells.</summary>
        private static void Pad(Canvas c, float at, float hz, float dur, float amp, float attack = 0.08f, float release = 0.2f)
        {
            c.Tone(Wave.Sine, at, dur, hz, Env.Trap(attack, release), amp, Lfo.Sine(4.6f, 0.08f));
            c.Tone(Wave.Triangle, at, dur, hz * 2.003f, Env.Trap(attack * 1.4f, release), amp * 0.18f);
        }

        /// <summary>Synth-brass note: 1:1 FM whose brightness blooms at the attack, doubled slightly sharp for width.</summary>
        private static void Brass(Canvas c, float at, float hz, float dur, float amp)
        {
            Env e = Env.Adsr(0.03f, 0.12f, 0.75f, MathF.Min(0.18f, dur * 0.4f));
            c.Fm(at, dur, hz, 1f, Curve.Pow(2.6f, 1.2f, 0.4f), e, amp * 0.6f, Lfo.Sine(5.2f, 0.1f));
            c.Fm(at, dur, hz * 1.004f, 1f, Curve.Pow(2.2f, 1f, 0.4f), e, amp * 0.4f);
        }

        /// <summary>Low thump with a puff of filtered noise: the body of every explosion.</summary>
        private static void Boom(Canvas c, float at, float dur, float f0, float f1, float amp, float noiseHz = 900f)
        {
            c.Tone(Wave.Sine, at, dur, Curve.Exp(f0, f1), Env.Perc(0.004f, dur / 4f), amp);
            c.Noise(NoiseColour.Pink, at, dur * 0.8f, FilterMode.LowPass, Curve.Exp(noiseHz * 2.5f, noiseHz * 0.4f), 0.7f,
                Env.Perc(0.002f, dur / 5f), amp * 0.7f);
        }

        /// <summary>Band-passed noise sweep that swells and fades (movement, air, magic).</summary>
        private static void Whoosh(Canvas c, float at, float dur, float f0, float f1, float amp, float q = 1.2f,
            NoiseColour colour = NoiseColour.Pink)
            => c.Noise(colour, at, dur, FilterMode.BandPass, Curve.Exp(f0, f1), q, Env.Hann, amp);

        /// <summary>A run of bell notes (MIDI numbers) spaced <paramref name="step"/> seconds apart.</summary>
        private static void Arpeggio(Canvas c, float at, float step, float noteDur, float amp, params float[] midi)
        {
            for (int i = 0; i < midi.Length; i++) Bell(c, at + i * step, N(midi[i]), noteDur, amp);
        }
    }
}
