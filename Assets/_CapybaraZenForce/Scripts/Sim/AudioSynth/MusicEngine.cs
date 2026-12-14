using System;
using System.Collections.Generic;
using System.Threading;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>
    /// Real-time adaptive music: a step sequencer driving a small polyphonic soft-synth, with a
    /// tempo-synchronised echo, a shared reverb and a soft limiter. Tracks are data
    /// (<see cref="MusicTracks"/>); melodies are composed by rule (<see cref="MusicComposer"/>).
    ///
    /// Threading: <see cref="Play"/> and the property setters may be called from the main thread
    /// while <see cref="Read"/> runs on the audio thread. Requests cross over through a single
    /// interlocked word and volatile floats; <see cref="Read"/> takes no locks and never allocates.
    /// For a fresh engine the output is a pure function of the calls made to it.
    /// </summary>
    public sealed class MusicEngine
    {
        private const int Block = 64;
        private const int DeckCount = 3;
        private const int MaxVoices = 40;
        private const int MaxDrums = 12;
        private const float MasterTrim = 0.9f;
        private const float ReverbWet = 2.6f;
        private const float AntiDenormal = 1e-18f;

        // ------------------------------------------------------------------ static catalogue

        private static readonly TrackDef[] Defs = MusicTracks.All;
        private static readonly string[] IdArray = BuildIds();
        private static readonly CompiledTrack[] Compiled = BuildCompiled();

        private static string[] BuildIds()
        {
            string[] ids = new string[Defs.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = Defs[i].Id;
            return ids;
        }

        private static CompiledTrack[] BuildCompiled()
        {
            CompiledTrack[] tracks = new CompiledTrack[Defs.Length];
            for (int i = 0; i < tracks.Length; i++) tracks[i] = MusicComposer.Compile(Defs[i]);
            return tracks;
        }

        /// <summary>All track identifiers: menu, hangar, the twelve worlds, boss, boss_final, survival, boss_rush, results.</summary>
        public static IReadOnlyList<string> TrackIds => IdArray;

        /// <summary>The track that a request for <paramref name="trackId"/> actually plays: an optional
        /// "music_" prefix is ignored, unknown ids map to "menu", and null or empty means silence (null).</summary>
        public static string ResolveTrackId(string trackId)
        {
            int index = IndexOf(trackId);
            return index < 0 ? null : IdArray[index];
        }

        /// <summary>Seconds before the track's arrangement repeats (0 for null / empty).</summary>
        public static float LoopSeconds(string trackId)
        {
            int index = IndexOf(trackId);
            return index < 0 ? 0f : Compiled[index].LoopSeconds;
        }

        /// <summary>Tempo in beats per minute (0 for null / empty).</summary>
        public static float Tempo(string trackId)
        {
            int index = IndexOf(trackId);
            return index < 0 ? 0f : Defs[index].Bpm;
        }

        /// <summary>
        /// Human-readable summary of a track for documentation and debugging: tempo, key, form and, bar by
        /// bar, the composed melody ("C5/4" = C5 held for four semiquaver steps), counter-melody and bass.
        /// </summary>
        public static string Describe(string trackId)
        {
            int index = IndexOf(trackId);
            if (index < 0) return "(silence)";
            CompiledTrack track = Compiled[index];
            TrackDef def = track.Def;
            string[] names = { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B" };
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append(def.Id).Append(": ").Append(def.Bpm).Append(" BPM, ").Append(def.StepsPerBar).Append(" steps per bar, key of ")
              .Append(names[def.Key]).Append(' ').Append(def.Scale).Append(def.Pentatonic ? " (pentatonic melody)" : "")
              .Append(", form ").Append(def.Form).Append(", loop ").Append(track.LoopSeconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append(" s\n");
            int[] layers = { MusicLayer.Lead, MusicLayer.Counter, MusicLayer.Bass };
            string[] labels = { "lead", "counter", "bass" };
            int S = def.StepsPerBar;
            for (int bar = 0; bar < track.Steps / S; bar++)
            {
                if (bar % 8 == 0)
                {
                    char letter = def.Form[bar / 8];
                    sb.Append("-- section ").Append(letter).Append(" (chords ").Append(def.Section(letter).Chords).Append(")\n");
                }
                for (int l = 0; l < layers.Length; l++)
                {
                    sb.Append("  bar ").Append((bar + 1).ToString("00")).Append(' ').Append(labels[l].PadRight(8));
                    for (int step = bar * S; step < (bar + 1) * S; step++)
                    {
                        for (int e = track.StepStart[step]; e < track.StepStart[step + 1]; e++)
                        {
                            NoteEvent ev = track.Events[e];
                            if (ev.IsDrum || ev.Layer != layers[l]) continue;
                            sb.Append(' ').Append(step - bar * S).Append(':').Append(names[ev.Note % 12]).Append(ev.Note / 12 - 1).Append('/').Append(ev.Length);
                        }
                    }
                    sb.Append('\n');
                }
            }
            return sb.ToString();
        }

        private static int IndexOf(string trackId)
        {
            if (string.IsNullOrEmpty(trackId)) return -1;
            if (trackId.StartsWith("music_", StringComparison.Ordinal)) trackId = trackId.Substring(6);
            for (int i = 0; i < IdArray.Length; i++)
                if (string.Equals(IdArray[i], trackId, StringComparison.Ordinal)) return i;
            return 0; // "menu" is always first
        }

        // ------------------------------------------------------------------ instance state

        private readonly int _sr;
        private readonly float _invSr;
        private readonly Deck[] _decks = new Deck[DeckCount];
        private readonly SchroederReverb _reverb;
        private readonly float[] _nl = new float[Block], _nr = new float[Block];   // "normal" bus: low-passed in Zen Mode
        private readonly float[] _zl = new float[Block], _zr = new float[Block];   // pads and Zen layers: never filtered
        private readonly float[] _sn = new float[Block], _sz = new float[Block];   // reverb sends of the two buses
        private readonly float[] _outL = new float[Block], _outR = new float[Block];
        private readonly float[] _revIn = new float[Block], _wetL = new float[Block], _wetR = new float[Block];
        private float[] _gainPrev = new float[MusicLayer.Count], _gainNow = new float[MusicLayer.Count];

        // Cross-thread hand-over.
        private long _request;
        private volatile string _currentTrack;
        private volatile float _intensityTarget = 0.5f, _zenTarget, _duckTarget;

        // Audio-thread state.
        private bool _primed;
        private float _intensity = 0.5f, _zen, _duck, _normalGain = 1f;
        private int _targetTrack = -1, _pendingTrack = -1;
        private float _pendingRate;
        private float _lpL1, _lpL2, _lpR1, _lpR2, _lpS1, _lpS2;
        private float _zlpL, _zlpR, _zlpS;
        private float _hpL, _hpR;
        private readonly float _hpCoef;

        public MusicEngine(int sampleRate)
        {
            if (sampleRate < 8000) sampleRate = 8000;
            if (sampleRate > 192000) sampleRate = 192000;
            _sr = sampleRate;
            _invSr = 1f / sampleRate;
            _reverb = new SchroederReverb(sampleRate, 0.72f, 0.45f);
            _hpCoef = 1f - MathF.Exp(-Dsp.Tau * 28f / sampleRate);
            for (int i = 0; i < DeckCount; i++) _decks[i] = new Deck(sampleRate);
        }

        public int SampleRate => _sr;

        /// <summary>The track most recently requested with <see cref="Play"/> (after fall-back), or null when silent.</summary>
        public string CurrentTrack => _currentTrack;

        /// <summary>0..1 adaptive layer: 0 = sparse (calm cruise), 1 = full arrangement (dense combat / boss).</summary>
        public float Intensity
        {
            get => _intensityTarget;
            set => _intensityTarget = Sanitise(value);
        }

        /// <summary>0..1: blends towards the serene arrangement (pads, bells, soft low-pass on the rest) while Zen Mode is active.</summary>
        public float ZenBlend
        {
            get => _zenTarget;
            set => _zenTarget = Sanitise(value);
        }

        /// <summary>0..1 temporary attenuation (pause menu, story lines): 0 = full level, 0.5 ≈ −6 dB, 1 = silent.</summary>
        public float Duck
        {
            get => _duckTarget;
            set => _duckTarget = Sanitise(value);
        }

        private static float Sanitise(float v) => v >= 0f ? (v > 1f ? 1f : v) : 0f; // NaN and negatives become 0

        /// <summary>
        /// Cross-fades to <paramref name="trackId"/> over <paramref name="fadeSeconds"/>. Unknown ids fall
        /// back to "menu"; null or "" fades to silence. Asking for the track that is already playing does
        /// nothing, and returning to a track that is still fading out resumes it instead of restarting.
        /// From complete silence the new track starts almost immediately (50 ms de-click ramp).
        /// </summary>
        public void Play(string trackId, float fadeSeconds = 1.5f)
        {
            int index = IndexOf(trackId);
            _currentTrack = index < 0 ? null : IdArray[index];
            if (!(fadeSeconds >= 0.005f)) fadeSeconds = 0.005f;
            if (fadeSeconds > 600f) fadeSeconds = 600f;
            long fadeMs = (long)(fadeSeconds * 1000f);
            long packed = (1L << 62) | (fadeMs << 16) | (long)(index + 1);
            Interlocked.Exchange(ref _request, packed);
        }

        /// <summary>
        /// Fills <paramref name="frames"/> × <paramref name="channels"/> interleaved samples starting at
        /// <paramref name="offset"/>. Mono receives the mid signal; channels beyond the second are zeroed.
        /// Allocation-free, never NaN, |sample| &lt; 1.
        /// </summary>
        public void Read(float[] interleaved, int offset, int frames, int channels)
        {
            if (interleaved == null || frames <= 0 || channels <= 0) return;
            if (offset < 0) offset = 0;
            int available = (interleaved.Length - offset) / channels;
            if (frames > available) frames = available;

            long request = Interlocked.Exchange(ref _request, 0L);
            if (request != 0L) Accept(request);

            if (!_primed)
            {
                _intensity = _intensityTarget;
                _zen = _zenTarget;
                _duck = _duckTarget;
                _normalGain = 1f - 0.5f * _zen;
                ComputeLayerGains(_gainPrev, _intensity, _zen);
                _primed = true;
            }

            int done = 0;
            while (done < frames)
            {
                int n = frames - done;
                if (n > Block) n = Block;
                RenderBlock(n);
                int o = offset + done * channels;
                if (channels == 1)
                {
                    for (int i = 0; i < n; i++) interleaved[o + i] = (_outL[i] + _outR[i]) * 0.5f;
                }
                else
                {
                    for (int i = 0; i < n; i++)
                    {
                        interleaved[o] = _outL[i];
                        interleaved[o + 1] = _outR[i];
                        for (int c = 2; c < channels; c++) interleaved[o + c] = 0f;
                        o += channels;
                    }
                }
                done += n;
            }
        }

        // ------------------------------------------------------------------ audio thread

        private void Accept(long request)
        {
            int index = (int)(request & 0xFFFF) - 1;
            int fadeMs = (int)((request >> 16) & 0xFFFFFFF);
            if (index == _targetTrack) return;
            _targetTrack = index;

            bool anyActive = false;
            for (int i = 0; i < DeckCount; i++) anyActive |= _decks[i].Active;
            float seconds = fadeMs * 0.001f;
            if (!anyActive && seconds > 0.05f) seconds = 0.05f;
            float rate = 1f / MathF.Max(1f, seconds * _sr);

            bool resumed = false;
            for (int i = 0; i < DeckCount; i++)
            {
                Deck d = _decks[i];
                if (!d.Active) continue;
                d.FadeRate = rate;
                if (d.TrackIndex == index && !resumed) { d.FadeTarget = 1f; resumed = true; }
                else d.FadeTarget = 0f;
            }
            _pendingTrack = resumed ? -1 : index;
            _pendingRate = rate;
        }

        private void TryStartPending()
        {
            Deck free = null, quietest = null;
            for (int i = 0; i < DeckCount; i++)
            {
                Deck d = _decks[i];
                if (!d.Active) { if (free == null) free = d; }
                else if (d.FadeTarget <= 0f && (quietest == null || d.Fade < quietest.Fade)) quietest = d;
            }
            if (free != null)
            {
                free.Start(Compiled[_pendingTrack], _pendingTrack);
                free.Fade = 0f;
                free.FadeTarget = 1f;
                free.FadeRate = _pendingRate;
                _pendingTrack = -1;
            }
            else if (quietest != null)
            {
                // Every deck is busy (three rapid track changes): hurry the quietest one out and start when it is free.
                float hurry = 1f / (0.012f * _sr);
                if (quietest.FadeRate < hurry) quietest.FadeRate = hurry;
            }
        }

        private static float Ramp(float x, float lo, float hi)
        {
            float t = (x - lo) / (hi - lo);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        private static void ComputeLayerGains(float[] g, float intensity, float zen)
        {
            g[MusicLayer.Pad] = (1f - 0.2f * intensity) * (1f + 0.15f * zen);
            g[MusicLayer.Bass] = 0.6f + 0.4f * Ramp(intensity, 0.05f, 0.45f);
            g[MusicLayer.Lead] = 0.72f + 0.28f * Ramp(intensity, 0.15f, 0.7f);
            g[MusicLayer.LeadOctave] = 0.55f * Ramp(intensity, 0.7f, 1f);
            g[MusicLayer.Arp] = Ramp(intensity, 0.1f, 0.45f);
            g[MusicLayer.Counter] = Ramp(intensity, 0.5f, 0.85f);
            g[MusicLayer.DrumsLight] = Ramp(intensity, 0.15f, 0.5f) * (1f - 0.85f * zen);
            g[MusicLayer.DrumsFull] = Ramp(intensity, 0.4f, 0.75f) * (1f - 0.92f * zen);
            g[MusicLayer.ZenPad] = zen;
            g[MusicLayer.ZenBell] = zen;
        }

        private void RenderBlock(int n)
        {
            // Smooth the control values so that layers, filter and level glide rather than step.
            float dt = n * _invSr;
            float ki = dt / 0.3f; if (ki > 1f) ki = 1f;
            float kz = dt / 0.22f; if (kz > 1f) kz = 1f;
            float kd = dt / 0.06f; if (kd > 1f) kd = 1f;
            _intensity += (_intensityTarget - _intensity) * ki;
            _zen += (_zenTarget - _zen) * kz;
            float duck0 = _duck;
            _duck += (_duckTarget - _duck) * kd;
            float duck1 = _duck;
            ComputeLayerGains(_gainNow, _intensity, _zen);

            if (_pendingTrack >= 0) TryStartPending();

            Array.Clear(_nl, 0, n); Array.Clear(_nr, 0, n);
            Array.Clear(_zl, 0, n); Array.Clear(_zr, 0, n);
            Array.Clear(_sn, 0, n); Array.Clear(_sz, 0, n);

            for (int k = 0; k < DeckCount; k++)
            {
                Deck d = _decks[k];
                if (!d.Active) continue;
                d.Render(n, _gainPrev, _gainNow);

                float f0 = d.Fade, f1 = f0;
                if (f1 < d.FadeTarget) { f1 += d.FadeRate * n; if (f1 > d.FadeTarget) f1 = d.FadeTarget; }
                else if (f1 > d.FadeTarget) { f1 -= d.FadeRate * n; if (f1 < d.FadeTarget) f1 = d.FadeTarget; }
                // Equal-power fade: two unrelated tracks keep constant loudness through the cross-fade.
                float a = MusicTables.Sin01(f0 * 0.25f), b = MusicTables.Sin01(f1 * 0.25f);
                float step = (b - a) / n;
                float send = d.ReverbLevel;
                float[] dnl = d.NL, dnr = d.NR, dzl = d.ZL, dzr = d.ZR, dsn = d.SN, dsz = d.SZ;
                for (int i = 0; i < n; i++)
                {
                    float g = a + step * i;
                    _nl[i] += dnl[i] * g; _nr[i] += dnr[i] * g;
                    _zl[i] += dzl[i] * g; _zr[i] += dzr[i] * g;
                    _sn[i] += dsn[i] * g * send; _sz[i] += dsz[i] * g * send;
                }
                d.Fade = f1;
                if (f1 <= 0f && d.FadeTarget <= 0f) d.Stop();
            }

            // Zen Mode: everything except pads and bells is turned down and low-passed (16 kHz → 650 Hz, 12 dB
            // per octave). The pads and Zen layers only lose their top (16 kHz → 2.4 kHz, 6 dB per octave), so
            // the serene arrangement is always darker than the normal one, whatever the track.
            float cutoff = 16000f * MathF.Pow(650f / 16000f, _zen);
            float lpCoef = 1f - MathF.Exp(-Dsp.Tau * cutoff * _invSr);
            if (cutoff > _sr * 0.4f) lpCoef = 1f;
            float zenCutoff = 16000f * MathF.Pow(2400f / 16000f, _zen);
            float zlpCoef = 1f - MathF.Exp(-Dsp.Tau * zenCutoff * _invSr);
            if (zenCutoff > _sr * 0.4f) zlpCoef = 1f;
            float ng0 = _normalGain, ng1 = 1f - 0.5f * _zen;
            _normalGain = ng1;
            float ngStep = (ng1 - ng0) / n;
            float m0 = MasterTrim * (1f - duck0), mStep = MasterTrim * (duck0 - duck1) / n;

            for (int i = 0; i < n; i++)
            {
                float ng = ng0 + ngStep * i;
                _lpL1 += lpCoef * (_nl[i] - _lpL1) + AntiDenormal; _lpL2 += lpCoef * (_lpL1 - _lpL2);
                _lpR1 += lpCoef * (_nr[i] - _lpR1) + AntiDenormal; _lpR2 += lpCoef * (_lpR1 - _lpR2);
                _lpS1 += lpCoef * (_sn[i] - _lpS1) + AntiDenormal; _lpS2 += lpCoef * (_lpS1 - _lpS2);
                _zlpL += zlpCoef * (_zl[i] - _zlpL) + AntiDenormal;
                _zlpR += zlpCoef * (_zr[i] - _zlpR) + AntiDenormal;
                _zlpS += zlpCoef * (_sz[i] - _zlpS) + AntiDenormal;
                _nl[i] = _lpL2 * ng + _zlpL;
                _nr[i] = _lpR2 * ng + _zlpR;
                _revIn[i] = _lpS2 * ng + _zlpS;
            }

            _reverb.ProcessBlock(_revIn, _wetL, _wetR, n);

            float hpL = _hpL, hpR = _hpR, hpCoef = _hpCoef;
            for (int i = 0; i < n; i++)
            {
                float master = m0 - mStep * i;
                float l = (_nl[i] + _wetL[i] * ReverbWet) * master;
                float r = (_nr[i] + _wetR[i] * ReverbWet) * master;
                // 28 Hz high-pass: no DC and no sub-sonic rumble for small speakers to choke on.
                hpL += hpCoef * (l - hpL) + AntiDenormal; l -= hpL;
                hpR += hpCoef * (r - hpR) + AntiDenormal; r -= hpR;
                l = Dsp.SoftLimit(l);
                r = Dsp.SoftLimit(r);
                // A comparison with NaN is false, so this also scrubs any non-finite value.
                _outL[i] = l > -1f && l < 1f ? l : 0f;
                _outR[i] = r > -1f && r < 1f ? r : 0f;
            }
            _hpL = hpL; _hpR = hpR;

            float[] swap = _gainPrev; _gainPrev = _gainNow; _gainNow = swap;
        }

        // ------------------------------------------------------------------ deck: one playing track

        private sealed class Deck
        {
            public bool Active;
            public int TrackIndex = -1;
            public float Fade, FadeTarget, FadeRate;
            public float ReverbLevel = 1f;
            public readonly float[] NL = new float[Block], NR = new float[Block];
            public readonly float[] ZL = new float[Block], ZR = new float[Block];
            public readonly float[] SN = new float[Block], SZ = new float[Block];
            private readonly float[] _dl = new float[Block];
            private readonly float[] _scratch = new float[Block];

            private readonly int _sr;
            private readonly SynthVoice[] _voices = new SynthVoice[MaxVoices];
            private readonly DrumVoice[] _drums = new DrumVoice[MaxDrums];
            private readonly float[] _delayL, _delayR;
            private int _delayPos, _delayLen;
            private float _delayFeedback, _delayDamp, _delayCoef;

            private CompiledTrack _track;
            private TrackDef _def;
            private int _step;
            private double _untilStep, _stepSamples;
            private uint _seed;

            // The Zen pad is only voiced while Zen Mode is audible. Its current chord is remembered so that
            // it can join within one step of ZenBlend rising, rather than waiting for the next chord change.
            private readonly NoteEvent[] _zenChord = new NoteEvent[4];
            private int _zenChordCount, _zenChordStepsLeft;
            private bool _zenChordSounding;

            public Deck(int sampleRate)
            {
                _sr = sampleRate;
                for (int i = 0; i < MaxVoices; i++) _voices[i] = new SynthVoice();
                for (int i = 0; i < MaxDrums; i++) _drums[i] = new DrumVoice();
                int max = (int)(sampleRate * 1.2f) + 8;
                _delayL = new float[max];
                _delayR = new float[max];
                _delayCoef = 1f - MathF.Exp(-Dsp.Tau * 3200f / sampleRate);
            }

            public void Start(CompiledTrack track, int index)
            {
                _track = track;
                _def = track.Def;
                TrackIndex = index;
                Active = true;
                ReverbLevel = _def.ReverbLevel;
                _step = 0;
                _untilStep = 0.0;
                _stepSamples = (double)track.StepSeconds * _sr;
                _seed = 0x9E3779B9u ^ (uint)(index * 7919 + 1);
                for (int i = 0; i < MaxVoices; i++) _voices[i].Kill();
                for (int i = 0; i < MaxDrums; i++) _drums[i].Kill();
                int length = (int)(_def.DelaySteps * _stepSamples);
                if (length < 16) length = 16;
                if (length > _delayL.Length) length = _delayL.Length;
                _delayLen = length;
                Array.Clear(_delayL, 0, _delayL.Length);
                Array.Clear(_delayR, 0, _delayR.Length);
                _delayPos = 0;
                _delayDamp = 0f;
                _delayFeedback = _def.DelayFeedback;
                _zenChordCount = 0;
                _zenChordStepsLeft = 0;
                _zenChordSounding = false;
            }

            public void Stop()
            {
                Active = false;
                Fade = 0f;
                for (int i = 0; i < MaxVoices; i++) _voices[i].Kill();
                for (int i = 0; i < MaxDrums; i++) _drums[i].Kill();
            }

            private uint NextSeed()
            {
                uint x = _seed;
                x ^= x << 13; x ^= x >> 17; x ^= x << 5;
                _seed = x;
                return x;
            }

            public void Render(int n, float[] gain0, float[] gain1)
            {
                Array.Clear(NL, 0, n); Array.Clear(NR, 0, n);
                Array.Clear(ZL, 0, n); Array.Clear(ZR, 0, n);
                Array.Clear(SN, 0, n); Array.Clear(SZ, 0, n);
                Array.Clear(_dl, 0, n);

                int done = 0;
                float invN = 1f / n;
                while (done < n)
                {
                    if (_untilStep <= 0.0)
                    {
                        Trigger(gain1);
                        double length = _stepSamples;
                        if (_def.Swing > 0f) length *= (_step & 1) == 0 ? 1.0 + _def.Swing : 1.0 - _def.Swing;
                        _untilStep += length;
                        if (++_step >= _track.Steps) _step = 0;
                    }
                    int m = n - done;
                    int until = (int)Math.Ceiling(_untilStep);
                    if (until < 1) until = 1;
                    if (m > until) m = until;

                    float t0 = done * invN, t1 = (done + m) * invN;
                    for (int v = 0; v < MaxVoices; v++)
                    {
                        SynthVoice voice = _voices[v];
                        if (!voice.Active) continue;
                        float g0 = gain0[voice.Layer], g1 = gain1[voice.Layer];
                        float a = g0 + (g1 - g0) * t0, b = g0 + (g1 - g0) * t1;
                        if (voice.ZenBus) voice.Render(ZL, ZR, SZ, _dl, _scratch, done, m, a, b);
                        else voice.Render(NL, NR, SN, _dl, _scratch, done, m, a, b);
                    }
                    for (int v = 0; v < MaxDrums; v++)
                    {
                        DrumVoice drum = _drums[v];
                        if (!drum.Active) continue;
                        float g0 = gain0[drum.Layer], g1 = gain1[drum.Layer];
                        drum.Render(NL, NR, SN, done, m, g0 + (g1 - g0) * t0, g0 + (g1 - g0) * t1);
                    }
                    _untilStep -= m;
                    done += m;
                }

                // Ping-pong echo: the send enters on the left, its repeat crosses to the right and feeds back darker.
                float[] dl = _delayL, dr = _delayR;
                int pos = _delayPos, len = _delayLen;
                float feedback = _delayFeedback, damp = _delayDamp, coef = _delayCoef;
                for (int i = 0; i < n; i++)
                {
                    float outL = dl[pos], outR = dr[pos];
                    damp += coef * (outR - damp);
                    dl[pos] = _dl[i] + damp * feedback + AntiDenormal;
                    dr[pos] = outL;
                    if (++pos >= len) pos = 0;
                    NL[i] += outL;
                    NR[i] += outR;
                }
                _delayPos = pos;
                _delayDamp = damp;
            }

            private void Trigger(float[] gain)
            {
                CompiledTrack track = _track;
                TrackDef def = _def;
                NoteEvent[] events = track.Events;
                int end = track.StepStart[_step + 1];
                bool zenAudible = gain[MusicLayer.ZenPad] >= 0.002f;
                bool newZenChord = false;
                if (_zenChordStepsLeft > 0) _zenChordStepsLeft--;
                for (int i = track.StepStart[_step]; i < end; i++)
                {
                    NoteEvent e = events[i];
                    int layer = e.Layer;
                    float velocity = e.Velocity * (1f / 127f);
                    if (layer == MusicLayer.ZenPad)
                    {
                        if (!newZenChord) { newZenChord = true; _zenChordCount = 0; _zenChordStepsLeft = e.Length; _zenChordSounding = zenAudible; }
                        if (_zenChordCount < _zenChord.Length) _zenChord[_zenChordCount++] = e;
                        if (!zenAudible) continue;
                    }
                    if (e.IsDrum)
                    {
                        if (gain[layer] < 0.002f) continue; // nobody would hear it: save the voice
                        DrumPatch patch = def.Kit[e.Note];
                        if (patch == null) continue;
                        DrumVoice drum = FreeDrum();
                        drum.Start(patch, velocity * def.DrumLevel, layer, _sr, NextSeed());
                        continue;
                    }

                    MusicPatch p;
                    float level;
                    bool zenBus = false;
                    switch (layer)
                    {
                        case MusicLayer.Pad: p = def.Pad; level = def.PadLevel; zenBus = true; break;
                        case MusicLayer.Bass: p = def.Bass; level = def.BassLevel; break;
                        case MusicLayer.Lead: p = def.Lead; level = def.LeadLevel; break;
                        case MusicLayer.LeadOctave: p = def.Lead; level = def.LeadLevel; break;
                        case MusicLayer.Arp: p = def.Arp; level = def.ArpLevel; break;
                        case MusicLayer.Counter: p = def.Counter; level = def.LeadLevel; break;
                        case MusicLayer.ZenPad: p = def.ZenPad; level = 1f; zenBus = true; break;
                        default: p = def.ZenBell; level = 1f; zenBus = true; break;
                    }
                    if (p == null) continue;
                    // Short-lived layers that are currently faded out are skipped; sustained ones always run
                    // so that they are already sounding when their layer fades in.
                    if (layer != MusicLayer.Pad && layer != MusicLayer.Bass && layer != MusicLayer.Lead && layer != MusicLayer.ZenPad
                        && gain[layer] < 0.002f) continue;

                    SynthVoice voice = FreeVoice();
                    int gate = (int)(e.Length * _stepSamples);
                    voice.Start(p, e.Note, velocity, level, gate, e.Pan * 0.01f, layer, zenBus, _sr, NextSeed());
                }

                if (zenAudible && !_zenChordSounding && _zenChordStepsLeft > 0 && def.ZenPad != null)
                {
                    // Zen Mode has just become audible part-way through a chord: bring the pad in now.
                    for (int k = 0; k < _zenChordCount; k++)
                    {
                        NoteEvent e = _zenChord[k];
                        SynthVoice voice = FreeVoice();
                        voice.Start(def.ZenPad, e.Note, e.Velocity * (1f / 127f), 1f, (int)(_zenChordStepsLeft * _stepSamples),
                            e.Pan * 0.01f, MusicLayer.ZenPad, true, _sr, NextSeed());
                    }
                    _zenChordSounding = true;
                }
            }

            private SynthVoice FreeVoice()
            {
                SynthVoice quietest = _voices[0];
                for (int i = 0; i < MaxVoices; i++)
                {
                    SynthVoice v = _voices[i];
                    if (!v.Active) return v;
                    if (v.Level < quietest.Level) quietest = v;
                }
                return quietest;
            }

            private DrumVoice FreeDrum()
            {
                DrumVoice quietest = _drums[0];
                for (int i = 0; i < MaxDrums; i++)
                {
                    DrumVoice v = _drums[i];
                    if (!v.Active) return v;
                    if (v.Level < quietest.Level) quietest = v;
                }
                return quietest;
            }
        }
    }
}
