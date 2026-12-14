using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim.AudioSynth
{
    /// <summary>
    /// Turns a <see cref="TrackDef"/> into note events. Harmony, drums, bass and arpeggio shapes are
    /// authored data; melodies and counter-melodies are composed here by rule from the track's seed:
    ///
    ///  * each section is four two-bar phrases — a, a (sequenced, half cadence), b (contrast, higher),
    ///    a′ (cadence onto the final chord);
    ///  * motion is mostly stepwise, a leap is followed by a step back, notes on the beat are chord tones;
    ///  * when a section returns, its contrasting phrase is re-composed and long notes gain ornaments.
    ///
    /// Nothing is transcribed from existing music: every tune is a product of these rules and a hash
    /// of the track's identifier.
    /// </summary>
    internal static class MusicComposer
    {
        private sealed class MelNote
        {
            public int Step, Degree, Len, Vel;
            public bool Strong, Final;
        }

        private sealed class Motif
        {
            public int[] Onsets;
            public int[] Moves;
        }

        private const int EndNone = 0, EndHalf = 1, EndFull = 2;

        public static CompiledTrack Compile(TrackDef d)
        {
            int S = d.StepsPerBar;
            int slots = d.Form.Length;
            int steps = slots * 8 * S;
            List<NoteEvent>[] lists = new List<NoteEvent>[steps];
            for (int i = 0; i < steps; i++) lists[i] = new List<NoteEvent>(8);
            ulong seed = Rng.Hash("music/" + d.Id);
            int tonic = d.Key <= 6 ? 60 + d.Key : 48 + d.Key;

            Dictionary<char, Chord[][]> parsed = new Dictionary<char, Chord[][]>();
            foreach (SectionDef sec in d.Sections) parsed[sec.Name] = ParseChords(sec.Chords, d.Scale);

            int[] repeats = new int[26];
            Rng zenRng = new Rng(seed, 3UL);
            int counterPrev = tonic - 5;
            for (int slot = 0; slot < slots; slot++)
            {
                char letter = d.Form[slot];
                bool light = char.IsLower(letter);
                SectionDef sec = d.Section(letter);
                int sectionIndex = sec.Name - 'A';
                int repeat = repeats[sectionIndex]++;
                Chord[][] chords = parsed[sec.Name];
                int baseStep = slot * 8 * S;

                EmitPads(d, chords, tonic, baseStep, lists);
                EmitZenBells(d, chords, tonic, baseStep, zenRng, lists);
                EmitBass(d, sec, chords, parsed[d.Section(d.Form[(slot + 1) % slots]).Name], tonic, baseStep, lists);
                EmitArp(d, sec, chords, tonic, baseStep, lists);
                EmitDrums(d, sec, baseStep, light, lists);

                List<MelNote> melody = Melody(d, chords, seed, sectionIndex, repeat);
                EmitLead(d, melody, chords, tonic, baseStep, light, lists);
                counterPrev = EmitCounter(d, melody, chords, tonic, baseStep, counterPrev, new Rng(seed ^ (ulong)(slot + 11), 13UL), lists);
            }

            CompiledTrack track = new CompiledTrack
            {
                Def = d, Steps = steps, StepSeconds = 60f / d.Bpm / 4f, StepStart = new int[steps + 1]
            };
            int total = 0;
            for (int i = 0; i < steps; i++) { track.StepStart[i] = total; total += lists[i].Count; }
            track.StepStart[steps] = total;
            track.Events = new NoteEvent[total];
            for (int i = 0; i < steps; i++) lists[i].CopyTo(track.Events, track.StepStart[i]);
            return track;
        }

        // ------------------------------------------------------------------ harmony helpers

        private static Chord[][] ParseChords(string text, ScaleKind scale)
        {
            string[] tokens = text.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length != 8) throw new ArgumentException("A section needs exactly eight bars of chords: " + text);
            Chord[][] bars = new Chord[8][];
            for (int i = 0; i < 8; i++)
            {
                string[] halves = tokens[i].Split(',');
                Chord first = Chord.Parse(halves[0], scale);
                Chord second = halves.Length > 1 ? Chord.Parse(halves[1], scale) : first;
                bars[i] = new[] { first, second };
            }
            return bars;
        }

        private static Chord ChordAt(Chord[][] chords, int stepInSection, int stepsPerBar)
        {
            int bar = MusicTheory.Mod(stepInSection / stepsPerBar, 8);
            int half = (stepInSection % stepsPerBar) < stepsPerBar / 2 ? 0 : 1;
            return chords[bar][half];
        }

        /// <summary>Lowest MIDI note at or above <paramref name="floor"/> whose pitch class matches <paramref name="semitone"/> above the tonic.</summary>
        private static int Fold(int tonic, int semitone, int floor)
        {
            int note = tonic + semitone;
            while (note < floor) note += 12;
            while (note >= floor + 12) note -= 12;
            return note;
        }

        private static bool IsChordDegree(int degree, Chord c)
        {
            int rel = MusicTheory.Mod(degree - c.RootDegree, 7);
            return rel == 0 || rel == 2 || rel == 4;
        }

        /// <summary>Nearest chord tone (in scale-degree space) to <paramref name="degree"/>; ties go the way the line is moving.</summary>
        private static int NearestChordTone(int degree, Chord c, int direction)
        {
            for (int distance = 0; distance < 4; distance++)
            {
                int first = direction >= 0 ? degree + distance : degree - distance;
                int second = direction >= 0 ? degree - distance : degree + distance;
                if (IsChordDegree(first, c)) return first;
                if (IsChordDegree(second, c)) return second;
            }
            return degree;
        }

        private static bool PentatonicOk(TrackDef d, int degree)
        {
            int m = MusicTheory.Mod(degree, 7);
            return MusicTheory.IsMinorish(d.Scale) ? (m != 1 && m != 5) : (m != 3 && m != 6);
        }

        private static bool OnBeat(TrackDef d, int stepInBar) => stepInBar % d.BeatSteps == 0;

        private static void Put(List<NoteEvent>[] lists, int step, int layer, int note, int velocity, int length, int pan = 0, bool drum = false)
        {
            if (step < 0 || step >= lists.Length) return;
            if (note < 0) note = 0; else if (note > 127) note = 127;
            if (velocity < 1) velocity = 1; else if (velocity > 127) velocity = 127;
            lists[step].Add(new NoteEvent
            {
                Layer = (byte)layer, Note = (byte)note, Velocity = (byte)velocity, IsDrum = drum,
                Length = (short)Math.Max(1, length), Pan = (sbyte)pan
            });
        }

        // ------------------------------------------------------------------ accompaniment

        private static void EmitPads(TrackDef d, Chord[][] chords, int tonic, int baseStep, List<NoteEvent>[] lists)
        {
            int S = d.StepsPerBar, half = S / 2;
            for (int slot = 0; slot < 16;)
            {
                Chord c = chords[slot / 2][slot % 2];
                int run = 1;
                while (slot + run < 16 && run < 4 && chords[(slot + run) / 2][(slot + run) % 2].SameAs(c)) run++;
                int step = baseStep + slot * half;
                int length = run * half;
                // A fixed register window gives smooth voice leading for free: each pitch class always lands in the same octave.
                int tones = c.Seventh > 0 ? 4 : 3;
                for (int k = 0; k < tones; k++)
                    Put(lists, step, MusicLayer.Pad, Fold(tonic, c.Tone(k), d.PadCentre - 5), 88, length, (k - 1) * 30);
                Put(lists, step, MusicLayer.ZenPad, Fold(tonic, c.Root, 45), 90, length, -20);
                Put(lists, step, MusicLayer.ZenPad, Fold(tonic, c.Root + c.Fifth, 57), 80, length, 25);
                Put(lists, step, MusicLayer.ZenPad, Fold(tonic, c.Root + c.Third, 64), 72, length, 0);
                slot += run;
            }
        }

        private static void EmitZenBells(TrackDef d, Chord[][] chords, int tonic, int baseStep, Rng rng, List<NoteEvent>[] lists)
        {
            int S = d.StepsPerBar;
            int previous = -1;
            for (int bar = 0; bar < 8; bar++)
            {
                for (int q = 0; q < 4; q++)
                {
                    float chance = q == 0 ? 0.75f : (q == 2 ? 0.55f : (q == 3 ? 0.3f : 0.18f));
                    if (!rng.Chance(chance)) continue;
                    int local = q * S / 4;
                    Chord c = chords[bar][local < S / 2 ? 0 : 1];
                    int note = Fold(tonic, c.Tone(rng.NextInt(3)), 76);
                    if (note == previous) note = Fold(tonic, c.Tone(rng.NextInt(3)), 76);
                    previous = note;
                    Put(lists, baseStep + bar * S + local, MusicLayer.ZenBell, note, 70 + rng.NextInt(40), S / 2, rng.Range(-60, 61));
                }
            }
        }

        private static void EmitBass(TrackDef d, SectionDef sec, Chord[][] chords, Chord[][] nextChords, int tonic, int baseStep, List<NoteEvent>[] lists)
        {
            string pattern = sec.Bass;
            if (string.IsNullOrEmpty(pattern)) return;
            int S = d.StepsPerBar;
            int[] scale = MusicTheory.Scale(d.Scale);
            int total = 8 * S;
            for (int step = 0; step < total; step++)
            {
                char ch = pattern[step % pattern.Length];
                if (ch == '.' || ch == '-') continue;
                int length = 1;
                while (step + length < total && pattern[(step + length) % pattern.Length] == '-') length++;
                // Without an explicit hold a note rings through up to two following rests (but never across a bar line).
                while (length < 3 && (step + length) % S != 0 && pattern[(step + length) % pattern.Length] == '.') length++;
                Chord c = ChordAt(chords, step, S);
                int root = Fold(tonic, c.Root, d.BassLow);
                int note;
                switch (ch)
                {
                    case 'R': note = root + 12; break;
                    case 'f': note = root + c.Fifth; if (note > d.BassLow + 16) note -= 12; break;
                    case 't': note = root + c.Third; break;
                    case 'a':
                    {
                        // Step up into the next bar's root from the scale note below it.
                        int nextBar = step / S + 1;
                        Chord next = nextBar < 8 ? chords[nextBar][0] : nextChords[0][0];
                        int below = MusicTheory.Mod(scale[next.RootDegree] - scale[(next.RootDegree + 6) % 7], 12);
                        if (below == 0 || below > 3) below = 2;
                        note = Fold(tonic, next.Root, d.BassLow) - below;
                        if (note < d.BassLow - 3) note += 12;
                        break;
                    }
                    default: note = root; break;
                }
                bool accent = step % S == 0;
                Put(lists, baseStep + step, MusicLayer.Bass, note, accent ? 112 : 94, length);
            }
        }

        private static void EmitArp(TrackDef d, SectionDef sec, Chord[][] chords, int tonic, int baseStep, List<NoteEvent>[] lists)
        {
            string pattern = sec.Arp;
            if (string.IsNullOrEmpty(pattern)) return;
            int S = d.StepsPerBar;
            int total = 8 * S;
            int[] tones = new int[3];
            int count = 0;
            for (int step = 0; step < total; step++)
            {
                char ch = pattern[step % pattern.Length];
                if (ch < '0' || ch > '5') continue;
                int length = 1;
                while (step + length < total && pattern[(step + length) % pattern.Length] == '-') length++;
                if (length == 1 && (step + 1) % S != 0 && pattern[(step + 1) % pattern.Length] == '.') length = 2;
                Chord c = ChordAt(chords, step, S);
                for (int k = 0; k < 3; k++) tones[k] = Fold(tonic, c.Tone(k), d.ArpBase);
                Array.Sort(tones);
                int index = ch - '0';
                int note = tones[index % 3] + 12 * (index / 3);
                bool accent = step % d.BeatSteps == 0;
                Put(lists, baseStep + step, MusicLayer.Arp, note, accent ? 100 : 80, length, (count++ & 1) == 0 ? -40 : 40);
            }
        }

        private static void EmitDrums(TrackDef d, SectionDef sec, int baseStep, bool light, List<NoteEvent>[] lists)
        {
            int S = d.StepsPerBar;
            int total = 8 * S;
            int fillStart = total - S / 2;
            for (int step = 0; step < total; step++)
            {
                int at = baseStep + step;
                char k = At(sec.Kick, step), s = At(sec.Snare, step), h = At(sec.Hat, step), p = At(sec.Perc, step);
                if (step >= fillStart && !string.IsNullOrEmpty(d.Fill)) s = d.Fill[(step - fillStart) % d.Fill.Length];

                if (k == 'x' || k == 'X' || k == 'o')
                    Put(lists, at, MusicLayer.DrumsLight, Drum.Kick, k == 'X' ? 125 : (k == 'o' ? 70 : 108), 1, 0, true);
                if (h == 'x' || h == 'X')
                    Put(lists, at, MusicLayer.DrumsLight, Drum.Hat, h == 'X' ? 105 : 72, 1, 0, true);
                if (light) continue;
                if (h == 'o') Put(lists, at, MusicLayer.DrumsFull, Drum.OpenHat, 84, 1, 0, true);
                if (s == 'x' || s == 'X' || s == 'g')
                    Put(lists, at, MusicLayer.DrumsFull, Drum.Snare, s == 'X' ? 122 : (s == 'g' ? 48 : 102), 1, 0, true);
                if (s == 't') Put(lists, at, MusicLayer.DrumsFull, Drum.PercB, 104, 1, 0, true);
                if (p == 'a' || p == 'A') Put(lists, at, MusicLayer.DrumsFull, Drum.PercA, p == 'A' ? 112 : 80, 1, 0, true);
                if (p == 'b' || p == 'B') Put(lists, at, MusicLayer.DrumsFull, Drum.PercB, p == 'B' ? 112 : 80, 1, 0, true);
            }
        }

        private static char At(string pattern, int step) => string.IsNullOrEmpty(pattern) ? '.' : pattern[step % pattern.Length];

        // ------------------------------------------------------------------ melody

        private static List<MelNote> Melody(TrackDef d, Chord[][] chords, ulong seed, int sectionIndex, int repeat)
        {
            int S = d.StepsPerBar;
            Rng rng = new Rng(seed ^ ((ulong)(sectionIndex + 1) * 0x9E3779B1UL), 5UL);
            Motif a = NewMotif(d, rng, sectionIndex % 2 == 0 ? 0 : 2);
            Motif b = NewMotif(d, rng, sectionIndex % 2 == 0 ? 2 : 1);
            int sequence = rng.Chance(0.5f) ? 1 : -1;
            Rng variation = new Rng(seed ^ (ulong)(sectionIndex * 31 + repeat * 131 + 7), 9UL);
            if (repeat > 0) b = NewMotif(d, variation, 3 + repeat); // the contrasting phrase is re-composed when a section returns

            // The singable range comes from the track's MIDI limits; later sections sit a little higher within it.
            int tonic = d.Key <= 6 ? 60 + d.Key : 48 + d.Key;
            int lo = -14, hi = 21;
            while (tonic + MusicTheory.DegreeToSemitone(d.Scale, lo) + d.LeadShift < d.LeadLow) lo++;
            while (tonic + MusicTheory.DegreeToSemitone(d.Scale, hi) + d.LeadShift > d.LeadHigh) hi--;
            int centre = d.LeadCentre + (sectionIndex > 0 ? 2 : 0);
            if (centre > hi - 4) centre = hi - 4;
            if (centre < lo + 3) centre = lo + 3;
            List<MelNote> notes = new List<MelNote>();
            Realise(d, a, chords, 0, centre, EndNone, lo, hi, notes);
            Realise(d, a, chords, 2, centre + sequence, EndHalf, lo, hi, notes);
            Realise(d, b, chords, 4, centre + 3, EndNone, lo, hi, notes);
            Realise(d, CadenceMotif(a, S), chords, 6, centre, EndFull, lo, hi, notes);

            if (repeat > 0) Ornament(d, notes, variation);
            for (int i = 0; i < notes.Count; i++)
            {
                MelNote n = notes[i];
                n.Vel = (n.Final ? 98 : (n.Strong ? 106 : 86)) + variation.Range(-6, 7);
            }
            return notes;
        }

        /// <summary>Step within a two-bar phrase on which its last, long note falls.</summary>
        private static int CadenceStep(TrackDef d)
        {
            int S = d.StepsPerBar;
            return S == 12 && d.BeatSteps == 4 ? S : S + S / 2; // waltzes hold the whole second bar
        }

        private static Motif NewMotif(TrackDef d, Rng rng, int flavour)
        {
            int S = d.StepsPerBar, B = d.BeatSteps;
            int sub = B == 6 ? 2 : B / 2;
            int cadence = CadenceStep(d);
            List<int> onsets = new List<int>();
            for (int s = 0; s < cadence; s++)
            {
                int inBar = s % S;
                float p;
                if (s == 0) p = 0.92f;
                else if (inBar % B == 0) p = 0.5f + 0.42f * d.Density;
                else if (inBar % sub == 0) p = 0.12f + 0.62f * d.Density;
                else p = 0.55f * d.Syncopation * d.Density;
                if (cadence - s <= sub) p *= 0.4f; // leave room before the long note
                if (rng.Chance(p)) onsets.Add(s);
            }
            if (onsets.Count == 0 || onsets[0] > B) onsets.Insert(0, 0);
            if (onsets.Count < 3)
            {
                for (int s = B; s < cadence && onsets.Count < 3; s += B)
                    if (!onsets.Contains(s)) onsets.Add(s);
                onsets.Sort();
            }
            onsets.Add(cadence);

            int count = onsets.Count;
            int[] moves = new int[count];
            int contour = (flavour + rng.NextInt(2)) % 5;
            float leapChance = 0.05f + 0.16f * d.Leap;
            float thirdChance = 0.16f + 0.12f * d.Leap;
            for (int k = 1; k < count; k++)
            {
                float u = k / (float)(count - 1);
                int dir;
                switch (contour)
                {
                    case 0: dir = u <= 0.55f ? 1 : -1; break;           // arch
                    case 1: dir = u <= 0.5f ? -1 : 1; break;            // valley
                    case 2: dir = 1; break;                             // climb
                    case 3: dir = -1; break;                            // fall
                    default: dir = ((k - 1) / 2) % 2 == 0 ? 1 : -1; break; // wave
                }
                if (rng.Chance(0.2f)) dir = -dir;
                int magnitude;
                float r = rng.NextFloat();
                if (r < leapChance) magnitude = 3 + rng.NextInt(2);
                else if (r < leapChance + thirdChance) magnitude = 2;
                else if (r < leapChance + thirdChance + 0.08f) magnitude = 0;
                else magnitude = 1;
                int previous = moves[k - 1];
                if (previous >= 3) { dir = -1; magnitude = 1; }         // recover from a leap by step, the other way
                else if (previous <= -3) { dir = 1; magnitude = 1; }
                moves[k] = dir * magnitude;
            }
            return new Motif { Onsets = onsets.ToArray(), Moves = moves };
        }

        /// <summary>The opening bar of a motif followed by a single long note on the next downbeat.</summary>
        private static Motif CadenceMotif(Motif a, int stepsPerBar)
        {
            List<int> onsets = new List<int>();
            List<int> moves = new List<int>();
            for (int k = 0; k < a.Onsets.Length; k++)
            {
                if (a.Onsets[k] >= stepsPerBar) break;
                onsets.Add(a.Onsets[k]);
                moves.Add(a.Moves[k]);
            }
            onsets.Add(stepsPerBar);
            moves.Add(-1);
            return new Motif { Onsets = onsets.ToArray(), Moves = moves.ToArray() };
        }

        private static void Realise(TrackDef d, Motif m, Chord[][] chords, int bar, int anchor, int end, int lo, int hi, List<MelNote> notes)
        {
            int S = d.StepsPerBar;
            int first = notes.Count;
            int previous = anchor;
            for (int k = 0; k < m.Onsets.Length; k++)
            {
                int local = m.Onsets[k];
                int step = bar * S + local;
                Chord c = ChordAt(chords, step, S);
                bool strong = OnBeat(d, local % S);
                int degree;
                if (k == 0)
                {
                    degree = NearestChordTone(anchor, c, 0);
                    strong = true;
                }
                else
                {
                    int move = m.Moves[k];
                    degree = previous + move;
                    if (degree > hi || degree < lo) { move = -move; degree = previous + move; }
                    if (strong) degree = NearestChordTone(degree, c, move);
                    else if (d.Pentatonic && !PentatonicOk(d, degree)) degree += move >= 0 ? 1 : -1;
                    if (degree == previous && notes.Count - first >= 2 && notes[notes.Count - 2].Degree == previous)
                        degree += move >= 0 ? 1 : -1; // never the same note three times running
                }
                notes.Add(new MelNote { Step = step, Degree = degree, Strong = strong });
                previous = degree;
            }

            int phraseEnd = (bar + 2) * S;
            for (int k = first; k < notes.Count; k++)
            {
                int next = k + 1 < notes.Count ? notes[k + 1].Step : phraseEnd - d.BeatSteps / 2;
                notes[k].Len = Math.Max(1, Math.Min(next - notes[k].Step, 2 * d.BeatSteps));
            }

            MelNote last = notes[notes.Count - 1];
            last.Final = true;
            last.Strong = true;
            last.Len = Math.Max(d.BeatSteps, Math.Min(phraseEnd - last.Step - d.BeatSteps / 2, 3 * d.BeatSteps));
            if (end != EndNone)
            {
                Chord c = ChordAt(chords, last.Step, S);
                int target = NearestChordTone(last.Degree, c, 0);
                if (end == EndFull && MusicTheory.Mod(target - c.RootDegree, 7) == 4)
                {
                    // Prefer to close on the root or third of the final chord rather than its fifth.
                    int down = target - 2, up = target + 3;
                    target = (up <= hi && target - lo < 3) ? up : down;
                }
                last.Degree = target;
                if (notes.Count - first >= 2)
                {
                    MelNote before = notes[notes.Count - 2];
                    if (Math.Abs(before.Degree - target) > 2) before.Degree = target + (before.Degree > target ? 1 : -1); // approach by step
                }
            }
        }

        /// <summary>Splits some long notes with a passing or neighbouring note so that a returning section is not a carbon copy.</summary>
        private static void Ornament(TrackDef d, List<MelNote> notes, Rng rng)
        {
            int count = notes.Count;
            for (int i = 0; i < count; i++)
            {
                MelNote n = notes[i];
                if (n.Final || n.Len < d.BeatSteps || !rng.Chance(0.3f)) continue;
                int half = n.Len / 2;
                if (half < 1) continue;
                int nextDegree = i + 1 < count ? notes[i + 1].Degree : n.Degree;
                int degree = nextDegree > n.Degree ? n.Degree + 1 : (nextDegree < n.Degree ? n.Degree - 1 : n.Degree + 1);
                if (d.Pentatonic && !PentatonicOk(d, degree)) continue;
                notes.Add(new MelNote { Step = n.Step + half, Degree = degree, Len = n.Len - half, Strong = false });
                n.Len = half;
            }
            notes.Sort((x, y) => x.Step.CompareTo(y.Step));
        }

        private static int MelodyNote(TrackDef d, MelNote n, Chord[][] chords, int tonic)
        {
            Chord c = ChordAt(chords, n.Step, d.StepsPerBar);
            return tonic + MusicTheory.DegreeToSemitone(d.Scale, n.Degree) + c.Alteration(n.Degree) + d.LeadShift;
        }

        private static void EmitLead(TrackDef d, List<MelNote> melody, Chord[][] chords, int tonic, int baseStep, bool light, List<NoteEvent>[] lists)
        {
            for (int i = 0; i < melody.Count; i++)
            {
                MelNote n = melody[i];
                int length = n.Len;
                if (light)
                {
                    // Breakdown: keep only the notes on the beat and let them ring.
                    if (!n.Strong) continue;
                    int j = i + 1;
                    while (j < melody.Count && !melody[j].Strong) j++;
                    int next = j < melody.Count ? melody[j].Step : n.Step + n.Len;
                    length = Math.Max(n.Len, Math.Min(next - n.Step, 2 * d.BeatSteps));
                }
                int note = MelodyNote(d, n, chords, tonic);
                Put(lists, baseStep + n.Step, MusicLayer.Lead, note, light ? n.Vel - 10 : n.Vel, length);
                if (!light) Put(lists, baseStep + n.Step, MusicLayer.LeadOctave, d.LeadShift >= 12 ? note - 12 : note + 12, n.Vel - 14, length, 20);
            }
        }

        /// <summary>
        /// A slower inner voice under the melody: two chord tones per bar, each the nearest to the last
        /// that is not simply doubling the lead; thirds between them are sometimes filled by a passing quaver.
        /// </summary>
        private static int EmitCounter(TrackDef d, List<MelNote> melody, Chord[][] chords, int tonic, int baseStep, int previous, Rng rng, List<NoteEvent>[] lists)
        {
            int S = d.StepsPerBar, half = S / 2;
            int lo = tonic - 12, hi = tonic + 3; // the tenor register, underneath the melody
            int[] line = new int[16];
            for (int slot = 0; slot < 16; slot++)
            {
                int step = slot * half;
                Chord c = chords[slot / 2][slot % 2];
                int leadClass = -1;
                for (int i = 0; i < melody.Count; i++)
                    if (melody[i].Step <= step && melody[i].Step + melody[i].Len > step)
                        leadClass = MusicTheory.Mod(MelodyNote(d, melody[i], chords, tonic), 12);

                int best = previous, bestCost = int.MaxValue;
                for (int k = 0; k < 3; k++)
                {
                    for (int note = Fold(tonic, c.Tone(k), lo); note <= hi; note += 12)
                    {
                        int cost = Math.Abs(note - previous) * 2;
                        if (note == previous) cost += 3;                       // keep the line moving
                        if (MusicTheory.Mod(note, 12) == leadClass) cost += 5; // do not double the melody
                        if (cost < bestCost) { bestCost = cost; best = note; }
                    }
                }
                line[slot] = best;
                previous = best;
            }

            for (int slot = 0; slot < 16; slot++)
            {
                int step = baseStep + slot * half;
                int length = half;
                int gap = slot + 1 < 16 ? line[slot + 1] - line[slot] : 0;
                if ((Math.Abs(gap) == 3 || Math.Abs(gap) == 4) && half >= 4 && rng.Chance(0.5f))
                {
                    length = half - 2;
                    Put(lists, step + length, MusicLayer.Counter, SnapToScale(d, tonic, line[slot] + gap / 2), 72, 2, -25);
                }
                Put(lists, step, MusicLayer.Counter, line[slot], slot % 2 == 0 ? 92 : 82, length, -25);
            }
            return previous;
        }

        private static int SnapToScale(TrackDef d, int tonic, int note)
        {
            int[] scale = MusicTheory.Scale(d.Scale);
            for (int offset = 0; offset < 3; offset++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int candidate = note + sign * offset;
                    int pc = MusicTheory.Mod(candidate - tonic, 12);
                    if (Array.IndexOf(scale, pc) >= 0) return candidate;
                }
            }
            return note;
        }
    }
}
