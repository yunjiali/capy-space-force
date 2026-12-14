using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using CapybaraZenForce.Sim.AudioSynth;

namespace CapybaraZenForce.Tools.AudioBake
{
    /// <summary>
    /// Bakes the procedural audio to WAV files and prints objective measurements. Nobody can listen
    /// in a headless container, so this is how harsh, silent, clipped or DC-offset sounds are caught.
    ///
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- sfx Tools/Bake/AudioBake/out/sfx
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- music Tools/Bake/AudioBake/out/music 30
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- demo Tools/Bake/AudioBake/out/demo   (cross-fade, intensity sweep, Zen toggle)
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- report            (plain text)
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- report markdown   (tables for REPORT.md)
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- speed             (real-time factor of MusicEngine.Read)
    ///   dotnet run -c Release --project Tools/Bake/AudioBake -- describe menu     (the composed notes, bar by bar)
    ///
    /// Directories named "out" under Tools are git-ignored: never commit the WAV files.
    /// </summary>
    internal static class Program
    {
        private const int SampleRate = 44100;

        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length == 0) return Usage();
            switch (args[0])
            {
                case "sfx":
                    if (args.Length < 2) return Usage();
                    return BakeSfx(args[1]);
                case "music":
                    if (args.Length < 2) return Usage();
                    return BakeMusic(args[1],
                        args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 30f,
                        args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 1f,
                        args.Length > 4 ? float.Parse(args[4], CultureInfo.InvariantCulture) : 0f);
                case "demo":
                    if (args.Length < 2) return Usage();
                    return BakeDemos(args[1]);
                case "report":
                    return Report(args.Length > 1 && args[1].TrimStart('-') == "markdown");
                case "speed":
                    return Speed();
                case "describe":
                    foreach (string id in MusicEngine.TrackIds)
                        if (args.Length < 2 || args[1] == id) Console.WriteLine(MusicEngine.Describe(id));
                    return 0;
                default:
                    return Usage();
            }
        }

        private static int Usage()
        {
            Console.Error.WriteLine("usage: czf-audiobake sfx <outDir>");
            Console.Error.WriteLine("       czf-audiobake music <outDir> [seconds=30] [intensity=1] [zenBlend=0]");
            Console.Error.WriteLine("       czf-audiobake demo <outDir>");
            Console.Error.WriteLine("       czf-audiobake report [markdown]");
            Console.Error.WriteLine("       czf-audiobake speed");
            Console.Error.WriteLine("       czf-audiobake describe [trackId]");
            return 2;
        }

        // ------------------------------------------------------------------ baking

        private static int BakeSfx(string outDir)
        {
            Directory.CreateDirectory(outDir);
            Stopwatch watch = Stopwatch.StartNew();
            double seconds = 0.0;
            foreach (string id in SfxLibrary.Ids)
            {
                float[] samples = SfxLibrary.Render(id, SampleRate);
                seconds += samples.Length / (double)SampleRate;
                WriteWav(Path.Combine(outDir, id + ".wav"), samples, SampleRate, 1);
            }
            watch.Stop();
            Console.WriteLine($"Wrote {SfxLibrary.Ids.Count} sound effects ({seconds:F1} s of audio) to {outDir} in {watch.Elapsed.TotalSeconds:F2} s.");
            return 0;
        }

        private static int BakeMusic(string outDir, float seconds, float intensity, float zen)
        {
            Directory.CreateDirectory(outDir);
            foreach (string id in MusicEngine.TrackIds)
            {
                float[] stereo = RenderMusic(id, seconds, intensity, zen);
                WriteWav(Path.Combine(outDir, id + ".wav"), stereo, SampleRate, 2);
            }
            Console.WriteLine($"Wrote {MusicEngine.TrackIds.Count} tracks ({seconds:F0} s each, intensity {intensity:F2}, zen {zen:F2}) to {outDir}.");
            return 0;
        }

        /// <summary>
        /// Three short takes that show the engine's behaviour over time, for spectrogram inspection:
        /// a cross-fade between two tracks, Intensity swept from 0 to 1, and Zen Mode switched on and off.
        /// </summary>
        private static int BakeDemos(string outDir)
        {
            Directory.CreateDirectory(outDir);
            const int chunk = 512;
            float[] buffer = new float[chunk * 2];

            // 1. orange_island for 6 s, a 2 s cross-fade into boss, then 6 s of boss.
            {
                MusicEngine engine = new MusicEngine(SampleRate) { Intensity = 0.8f };
                engine.Play("orange_island", 0f);
                float[] take = new float[14 * SampleRate * 2];
                bool switched = false;
                for (int done = 0; done < take.Length / 2; done += chunk)
                {
                    if (!switched && done >= 6 * SampleRate) { engine.Play("boss", 2f); switched = true; }
                    engine.Read(take, done * 2, Math.Min(chunk, take.Length / 2 - done), 2);
                }
                WriteWav(Path.Combine(outDir, "crossfade_orange_island_to_boss.wav"), take, SampleRate, 2);
            }

            // 2. candy_cosmos with Intensity rising linearly from 0 to 1 over 24 s.
            {
                MusicEngine engine = new MusicEngine(SampleRate) { Intensity = 0f };
                engine.Play("candy_cosmos", 0f);
                float[] take = new float[24 * SampleRate * 2];
                for (int done = 0; done < take.Length / 2; done += chunk)
                {
                    engine.Intensity = done / (float)(take.Length / 2);
                    engine.Read(take, done * 2, Math.Min(chunk, take.Length / 2 - done), 2);
                }
                WriteWav(Path.Combine(outDir, "intensity_sweep_candy_cosmos.wav"), take, SampleRate, 2);
            }

            // 3. orange_island at full intensity: 8 s normal, 8 s of Zen Mode, 8 s normal again.
            {
                MusicEngine engine = new MusicEngine(SampleRate) { Intensity = 1f };
                engine.Play("orange_island", 0f);
                float[] take = new float[24 * SampleRate * 2];
                for (int done = 0; done < take.Length / 2; done += chunk)
                {
                    float t = done / (float)SampleRate;
                    engine.ZenBlend = t >= 8f && t < 16f ? 1f : 0f;
                    engine.Read(take, done * 2, Math.Min(chunk, take.Length / 2 - done), 2);
                }
                WriteWav(Path.Combine(outDir, "zen_toggle_orange_island.wav"), take, SampleRate, 2);
            }

            Console.WriteLine($"Wrote 3 demonstration takes to {outDir}.");
            return 0;
        }

        private static float[] RenderMusic(string id, float seconds, float intensity, float zen)
        {
            MusicEngine engine = new MusicEngine(SampleRate) { Intensity = intensity, ZenBlend = zen };
            engine.Play(id, 0f);
            int frames = (int)(seconds * SampleRate);
            float[] stereo = new float[frames * 2];
            const int chunk = 1024;
            for (int done = 0; done < frames; done += chunk)
                engine.Read(stereo, done * 2, Math.Min(chunk, frames - done), 2);
            return stereo;
        }

        private static float[] ToMono(float[] stereo)
        {
            float[] mono = new float[stereo.Length / 2];
            for (int i = 0; i < mono.Length; i++) mono[i] = (stereo[2 * i] + stereo[2 * i + 1]) * 0.5f;
            return mono;
        }

        // ------------------------------------------------------------------ measuring

        private static int Report(bool markdown)
        {
            StringBuilder sb = new StringBuilder();
            SfxHeader(sb, markdown);
            foreach (string id in SfxLibrary.Ids)
            {
                float[] samples = SfxLibrary.Render(id, SampleRate);
                AudioStats s = AudioMetrics.Analyse(samples, SampleRate);
                SfxInfo info = SfxLibrary.Info(id);
                string note = info.Loop ? "loop, seam " + AudioMetrics.LoopSeamRatio(samples).ToString("F2") : "";
                float mixDb = s.LoudnessDb + 20f * MathF.Log10(MathF.Max(info.Volume, 1e-6f));
                if (markdown)
                    sb.AppendLine($"| `{id}` | {info.Bus} | {s.Seconds:F2} | {s.Peak:F2} | {s.Rms:F3} | {s.CrestDb:F1} | {s.CentroidHz:F0} | {s.HighShare * 100f:F2} | {s.LowShare * 100f:F0} | {s.Dc:F4} | {s.ZeroCrossingsPerSecond:F0} | {s.LoudnessDb:F1} | {info.Volume:F2} | {mixDb:F1} | {note} |");
                else
                    sb.AppendLine($"{id,-30}{info.Bus,-9}{s.Seconds,6:F2}{s.Peak,6:F2}{s.Rms,7:F3}{s.CrestDb,7:F1}{s.CentroidHz,8:F0}{s.HighShare * 100f,7:F2}{s.LowShare * 100f,6:F0}{s.Dc,9:F4}{s.ZeroCrossingsPerSecond,7:F0}{s.LoudnessDb,7:F1}{info.Volume,6:F2}{mixDb,7:F1}  {note}");
            }
            sb.AppendLine();

            MusicHeader(sb, markdown);
            StringBuilder bands = new StringBuilder();
            BandHeader(bands, markdown);
            foreach (string id in MusicEngine.TrackIds)
            {
                const float seconds = 20f;
                float[] stereo = RenderMusic(id, seconds, 1f, 0f);
                float[] full = ToMono(stereo);
                BandRow(bands, markdown, id, full);
                AudioStats s = AudioMetrics.Analyse(full, SampleRate);
                AudioStats calm = AudioMetrics.Analyse(ToMono(RenderMusic(id, seconds, 0f, 0f)), SampleRate);
                float[] zenMono = ToMono(RenderMusic(id, seconds, 1f, 1f));
                AudioStats zen = AudioMetrics.Analyse(zenMono, SampleRate);
                // Zen Mode is judged by the energy left above 2 kHz: the centroid is a poor guide because Zen
                // also removes the kick and most of the bass, which pulls the centroid the other way.
                float brightShare = AudioMetrics.ShareAbove(full, SampleRate, 2000f);
                float zenBrightShare = AudioMetrics.ShareAbove(zenMono, SampleRate, 2000f);
                float brightRms = s.Rms * MathF.Sqrt(brightShare);
                float zenBrightRms = zen.Rms * MathF.Sqrt(zenBrightShare);
                float zenBrightDb = 20f * MathF.Log10(MathF.Max(zenBrightRms, 1e-9f) / MathF.Max(brightRms, 1e-9f));
                float stereoPeak = Dsp.Peak(stereo);
                if (markdown)
                    sb.AppendLine($"| `{id}` | {MusicEngine.Tempo(id):F0} | {MusicEngine.LoopSeconds(id):F1} | {stereoPeak:F2} | {s.Rms:F3} | {s.CrestDb:F1} | {s.CentroidHz:F0} | {s.HighShare * 100f:F2} | {s.LowShare * 100f:F0} | {s.Dc:F4} | {s.ZeroCrossingsPerSecond:F0} | {calm.Rms:F3} | {zen.Rms:F3} | {brightShare * 100f:F1} | {zenBrightShare * 100f:F1} | {zenBrightDb:F1} |");
                else
                    sb.AppendLine($"{id,-20}{MusicEngine.Tempo(id),5:F0}{MusicEngine.LoopSeconds(id),7:F1}{stereoPeak,6:F2}{s.Rms,7:F3}{s.CrestDb,7:F1}{s.CentroidHz,8:F0}{s.HighShare * 100f,7:F2}{s.LowShare * 100f,6:F0}{s.Dc,9:F4}{s.ZeroCrossingsPerSecond,7:F0}{calm.Rms,8:F3}{zen.Rms,8:F3}{brightShare * 100f,8:F1}{zenBrightShare * 100f,8:F1}{zenBrightDb,8:F1}");
            }
            sb.AppendLine();
            sb.Append(bands);
            Console.Write(sb.ToString());
            return 0;
        }

        private static readonly float[] BandEdges = { 0f, 100f, 200f, 400f, 800f, 1600f, 3200f, 6400f, 12800f, 22050f };

        private static void BandHeader(StringBuilder sb, bool markdown)
        {
            if (markdown)
            {
                sb.AppendLine("### Music: octave-band balance");
                sb.AppendLine();
                sb.AppendLine("Power in each band relative to the whole signal, in dB (first 20 s, intensity 1, no Zen).");
                sb.AppendLine();
                sb.AppendLine("| track | < 100 Hz | 100–200 | 200–400 | 400–800 | 800–1.6 k | 1.6–3.2 k | 3.2–6.4 k | 6.4–12.8 k | > 12.8 k |");
                sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            }
            else
            {
                sb.AppendLine("== Music: octave-band balance (dB relative to the whole signal; upper band edge in Hz) ==");
                sb.Append($"{"track",-20}");
                for (int b = 1; b < BandEdges.Length; b++) sb.Append($"{BandEdges[b],8:F0}");
                sb.AppendLine();
            }
        }

        private static void BandRow(StringBuilder sb, bool markdown, string id, float[] mono)
        {
            const int size = 8192;
            float[] power = AudioMetrics.PowerSpectrum(mono, size);
            double[] sums = new double[BandEdges.Length - 1];
            double total = 0.0;
            for (int k = 1; k < power.Length; k++)
            {
                float hz = k * (float)SampleRate / size;
                int band = 0;
                while (band < sums.Length - 1 && hz >= BandEdges[band + 1]) band++;
                sums[band] += power[k];
                total += power[k];
            }
            sb.Append(markdown ? $"| `{id}` |" : $"{id,-20}");
            for (int b = 0; b < sums.Length; b++)
            {
                double db = 10.0 * Math.Log10(Math.Max(sums[b] / Math.Max(total, 1e-30), 1e-12));
                sb.Append(markdown ? $" {db:F1} |" : $"{db,8:F1}");
            }
            sb.AppendLine();
        }

        private static void SfxHeader(StringBuilder sb, bool markdown)
        {
            if (markdown)
            {
                sb.AppendLine("### Sound effects");
                sb.AppendLine();
                sb.AppendLine("Mono, 44.1 kHz. *loudness dBA* is the A-weighted level of the loudest 46 ms frame; *mix dBA* is the same with the suggested `Volume` applied.");
                sb.AppendLine();
                sb.AppendLine("| id | bus | seconds | peak | RMS | crest dB | centroid Hz | ≥ 8 kHz % | < 200 Hz % | DC | zero-cross /s | loudness dBA | volume | mix dBA | notes |");
                sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|");
            }
            else
            {
                sb.AppendLine("== Sound effects (mono, 44.1 kHz) ==");
                sb.AppendLine($"{"id",-30}{"bus",-9}{"sec",6}{"peak",6}{"rms",7}{"crest",7}{"centr",8}{">8k%",7}{"<200%",6}{"dc",9}{"zc/s",7}{"dBA",7}{"vol",6}{"mix",7}  notes");
            }
        }

        private static void MusicHeader(StringBuilder sb, bool markdown)
        {
            if (markdown)
            {
                sb.AppendLine("### Music");
                sb.AppendLine();
                sb.AppendLine("First 20 s of each track from a fresh engine, stereo folded to mono for the spectrum; intensity 1 and no Zen unless a column says otherwise. *peak* is the stereo sample peak.");
                sb.AppendLine();
                sb.AppendLine("| track | BPM | loop s | peak | RMS | crest dB | centroid Hz | ≥ 8 kHz % | < 200 Hz % | DC | zero-cross /s | RMS at intensity 0 | RMS in Zen | ≥ 2 kHz % | ≥ 2 kHz % in Zen | Zen change above 2 kHz, dB |");
                sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
            }
            else
            {
                sb.AppendLine("== Music (first 20 s, stereo folded to mono for the spectrum; intensity 1 unless stated) ==");
                sb.AppendLine($"{"track",-20}{"bpm",5}{"loop",7}{"peak",6}{"rms",7}{"crest",7}{"centr",8}{">8k%",7}{"<200%",6}{"dc",9}{"zc/s",7}{"rms@I0",8}{"rmsZen",8}{">2k%",8}{"zen>2k%",8}{"zenHFdB",8}");
            }
        }

        /// <summary>Measures how much faster than real time the music engine renders (44.1 kHz stereo, one core).</summary>
        private static int Speed()
        {
            const float seconds = 30f;
            int frames = (int)(seconds * SampleRate);
            float[] buffer = new float[1024 * 2];
            Console.WriteLine($"{"track",-20}{"x real time",12}   (intensity 1, zen 0.5, {seconds:F0} s at 44.1 kHz stereo, 1024-frame reads)");
            double worst = double.MaxValue;
            foreach (string id in MusicEngine.TrackIds)
            {
                MusicEngine engine = new MusicEngine(SampleRate) { Intensity = 1f, ZenBlend = 0.5f };
                engine.Play(id, 0f);
                for (int i = 0; i < 20; i++) engine.Read(buffer, 0, 1024, 2); // warm up the JIT
                Stopwatch watch = Stopwatch.StartNew();
                for (int done = 0; done < frames; done += 1024) engine.Read(buffer, 0, 1024, 2);
                watch.Stop();
                double factor = seconds / watch.Elapsed.TotalSeconds;
                if (factor < worst) worst = factor;
                Console.WriteLine($"{id,-20}{factor,12:F1}");
            }
            Console.WriteLine($"slowest track: {worst:F1}x real time");

            // Reference points: the fixed cost of the master effects, and the worst case of two tracks cross-fading.
            MusicEngine idle = new MusicEngine(SampleRate);
            Stopwatch idleWatch = Stopwatch.StartNew();
            for (int done = 0; done < frames; done += 1024) idle.Read(buffer, 0, 1024, 2);
            idleWatch.Stop();
            Console.WriteLine($"{"(no track)",-20}{seconds / idleWatch.Elapsed.TotalSeconds,12:F1}");

            MusicEngine cross = new MusicEngine(SampleRate) { Intensity = 1f, ZenBlend = 0.5f };
            cross.Play("boss", 0f);
            for (int i = 0; i < 200; i++) cross.Read(buffer, 0, 1024, 2);
            cross.Play("boss_final", 600f); // a fade far longer than the measurement keeps both decks running
            Stopwatch crossWatch = Stopwatch.StartNew();
            for (int done = 0; done < frames; done += 1024) cross.Read(buffer, 0, 1024, 2);
            crossWatch.Stop();
            Console.WriteLine($"{"(cross-fading)",-20}{seconds / crossWatch.Elapsed.TotalSeconds,12:F1}");
            return 0;
        }

        /// <summary>Writes interleaved float samples as a 16-bit PCM WAV file.</summary>
        private static void WriteWav(string path, float[] samples, int sampleRate, int channels)
        {
            using (FileStream stream = File.Create(path))
            using (BinaryWriter w = new BinaryWriter(stream))
            {
                int dataBytes = samples.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataBytes);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)channels);
                w.Write(sampleRate);
                w.Write(sampleRate * channels * 2);
                w.Write((short)(channels * 2));
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    float x = samples[i];
                    if (x > 1f) x = 1f; else if (x < -1f) x = -1f;
                    w.Write((short)MathF.Round(x * 32767f));
                }
            }
        }
    }
}
