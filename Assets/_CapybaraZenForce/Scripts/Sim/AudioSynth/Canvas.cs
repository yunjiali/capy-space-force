using System;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>A value that moves from one level to another over the life of a layer (pitch sweeps, filter sweeps).</summary>
    public struct Curve
    {
        private byte _kind;
        private float _a, _b, _p;

        public float Start => _a;
        public float End => _b;
        public bool IsConstant => _kind == 0;

        public static implicit operator Curve(float value) => new Curve { _a = value, _b = value };

        /// <summary>Straight line from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static Curve Lin(float a, float b) => new Curve { _kind = 1, _a = a, _b = b };

        /// <summary>Geometric glide (equal musical intervals per unit time); both ends must be positive.</summary>
        public static Curve Exp(float a, float b)
        {
            if (a <= 0f || b <= 0f) return Lin(a, b);
            return new Curve { _kind = 2, _a = a, _b = b, _p = MathF.Log(b / a) };
        }

        /// <summary>Eased line: a + (b − a)·u^power. Powers below one move quickly at first, above one slowly.</summary>
        public static Curve Pow(float a, float b, float power) => new Curve { _kind = 3, _a = a, _b = b, _p = power };

        /// <summary>The same curve with both ends multiplied by <paramref name="k"/> (harmonics that track a glide).</summary>
        public Curve Times(float k) => new Curve { _kind = _kind, _a = _a * k, _b = _b * k, _p = _p };

        /// <summary>Evaluates the curve at normalised time <paramref name="u"/> in [0, 1].</summary>
        public float At(float u)
        {
            switch (_kind)
            {
                case 0: return _a;
                case 1: return _a + (_b - _a) * u;
                case 2: return _a * MathF.Exp(u * _p);
                default: return _a + (_b - _a) * MathF.Pow(u, _p);
            }
        }
    }

    /// <summary>Amplitude envelope of a layer, evaluated from the time since the layer started.</summary>
    public struct Env
    {
        private byte _kind;
        private float _p0, _p1, _p2, _p3;

        /// <summary>Constant level.</summary>
        public static Env Flat => new Env();

        /// <summary>Percussive: linear attack, then exponential decay with time constant <paramref name="tau"/> seconds.</summary>
        public static Env Perc(float attack, float tau) => new Env { _kind = 1, _p0 = attack, _p1 = tau };

        /// <summary>Attack / decay / sustain / release; the release ends exactly when the layer ends.</summary>
        public static Env Adsr(float attack, float decay, float sustain, float release)
            => new Env { _kind = 2, _p0 = attack, _p1 = decay, _p2 = sustain, _p3 = release };

        /// <summary>Rising swell (t^power) that reaches full level just before the layer ends, then releases.</summary>
        public static Env Swell(float power = 2f, float release = 0.02f) => new Env { _kind = 3, _p0 = power, _p1 = release };

        /// <summary>Smooth bump: sin² window across the whole layer.</summary>
        public static Env Hann => new Env { _kind = 4 };

        /// <summary>Trapezoid: linear attack, hold, linear release.</summary>
        public static Env Trap(float attack, float release) => new Env { _kind = 5, _p0 = attack, _p1 = release };

        public float At(float t, float dur)
        {
            switch (_kind)
            {
                case 1:
                    if (t < _p0) return t / _p0;
                    return MathF.Exp(-(t - _p0) / _p1);
                case 2:
                {
                    float level;
                    if (t < _p0) level = t / _p0;
                    else if (t < _p0 + _p1) level = 1f - (1f - _p2) * ((t - _p0) / _p1);
                    else level = _p2;
                    float releaseStart = dur - _p3;
                    if (t > releaseStart && _p3 > 0f) level *= Dsp.Clamp01((dur - t) / _p3);
                    return level;
                }
                case 3:
                {
                    float top = dur - _p1;
                    if (top <= 0f) return 1f;
                    if (t < top) return MathF.Pow(t / top, _p0);
                    return Dsp.Clamp01((dur - t) / _p1);
                }
                case 4:
                {
                    float s = MathF.Sin(MathF.PI * Dsp.Clamp01(t / dur));
                    return s * s;
                }
                case 5:
                {
                    float level = 1f;
                    if (_p0 > 0f && t < _p0) level = t / _p0;
                    if (_p1 > 0f && t > dur - _p1) level = MathF.Min(level, Dsp.Clamp01((dur - t) / _p1));
                    return level;
                }
                default:
                    return 1f;
            }
        }
    }

    /// <summary>Sinusoidal low-frequency modulator (vibrato, tremolo, filter wobble).</summary>
    public struct Lfo
    {
        public float Rate;   // Hz
        public float Depth;  // semitones (vibrato), 0..1 (tremolo) or octaves (filter)
        public float Phase;  // cycles

        public bool Active => Depth != 0f && Rate > 0f;

        public static Lfo Sine(float rateHz, float depth, float phase = 0f) => new Lfo { Rate = rateHz, Depth = depth, Phase = phase };
    }

    /// <summary>
    /// Offline mono canvas on which a sound effect is painted layer by layer (tones, FM, filtered
    /// noise, modal "struck object" partials, grains) and then processed as a whole (filters, echo,
    /// reverb, saturation).
    ///
    /// A canvas created with <c>loop = true</c> renders three periods internally. Every layer that
    /// spans the whole period is forced to be exactly periodic (frequencies and modulation rates are
    /// rounded to whole cycles per period, noise comes from a cross-faded periodic table), so by the
    /// third period every filter and reverb tail has reached its steady state and that period loops
    /// without a seam.
    /// </summary>
    public sealed class Canvas
    {
        private const int LoopPeriods = 3;

        public readonly int SampleRate;
        public readonly bool IsLoop;
        public readonly float[] Data;
        public readonly Rng Rng;

        private readonly int _period; // samples in one period (the whole canvas when not looping)

        public Canvas(int sampleRate, float seconds, ulong seed, bool loop = false)
            : this(sampleRate, Math.Max(16, (int)MathF.Round(seconds * sampleRate)), new Rng(seed, 77UL), loop)
        {
        }

        private Canvas(int sampleRate, int periodSamples, Rng rng, bool loop)
        {
            SampleRate = sampleRate;
            IsLoop = loop;
            Rng = rng;
            _period = periodSamples;
            Data = new float[loop ? periodSamples * LoopPeriods : periodSamples];
        }

        /// <summary>Length of the sound (one period when looping) in seconds.</summary>
        public float Seconds => _period / (float)SampleRate;

        /// <summary>A blank canvas of the same shape with an independent random stream; mix it back with <see cref="Add"/>.</summary>
        public Canvas Sub() => new Canvas(SampleRate, _period, Rng.Fork(Rng.NextU32()), IsLoop);

        /// <summary>Mixes another canvas into this one, starting <paramref name="at"/> seconds in.</summary>
        public Canvas Add(Canvas other, float at = 0f, float gain = 1f)
        {
            int offset = IsLoop ? 0 : (int)(at * SampleRate);
            for (int i = 0; i < other.Data.Length; i++)
            {
                int j = offset + i;
                if (j < 0) continue;
                if (j >= Data.Length) break;
                Data[j] += other.Data[i] * gain;
            }
            return this;
        }

        // ------------------------------------------------------------------ generators

        /// <summary>A pitched oscillator layer.</summary>
        public Canvas Tone(Wave wave, float at, float dur, Curve freq, Env env, float amp,
            Lfo vibrato = default, Lfo tremolo = default, float pulseWidth = 0.5f)
        {
            bool whole = WholePeriod(at, dur);
            int n = LayerSamples(dur, whole);
            float[] tmp = new float[n];
            float sr = SampleRate;
            float f0 = whole ? Quantise(freq.Start) : 0f;
            float vibRate = whole ? QuantiseRate(vibrato.Rate) : vibrato.Rate;
            float tremRate = whole ? QuantiseRate(tremolo.Rate) : tremolo.Rate;
            float vibFrac = MathF.Pow(2f, vibrato.Depth / 12f) - 1f;
            double phase = whole ? Rng.NextFloat() : StartPhase(wave);
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / sr;
                float f = whole ? f0 : freq.At(i * inv);
                if (vibrato.Active) f *= 1f + vibFrac * MathF.Sin(Dsp.Tau * (vibRate * t + vibrato.Phase));
                float dt = f / sr;
                if (dt > 0.45f) dt = 0.45f;
                float a = whole ? amp : amp * env.At(t, dur);
                if (tremolo.Active) a *= 1f - tremolo.Depth * (0.5f - 0.5f * MathF.Cos(Dsp.Tau * (tremRate * t + tremolo.Phase)));
                tmp[i] = Dsp.Oscillator(wave, (float)phase, dt, pulseWidth) * a;
                phase += dt;
                if (phase >= 1.0) phase -= 1.0;
            }
            return Commit(tmp, at, whole);
        }

        /// <summary>
        /// Two-operator phase modulation: a sine carrier whose phase is pushed by a sine modulator at
        /// <paramref name="ratio"/> times the carrier frequency. A decaying <paramref name="index"/>
        /// gives bells, mallets and electric-piano tones; a rising one gives growing brightness.
        /// </summary>
        public Canvas Fm(float at, float dur, Curve freq, float ratio, Curve index, Env env, float amp,
            Lfo vibrato = default, Lfo tremolo = default)
        {
            bool whole = WholePeriod(at, dur);
            int n = LayerSamples(dur, whole);
            float[] tmp = new float[n];
            float sr = SampleRate;
            float f0 = whole ? Quantise(freq.Start) : 0f;
            float m0 = whole ? Quantise(freq.Start * ratio) : 0f;
            float vibRate = whole ? QuantiseRate(vibrato.Rate) : vibrato.Rate;
            float tremRate = whole ? QuantiseRate(tremolo.Rate) : tremolo.Rate;
            float vibFrac = MathF.Pow(2f, vibrato.Depth / 12f) - 1f;
            double pc = whole ? Rng.NextFloat() : 0.0, pm = whole ? Rng.NextFloat() : 0.0;
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / sr;
                float u = i * inv;
                float f = whole ? f0 : freq.At(u);
                float fm = whole ? m0 : f * ratio;
                if (vibrato.Active)
                {
                    float v = 1f + vibFrac * MathF.Sin(Dsp.Tau * (vibRate * t + vibrato.Phase));
                    f *= v; fm *= v;
                }
                // Keep side-bands below Nyquist: fade the index out as the modulator approaches it.
                float idx = whole ? index.Start : index.At(u);
                float headroom = Dsp.Clamp01((0.45f * sr - fm) / (0.2f * sr));
                idx *= headroom;
                float a = whole ? amp : amp * env.At(t, dur);
                if (tremolo.Active) a *= 1f - tremolo.Depth * (0.5f - 0.5f * MathF.Cos(Dsp.Tau * (tremRate * t + tremolo.Phase)));
                tmp[i] = MathF.Sin(Dsp.Tau * (float)pc + idx * MathF.Sin(Dsp.Tau * (float)pm)) * a;
                pc += f / sr; if (pc >= 1.0) pc -= 1.0;
                pm += fm / sr; if (pm >= 1.0) pm -= Math.Floor(pm);
            }
            return Commit(tmp, at, whole);
        }

        /// <summary>A filtered noise layer (whooshes, hiss, rumble, breath).</summary>
        public Canvas Noise(NoiseColour colour, float at, float dur, FilterMode mode, Curve cutoff, float q, Env env, float amp,
            Lfo cutoffLfo = default, Lfo tremolo = default)
        {
            bool whole = WholePeriod(at, dur);
            int n = LayerSamples(dur, whole);
            float[] tmp = new float[n];
            float sr = SampleRate;
            NoiseGen gen = new NoiseGen(Rng.NextU32());
            float[] table = whole ? PeriodicWhite(ref gen) : null;
            NoiseGen pink = new NoiseGen(1u);
            float lfoRate = whole ? QuantiseRate(cutoffLfo.Rate) : cutoffLfo.Rate;
            float tremRate = whole ? QuantiseRate(tremolo.Rate) : tremolo.Rate;
            Svf filter = new Svf();
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / sr;
                if ((i & 3) == 0)
                {
                    float c = whole ? cutoff.Start : cutoff.At(i * inv);
                    if (cutoffLfo.Active) c *= MathF.Pow(2f, cutoffLfo.Depth * MathF.Sin(Dsp.Tau * (lfoRate * t + cutoffLfo.Phase)));
                    filter.Set(c, q, sr);
                }
                float w = whole ? table[i % _period] : gen.White();
                float x = colour == NoiseColour.Pink ? pink.PinkFrom(w) * 3f : w;
                float a = whole ? amp : amp * env.At(t, dur);
                if (tremolo.Active) a *= 1f - tremolo.Depth * (0.5f - 0.5f * MathF.Cos(Dsp.Tau * (tremRate * t + tremolo.Phase)));
                tmp[i] = filter.Process(x, mode) * a;
            }
            return Commit(tmp, at, whole);
        }

        /// <summary>
        /// A struck resonant object: a sum of exponentially decaying sine partials at the given
        /// frequency <paramref name="ratios"/>. Upper partials die away faster (<paramref name="damping"/>),
        /// and <paramref name="beatHz"/> splits each partial into a slowly beating pair (singing bowls, bells).
        /// </summary>
        public Canvas Modal(float at, float dur, float freq, float[] ratios, float[] gains, float tau, float damping, float amp,
            float beatHz = 0f, float attack = 0.002f)
        {
            int n = LayerSamples(dur, false);
            float[] tmp = new float[n];
            float sr = SampleRate;
            for (int k = 0; k < ratios.Length; k++)
            {
                float f = freq * ratios[k];
                if (f >= 0.45f * sr) continue;
                float g = gains[k] * amp;
                float partialTau = tau / (1f + damping * (ratios[k] - 1f));
                int voices = beatHz > 0f ? 2 : 1;
                for (int v = 0; v < voices; v++)
                {
                    float fv = v == 0 ? f : f + beatHz * (1f + 0.37f * k);
                    float gv = voices == 2 ? g * 0.5f : g;
                    double phase = 0.0, inc = fv / sr;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / sr;
                        float e = t < attack ? t / attack : MathF.Exp(-(t - attack) / partialTau);
                        tmp[i] += MathF.Sin(Dsp.Tau * (float)phase) * e * gv;
                        phase += inc; if (phase >= 1.0) phase -= 1.0;
                    }
                }
            }
            return Commit(tmp, at, false);
        }

        /// <summary>
        /// A cloud of short sine pings scattered at random times and pitches (sparkles, bubbles, embers).
        /// With <paramref name="rising"/> the pitch range is traversed from low to high over the layer.
        /// </summary>
        public Canvas Grains(float at, float dur, int count, float freqLo, float freqHi, float grainDur, float amp,
            float sweep = 1f, bool rising = false)
        {
            float sr = SampleRate;
            int n = (int)((dur + grainDur) * sr) + 1;
            float[] tmp = new float[n];
            int g = (int)(grainDur * sr);
            float tau = grainDur / 5f;
            float logLo = MathF.Log(freqLo), logHi = MathF.Log(freqHi);
            for (int k = 0; k < count; k++)
            {
                float pos = Rng.NextFloat();
                float pick = rising ? Dsp.Clamp01(pos + Rng.Range(-0.12f, 0.12f)) : Rng.NextFloat();
                float f = MathF.Exp(logLo + (logHi - logLo) * pick);
                float a = amp * Rng.Range(0.45f, 1f);
                int start = (int)(pos * dur * sr);
                double phase = 0.0;
                for (int i = 0; i < g && start + i < n; i++)
                {
                    float t = i / sr;
                    float u = i / (float)g;
                    float fi = f * (1f + (sweep - 1f) * u);
                    float e = (t < 0.0015f ? t / 0.0015f : MathF.Exp(-(t - 0.0015f) / tau)) * (1f - u);
                    tmp[start + i] += MathF.Sin(Dsp.Tau * (float)phase) * e * a;
                    phase += fi / sr; if (phase >= 1.0) phase -= 1.0;
                }
            }
            return Commit(tmp, at, false);
        }

        /// <summary>Random impulses ringing through a band-pass filter (electric crackle, embers, ice).</summary>
        public Canvas Crackle(float at, float dur, float perSecond, Curve cutoff, float q, Env env, float amp)
        {
            float sr = SampleRate;
            int n = LayerSamples(dur, false);
            float[] tmp = new float[n];
            float chance = perSecond / sr;
            Svf filter = new Svf();
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            for (int i = 0; i < n; i++)
            {
                if ((i & 7) == 0) filter.Set(cutoff.At(i * inv), q, sr);
                float x = 0f;
                if (Rng.NextFloat() < chance) x = Rng.Range(0.4f, 1f) * Rng.Sign() * 6f;
                tmp[i] = filter.Process(x, FilterMode.BandPass) * amp * env.At(i / sr, dur);
            }
            return Commit(tmp, at, false);
        }

        // ------------------------------------------------------------------ whole-canvas effects

        public Canvas LowPass(Curve cutoff, int poles = 2, float q = 0.707f) => Filter(FilterMode.LowPass, cutoff, q, poles / 2);
        public Canvas HighPass(Curve cutoff, float q = 0.707f) => Filter(FilterMode.HighPass, cutoff, q, 1);
        public Canvas BandPass(Curve centre, float q = 1f) => Filter(FilterMode.BandPass, centre, q, 1);

        private Canvas Filter(FilterMode mode, Curve cutoff, float q, int passes)
        {
            if (passes < 1) passes = 1;
            int n = Data.Length;
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            bool constant = cutoff.IsConstant || IsLoop;
            for (int p = 0; p < passes; p++)
            {
                Svf filter = new Svf();
                filter.Set(cutoff.Start, q, SampleRate);
                for (int i = 0; i < n; i++)
                {
                    if (!constant && (i & 7) == 0) filter.Set(cutoff.At(i * inv), q, SampleRate);
                    Data[i] = filter.Process(Data[i], mode);
                }
            }
            return this;
        }

        /// <summary>Adds a Schroeder reverb tail. <paramref name="mix"/> 0..1 is the wet level relative to the dry signal.</summary>
        public Canvas Reverb(float mix, float size = 0.6f, float damping = 0.5f)
        {
            SchroederReverb reverb = new SchroederReverb(SampleRate, size, damping);
            float wet = mix * 3f;
            for (int i = 0; i < Data.Length; i++) Data[i] += reverb.ProcessMono(Data[i]) * wet;
            return this;
        }

        /// <summary>Feedback echo with a darkened repeat.</summary>
        public Canvas Echo(float delaySeconds, float feedback, float mix, float dampHz = 3500f)
        {
            int d = Math.Max(1, (int)(delaySeconds * SampleRate));
            float[] line = new float[d];
            int pos = 0;
            OnePole damp = new OnePole();
            damp.SetCutoff(dampHz, SampleRate);
            for (int i = 0; i < Data.Length; i++)
            {
                float delayed = line[pos];
                line[pos] = Data[i] + damp.Low(delayed) * feedback;
                if (++pos >= d) pos = 0;
                Data[i] += delayed * mix;
            }
            return this;
        }

        /// <summary>Soft saturation; the canvas should be at roughly unit level beforehand.</summary>
        public Canvas Drive(float gain)
        {
            for (int i = 0; i < Data.Length; i++) Data[i] = Dsp.SoftClip(Data[i] * gain);
            return this;
        }

        public Canvas Gain(float gain)
        {
            for (int i = 0; i < Data.Length; i++) Data[i] *= gain;
            return this;
        }

        /// <summary>Amplitude modulation whose rate may itself sweep (accelerating pulses for charge-ups).</summary>
        public Canvas Tremolo(Curve rateHz, float depth)
        {
            int n = Data.Length;
            float inv = n > 1 ? 1f / (n - 1) : 0f;
            float fixedRate = IsLoop ? QuantiseRate(rateHz.Start) : 0f;
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float rate = IsLoop ? fixedRate : rateHz.At(i * inv);
                Data[i] *= 1f - depth * (0.5f - 0.5f * MathF.Cos(Dsp.Tau * (float)phase));
                phase += rate / SampleRate; if (phase >= 1.0) phase -= 1.0;
            }
            return this;
        }

        /// <summary>A slowly modulated short delay mixed with the dry signal: thickens and warms sustained tones.</summary>
        public Canvas Chorus(float rateHz, float depthMs = 3f, float mix = 0.5f, float baseMs = 14f)
        {
            float rate = IsLoop ? QuantiseRate(rateHz) : rateHz;
            DelayLine line = new DelayLine((int)((baseMs + depthMs + 2f) * 0.001f * SampleRate) + 4);
            float sr = SampleRate;
            for (int i = 0; i < Data.Length; i++)
            {
                float x = Data[i];
                line.Write(x);
                float ms = baseMs + depthMs * MathF.Sin(Dsp.Tau * rate * (i / sr));
                Data[i] = x + line.Read(ms * 0.001f * sr) * mix;
            }
            return this;
        }

        /// <summary>Multiplies the whole canvas by an envelope (ignored for loops, which must stay periodic).</summary>
        public Canvas Shape(Env env)
        {
            if (IsLoop) return this;
            float dur = Seconds;
            for (int i = 0; i < Data.Length; i++) Data[i] *= env.At(i / (float)SampleRate, dur);
            return this;
        }

        public Canvas Reverse()
        {
            if (!IsLoop) Array.Reverse(Data);
            return this;
        }

        // ------------------------------------------------------------------ mastering

        /// <summary>
        /// Final processing: gentle high-frequency roll-off, DC removal, trimming of the silent tail,
        /// de-click fades (one-shots) or extraction of the steady-state period (loops) and peak
        /// normalisation. Returns a new buffer.
        /// </summary>
        public float[] Finish(float rollOffHz = 11000f, float targetPeak = 0.9f)
        {
            if (rollOffHz > 0f && rollOffHz < SampleRate * 0.45f) Filter(FilterMode.LowPass, rollOffHz, 0.707f, 2);

            float[] result;
            if (IsLoop)
            {
                result = new float[_period];
                Array.Copy(Data, _period * (LoopPeriods - 1), result, 0, _period);
                Dsp.RemoveDc(result);
            }
            else
            {
                DcBlocker dc = new DcBlocker();
                dc.SetCutoff(18f, SampleRate);
                for (int i = 0; i < Data.Length; i++) Data[i] = dc.Process(Data[i]);

                float peak = Dsp.Peak(Data);
                int end = Data.Length;
                float floor = peak * 0.0006f; // about −64 dB below the peak
                while (end > 1 && MathF.Abs(Data[end - 1]) < floor) end--;
                int minimum = Math.Min(Data.Length, (int)(0.03f * SampleRate));
                end = Math.Min(Data.Length, Math.Max(end + (int)(0.004f * SampleRate), minimum));
                result = new float[end];
                Array.Copy(Data, result, end);
                Dsp.FadeEdges(result, (int)(0.0025f * SampleRate) + 1, (int)(0.008f * SampleRate) + 1);
                result[0] = 0f;
                result[result.Length - 1] = 0f;
            }

            for (int i = 0; i < result.Length; i++)
                if (float.IsNaN(result[i]) || float.IsInfinity(result[i])) result[i] = 0f;
            Dsp.Normalise(result, targetPeak);
            return result;
        }

        // ------------------------------------------------------------------ internals

        private bool WholePeriod(float at, float dur) => IsLoop && at <= 0f && dur >= Seconds * 0.999f;

        private int LayerSamples(float dur, bool whole) => whole ? _period * 2 : Math.Max(1, (int)(dur * SampleRate));

        /// <summary>Rounds a frequency to a whole number of cycles per loop period.</summary>
        private float Quantise(float hz)
        {
            float cycles = MathF.Round(hz * _period / SampleRate);
            if (cycles < 1f) cycles = 1f;
            return cycles * SampleRate / _period;
        }

        private float QuantiseRate(float hz) => hz <= 0f ? 0f : Quantise(hz);

        private static double StartPhase(Wave wave)
        {
            switch (wave)
            {
                case Wave.Triangle: return 0.25; // zero crossing
                case Wave.Saw: return 0.5;       // zero crossing
                default: return 0.0;
            }
        }

        /// <summary>White noise that repeats exactly once per period (the join is cross-faded).</summary>
        private float[] PeriodicWhite(ref NoiseGen gen)
        {
            int fade = Math.Min(_period / 4, SampleRate / 10);
            float[] source = new float[_period + fade];
            for (int i = 0; i < source.Length; i++) source[i] = gen.White();
            return Dsp.LoopCrossfade(source, _period, fade);
        }

        private Canvas Commit(float[] tmp, float at, bool whole)
        {
            int n = tmp.Length;
            if (whole)
            {
                // The second rendered period is the steady state; tile it across the canvas.
                for (int k = 0; k < LoopPeriods; k++)
                {
                    int dst = k * _period;
                    for (int i = 0; i < _period; i++) Data[dst + i] += tmp[_period + i];
                }
                return this;
            }

            // De-click the layer itself: 0.3 ms in, 2 ms out.
            int fadeIn = Math.Min(n / 2, Math.Max(2, (int)(0.0003f * SampleRate)));
            int fadeOut = Math.Min(n / 2, Math.Max(2, (int)(0.002f * SampleRate)));
            for (int i = 0; i < fadeIn; i++) tmp[i] *= i / (float)fadeIn;
            for (int i = 0; i < fadeOut; i++) tmp[n - 1 - i] *= i / (float)fadeOut;

            int offset = (int)(at * SampleRate);
            int copies = IsLoop ? LoopPeriods : 1;
            for (int k = 0; k < copies; k++)
            {
                int dst = offset + k * _period;
                for (int i = 0; i < n; i++)
                {
                    int j = dst + i;
                    if (j < 0) continue;
                    if (j >= Data.Length) break;
                    Data[j] += tmp[i];
                }
            }
            return this;
        }
    }
}
