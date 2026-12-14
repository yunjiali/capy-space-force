#!/usr/bin/env bash
# Bakes the audio to WAV (git-ignored) and renders the spectrogram sheets and the measurement
# tables kept in docs/preview/audio. Run from the repository root:
#
#     Tools/Bake/AudioBake/render_previews.sh
#
# Needs the .NET 8 SDK and python3 with numpy and matplotlib. Rendering is deterministic, so
# re-running this without changing the synthesis code reproduces the same pictures.
set -euo pipefail

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$here/../../.." && pwd)"
out="$here/out"
docs="$root/docs/preview/audio"
spec="python3 $here/spectrogram.py"

dotnet build "$here/AudioBake.csproj" -c Release --nologo -v quiet
bake="dotnet $here/bin/Release/net8.0/czf-audiobake.dll"

rm -rf "$out"
mkdir -p "$docs"
$bake sfx "$out/sfx"
$bake music "$out/music" 32 1 0
$bake music "$out/music_calm" 16 0 0
$bake music "$out/music_full" 16 1 0
$bake music "$out/music_zen" 16 1 1
$bake demo "$out/demo"

sfx="$out/sfx"
$spec "$docs/beam_solar_lance.png" "Solar Lance beam: charge, loop, end" \
    "$sfx/beam_solar_lance_charge.wav" "$sfx/beam_solar_lance_loop.wav" "$sfx/beam_solar_lance_end.wav" --max-hz 10000
$spec "$docs/beam_loops_1.png" "Beam loops, each played twice (dotted line = wrap point)" \
    "$sfx/beam_solar_lance_loop.wav" "$sfx/beam_arc_lightning_loop.wav" "$sfx/beam_mystic_void_loop.wav" "$sfx/beam_frost_ray_loop.wav" --max-hz 10000 --tile 2
$spec "$docs/beam_loops_2.png" "Beam loops, each played twice (dotted line = wrap point)" \
    "$sfx/beam_verdant_pulse_loop.wav" "$sfx/beam_phoenix_inferno_loop.wav" "$sfx/beam_prism_needle_loop.wav" "$sfx/beam_zen_nova_loop.wav" --max-hz 10000 --tile 2
$spec "$docs/shots.png" "Primary shots" \
    "$sfx/shot_orange_vulcan.wav" "$sfx/shot_bamboo_burst.wav" "$sfx/shot_coconut_mortar.wav" "$sfx/shot_bubble_blaster.wav" "$sfx/shot_star_seeker.wav" --max-hz 10000
$spec "$docs/explosions.png" "Explosions: small, medium, large" \
    "$sfx/explosion_small.wav" "$sfx/explosion_medium.wav" "$sfx/explosion_large.wav" --max-hz 10000
$spec "$docs/capy_voices.png" "Capybara voices" \
    "$sfx/capy_happy.wav" "$sfx/capy_ouch.wav" "$sfx/capy_determined.wav" "$sfx/capy_zen.wav" "$sfx/capy_cheer.wav" --max-hz 8000
$spec "$docs/pickups_progression.png" "Pickups and progression" \
    "$sfx/pickup_xp.wav" "$sfx/pickup_coin.wav" "$sfx/pickup_heart.wav" "$sfx/level_up.wav" "$sfx/synergy_discovered.wav" --max-hz 10000
$spec "$docs/zen.png" "Zen Mode: activate and end" "$sfx/zen_activate.wav" "$sfx/zen_end.wav" --max-hz 6000
$spec "$docs/zen_ambience_loop.png" "Zen ambience loop played twice (dotted line = wrap point)" "$sfx/zen_ambience_loop.wav" --max-hz 4000 --tile 2
$spec "$docs/stingers.png" "Stingers: victory, defeat, title" \
    "$sfx/stinger_victory.wav" "$sfx/stinger_defeat.wav" "$sfx/stinger_title.wav" --max-hz 8000
$spec "$docs/music_orange_island.png" "Music: orange_island, first 32 s, intensity 1" "$out/music/orange_island.wav" --max-hz 8000
$spec "$docs/music_boss_final.png" "Music: boss_final, first 32 s, intensity 1" "$out/music/boss_final.wav" --max-hz 8000
$spec "$docs/music_orange_island_layers.png" "orange_island: intensity 0, intensity 1, Zen Mode (16 s each)" \
    "$out/music_calm/orange_island.wav" "$out/music_full/orange_island.wav" "$out/music_zen/orange_island.wav" --max-hz 8000
$spec "$docs/music_crossfade.png" "Cross-fade: orange_island to boss (Play at 6 s, 2 s fade)" "$out/demo/crossfade_orange_island_to_boss.wav" --max-hz 8000
$spec "$docs/music_intensity_sweep.png" "candy_cosmos: Intensity rising from 0 to 1 over 24 s" "$out/demo/intensity_sweep_candy_cosmos.wav" --max-hz 8000
$spec "$docs/music_zen_toggle.png" "orange_island: Zen Mode on from 8 s to 16 s" "$out/demo/zen_toggle_orange_island.wav" --max-hz 8000

# The measurement tables pasted into docs/preview/audio/REPORT.md.
$bake report markdown > "$out/report.md"
$bake speed > "$out/speed.txt"
echo "Tables for REPORT.md: $out/report.md and $out/speed.txt"
