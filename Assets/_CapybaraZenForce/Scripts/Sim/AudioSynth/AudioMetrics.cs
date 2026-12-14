using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>Objective measurements of a rendered sound (see <see cref="AudioMetrics.Analyse"/>).</summary>
    public struct AudioStats
    {
        public float Seconds;
        public float Peak;            // absolute peak, linear
        public float Rms;             // root mean square, linear
        public float CrestDb;         // peak-to-RMS ratio in decibels
        public float CentroidHz;      // power-weighted mean frequency ("brightness")
        public float HighShare;       // fraction of spectral power above 8 kHz
        public float LowShare;        // fraction of spectral power below 200 Hz (inaudible on small speakers)
        public float LoudnessDb;      // A-weighted level of the loudest 46 ms frame, dB re full scale
        public float Dc;              // mean sample value
        public float ZeroCrossingsPerSecond;
    }

    /// <summary>
    /// Measurement helpers used by the test-suite and the bake tool to catch silent, clipped, harsh
    /// or DC-offset audio without anybody having to listen to it. Not used at run time.
    /// </summary>
    public static class AudioMetrics
    {
        public static AudioStats Analyse(float[] mono, int sampleRate, float highHz = 8000f)
        {
            AudioStats s = new AudioStats();
            int n = mono.Length;
            if (n == 0) return s;
            s.Seconds = n / (float)sampleRate;
            s.Peak = Dsp.Peak(mono);
            s.Rms = Dsp.Rms(mono);
            s.CrestDb = s.Rms > 1e-9f ? 20f * MathF.Log10(s.Peak / s.Rms) : 0f;
            s.Dc = Dsp.Mean(mono);
            int crossings = 0;
            for (int i = 1; i < n; i++)
                if ((mono[i - 1] < 0f) != (mono[i] < 0f)) crossings++;
            s.ZeroCrossingsPerSecond = crossings / s.Seconds;

            const int size = 2048;
            float[] power = PowerSpectrum(mono, size, out float loudestFrame, sampleRate);
            double total = 0.0, weighted = 0.0, high = 0.0, low = 0.0;
            float binHz = sampleRate / (float)size;
            for (int k = 1; k < power.Length; k++)
            {
                float f = k * binHz;
                total += power[k];
                weighted += power[k] * f;
                if (f >= highHz) high += power[k];
                if (f < 200f) low += power[k];
            }
            if (total > 0.0)
            {
                s.CentroidHz = (float)(weighted / total);
                s.HighShare = (float)(high / total);
                s.LowShare = (float)(low / total);
            }
            s.LoudnessDb = loudestFrame > 1e-12f ? 10f * MathF.Log10(loudestFrame) : -120f;
            return s;
        }

        /// <summary>Fraction of spectral power at or above <paramref name="hz"/>.</summary>
        public static float ShareAbove(float[] mono, int sampleRate, float hz)
        {
            float[] power = PowerSpectrum(mono, 2048);
            double total = 0.0, high = 0.0;
            float binHz = sampleRate / 2048f;
            for (int k = 1; k < power.Length; k++)
            {
                total += power[k];
                if (k * binHz >= hz) high += power[k];
            }
            return total > 0.0 ? (float)(high / total) : 0f;
        }

        /// <summary>
        /// Welch-averaged power spectrum (Hann window, half-overlapping frames of <paramref name="size"/>
        /// samples, which must be a power of two). Returns size / 2 + 1 bins.
        /// </summary>
        public static float[] PowerSpectrum(float[] mono, int size) => PowerSpectrum(mono, size, out _, 44100);

        /// <summary>
        /// As <see cref="PowerSpectrum(float[], int)"/>, and also reports the A-weighted mean-square level
        /// of the loudest frame (1.0 = a full-scale square wave at 1 kHz) as a simple loudness proxy.
        /// </summary>
        public static float[] PowerSpectrum(float[] mono, int size, out float loudestFrame, int sampleRate = 44100)
        {
            int half = size / 2;
            float[] power = new float[half + 1];
            float[] re = new float[size], im = new float[size];
            float[] weight = new float[half + 1];
            for (int k = 1; k <= half; k++) weight[k] = AWeight(k * (float)sampleRate / size);
            // Parseval for a Hann window (mean square 0.375), one-sided spectrum.
            float norm = 2f / ((float)size * size * 0.375f);
            int hop = half;
            int frames = 0;
            loudestFrame = 0f;
            for (int start = 0; ; start += hop)
            {
                for (int i = 0; i < size; i++)
                {
                    int j = start + i;
                    float w = 0.5f - 0.5f * MathF.Cos(Dsp.Tau * i / size);
                    re[i] = j < mono.Length ? mono[j] * w : 0f;
                    im[i] = 0f;
                }
                Fft(re, im);
                double weighted = 0.0;
                for (int k = 0; k <= half; k++)
                {
                    float p = re[k] * re[k] + im[k] * im[k];
                    power[k] += p;
                    weighted += p * weight[k];
                }
                float level = (float)(weighted * norm);
                if (level > loudestFrame) loudestFrame = level;
                frames++;
                if (start + size >= mono.Length) break;
            }
            for (int k = 0; k <= half; k++) power[k] /= frames;
            return power;
        }

        /// <summary>A-weighting as a power gain (1.0 at 1 kHz).</summary>
        public static float AWeight(float hz)
        {
            double f2 = (double)hz * hz;
            double ra = 148693636.0 * f2 * f2 /
                        ((f2 + 424.36) * Math.Sqrt((f2 + 11599.29) * (f2 + 544496.41)) * (f2 + 148693636.0));
            double gain = ra * 1.2589; // +2 dB so that 1 kHz is unity
            return (float)(gain * gain);
        }

        /// <summary>In-place radix-2 FFT; the arrays must have the same power-of-two length.</summary>
        public static void Fft(float[] re, float[] im)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    float tr = re[i]; re[i] = re[j]; re[j] = tr;
                    float ti = im[i]; im[i] = im[j]; im[j] = ti;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = -2.0 * Math.PI / len;
                float wr = (float)Math.Cos(angle), wi = (float)Math.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    float cr = 1f, ci = 0f;
                    int halfLen = len >> 1;
                    for (int k = 0; k < halfLen; k++)
                    {
                        int a = i + k, b = a + halfLen;
                        float xr = re[b] * cr - im[b] * ci;
                        float xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        float ncr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = ncr;
                    }
                }
            }
        }

        /// <summary>
        /// Size of the jump from the last sample of a loop back to its first, divided by the
        /// root-mean-square step between neighbouring samples. Values around one or below mean the
        /// seam is indistinguishable from the rest of the waveform.
        /// </summary>
        public static float LoopSeamRatio(float[] loop)
        {
            int n = loop.Length;
            if (n < 4) return 0f;
            double sum = 0.0;
            for (int i = 1; i < n; i++) { double d = loop[i] - loop[i - 1]; sum += d * d; }
            double rmsStep = Math.Sqrt(sum / (n - 1));
            double seam = Math.Abs(loop[0] - loop[n - 1]);
            return rmsStep > 1e-12 ? (float)(seam / rmsStep) : (seam > 1e-9 ? float.PositiveInfinity : 0f);
        }

        /// <summary>64-bit FNV-1a hash of the sample bits: a cheap fingerprint for determinism tests.</summary>
        public static ulong Hash(float[] samples)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < samples.Length; i++)
            {
                uint bits = (uint)BitConverter.SingleToInt32Bits(samples[i]);
                h ^= bits; h = unchecked(h * 1099511628211UL);
            }
            return h;
        }
    }
}
