# Procedural audio: measurement report

Everything the game plays is synthesised by the engine-free library in
`Assets/_CapybaraZenForce/Scripts/Sim/AudioSynth` (124 sound effects from `SfxLibrary`, 19 adaptive
music tracks from `MusicEngine`). There are no samples and no borrowed melodies: the tunes are composed
by a rule-based generator from each track's identifier.

> **How this audio was verified.** The session that wrote it ran in a headless container with no
> sound output. The audio has been checked **by measurement and by inspecting spectrograms only. It has
> not been auditioned by a human**, so nothing here says whether it sounds pleasant, only that it is
> not silent, clipped, harsh, clicky, DC-offset or non-deterministic, and that its structure on paper
> is what the design calls for. Listening to it, in the game and on small speakers, is still to do.

| What | State | How verified |
|---|---|---|
| `Scripts/Sim/AudioSynth` library | Tested | Compiled by the .NET 8.0.134 SDK as netstandard2.1 (`Tools/SimTests/Sim`); 47 tests in `AudioSynthTests` pass under `dotnet test` in both Release and Debug. Not compiled by Unity and not run on Unity's Mono. |
| Sound design and music | Prototype | Measured (tables below) and inspected as spectrograms rendered by the bake tool. **Not auditioned.** |
| Playback in the game | Not started | No Unity-side player uses the library yet; that belongs to the Game layer. |

## Reproducing this report

    dotnet test Tools/SimTests/SimTests.sln -c Release
    Tools/Bake/AudioBake/render_previews.sh      # bakes WAVs to Tools/Bake/AudioBake/out (git-ignored), redraws the PNGs,
                                                 # writes out/report.md and out/speed.txt (the tables below)

The bake tool (`Tools/Bake/AudioBake`, a stand-alone .NET 8 console project) can also be run by hand:
`sfx <outDir>`, `music <outDir> [seconds] [intensity] [zenBlend]`, `demo <outDir>`, `report [markdown]`,
`speed` and `describe [trackId]` (prints the composed notes bar by bar). `spectrogram.py` needs python3
with numpy and matplotlib. Rendering is deterministic, so the tables and pictures are reproducible;
only the timing figures vary from run to run.

## Test results

`dotnet test Tools/SimTests/SimTests.sln -c Release`, last line as observed:

    Failed!  - Failed:     2, Passed:   114, Skipped:     0, Total:   116, Duration: 43 s - CapybaraZenForce.Sim.Tests.dll (net8.0)

The two failures are `ContentTests.Database_IsInternallyConsistent` and
`ProgressionTests.EveryAchievement_CanBeCompleted_AndPaysExactlyOnce`. Both failed in the same way before
the audio library existed (baseline run: 67 of 69 passed) and neither touches audio. The audio suite on
its own (`--filter FullyQualifiedName~AudioSynthTests`):

    Passed!  - Failed:     0, Passed:    47, Skipped:     0, Total:    47, Duration: 26 s - CapybaraZenForce.Sim.Tests.dll (net8.0)

A Debug run of the whole solution gave the same 114 passed / 2 failed.

What the audio tests establish, with figures from the last Release run:

- All 124 contracted ids exist exactly once with a sensible `SfxInfo`; every sound is finite and peaks at
  0.90; the lowest RMS is 0.082, the largest DC offset 0.001 and the largest share of power above 8 kHz
  0.42 %; lengths are 0.04 to 2.5 s (stingers up to 3.4 s); one-shots start and end at silence.
- The nine loops are exactly the eight beam loops and `zen_ambience_loop`; at the wrap neither the jump
  nor the change of slope exceeds what occurs inside the loop (seam / RMS step 0.18 to 0.98).
- Rendering twice gives identical samples; all 124 sounds differ; the eight beam loops and the twelve
  specials are pairwise distinct in spectrum and envelope (closest pairs: Solar Lance / Verdant Pulse,
  distance 0.187; Carpet Bomb / Phoenix Ascension, 0.346; the test demands more than 0.12).
- Every track renders ten seconds without NaN, below full scale, with sound in every second and in both
  channels; two fresh engines agree sample for sample; no two tracks correlate above 0.18; every loop
  lasts 55.8 s or more.
- Intensity 1 has 1.6 to 2.3 times the RMS of intensity 0 on every track. Zen Mode removes 7.8 to
  12.6 dB of the power above 2 kHz on every track while keeping 62 to 87 % of the RMS level.
- Cross-fades of 1.5 s, 0.25 s and 0.02 s, the loop wrap, and Intensity / ZenBlend / Duck thrown from end
  to end twice a second produce no sample-to-sample step larger than steady playback does (largest steps
  0.265, 0.175 and 0.194 against 0.23 to 0.28 for the steady tracks).
- `Read` allocates nothing (`GC.GetAllocatedBytesForCurrentThread`), during steady playback and while
  tracks and controls change; it tolerates any buffer size, mono, six channels, offsets and bad
  arguments; `Play` hammered from a second thread never produced NaN or an exception.

## Speed of `MusicEngine.Read`

Requirement: at least 20 times faster than real time on one core at 44.1 kHz stereo.
Measured with `czf-audiobake speed` (Release build, .NET 8, one thread, Intel Xeon 2.1 GHz virtual
machine shared with other jobs; 30 s per track at intensity 1 and ZenBlend 0.5, which keeps every layer
sounding):

```
track                x real time   (intensity 1, zen 0.5, 30 s at 44.1 kHz stereo, 1024-frame reads)
menu                        55.1
hangar                      73.5
orange_island               60.7
emerald_amazon              68.7
candy_cosmos                55.7
ocean_of_dreams             61.3
frost_kingdom               60.5
volcano_realm               58.7
sky_temple                  99.2
cyber_city                  65.4
asteroid_frontier           68.5
gravity_galaxy              83.5
dream_wonderland            58.0
nightmare_citadel           65.2
boss                        58.0
boss_final                  50.2
survival                    62.5
boss_rush                   56.2
results                     66.0
slowest track: 50.2x real time
(no track)                 539.6
(cross-fading)              28.7
```

The table is the last run. Timing on this machine is noisy: over the eight runs made while finishing the
library, the slowest track of a run measured between 36.5x and 55.3x real time and single tracks ranged
from 36.5x to 100.7x. The worst case, two full arrangements cross-fading for the whole measurement, was
27.6x to 30.3x. An idle engine (master chain only) runs at 500x or more. The test asserts 8x for a single
track and 4x for the cross-fade in Release (3x and 1.5x in Debug, where 20x to 27x and 11.6x were
measured). **Not measured:** Unity's Mono or IL2CPP, and any phone or console CPU.

## Still questionable

Things the numbers and pictures cannot settle, or that they flag:

1. **Nobody has listened.** Melodies are rule-generated (stepwise motion, sequenced phrases, cadences on
   chord tones); `describe` output reads plausibly, but whether any of it is a good tune is unknown.
2. **Mix volumes are calculated, not balanced by ear.** Each `SfxInfo.Volume` was set so that the sound's
   A-weighted loudest-frame level lands on a per-category target (shots about -27 dBA, hits and UI ticks
   about -31, pickups -16 to -28, beam loops -23, specials and stingers about -14). Thirteen sounds,
   most of them bass-led, reach the volume cap of 0.84 more than 1 dB short of their target, the furthest being
   `special_singularity` (-20.4 dBA against -14). A-weighting is a crude stand-in for loudness.
3. **Bass-led sounds on small speakers.** `explosion_*`, `enemy_kill_medium/large`, `shot_coconut_mortar`,
   `sec_gravity_orbs`, `special_singularity`, `special_thunder_overload` and `zen_activate` carry 78 to
   85 % of their power below 200 Hz. They have mid-range content as well, but may sound thin on a phone.
4. **Calm music is on the dark side.** `emerald_amazon`, `ocean_of_dreams`, `hangar`, `results` and `menu`
   have only -23.6 to -26.2 dB of their power in the 3.2 to 6.4 kHz octave (the ten brightest tracks: -15.3 to -18.8 dB).
5. **Synthetic envelopes.** The capybara voices, `pickup_magnet`, `pickup_heart`, `sec_companion_drones`
   and `ui_error` are near-constant tones with trapezoid envelopes (crest factor 4 to 9 dB). On the
   spectrogram the voices are clean rising or falling chirps with two overtones: recognisably "squeaks",
   but quite possibly too beep-like.
6. **Brightest sounds:** `shatter` (centroid 2.96 kHz), `pickup_sweet`, `freeze`, `beam_frost_ray_end`.
   Highest share above 8 kHz: `steam_burst` 0.42 %, `beam_frost_ray_loop` 0.27 %. Nothing approaches
   harsh by these measures, but the Frost Ray loop is a continuous broadband hiss and should be listened to.
7. **Zen Mode is very dark** (0.4 to 0.9 % of the power above 2 kHz, against 1.6 to 7.7 % normally).
   That is the intent; whether it reads as "serene" or "muffled" needs ears.
8. **Limiter.** Music peaks reach 0.75 to 0.87 of full scale, so the soft limiter (knee 0.7) is shaping the
   loudest transients. Crest factors of 12 to 15 dB suggest it is not pumping, but that is an inference.

## Spectrograms inspected

All sixteen sheets below were rendered by `render_previews.sh` from the final code and looked at. Top
strip: waveform. Below: spectrogram (linear frequency, dB re full scale).

**`beam_solar_lance.png`** Charge: level and brightness rise together over 0.9 s to full scale. Loop: a steady comb of harmonics with slow beating and a fine sizzle. End: an immediate decay over about 0.3 s. The three join without a visible break in spectrum.

![beam_solar_lance.png](beam_solar_lance.png)

**`beam_loops_1.png`** Solar Lance, Arc Lightning, Mystic Void and Frost Ray loops, each played twice. No vertical line at any wrap point (dotted), so no click. The four are plainly different: harmonic comb, buzz with fast flutter, dark slow swell, bright hiss with three steady tones.

![beam_loops_1.png](beam_loops_1.png)

**`beam_loops_2.png`** Verdant Pulse (6 Hz throb), Phoenix Inferno (roar below 3 kHz), Prism Needle (a clean stack of thin partials), Zen Nova (low, warm, slow beating). Again no line at the wraps.

![beam_loops_2.png](beam_loops_2.png)

**`shots.png`** Five chirps of 70 to 170 ms with fundamentals below 2 kHz, each decaying within tens of milliseconds; Star Seeker has faint, quickly fading partials up to 9 kHz.

![shots.png](shots.png)

**`explosions.png`** Broadband bursts whose top end dies first, leaving a low tail; small, medium and large differ mainly in length (0.4, 0.9, 1.8 s).

![explosions.png](explosions.png)

**`capy_voices.png`** Happy: two rising chirps. Ouch: a quick rise then a fall. Determined: two level notes. Zen: a low hum with harmonics. Cheer: three chirps, the last with vibrato. Flat-topped envelopes (see item 5 above).

![capy_voices.png](capy_voices.png)

**`pickups_progression.png`** `pickup_xp` a 70 ms blip; `pickup_coin` two bell strikes; `pickup_heart` two notes; `level_up` a rising arpeggio into a held chord; `synergy_discovered` two arpeggio runs.

![pickups_progression.png](pickups_progression.png)

**`zen.png`** `zen_activate`: a swell, a noise wash that fades by 0.7 s, then a sustained bowl-like chord. `zen_end`: two struck notes and a decaying wash.

![zen.png](zen.png)

**`zen_ambience_loop.png`** Steady partials below 550 Hz under slowly moving filtered noise; played twice, nothing marks the wrap at 2.0 s.

![zen_ambience_loop.png](zen_ambience_loop.png)

**`stingers.png`** Victory: four rising notes, then a full chord at 1.3 s with an arpeggio above it. Defeat: descending notes into a low held chord. Title: a rising run, a noise swell, then a chord.

![stingers.png](stingers.png)

**`music_orange_island.png`** 32 s at intensity 1: even vertical stripes (percussion on the semiquaver grid), horizontal note lines that change with the chords, and melodic figures that recur (compare 0 to 4 s with 17 to 21 s).

![music_orange_island.png](music_orange_island.png)

**`music_boss_final.png`** Much denser, with more energy above 2 kHz; drum fills show as broadband columns every eight bars (about 11.7 s at 164 BPM).

![music_boss_final.png](music_boss_final.png)

**`music_orange_island_layers.png`** The same 16 s three ways. Intensity 0: pad, bass and melody only, no percussion stripes. Intensity 1: the full arrangement. Zen Mode: the stripes are gone, energy sits below 1.5 kHz, with sparse bell partials above.

![music_orange_island_layers.png](music_orange_island_layers.png)

**`music_crossfade.png`** `Play("boss", 2)` at 6 s: orange_island thins out as boss comes in over two seconds; level stays even and there is no vertical line at the hand-over.

![music_crossfade.png](music_crossfade.png)

**`music_intensity_sweep.png`** Intensity rising from 0 to 1 over 24 s: percussion enters at about 7 s, counter-melody and full drums by about 14 s, and the level grows steadily rather than in steps.

![music_intensity_sweep.png](music_intensity_sweep.png)

**`music_zen_toggle.png`** Zen Mode on at 8 s and off at 16 s: the top end and the percussion fade out within about half a second and return as quickly, without a click line at either edge.

![music_zen_toggle.png](music_zen_toggle.png)

## Measurements

Generated by `czf-audiobake report markdown`.

### Sound effects

Mono, 44.1 kHz. *loudness dBA* is the A-weighted level of the loudest 46 ms frame; *mix dBA* is the same with the suggested `Volume` applied.

| id | bus | seconds | peak | RMS | crest dB | centroid Hz | ≥ 8 kHz % | < 200 Hz % | DC | zero-cross /s | loudness dBA | volume | mix dBA | notes |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|
| `shot_orange_vulcan` | sfx | 0.07 | 0.90 | 0.185 | 13.7 | 768 | 0.00 | 0 | 0.0001 | 1189 | -15.6 | 0.26 | -27.3 |  |
| `shot_bamboo_burst` | sfx | 0.07 | 0.90 | 0.181 | 13.9 | 540 | 0.00 | 0 | 0.0004 | 995 | -20.1 | 0.46 | -26.8 |  |
| `shot_coconut_mortar` | sfx | 0.17 | 0.90 | 0.154 | 15.3 | 210 | 0.00 | 84 | 0.0001 | 294 | -20.6 | 0.48 | -27.0 |  |
| `shot_bubble_blaster` | sfx | 0.09 | 0.90 | 0.225 | 12.0 | 600 | 0.00 | 0 | -0.0005 | 1371 | -13.3 | 0.20 | -27.2 |  |
| `shot_star_seeker` | sfx | 0.11 | 0.90 | 0.210 | 12.6 | 1322 | 0.00 | 0 | 0.0000 | 2582 | -10.0 | 0.14 | -27.1 |  |
| `beam_solar_lance_charge` | sfx | 0.90 | 0.90 | 0.138 | 16.3 | 516 | 0.07 | 47 | 0.0000 | 984 | -14.9 | 0.38 | -23.3 |  |
| `beam_solar_lance_loop` | sfx | 1.50 | 0.90 | 0.318 | 9.0 | 377 | 0.01 | 52 | 0.0000 | 1151 | -12.3 | 0.30 | -22.7 | loop, seam 0.18 |
| `beam_solar_lance_end` | sfx | 0.60 | 0.90 | 0.127 | 17.0 | 345 | 0.04 | 73 | -0.0002 | 1367 | -16.8 | 0.34 | -26.2 |  |
| `beam_arc_lightning_charge` | sfx | 0.70 | 0.90 | 0.155 | 15.3 | 341 | 0.03 | 68 | -0.0000 | 377 | -15.8 | 0.56 | -20.8 |  |
| `beam_arc_lightning_loop` | sfx | 1.50 | 0.90 | 0.245 | 11.3 | 338 | 0.01 | 59 | 0.0000 | 1016 | -16.8 | 0.48 | -23.2 | loop, seam 0.39 |
| `beam_arc_lightning_end` | sfx | 0.45 | 0.90 | 0.130 | 16.8 | 365 | 0.04 | 71 | -0.0004 | 947 | -16.8 | 0.52 | -22.4 |  |
| `beam_mystic_void_charge` | sfx | 1.20 | 0.90 | 0.133 | 16.6 | 218 | 0.00 | 61 | 0.0001 | 545 | -17.9 | 0.52 | -23.6 |  |
| `beam_mystic_void_loop` | sfx | 2.00 | 0.90 | 0.230 | 11.9 | 294 | 0.00 | 48 | -0.0000 | 819 | -15.8 | 0.44 | -22.9 | loop, seam 0.98 |
| `beam_mystic_void_end` | sfx | 0.90 | 0.90 | 0.170 | 14.5 | 218 | 0.00 | 69 | -0.0002 | 756 | -15.7 | 0.48 | -22.1 |  |
| `beam_frost_ray_charge` | sfx | 0.90 | 0.90 | 0.132 | 16.7 | 1327 | 0.12 | 0 | 0.0000 | 3018 | -11.2 | 0.34 | -20.5 |  |
| `beam_frost_ray_loop` | sfx | 1.50 | 0.90 | 0.226 | 12.0 | 1551 | 0.27 | 0 | 0.0000 | 4073 | -12.1 | 0.26 | -23.8 | loop, seam 0.85 |
| `beam_frost_ray_end` | sfx | 0.70 | 0.90 | 0.116 | 17.8 | 2100 | 0.21 | 0 | 0.0000 | 4949 | -10.3 | 0.30 | -20.7 |  |
| `beam_verdant_pulse_charge` | sfx | 1.00 | 0.90 | 0.147 | 15.8 | 349 | 0.01 | 35 | -0.0000 | 728 | -14.3 | 0.44 | -21.4 |  |
| `beam_verdant_pulse_loop` | sfx | 1.50 | 0.90 | 0.241 | 11.4 | 421 | 0.01 | 39 | 0.0000 | 1268 | -14.1 | 0.36 | -23.0 | loop, seam 0.54 |
| `beam_verdant_pulse_end` | sfx | 0.60 | 0.90 | 0.094 | 19.6 | 362 | 0.01 | 37 | -0.0002 | 1270 | -17.1 | 0.40 | -25.0 |  |
| `beam_phoenix_inferno_charge` | sfx | 1.10 | 0.90 | 0.130 | 16.8 | 360 | 0.01 | 58 | -0.0002 | 764 | -14.6 | 0.62 | -18.8 |  |
| `beam_phoenix_inferno_loop` | sfx | 1.50 | 0.90 | 0.220 | 12.2 | 286 | 0.00 | 64 | -0.0000 | 928 | -17.8 | 0.54 | -23.2 | loop, seam 0.90 |
| `beam_phoenix_inferno_end` | sfx | 0.80 | 0.90 | 0.109 | 18.4 | 449 | 0.01 | 50 | -0.0000 | 1152 | -16.0 | 0.58 | -20.8 |  |
| `beam_prism_needle_charge` | sfx | 0.50 | 0.90 | 0.162 | 14.9 | 1150 | 0.03 | 0 | -0.0000 | 1792 | -9.6 | 0.28 | -20.7 |  |
| `beam_prism_needle_loop` | sfx | 1.00 | 0.90 | 0.323 | 8.9 | 949 | 0.00 | 0 | 0.0000 | 2600 | -9.5 | 0.20 | -23.4 | loop, seam 0.98 |
| `beam_prism_needle_end` | sfx | 0.35 | 0.90 | 0.123 | 17.3 | 1119 | 0.04 | 0 | -0.0000 | 2463 | -11.1 | 0.24 | -23.5 |  |
| `beam_zen_nova_charge` | sfx | 2.20 | 0.90 | 0.123 | 17.3 | 252 | 0.01 | 54 | 0.0000 | 762 | -18.9 | 0.85 | -20.4 |  |
| `beam_zen_nova_loop` | sfx | 2.00 | 0.90 | 0.199 | 13.1 | 258 | 0.01 | 60 | -0.0000 | 1129 | -20.3 | 0.78 | -22.5 | loop, seam 0.45 |
| `beam_zen_nova_end` | sfx | 2.00 | 0.90 | 0.103 | 18.8 | 263 | 0.01 | 44 | -0.0001 | 885 | -19.2 | 0.82 | -20.9 |  |
| `sec_homing_missiles` | sfx | 0.36 | 0.90 | 0.215 | 12.4 | 1029 | 0.00 | 9 | -0.0003 | 2647 | -10.3 | 0.30 | -20.8 |  |
| `sec_orbiting_blades` | sfx | 0.28 | 0.90 | 0.112 | 18.1 | 1982 | 0.04 | 0 | 0.0000 | 4116 | -11.3 | 0.32 | -21.2 |  |
| `sec_star_bombs` | sfx | 0.42 | 0.90 | 0.309 | 9.3 | 753 | 0.00 | 15 | -0.0000 | 1233 | -7.8 | 0.22 | -20.9 |  |
| `sec_orange_shield` | sfx | 0.53 | 0.90 | 0.241 | 11.5 | 406 | 0.00 | 0 | -0.0000 | 865 | -12.5 | 0.38 | -20.9 |  |
| `sec_thunder_satellites` | sfx | 0.27 | 0.90 | 0.176 | 14.2 | 870 | 0.00 | 15 | -0.0004 | 1379 | -12.6 | 0.38 | -21.0 |  |
| `sec_companion_drones` | sfx | 0.20 | 0.90 | 0.442 | 6.2 | 1062 | 0.00 | 0 | -0.0000 | 1756 | -5.0 | 0.16 | -20.9 |  |
| `sec_frost_mines` | sfx | 0.36 | 0.90 | 0.104 | 18.7 | 1684 | 0.01 | 4 | -0.0001 | 3190 | -11.7 | 0.34 | -21.1 |  |
| `sec_gravity_orbs` | sfx | 0.61 | 0.90 | 0.374 | 7.6 | 181 | 0.00 | 85 | -0.0000 | 251 | -14.6 | 0.48 | -20.9 |  |
| `enemy_hit` | sfx | 0.04 | 0.90 | 0.250 | 11.1 | 536 | 0.00 | 0 | 0.0002 | 909 | -20.0 | 0.28 | -31.1 |  |
| `enemy_hit_armoured` | sfx | 0.09 | 0.90 | 0.110 | 18.3 | 1414 | 0.00 | 0 | -0.0001 | 2490 | -19.4 | 0.26 | -31.1 |  |
| `enemy_kill_small` | sfx | 0.17 | 0.90 | 0.135 | 16.5 | 426 | 0.00 | 24 | -0.0006 | 831 | -17.1 | 0.36 | -26.0 |  |
| `enemy_kill_medium` | sfx | 0.40 | 0.90 | 0.133 | 16.6 | 290 | 0.00 | 80 | -0.0003 | 455 | -17.3 | 0.52 | -23.0 |  |
| `enemy_kill_large` | sfx | 0.80 | 0.90 | 0.147 | 15.7 | 263 | 0.00 | 80 | -0.0001 | 420 | -15.5 | 0.66 | -19.1 |  |
| `explosion_small` | sfx | 0.40 | 0.90 | 0.134 | 16.6 | 270 | 0.00 | 81 | -0.0001 | 430 | -17.9 | 0.44 | -25.1 |  |
| `explosion_medium` | sfx | 0.90 | 0.90 | 0.156 | 15.2 | 243 | 0.00 | 82 | -0.0002 | 384 | -14.8 | 0.54 | -20.1 |  |
| `explosion_large` | sfx | 1.80 | 0.90 | 0.187 | 13.6 | 171 | 0.00 | 83 | -0.0001 | 290 | -15.6 | 0.84 | -17.1 |  |
| `chain_lightning` | sfx | 0.38 | 0.90 | 0.138 | 16.3 | 1520 | 0.03 | 0 | 0.0000 | 1919 | -12.7 | 0.38 | -21.1 |  |
| `freeze` | sfx | 0.54 | 0.90 | 0.154 | 15.3 | 2116 | 0.20 | 0 | 0.0000 | 3995 | -9.4 | 0.26 | -21.1 |  |
| `shatter` | sfx | 0.30 | 0.90 | 0.165 | 14.7 | 2956 | 0.08 | 0 | -0.0002 | 7366 | -10.9 | 0.32 | -20.8 |  |
| `steam_burst` | sfx | 0.55 | 0.90 | 0.114 | 17.9 | 1309 | 0.42 | 49 | -0.0000 | 4754 | -13.9 | 0.44 | -21.0 |  |
| `bullet_purify` | sfx | 0.45 | 0.90 | 0.176 | 14.2 | 1378 | 0.05 | 0 | -0.0000 | 3204 | -9.4 | 0.26 | -21.1 |  |
| `bullet_reverse` | sfx | 0.38 | 0.90 | 0.105 | 18.7 | 1757 | 0.07 | 0 | 0.0000 | 2516 | -12.2 | 0.36 | -21.0 |  |
| `graze` | sfx | 0.05 | 0.90 | 0.204 | 12.9 | 1775 | 0.00 | 0 | 0.0000 | 3273 | -16.9 | 0.20 | -30.9 |  |
| `combo_milestone` | sfx | 0.55 | 0.90 | 0.158 | 15.1 | 1050 | 0.01 | 0 | 0.0000 | 1989 | -10.3 | 0.46 | -17.0 |  |
| `player_hit` | sfx | 0.29 | 0.90 | 0.132 | 16.7 | 300 | 0.00 | 13 | 0.0002 | 394 | -16.7 | 0.84 | -18.2 |  |
| `player_down` | sfx | 1.30 | 0.90 | 0.147 | 15.7 | 272 | 0.00 | 54 | -0.0000 | 538 | -15.8 | 0.84 | -17.3 |  |
| `player_revived` | sfx | 1.10 | 0.90 | 0.217 | 12.4 | 451 | 0.00 | 0 | -0.0001 | 898 | -11.0 | 0.64 | -14.9 |  |
| `shield_break` | sfx | 0.40 | 0.90 | 0.128 | 17.0 | 1418 | 0.01 | 0 | 0.0000 | 3238 | -10.6 | 0.54 | -15.9 |  |
| `shield_regen` | sfx | 0.65 | 0.90 | 0.206 | 12.8 | 731 | 0.00 | 0 | -0.0000 | 1326 | -7.7 | 0.30 | -18.2 |  |
| `heal` | sfx | 0.65 | 0.90 | 0.181 | 13.9 | 629 | 0.00 | 0 | 0.0000 | 1178 | -10.6 | 0.42 | -18.2 |  |
| `chilled` | sfx | 0.50 | 0.90 | 0.213 | 12.5 | 1016 | 0.01 | 0 | 0.0000 | 1611 | -10.7 | 0.38 | -19.1 |  |
| `special_ready` | sfx | 0.55 | 0.90 | 0.152 | 15.5 | 1335 | 0.03 | 0 | -0.0000 | 2269 | -7.8 | 0.38 | -16.2 |  |
| `special_orange_burst` | sfx | 1.20 | 0.90 | 0.082 | 20.8 | 602 | 0.04 | 21 | -0.0000 | 1725 | -16.2 | 0.84 | -17.8 |  |
| `special_bamboo_storm` | sfx | 1.40 | 0.90 | 0.156 | 15.2 | 678 | 0.01 | 1 | -0.0000 | 1556 | -12.5 | 0.84 | -14.0 |  |
| `special_carpet_bomb` | sfx | 1.90 | 0.90 | 0.230 | 11.9 | 402 | 0.00 | 61 | 0.0001 | 1037 | -10.8 | 0.70 | -13.9 |  |
| `special_bubble_dome` | sfx | 1.50 | 0.90 | 0.215 | 12.4 | 533 | 0.00 | 0 | 0.0000 | 1299 | -12.5 | 0.84 | -14.1 |  |
| `special_thunder_overload` | sfx | 1.70 | 0.90 | 0.120 | 17.5 | 249 | 0.06 | 79 | -0.0000 | 627 | -16.7 | 0.84 | -18.2 |  |
| `special_rainbow_dash` | sfx | 1.10 | 0.90 | 0.191 | 13.5 | 1568 | 0.14 | 0 | -0.0000 | 4089 | -10.8 | 0.70 | -13.9 |  |
| `special_absolute_zero` | sfx | 1.80 | 0.90 | 0.224 | 12.1 | 520 | 0.04 | 60 | -0.0000 | 2597 | -10.0 | 0.64 | -13.8 |  |
| `special_phoenix_ascension` | sfx | 1.90 | 0.90 | 0.131 | 16.7 | 577 | 0.02 | 39 | 0.0000 | 1367 | -14.1 | 0.84 | -15.7 |  |
| `special_singularity` | sfx | 2.00 | 0.90 | 0.117 | 17.7 | 161 | 0.00 | 79 | 0.0000 | 566 | -18.9 | 0.84 | -20.4 |  |
| `special_emerald_sanctuary` | sfx | 2.00 | 0.90 | 0.193 | 13.4 | 294 | 0.00 | 43 | -0.0000 | 694 | -16.5 | 0.84 | -18.0 |  |
| `special_dreamscape` | sfx | 2.20 | 0.90 | 0.180 | 14.0 | 876 | 0.04 | 2 | 0.0000 | 2178 | -12.1 | 0.80 | -14.1 |  |
| `special_solar_dominion` | sfx | 2.00 | 0.90 | 0.185 | 13.8 | 352 | 0.00 | 41 | -0.0000 | 1029 | -16.5 | 0.84 | -18.0 |  |
| `zen_ready` | sfx | 2.12 | 0.90 | 0.119 | 17.6 | 453 | 0.00 | 0 | -0.0000 | 838 | -11.8 | 0.62 | -15.9 |  |
| `zen_activate` | sfx | 2.50 | 0.90 | 0.200 | 13.0 | 145 | 0.00 | 78 | -0.0000 | 367 | -15.9 | 0.84 | -17.4 |  |
| `zen_end` | sfx | 1.40 | 0.90 | 0.160 | 15.0 | 462 | 0.00 | 0 | -0.0000 | 863 | -11.6 | 0.54 | -17.0 |  |
| `zen_ambience_loop` | ambience | 2.00 | 0.90 | 0.271 | 10.4 | 237 | 0.00 | 66 | -0.0000 | 717 | -18.0 | 0.36 | -26.9 | loop, seam 0.24 |
| `pickup_xp` | sfx | 0.07 | 0.90 | 0.228 | 11.9 | 995 | 0.00 | 0 | 0.0000 | 2059 | -13.1 | 0.18 | -28.0 |  |
| `pickup_xp_big` | sfx | 0.18 | 0.90 | 0.237 | 11.6 | 1286 | 0.00 | 0 | 0.0000 | 2611 | -6.0 | 0.16 | -22.0 |  |
| `pickup_coin` | sfx | 0.26 | 0.90 | 0.181 | 13.9 | 1801 | 0.04 | 0 | 0.0000 | 3200 | -8.6 | 0.22 | -21.7 |  |
| `pickup_heart` | sfx | 0.38 | 0.90 | 0.333 | 8.6 | 490 | 0.00 | 0 | -0.0001 | 959 | -10.0 | 0.36 | -18.8 |  |
| `pickup_shield` | sfx | 0.38 | 0.90 | 0.135 | 16.5 | 1132 | 0.07 | 0 | -0.0000 | 1879 | -9.9 | 0.36 | -18.8 |  |
| `pickup_zen_orange` | sfx | 1.00 | 0.90 | 0.160 | 15.0 | 779 | 0.00 | 0 | -0.0000 | 1520 | -11.2 | 0.58 | -15.9 |  |
| `pickup_magnet` | sfx | 0.30 | 0.90 | 0.550 | 4.3 | 470 | 0.00 | 0 | -0.0002 | 1034 | -6.1 | 0.22 | -19.3 |  |
| `pickup_animal` | sfx | 0.31 | 0.90 | 0.358 | 8.0 | 1851 | 0.00 | 0 | 0.0000 | 2959 | -3.7 | 0.24 | -16.1 |  |
| `pickup_energy` | sfx | 0.28 | 0.90 | 0.331 | 8.7 | 914 | 0.00 | 0 | -0.0001 | 1843 | -8.0 | 0.28 | -19.0 |  |
| `pickup_bomb` | sfx | 0.31 | 0.90 | 0.139 | 16.2 | 394 | 0.00 | 21 | -0.0010 | 1141 | -17.3 | 0.82 | -19.0 |  |
| `pickup_sweet` | sfx | 0.26 | 0.90 | 0.201 | 13.0 | 2134 | 0.12 | 0 | 0.0000 | 3654 | -8.1 | 0.28 | -19.1 |  |
| `pickup_fragment` | sfx | 1.40 | 0.90 | 0.174 | 14.3 | 548 | 0.00 | 26 | -0.0001 | 1241 | -11.7 | 0.60 | -16.1 |  |
| `level_up` | sfx | 0.95 | 0.90 | 0.234 | 11.7 | 684 | 0.00 | 0 | -0.0000 | 1312 | -9.5 | 0.54 | -14.8 |  |
| `upgrade_chosen` | ui | 0.50 | 0.90 | 0.149 | 15.6 | 849 | 0.01 | 0 | 0.0000 | 1564 | -9.9 | 0.44 | -17.1 |  |
| `upgrade_reroll` | ui | 0.42 | 0.90 | 0.173 | 14.3 | 706 | 0.01 | 0 | -0.0002 | 1771 | -15.2 | 0.52 | -20.9 |  |
| `synergy_discovered` | sfx | 1.30 | 0.90 | 0.192 | 13.4 | 748 | 0.02 | 0 | -0.0001 | 1728 | -10.0 | 0.56 | -15.0 |  |
| `weapon_evolved` | sfx | 1.60 | 0.90 | 0.100 | 19.1 | 636 | 0.01 | 33 | 0.0000 | 1860 | -13.2 | 0.84 | -14.7 |  |
| `objective_complete` | sfx | 1.00 | 0.90 | 0.174 | 14.3 | 1047 | 0.00 | 0 | 0.0000 | 1904 | -8.9 | 0.50 | -15.0 |  |
| `checkpoint` | sfx | 0.70 | 0.90 | 0.157 | 15.2 | 810 | 0.00 | 0 | 0.0000 | 1626 | -10.0 | 0.44 | -17.1 |  |
| `boss_warning` | sfx | 1.90 | 0.90 | 0.260 | 10.8 | 631 | 0.00 | 6 | -0.0000 | 1272 | -11.2 | 0.72 | -14.0 |  |
| `boss_intro` | sfx | 2.30 | 0.90 | 0.120 | 17.5 | 342 | 0.00 | 55 | 0.0000 | 753 | -14.5 | 0.84 | -16.1 |  |
| `boss_phase` | sfx | 1.30 | 0.90 | 0.115 | 17.8 | 354 | 0.00 | 62 | -0.0001 | 754 | -15.9 | 0.84 | -17.4 |  |
| `boss_telegraph` | sfx | 0.44 | 0.90 | 0.298 | 9.6 | 753 | 0.00 | 0 | -0.0000 | 1100 | -8.1 | 0.32 | -18.0 |  |
| `boss_defeated` | sfx | 2.50 | 0.90 | 0.150 | 15.6 | 393 | 0.00 | 51 | -0.0000 | 1165 | -14.7 | 0.84 | -16.2 |  |
| `module_destroyed` | sfx | 0.85 | 0.90 | 0.130 | 16.8 | 311 | 0.00 | 71 | -0.0000 | 440 | -14.6 | 0.76 | -17.0 |  |
| `hazard_warning` | sfx | 0.51 | 0.90 | 0.311 | 9.2 | 283 | 0.00 | 39 | -0.0001 | 530 | -15.3 | 0.74 | -17.9 |  |
| `hazard_active` | sfx | 0.80 | 0.90 | 0.172 | 14.4 | 392 | 0.00 | 47 | -0.0000 | 1432 | -16.0 | 0.64 | -19.9 |  |
| `laser_charge` | sfx | 0.92 | 0.90 | 0.207 | 12.8 | 1412 | 0.05 | 0 | -0.0000 | 1243 | -7.0 | 0.28 | -18.1 |  |
| `laser_fire` | sfx | 0.50 | 0.90 | 0.128 | 16.9 | 643 | 0.03 | 62 | -0.0001 | 830 | -13.0 | 0.80 | -14.9 |  |
| `capy_happy` | voice | 0.35 | 0.90 | 0.368 | 7.8 | 1545 | 0.00 | 0 | 0.0000 | 2534 | -3.8 | 0.24 | -16.2 |  |
| `capy_ouch` | voice | 0.23 | 0.90 | 0.404 | 6.9 | 1397 | 0.00 | 0 | 0.0000 | 2441 | -4.0 | 0.26 | -15.7 |  |
| `capy_determined` | voice | 0.40 | 0.90 | 0.373 | 7.6 | 788 | 0.00 | 0 | 0.0000 | 1229 | -5.4 | 0.30 | -15.8 |  |
| `capy_zen` | voice | 0.95 | 0.90 | 0.389 | 7.3 | 235 | 0.00 | 8 | -0.0000 | 445 | -14.7 | 0.60 | -19.2 |  |
| `capy_cheer` | voice | 0.60 | 0.90 | 0.358 | 8.0 | 1801 | 0.00 | 0 | 0.0000 | 2810 | -3.7 | 0.24 | -16.1 |  |
| `ui_move` | ui | 0.04 | 0.90 | 0.243 | 11.4 | 662 | 0.00 | 0 | 0.0001 | 1227 | -18.5 | 0.26 | -30.2 |  |
| `ui_select` | ui | 0.14 | 0.90 | 0.204 | 12.9 | 964 | 0.00 | 0 | 0.0000 | 1757 | -10.7 | 0.30 | -21.2 |  |
| `ui_back` | ui | 0.14 | 0.90 | 0.214 | 12.5 | 515 | 0.00 | 0 | 0.0000 | 1029 | -14.9 | 0.40 | -22.8 |  |
| `ui_error` | ui | 0.24 | 0.90 | 0.410 | 6.8 | 239 | 0.00 | 66 | -0.0003 | 625 | -13.8 | 0.38 | -22.2 |  |
| `ui_purchase` | ui | 0.55 | 0.90 | 0.141 | 16.1 | 1355 | 0.06 | 0 | 0.0000 | 2967 | -9.1 | 0.36 | -18.0 |  |
| `ui_unlock` | ui | 0.75 | 0.90 | 0.208 | 12.7 | 694 | 0.00 | 0 | 0.0000 | 1275 | -9.9 | 0.44 | -17.0 |  |
| `ui_toggle` | ui | 0.06 | 0.90 | 0.236 | 11.6 | 470 | 0.00 | 0 | -0.0002 | 916 | -18.0 | 0.36 | -26.9 |  |
| `ui_slider` | ui | 0.04 | 0.90 | 0.243 | 11.4 | 880 | 0.00 | 0 | 0.0000 | 1657 | -20.9 | 0.28 | -31.9 |  |
| `ui_page` | ui | 0.19 | 0.90 | 0.159 | 15.0 | 1704 | 0.03 | 1 | -0.0000 | 3642 | -10.5 | 0.24 | -22.9 |  |
| `ui_start_mission` | ui | 1.00 | 0.90 | 0.119 | 17.6 | 769 | 0.01 | 21 | 0.0000 | 1756 | -11.8 | 0.62 | -16.0 |  |
| `stinger_victory` | ui | 3.10 | 0.90 | 0.133 | 16.6 | 653 | 0.01 | 11 | 0.0000 | 1488 | -12.8 | 0.84 | -14.3 |  |
| `stinger_defeat` | ui | 2.60 | 0.90 | 0.194 | 13.3 | 302 | 0.00 | 38 | 0.0000 | 526 | -12.9 | 0.84 | -14.4 |  |
| `stinger_title` | ui | 3.40 | 0.90 | 0.117 | 17.8 | 514 | 0.00 | 33 | -0.0000 | 1221 | -14.0 | 0.84 | -15.5 |  |

### Music

First 20 s of each track from a fresh engine, stereo folded to mono for the spectrum; intensity 1 and no Zen unless a column says otherwise. *peak* is the stereo sample peak.

| track | BPM | loop s | peak | RMS | crest dB | centroid Hz | ≥ 8 kHz % | < 200 Hz % | DC | zero-cross /s | RMS at intensity 0 | RMS in Zen | ≥ 2 kHz % | ≥ 2 kHz % in Zen | Zen change above 2 kHz, dB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `menu` | 96 | 80.0 | 0.75 | 0.161 | 13.1 | 537 | 0.09 | 18 | -0.0000 | 1387 | 0.090 | 0.117 | 1.6 | 0.5 | -8.2 |
| `hangar` | 88 | 87.3 | 0.76 | 0.157 | 13.3 | 601 | 0.03 | 30 | 0.0000 | 1516 | 0.098 | 0.131 | 3.5 | 0.4 | -11.2 |
| `orange_island` | 112 | 85.7 | 0.86 | 0.191 | 12.9 | 519 | 0.04 | 31 | -0.0000 | 1217 | 0.095 | 0.119 | 3.0 | 0.5 | -11.7 |
| `emerald_amazon` | 104 | 73.8 | 0.84 | 0.179 | 12.7 | 517 | 0.03 | 23 | 0.0000 | 1347 | 0.103 | 0.126 | 2.1 | 0.5 | -9.8 |
| `candy_cosmos` | 132 | 72.7 | 0.84 | 0.183 | 13.1 | 561 | 0.09 | 36 | -0.0000 | 1641 | 0.105 | 0.127 | 4.4 | 0.6 | -12.0 |
| `ocean_of_dreams` | 100 | 57.6 | 0.87 | 0.204 | 12.3 | 524 | 0.04 | 19 | -0.0000 | 1370 | 0.127 | 0.154 | 2.1 | 0.5 | -8.8 |
| `frost_kingdom` | 100 | 76.8 | 0.83 | 0.174 | 13.2 | 606 | 0.14 | 27 | -0.0000 | 1673 | 0.107 | 0.146 | 4.2 | 0.4 | -11.4 |
| `volcano_realm` | 140 | 68.6 | 0.82 | 0.150 | 14.2 | 450 | 0.19 | 58 | -0.0000 | 1719 | 0.070 | 0.110 | 3.9 | 0.9 | -9.1 |
| `sky_temple` | 92 | 83.5 | 0.78 | 0.174 | 12.3 | 570 | 0.04 | 22 | 0.0000 | 1452 | 0.089 | 0.127 | 2.1 | 0.5 | -8.8 |
| `cyber_city` | 128 | 60.0 | 0.77 | 0.134 | 15.2 | 701 | 0.32 | 37 | -0.0000 | 2412 | 0.068 | 0.117 | 7.7 | 0.6 | -12.6 |
| `asteroid_frontier` | 124 | 61.9 | 0.75 | 0.129 | 15.0 | 631 | 0.31 | 47 | -0.0000 | 2164 | 0.070 | 0.109 | 6.8 | 0.8 | -11.0 |
| `gravity_galaxy` | 108 | 71.1 | 0.81 | 0.183 | 12.6 | 535 | 0.02 | 24 | -0.0000 | 1408 | 0.099 | 0.135 | 3.0 | 0.5 | -10.6 |
| `dream_wonderland` | 120 | 60.0 | 0.80 | 0.169 | 13.3 | 670 | 0.10 | 21 | 0.0000 | 1744 | 0.094 | 0.122 | 4.6 | 0.6 | -12.0 |
| `nightmare_citadel` | 138 | 69.6 | 0.85 | 0.197 | 12.5 | 442 | 0.08 | 32 | 0.0000 | 1254 | 0.101 | 0.132 | 2.1 | 0.6 | -9.0 |
| `boss` | 150 | 64.0 | 0.81 | 0.154 | 14.1 | 476 | 0.20 | 57 | 0.0000 | 1818 | 0.072 | 0.113 | 4.6 | 0.7 | -10.6 |
| `boss_final` | 164 | 58.5 | 0.81 | 0.161 | 13.9 | 519 | 0.28 | 56 | -0.0000 | 2032 | 0.070 | 0.111 | 5.3 | 0.8 | -11.4 |
| `survival` | 136 | 56.5 | 0.79 | 0.148 | 14.5 | 595 | 0.18 | 34 | 0.0000 | 1837 | 0.083 | 0.113 | 4.9 | 0.7 | -10.8 |
| `boss_rush` | 172 | 55.8 | 0.79 | 0.136 | 15.1 | 571 | 0.34 | 42 | -0.0000 | 2019 | 0.070 | 0.118 | 5.6 | 0.8 | -9.6 |
| `results` | 92 | 62.6 | 0.79 | 0.164 | 12.8 | 543 | 0.04 | 21 | -0.0000 | 1420 | 0.087 | 0.127 | 1.7 | 0.5 | -7.8 |

### Music: octave-band balance

Power in each band relative to the whole signal, in dB (first 20 s, intensity 1, no Zen).

| track | < 100 Hz | 100–200 | 200–400 | 400–800 | 800–1.6 k | 1.6–3.2 k | 3.2–6.4 k | 6.4–12.8 k | > 12.8 k |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `menu` | -8.9 | -12.9 | -6.5 | -3.1 | -10.5 | -17.9 | -23.6 | -27.8 | -40.8 |
| `hangar` | -7.1 | -9.3 | -7.2 | -6.0 | -7.2 | -13.1 | -24.0 | -33.1 | -44.3 |
| `orange_island` | -7.1 | -9.3 | -5.9 | -5.2 | -10.7 | -14.5 | -20.7 | -29.6 | -46.0 |
| `emerald_amazon` | -8.0 | -11.1 | -7.2 | -3.8 | -9.0 | -15.2 | -26.2 | -33.2 | -45.6 |
| `candy_cosmos` | -7.4 | -7.3 | -6.7 | -6.2 | -9.3 | -13.3 | -18.0 | -27.2 | -40.9 |
| `ocean_of_dreams` | -9.3 | -10.9 | -5.8 | -4.0 | -9.6 | -15.4 | -26.1 | -31.5 | -43.0 |
| `frost_kingdom` | -7.6 | -10.3 | -5.6 | -5.4 | -9.7 | -14.2 | -17.0 | -24.9 | -39.9 |
| `volcano_realm` | -5.6 | -5.1 | -8.2 | -8.7 | -11.2 | -14.2 | -18.8 | -24.5 | -37.2 |
| `sky_temple` | -7.6 | -13.0 | -8.7 | -3.1 | -9.1 | -16.5 | -21.6 | -31.0 | -44.3 |
| `cyber_city` | -6.4 | -8.8 | -8.1 | -5.8 | -9.4 | -11.8 | -15.3 | -21.3 | -35.9 |
| `asteroid_frontier` | -5.8 | -6.7 | -8.6 | -7.3 | -9.6 | -12.4 | -15.6 | -21.7 | -35.6 |
| `gravity_galaxy` | -7.6 | -11.6 | -7.2 | -4.1 | -8.4 | -15.4 | -20.6 | -31.9 | -46.4 |
| `dream_wonderland` | -8.6 | -10.9 | -7.0 | -4.3 | -8.1 | -15.3 | -16.8 | -26.5 | -40.9 |
| `nightmare_citadel` | -6.9 | -9.1 | -5.2 | -5.5 | -12.4 | -16.3 | -22.3 | -28.1 | -39.8 |
| `boss` | -5.5 | -5.4 | -8.6 | -8.1 | -11.1 | -14.0 | -18.1 | -24.0 | -36.4 |
| `boss_final` | -5.6 | -5.4 | -8.7 | -8.0 | -11.3 | -13.9 | -16.8 | -22.4 | -36.2 |
| `survival` | -6.8 | -8.9 | -6.3 | -6.1 | -9.6 | -12.8 | -17.5 | -24.4 | -37.4 |
| `boss_rush` | -6.8 | -6.8 | -6.4 | -6.7 | -11.4 | -13.8 | -16.6 | -21.7 | -34.0 |
| `results` | -8.8 | -10.8 | -6.0 | -4.2 | -8.9 | -16.6 | -23.9 | -31.2 | -41.7 |
