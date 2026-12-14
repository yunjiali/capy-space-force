using System;
using System.Runtime.CompilerServices;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>Look-up tables shared by the real-time voices.</summary>
    internal static class MusicTables
    {
        public const int SineSize = 2048;
        public static readonly float[] Sine = BuildSine();
        public static readonly float[] NoteHz = BuildNotes();

        private static float[] BuildSine()
        {
            float[] t = new float[SineSize + 2];
            for (int i = 0; i < t.Length; i++) t[i] = (float)Math.Sin(2.0 * Math.PI * i / SineSize);
            return t;
        }

        private static float[] BuildNotes()
        {
            float[] t = new float[128];
            for (int i = 0; i < 128; i++) t[i] = (float)(440.0 * Math.Pow(2.0, (i - 69) / 12.0));
            return t;
        }

        /// <summary>Sine of a phase given in cycles, which must lie in [0, 1].</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Sin01(float phase)
        {
            float f = phase * SineSize;
            int i = (int)f;
            float[] t = Sine;
            return t[i] + (t[i + 1] - t[i]) * (f - i);
        }
    }

    /// <summary>
    /// One note of a melodic instrument. Rendering adds into the bus buffers it is given and never
    /// allocates; control-rate work (vibrato, filter coefficients) happens once per call.
    /// </summary>
    internal sealed class SynthVoice
    {
        private const float EnvFloor = 0.01f;

        public bool Active;
        public int Layer;
        public bool ZenBus;       // pads and Zen layers skip the heavy Zen low-pass (they only lose their top)
        public float Level;       // current envelope × amplitude, for voice stealing

        private MusicPatch _p;
        private float _sr, _invSr;
        private float _inc, _inc2, _incMod;
        private float _ph1, _ph2, _phSub, _phMod, _lfo;
        private float _env, _amp, _atkInc, _decCoef, _relCoef;
        private int _stage, _gate, _age;
        private float _index, _indexFloor, _indexCoef;
        private float _cutBase, _fenv, _fenvRate;
        private float _a1, _a2, _a3, _ic1, _ic2;
        private float _panL, _panR, _rev, _dly;

        public void Start(MusicPatch p, int note, float velocity, float level, int gateSamples, float pan, int layer, bool zenBus, float sampleRate, uint phaseSeed)
        {
            _p = p;
            _sr = sampleRate;
            _invSr = 1f / sampleRate;
            Layer = layer;
            ZenBus = zenBus;
            Active = true;
            float hz = MusicTables.NoteHz[note < 0 ? 0 : (note > 127 ? 127 : note)];
            if (hz > sampleRate * 0.4f) hz = sampleRate * 0.4f;
            _inc = hz * _invSr;
            _inc2 = _inc * MathF.Pow(2f, p.Detune / 1200f);
            _incMod = _inc * p.FmRatio;
            if (_incMod > 0.49f) _incMod = 0.49f;
            // Free-running start phases (from a deterministic seed) keep stacked notes from peaking together.
            _ph1 = p.Fm ? 0f : (phaseSeed & 1023u) / 1024f;
            _ph2 = ((phaseSeed >> 10) & 1023u) / 1024f;
            _phSub = 0f;
            _phMod = 0f;
            _lfo = ((phaseSeed >> 20) & 1023u) / 1024f;
            _env = 0f;
            _amp = p.Gain * level * (1f - p.VelSense + p.VelSense * velocity);
            _atkInc = 1f / MathF.Max(1f, p.Attack * sampleRate);
            _decCoef = MathF.Exp(-1f / MathF.Max(1f, p.Decay * sampleRate));
            _relCoef = MathF.Exp(-1f / MathF.Max(1f, p.Release * sampleRate));
            _stage = 0;
            _gate = Math.Max(1, (int)(gateSamples * p.Gate));
            _age = 0;
            _index = p.FmIndex * 0.15915494f; // radians → cycles
            _indexFloor = _index * p.FmIndexFloor;
            _indexCoef = MathF.Exp(-1f / MathF.Max(1f, p.FmIndexDecay * sampleRate));
            // Fade FM brightness out towards the top of the keyboard so side-bands stay below Nyquist.
            float room = (0.42f * sampleRate - _incMod * sampleRate) / (0.25f * sampleRate);
            if (room < 1f) { if (room < 0f) room = 0f; _index *= room; _indexFloor *= room; }
            _cutBase = p.Cutoff * MathF.Pow(2f, p.KeyTrack * (note - 60) / 12f);
            _fenv = 1f;
            _fenvRate = 1f / MathF.Max(1f, p.CutoffDecay * sampleRate);
            _ic1 = _ic2 = 0f;
            float angle = (pan * 0.5f + 0.5f) * 1.5707963f;
            _panL = MathF.Cos(angle) * 1.4142135f;
            _panR = MathF.Sin(angle) * 1.4142135f;
            _rev = p.Reverb;
            _dly = p.Delay;
            Level = 0f;
        }

        public void Kill() { Active = false; Level = 0f; }

        public void Render(float[] busL, float[] busR, float[] send, float[] delay, float[] scratch, int offset, int count, float gain0, float gain1)
        {
            MusicPatch p = _p;
            float inc = _inc, inc2 = _inc2;
            if (p.VibDepth > 0f)
            {
                _lfo += p.VibRate * count * _invSr;
                if (_lfo >= 1f) _lfo -= (int)_lfo;
                float fade = p.VibDelay <= 0f ? 1f : _age * _invSr / p.VibDelay;
                if (fade > 1f) fade = 1f;
                float bend = 1f + p.VibDepth * 0.0595f * fade * MusicTables.Sin01(_lfo);
                inc *= bend; inc2 *= bend;
            }
            bool filter = p.Filter;
            if (filter)
            {
                float hz = _cutBase * MathF.Pow(2f, p.CutoffEnv * _fenv);
                float limit = _sr * 0.45f;
                if (hz > limit) hz = limit; else if (hz < 30f) hz = 30f;
                float g = MathF.Tan(MathF.PI * hz * _invSr);
                float k = 1f / p.Q;
                _a1 = 1f / (1f + g * (g + k));
                _a2 = g * _a1;
                _a3 = g * _a2;
                _fenv *= MathF.Exp(-count * _fenvRate);
            }
            _age += count;

            // Stage 1: raw oscillator signal into the scratch buffer, one tight loop per oscillator.
            if (p.Fm)
            {
                FillFm(scratch, count, inc, _incMod * (inc / _inc));
            }
            else
            {
                bool two = p.Detune != 0f;
                float mix1 = two ? 1f - 0.5f * p.Osc2Mix : 1f;
                Array.Clear(scratch, 0, count);
                _ph1 = Fill(p.Wave, scratch, count, _ph1, inc, mix1, p.PulseWidth);
                if (two) _ph2 = Fill(p.Wave, scratch, count, _ph2, inc2, p.Osc2Mix, p.PulseWidth);
                if (p.SubMix > 0f) _phSub = FillSine(scratch, count, _phSub, inc * 0.5f, p.SubMix);
            }

            // Stage 2: envelope, filter, gain ramp and mix into the buses.
            float amp = _amp;
            float gain = gain0 * amp, gainStep = (gain1 - gain0) * amp / count;
            float env = _env;
            int stage = _stage, gate = _gate;
            float sustain = p.Sustain > 0f ? p.Sustain : -EnvFloor, atk = _atkInc, dec = _decCoef, rel = _relCoef;
            float ic1 = _ic1, ic2 = _ic2, a1 = _a1, a2 = _a2, a3 = _a3;
            float panL = _panL, panR = _panR, rev = _rev, dly = _dly;
            for (int i = 0; i < count; i++)
            {
                // Decay and release aim a little below zero, so the tail ends after about 4.6 time constants
                // instead of lingering inaudibly (and expensively) for ever.
                if (stage == 0) { env += atk; if (env >= 1f) { env = 1f; stage = 1; } }
                else if (stage == 1) env = sustain + (env - sustain) * dec;
                else env = (env + EnvFloor) * rel - EnvFloor;
                if (stage != 2 && --gate <= 0) stage = 2;
                if (env < 0f) env = 0f;

                float s = scratch[i];
                if (filter)
                {
                    float v3 = s - ic2;
                    float v1 = a1 * ic1 + a2 * v3;
                    float v2 = ic2 + a2 * ic1 + a3 * v3;
                    ic1 = 2f * v1 - ic1;
                    ic2 = 2f * v2 - ic2;
                    s = v2;
                }

                s *= env * gain;
                gain += gainStep;
                int j = offset + i;
                busL[j] += s * panL;
                busR[j] += s * panR;
                send[j] += s * rev;
                delay[j] += s * dly;
            }

            _env = env; _stage = stage; _gate = gate;
            _ic1 = ic1; _ic2 = ic2;
            Level = env * amp;
            if (stage != 0 && env <= 0f) Kill();
            else if (!(env >= 0f && env < 4f)) Kill(); // guards against a corrupted state ever producing NaN
        }

        private void FillFm(float[] scratch, int count, float inc, float incMod)
        {
            float[] sine = MusicTables.Sine;
            const int N = MusicTables.SineSize;
            float ph = _ph1, phMod = _phMod, index = _index, floor = _indexFloor, coef = _indexCoef;
            for (int i = 0; i < count; i++)
            {
                float fm = phMod * N; int mi = (int)fm;
                float m = (sine[mi] + (sine[mi + 1] - sine[mi]) * (fm - mi)) * index;
                index = floor + (index - floor) * coef;
                phMod += incMod; if (phMod >= 1f) phMod -= 1f;
                float x = ph + m;
                x -= (int)x; if (x < 0f) x += 1f;
                float fc = x * N; int ci = (int)fc;
                scratch[i] = sine[ci] + (sine[ci + 1] - sine[ci]) * (fc - ci);
                ph += inc; if (ph >= 1f) ph -= 1f;
            }
            _ph1 = ph; _phMod = phMod; _index = index;
        }

        private static float FillSine(float[] scratch, int count, float ph, float inc, float gain)
        {
            float[] sine = MusicTables.Sine;
            const int N = MusicTables.SineSize;
            for (int i = 0; i < count; i++)
            {
                float f = ph * N; int si = (int)f;
                scratch[i] += (sine[si] + (sine[si + 1] - sine[si]) * (f - si)) * gain;
                ph += inc; if (ph >= 1f) ph -= 1f;
            }
            return ph;
        }

        /// <summary>Adds <paramref name="count"/> samples of a band-limited oscillator to the scratch buffer and returns the new phase.</summary>
        private static float Fill(Wave wave, float[] scratch, int count, float ph, float inc, float gain, float pw)
        {
            switch (wave)
            {
                case Wave.Sine:
                    return FillSine(scratch, count, ph, inc, gain);

                case Wave.Triangle:
                    for (int i = 0; i < count; i++)
                    {
                        float x = ph - 0.5f;
                        scratch[i] += (1f - 4f * (x < 0f ? -x : x)) * gain;
                        ph += inc; if (ph >= 1f) ph -= 1f;
                    }
                    return ph;

                case Wave.Saw:
                    for (int i = 0; i < count; i++)
                    {
                        float s = 2f * ph - 1f;
                        if (ph < inc) { float t = ph / inc; s -= t + t - t * t - 1f; }
                        else if (ph > 1f - inc) { float t = (ph - 1f) / inc; s -= t * t + t + t + 1f; }
                        scratch[i] += s * gain;
                        ph += inc; if (ph >= 1f) ph -= 1f;
                    }
                    return ph;

                default: // Square and Pulse (PolyBLEP on both edges, DC removed)
                {
                    if (wave == Wave.Square) pw = 0.5f;
                    float dc = 2f * pw - 1f;
                    for (int i = 0; i < count; i++)
                    {
                        float s = ph < pw ? 1f : -1f;
                        if (ph < inc) { float t = ph / inc; s += t + t - t * t - 1f; }
                        else if (ph > 1f - inc) { float t = (ph - 1f) / inc; s += t * t + t + t + 1f; }
                        float ph2 = ph + 1f - pw; if (ph2 >= 1f) ph2 -= 1f;
                        if (ph2 < inc) { float t = ph2 / inc; s -= t + t - t * t - 1f; }
                        else if (ph2 > 1f - inc) { float t = (ph2 - 1f) / inc; s -= t * t + t + t + 1f; }
                        scratch[i] += (s - dc) * gain;
                        ph += inc; if (ph >= 1f) ph -= 1f;
                    }
                    return ph;
                }
            }
        }
    }

    /// <summary>One drum hit: a pitch-swept sine body and a filtered noise burst with exponential decays.</summary>
    internal sealed class DrumVoice
    {
        public bool Active;
        public int Layer;
        public float Level;

        private DrumPatch _p;
        private float _invSr;
        private float _phase, _freq, _freqCoef, _toneEnv, _toneCoef, _noiseEnv, _noiseCoef, _amp;
        private float _atk, _atkInc;
        private float _a1, _a2, _a3, _k, _ic1, _ic2;
        private float _panL, _panR, _rev;
        private uint _rng;

        public void Start(DrumPatch p, float velocity, int layer, float sampleRate, uint seed)
        {
            _p = p;
            _invSr = 1f / sampleRate;
            Layer = layer;
            Active = true;
            _phase = 0f;
            _freq = p.ToneStart - p.ToneEnd;
            _freqCoef = MathF.Exp(-1f / MathF.Max(1f, p.PitchTau * sampleRate));
            _toneEnv = p.ToneLevel;
            _toneCoef = MathF.Exp(-1f / MathF.Max(1f, p.ToneTau * sampleRate));
            _noiseEnv = p.NoiseLevel;
            _noiseCoef = MathF.Exp(-1f / MathF.Max(1f, p.NoiseTau * sampleRate));
            _amp = p.Gain * (0.35f + 0.65f * velocity);
            _atk = 0f;
            _atkInc = 1f / MathF.Max(1f, p.Attack * sampleRate);
            float hz = p.NoiseHz;
            if (hz > sampleRate * 0.45f) hz = sampleRate * 0.45f;
            float g = MathF.Tan(MathF.PI * hz * _invSr);
            _k = 1f / p.NoiseQ;
            _a1 = 1f / (1f + g * (g + _k));
            _a2 = g * _a1;
            _a3 = g * _a2;
            _ic1 = _ic2 = 0f;
            float angle = (p.Pan * 0.5f + 0.5f) * 1.5707963f;
            _panL = MathF.Cos(angle) * 1.4142135f;
            _panR = MathF.Sin(angle) * 1.4142135f;
            _rev = p.Reverb;
            _rng = seed == 0u ? 0x2545F491u : seed;
            Level = _amp;
        }

        public void Kill() { Active = false; Level = 0f; }

        public void Render(float[] busL, float[] busR, float[] send, int offset, int count, float gain0, float gain1)
        {
            DrumPatch p = _p;
            float gain = gain0, gainStep = (gain1 - gain0) / count;
            float phase = _phase, freq = _freq, toneEnv = _toneEnv, noiseEnv = _noiseEnv, atk = _atk;
            float ic1 = _ic1, ic2 = _ic2;
            uint rng = _rng;
            float endHz = p.ToneEnd;
            bool tone = p.ToneLevel > 0f, noise = p.NoiseLevel > 0f;
            FilterMode mode = p.NoiseMode;
            float[] sine = MusicTables.Sine;
            const int N = MusicTables.SineSize;

            for (int i = 0; i < count; i++)
            {
                float s = 0f;
                if (tone)
                {
                    float f = phase * N; int si = (int)f;
                    s = (sine[si] + (sine[si + 1] - sine[si]) * (f - si)) * toneEnv;
                    phase += (endHz + freq) * _invSr; if (phase >= 1f) phase -= 1f;
                    freq *= _freqCoef;
                    toneEnv *= _toneCoef;
                }
                if (noise)
                {
                    rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                    float w = (int)rng * (1f / 2147483648f);
                    float v3 = w - ic2;
                    float v1 = _a1 * ic1 + _a2 * v3;
                    float v2 = ic2 + _a2 * ic1 + _a3 * v3;
                    ic1 = 2f * v1 - ic1;
                    ic2 = 2f * v2 - ic2;
                    float y = mode == FilterMode.LowPass ? v2 : (mode == FilterMode.BandPass ? v1 * _k : w - _k * v1 - v2);
                    s += y * noiseEnv;
                    noiseEnv *= _noiseCoef;
                }
                if (atk < 1f) { s *= atk; atk += _atkInc; }
                s *= _amp * gain;
                gain += gainStep;
                int j = offset + i;
                busL[j] += s * _panL;
                busR[j] += s * _panR;
                send[j] += s * _rev;
            }

            _phase = phase; _freq = freq; _toneEnv = toneEnv; _noiseEnv = noiseEnv; _atk = atk;
            _ic1 = ic1; _ic2 = ic2; _rng = rng;
            float level = (toneEnv + noiseEnv) * _amp;
            Level = level;
            if (!(level >= 0.0003f)) Kill();
        }
    }
}
