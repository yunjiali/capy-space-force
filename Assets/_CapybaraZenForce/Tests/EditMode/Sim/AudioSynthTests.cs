using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using CapybaraZenForce.Sim.AudioSynth;

namespace CapybaraZenForce.Tests
{
    /// <summary>
    /// Objective checks on the procedural audio: every sound effect and music track is rendered and
    /// measured (level, length, spectrum, seams, determinism, speed, allocations). These tests can
    /// prove that nothing is silent, clipped, harsh, clicky or non-deterministic; they cannot prove
    /// that anything sounds pleasant. That still needs a pair of ears.
    /// </summary>
    public class AudioSynthTests
    {
        private const int Rate = 44100;

        // ------------------------------------------------------------------ the contract

        private static readonly string[] BeamNames =
        {
            "solar_lance", "arc_lightning", "mystic_void", "frost_ray", "verdant_pulse", "phoenix_inferno", "prism_needle", "zen_nova"
        };

        private static readonly string[] SpecialIds =
        {
            "special_orange_burst", "special_bamboo_storm", "special_carpet_bomb", "special_bubble_dome", "special_thunder_overload",
            "special_rainbow_dash", "special_absolute_zero", "special_phoenix_ascension", "special_singularity",
            "special_emerald_sanctuary", "special_dreamscape", "special_solar_dominion"
        };

        private static readonly string[] ShotIds =
        {
            "shot_orange_vulcan", "shot_bamboo_burst", "shot_coconut_mortar", "shot_bubble_blaster", "shot_star_seeker"
        };

        private static readonly string[] OtherIds =
        {
            // secondary weapons
            "sec_homing_missiles", "sec_orbiting_blades", "sec_star_bombs", "sec_orange_shield", "sec_thunder_satellites",
            "sec_companion_drones", "sec_frost_mines", "sec_gravity_orbs",
            // combat
            "enemy_hit", "enemy_hit_armoured", "enemy_kill_small", "enemy_kill_medium", "enemy_kill_large",
            "explosion_small", "explosion_medium", "explosion_large", "chain_lightning", "freeze", "shatter", "steam_burst",
            "bullet_purify", "bullet_reverse", "graze", "combo_milestone",
            // player
            "player_hit", "player_down", "player_revived", "shield_break", "shield_regen", "heal", "chilled", "special_ready",
            // Zen Mode
            "zen_ready", "zen_activate", "zen_end", "zen_ambience_loop",
            // pickups
            "pickup_xp", "pickup_xp_big", "pickup_coin", "pickup_heart", "pickup_shield", "pickup_zen_orange", "pickup_magnet",
            "pickup_animal", "pickup_energy", "pickup_bomb", "pickup_sweet", "pickup_fragment",
            // progression
            "level_up", "upgrade_chosen", "upgrade_reroll", "synergy_discovered", "weapon_evolved", "objective_complete", "checkpoint",
            // bosses and hazards
            "boss_warning", "boss_intro", "boss_phase", "boss_telegraph", "boss_defeated", "module_destroyed",
            "hazard_warning", "hazard_active", "laser_charge", "laser_fire",
            // capybara voices
            "capy_happy", "capy_ouch", "capy_determined", "capy_zen", "capy_cheer",
            // user interface
            "ui_move", "ui_select", "ui_back", "ui_error", "ui_purchase", "ui_unlock", "ui_toggle", "ui_slider", "ui_page", "ui_start_mission",
            // stingers
            "stinger_victory", "stinger_defeat", "stinger_title"
        };

        private static readonly string[] RequiredTracks =
        {
            "menu", "hangar", "orange_island", "emerald_amazon", "candy_cosmos", "ocean_of_dreams", "frost_kingdom", "volcano_realm",
            "sky_temple", "cyber_city", "asteroid_frontier", "gravity_galaxy", "dream_wonderland", "nightmare_citadel",
            "boss", "boss_final", "survival", "boss_rush", "results"
        };

        private static readonly string[] RequiredSfx = BuildRequired();

        private static string[] BuildRequired()
        {
            List<string> ids = new List<string>(ShotIds);
            foreach (string beam in BeamNames)
            {
                ids.Add("beam_" + beam + "_charge");
                ids.Add("beam_" + beam + "_loop");
                ids.Add("beam_" + beam + "_end");
            }
            ids.AddRange(SpecialIds);
            ids.AddRange(OtherIds);
            return ids.ToArray();
        }

        // ------------------------------------------------------------------ shared renders

        private static readonly Dictionary<string, float[]> SfxCache = new Dictionary<string, float[]>();
        private static readonly Dictionary<string, float[]> MusicCache = new Dictionary<string, float[]>();

        private static float[] Sfx(string id)
        {
            lock (SfxCache)
            {
                if (!SfxCache.TryGetValue(id, out float[] samples))
                {
                    samples = SfxLibrary.Render(id, Rate);
                    SfxCache[id] = samples;
                }
                return samples;
            }
        }

        /// <summary>Renders interleaved stereo from a fresh engine.</summary>
        private static float[] RenderMusic(string track, float seconds, float intensity, float zen, int chunk = 1024)
        {
            MusicEngine engine = new MusicEngine(Rate) { Intensity = intensity, ZenBlend = zen };
            engine.Play(track, 0f);
            return Pull(engine, seconds, chunk);
        }

        private static float[] Pull(MusicEngine engine, float seconds, int chunk = 1024)
        {
            int frames = (int)(seconds * Rate);
            float[] stereo = new float[frames * 2];
            for (int done = 0; done < frames; done += chunk)
                engine.Read(stereo, done * 2, Math.Min(chunk, frames - done), 2);
            return stereo;
        }

        /// <summary>Ten seconds of a track at a middling intensity, rendered once and shared between tests.</summary>
        private static float[] Music(string track)
        {
            lock (MusicCache)
            {
                if (!MusicCache.TryGetValue(track, out float[] stereo))
                {
                    stereo = RenderMusic(track, 10f, 0.7f, 0f);
                    MusicCache[track] = stereo;
                }
                return stereo;
            }
        }

        private static float[] Mono(float[] stereo)
        {
            float[] mono = new float[stereo.Length / 2];
            for (int i = 0; i < mono.Length; i++) mono[i] = (stereo[2 * i] + stereo[2 * i + 1]) * 0.5f;
            return mono;
        }

        private static bool AllFinite(float[] samples)
        {
            for (int i = 0; i < samples.Length; i++)
                if (float.IsNaN(samples[i]) || float.IsInfinity(samples[i])) return false;
            return true;
        }

        /// <summary>Largest jump between neighbouring frames of an interleaved buffer (any channel).</summary>
        private static float MaxStep(float[] interleaved, int channels, int fromFrame = 1, int toFrame = int.MaxValue)
        {
            int frames = interleaved.Length / channels;
            if (toFrame > frames) toFrame = frames;
            if (fromFrame < 1) fromFrame = 1;
            float max = 0f;
            for (int f = fromFrame; f < toFrame; f++)
                for (int c = 0; c < channels; c++)
                {
                    float d = Math.Abs(interleaved[f * channels + c] - interleaved[(f - 1) * channels + c]);
                    if (d > max) max = d;
                }
            return max;
        }

        private static float Rms(float[] samples, int from, int to)
        {
            double sum = 0.0;
            for (int i = from; i < to; i++) sum += (double)samples[i] * samples[i];
            return (float)Math.Sqrt(sum / Math.Max(1, to - from));
        }

        /// <summary>
        /// A coarse fingerprint of a sound: the share of its power in 20 logarithmic bands from 40 Hz
        /// to 16 kHz, followed by the share of its energy in eight equal slices of time. Each half sums to one.
        /// </summary>
        private static float[] Fingerprint(float[] mono)
        {
            const int bands = 20, slices = 8, size = 2048;
            float[] result = new float[bands + slices];
            float[] power = AudioMetrics.PowerSpectrum(mono, size);
            double total = 0.0;
            for (int k = 1; k < power.Length; k++)
            {
                float hz = k * (float)Rate / size;
                int band = (int)(Math.Log(hz / 40.0) / Math.Log(16000.0 / 40.0) * bands);
                if (band < 0) band = 0;
                if (band >= bands) band = bands - 1;
                result[band] += power[k];
                total += power[k];
            }
            for (int b = 0; b < bands; b++) result[b] = total > 0.0 ? (float)(result[b] / total) : 0f;

            double energy = 0.0;
            for (int i = 0; i < mono.Length; i++)
            {
                int slice = (int)((long)i * slices / mono.Length);
                float e = mono[i] * mono[i];
                result[bands + slice] += e;
                energy += e;
            }
            for (int s = 0; s < slices; s++) result[bands + s] = energy > 0.0 ? (float)(result[bands + s] / energy) : 0f;
            return result;
        }

        /// <summary>Total-variation distance (0 = identical, 1 = disjoint) between two fingerprints: the larger of the spectral and temporal halves.</summary>
        private static float Distance(float[] a, float[] b)
        {
            const int bands = 20;
            float spectral = 0f, temporal = 0f;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Math.Abs(a[i] - b[i]) * 0.5f;
                if (i < bands) spectral += d; else temporal += d;
            }
            return Math.Max(spectral, temporal);
        }

        private static void AssertNone(List<string> problems)
        {
            Assert.AreEqual(0, problems.Count, string.Join("\n", problems));
        }

        // ================================================================== sound effects

        [Test]
        public void Sfx_EveryRequiredId_IsRegisteredOnce_WithSensibleInfo()
        {
            Assert.AreEqual(124, RequiredSfx.Length, "the contract lists 124 sound effects");
            HashSet<string> library = new HashSet<string>();
            foreach (string id in SfxLibrary.Ids) Assert.IsTrue(library.Add(id), "duplicate id " + id);

            HashSet<string> buses = new HashSet<string> { "sfx", "ui", "voice", "ambience" };
            List<string> problems = new List<string>();
            foreach (string id in RequiredSfx)
            {
                if (!library.Contains(id)) { problems.Add(id + ": not in SfxLibrary.Ids"); continue; }
                SfxInfo info = SfxLibrary.Info(id);
                if (info == null) { problems.Add(id + ": no SfxInfo"); continue; }
                if (info.Id != id) problems.Add(id + ": SfxInfo.Id is " + info.Id);
                if (!buses.Contains(info.Bus)) problems.Add(id + ": unknown bus " + info.Bus);
                if (!(info.Volume > 0.05f && info.Volume <= 1f)) problems.Add(id + ": volume " + info.Volume);
                if (!(info.PitchJitter >= 0f && info.PitchJitter <= 0.15f)) problems.Add(id + ": pitch jitter " + info.PitchJitter);
                if (info.MaxVoices < 1 || info.MaxVoices > 8) problems.Add(id + ": max voices " + info.MaxVoices);
                if (!(info.MinInterval >= 0f && info.MinInterval <= 2f)) problems.Add(id + ": min interval " + info.MinInterval);
                if (info.Priority < 0 || info.Priority > 255) problems.Add(id + ": priority " + info.Priority);
            }
            AssertNone(problems);

            // Every id the library offers must hold up as well, not only the ones the contract names.
            foreach (string id in SfxLibrary.Ids) Assert.IsNotNull(SfxLibrary.Info(id), id);
            Assert.IsNull(SfxLibrary.Info("no_such_sound"));
            Assert.IsNull(SfxLibrary.Info(null));
        }

        [Test]
        public void Sfx_Buses_FollowTheNamingScheme()
        {
            foreach (string id in SfxLibrary.Ids)
            {
                string bus = SfxLibrary.Info(id).Bus;
                if (id.StartsWith("capy_")) Assert.AreEqual("voice", bus, id);
                else if (id.StartsWith("ui_")) Assert.AreEqual("ui", bus, id);
                else if (id == "zen_ambience_loop") Assert.AreEqual("ambience", bus, id);
                else if (id.StartsWith("shot_") || id.StartsWith("beam_") || id.StartsWith("sec_") || id.StartsWith("special_")
                    || id.StartsWith("enemy_") || id.StartsWith("explosion_") || id.StartsWith("pickup_"))
                    Assert.AreEqual("sfx", bus, id);
            }
        }

        [Test]
        public void Sfx_EverySound_IsFinite_Normalised_Audible_AndFreeOfDc()
        {
            List<string> problems = new List<string>();
            foreach (string id in SfxLibrary.Ids)
            {
                float[] s = Sfx(id);
                if (s == null) { problems.Add(id + ": null"); continue; }
                if (!AllFinite(s)) { problems.Add(id + ": NaN or infinity"); continue; }
                AudioStats stats = AudioMetrics.Analyse(s, Rate);
                if (stats.Peak > 1f) problems.Add(id + ": clips, peak " + stats.Peak);
                if (stats.Peak < 0.2f) problems.Add(id + ": too quiet, peak " + stats.Peak);
                if (Math.Abs(stats.Peak - SfxLibrary.TargetPeak) > 0.02f) problems.Add(id + ": not normalised, peak " + stats.Peak);
                if (stats.Rms < 0.05f) problems.Add(id + ": RMS " + stats.Rms + " is below the floor");
                if (Math.Abs(stats.Dc) > 0.005f) problems.Add(id + ": DC offset " + stats.Dc);
                // Nothing in the game should hiss or pierce: next to no energy in the top octave.
                if (stats.HighShare > 0.02f) problems.Add(id + ": " + stats.HighShare * 100f + " % of its energy is above 8 kHz");
            }
            AssertNone(problems);
        }

        [Test]
        public void Sfx_Lengths_AreSane()
        {
            List<string> problems = new List<string>();
            foreach (string id in SfxLibrary.Ids)
            {
                float seconds = Sfx(id).Length / (float)Rate;
                bool stinger = id.StartsWith("stinger_");
                float longest = stinger ? 3.6f : 2.55f;
                if (seconds < 0.03f) problems.Add(id + ": only " + seconds + " s");
                if (seconds > longest) problems.Add(id + ": " + seconds + " s is too long");
                // The tail trim may shorten a sound, but never by much, and never lengthens it.
                float nominal = SfxLibrary.NominalSeconds(id);
                if (seconds > nominal + 0.01f || seconds < nominal * 0.5f) problems.Add(id + ": " + seconds + " s against a nominal " + nominal + " s");
            }
            AssertNone(problems);

            Assert.AreEqual(3.1f, Sfx("stinger_victory").Length / (float)Rate, 0.3f, "victory stinger is about three seconds");
            Assert.AreEqual(2.5f, Sfx("stinger_defeat").Length / (float)Rate, 0.3f, "defeat stinger is about two and a half seconds");
            foreach (string id in ShotIds)
                Assert.LessOrEqual(Sfx(id).Length / (float)Rate, 0.2f, id + " must stay short: it repeats many times a second");
        }

        [Test]
        public void Sfx_OneShots_StartAndEndAtSilence()
        {
            int twoMs = Rate / 500;
            List<string> problems = new List<string>();
            foreach (string id in SfxLibrary.Ids)
            {
                if (SfxLibrary.Info(id).Loop) continue;
                float[] s = Sfx(id);
                if (Math.Abs(s[0]) > 0.005f) problems.Add(id + ": first sample " + s[0]);
                if (Math.Abs(s[s.Length - 1]) > 0.005f) problems.Add(id + ": last sample " + s[s.Length - 1]);
                // A fade of at least 2 ms at each end: the outermost quarter of it must still be very quiet.
                float head = 0f, tail = 0f;
                for (int i = 0; i < twoMs / 4; i++)
                {
                    head = Math.Max(head, Math.Abs(s[i]));
                    tail = Math.Max(tail, Math.Abs(s[s.Length - 1 - i]));
                }
                if (head > 0.2f) problems.Add(id + ": starts abruptly (" + head + " within 0.5 ms)");
                if (tail > 0.05f) problems.Add(id + ": stops abruptly (" + tail + " within 0.5 ms of the end)");
            }
            AssertNone(problems);
        }

        [Test]
        public void Sfx_Loops_AreExactlyTheSustainedSounds()
        {
            HashSet<string> expected = new HashSet<string> { "zen_ambience_loop" };
            foreach (string beam in BeamNames) expected.Add("beam_" + beam + "_loop");
            foreach (string id in SfxLibrary.Ids)
                Assert.AreEqual(expected.Contains(id), SfxLibrary.Info(id).Loop, id);
            foreach (string id in expected)
            {
                float seconds = Sfx(id).Length / (float)Rate;
                Assert.GreaterOrEqual(seconds, 0.999f, id + " loop length");
                Assert.LessOrEqual(seconds, 2.001f, id + " loop length");
            }
        }

        [Test]
        public void Sfx_Loops_AreSeamless()
        {
            foreach (string id in SfxLibrary.Ids)
            {
                if (!SfxLibrary.Info(id).Loop) continue;
                float[] s = Sfx(id);
                int n = s.Length;

                // The jump across the wrap is no larger than the ordinary sample-to-sample steps inside the loop...
                float seam = Math.Abs(s[0] - s[n - 1]);
                float largest = MaxStep(s, 1);
                float ratio = AudioMetrics.LoopSeamRatio(s);
                TestContext.WriteLine($"{id}: seam {seam:F5}, largest inner step {largest:F5}, seam / RMS step {ratio:F2}");
                Assert.LessOrEqual(seam, largest, id + ": the wrap is the largest step in the loop");
                Assert.LessOrEqual(ratio, 3f, id + ": the wrap stands out from the typical step");

                // ...and neither is the change of slope (a kink clicks just as a jump does).
                float kink = Math.Max(Math.Abs(s[1] - 2f * s[0] + s[n - 1]), Math.Abs(s[0] - 2f * s[n - 1] + s[n - 2]));
                float largestKink = 0f;
                for (int i = 1; i < n - 1; i++) largestKink = Math.Max(largestKink, Math.Abs(s[i + 1] - 2f * s[i] + s[i - 1]));
                Assert.LessOrEqual(kink, largestKink, id + ": the wrap has the sharpest corner in the loop");

                // A loop must not swell or dip over its length, or the repeat becomes a pulse.
                float first = Rms(s, 0, n / 4), last = Rms(s, n - n / 4, n);
                Assert.Less(Math.Abs(first - last) / Math.Max(first, last), 0.5f, id + ": level differs between the two ends");
            }
        }

        [Test]
        public void Sfx_Render_IsDeterministic()
        {
            foreach (string id in SfxLibrary.Ids)
            {
                float[] a = Sfx(id);
                float[] b = SfxLibrary.Render(id, Rate);
                Assert.AreNotSame(a, b, id + ": each call returns its own buffer");
                Assert.AreEqual(a.Length, b.Length, id + ": length");
                Assert.AreEqual(AudioMetrics.Hash(a), AudioMetrics.Hash(b), id + ": samples differ between two renders");
            }
        }

        [Test]
        public void Sfx_EverySound_IsDifferent()
        {
            Dictionary<ulong, string> seen = new Dictionary<ulong, string>();
            foreach (string id in SfxLibrary.Ids)
            {
                ulong hash = AudioMetrics.Hash(Sfx(id));
                Assert.IsFalse(seen.ContainsKey(hash), id + " is sample-identical to " + (seen.ContainsKey(hash) ? seen[hash] : ""));
                seen[hash] = id;
            }
        }

        [Test]
        public void Sfx_BeamLoops_ArePairwiseDistinct()
        {
            string[] ids = new string[BeamNames.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = "beam_" + BeamNames[i] + "_loop";
            AssertPairwiseDistinct(ids, 0.12f);
        }

        [Test]
        public void Sfx_Specials_ArePairwiseDistinct()
        {
            AssertPairwiseDistinct(SpecialIds, 0.12f);
        }

        private static void AssertPairwiseDistinct(string[] ids, float minimum)
        {
            float[][] prints = new float[ids.Length][];
            for (int i = 0; i < ids.Length; i++) prints[i] = Fingerprint(Sfx(ids[i]));
            float closest = float.MaxValue;
            string closestPair = "";
            for (int i = 0; i < ids.Length; i++)
                for (int j = i + 1; j < ids.Length; j++)
                {
                    Assert.AreNotEqual(AudioMetrics.Hash(Sfx(ids[i])), AudioMetrics.Hash(Sfx(ids[j])), ids[i] + " / " + ids[j]);
                    float d = Distance(prints[i], prints[j]);
                    if (d < closest) { closest = d; closestPair = ids[i] + " / " + ids[j]; }
                }
            TestContext.WriteLine($"closest pair: {closestPair}, distance {closest:F3}");
            Assert.Greater(closest, minimum, closestPair + " are too alike in spectrum and envelope");
        }

        [Test]
        public void Sfx_UnknownId_IsASafeSoftClick()
        {
            foreach (string id in new[] { "no_such_sound", "", null, "BEAM_SOLAR_LANCE_LOOP" })
            {
                float[] s = SfxLibrary.Render(id, Rate);
                Assert.IsNotNull(s, "unknown id must never give null");
                Assert.IsTrue(AllFinite(s));
                Assert.Greater(s.Length, 0);
                Assert.LessOrEqual(s.Length / (float)Rate, 0.1f, "the fall-back is short");
                float peak = Dsp.Peak(s);
                Assert.LessOrEqual(peak, 0.5f, "the fall-back is soft");
                Assert.Greater(peak, 0.01f, "the fall-back is audible, so a missing id is noticed");
                Assert.Less(Math.Abs(s[0]), 0.01f);
                Assert.Less(Math.Abs(s[s.Length - 1]), 0.01f);
            }
        }

        [TestCase(8000)]
        [TestCase(22050)]
        [TestCase(48000)]
        public void Sfx_OtherSampleRates_KeepDurationAndLevel(int rate)
        {
            foreach (string id in new[] { "shot_orange_vulcan", "beam_frost_ray_loop", "explosion_large", "capy_happy", "level_up", "ui_select", "zen_ambience_loop" })
            {
                float[] s = SfxLibrary.Render(id, rate);
                Assert.IsTrue(AllFinite(s), id);
                Assert.AreEqual(Sfx(id).Length / (float)Rate, s.Length / (float)rate, 0.06f, id + ": duration at " + rate + " Hz");
                float peak = Dsp.Peak(s);
                Assert.LessOrEqual(peak, 1f, id);
                Assert.GreaterOrEqual(peak, 0.2f, id);
            }
        }

        [Test]
        public void Sfx_SillySampleRates_AreClamped()
        {
            foreach (int rate in new[] { 0, -44100, 1, 10000000 })
            {
                float[] s = SfxLibrary.Render("ui_select", rate);
                Assert.IsNotNull(s);
                Assert.IsTrue(AllFinite(s));
                Assert.Greater(s.Length, 100);
                Assert.Less(s.Length, 200000);
            }
        }

        [Test]
        public void Sfx_RapidFireSounds_AreShortSoftAndDull()
        {
            // These play many times a second for a whole session: they must not tire the ear.
            string[] rapid = { "shot_orange_vulcan", "shot_bamboo_burst", "shot_coconut_mortar", "shot_bubble_blaster", "shot_star_seeker",
                "enemy_hit", "enemy_hit_armoured", "graze", "pickup_xp", "ui_move", "ui_slider" };
            foreach (string id in rapid)
            {
                SfxInfo info = SfxLibrary.Info(id);
                float[] s = Sfx(id);
                AudioStats stats = AudioMetrics.Analyse(s, Rate);
                Assert.LessOrEqual(stats.Seconds, 0.2f, id + ": length");
                Assert.LessOrEqual(info.Volume, 0.6f, id + ": suggested volume");
                Assert.Greater(info.MinInterval, 0f, id + ": needs a retrigger limit");
                Assert.Less(AudioMetrics.ShareAbove(s, Rate, 6000f), 0.02f, id + ": energy above 6 kHz");
                // Loudness in the mix (A-weighted, loudest 46 ms, with the suggested volume applied).
                float mix = stats.LoudnessDb + 20f * (float)Math.Log10(info.Volume);
                Assert.Less(mix, -24f, id + ": too loud in the mix for a sound that repeats constantly");
            }
        }

        // ================================================================== music

        [Test]
        public void Music_TrackIds_MatchTheContract()
        {
            CollectionAssert.AreEqual(RequiredTracks, MusicEngine.TrackIds);
            foreach (string id in RequiredTracks)
            {
                Assert.AreEqual(id, MusicEngine.ResolveTrackId(id));
                Assert.AreEqual(id, MusicEngine.ResolveTrackId("music_" + id), "world data uses a music_ prefix");
                Assert.Greater(MusicEngine.Tempo(id), 60f, id);
                Assert.Less(MusicEngine.Tempo(id), 200f, id);
                StringAssert.StartsWith(id + ":", MusicEngine.Describe(id));
            }
            Assert.AreEqual("menu", MusicEngine.ResolveTrackId("definitely_not_a_track"));
            Assert.IsNull(MusicEngine.ResolveTrackId(null));
            Assert.IsNull(MusicEngine.ResolveTrackId(""));
        }

        [Test]
        public void Music_Loops_LastAtLeast48Seconds()
        {
            foreach (string id in RequiredTracks)
            {
                float seconds = MusicEngine.LoopSeconds(id);
                Assert.GreaterOrEqual(seconds, 48f, id + " loops after only " + seconds + " s");
                Assert.LessOrEqual(seconds, 180f, id);
            }
        }

        [Test]
        public void Music_EveryTrack_RendersTenSeconds_WithoutNaN_Clipping_OrSilence()
        {
            List<string> problems = new List<string>();
            foreach (string id in RequiredTracks)
            {
                float[] stereo = Music(id);
                if (!AllFinite(stereo)) { problems.Add(id + ": NaN or infinity"); continue; }
                float peak = Dsp.Peak(stereo);
                if (peak >= 1f) problems.Add(id + ": clips, peak " + peak);
                if (peak < 0.25f) problems.Add(id + ": peak only " + peak);
                float[] mono = Mono(stereo);
                AudioStats stats = AudioMetrics.Analyse(mono, Rate);
                if (stats.Rms < 0.04f) problems.Add(id + ": nearly silent, RMS " + stats.Rms);
                if (Math.Abs(stats.Dc) > 0.003f) problems.Add(id + ": DC offset " + stats.Dc);
                if (stats.HighShare > 0.03f) problems.Add(id + ": harsh, " + stats.HighShare * 100f + " % above 8 kHz");
                if (stats.LowShare > 0.75f) problems.Add(id + ": boomy, " + stats.LowShare * 100f + " % below 200 Hz");
                // Music plays from the first second and does not die away: every second of the ten carries sound.
                for (int second = 0; second < 10; second++)
                    if (Rms(mono, second * Rate, (second + 1) * Rate) < 0.015f) problems.Add(id + ": silent during second " + second);
                // Both channels are used, and they are not identical (the mix has width).
                double left = 0.0, right = 0.0, side = 0.0;
                for (int i = 0; i < mono.Length; i++)
                {
                    float l = stereo[2 * i], r = stereo[2 * i + 1];
                    left += l * l; right += r * r; side += (l - r) * (l - r);
                }
                if (left < right * 0.25 || right < left * 0.25) problems.Add(id + ": lop-sided stereo");
                if (side < (left + right) * 0.0005) problems.Add(id + ": effectively mono");
            }
            AssertNone(problems);
        }

        [Test]
        public void Music_EveryTrack_IsDeterministic_ForAFreshEngine()
        {
            foreach (string id in RequiredTracks)
            {
                float[] again = RenderMusic(id, 10f, 0.7f, 0f);
                Assert.AreEqual(AudioMetrics.Hash(Music(id)), AudioMetrics.Hash(again), id + ": two fresh engines disagree");
            }
        }

        [Test]
        public void Music_Tracks_AllDiffer()
        {
            Dictionary<ulong, string> seen = new Dictionary<ulong, string>();
            float[][] monos = new float[RequiredTracks.Length][];
            for (int t = 0; t < RequiredTracks.Length; t++)
            {
                string id = RequiredTracks[t];
                ulong hash = AudioMetrics.Hash(Music(id));
                Assert.IsFalse(seen.ContainsKey(hash), id + " is identical to " + (seen.ContainsKey(hash) ? seen[hash] : ""));
                seen[hash] = id;
                monos[t] = Mono(Music(id));
            }

            // Different music, not the same music at another level: the waveforms are all but uncorrelated.
            float worst = 0f;
            string worstPair = "";
            for (int a = 0; a < monos.Length; a++)
                for (int b = a + 1; b < monos.Length; b++)
                {
                    double ab = 0.0, aa = 0.0, bb = 0.0;
                    for (int i = 0; i < monos[a].Length; i++)
                    {
                        ab += monos[a][i] * monos[b][i]; aa += monos[a][i] * monos[a][i]; bb += monos[b][i] * monos[b][i];
                    }
                    float correlation = (float)Math.Abs(ab / Math.Sqrt(aa * bb));
                    if (correlation > worst) { worst = correlation; worstPair = RequiredTracks[a] + " / " + RequiredTracks[b]; }
                }
            TestContext.WriteLine($"most alike: {worstPair}, correlation {worst:F3}");
            Assert.Less(worst, 0.5f, worstPair + " are suspiciously alike");
        }

        [Test]
        public void Music_Loop_WrapsWithoutGapOrClick()
        {
            // The shortest loop keeps this affordable: play through the wrap and a little beyond.
            string id = "boss_rush";
            float loop = MusicEngine.LoopSeconds(id);
            float[] stereo = RenderMusic(id, loop + 8f, 0.7f, 0f);
            Assert.IsTrue(AllFinite(stereo));
            float[] mono = Mono(stereo);
            int wrap = (int)(loop * Rate);

            // No hole and no burst around the loop point.
            float usual = Rms(mono, Rate, wrap - Rate);
            for (int k = -4; k < 12; k++)
            {
                int from = wrap + k * Rate / 4;
                float window = Rms(mono, from, from + Rate / 4);
                Assert.Greater(window, usual * 0.3f, "gap around the loop point, quarter second " + k);
                Assert.Less(window, usual * 2.5f, "burst around the loop point, quarter second " + k);
            }

            // No click: the steps around the wrap are no larger than those of the first pass.
            float before = MaxStep(stereo, 2, Rate, wrap - Rate);
            float around = MaxStep(stereo, 2, wrap - Rate / 2, wrap + Rate / 2);
            TestContext.WriteLine($"largest step: first pass {before:F3}, around the wrap {around:F3}");
            Assert.LessOrEqual(around, before * 1.25f + 0.01f);

            // The second pass is the same music: second by second it is about as loud as the first.
            for (int second = 1; second < 7; second++)
            {
                float first = Rms(mono, second * Rate, (second + 1) * Rate);
                float repeat = Rms(mono, wrap + second * Rate, wrap + (second + 1) * Rate);
                Assert.AreEqual(1f, repeat / first, 0.3f, "second " + second + " of the repeat differs in level from the first pass");
            }
        }

        [Test]
        public void Music_Intensity_AddsEnergy_OnEveryTrack()
        {
            foreach (string id in RequiredTracks)
            {
                float calm = Dsp.Rms(RenderMusic(id, 10f, 0f, 0f));
                float full = Dsp.Rms(RenderMusic(id, 10f, 1f, 0f));
                TestContext.WriteLine($"{id}: RMS {calm:F3} at intensity 0, {full:F3} at intensity 1 ({full / calm:F2}x)");
                Assert.Greater(calm, 0.03f, id + " is all but silent at intensity 0");
                Assert.Greater(full, calm * 1.25f, id + ": intensity 1 is hardly louder than intensity 0");
            }
        }

        [Test]
        public void Music_Intensity_And_ZenBlend_ChangeSmoothly()
        {
            // Steady playback sets the yardstick; then the controls are thrown from end to end twice a second.
            string id = "candy_cosmos";
            float steady = MaxStep(RenderMusic(id, 8f, 1f, 0f), 2);

            MusicEngine engine = new MusicEngine(Rate) { Intensity = 0f, ZenBlend = 0f };
            engine.Play(id, 0f);
            int frames = 8 * Rate;
            float[] stereo = new float[frames * 2];
            int flip = 0;
            for (int done = 0; done < frames; done += 512)
            {
                if (done % (Rate / 2) < 512)
                {
                    flip++;
                    engine.Intensity = flip % 2;
                    engine.ZenBlend = (flip / 2) % 2;
                    engine.Duck = (flip / 3) % 2 * 0.8f;
                }
                engine.Read(stereo, done * 2, Math.Min(512, frames - done), 2);
            }
            Assert.IsTrue(AllFinite(stereo));
            float moving = MaxStep(stereo, 2);
            TestContext.WriteLine($"largest step: steady {steady:F3}, with controls flipping {moving:F3}");
            Assert.LessOrEqual(moving, steady * 1.25f + 0.02f, "changing Intensity / ZenBlend / Duck produced a discontinuity");
        }

        [Test]
        public void Music_ZenBlend_RemovesHighFrequencyEnergy_OnEveryTrack()
        {
            foreach (string id in RequiredTracks)
            {
                float[] normal = Mono(RenderMusic(id, 10f, 1f, 0f));
                float[] zen = Mono(RenderMusic(id, 10f, 1f, 1f));
                Assert.IsTrue(AllFinite(zen), id);
                float normalRms = Dsp.Rms(normal), zenRms = Dsp.Rms(zen);
                float normalShare = AudioMetrics.ShareAbove(normal, Rate, 2000f), zenShare = AudioMetrics.ShareAbove(zen, Rate, 2000f);
                // Power above 2 kHz in absolute terms.
                float normalHigh = normalRms * normalRms * normalShare, zenHigh = zenRms * zenRms * zenShare;
                float change = 10f * (float)Math.Log10(zenHigh / normalHigh);
                TestContext.WriteLine($"{id}: above 2 kHz {normalShare * 100f:F1} % -> {zenShare * 100f:F1} % of the power, {change:F1} dB; RMS {normalRms:F3} -> {zenRms:F3}");
                Assert.Less(zenHigh, normalHigh * 0.5f, id + ": Zen Mode keeps more than half of the power above 2 kHz");
                Assert.Less(zenShare, normalShare, id + ": Zen Mode is not darker in proportion");
                // Serene, not absent: the Zen arrangement must still be clearly audible.
                Assert.Greater(zenRms, 0.04f, id + ": Zen arrangement is nearly silent");
                Assert.Greater(zenRms, normalRms * 0.4f, id + ": Zen arrangement drops away too far");
            }
        }

        [Test]
        public void Music_Play_CrossFadesWithoutDiscontinuity()
        {
            float steadyA = MaxStep(Music("orange_island"), 2);
            float steadyB = MaxStep(Music("boss"), 2);
            float allowed = Math.Max(steadyA, steadyB) * 1.25f + 0.02f;

            foreach (float fade in new[] { 1.5f, 0.25f, 0.02f })
            {
                MusicEngine engine = new MusicEngine(Rate) { Intensity = 0.7f };
                engine.Play("orange_island", 0f);
                float[] before = Pull(engine, 3f);
                engine.Play("boss", fade);
                Assert.AreEqual("boss", engine.CurrentTrack);
                float[] during = Pull(engine, fade + 1f);
                float[] joined = new float[before.Length + during.Length];
                Array.Copy(before, joined, before.Length);
                Array.Copy(during, 0, joined, before.Length, during.Length);
                Assert.IsTrue(AllFinite(joined));

                float step = MaxStep(joined, 2, before.Length / 2 - Rate / 10);
                TestContext.WriteLine($"fade {fade} s: largest step {step:F3} (steady tracks {steadyA:F3} / {steadyB:F3})");
                Assert.LessOrEqual(step, allowed, "cross-fade of " + fade + " s produced a discontinuity");

                // Loudness holds through the middle of the fade (equal-power curves), and the new track arrives.
                if (fade >= 1f)
                {
                    float[] mono = Mono(during);
                    float middle = Rms(mono, (int)(fade * 0.25f * Rate), (int)(fade * 0.75f * Rate));
                    Assert.Greater(middle, 0.04f, "the music dips to nothing in the middle of the cross-fade");
                }
                float[] after = Pull(engine, 2f);
                Assert.Greater(Dsp.Rms(after), 0.04f, "the new track is not playing after the fade");
            }
        }

        [Test]
        public void Music_Play_UnknownFallsBackToMenu_AndNullFadesToSilence()
        {
            MusicEngine engine = new MusicEngine(Rate);
            Assert.IsNull(engine.CurrentTrack);
            Assert.AreEqual(Rate, engine.SampleRate);

            // Before anything is played the engine gives digital silence.
            Assert.AreEqual(0f, Dsp.Peak(Pull(engine, 0.2f)), 1e-6f);

            engine.Play("no_such_track", 0f);
            Assert.AreEqual("menu", engine.CurrentTrack);
            float[] fallback = Pull(engine, 4f);

            MusicEngine menu = new MusicEngine(Rate);
            Pull(menu, 0.2f);
            menu.Play("menu", 0f);
            Assert.AreEqual(AudioMetrics.Hash(Pull(menu, 4f)), AudioMetrics.Hash(fallback), "an unknown id must play the menu track");

            engine.Play("music_frost_kingdom", 0.2f);
            Assert.AreEqual("frost_kingdom", engine.CurrentTrack);
            Pull(engine, 1f);

            foreach (string silence in new[] { null, "" })
            {
                engine.Play("hangar", 0.1f);
                Pull(engine, 1f);
                engine.Play(silence, 0.5f);
                Assert.IsNull(engine.CurrentTrack);
                float[] fading = Pull(engine, 0.5f);
                Assert.Greater(Dsp.Rms(fading), 0.005f, "a fade to silence should not cut off at once");
                Pull(engine, 8f); // the fade, then the reverberation tail
                float[] quiet = Pull(engine, 0.5f);
                Assert.IsTrue(AllFinite(quiet));
                Assert.Less(Dsp.Peak(quiet), 0.001f, "the engine should be silent after fading out");
            }
        }

        [Test]
        public void Music_Play_SameTrackAgain_DoesNotRestartIt()
        {
            MusicEngine once = new MusicEngine(Rate);
            once.Play("sky_temple", 0f);
            float[] a = Pull(once, 4f);

            MusicEngine twice = new MusicEngine(Rate);
            twice.Play("sky_temple", 0f);
            float[] b = new float[a.Length];
            int frames = a.Length / 2;
            for (int done = 0; done < frames; done += 1024)
            {
                if (done > 0) twice.Play("sky_temple", 0.5f);
                twice.Read(b, done * 2, Math.Min(1024, frames - done), 2);
            }
            Assert.AreEqual(AudioMetrics.Hash(a), AudioMetrics.Hash(b));
        }

        [Test]
        public void Music_Duck_Attenuates()
        {
            float full = Dsp.Rms(RenderDucked(0f));
            float half = Dsp.Rms(RenderDucked(0.5f));
            float silent = Dsp.Peak(RenderDucked(1f));
            Assert.AreEqual(0.5f, half / full, 0.08f, "Duck 0.5 should be about -6 dB");
            Assert.Less(silent, 1e-4f, "Duck 1 should be silent");
        }

        private static float[] RenderDucked(float duck)
        {
            MusicEngine engine = new MusicEngine(Rate) { Intensity = 0.4f, Duck = duck };
            engine.Play("hangar", 0f);
            return Pull(engine, 5f);
        }

        [Test]
        public void Music_Controls_IgnoreNonsense()
        {
            MusicEngine engine = new MusicEngine(Rate);
            engine.Intensity = float.NaN; Assert.AreEqual(0f, engine.Intensity);
            engine.Intensity = 7f; Assert.AreEqual(1f, engine.Intensity);
            engine.ZenBlend = -3f; Assert.AreEqual(0f, engine.ZenBlend);
            engine.ZenBlend = float.PositiveInfinity; Assert.AreEqual(1f, engine.ZenBlend);
            engine.Duck = float.NaN; Assert.AreEqual(0f, engine.Duck);
            engine.Play("boss_final", float.NaN);
            engine.Intensity = 1f;
            float[] stereo = Pull(engine, 3f);
            Assert.IsTrue(AllFinite(stereo));
            Assert.Less(Dsp.Peak(stereo), 1f);
            Assert.Greater(Dsp.Rms(stereo), 0.03f);

            // Bad buffers and counts are ignored rather than thrown from the audio thread.
            engine.Read(null, 0, 256, 2);
            engine.Read(new float[16], 0, 0, 2);
            engine.Read(new float[16], 0, 256, 0);
            float[] small = new float[10];
            engine.Read(small, 0, 1000, 2); // clamped to the five frames that fit
            Assert.IsTrue(AllFinite(small));
        }

        [Test]
        public void Music_Read_HandlesChannelLayoutsAndOffsets()
        {
            float[] stereo = RenderMusic("results", 2f, 0.7f, 0f, 256);

            // Mono is the mid signal of the stereo render.
            MusicEngine monoEngine = new MusicEngine(Rate) { Intensity = 0.7f };
            monoEngine.Play("results", 0f);
            int frames = 2 * Rate;
            float[] mono = new float[frames];
            for (int done = 0; done < frames; done += 256) monoEngine.Read(mono, done, Math.Min(256, frames - done), 1);
            float[] mid = Mono(stereo);
            for (int i = 0; i < frames; i += 97) Assert.AreEqual(mid[i], mono[i], 1e-5f, "mono frame " + i);

            // Surround layouts receive front left / right and silence elsewhere; samples before the offset are untouched.
            MusicEngine wide = new MusicEngine(Rate) { Intensity = 0.7f };
            wide.Play("results", 0f);
            const int channels = 6, offset = 12;
            float[] buffer = new float[offset + 256 * channels];
            for (int i = 0; i < offset; i++) buffer[i] = 123f;
            float[] six = new float[frames * 2];
            for (int done = 0; done < frames; done += 256)
            {
                int n = Math.Min(256, frames - done);
                wide.Read(buffer, offset, n, channels);
                for (int f = 0; f < n; f++)
                {
                    six[(done + f) * 2] = buffer[offset + f * channels];
                    six[(done + f) * 2 + 1] = buffer[offset + f * channels + 1];
                    for (int c = 2; c < channels; c++) Assert.AreEqual(0f, buffer[offset + f * channels + c]);
                }
            }
            for (int i = 0; i < offset; i++) Assert.AreEqual(123f, buffer[i], "Read wrote before its offset");
            Assert.AreEqual(AudioMetrics.Hash(stereo), AudioMetrics.Hash(six), "six-channel output differs from stereo");
        }

        [Test]
        public void Music_Read_SoundsTheSameWhateverTheBufferSize()
        {
            // Unity asks for 256 to 4096 frames depending on the platform; odd sizes exercise partial blocks.
            float[] reference = RenderMusic("cyber_city", 4f, 0.8f, 0.2f, 1024);
            float referenceRms = Dsp.Rms(reference);
            foreach (int chunk in new[] { 64, 100, 333, 4096 })
            {
                float[] other = RenderMusic("cyber_city", 4f, 0.8f, 0.2f, chunk);
                Assert.IsTrue(AllFinite(other));
                double diff = 0.0;
                for (int i = 0; i < reference.Length; i++) { double d = reference[i] - other[i]; diff += d * d; }
                float error = (float)Math.Sqrt(diff / reference.Length) / referenceRms;
                TestContext.WriteLine($"{chunk}-frame reads: difference {error * 100f:F3} % of the signal");
                Assert.Less(error, 0.02f, "reading " + chunk + " frames at a time changes the music");
            }
        }

        [Test]
        public void Music_Read_DoesNotAllocate()
        {
            MusicEngine engine = new MusicEngine(Rate) { Intensity = 1f, ZenBlend = 0.5f };
            float[] buffer = new float[1024 * 2];

            // Warm up every path first: playback, a cross-fade, a third deck, a fade to silence, and the JIT.
            engine.Play("boss", 0f);
            for (int i = 0; i < 100; i++) engine.Read(buffer, 0, 1024, 2);
            engine.Play("menu", 0.3f);
            for (int i = 0; i < 10; i++) engine.Read(buffer, 0, 1024, 2);
            engine.Play("boss_rush", 0.3f);
            for (int i = 0; i < 10; i++) engine.Read(buffer, 0, 1024, 2);
            engine.Play(null, 0.1f);
            for (int i = 0; i < 100; i++) engine.Read(buffer, 0, 1024, 2);
            engine.Play("survival", 0.2f);
            for (int i = 0; i < 100; i++) engine.Read(buffer, 0, 1024, 2);

            // Steady playback.
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 400; i++) engine.Read(buffer, 0, 1024, 2);
            long steady = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, steady, "Read allocated during steady playback");

            // Track changes arriving from the game thread, controls moving, tracks never played before.
            string[] tracks = { "orange_island", "nightmare_citadel", "boss_final", "frost_kingdom", null, "dream_wonderland", "volcano_realm" };
            long during = 0;
            for (int round = 0; round < 60; round++)
            {
                if (round % 6 == 0) engine.Play(tracks[round / 6 % tracks.Length], 0.25f); // Play may allocate; it runs on the game thread
                engine.Intensity = round % 5 * 0.25f;
                engine.ZenBlend = round % 7 / 6f;
                engine.Duck = round % 3 * 0.2f;
                before = GC.GetAllocatedBytesForCurrentThread();
                engine.Read(buffer, 0, 1024, 2);
                engine.Read(buffer, 0, 333, 2);
                engine.Read(buffer, 0, 1024, 1);
                during += GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Assert.AreEqual(0L, during, "Read allocated while tracks and controls were changing");
        }

        [Test]
        public void Music_Read_IsMuchFasterThanRealTime()
        {
            // Requirement: at least 20x real time on one core at 44.1 kHz stereo. The assertion is deliberately
            // generous (shared build machines, unoptimised builds, Unity's Mono); the figure measured with an
            // optimised build is printed and recorded in docs/preview/audio/REPORT.md.
            const float seconds = 20f;
            float[] buffer = new float[1024 * 2];
            int frames = (int)(seconds * Rate);
            double slowest = double.MaxValue;
            string slowestTrack = "";
            foreach (string id in new[] { "boss_final", "boss_rush", "candy_cosmos", "menu" })
            {
                double best = 0.0;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    MusicEngine engine = new MusicEngine(Rate) { Intensity = 1f, ZenBlend = 0.5f };
                    engine.Play(id, 0f);
                    for (int i = 0; i < 20; i++) engine.Read(buffer, 0, 1024, 2);
                    Stopwatch watch = Stopwatch.StartNew();
                    for (int done = 0; done < frames; done += 1024) engine.Read(buffer, 0, 1024, 2);
                    watch.Stop();
                    double factor = seconds / watch.Elapsed.TotalSeconds;
                    if (factor > best) best = factor;
                }
                TestContext.WriteLine($"{id}: {best:F1}x real time");
                if (best < slowest) { slowest = best; slowestTrack = id; }
            }

            // The worst case: two full arrangements cross-fading.
            MusicEngine cross = new MusicEngine(Rate) { Intensity = 1f, ZenBlend = 0.5f };
            cross.Play("boss", 0f);
            for (int i = 0; i < 100; i++) cross.Read(buffer, 0, 1024, 2);
            cross.Play("boss_final", 600f);
            Stopwatch crossWatch = Stopwatch.StartNew();
            for (int done = 0; done < frames; done += 1024) cross.Read(buffer, 0, 1024, 2);
            crossWatch.Stop();
            double crossFactor = seconds / crossWatch.Elapsed.TotalSeconds;
            TestContext.WriteLine($"two tracks cross-fading: {crossFactor:F1}x real time");

#if DEBUG
            const double required = 3.0, requiredCross = 1.5;
#else
            const double required = 8.0, requiredCross = 4.0;
#endif
            Assert.Greater(slowest, required, slowestTrack + " renders too slowly");
            Assert.Greater(crossFactor, requiredCross, "cross-fading renders too slowly");
        }

        [Test]
        public void Music_PlayAndRead_FromTwoThreads_StaySane()
        {
            MusicEngine engine = new MusicEngine(Rate);
            engine.Play("menu", 0f);
            bool stop = false;
            Exception failure = null;
            Thread game = new Thread(() =>
            {
                try
                {
                    int n = 0;
                    while (!Volatile.Read(ref stop))
                    {
                        n++;
                        engine.Play(n % 11 == 0 ? null : RequiredTracks[n % RequiredTracks.Length], (n % 4) * 0.05f);
                        engine.Intensity = (n % 10) / 9f;
                        engine.ZenBlend = (n % 3) / 2f;
                        engine.Duck = (n % 5) / 8f;
                        if (n % 16 == 0) Thread.Sleep(1); else Thread.Yield();
                    }
                }
                catch (Exception e) { failure = e; }
            });
            game.Start();
            float[] buffer = new float[512 * 2];
            float peak = 0f;
            bool finite = true;
            try
            {
                for (int i = 0; i < 1500; i++) // about 17 seconds of audio
                {
                    engine.Read(buffer, 0, 512, 2);
                    finite &= AllFinite(buffer);
                    peak = Math.Max(peak, Dsp.Peak(buffer));
                }
            }
            finally
            {
                Volatile.Write(ref stop, true);
                game.Join();
            }
            Assert.IsNull(failure, failure == null ? "" : failure.ToString());
            Assert.IsTrue(finite, "NaN while Play was hammered from another thread");
            Assert.Less(peak, 1f);

            // And the engine still works afterwards.
            engine.Duck = 0f; engine.Intensity = 0.7f; engine.ZenBlend = 0f;
            engine.Play("results", 0.05f);
            Pull(engine, 1f);
            Assert.Greater(Dsp.Rms(Pull(engine, 2f)), 0.03f);
        }

        [Test]
        public void Music_WorstCase_NeverClipsOrProducesNaN()
        {
            // Full intensity, Zen layers on as well, and a new track every 100 ms so that three decks overlap.
            MusicEngine engine = new MusicEngine(Rate) { Intensity = 1f, ZenBlend = 0.6f };
            float[] buffer = new float[441 * 2];
            float peak = 0f;
            for (int i = 0; i < 600; i++)
            {
                if (i % 10 == 0) engine.Play(RequiredTracks[(i / 10 * 7) % RequiredTracks.Length], 0.4f);
                engine.Read(buffer, 0, 441, 2);
                Assert.IsTrue(AllFinite(buffer), "NaN at read " + i);
                peak = Math.Max(peak, Dsp.Peak(buffer));
            }
            TestContext.WriteLine($"peak with three overlapping decks: {peak:F3}");
            Assert.Less(peak, 1f, "the limiter let a sample through at full scale");
        }

        [TestCase(22050)]
        [TestCase(48000)]
        public void Music_OtherSampleRates_Work(int rate)
        {
            MusicEngine engine = new MusicEngine(rate) { Intensity = 0.8f };
            engine.Play("emerald_amazon", 0f);
            float[] stereo = new float[rate * 2 * 4];
            for (int done = 0; done < rate * 4; done += 512) engine.Read(stereo, done * 2, Math.Min(512, rate * 4 - done), 2);
            Assert.IsTrue(AllFinite(stereo));
            Assert.Less(Dsp.Peak(stereo), 1f);
            // The same four seconds of music whatever the rate: about the same level as at 44.1 kHz.
            float reference = Dsp.Rms(RenderMusic("emerald_amazon", 4f, 0.8f, 0f));
            Assert.AreEqual(1f, Dsp.Rms(stereo) / reference, 0.25f, "level at " + rate + " Hz");
        }

        // ================================================================== toolkit

        [Test]
        public void Dsp_PolyBlepOscillators_AreBounded_AndAliasFarLessThanNaiveOnes()
        {
            // 279 cycles per 4096 samples (about 3 kHz): harmonics land on whole bins, aliases do not.
            const int size = 4096, cycles = 279;
            float dt = cycles / (float)size;
            foreach (Wave wave in new[] { Wave.Saw, Wave.Square })
            {
                float[] clean = new float[size * 4], naive = new float[size * 4];
                double phase = 0.0;
                for (int i = 0; i < clean.Length; i++)
                {
                    float p = (float)phase;
                    clean[i] = Dsp.Oscillator(wave, p, dt);
                    naive[i] = wave == Wave.Saw ? 2f * p - 1f : (p < 0.5f ? 1f : -1f);
                    phase += dt;
                    if (phase >= 1.0) phase -= 1.0;
                    Assert.LessOrEqual(Math.Abs(clean[i]), 1.6f, wave + " overshoots");
                }
                float cleanAlias = AliasShare(clean, size, cycles), naiveAlias = AliasShare(naive, size, cycles);
                TestContext.WriteLine($"{wave}: inharmonic power {cleanAlias * 100f:F3} % (naive {naiveAlias * 100f:F3} %)");
                Assert.Less(cleanAlias, naiveAlias * 0.25f, wave + ": PolyBLEP should remove most of the aliasing");
            }

            // Sine and triangle are the textbook shapes.
            Assert.AreEqual(1f, Dsp.Oscillator(Wave.Sine, 0.25f, 0.01f), 1e-5f);
            Assert.AreEqual(1f, Dsp.Oscillator(Wave.Triangle, 0.5f, 0.01f), 1e-5f);
            Assert.AreEqual(-1f, Dsp.Oscillator(Wave.Triangle, 0f, 0.01f), 1e-5f);
        }

        /// <summary>Share of the power that does not sit on a harmonic of the fundamental.</summary>
        private static float AliasShare(float[] signal, int size, int cycles)
        {
            float[] power = AudioMetrics.PowerSpectrum(signal, size);
            double total = 0.0, harmonic = 0.0;
            for (int k = 1; k < power.Length; k++)
            {
                total += power[k];
                int nearest = (int)Math.Round(k / (double)cycles) * cycles;
                if (nearest > 0 && Math.Abs(k - nearest) <= 3) harmonic += power[k];
            }
            return (float)((total - harmonic) / total);
        }

        [Test]
        public void Dsp_SoftLimit_IsTransparentBelowTheKnee_Monotonic_AndBounded()
        {
            Assert.AreEqual(0.5f, Dsp.SoftLimit(0.5f));
            Assert.AreEqual(-0.69f, Dsp.SoftLimit(-0.69f));
            float previous = -1f;
            for (float x = -50f; x <= 50f; x += 0.01f)
            {
                float y = Dsp.SoftLimit(x);
                Assert.Less(Math.Abs(y), 1f);
                Assert.GreaterOrEqual(y, previous);
                Assert.AreEqual(-Dsp.SoftLimit(-x), y, 1e-6f, "odd symmetry");
                previous = y;
            }
            Assert.Less(Math.Abs(Dsp.SoftClip(100f)), 1.0001f);
            Assert.AreEqual(0.1f, Dsp.SoftClip(0.1f), 0.001f);
            Assert.AreEqual(440f, Dsp.MidiToHz(69f), 0.001f);
            Assert.AreEqual(261.63f, Dsp.MidiToHz(60f), 0.01f);
            Assert.AreEqual(0.5f, Dsp.DbToGain(-6.0206f), 0.0001f);
            Assert.AreEqual(-6.0206f, Dsp.GainToDb(0.5f), 0.001f);
        }

        private static float SineThrough(Func<float, float> process, float hz)
        {
            // Level of a unit sine after the filter has settled, measured over whole cycles.
            double sum = 0.0;
            int count = 0;
            for (int i = 0; i < Rate; i++)
            {
                float y = process((float)Math.Sin(2.0 * Math.PI * hz * i / Rate));
                if (i >= Rate / 2) { sum += y * y; count++; }
            }
            return (float)Math.Sqrt(2.0 * sum / count);
        }

        [Test]
        public void Dsp_Filters_PassAndStopWhatTheyShould()
        {
            Svf low = new Svf(); low.Set(1000f, 0.707f, Rate);
            Assert.AreEqual(1f, SineThrough(x => low.Process(x, FilterMode.LowPass), 100f), 0.05f, "low-pass passes 100 Hz");
            low.Reset();
            Assert.Less(SineThrough(x => low.Process(x, FilterMode.LowPass), 8000f), 0.03f, "low-pass stops 8 kHz (12 dB per octave)");

            Svf high = new Svf(); high.Set(1000f, 0.707f, Rate);
            Assert.AreEqual(1f, SineThrough(x => high.Process(x, FilterMode.HighPass), 8000f), 0.05f, "high-pass passes 8 kHz");
            high.Reset();
            Assert.Less(SineThrough(x => high.Process(x, FilterMode.HighPass), 100f), 0.03f, "high-pass stops 100 Hz");

            Svf band = new Svf(); band.Set(1000f, 4f, Rate);
            float centre = SineThrough(x => band.Process(x, FilterMode.BandPass), 1000f);
            band.Reset();
            float below = SineThrough(x => band.Process(x, FilterMode.BandPass), 125f);
            band.Reset();
            float above = SineThrough(x => band.Process(x, FilterMode.BandPass), 8000f);
            Assert.Greater(centre, below * 8f, "band-pass favours its centre over 125 Hz");
            Assert.Greater(centre, above * 8f, "band-pass favours its centre over 8 kHz");

            OnePole pole = new OnePole(); pole.SetCutoff(500f, Rate);
            Assert.AreEqual(1f, SineThrough(pole.Low, 20f), 0.05f);
            pole.Z = 0f;
            Assert.AreEqual(0.707f, SineThrough(pole.Low, 500f), 0.06f, "one-pole is 3 dB down at its cut-off");
            pole.Z = 0f;
            Assert.Less(SineThrough(pole.Low, 8000f), 0.1f);

            // A filter swept to silly frequencies stays finite.
            Svf wild = new Svf();
            NoiseGen noise = new NoiseGen(5u);
            foreach (float hz in new[] { 0f, -100f, 1f, 30000f, 1e9f, float.NaN })
            {
                wild.Set(hz, 0.01f, Rate);
                for (int i = 0; i < 2000; i++)
                {
                    float y = wild.Process(noise.White(), FilterMode.BandPass);
                    Assert.IsFalse(float.IsNaN(y) || float.IsInfinity(y), "SVF blew up at " + hz + " Hz");
                }
                wild.Reset();
            }

            DcBlocker blocker = new DcBlocker(); blocker.SetCutoff(20f, Rate);
            float last = 1f;
            for (int i = 0; i < Rate; i++) last = blocker.Process(0.5f);
            Assert.Less(Math.Abs(last), 0.001f, "a constant input must decay to nothing");
        }

        [Test]
        public void Dsp_Noise_IsSeeded_Bounded_AndPinkIsDarkerThanWhite()
        {
            NoiseGen a = new NoiseGen(1234u), b = new NoiseGen(1234u), c = new NoiseGen(99u);
            bool differs = false;
            for (int i = 0; i < 1000; i++)
            {
                float x = a.White();
                Assert.AreEqual(x, b.White(), "the same seed gives the same noise");
                differs |= x != c.White();
                Assert.LessOrEqual(Math.Abs(x), 1f);
            }
            Assert.IsTrue(differs, "different seeds give different noise");

            NoiseGen w = new NoiseGen(7u), p = new NoiseGen(7u);
            float[] white = new float[Rate * 2], pink = new float[Rate * 2];
            for (int i = 0; i < white.Length; i++) { white[i] = w.White(); pink[i] = p.Pink(); }
            Assert.Less(Math.Abs(Dsp.Mean(white)), 0.01f);
            Assert.AreEqual(0.577f, Dsp.Rms(white), 0.02f, "uniform white noise has an RMS of 1 / sqrt(3)");
            Assert.IsTrue(AllFinite(pink));
            Assert.Less(Dsp.Peak(pink), 3f, "pink noise may exceed full scale a little, but not wildly");
            Assert.AreEqual(1f, Dsp.Rms(pink) / Dsp.Rms(white), 0.5f, "pink noise is about as loud as the white it is made from");
            float whiteHigh = AudioMetrics.ShareAbove(white, Rate, 5000f), pinkHigh = AudioMetrics.ShareAbove(pink, Rate, 5000f);
            Assert.AreEqual(0.77f, whiteHigh, 0.05f, "white noise is flat");
            Assert.Less(pinkHigh, 0.3f, "pink noise falls at 3 dB per octave");
            Assert.Less(AudioMetrics.Analyse(pink, Rate).CentroidHz, AudioMetrics.Analyse(white, Rate).CentroidHz * 0.5f);
        }

        [Test]
        public void Dsp_BufferHelpers_Normalise_Fade_AndLoop()
        {
            float[] ramp = new float[1000];
            for (int i = 0; i < ramp.Length; i++) ramp[i] = 0.2f + 0.1f * (float)Math.Sin(i * 0.3);
            Dsp.RemoveDc(ramp);
            Assert.Less(Math.Abs(Dsp.Mean(ramp)), 1e-5f);
            Dsp.Normalise(ramp, 0.9f);
            Assert.AreEqual(0.9f, Dsp.Peak(ramp), 1e-5f);

            float[] flat = new float[2000];
            for (int i = 0; i < flat.Length; i++) flat[i] = 1f;
            Dsp.FadeEdges(flat, 100, 300);
            Assert.AreEqual(0f, flat[0], 1e-6f);
            Assert.AreEqual(0f, flat[flat.Length - 1], 1e-6f);
            Assert.AreEqual(1f, flat[1000], 1e-6f);
            for (int i = 1; i < 100; i++) Assert.GreaterOrEqual(flat[i], flat[i - 1], "fade-in rises");
            for (int i = 1701; i < 2000; i++) Assert.LessOrEqual(flat[i], flat[i - 1], "fade-out falls");

            // A noise take cut dead is not a loop; cross-faded, its end runs straight on into its start.
            NoiseGen noise = new NoiseGen(3u);
            OnePole smooth = new OnePole(); smooth.SetCutoff(800f, Rate);
            float[] take = new float[12000];
            for (int i = 0; i < take.Length; i++) take[i] = smooth.Low(noise.White());
            float[] loop = Dsp.LoopCrossfade(take, 8000, 2000);
            Assert.AreEqual(8000, loop.Length);
            // The loop ends with take[7999] and begins with (almost exactly) take[8000]: a continuation, not a cut.
            Assert.AreEqual(take[8000], loop[0], Math.Abs(take[8000]) * 0.1f + 0.002f);
            Assert.Less(AudioMetrics.LoopSeamRatio(loop), 3f);
            for (int i = 2000; i < 8000; i++) Assert.AreEqual(take[i], loop[i], "outside the cross-fade the take is untouched");
        }

        [Test]
        public void Dsp_Delay_And_Reverb_AreStable()
        {
            DelayLine delay = new DelayLine(1000);
            for (int i = 0; i < 500; i++) delay.Write(i);
            Assert.AreEqual(499f, delay.Read(1f), 1e-4f);
            Assert.AreEqual(400f, delay.Read(100f), 1e-4f);
            Assert.AreEqual(399.5f, delay.Read(100.5f), 1e-3f, "fractional delays interpolate");
            Assert.AreEqual(499f, delay.Read(0f), 1e-4f, "delays shorter than one sample are clamped");
            Assert.AreEqual(1000, delay.Capacity);

            // An impulse into the reverberator rings, decays and never blows up.
            SchroederReverb reverb = new SchroederReverb(Rate, 0.85f, 0.3f);
            float early = 0f, late = 0f, peak = 0f;
            double side = 0.0;
            for (int i = 0; i < Rate * 6; i++)
            {
                reverb.Process(i == 0 ? 1f : 0f, out float l, out float r);
                Assert.IsFalse(float.IsNaN(l) || float.IsNaN(r));
                float a = Math.Max(Math.Abs(l), Math.Abs(r));
                peak = Math.Max(peak, a);
                if (i < Rate / 2) early = Math.Max(early, a);
                if (i >= Rate * 5) late = Math.Max(late, a);
                side += (l - r) * (l - r);
            }
            Assert.Greater(early, 0f, "the reverberator produced nothing");
            Assert.Less(peak, 1f);
            Assert.Less(late, early * 0.01f, "the tail must die away");
            Assert.Greater(side, 0.0, "left and right tails differ (stereo spread)");

            // The block form used by the music engine matches the per-sample form.
            SchroederReverb one = new SchroederReverb(Rate, 0.7f, 0.4f), block = new SchroederReverb(Rate, 0.7f, 0.4f);
            NoiseGen noise = new NoiseGen(11u);
            float[] input = new float[256], left = new float[256], right = new float[256];
            for (int round = 0; round < 20; round++)
            {
                for (int i = 0; i < input.Length; i++) input[i] = noise.White();
                block.ProcessBlock(input, left, right, input.Length);
                for (int i = 0; i < input.Length; i++)
                {
                    one.Process(input[i], out float l, out float r);
                    Assert.AreEqual(l, left[i], 1e-5f);
                    Assert.AreEqual(r, right[i], 1e-5f);
                }
            }
        }

        [Test]
        public void Canvas_Layers_Envelopes_AndFinish_BehaveAsDocumented()
        {
            // A plain tone, finished: normalised, faded at both ends, the right length and pitch.
            Canvas tone = new Canvas(Rate, 0.5f, 1UL);
            tone.Tone(Wave.Sine, 0f, 0.5f, 1000f, Env.Flat, 0.3f);
            float[] s = tone.Finish();
            Assert.AreEqual(0.5f, s.Length / (float)Rate, 0.01f);
            Assert.AreEqual(0.9f, Dsp.Peak(s), 0.01f);
            Assert.Less(Math.Abs(s[0]), 0.001f);
            Assert.Less(Math.Abs(s[s.Length - 1]), 0.001f);
            Assert.AreEqual(2000f, AudioMetrics.Analyse(s, Rate).ZeroCrossingsPerSecond, 40f, "a 1 kHz sine crosses zero 2000 times a second");

            // A percussive envelope decays; a swell grows.
            Canvas perc = new Canvas(Rate, 0.4f, 2UL);
            perc.Noise(NoiseColour.White, 0f, 0.4f, FilterMode.LowPass, 3000f, 0.7f, Env.Perc(0.002f, 0.04f), 1f);
            float[] p = perc.Finish(11000f, 0.9f);
            Assert.Greater(Rms(p, 0, p.Length / 4), Rms(p, p.Length / 2, p.Length) * 5f);
            Canvas swell = new Canvas(Rate, 0.4f, 2UL);
            swell.Noise(NoiseColour.White, 0f, 0.4f, FilterMode.LowPass, 3000f, 0.7f, Env.Swell(2f, 0.02f), 1f);
            float[] w = swell.Finish();
            Assert.Greater(Rms(w, w.Length / 2, w.Length), Rms(w, 0, w.Length / 4) * 3f);

            // The roll-off in Finish removes what lies above it.
            Canvas bright = new Canvas(Rate, 0.3f, 3UL);
            bright.Noise(NoiseColour.White, 0f, 0.3f, FilterMode.HighPass, 200f, 0.7f, Env.Flat, 1f);
            Assert.Less(AudioMetrics.ShareAbove(bright.Finish(3000f), Rate, 8000f), 0.01f);

            // A loop canvas gives a seamless period, whatever is painted on it.
            Canvas loop = new Canvas(Rate, 1f, 4UL, true);
            loop.Tone(Wave.Saw, 0f, 1f, 123.4f, Env.Flat, 0.4f, Lfo.Sine(5.3f, 0.2f), Lfo.Sine(3.1f, 0.5f));
            loop.Noise(NoiseColour.Pink, 0f, 1f, FilterMode.BandPass, 1500f, 1f, Env.Flat, 0.4f, Lfo.Sine(0.7f, 0.4f));
            loop.Reverb(0.2f, 0.7f, 0.5f);
            float[] l = loop.Finish(8000f);
            Assert.AreEqual(Rate, l.Length, "a loop keeps its exact length");
            Assert.LessOrEqual(Math.Abs(l[0] - l[l.Length - 1]), MaxStep(l, 1));
            Assert.Less(AudioMetrics.LoopSeamRatio(l), 3f);

            // The same seed gives the same canvas; another seed gives other noise.
            Func<ulong, ulong> render = seed =>
            {
                Canvas c = new Canvas(Rate, 0.2f, seed);
                c.Noise(NoiseColour.Pink, 0f, 0.2f, FilterMode.BandPass, 2000f, 1f, Env.Hann, 1f);
                c.Crackle(0f, 0.2f, 40f, 3000f, 3f, Env.Flat, 0.5f);
                return AudioMetrics.Hash(c.Finish());
            };
            Assert.AreEqual(render(42UL), render(42UL));
            Assert.AreNotEqual(render(42UL), render(43UL));
        }

        [Test]
        public void AudioMetrics_MeasureKnownSignals()
        {
            float[] sine = new float[Rate];
            for (int i = 0; i < sine.Length; i++) sine[i] = 0.5f * (float)Math.Sin(2.0 * Math.PI * 1000.0 * i / Rate);
            AudioStats s = AudioMetrics.Analyse(sine, Rate);
            Assert.AreEqual(1f, s.Seconds, 1e-4f);
            Assert.AreEqual(0.5f, s.Peak, 1e-3f);
            Assert.AreEqual(0.3536f, s.Rms, 1e-3f);
            Assert.AreEqual(3.01f, s.CrestDb, 0.05f);
            Assert.AreEqual(1000f, s.CentroidHz, 15f);
            Assert.AreEqual(2000f, s.ZeroCrossingsPerSecond, 3f);
            Assert.Less(s.HighShare, 1e-4f);
            Assert.Less(s.LowShare, 1e-4f);
            Assert.AreEqual(-9.03f, s.LoudnessDb, 0.3f, "a half-scale sine at 1 kHz, where the A-weighting is 0 dB");
            Assert.AreEqual(1f, AudioMetrics.AWeight(1000f), 0.01f);
            Assert.Less(AudioMetrics.AWeight(50f), 0.002f, "A-weighting discounts deep bass by about 30 dB");

            float[] high = new float[Rate];
            for (int i = 0; i < high.Length; i++) high[i] = (float)Math.Sin(2.0 * Math.PI * 10000.0 * i / Rate);
            Assert.Greater(AudioMetrics.Analyse(high, Rate).HighShare, 0.99f);
            Assert.Greater(AudioMetrics.ShareAbove(high, Rate, 9000f), 0.99f);
            Assert.Less(AudioMetrics.ShareAbove(high, Rate, 11000f), 0.01f);
            for (int i = 0; i < high.Length; i++) high[i] += 0.25f;
            Assert.AreEqual(0.25f, AudioMetrics.Analyse(high, Rate).Dc, 1e-3f);

            Assert.AreNotEqual(AudioMetrics.Hash(sine), AudioMetrics.Hash(high));
            Assert.AreEqual(AudioMetrics.Hash(sine), AudioMetrics.Hash((float[])sine.Clone()));
            Assert.Less(AudioMetrics.LoopSeamRatio(sine), 1.5f, "a whole number of cycles loops perfectly");
            float[] cut = new float[Rate / 2 + 11];
            Array.Copy(sine, cut, cut.Length);
            cut[cut.Length - 1] = 0.5f; cut[0] = -0.5f;
            Assert.Greater(AudioMetrics.LoopSeamRatio(cut), 10f, "a jump at the wrap is reported");
        }
    }
}
