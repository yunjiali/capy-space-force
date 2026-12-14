using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    // Primary shots, the eight premium beams (charge / loop / end) and secondary weapons.
    public static partial class SfxLibrary
    {
        private const NoiseColour White = NoiseColour.White;
        private const NoiseColour Pink = NoiseColour.Pink;

        // ------------------------------------------------------------------ primary shots
        // These repeat many times a second for the whole session, so they are short, quiet, mostly
        // sine/triangle based and rolled off well below the default.

        private static void RegisterWeapons()
        {
            Add("shot_orange_vulcan", 0.075f, c =>
            {
                c.Tone(Wave.Triangle, 0f, 0.07f, Curve.Exp(980f, 360f), Env.Perc(0.003f, 0.018f), 1f);
                c.Tone(Wave.Sine, 0f, 0.05f, Curve.Exp(1960f, 700f), Env.Perc(0.002f, 0.008f), 0.22f);
                c.Noise(White, 0f, 0.02f, FilterMode.BandPass, 2400f, 1.2f, Env.Perc(0.001f, 0.005f), 0.15f);
            }, volume: 0.26f, priority: 210, maxVoices: 3, minInterval: 0.045f, jitter: 0.05f, rollOff: 7000f);

            Add("shot_bamboo_burst", 0.07f, c =>
            {
                c.Modal(0f, 0.065f, 520f, WoodRatios, WoodGains, 0.012f, 0.8f, 1f, 0f, 0.0015f); // hollow wooden knock
                c.Tone(Wave.Sine, 0f, 0.05f, Curve.Exp(700f, 420f), Env.Perc(0.002f, 0.012f), 0.35f);
                c.Noise(White, 0f, 0.018f, FilterMode.BandPass, 1900f, 1.5f, Env.Perc(0.001f, 0.004f), 0.25f);
            }, volume: 0.46f, priority: 210, maxVoices: 3, minInterval: 0.045f, jitter: 0.06f, rollOff: 7000f);

            Add("shot_coconut_mortar", 0.17f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.16f, Curve.Exp(210f, 62f), Env.Perc(0.004f, 0.045f), 1f);
                c.Tone(Wave.Triangle, 0f, 0.11f, Curve.Exp(520f, 190f), Env.Perc(0.003f, 0.028f), 0.6f);
                c.Noise(Pink, 0f, 0.08f, FilterMode.LowPass, Curve.Exp(1800f, 400f), 0.7f, Env.Perc(0.002f, 0.02f), 0.55f);
            }, volume: 0.48f, priority: 200, maxVoices: 2, minInterval: 0.09f, jitter: 0.05f, rollOff: 5500f);

            Add("shot_bubble_blaster", 0.09f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.085f, Curve.Pow(340f, 920f, 0.6f), Env.Perc(0.005f, 0.022f), 1f);
                c.Tone(Wave.Sine, 0f, 0.06f, Curve.Pow(680f, 1840f, 0.6f), Env.Perc(0.005f, 0.012f), 0.16f);
            }, volume: 0.20f, priority: 210, maxVoices: 3, minInterval: 0.045f, jitter: 0.08f, rollOff: 7000f);

            Add("shot_star_seeker", 0.12f, c =>
            {
                c.Fm(0f, 0.11f, Curve.Exp(1180f, 1480f), 2f, Curve.Exp(1.1f, 0.1f), Env.Perc(0.003f, 0.028f), 1f);
                c.Tone(Wave.Sine, 0f, 0.08f, Curve.Exp(740f, 1480f), Env.Perc(0.004f, 0.02f), 0.4f);
            }, volume: 0.14f, priority: 210, maxVoices: 3, minInterval: 0.06f, jitter: 0.05f, rollOff: 7500f);
        }

        // ------------------------------------------------------------------ premium beams

        private sealed class Beam
        {
            public string Name;
            public int Kind;
            public float Hz;          // tonal centre
            public float NoiseHz;     // centre of the beam's noise texture
            public float Loop, Charge, End;
            public Wave Riser;
            public float Volume;      // of the loop, set so that all eight loops measure about equally loud
        }

        private static void RegisterBeams()
        {
            Beam[] beams =
            {
                new Beam { Name = "solar_lance", Kind = 0, Hz = 146.8f, NoiseHz = 4200f, Loop = 1.5f, Charge = 0.9f, End = 0.6f, Riser = Wave.Saw, Volume = 0.3f },
                new Beam { Name = "arc_lightning", Kind = 1, Hz = 98f, NoiseHz = 2800f, Loop = 1.5f, Charge = 0.7f, End = 0.45f, Riser = Wave.Square, Volume = 0.48f },
                new Beam { Name = "mystic_void", Kind = 2, Hz = 58f, NoiseHz = 420f, Loop = 2f, Charge = 1.2f, End = 0.9f, Riser = Wave.Sine, Volume = 0.44f },
                new Beam { Name = "frost_ray", Kind = 3, Hz = 440f, NoiseHz = 5000f, Loop = 1.5f, Charge = 0.9f, End = 0.7f, Riser = Wave.Triangle, Volume = 0.26f },
                new Beam { Name = "verdant_pulse", Kind = 4, Hz = 147f, NoiseHz = 900f, Loop = 1.5f, Charge = 1f, End = 0.6f, Riser = Wave.Triangle, Volume = 0.36f },
                new Beam { Name = "phoenix_inferno", Kind = 5, Hz = 73.4f, NoiseHz = 1600f, Loop = 1.5f, Charge = 1.1f, End = 0.8f, Riser = Wave.Saw, Volume = 0.54f },
                new Beam { Name = "prism_needle", Kind = 6, Hz = 660f, NoiseHz = 6000f, Loop = 1f, Charge = 0.5f, End = 0.35f, Riser = Wave.Sine, Volume = 0.2f },
                new Beam { Name = "zen_nova", Kind = 7, Hz = 55f, NoiseHz = 1800f, Loop = 2f, Charge = 2.2f, End = 2f, Riser = Wave.Sine, Volume = 0.78f }
            };
            foreach (Beam beam in beams)
            {
                Beam b = beam;
                bool nova = b.Kind == 7;
                // Charge, loop and end are each normalised to the same peak and share (almost) one volume, so the
                // level carries straight through from the top of the charge into the loop and on into the release.
                Add("beam_" + b.Name + "_charge", b.Charge, c => BeamCharge(c, b), volume: MathF.Min(0.85f, b.Volume + 0.08f),
                    priority: nova ? 20 : 60, maxVoices: 2, rollOff: 9000f);
                Add("beam_" + b.Name + "_loop", b.Loop, c => BeamBody(c, b.Kind), volume: b.Volume,
                    priority: nova ? 15 : 50, maxVoices: 2, loop: true, rollOff: 8000f);
                Add("beam_" + b.Name + "_end", b.End, c => BeamEnd(c, b), volume: MathF.Min(0.85f, b.Volume + 0.04f),
                    priority: nova ? 25 : 70, maxVoices: 2, rollOff: 9000f);
            }
        }

        /// <summary>
        /// The sustained character of each beam. Painted across the whole canvas, so on a loop canvas
        /// it becomes the seamless sustain and on a one-shot canvas it is the raw material that the
        /// charge and end sounds shape with envelopes.
        /// </summary>
        private static void BeamBody(Canvas c, int kind)
        {
            float T = c.Seconds;
            Env flat = Env.Flat;
            switch (kind)
            {
                case 0: // Solar Lance: bright golden buzz on an open fifth, with a fine sizzle
                    c.Tone(Wave.Saw, 0f, T, 146.8f, flat, 0.42f);
                    c.Tone(Wave.Saw, 0f, T, 147.7f, flat, 0.3f);
                    c.Tone(Wave.Saw, 0f, T, 220.2f, flat, 0.26f);
                    c.Tone(Wave.Pulse, 0f, T, 293.7f, flat, 0.16f, default, default, 0.3f);
                    c.LowPass(3800f);
                    c.Tone(Wave.Sine, 0f, T, 73.4f, flat, 0.2f);
                    c.Tone(Wave.Sine, 0f, T, 1174.7f, flat, 0.09f, default, Lfo.Sine(6f, 0.7f));
                    c.Noise(White, 0f, T, FilterMode.BandPass, 4200f, 1.1f, flat, 0.17f, default, Lfo.Sine(11f, 0.6f));
                    c.Chorus(0.7f, 2.5f, 0.4f);
                    break;

                case 1: // Arc Lightning: unstable electric buzz and crackle
                    c.Tone(Wave.Square, 0f, T, 98f, flat, 0.28f, default, Lfo.Sine(23f, 0.6f));
                    c.Tone(Wave.Pulse, 0f, T, 196f, flat, 0.3f, default, Lfo.Sine(31f, 0.7f), 0.2f);
                    c.Tone(Wave.Pulse, 0f, T, 392f, flat, 0.12f, default, Lfo.Sine(13f, 0.8f), 0.3f);
                    c.LowPass(3400f);
                    c.Noise(White, 0f, T, FilterMode.BandPass, 2800f, 2f, flat, 0.38f, Lfo.Sine(5f, 0.4f), Lfo.Sine(17f, 0.9f));
                    c.Crackle(0f, T, 34f, 3200f, 5f, flat, 0.6f);
                    c.Tone(Wave.Sine, 0f, T, 49f, flat, 0.18f);
                    break;

                case 2: // Mystic Void: hollow, slowly turning drone
                    c.Tone(Wave.Sine, 0f, T, 58f, flat, 0.34f);
                    c.Tone(Wave.Sine, 0f, T, 87f, flat, 0.24f, default, Lfo.Sine(0.5f, 0.8f));
                    c.Fm(0f, T, 116f, 1.5f, 2.6f, flat, 0.42f, Lfo.Sine(0.5f, 0.35f));
                    c.Fm(0f, T, 174.6f, 2f, 1.8f, flat, 0.3f, Lfo.Sine(1f, 0.25f));
                    c.Tone(Wave.Triangle, 0f, T, 348f, flat, 0.14f, default, Lfo.Sine(1f, 0.7f, 0.25f));
                    c.Noise(Pink, 0f, T, FilterMode.BandPass, 520f, 3f, flat, 0.85f, Lfo.Sine(0.5f, 0.9f));
                    c.Chorus(0.5f, 4f, 0.5f, 18f);
                    break;

                case 3: // Frost Ray: icy breath with glassy overtones
                    c.Noise(White, 0f, T, FilterMode.BandPass, 5000f, 1.4f, flat, 0.3f, Lfo.Sine(2f, 0.3f));
                    c.Noise(Pink, 0f, T, FilterMode.BandPass, 1500f, 0.8f, flat, 0.25f);
                    c.Tone(Wave.Triangle, 0f, T, 440f, flat, 0.22f, Lfo.Sine(5.3f, 0.06f));
                    c.Tone(Wave.Sine, 0f, T, 1760f, flat, 0.11f, default, Lfo.Sine(6f, 0.8f));
                    c.Tone(Wave.Sine, 0f, T, 2637f, flat, 0.07f, default, Lfo.Sine(4f, 0.8f, 0.3f));
                    c.Grains(0f, T, 14, 2400f, 5600f, 0.1f, 0.16f);
                    break;

                case 4: // Verdant Pulse: soft organic throb, two notes breathing in turn
                    c.Tone(Wave.Triangle, 0f, T, 147f, flat, 0.45f, default, Lfo.Sine(6f, 0.75f));
                    c.Tone(Wave.Triangle, 0f, T, 220.5f, flat, 0.42f, default, Lfo.Sine(6f, 0.75f, 0.5f));
                    c.Tone(Wave.Sine, 0f, T, 73.5f, flat, 0.2f);
                    c.Fm(0f, T, 294f, 2f, 1.4f, flat, 0.34f, default, Lfo.Sine(6f, 0.5f));
                    c.Fm(0f, T, 441f, 1f, 0.8f, flat, 0.16f, default, Lfo.Sine(6f, 0.6f, 0.5f));
                    c.Noise(Pink, 0f, T, FilterMode.BandPass, 1100f, 0.8f, flat, 0.4f, default, Lfo.Sine(6f, 0.6f));
                    c.Chorus(0.67f, 3f, 0.35f);
                    break;

                case 5: // Phoenix Inferno: roaring flame over a low growl
                    c.Noise(Pink, 0f, T, FilterMode.LowPass, 1400f, 0.8f, flat, 0.8f, Lfo.Sine(3f, 0.35f), Lfo.Sine(13f, 0.45f));
                    c.Noise(White, 0f, T, FilterMode.BandPass, 2600f, 0.8f, flat, 0.3f, default, Lfo.Sine(7f, 0.6f));
                    c.Tone(Wave.Saw, 0f, T, 73.4f, flat, 0.35f);
                    c.Tone(Wave.Saw, 0f, T, 110f, flat, 0.2f, default, Lfo.Sine(2f, 0.4f));
                    c.LowPass(3200f);
                    c.Crackle(0f, T, 22f, 3400f, 4f, flat, 0.4f);
                    c.Tone(Wave.Sine, 0f, T, 36.7f, flat, 0.18f);
                    break;

                case 6: // Prism Needle: thin, precise and glassy (kept mid-high rather than piercing)
                    c.Tone(Wave.Sine, 0f, T, 1320f, flat, 0.3f, Lfo.Sine(7f, 0.05f));
                    c.Tone(Wave.Sine, 0f, T, 1980f, flat, 0.1f, default, Lfo.Sine(9f, 0.6f));
                    c.Fm(0f, T, 660f, 3f, 0.8f, flat, 0.32f);
                    c.Tone(Wave.Sine, 0f, T, 330f, flat, 0.25f);
                    c.Tone(Wave.Triangle, 0f, T, 663f, flat, 0.15f);
                    c.Noise(White, 0f, T, FilterMode.BandPass, 6000f, 4f, flat, 0.03f);
                    break;

                default: // Zen Nova Cannon: an enormous, warm A-major column of sound
                    c.Tone(Wave.Sine, 0f, T, 55f, flat, 0.36f);
                    c.Tone(Wave.Sine, 0f, T, 110f, flat, 0.4f);
                    c.Tone(Wave.Triangle, 0f, T, 165f, flat, 0.36f);
                    c.Tone(Wave.Sine, 0f, T, 220f, flat, 0.42f, default, Lfo.Sine(0.5f, 0.3f));
                    c.Tone(Wave.Sine, 0f, T, 277.2f, flat, 0.3f, default, Lfo.Sine(1f, 0.4f));
                    c.Tone(Wave.Sine, 0f, T, 330f, flat, 0.28f, default, Lfo.Sine(0.5f, 0.4f, 0.5f));
                    c.Tone(Wave.Saw, 0f, T, 110.5f, flat, 0.22f);
                    c.Tone(Wave.Saw, 0f, T, 220.5f, flat, 0.12f);
                    c.Fm(0f, T, 440f, 2f, 0.8f, flat, 0.2f, default, Lfo.Sine(0.5f, 0.3f, 0.25f));
                    c.LowPass(3000f);
                    c.Noise(Pink, 0f, T, FilterMode.BandPass, 1400f, 0.6f, flat, 0.32f, default, Lfo.Sine(1f, 0.4f));
                    c.Tone(Wave.Sine, 0f, T, 880f, flat, 0.06f, default, Lfo.Sine(3f, 0.8f));
                    c.Chorus(0.5f, 4f, 0.5f, 16f);
                    break;
            }
        }

        private static void BeamCharge(Canvas c, Beam b)
        {
            float T = c.Seconds;
            Canvas body = c.Sub();
            BeamBody(body, b.Kind);
            body.Shape(Env.Swell(2.5f, 0.03f));
            c.Add(body, 0f, 0.8f);

            // The rise: the beam's own oscillator gliding up two octaves under a brightening noise band.
            c.Tone(b.Riser, 0f, T, Curve.Exp(b.Hz * 0.5f, b.Hz * 2f), Env.Swell(1.5f, 0.03f), 0.4f);
            c.Tone(Wave.Sine, 0f, T, Curve.Exp(b.Hz, b.Hz * 4f), Env.Swell(2f, 0.03f), 0.2f);
            c.Noise(White, 0f, T, FilterMode.BandPass, Curve.Exp(b.NoiseHz * 0.25f, b.NoiseHz), 1.5f, Env.Swell(2f, 0.03f), 0.22f);

            switch (b.Kind)
            {
                case 0:
                    c.Tone(Wave.Sine, 0f, T, Curve.Exp(293.7f, 1174.7f), Env.Swell(3f, 0.03f), 0.12f);
                    break;
                case 1:
                    c.Crackle(0f, T, 45f, Curve.Exp(1500f, 4000f), 4f, Env.Swell(1.5f, 0.02f), 0.6f);
                    c.Tremolo(Curve.Exp(9f, 42f), 0.5f);
                    break;
                case 2:
                    c.Tone(Wave.Sine, 0f, T, Curve.Exp(116f, 232f), Env.Swell(1.5f, 0.05f), 0.3f, Lfo.Sine(5f, 0.5f));
                    c.Reverb(0.12f, 0.7f, 0.6f);
                    break;
                case 3:
                    c.Grains(0f, T, 18, 1800f, 6000f, 0.09f, 0.3f, 1f, true);
                    break;
                case 4:
                    c.Tremolo(Curve.Exp(4f, 15f), 0.6f);
                    break;
                case 5:
                    c.Crackle(0f, T, 30f, 3000f, 4f, Env.Swell(1.5f, 0.02f), 0.4f);
                    c.Tremolo(Curve.Exp(6f, 20f), 0.3f);
                    break;
                case 6:
                    Chime(c, T - 0.12f, 1320f, 0.12f, 0.3f, 1f);
                    break;
                default:
                    Bowl(c, 0f, 220f, T, 0.45f, 1.1f);
                    Pad(c, T * 0.3f, 330f, T * 0.7f, 0.25f, T * 0.5f, 0.05f);
                    Pad(c, T * 0.45f, 440f, T * 0.55f, 0.22f, T * 0.4f, 0.05f);
                    Pad(c, T * 0.6f, 554.4f, T * 0.4f, 0.18f, T * 0.3f, 0.05f);
                    c.Reverb(0.15f, 0.8f, 0.6f);
                    break;
            }
        }

        private static void BeamEnd(Canvas c, Beam b)
        {
            float T = c.Seconds;
            Canvas body = c.Sub();
            BeamBody(body, b.Kind);
            body.Shape(Env.Perc(0.004f, T / 4.5f));
            c.Add(body, 0f, 0.9f);

            // The fall: energy draining away downwards.
            c.Tone(b.Riser, 0f, T * 0.8f, Curve.Exp(b.Hz * 2f, b.Hz * 0.5f), Env.Perc(0.004f, T / 5f), 0.35f);
            c.Noise(White, 0f, T * 0.7f, FilterMode.BandPass, Curve.Exp(b.NoiseHz, b.NoiseHz * 0.3f), 1.3f, Env.Perc(0.003f, T / 6f), 0.25f);

            switch (b.Kind)
            {
                case 1:
                    c.Crackle(0f, T * 0.6f, 50f, Curve.Exp(4000f, 1200f), 4f, Env.Perc(0.002f, T / 5f), 0.6f);
                    break;
                case 2:
                    c.Tone(Wave.Sine, 0f, T, Curve.Exp(232f, 58f), Env.Perc(0.01f, T / 4f), 0.3f, Lfo.Sine(6f, 0.4f));
                    c.Reverb(0.15f, 0.7f, 0.6f);
                    break;
                case 3:
                    c.Grains(0f, T * 0.6f, 10, 2200f, 5500f, 0.12f, 0.3f, 0.9f);
                    Bell(c, 0f, 1760f, T * 0.8f, 0.2f, 0.6f);
                    break;
                case 5:
                    c.Crackle(0.05f, T * 0.8f, 26f, 3000f, 4f, Env.Perc(0.01f, T / 3f), 0.4f);
                    break;
                case 6:
                    Chime(c, 0f, 990f, T * 0.9f, 0.3f, 1f);
                    break;
                case 7:
                    Bowl(c, 0f, 220f, T, 0.5f, 1f);
                    Bowl(c, 0.04f, 330f, T - 0.04f, 0.3f, 1.4f);
                    c.Reverb(0.25f, 0.85f, 0.6f);
                    break;
            }
        }

        // ------------------------------------------------------------------ secondary weapons

        private static void RegisterSecondaries()
        {
            Add("sec_homing_missiles", 0.38f, c =>
            {
                Whoosh(c, 0f, 0.36f, 500f, 2600f, 0.7f, 1.4f);
                c.Tone(Wave.Saw, 0f, 0.3f, Curve.Exp(170f, 430f), Env.Perc(0.01f, 0.09f), 0.45f);
                c.LowPass(4200f);
                c.Tone(Wave.Sine, 0f, 0.08f, Curve.Exp(300f, 120f), Env.Perc(0.003f, 0.02f), 0.6f); // launch thump
            }, volume: 0.30f, priority: 150, maxVoices: 3, minInterval: 0.08f, jitter: 0.05f, rollOff: 8000f);

            Add("sec_orbiting_blades", 0.3f, c =>
            {
                c.Modal(0f, 0.28f, 1450f, MetalRatios, MetalGains, 0.05f, 0.5f, 0.7f);
                Whoosh(c, 0f, 0.2f, 1800f, 4200f, 0.5f, 1.8f, White);
            }, volume: 0.32f, priority: 160, maxVoices: 3, minInterval: 0.1f, jitter: 0.05f, rollOff: 8000f);

            Add("sec_star_bombs", 0.42f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.3f, Curve.Exp(1250f, 480f), Env.Trap(0.01f, 0.08f), 0.5f, Lfo.Sine(18f, 0.25f)); // falling whistle
                Chime(c, 0f, 1568f, 0.18f, 0.3f, 1.2f);
                c.Tone(Wave.Sine, 0.28f, 0.13f, Curve.Exp(180f, 70f), Env.Perc(0.004f, 0.035f), 0.8f);
            }, volume: 0.22f, priority: 150, maxVoices: 3, minInterval: 0.1f, jitter: 0.04f, rollOff: 8500f);

            Add("sec_orange_shield", 0.55f, c =>
            {
                Pad(c, 0f, 330f, 0.5f, 0.5f, 0.12f, 0.22f);
                Pad(c, 0.04f, 495f, 0.46f, 0.35f, 0.14f, 0.2f);
                c.Tone(Wave.Sine, 0f, 0.3f, Curve.Exp(220f, 660f), Env.Hann, 0.3f);
                Bell(c, 0.22f, 990f, 0.3f, 0.25f, 0.7f);
                c.Chorus(1.5f, 3f, 0.4f);
            }, volume: 0.38f, priority: 140, maxVoices: 2, minInterval: 0.2f, rollOff: 9000f);

            Add("sec_thunder_satellites", 0.32f, c =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float f = c.Rng.Range(380f, 1250f);
                    Blip(c, i * 0.045f, 0.06f, f, f * 0.55f, 0.4f, Wave.Square);
                }
                c.LowPass(3600f);
                c.Crackle(0f, 0.28f, 80f, Curve.Exp(3600f, 1800f), 4f, Env.Perc(0.002f, 0.09f), 0.6f);
                c.Tone(Wave.Sine, 0f, 0.12f, Curve.Exp(160f, 70f), Env.Perc(0.003f, 0.03f), 0.5f);
            }, volume: 0.38f, priority: 150, maxVoices: 3, minInterval: 0.1f, jitter: 0.06f, rollOff: 8000f);

            Add("sec_companion_drones", 0.26f, c =>
            {
                c.Tone(Wave.Square, 0f, 0.07f, 880f, Env.Trap(0.004f, 0.02f), 0.5f);
                c.Tone(Wave.Square, 0.1f, 0.1f, 1174.7f, Env.Trap(0.004f, 0.04f), 0.5f);
                c.LowPass(3200f);
                c.Tone(Wave.Sine, 0f, 0.07f, 440f, Env.Trap(0.004f, 0.02f), 0.3f);
                c.Tone(Wave.Sine, 0.1f, 0.1f, 587.3f, Env.Trap(0.004f, 0.04f), 0.3f);
            }, volume: 0.16f, priority: 170, maxVoices: 2, minInterval: 0.15f, jitter: 0.03f, rollOff: 8000f);

            Add("sec_frost_mines", 0.4f, c =>
            {
                c.Modal(0f, 0.36f, 1568f, GlassRatios, GlassGains, 0.07f, 0.5f, 0.7f);
                c.Noise(White, 0f, 0.1f, FilterMode.BandPass, Curve.Exp(4500f, 2000f), 1.5f, Env.Perc(0.002f, 0.025f), 0.25f);
                c.Tone(Wave.Sine, 0f, 0.1f, Curve.Exp(260f, 110f), Env.Perc(0.003f, 0.03f), 0.5f);
            }, volume: 0.34f, priority: 160, maxVoices: 3, minInterval: 0.1f, jitter: 0.05f, rollOff: 8500f);

            Add("sec_gravity_orbs", 0.65f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.6f, Curve.Exp(150f, 58f), Env.Trap(0.03f, 0.3f), 0.9f, Lfo.Sine(9f, 0.8f));
                c.Fm(0f, 0.6f, Curve.Exp(300f, 116f), 1.5f, Curve.Lin(2.5f, 0.5f), Env.Trap(0.04f, 0.35f), 0.55f);
                c.Tone(Wave.Triangle, 0f, 0.6f, Curve.Exp(450f, 174f), Env.Trap(0.04f, 0.35f), 0.25f, Lfo.Sine(9f, 0.8f));
                Whoosh(c, 0f, 0.55f, 1100f, 300f, 0.45f, 2f);
            }, volume: 0.48f, priority: 150, maxVoices: 2, minInterval: 0.15f, jitter: 0.04f, rollOff: 7000f);
        }
    }
}
