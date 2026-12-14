using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    // Zen Mode, pickups, progression, bosses and hazards, capybara voices, interface and stingers.
    public static partial class SfxLibrary
    {
        // ------------------------------------------------------------------ Zen Mode

        private static void RegisterZen()
        {
            Add("zen_ready", 2.2f, c =>
            {
                Bowl(c, 0f, N(64f), 2.1f, 0.8f, 1.2f);
                Bowl(c, 0.02f, N(71f), 1.6f, 0.25f, 1.7f);
                c.Reverb(0.12f, 0.75f, 0.5f);
            }, volume: 0.62f, priority: 40, maxVoices: 1, minInterval: 1f, rollOff: 8000f);

            Add("zen_activate", 2.5f, c =>
            {
                // A deep breath in, a bowl struck at the top of it, and a wide calm chord blooming open.
                c.Tone(Wave.Sine, 0f, 2.3f, Curve.Exp(49f, 65.4f), Env.Adsr(0.5f, 0.4f, 0.8f, 1.2f), 0.8f);
                Whoosh(c, 0f, 0.7f, 300f, 1400f, 0.3f, 1.2f);
                Bowl(c, 0.45f, N(60f), 2f, 0.7f, 1f);
                Bowl(c, 0.48f, N(67f), 1.9f, 0.35f, 1.3f);
                Pad(c, 0.4f, N(48f), 2f, 0.4f, 0.5f, 1f);
                Pad(c, 0.45f, N(55f), 1.95f, 0.3f, 0.5f, 1f);
                Pad(c, 0.5f, N(64f), 1.9f, 0.25f, 0.6f, 1f);
                Pad(c, 0.55f, N(74f), 1.85f, 0.14f, 0.7f, 1f);
                c.Chorus(0.4f, 4f, 0.5f, 16f);
                c.Reverb(0.2f, 0.85f, 0.5f);
            }, volume: 0.84f, priority: 20, maxVoices: 1, minInterval: 1f, rollOff: 8000f);

            Add("zen_end", 1.4f, c =>
            {
                Bowl(c, 0f, N(67f), 1.3f, 0.6f, 1.2f);
                Bowl(c, 0.18f, N(60f), 1.1f, 0.55f, 1f);
                Whoosh(c, 0f, 0.9f, 1400f, 350f, 0.2f, 1.2f);
                c.Reverb(0.14f, 0.7f, 0.55f);
            }, volume: 0.54f, priority: 40, maxVoices: 1, minInterval: 1f, rollOff: 8000f);

            Add("zen_ambience_loop", 2f, c =>
            {
                float T = c.Seconds;
                Env flat = Env.Flat;
                c.Tone(Wave.Sine, 0f, T, 65.5f, flat, 0.22f);
                c.Tone(Wave.Sine, 0f, T, 131f, flat, 0.34f, default, Lfo.Sine(0.5f, 0.3f));
                c.Tone(Wave.Sine, 0f, T, 196f, flat, 0.32f, default, Lfo.Sine(0.5f, 0.4f, 0.4f));
                c.Tone(Wave.Triangle, 0f, T, 262f, flat, 0.26f, default, Lfo.Sine(1f, 0.4f, 0.2f));
                c.Tone(Wave.Sine, 0f, T, 330f, flat, 0.22f, default, Lfo.Sine(0.5f, 0.5f, 0.7f));
                c.Tone(Wave.Sine, 0f, T, 392.5f, flat, 0.17f, default, Lfo.Sine(1f, 0.5f, 0.6f));
                c.Tone(Wave.Sine, 0f, T, 523.5f, flat, 0.08f, default, Lfo.Sine(0.5f, 0.7f, 0.15f));
                c.Tone(Wave.Sine, 0f, T, 1047f, flat, 0.035f, default, Lfo.Sine(1.5f, 0.9f));
                c.Noise(Pink, 0f, T, FilterMode.BandPass, 900f, 0.7f, flat, 0.22f, Lfo.Sine(0.5f, 0.5f), Lfo.Sine(0.5f, 0.4f));
                c.Chorus(0.5f, 4f, 0.5f, 18f);
                c.Reverb(0.1f, 0.7f, 0.6f);
            }, volume: 0.36f, bus: "ambience", priority: 90, maxVoices: 1, loop: true, rollOff: 6000f);
        }

        // ------------------------------------------------------------------ pickups

        private static void RegisterPickups()
        {
            Add("pickup_xp", 0.07f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.065f, Curve.Exp(880f, 1320f), Env.Perc(0.004f, 0.016f), 1f);
                c.Tone(Wave.Triangle, 0f, 0.04f, Curve.Exp(1760f, 2640f), Env.Perc(0.004f, 0.008f), 0.12f);
            }, volume: 0.18f, priority: 220, maxVoices: 3, minInterval: 0.03f, jitter: 0.08f, rollOff: 7000f);

            Add("pickup_xp_big", 0.18f, c =>
            {
                Blip(c, 0f, 0.09f, 880f, 1100f, 0.8f);
                Blip(c, 0.06f, 0.12f, 1320f, 1660f, 0.9f);
                Chime(c, 0.06f, 2640f, 0.1f, 0.12f, 1f);
            }, volume: 0.16f, priority: 200, maxVoices: 3, minInterval: 0.05f, jitter: 0.05f, rollOff: 7500f);

            Add("pickup_coin", 0.26f, c =>
            {
                Bell(c, 0f, N(86f), 0.1f, 0.7f, 0.8f);
                Bell(c, 0.07f, N(93f), 0.19f, 0.8f, 0.8f);
            }, volume: 0.22f, priority: 190, maxVoices: 3, minInterval: 0.05f, jitter: 0.04f, rollOff: 8500f);

            Add("pickup_heart", 0.4f, c =>
            {
                c.Tone(Wave.Triangle, 0f, 0.16f, N(64f), Env.Trap(0.01f, 0.06f), 0.7f);
                c.Tone(Wave.Triangle, 0.13f, 0.25f, N(73f), Env.Trap(0.01f, 0.14f), 0.7f, Lfo.Sine(6f, 0.15f));
                c.LowPass(3500f);
                Bell(c, 0.13f, N(85f), 0.25f, 0.25f, 0.6f);
            }, volume: 0.36f, priority: 90, maxVoices: 2, minInterval: 0.1f, rollOff: 8500f);

            Add("pickup_shield", 0.38f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.22f, Curve.Exp(330f, 990f), Env.Swell(1.5f, 0.04f), 0.5f);
                c.Modal(0.2f, 0.18f, 1320f, GlassRatios, GlassGains, 0.04f, 0.4f, 0.6f);
                c.Noise(White, 0f, 0.22f, FilterMode.BandPass, Curve.Exp(1200f, 3600f), 2f, Env.Swell(2f, 0.03f), 0.12f);
            }, volume: 0.36f, priority: 90, maxVoices: 2, minInterval: 0.1f, rollOff: 9000f);

            Add("pickup_zen_orange", 1f, c =>
            {
                Bowl(c, 0f, N(69f), 0.95f, 0.6f, 1.5f);
                Arpeggio(c, 0.08f, 0.08f, 0.5f, 0.4f, 73f, 76f, 81f, 85f);
                c.Grains(0.2f, 0.45f, 12, 2200f, 4800f, 0.1f, 0.12f);
                c.Reverb(0.14f, 0.7f, 0.5f);
            }, volume: 0.58f, priority: 45, maxVoices: 2, minInterval: 0.2f, rollOff: 9000f);

            Add("pickup_magnet", 0.32f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.3f, Curve.Exp(240f, 960f), Env.Trap(0.01f, 0.08f), 0.8f, Lfo.Sine(22f, 0.9f));
                c.Tone(Wave.Triangle, 0f, 0.3f, Curve.Exp(480f, 1920f), Env.Trap(0.01f, 0.1f), 0.15f, Lfo.Sine(22f, 0.9f));
            }, volume: 0.22f, priority: 100, maxVoices: 2, minInterval: 0.1f, rollOff: 8000f);

            Add("pickup_animal", 0.34f, c =>
            {
                Squeak(c, 0f, 0.11f, 1150f, 1750f, 0.8f, 0.5f);
                Squeak(c, 0.15f, 0.16f, 1300f, 2100f, 0.9f, 0.5f);
            }, volume: 0.24f, priority: 80, maxVoices: 2, minInterval: 0.1f, jitter: 0.05f, rollOff: 8500f);

            Add("pickup_energy", 0.28f, c =>
            {
                c.Tone(Wave.Saw, 0f, 0.24f, Curve.Exp(300f, 1500f), Env.Trap(0.01f, 0.06f), 0.5f);
                c.LowPass(Curve.Exp(1200f, 5000f));
                c.Tone(Wave.Sine, 0f, 0.24f, Curve.Exp(600f, 3000f), Env.Trap(0.01f, 0.06f), 0.2f);
                Bell(c, 0.2f, N(88f), 0.08f, 0.3f, 0.6f);
            }, volume: 0.28f, priority: 100, maxVoices: 2, minInterval: 0.08f, jitter: 0.04f, rollOff: 8000f);

            Add("pickup_bomb", 0.32f, c =>
            {
                c.Modal(0f, 0.12f, 300f, WoodRatios, WoodGains, 0.03f, 0.8f, 0.8f, 0f, 0.0015f);
                c.Tone(Wave.Sine, 0f, 0.1f, Curve.Exp(180f, 80f), Env.Perc(0.003f, 0.025f), 0.7f);
                Blip(c, 0.11f, 0.2f, 500f, 1000f, 0.6f, Wave.Triangle);
            }, volume: 0.82f, priority: 90, maxVoices: 2, minInterval: 0.1f, rollOff: 7500f);

            Add("pickup_sweet", 0.26f, c =>
            {
                Chime(c, 0f, N(88f), 0.12f, 0.6f, 1.2f);
                Chime(c, 0.05f, N(84f), 0.12f, 0.6f, 1.2f);
                Chime(c, 0.1f, N(91f), 0.16f, 0.7f, 1.2f);
            }, volume: 0.28f, priority: 180, maxVoices: 3, minInterval: 0.05f, jitter: 0.05f, rollOff: 8000f);

            Add("pickup_fragment", 1.4f, c =>
            {
                // A Zen Orange fragment: a small ceremony. Open-voiced D major chime with a rising shimmer.
                float[] chord = { 62f, 69f, 74f, 78f, 81f, 86f };
                for (int i = 0; i < chord.Length; i++) Bell(c, i * 0.05f, N(chord[i]), 1.1f, 0.4f, 0.8f);
                Bowl(c, 0f, N(50f), 1.3f, 0.5f, 0.9f);
                Pad(c, 0.1f, N(62f), 1.2f, 0.25f, 0.3f, 0.6f);
                c.Grains(0.3f, 0.7f, 20, 2200f, 5200f, 0.11f, 0.12f, 1f, true);
                c.Reverb(0.18f, 0.8f, 0.45f);
            }, volume: 0.60f, priority: 25, maxVoices: 1, minInterval: 0.5f, rollOff: 9500f);
        }

        // ------------------------------------------------------------------ progression

        private static void RegisterProgression()
        {
            Add("level_up", 0.95f, c =>
            {
                Arpeggio(c, 0f, 0.085f, 0.5f, 0.55f, 67f, 71f, 74f, 79f);
                Bell(c, 0.34f, N(83f), 0.55f, 0.5f);
                Pad(c, 0.3f, N(67f), 0.6f, 0.25f, 0.1f, 0.3f);
                Pad(c, 0.3f, N(74f), 0.6f, 0.2f, 0.1f, 0.3f);
                c.Grains(0.35f, 0.35f, 10, 2400f, 5000f, 0.09f, 0.12f);
                c.Reverb(0.1f, 0.6f, 0.5f);
            }, volume: 0.54f, priority: 40, maxVoices: 2, minInterval: 0.2f, rollOff: 9500f);

            Add("upgrade_chosen", 0.5f, c =>
            {
                Mallet(c, 0f, N(72f), 0.2f, 0.7f);
                Mallet(c, 0.09f, N(79f), 0.36f, 0.8f);
                Bell(c, 0.09f, N(91f), 0.36f, 0.25f, 0.7f);
                Whoosh(c, 0f, 0.18f, 800f, 2800f, 0.15f, 1.8f);
                c.Reverb(0.07f, 0.5f, 0.5f);
            }, volume: 0.44f, bus: "ui", priority: 50, maxVoices: 2, rollOff: 9000f);

            Add("upgrade_reroll", 0.42f, c =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float f = N(67f + c.Rng.NextInt(5) * 2.4f);
                    c.Modal(i * 0.048f, 0.07f, f, WoodRatios, WoodGains, 0.014f, 0.8f, 0.6f, 0f, 0.0015f);
                }
                Whoosh(c, 0f, 0.36f, 700f, 2200f, 0.25f, 1.5f);
                Bell(c, 0.33f, N(79f), 0.09f, 0.3f, 0.6f);
            }, volume: 0.52f, bus: "ui", priority: 60, maxVoices: 2, minInterval: 0.1f, rollOff: 8500f);

            Add("synergy_discovered", 1.3f, c =>
            {
                // Two lines climbing towards each other and meeting on a chord.
                float[] up = { 64f, 67f, 71f, 76f };
                float[] down = { 88f, 86f, 83f, 79f };
                for (int i = 0; i < 4; i++)
                {
                    Bell(c, i * 0.1f, N(up[i]), 0.4f, 0.5f);
                    Chime(c, i * 0.1f + 0.05f, N(down[i]), 0.35f, 0.35f, 1.3f);
                }
                Pad(c, 0.45f, N(64f), 0.8f, 0.3f, 0.1f, 0.4f);
                Pad(c, 0.45f, N(71f), 0.8f, 0.25f, 0.1f, 0.4f);
                Bell(c, 0.45f, N(79f), 0.8f, 0.55f);
                Bell(c, 0.45f, N(83f), 0.8f, 0.4f);
                c.Grains(0.5f, 0.5f, 14, 2400f, 5200f, 0.1f, 0.1f);
                c.Reverb(0.14f, 0.7f, 0.5f);
            }, volume: 0.56f, priority: 35, maxVoices: 1, minInterval: 0.3f, rollOff: 9500f);

            Add("weapon_evolved", 1.6f, c =>
            {
                // Power gathering, then a broad arrival chord.
                c.Tone(Wave.Saw, 0f, 0.7f, Curve.Exp(110f, 660f), Env.Swell(2f, 0.02f), 0.35f);
                c.LowPass(Curve.Exp(900f, 5000f));
                Whoosh(c, 0f, 0.7f, 400f, 3600f, 0.4f, 1.4f);
                c.Grains(0.1f, 0.6f, 16, 900f, 4500f, 0.08f, 0.2f, 1.05f, true);
                Boom(c, 0.7f, 0.5f, 160f, 50f, 0.8f, 800f);
                Brass(c, 0.7f, N(57f), 0.8f, 0.4f);
                Brass(c, 0.7f, N(64f), 0.8f, 0.35f);
                Brass(c, 0.7f, N(69f), 0.8f, 0.35f);
                Brass(c, 0.7f, N(73f), 0.8f, 0.3f);
                Bell(c, 0.7f, N(88f), 0.8f, 0.3f);
                c.Reverb(0.14f, 0.7f, 0.5f);
            }, volume: 0.84f, priority: 30, maxVoices: 1, minInterval: 0.3f, rollOff: 9500f);

            Add("objective_complete", 1f, c =>
            {
                Brass(c, 0f, N(67f), 0.16f, 0.5f);
                Brass(c, 0.15f, N(71f), 0.16f, 0.5f);
                Brass(c, 0.3f, N(74f), 0.6f, 0.55f);
                Brass(c, 0.3f, N(67f), 0.6f, 0.3f);
                Arpeggio(c, 0.3f, 0.06f, 0.5f, 0.3f, 79f, 83f, 86f);
                c.Reverb(0.12f, 0.65f, 0.5f);
            }, volume: 0.50f, priority: 35, maxVoices: 1, minInterval: 0.3f, rollOff: 9500f);

            Add("checkpoint", 0.7f, c =>
            {
                Bell(c, 0f, N(74f), 0.4f, 0.6f, 0.7f);
                Bell(c, 0.16f, N(81f), 0.5f, 0.6f, 0.7f);
                c.Echo(0.16f, 0.35f, 0.3f);
            }, volume: 0.44f, priority: 60, maxVoices: 1, minInterval: 0.5f, rollOff: 9000f);
        }

        // ------------------------------------------------------------------ bosses and hazards

        private static void RegisterBosses()
        {
            Add("boss_warning", 1.9f, c =>
            {
                // A two-tone siren a major third apart: clearly "heads up!", never a horror-film alarm.
                for (int i = 0; i < 6; i++)
                {
                    float hz = (i & 1) == 0 ? N(72f) : N(76f);
                    float at = i * 0.3f;
                    c.Tone(Wave.Pulse, at, 0.26f, hz, Env.Trap(0.015f, 0.06f), 0.4f + 0.03f * i, default, default, 0.3f);
                    c.Tone(Wave.Sine, at, 0.26f, hz * 0.5f, Env.Trap(0.015f, 0.06f), 0.4f);
                }
                c.LowPass(3000f);
                for (int i = 0; i < 6; i++) c.Tone(Wave.Sine, i * 0.3f, 0.12f, Curve.Exp(130f, 60f), Env.Perc(0.004f, 0.035f), 0.6f);
                Whoosh(c, 0f, 1.8f, 300f, 1500f, 0.12f, 1.2f);
                c.Reverb(0.08f, 0.55f, 0.6f);
            }, volume: 0.72f, priority: 15, maxVoices: 1, minInterval: 1f, rollOff: 8000f);

            Add("boss_intro", 2.3f, c =>
            {
                // A long low rise, an impact, and a held minor chord that brightens to major: a worthy rival arrives.
                c.Tone(Wave.Saw, 0f, 1.2f, Curve.Exp(41f, 82f), Env.Swell(1.5f, 0.03f), 0.5f);
                c.Noise(Pink, 0f, 1.2f, FilterMode.LowPass, Curve.Exp(200f, 2400f), 0.8f, Env.Swell(2f, 0.03f), 0.6f);
                c.LowPass(3600f);
                Explosion(c, 1.2f, 0.6f, 1f);
                Brass(c, 1.2f, N(50f), 1f, 0.45f);
                Brass(c, 1.2f, N(57f), 1f, 0.4f);
                Brass(c, 1.2f, N(62f), 1f, 0.35f);
                Brass(c, 1.2f, N(65f), 0.45f, 0.35f);
                Brass(c, 1.62f, N(66f), 0.58f, 0.38f);
                c.Reverb(0.16f, 0.75f, 0.55f);
            }, volume: 0.84f, priority: 10, maxVoices: 1, minInterval: 1f, rollOff: 9000f);

            Add("boss_phase", 1.3f, c =>
            {
                Explosion(c, 0f, 0.5f, 1f);
                c.Tone(Wave.Saw, 0.05f, 0.5f, Curve.Exp(900f, 120f), Env.Perc(0.01f, 0.12f), 0.35f);
                c.Tone(Wave.Saw, 0.5f, 0.7f, Curve.Exp(110f, 440f), Env.Swell(1.5f, 0.1f), 0.4f);
                c.LowPass(4200f);
                c.Tremolo(Curve.Exp(6f, 24f), 0.25f);
                Brass(c, 0.95f, N(62f), 0.3f, 0.4f);
                Brass(c, 0.95f, N(69f), 0.3f, 0.35f);
                c.Reverb(0.12f, 0.65f, 0.55f);
            }, volume: 0.84f, priority: 15, maxVoices: 1, minInterval: 0.5f, rollOff: 9000f);

            Add("boss_telegraph", 0.5f, c =>
            {
                float t = 0f, gap = 0.16f;
                for (int i = 0; i < 4; i++)
                {
                    c.Tone(Wave.Triangle, t, 0.07f, N(81f), Env.Trap(0.005f, 0.03f), 0.7f);
                    c.Tone(Wave.Sine, t, 0.07f, N(69f), Env.Trap(0.005f, 0.03f), 0.4f);
                    t += gap; gap *= 0.75f;
                }
            }, volume: 0.32f, priority: 40, maxVoices: 2, minInterval: 0.15f, rollOff: 7500f);

            Add("boss_defeated", 2.5f, c =>
            {
                // A chain of blasts resolving into a triumphant major chord.
                Explosion(c, 0f, 0.5f, 0.8f);
                Explosion(c, 0.22f, 0.4f, 0.7f);
                Explosion(c, 0.42f, 0.6f, 0.8f);
                Explosion(c, 0.7f, 1f, 1f);
                c.Drive(0.9f);
                Brass(c, 0.8f, N(48f), 1.6f, 0.4f);
                Brass(c, 0.8f, N(55f), 1.6f, 0.35f);
                Brass(c, 0.8f, N(64f), 1.6f, 0.35f);
                Brass(c, 0.8f, N(67f), 1.6f, 0.3f);
                Brass(c, 0.8f, N(72f), 1.6f, 0.3f);
                Arpeggio(c, 0.85f, 0.07f, 0.9f, 0.25f, 76f, 79f, 84f, 88f);
                c.Grains(1f, 1f, 24, 2000f, 5200f, 0.12f, 0.1f);
                c.Reverb(0.18f, 0.8f, 0.5f);
            }, volume: 0.84f, priority: 5, maxVoices: 1, minInterval: 1f, rollOff: 9500f);

            Add("module_destroyed", 0.85f, c =>
            {
                c.Modal(0f, 0.5f, 420f, MetalRatios, MetalGains, 0.09f, 0.4f, 0.6f, 0f, 0.001f);
                Explosion(c, 0.03f, 0.4f, 1f);
                c.Tone(Wave.Saw, 0f, 0.3f, Curve.Exp(600f, 90f), Env.Perc(0.003f, 0.07f), 0.3f);
                c.LowPass(5200f);
                c.Reverb(0.1f, 0.6f, 0.6f);
            }, volume: 0.76f, priority: 50, maxVoices: 2, minInterval: 0.1f, jitter: 0.04f, rollOff: 8500f);

            Add("hazard_warning", 0.62f, c =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float at = i * 0.3f;
                    c.Tone(Wave.Triangle, at, 0.2f, N(64f), Env.Trap(0.01f, 0.06f), 0.7f);
                    c.Tone(Wave.Sine, at, 0.2f, N(52f), Env.Trap(0.01f, 0.06f), 0.5f);
                    c.Tone(Wave.Triangle, at, 0.2f, N(69f), Env.Trap(0.01f, 0.06f), 0.3f);
                }
            }, volume: 0.74f, priority: 45, maxVoices: 1, minInterval: 0.4f, rollOff: 7000f);

            Add("hazard_active", 0.85f, c =>
            {
                c.Noise(Pink, 0f, 0.8f, FilterMode.BandPass, Curve.Exp(300f, 1800f), 1.2f, Env.Trap(0.08f, 0.4f), 0.8f, default, Lfo.Sine(14f, 0.4f));
                c.Tone(Wave.Saw, 0f, 0.8f, Curve.Exp(70f, 140f), Env.Trap(0.08f, 0.4f), 0.4f);
                c.LowPass(3200f);
                c.Tone(Wave.Sine, 0f, 0.5f, Curve.Exp(90f, 50f), Env.Perc(0.02f, 0.15f), 0.6f);
            }, volume: 0.64f, priority: 70, maxVoices: 2, minInterval: 0.15f, rollOff: 7500f);

            Add("laser_charge", 0.95f, c =>
            {
                c.Tone(Wave.Saw, 0f, 0.92f, Curve.Exp(180f, 1500f), Env.Swell(1.8f, 0.03f), 0.45f);
                c.Tone(Wave.Sine, 0f, 0.92f, Curve.Exp(360f, 3000f), Env.Swell(2.4f, 0.03f), 0.2f);
                c.LowPass(Curve.Exp(1500f, 6500f));
                c.Noise(White, 0f, 0.92f, FilterMode.BandPass, Curve.Exp(900f, 4500f), 2f, Env.Swell(2f, 0.03f), 0.2f);
                c.Tremolo(Curve.Exp(8f, 50f), 0.45f);
            }, volume: 0.28f, priority: 55, maxVoices: 2, minInterval: 0.1f, rollOff: 8500f);

            Add("laser_fire", 0.55f, c =>
            {
                c.Tone(Wave.Saw, 0f, 0.5f, Curve.Exp(1700f, 180f), Env.Perc(0.003f, 0.1f), 0.6f);
                c.Tone(Wave.Square, 0f, 0.4f, Curve.Exp(850f, 90f), Env.Perc(0.003f, 0.08f), 0.3f);
                c.LowPass(Curve.Exp(7000f, 1500f));
                c.Noise(White, 0f, 0.3f, FilterMode.BandPass, Curve.Exp(4500f, 1200f), 1f, Env.Perc(0.002f, 0.06f), 0.35f);
                c.Tone(Wave.Sine, 0f, 0.45f, Curve.Exp(140f, 50f), Env.Perc(0.004f, 0.11f), 0.7f);
            }, volume: 0.80f, priority: 50, maxVoices: 2, minInterval: 0.08f, jitter: 0.04f, rollOff: 8500f);
        }

        // ------------------------------------------------------------------ capybara voices

        /// <summary>
        /// A synthesised squeak: a gliding sine with a little second and third harmonic, a breath of
        /// noise and a rounded envelope. Capybaras really do chirp, whistle and purr.
        /// </summary>
        private static void Squeak(Canvas c, float at, float dur, float f0, float f1, float amp, float ease = 0.6f,
            float vibRate = 0f, float vibDepth = 0f)
        {
            Curve pitch = Curve.Pow(f0, f1, ease);
            Env env = Env.Trap(MathF.Min(0.03f, dur * 0.3f), dur * 0.55f);
            Lfo vib = Lfo.Sine(vibRate, vibDepth);
            c.Tone(Wave.Sine, at, dur, pitch, env, amp, vib);
            c.Tone(Wave.Sine, at, dur, pitch.Times(2f), env, amp * 0.28f, vib);
            c.Tone(Wave.Sine, at, dur, pitch.Times(3f), env, amp * 0.1f, vib);
            c.Noise(White, at, dur, FilterMode.BandPass, pitch.Times(2.5f), 3f, env, amp * 0.05f);
        }

        private static void RegisterVoices()
        {
            Add("capy_happy", 0.36f, c =>
            {
                Squeak(c, 0f, 0.13f, 900f, 1500f, 0.8f);
                Squeak(c, 0.17f, 0.18f, 1000f, 1850f, 0.9f, 0.5f);
            }, volume: 0.24f, bus: "voice", priority: 80, maxVoices: 2, minInterval: 0.3f, jitter: 0.06f, rollOff: 8000f);

            Add("capy_ouch", 0.24f, c =>
            {
                Squeak(c, 0f, 0.05f, 1100f, 1700f, 0.8f, 0.5f);
                Squeak(c, 0.045f, 0.18f, 1700f, 800f, 0.9f, 0.7f);
            }, volume: 0.26f, bus: "voice", priority: 40, maxVoices: 2, minInterval: 0.3f, jitter: 0.06f, rollOff: 8000f);

            Add("capy_determined", 0.42f, c =>
            {
                Squeak(c, 0f, 0.13f, 520f, 600f, 0.8f, 1f);
                Squeak(c, 0.18f, 0.22f, 640f, 860f, 0.95f, 0.4f, 9f, 0.25f);
            }, volume: 0.30f, bus: "voice", priority: 80, maxVoices: 2, minInterval: 0.3f, jitter: 0.05f, rollOff: 7500f);

            Add("capy_zen", 1f, c =>
            {
                // A contented hum with a slow purr in it.
                c.Tone(Wave.Sine, 0f, 0.95f, Curve.Pow(205f, 232f, 0.5f), Env.Trap(0.12f, 0.4f), 0.8f, Lfo.Sine(4.5f, 0.2f));
                c.Tone(Wave.Triangle, 0f, 0.95f, Curve.Pow(410f, 464f, 0.5f), Env.Trap(0.15f, 0.4f), 0.2f, Lfo.Sine(4.5f, 0.2f));
                c.Tone(Wave.Sine, 0f, 0.95f, Curve.Pow(615f, 696f, 0.5f), Env.Trap(0.2f, 0.4f), 0.08f);
                c.Tremolo(24f, 0.22f);
                c.Noise(Pink, 0f, 0.95f, FilterMode.BandPass, 700f, 1.5f, Env.Trap(0.15f, 0.4f), 0.05f);
            }, volume: 0.60f, bus: "voice", priority: 90, maxVoices: 1, minInterval: 0.5f, jitter: 0.04f, rollOff: 6000f);

            Add("capy_cheer", 0.62f, c =>
            {
                Squeak(c, 0f, 0.11f, 950f, 1400f, 0.75f);
                Squeak(c, 0.15f, 0.11f, 1100f, 1650f, 0.8f);
                Squeak(c, 0.3f, 0.3f, 1250f, 2050f, 0.95f, 0.35f, 11f, 0.3f);
            }, volume: 0.24f, bus: "voice", priority: 70, maxVoices: 2, minInterval: 0.4f, jitter: 0.06f, rollOff: 8000f);
        }

        // ------------------------------------------------------------------ interface

        private static void RegisterUi()
        {
            Add("ui_move", 0.045f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.04f, 660f, Env.Perc(0.004f, 0.01f), 1f);
                c.Tone(Wave.Triangle, 0f, 0.03f, 1320f, Env.Perc(0.004f, 0.006f), 0.12f);
            }, volume: 0.26f, bus: "ui", priority: 100, maxVoices: 2, minInterval: 0.03f, rollOff: 6000f);

            Add("ui_select", 0.14f, c =>
            {
                Blip(c, 0f, 0.07f, 660f, 680f, 0.8f, Wave.Triangle);
                Blip(c, 0.05f, 0.09f, 990f, 1010f, 0.9f, Wave.Triangle);
                c.LowPass(4000f);
                Bell(c, 0.05f, 1980f, 0.09f, 0.12f, 0.5f);
            }, volume: 0.30f, bus: "ui", priority: 90, maxVoices: 2, rollOff: 7500f);

            Add("ui_back", 0.14f, c =>
            {
                Blip(c, 0f, 0.07f, 660f, 640f, 0.9f, Wave.Triangle);
                Blip(c, 0.05f, 0.09f, 440f, 420f, 0.8f, Wave.Triangle);
                c.LowPass(3500f);
            }, volume: 0.40f, bus: "ui", priority: 90, maxVoices: 2, rollOff: 7000f);

            Add("ui_error", 0.24f, c =>
            {
                c.Tone(Wave.Triangle, 0f, 0.09f, 196f, Env.Trap(0.008f, 0.03f), 0.9f);
                c.Tone(Wave.Triangle, 0.12f, 0.11f, 185f, Env.Trap(0.008f, 0.05f), 0.9f);
                c.Tone(Wave.Sine, 0f, 0.09f, 392f, Env.Trap(0.008f, 0.03f), 0.4f);
                c.Tone(Wave.Sine, 0.12f, 0.11f, 370f, Env.Trap(0.008f, 0.05f), 0.4f);
            }, volume: 0.38f, bus: "ui", priority: 80, maxVoices: 1, minInterval: 0.1f, rollOff: 5000f);

            Add("ui_purchase", 0.55f, c =>
            {
                Bell(c, 0f, N(84f), 0.12f, 0.6f, 0.8f);
                Bell(c, 0.07f, N(88f), 0.14f, 0.6f, 0.8f);
                Bell(c, 0.14f, N(91f), 0.38f, 0.7f, 0.8f);
                Mallet(c, 0.14f, N(72f), 0.38f, 0.5f);
                c.Grains(0.14f, 0.25f, 8, 2500f, 5000f, 0.08f, 0.1f);
                c.Reverb(0.06f, 0.5f, 0.5f);
            }, volume: 0.36f, bus: "ui", priority: 60, maxVoices: 1, minInterval: 0.1f, rollOff: 9000f);

            Add("ui_unlock", 0.75f, c =>
            {
                c.Modal(0f, 0.08f, 900f, MetalRatios, MetalGains, 0.015f, 0.6f, 0.4f, 0f, 0.001f); // latch
                Arpeggio(c, 0.08f, 0.08f, 0.45f, 0.55f, 69f, 73f, 76f, 81f);
                Pad(c, 0.3f, N(69f), 0.42f, 0.25f, 0.08f, 0.25f);
                c.Reverb(0.1f, 0.6f, 0.5f);
            }, volume: 0.44f, bus: "ui", priority: 50, maxVoices: 1, minInterval: 0.2f, rollOff: 9000f);

            Add("ui_toggle", 0.06f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.055f, Curve.Exp(440f, 540f), Env.Perc(0.004f, 0.013f), 1f);
                c.Noise(White, 0f, 0.012f, FilterMode.BandPass, 1800f, 1.5f, Env.Perc(0.001f, 0.003f), 0.15f);
            }, volume: 0.36f, bus: "ui", priority: 100, maxVoices: 2, minInterval: 0.03f, rollOff: 6000f);

            Add("ui_slider", 0.035f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.032f, 880f, Env.Perc(0.004f, 0.007f), 1f);
            }, volume: 0.28f, bus: "ui", priority: 110, maxVoices: 2, minInterval: 0.04f, rollOff: 6000f);

            Add("ui_page", 0.2f, c =>
            {
                Whoosh(c, 0f, 0.19f, 900f, 2600f, 1f, 1.2f);
                c.Tone(Wave.Sine, 0f, 0.1f, Curve.Exp(500f, 700f), Env.Hann, 0.15f);
            }, volume: 0.24f, bus: "ui", priority: 100, maxVoices: 2, minInterval: 0.05f, rollOff: 7000f);

            Add("ui_start_mission", 1f, c =>
            {
                Whoosh(c, 0f, 0.45f, 400f, 3200f, 0.5f, 1.4f);
                c.Tone(Wave.Triangle, 0f, 0.4f, Curve.Exp(220f, 880f), Env.Swell(1.5f, 0.03f), 0.35f);
                Brass(c, 0.4f, N(60f), 0.5f, 0.4f);
                Brass(c, 0.4f, N(67f), 0.5f, 0.38f);
                Brass(c, 0.4f, N(72f), 0.5f, 0.36f);
                Bell(c, 0.4f, N(84f), 0.5f, 0.4f);
                Boom(c, 0.4f, 0.4f, 150f, 55f, 0.6f, 700f);
                c.Reverb(0.1f, 0.6f, 0.5f);
            }, volume: 0.62f, bus: "ui", priority: 30, maxVoices: 1, minInterval: 0.5f, rollOff: 9500f);
        }

        // ------------------------------------------------------------------ stingers

        /// <summary>One chord of a stinger: brass body with a bell doubling the top note.</summary>
        private static void StingerChord(Canvas c, float at, float dur, float amp, params float[] midi)
        {
            for (int i = 0; i < midi.Length; i++) Brass(c, at, N(midi[i]), dur, amp * (i == 0 ? 1f : 0.8f));
            Bell(c, at, N(midi[midi.Length - 1] + 12f), MathF.Min(dur, 0.8f), amp * 0.5f, 0.8f);
        }

        private static void RegisterStingers()
        {
            Add("stinger_victory", 3.1f, c =>
            {
                // C major fanfare: a rising arpeggio pick-up, then IV – V – I with a held, glittering final chord.
                Brass(c, 0f, N(60f), 0.14f, 0.5f);
                Brass(c, 0.14f, N(64f), 0.14f, 0.5f);
                Brass(c, 0.28f, N(67f), 0.14f, 0.5f);
                StingerChord(c, 0.42f, 0.42f, 0.4f, 53f, 60f, 65f, 69f);
                StingerChord(c, 0.86f, 0.42f, 0.4f, 55f, 62f, 67f, 71f);
                StingerChord(c, 1.3f, 1.7f, 0.45f, 48f, 55f, 64f, 67f, 72f);
                Arpeggio(c, 1.34f, 0.08f, 1.2f, 0.3f, 76f, 79f, 84f, 88f, 91f);
                Boom(c, 1.3f, 0.6f, 130f, 50f, 0.5f, 600f);
                c.Grains(1.5f, 1.2f, 30, 2200f, 5200f, 0.12f, 0.08f);
                c.Reverb(0.18f, 0.8f, 0.5f);
            }, volume: 0.84f, bus: "ui", priority: 5, maxVoices: 1, minInterval: 1f, rollOff: 9500f);

            Add("stinger_defeat", 2.6f, c =>
            {
                // Three soft steps down, then a turn upwards onto a warm major chord: "never mind, try again".
                Mallet(c, 0f, N(72f), 0.5f, 0.6f);
                Pad(c, 0f, N(60f), 0.5f, 0.2f, 0.05f, 0.2f);
                Mallet(c, 0.32f, N(69f), 0.5f, 0.6f);
                Pad(c, 0.32f, N(57f), 0.5f, 0.2f, 0.05f, 0.2f);
                Mallet(c, 0.64f, N(65f), 0.6f, 0.6f);
                Pad(c, 0.64f, N(53f), 0.6f, 0.2f, 0.05f, 0.2f);
                Mallet(c, 1.06f, N(67f), 1.4f, 0.65f);
                Bell(c, 1.06f, N(76f), 1.3f, 0.3f, 0.6f);
                Pad(c, 1.06f, N(48f), 1.45f, 0.3f, 0.15f, 0.8f);
                Pad(c, 1.06f, N(55f), 1.45f, 0.25f, 0.15f, 0.8f);
                Pad(c, 1.06f, N(64f), 1.45f, 0.22f, 0.2f, 0.8f);
                c.Reverb(0.16f, 0.75f, 0.55f);
            }, volume: 0.84f, bus: "ui", priority: 5, maxVoices: 1, minInterval: 1f, rollOff: 8500f);

            Add("stinger_title", 3.4f, c =>
            {
                // The game's signature: a calm bowl, a five-note rising call in F major, then "blast everything".
                Bowl(c, 0f, N(53f), 3f, 0.5f, 0.9f);
                float[] call = { 65f, 69f, 72f, 74f, 77f };
                float[] when = { 0.25f, 0.5f, 0.75f, 1f, 1.3f };
                for (int i = 0; i < call.Length; i++)
                {
                    Mallet(c, when[i], N(call[i]), 0.6f, 0.55f);
                    Bell(c, when[i], N(call[i] + 12f), 0.5f, 0.2f, 0.7f);
                }
                Whoosh(c, 1.2f, 0.5f, 500f, 3200f, 0.3f, 1.4f);
                Boom(c, 1.7f, 0.7f, 140f, 45f, 0.7f, 700f);
                StingerChord(c, 1.7f, 1.5f, 0.4f, 41f, 53f, 60f, 65f, 69f);
                Arpeggio(c, 1.75f, 0.07f, 1.1f, 0.25f, 77f, 81f, 84f, 89f);
                c.Grains(1.9f, 1f, 24, 2200f, 5200f, 0.12f, 0.07f);
                c.Reverb(0.18f, 0.8f, 0.5f);
            }, volume: 0.84f, bus: "ui", priority: 5, maxVoices: 1, minInterval: 1f, rollOff: 9500f);
        }
    }
}
