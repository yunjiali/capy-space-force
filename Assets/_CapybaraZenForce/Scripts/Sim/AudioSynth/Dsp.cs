using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>Basic oscillator shapes. Saw, Square and Pulse are band-limited with PolyBLEP.</summary>
    public enum Wave { Sine, Triangle, Saw, Square, Pulse }

    public enum FilterMode { LowPass, HighPass, BandPass }

    public enum NoiseColour { White, Pink }

    /// <summary>
    /// Engine-free DSP building blocks shared by the offline sound-effect renderer and the real-time
    /// music engine. Nothing here touches UnityEngine, allocates per sample, or reads a clock.
    /// </summary>
    public static class Dsp
    {
        public const float Tau = 6.28318530717959f;

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Equal-tempered pitch: MIDI note 69 is A4 = 440 Hz.</summary>
        public static float MidiToHz(float midi) => 440f * MathF.Pow(2f, (midi - 69f) / 12f);

        public static float DbToGain(float db) => MathF.Pow(10f, db / 20f);
        public static float GainToDb(float gain) => 20f * MathF.Log10(gain < 1e-9f ? 1e-9f : gain);

        /// <summary>
        /// Polynomial band-limited step residual. <paramref name="t"/> is the oscillator phase in
        /// [0, 1) and <paramref name="dt"/> the phase increment per sample.
        /// </summary>
        public static float PolyBlep(float t, float dt)
        {
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        /// <summary>One sample of an oscillator at <paramref name="phase"/> (cycles, [0, 1)).</summary>
        public static float Oscillator(Wave wave, float phase, float dt, float pulseWidth = 0.5f)
        {
            switch (wave)
            {
                case Wave.Sine:
                    return MathF.Sin(phase * Tau);
                case Wave.Triangle:
                    // Harmonics of a triangle fall off at 12 dB per octave, so the naive shape aliases very little.
                    return 1f - 4f * MathF.Abs(phase - 0.5f);
                case Wave.Saw:
                    return 2f * phase - 1f - PolyBlep(phase, dt);
                case Wave.Square:
                    pulseWidth = 0.5f;
                    goto case Wave.Pulse;
                case Wave.Pulse:
                {
                    float s = phase < pulseWidth ? 1f : -1f;
                    s += PolyBlep(phase, dt);
                    float t2 = phase + 1f - pulseWidth;
                    if (t2 >= 1f) t2 -= 1f;
                    s -= PolyBlep(t2, dt);
                    return s - (2f * pulseWidth - 1f); // remove the DC offset of an asymmetric pulse
                }
                default:
                    return 0f;
            }
        }

        /// <summary>Smooth saturation (hyperbolic tangent): linear for small signals, never exceeds ±1.</summary>
        public static float SoftClip(float x) => MathF.Tanh(x);

        /// <summary>
        /// Soft limiter used on the music master: transparent below <paramref name="knee"/>, then a
        /// smooth rational curve that approaches but never reaches ±1.
        /// </summary>
        public static float SoftLimit(float x, float knee = 0.7f)
        {
            float a = x < 0f ? -x : x;
            if (a <= knee) return x;
            float span = 1f - knee;
            float t = (a - knee) / span;
            float y = knee + span * (t / (1f + t));
            return x < 0f ? -y : y;
        }

        // ------------------------------------------------------------------ buffer helpers

        public static float Peak(float[] buffer)
        {
            float peak = 0f;
            for (int i = 0; i < buffer.Length; i++) { float a = MathF.Abs(buffer[i]); if (a > peak) peak = a; }
            return peak;
        }

        public static float Rms(float[] buffer)
        {
            if (buffer.Length == 0) return 0f;
            double sum = 0.0;
            for (int i = 0; i < buffer.Length; i++) sum += (double)buffer[i] * buffer[i];
            return (float)Math.Sqrt(sum / buffer.Length);
        }

        public static float Mean(float[] buffer)
        {
            if (buffer.Length == 0) return 0f;
            double sum = 0.0;
            for (int i = 0; i < buffer.Length; i++) sum += buffer[i];
            return (float)(sum / buffer.Length);
        }

        /// <summary>Scales the buffer so that its absolute peak equals <paramref name="targetPeak"/>.</summary>
        public static void Normalise(float[] buffer, float targetPeak = 0.9f)
        {
            float peak = Peak(buffer);
            if (peak < 1e-9f) return;
            float g = targetPeak / peak;
            for (int i = 0; i < buffer.Length; i++) buffer[i] *= g;
        }

        /// <summary>Subtracts the mean so that the buffer carries no DC offset.</summary>
        public static void RemoveDc(float[] buffer)
        {
            float mean = Mean(buffer);
            for (int i = 0; i < buffer.Length; i++) buffer[i] -= mean;
        }

        /// <summary>Raised-cosine fade-in and fade-out so that a one-shot never starts or stops with a click.</summary>
        public static void FadeEdges(float[] buffer, int fadeInSamples, int fadeOutSamples)
        {
            int n = buffer.Length;
            if (fadeInSamples > n / 2) fadeInSamples = n / 2;
            if (fadeOutSamples > n / 2) fadeOutSamples = n / 2;
            for (int i = 0; i < fadeInSamples; i++)
                buffer[i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / fadeInSamples);
            for (int i = 0; i < fadeOutSamples; i++)
                buffer[n - 1 - i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / fadeOutSamples);
        }

        /// <summary>
        /// Makes a seamless loop of <paramref name="loopLength"/> samples from a longer take by
        /// cross-fading the material that follows the loop point into the start of the loop with
        /// equal-power curves (the right choice for uncorrelated material such as noise).
        /// </summary>
        public static float[] LoopCrossfade(float[] source, int loopLength, int fadeLength)
        {
            if (loopLength > source.Length) loopLength = source.Length;
            if (fadeLength > source.Length - loopLength) fadeLength = source.Length - loopLength;
            if (fadeLength > loopLength) fadeLength = loopLength;
            float[] loop = new float[loopLength];
            Array.Copy(source, loop, loopLength);
            for (int i = 0; i < fadeLength; i++)
            {
                float u = (i + 0.5f) / fadeLength;
                float fadeIn = MathF.Sin(u * MathF.PI * 0.5f);
                float fadeOut = MathF.Cos(u * MathF.PI * 0.5f);
                loop[i] = source[i] * fadeIn + source[loopLength + i] * fadeOut;
            }
            return loop;
        }
    }

    /// <summary>One-pole (6 dB per octave) low-pass; the high-pass is the input minus the low-pass.</summary>
    public struct OnePole
    {
        public float A;
        public float Z;

        public void SetCutoff(float hz, float sampleRate)
        {
            float x = Dsp.Tau * hz / sampleRate;
            A = x > 20f ? 1f : (x > 0f ? 1f - MathF.Exp(-x) : 0f); // NaN and negatives freeze the filter rather than poison it
        }

        public float Low(float x) { Z += A * (x - Z); return Z; }
        public float High(float x) { Z += A * (x - Z); return x - Z; }
    }

    /// <summary>
    /// Topology-preserving state-variable filter (12 dB per octave). Stable for any cut-off below
    /// Nyquist and well behaved when the cut-off is modulated every sample.
    /// </summary>
    public struct Svf
    {
        private float _a1, _a2, _a3, _k;
        private float _ic1, _ic2;

        public void Set(float hz, float q, float sampleRate)
        {
            float limit = sampleRate * 0.45f;
            if (hz > limit) hz = limit;
            if (!(hz >= 10f)) hz = 10f; // also catches NaN
            if (!(q >= 0.3f)) q = 0.3f;
            float g = MathF.Tan(MathF.PI * hz / sampleRate);
            _k = 1f / q;
            _a1 = 1f / (1f + g * (g + _k));
            _a2 = g * _a1;
            _a3 = g * _a2;
        }

        public float Process(float x, FilterMode mode)
        {
            float v3 = x - _ic2;
            float v1 = _a1 * _ic1 + _a2 * v3;
            float v2 = _ic2 + _a2 * _ic1 + _a3 * v3;
            _ic1 = 2f * v1 - _ic1;
            _ic2 = 2f * v2 - _ic2;
            switch (mode)
            {
                case FilterMode.LowPass: return v2;
                case FilterMode.BandPass: return v1 * _k; // unity gain at the centre frequency
                default: return x - _k * v1 - v2;
            }
        }

        public float Low(float x)
        {
            float v3 = x - _ic2;
            float v1 = _a1 * _ic1 + _a2 * v3;
            float v2 = _ic2 + _a2 * _ic1 + _a3 * v3;
            _ic1 = 2f * v1 - _ic1;
            _ic2 = 2f * v2 - _ic2;
            return v2;
        }

        public void Reset() { _ic1 = 0f; _ic2 = 0f; }
    }

    /// <summary>Removes DC with a gentle first-order high-pass (y[n] = x[n] − x[n−1] + R·y[n−1]).</summary>
    public struct DcBlocker
    {
        private float _x1, _y1;
        public float R;

        public void SetCutoff(float hz, float sampleRate) { R = 1f - Dsp.Tau * hz / sampleRate; if (R < 0.9f) R = 0.9f; }

        public float Process(float x)
        {
            float y = x - _x1 + R * _y1;
            _x1 = x;
            _y1 = y;
            return y;
        }
    }

    /// <summary>
    /// Tiny xorshift generator for audio-rate noise. Seeded explicitly, so identical seeds give
    /// identical noise on every run.
    /// </summary>
    public struct NoiseGen
    {
        private uint _s;
        private float _b0, _b1, _b2;

        public NoiseGen(uint seed) { _s = seed == 0u ? 0x9E3779B9u : seed; _b0 = _b1 = _b2 = 0f; }

        /// <summary>White noise in [−1, 1).</summary>
        public float White()
        {
            uint x = _s;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            _s = x;
            return (int)x * (1f / 2147483648f);
        }

        /// <summary>
        /// Pink noise (−3 dB per octave) from the "economy" three-pole filter by Paul Kellett. Scaled to
        /// roughly the level of the white source; occasional peaks exceed ±1, so normalise or limit after use.
        /// </summary>
        public float Pink() => PinkFrom(White());

        /// <summary>Pink-filters an externally supplied white sample (used for periodic noise tables).</summary>
        public float PinkFrom(float white)
        {
            _b0 = 0.99765f * _b0 + white * 0.0990460f;
            _b1 = 0.96300f * _b1 + white * 0.2965164f;
            _b2 = 0.57000f * _b2 + white * 1.0526913f;
            return (_b0 + _b1 + _b2 + white * 0.1848f) * 0.25f;
        }
    }

    /// <summary>Circular delay line with linear-interpolated reads.</summary>
    public sealed class DelayLine
    {
        private readonly float[] _buffer;
        private int _write;

        public DelayLine(int maxSamples) { _buffer = new float[Math.Max(4, maxSamples + 2)]; }

        public int Capacity => _buffer.Length - 2;

        public void Write(float x)
        {
            _buffer[_write] = x;
            if (++_write >= _buffer.Length) _write = 0;
        }

        /// <summary>Reads the sample written <paramref name="delaySamples"/> ago (≥ 1).</summary>
        public float Read(float delaySamples)
        {
            if (delaySamples < 1f) delaySamples = 1f;
            if (delaySamples > Capacity) delaySamples = Capacity;
            float pos = _write - delaySamples;
            if (pos < 0f) pos += _buffer.Length;
            int i0 = (int)pos;
            float frac = pos - i0;
            int i1 = i0 + 1;
            if (i1 >= _buffer.Length) i1 = 0;
            return _buffer[i0] + (_buffer[i1] - _buffer[i0]) * frac;
        }

        public void Clear() { Array.Clear(_buffer, 0, _buffer.Length); _write = 0; }
    }

    /// <summary>
    /// Schroeder reverberator in the Freeverb arrangement: six damped feedback combs in parallel
    /// followed by two all-pass diffusers per channel. The right channel uses slightly longer
    /// delays so that a mono input yields a decorrelated stereo tail.
    /// </summary>
    public sealed class SchroederReverb
    {
        private const int Combs = 6;
        private const int AllPasses = 2;
        private static readonly int[] CombTuning = { 1116, 1188, 1277, 1356, 1422, 1491 };
        private static readonly int[] AllPassTuning = { 556, 441 };
        private const int StereoSpread = 23;
        private const float InputGain = 0.03f;

        private readonly float[][] _comb = new float[Combs * 2][];
        private readonly int[] _combPos = new int[Combs * 2];
        private readonly float[] _combStore = new float[Combs * 2];
        private readonly float[][] _allPass = new float[AllPasses * 2][];
        private readonly int[] _allPassPos = new int[AllPasses * 2];
        private float _feedback, _damp;

        public SchroederReverb(int sampleRate, float roomSize = 0.7f, float damping = 0.4f)
        {
            float scale = sampleRate / 44100f;
            for (int ch = 0; ch < 2; ch++)
            {
                for (int i = 0; i < Combs; i++)
                    _comb[ch * Combs + i] = new float[Math.Max(8, (int)((CombTuning[i] + ch * StereoSpread) * scale))];
                for (int i = 0; i < AllPasses; i++)
                    _allPass[ch * AllPasses + i] = new float[Math.Max(4, (int)((AllPassTuning[i] + ch * StereoSpread) * scale))];
            }
            Configure(roomSize, damping);
        }

        /// <summary><paramref name="roomSize"/> 0..1 sets the decay time, <paramref name="damping"/> 0..1 darkens the tail.</summary>
        public void Configure(float roomSize, float damping)
        {
            _feedback = 0.70f + 0.28f * Dsp.Clamp01(roomSize);
            _damp = 0.05f + 0.75f * Dsp.Clamp01(damping);
        }

        /// <summary>Processes one mono input sample into a wet stereo pair (no dry signal).</summary>
        public void Process(float input, out float left, out float right)
        {
            float x = input * InputGain + 1e-18f; // the tiny offset keeps the feedback paths out of slow denormal arithmetic
            left = Channel(x, 0);
            right = Channel(x, 1);
        }

        /// <summary>
        /// Block version of <see cref="Process"/> (identical arithmetic, several times faster because each
        /// comb runs in its own tight loop). <paramref name="left"/> and <paramref name="right"/> receive the wet signal.
        /// </summary>
        public void ProcessBlock(float[] input, float[] left, float[] right, int count)
        {
            float feedback = _feedback, damp1 = _damp, damp2 = 1f - _damp;
            for (int ch = 0; ch < 2; ch++)
            {
                float[] output = ch == 0 ? left : right;
                Array.Clear(output, 0, count);
                for (int c = ch * Combs; c < (ch + 1) * Combs; c++)
                {
                    float[] buf = _comb[c];
                    int p = _combPos[c], len = buf.Length;
                    float store = _combStore[c];
                    for (int i = 0; i < count; i++)
                    {
                        float y = buf[p];
                        store = y * damp2 + store * damp1;
                        buf[p] = (input[i] * InputGain + 1e-18f) + store * feedback;
                        if (++p >= len) p = 0;
                        output[i] += y;
                    }
                    _combPos[c] = p;
                    _combStore[c] = store;
                }
                for (int a = ch * AllPasses; a < (ch + 1) * AllPasses; a++)
                {
                    float[] buf = _allPass[a];
                    int p = _allPassPos[a], len = buf.Length;
                    for (int i = 0; i < count; i++)
                    {
                        float delayed = buf[p];
                        float x = output[i];
                        buf[p] = x + delayed * 0.5f;
                        if (++p >= len) p = 0;
                        output[i] = delayed - x;
                    }
                    _allPassPos[a] = p;
                }
            }
        }

        /// <summary>Mono convenience used by the offline renderer.</summary>
        public float ProcessMono(float input) => Channel(input * InputGain, 0);

        private float Channel(float x, int ch)
        {
            float sum = 0f;
            int c0 = ch * Combs;
            for (int i = c0; i < c0 + Combs; i++)
            {
                float[] buf = _comb[i];
                int p = _combPos[i];
                float y = buf[p];
                float store = y * (1f - _damp) + _combStore[i] * _damp;
                _combStore[i] = store;
                buf[p] = x + store * _feedback;
                if (++p >= buf.Length) p = 0;
                _combPos[i] = p;
                sum += y;
            }
            int a0 = ch * AllPasses;
            for (int i = a0; i < a0 + AllPasses; i++)
            {
                float[] buf = _allPass[i];
                int p = _allPassPos[i];
                float delayed = buf[p];
                float y = delayed - sum;
                buf[p] = sum + delayed * 0.5f;
                if (++p >= buf.Length) p = 0;
                _allPassPos[i] = p;
                sum = y;
            }
            return sum;
        }

        public void Clear()
        {
            for (int i = 0; i < _comb.Length; i++) { Array.Clear(_comb[i], 0, _comb[i].Length); _combStore[i] = 0f; _combPos[i] = 0; }
            for (int i = 0; i < _allPass.Length; i++) { Array.Clear(_allPass[i], 0, _allPass[i].Length); _allPassPos[i] = 0; }
        }
    }
}
