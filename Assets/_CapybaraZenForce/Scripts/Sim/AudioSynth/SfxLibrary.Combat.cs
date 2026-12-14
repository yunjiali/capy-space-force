using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    // Combat feedback, player state and the twelve aircraft special abilities.
    public static partial class SfxLibrary
    {
        /// <summary>Layered explosion: thump, noise burst, low rumble and a short room tail.</summary>
        private static void Explosion(Canvas c, float at, float size, float amp = 1f)
        {
            // size 0 = small pop, 1 = large blast
            float dur = 0.28f + 1.1f * size;
            Boom(c, at, dur, 190f - 70f * size, 46f - 10f * size, amp, 700f + 500f * (1f - size));
            c.Noise(White, at, dur * 0.5f, FilterMode.BandPass, Curve.Exp(2600f - 900f * size, 500f), 0.8f,
                Env.Perc(0.002f, dur / 9f), amp * 0.45f);
            if (size > 0.3f)
                c.Noise(Pink, at + 0.03f, dur, FilterMode.LowPass, Curve.Exp(420f, 90f), 0.8f, Env.Perc(0.03f, dur / 3.2f), amp * 0.6f * size);
            if (size > 0.6f)
                c.Crackle(at + 0.05f, dur * 0.7f, 28f, Curve.Exp(2400f, 900f), 3f, Env.Perc(0.01f, dur / 4f), amp * 0.35f);
        }

        private static void RegisterCombat()
        {
            Add("enemy_hit", 0.045f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.04f, Curve.Exp(640f, 400f), Env.Perc(0.003f, 0.01f), 1f);
                c.Noise(White, 0f, 0.02f, FilterMode.BandPass, 2300f, 1.4f, Env.Perc(0.001f, 0.005f), 0.35f);
            }, volume: 0.28f, priority: 230, maxVoices: 3, minInterval: 0.035f, jitter: 0.1f, rollOff: 6500f);

            Add("enemy_hit_armoured", 0.09f, c =>
            {
                c.Modal(0f, 0.085f, 1250f, MetalRatios, MetalGains, 0.016f, 0.6f, 1f, 0f, 0.0015f);
                c.Tone(Wave.Sine, 0f, 0.04f, Curve.Exp(420f, 260f), Env.Perc(0.002f, 0.01f), 0.5f);
            }, volume: 0.26f, priority: 225, maxVoices: 3, minInterval: 0.04f, jitter: 0.08f, rollOff: 7000f);

            Add("enemy_kill_small", 0.2f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.12f, Curve.Exp(520f, 140f), Env.Perc(0.003f, 0.03f), 1f);
                c.Noise(Pink, 0f, 0.16f, FilterMode.LowPass, Curve.Exp(3200f, 600f), 0.7f, Env.Perc(0.002f, 0.035f), 0.6f);
                c.Tone(Wave.Triangle, 0.01f, 0.08f, Curve.Exp(1100f, 500f), Env.Perc(0.002f, 0.015f), 0.25f);
            }, volume: 0.36f, priority: 190, maxVoices: 4, minInterval: 0.04f, jitter: 0.1f, rollOff: 7500f);

            Add("enemy_kill_medium", 0.4f, c =>
            {
                Explosion(c, 0f, 0.15f);
                c.Tone(Wave.Triangle, 0f, 0.12f, Curve.Exp(900f, 300f), Env.Perc(0.002f, 0.025f), 0.3f);
                c.Reverb(0.06f, 0.4f, 0.6f);
            }, volume: 0.52f, priority: 170, maxVoices: 3, minInterval: 0.05f, jitter: 0.08f, rollOff: 8000f);

            Add("enemy_kill_large", 0.8f, c =>
            {
                Explosion(c, 0f, 0.45f);
                c.Modal(0.02f, 0.3f, 700f, MetalRatios, MetalGains, 0.05f, 0.5f, 0.25f); // armour giving way
                c.Reverb(0.1f, 0.5f, 0.6f);
            }, volume: 0.66f, priority: 120, maxVoices: 2, minInterval: 0.08f, jitter: 0.06f, rollOff: 8500f);

            Add("explosion_small", 0.4f, c => { Explosion(c, 0f, 0.1f); c.Reverb(0.05f, 0.4f, 0.6f); },
                volume: 0.44f, priority: 180, maxVoices: 4, minInterval: 0.05f, jitter: 0.1f, rollOff: 8000f);

            Add("explosion_medium", 0.9f, c => { Explosion(c, 0f, 0.5f); c.Reverb(0.1f, 0.55f, 0.6f); },
                volume: 0.54f, priority: 130, maxVoices: 3, minInterval: 0.07f, jitter: 0.08f, rollOff: 8500f);

            Add("explosion_large", 1.8f, c =>
            {
                Explosion(c, 0f, 1f);
                Explosion(c, 0.16f, 0.5f, 0.5f);
                c.Tone(Wave.Sine, 0f, 0.9f, Curve.Exp(70f, 32f), Env.Perc(0.01f, 0.3f), 0.8f);
                c.Drive(0.9f);
                c.Reverb(0.16f, 0.7f, 0.6f);
            }, volume: 0.84f, priority: 60, maxVoices: 2, minInterval: 0.12f, jitter: 0.05f, rollOff: 9000f);

            Add("chain_lightning", 0.42f, c =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float at = i * 0.07f;
                    float f = 1700f - i * 230f + c.Rng.Range(-80f, 80f);
                    c.Tone(Wave.Saw, at, 0.06f, Curve.Exp(f, f * 0.45f), Env.Perc(0.002f, 0.014f), 0.5f);
                    c.Noise(White, at, 0.05f, FilterMode.BandPass, f * 1.6f, 2.5f, Env.Perc(0.001f, 0.012f), 0.5f);
                }
                c.LowPass(5200f);
                c.Crackle(0f, 0.38f, 70f, 2800f, 4f, Env.Perc(0.002f, 0.14f), 0.5f);
            }, volume: 0.38f, priority: 150, maxVoices: 3, minInterval: 0.08f, jitter: 0.08f, rollOff: 8500f);

            Add("freeze", 0.55f, c =>
            {
                c.Grains(0f, 0.36f, 26, 1500f, 5200f, 0.07f, 0.5f, 1.04f, true); // crystals growing upwards
                c.Noise(White, 0f, 0.4f, FilterMode.BandPass, Curve.Exp(1800f, 5000f), 2f, Env.Swell(1.5f, 0.06f), 0.2f);
                c.Modal(0.34f, 0.2f, 2093f, GlassRatios, GlassGains, 0.04f, 0.4f, 0.6f);
                c.Tone(Wave.Sine, 0f, 0.4f, Curve.Exp(520f, 260f), Env.Trap(0.02f, 0.2f), 0.25f);
            }, volume: 0.26f, priority: 140, maxVoices: 3, minInterval: 0.08f, jitter: 0.05f, rollOff: 9000f);

            Add("shatter", 0.5f, c =>
            {
                c.Noise(White, 0f, 0.12f, FilterMode.HighPass, 2200f, 0.8f, Env.Perc(0.001f, 0.022f), 0.6f);
                c.Grains(0f, 0.22f, 30, 1700f, 6200f, 0.11f, 0.55f, 0.97f);
                c.Modal(0f, 0.3f, 1320f, GlassRatios, GlassGains, 0.05f, 0.3f, 0.5f, 0f, 0.001f);
                c.Tone(Wave.Sine, 0f, 0.1f, Curve.Exp(300f, 120f), Env.Perc(0.002f, 0.025f), 0.4f);
            }, volume: 0.32f, priority: 140, maxVoices: 3, minInterval: 0.06f, jitter: 0.08f, rollOff: 9000f);

            Add("steam_burst", 0.6f, c =>
            {
                c.Noise(White, 0f, 0.55f, FilterMode.BandPass, Curve.Exp(3600f, 1100f), 0.9f, Env.Perc(0.012f, 0.14f), 1f);
                c.Noise(Pink, 0f, 0.4f, FilterMode.LowPass, 700f, 0.7f, Env.Perc(0.01f, 0.1f), 0.4f);
            }, volume: 0.44f, priority: 160, maxVoices: 3, minInterval: 0.08f, jitter: 0.08f, rollOff: 8000f);

            Add("bullet_purify", 0.45f, c =>
            {
                Arpeggio(c, 0f, 0.05f, 0.26f, 0.5f, 79f, 83f, 86f, 91f); // G major, climbing
                c.Grains(0.05f, 0.25f, 10, 2400f, 5000f, 0.08f, 0.15f);
                Whoosh(c, 0f, 0.3f, 900f, 3000f, 0.15f, 2f);
                c.Reverb(0.08f, 0.5f, 0.5f);
            }, volume: 0.26f, priority: 150, maxVoices: 3, minInterval: 0.08f, jitter: 0.03f, rollOff: 9000f);

            Add("bullet_reverse", 0.4f, c =>
            {
                // A reversed chime that swells into a snap, like time folding back on itself.
                Canvas r = c.Sub();
                Chime(r, 0.1f, 990f, 0.28f, 0.6f, 2f);
                r.Tone(Wave.Triangle, 0.1f, 0.28f, Curve.Exp(1320f, 440f), Env.Perc(0.003f, 0.07f), 0.4f);
                r.Reverse();
                c.Add(r);
                Blip(c, 0.29f, 0.09f, 520f, 1040f, 0.7f);
                c.Noise(White, 0.29f, 0.04f, FilterMode.BandPass, 2600f, 1.5f, Env.Perc(0.001f, 0.01f), 0.3f);
            }, volume: 0.36f, priority: 150, maxVoices: 3, minInterval: 0.08f, jitter: 0.04f, rollOff: 8500f);

            Add("graze", 0.05f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.045f, 1760f, Env.Perc(0.004f, 0.01f), 1f);
                c.Tone(Wave.Sine, 0f, 0.03f, 2640f, Env.Perc(0.004f, 0.006f), 0.25f);
            }, volume: 0.20f, priority: 235, maxVoices: 2, minInterval: 0.05f, jitter: 0.06f, rollOff: 6500f);

            Add("combo_milestone", 0.55f, c =>
            {
                Arpeggio(c, 0f, 0.07f, 0.36f, 0.6f, 76f, 80f, 83f); // E major triad
                Chime(c, 0.14f, N(88f), 0.36f, 0.3f, 1.2f);
                c.Reverb(0.08f, 0.5f, 0.5f);
            }, volume: 0.46f, priority: 110, maxVoices: 2, minInterval: 0.2f, rollOff: 9500f);
        }

        // ------------------------------------------------------------------ player

        private static void RegisterPlayer()
        {
            Add("player_hit", 0.32f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.28f, Curve.Exp(320f, 100f), Env.Perc(0.003f, 0.07f), 1f);
                c.Tone(Wave.Square, 0f, 0.12f, Curve.Exp(640f, 200f), Env.Perc(0.002f, 0.03f), 0.25f);
                c.Noise(Pink, 0f, 0.14f, FilterMode.LowPass, Curve.Exp(2800f, 500f), 0.7f, Env.Perc(0.002f, 0.03f), 0.6f);
                c.LowPass(4500f);
            }, volume: 0.84f, priority: 20, maxVoices: 2, minInterval: 0.1f, rollOff: 7500f);

            Add("player_down", 1.3f, c =>
            {
                // Three falling notes and a soft landing: sad, but a cartoon tumble rather than a tragedy.
                Blip(c, 0f, 0.28f, N(72f), N(71f), 0.7f, Wave.Triangle);
                Blip(c, 0.2f, 0.28f, N(69f), N(68f), 0.7f, Wave.Triangle);
                Blip(c, 0.4f, 0.5f, N(65f), N(60f), 0.7f, Wave.Triangle);
                c.Tone(Wave.Sine, 0.4f, 0.6f, Curve.Exp(N(53f), N(41f)), Env.Perc(0.01f, 0.18f), 0.6f);
                Boom(c, 0.82f, 0.4f, 120f, 45f, 0.6f, 500f);
                c.Reverb(0.12f, 0.6f, 0.6f);
            }, volume: 0.84f, priority: 10, maxVoices: 2, rollOff: 8000f);

            Add("player_revived", 1.1f, c =>
            {
                Arpeggio(c, 0f, 0.09f, 0.5f, 0.55f, 60f, 64f, 67f, 72f, 76f);
                Pad(c, 0.2f, N(60f), 0.8f, 0.3f, 0.2f, 0.3f);
                Pad(c, 0.2f, N(67f), 0.8f, 0.22f, 0.2f, 0.3f);
                Whoosh(c, 0f, 0.5f, 500f, 3000f, 0.2f, 1.5f);
                c.Grains(0.4f, 0.4f, 12, 2000f, 5000f, 0.1f, 0.15f);
                c.Reverb(0.14f, 0.65f, 0.5f);
            }, volume: 0.64f, priority: 15, maxVoices: 2, rollOff: 9500f);

            Add("shield_break", 0.55f, c =>
            {
                c.Modal(0f, 0.4f, 880f, GlassRatios, GlassGains, 0.07f, 0.4f, 0.8f, 0f, 0.001f);
                c.Noise(White, 0f, 0.1f, FilterMode.HighPass, 1800f, 0.8f, Env.Perc(0.001f, 0.02f), 0.5f);
                c.Tone(Wave.Saw, 0f, 0.4f, Curve.Exp(700f, 110f), Env.Perc(0.004f, 0.09f), 0.45f);
                c.LowPass(6000f);
                c.Grains(0.02f, 0.25f, 14, 1500f, 4800f, 0.1f, 0.3f, 0.95f);
            }, volume: 0.54f, priority: 30, maxVoices: 2, minInterval: 0.1f, rollOff: 9000f);

            Add("shield_regen", 0.65f, c =>
            {
                c.Tone(Wave.Sine, 0f, 0.45f, Curve.Exp(260f, 780f), Env.Swell(1.5f, 0.08f), 0.5f, Lfo.Sine(12f, 0.2f));
                c.Tone(Wave.Triangle, 0f, 0.45f, Curve.Exp(390f, 1170f), Env.Swell(2f, 0.08f), 0.2f);
                Bell(c, 0.42f, N(84f), 0.22f, 0.55f, 0.8f);
                c.Chorus(1.2f, 2.5f, 0.35f);
            }, volume: 0.30f, priority: 60, maxVoices: 2, minInterval: 0.2f, rollOff: 9000f);

            Add("heal", 0.65f, c =>
            {
                Bell(c, 0f, N(76f), 0.4f, 0.6f, 0.7f);
                Bell(c, 0.14f, N(81f), 0.48f, 0.6f, 0.7f);
                Pad(c, 0f, N(64f), 0.55f, 0.3f, 0.1f, 0.25f);
                c.Grains(0.1f, 0.3f, 8, 2200f, 4500f, 0.1f, 0.12f);
                c.Reverb(0.1f, 0.55f, 0.5f);
            }, volume: 0.42f, priority: 60, maxVoices: 2, minInterval: 0.15f, rollOff: 9000f);

            Add("chilled", 0.55f, c =>
            {
                c.Tone(Wave.Triangle, 0f, 0.5f, Curve.Exp(880f, 330f), Env.Trap(0.01f, 0.3f), 0.5f, Lfo.Sine(7f, 0.3f));
                c.Grains(0f, 0.3f, 14, 2000f, 5200f, 0.09f, 0.35f, 0.93f);
                c.Noise(White, 0f, 0.45f, FilterMode.BandPass, Curve.Exp(4200f, 1500f), 1.5f, Env.Perc(0.02f, 0.12f), 0.25f);
            }, volume: 0.38f, priority: 60, maxVoices: 2, minInterval: 0.2f, rollOff: 8500f);

            Add("special_ready", 0.55f, c =>
            {
                Bell(c, 0f, N(79f), 0.25f, 0.6f);
                Bell(c, 0.1f, N(86f), 0.42f, 0.7f);
                Chime(c, 0.1f, N(91f), 0.4f, 0.25f, 1.3f);
                Whoosh(c, 0f, 0.2f, 1200f, 3500f, 0.12f, 2f);
                c.Reverb(0.08f, 0.5f, 0.5f);
            }, volume: 0.38f, priority: 50, maxVoices: 2, minInterval: 0.3f, rollOff: 9500f);
        }

        // ------------------------------------------------------------------ aircraft specials

        private static void RegisterSpecials()
        {
            Add("special_orange_burst", 1.2f, c =>
            {
                // Wind-up, then a juicy pop that sprays outwards with a bright major stab.
                Whoosh(c, 0f, 0.3f, 400f, 2400f, 0.5f, 1.6f);
                c.Tone(Wave.Sine, 0f, 0.3f, Curve.Exp(200f, 800f), Env.Swell(2f, 0.02f), 0.4f);
                Boom(c, 0.3f, 0.5f, 260f, 60f, 1f, 900f);
                c.Noise(White, 0.3f, 0.6f, FilterMode.BandPass, Curve.Exp(4200f, 900f), 0.9f, Env.Perc(0.004f, 0.14f), 0.5f);
                Brass(c, 0.3f, N(62f), 0.6f, 0.4f);
                Brass(c, 0.3f, N(66f), 0.6f, 0.32f);
                Brass(c, 0.3f, N(69f), 0.6f, 0.32f);
                c.Grains(0.32f, 0.5f, 22, 700f, 2600f, 0.09f, 0.3f, 0.7f); // droplets
                c.Reverb(0.1f, 0.55f, 0.5f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9500f);

            Add("special_bamboo_storm", 1.4f, c =>
            {
                // A flurry of hollow knocks that speeds up, carried on a gust.
                float t = 0f, gap = 0.13f;
                for (int i = 0; i < 18 && t < 1.15f; i++)
                {
                    float f = 380f + 60f * (i % 5) + c.Rng.Range(-20f, 20f);
                    c.Modal(t, 0.12f, f, WoodRatios, WoodGains, 0.02f, 0.8f, 0.6f + 0.02f * i, 0f, 0.0015f);
                    c.Noise(White, t, 0.02f, FilterMode.BandPass, 1800f, 1.5f, Env.Perc(0.001f, 0.004f), 0.2f);
                    t += gap;
                    gap = MathF.Max(0.04f, gap * 0.88f);
                }
                Whoosh(c, 0f, 1.3f, 500f, 1800f, 0.45f, 1.2f);
                c.Tone(Wave.Triangle, 0f, 1.2f, Curve.Exp(196f, 392f), Env.Swell(1.5f, 0.1f), 0.2f);
                c.Reverb(0.1f, 0.5f, 0.5f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9000f);

            Add("special_carpet_bomb", 1.9f, c =>
            {
                // Whistling descent followed by a rolling line of four blasts.
                c.Tone(Wave.Sine, 0f, 0.6f, Curve.Exp(1500f, 500f), Env.Trap(0.03f, 0.1f), 0.4f, Lfo.Sine(14f, 0.2f));
                c.Tone(Wave.Sine, 0.08f, 0.55f, Curve.Exp(1300f, 430f), Env.Trap(0.03f, 0.1f), 0.3f, Lfo.Sine(16f, 0.2f));
                for (int i = 0; i < 4; i++) Explosion(c, 0.6f + i * 0.2f, 0.3f + 0.12f * i, 0.8f + 0.06f * i);
                c.Drive(0.9f);
                c.Reverb(0.14f, 0.65f, 0.6f);
            }, volume: 0.70f, priority: 35, maxVoices: 2, rollOff: 9000f);

            Add("special_bubble_dome", 1.5f, c =>
            {
                // A foam of rising bloops that closes into a soft, humming dome.
                for (int i = 0; i < 16; i++)
                {
                    float at = 0.05f * i + c.Rng.Range(0f, 0.02f);
                    float f = 260f + 55f * i;
                    c.Tone(Wave.Sine, at, 0.09f, Curve.Pow(f, f * 2.2f, 0.6f), Env.Perc(0.006f, 0.022f), 0.5f);
                }
                Pad(c, 0.6f, N(60f), 0.85f, 0.4f, 0.25f, 0.4f);
                Pad(c, 0.6f, N(67f), 0.85f, 0.3f, 0.25f, 0.4f);
                Pad(c, 0.6f, N(76f), 0.85f, 0.22f, 0.25f, 0.4f);
                c.Noise(Pink, 0.5f, 0.9f, FilterMode.BandPass, 1200f, 2f, Env.Hann, 0.15f, Lfo.Sine(3f, 0.5f));
                c.Chorus(0.9f, 4f, 0.5f);
                c.Reverb(0.12f, 0.6f, 0.5f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9000f);

            Add("special_thunder_overload", 1.7f, c =>
            {
                // Rising electric whine, a crack, then rolling thunder.
                c.Tone(Wave.Saw, 0f, 0.5f, Curve.Exp(160f, 1300f), Env.Swell(2f, 0.02f), 0.4f);
                c.Tremolo(Curve.Exp(10f, 45f), 0.5f);
                c.LowPass(5000f);
                c.Crackle(0f, 0.5f, 60f, Curve.Exp(1500f, 4200f), 4f, Env.Swell(1.5f, 0.02f), 0.5f);
                c.Noise(White, 0.5f, 0.25f, FilterMode.BandPass, Curve.Exp(5000f, 1200f), 0.7f, Env.Perc(0.001f, 0.045f), 1f); // crack
                Boom(c, 0.5f, 1.1f, 150f, 36f, 1f, 600f);
                c.Noise(Pink, 0.55f, 1.1f, FilterMode.LowPass, Curve.Exp(500f, 110f), 0.8f, Env.Perc(0.04f, 0.32f), 0.8f,
                    default, Lfo.Sine(7f, 0.5f));
                c.Crackle(0.55f, 0.8f, 30f, 2600f, 4f, Env.Perc(0.01f, 0.25f), 0.4f);
                c.Reverb(0.16f, 0.7f, 0.6f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9000f);

            Add("special_rainbow_dash", 1.1f, c =>
            {
                // Seven quick colours up the scale, then the rush of the dash itself.
                float[] scale = { 60f, 62f, 64f, 67f, 69f, 72f, 76f };
                for (int i = 0; i < scale.Length; i++)
                {
                    Chime(c, i * 0.045f, N(scale[i] + 12f), 0.3f, 0.45f, 1.4f);
                    Blip(c, i * 0.045f, 0.1f, N(scale[i]), N(scale[i] + 12f), 0.3f, Wave.Triangle);
                }
                Whoosh(c, 0.25f, 0.75f, 600f, 3600f, 0.7f, 1.3f);
                c.Tone(Wave.Sine, 0.25f, 0.6f, Curve.Exp(400f, 1600f), Env.Hann, 0.25f);
                c.Echo(0.09f, 0.3f, 0.25f);
            }, volume: 0.70f, priority: 35, maxVoices: 2, rollOff: 9500f);

            Add("special_absolute_zero", 1.8f, c =>
            {
                // Everything slows and sinks, then locks into a still, glittering chord.
                c.Tone(Wave.Triangle, 0f, 0.8f, Curve.Exp(900f, 110f), Env.Trap(0.02f, 0.2f), 0.5f);
                c.Noise(White, 0f, 0.9f, FilterMode.BandPass, Curve.Exp(5000f, 700f), 1.4f, Env.Trap(0.05f, 0.3f), 0.4f);
                c.Tone(Wave.Sine, 0f, 0.9f, Curve.Exp(160f, 45f), Env.Trap(0.03f, 0.3f), 0.6f);
                c.Modal(0.75f, 1f, N(81f), GlassRatios, GlassGains, 0.25f, 0.3f, 0.5f);
                c.Modal(0.78f, 0.95f, N(88f), GlassRatios, GlassGains, 0.22f, 0.3f, 0.35f);
                c.Modal(0.81f, 0.9f, N(93f), GlassRatios, GlassGains, 0.2f, 0.3f, 0.25f);
                c.Grains(0.75f, 0.7f, 30, 2200f, 6000f, 0.12f, 0.25f);
                c.Reverb(0.18f, 0.75f, 0.4f);
            }, volume: 0.64f, priority: 35, maxVoices: 2, rollOff: 9500f);

            Add("special_phoenix_ascension", 1.9f, c =>
            {
                // Fire gathering, a heroic rising fifth, and a flare at the top.
                c.Noise(Pink, 0f, 1.5f, FilterMode.LowPass, Curve.Exp(500f, 3200f), 0.8f, Env.Swell(1.6f, 0.3f), 0.8f,
                    default, Lfo.Sine(12f, 0.4f));
                c.Tone(Wave.Saw, 0f, 1.2f, Curve.Exp(98f, 392f), Env.Swell(1.5f, 0.1f), 0.3f);
                c.LowPass(4200f);
                Brass(c, 0.5f, N(62f), 0.35f, 0.4f);
                Brass(c, 0.8f, N(69f), 0.35f, 0.45f);
                Brass(c, 1.1f, N(74f), 0.75f, 0.5f);
                Brass(c, 1.1f, N(66f), 0.75f, 0.3f);
                c.Noise(White, 1.1f, 0.6f, FilterMode.BandPass, Curve.Exp(5000f, 1500f), 0.8f, Env.Perc(0.01f, 0.14f), 0.35f);
                c.Crackle(0.2f, 1.5f, 24f, 3200f, 4f, Env.Trap(0.3f, 0.5f), 0.3f);
                c.Reverb(0.14f, 0.7f, 0.5f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9500f);

            Add("special_singularity", 2f, c =>
            {
                // Sound being pulled inwards faster and faster, a held breath, then a deep implosion.
                c.Tone(Wave.Sine, 0f, 1.1f, Curve.Exp(700f, 60f), Env.Swell(1.2f, 0.03f), 0.6f);
                c.Fm(0f, 1.1f, Curve.Exp(350f, 45f), 1.5f, Curve.Lin(1f, 4f), Env.Swell(1.5f, 0.03f), 0.45f);
                c.Noise(Pink, 0f, 1.1f, FilterMode.BandPass, Curve.Exp(3000f, 200f), 2.5f, Env.Swell(1.5f, 0.03f), 0.9f);
                c.Tremolo(Curve.Exp(5f, 38f), 0.6f);
                Boom(c, 1.18f, 0.8f, 110f, 28f, 1.2f, 400f);
                c.Tone(Wave.Sine, 1.18f, 0.8f, Curve.Exp(55f, 30f), Env.Perc(0.01f, 0.25f), 0.9f);
                c.Noise(White, 1.18f, 0.4f, FilterMode.BandPass, Curve.Exp(400f, 3000f), 1.2f, Env.Perc(0.01f, 0.1f), 0.5f);
                c.Tone(Wave.Triangle, 1.18f, 0.6f, Curve.Exp(330f, 110f), Env.Perc(0.01f, 0.16f), 0.3f);
                c.Reverb(0.16f, 0.75f, 0.7f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 8500f);

            Add("special_emerald_sanctuary", 2f, c =>
            {
                // A harp-like strum opening into a lush, sheltering chord with birdsong-like twinkles.
                float[] strum = { 50f, 57f, 62f, 66f, 69f, 74f, 76f };
                for (int i = 0; i < strum.Length; i++) Mallet(c, i * 0.055f, N(strum[i]), 0.9f, 0.4f);
                Pad(c, 0.3f, N(50f), 1.6f, 0.4f, 0.4f, 0.6f);
                Pad(c, 0.3f, N(57f), 1.6f, 0.3f, 0.4f, 0.6f);
                Pad(c, 0.3f, N(66f), 1.6f, 0.25f, 0.4f, 0.6f);
                Pad(c, 0.3f, N(76f), 1.6f, 0.18f, 0.5f, 0.6f);
                for (int i = 0; i < 5; i++)
                {
                    float at = 0.7f + i * 0.2f + c.Rng.Range(0f, 0.05f);
                    float f = c.Rng.Range(2000f, 3200f);
                    c.Tone(Wave.Sine, at, 0.07f, Curve.Exp(f, f * 1.35f), Env.Hann, 0.1f);
                }
                c.Chorus(0.6f, 4f, 0.5f);
                c.Reverb(0.2f, 0.8f, 0.45f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9500f);

            Add("special_dreamscape", 2.2f, c =>
            {
                // Detuned music-box notes drifting down a pentatonic scale into long echoes.
                float[] notes = { 88f, 86f, 83f, 81f, 78f, 76f, 81f };
                for (int i = 0; i < notes.Length; i++)
                {
                    float at = i * 0.16f;
                    Chime(c, at, N(notes[i]), 0.7f, 0.45f, 1.5f);
                    c.Tone(Wave.Sine, at, 0.6f, N(notes[i] - 12f) * 1.006f, Env.Perc(0.01f, 0.16f), 0.25f, Lfo.Sine(3f, 0.25f));
                }
                Pad(c, 0f, N(57f), 2f, 0.3f, 0.6f, 0.8f);
                Pad(c, 0f, N(64f), 2f, 0.25f, 0.7f, 0.8f);
                Whoosh(c, 0f, 2f, 700f, 1600f, 0.12f, 1.5f);
                c.Echo(0.24f, 0.45f, 0.4f, 2600f);
                c.Reverb(0.2f, 0.8f, 0.5f);
            }, volume: 0.80f, priority: 35, maxVoices: 2, rollOff: 9000f);

            Add("special_solar_dominion", 2f, c =>
            {
                // A sunrise: a broad brass chord swelling open beneath a shimmer of light.
                float[] chord = { 48f, 55f, 60f, 64f, 67f, 72f };
                for (int i = 0; i < chord.Length; i++)
                {
                    c.Fm(0f, 1.9f, N(chord[i]), 1f, Curve.Pow(0.4f, 2.6f, 1.5f), Env.Adsr(0.5f, 0.3f, 0.85f, 0.5f), 0.3f, Lfo.Sine(5f, 0.08f));
                    c.Tone(Wave.Saw, 0f, 1.9f, N(chord[i]) * 1.003f, Env.Adsr(0.7f, 0.3f, 0.8f, 0.5f), 0.1f);
                }
                c.LowPass(Curve.Exp(900f, 6000f));
                c.Tone(Wave.Sine, 0f, 1.9f, N(36f), Env.Adsr(0.3f, 0.3f, 0.8f, 0.6f), 0.5f);
                Boom(c, 0.9f, 0.7f, 140f, 40f, 0.6f, 700f);
                c.Noise(White, 0.3f, 1.5f, FilterMode.BandPass, Curve.Exp(1500f, 5200f), 1.2f, Env.Hann, 0.18f, default, Lfo.Sine(9f, 0.5f));
                c.Grains(0.8f, 1f, 24, 2000f, 5200f, 0.12f, 0.14f);
                c.Reverb(0.16f, 0.8f, 0.5f);
            }, volume: 0.84f, priority: 35, maxVoices: 2, rollOff: 9500f);
        }
    }
}
