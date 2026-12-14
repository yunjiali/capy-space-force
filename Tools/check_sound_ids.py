#!/usr/bin/env python3
"""Checks, without Unity, that every sound the game layer asks for really exists in the synthesiser.

The Unity Edit Mode test UnityLayerTests.EverySoundTheGameAsksFor_Exists does the same job inside the Editor; this
script covers the part that can be decided from source text, so that a mistyped identifier is caught by `dotnet`-only
environments too.

  1. `czf-balance sounds` prints the identifiers the synthesiser can render (SfxLibrary.Ids, MusicEngine.TrackIds)
     and, for every world, the music track its content asks for and the track that request resolves to.
  2. Every string literal passed to Play / PlayUi / SetLoop / PlayMusic under Scripts/Game, and every sound-shaped
     literal inside AudioManager's lookup helpers, must be one of those identifiers.
  3. Every world's music must resolve to a track of its own rather than silently falling back to the menu theme.

Identifiers assembled at run time ("beam_" + type + "_" + part) are checked by expanding the beam families; the
lookup tables in AudioManager (pickups, shots, specials, secondaries) are checked literal by literal.
"""
import json, os, re, subprocess, sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
GAME = os.path.join(ROOT, 'Assets', '_CapybaraZenForce', 'Scripts', 'Game')

def main():
    out = subprocess.run(['dotnet', 'run', '--project', os.path.join(ROOT, 'Tools', 'SimTests', 'Balance'), '-c', 'Release', '--', 'sounds'],
                         check=True, capture_output=True, text=True).stdout
    data = json.loads(out[out.index('{'):])
    sfx, music = set(data['sfx']), set(data['music'])
    problems = []

    call = re.compile(r'\b(PlayUi|PlayMusic|SetLoop|Play)\(\s*"([a-z0-9_]+)"(?:\s*,\s*"([a-z0-9_]+)")?')
    used = 0
    for folder, _, files in os.walk(GAME):
        for name in files:
            if not name.endswith('.cs'): continue
            path = os.path.join(folder, name)
            text = open(path, encoding='utf-8').read()
            for n, line in enumerate(text.split('\n'), 1):
                for m in call.finditer(line):
                    kind = m.group(1)
                    ident = m.group(3) if kind == 'SetLoop' and m.group(3) else m.group(2)
                    if kind == 'SetLoop' and not m.group(3): continue      # the sound is not a literal on this call
                    pool = music if kind == 'PlayMusic' else sfx
                    used += 1
                    if ident not in pool:
                        problems.append('%s:%d  %s("%s") is not a known %s' % (os.path.relpath(path, ROOT), n, kind, ident, 'music track' if pool is music else 'sound'))
            if name == 'AudioManager.cs':
                for m in re.finditer(r'"((?:pickup|shot|special|sec)_[a-z0-9_]+)"', text):
                    ident = m.group(1)
                    used += 1
                    if ident not in sfx: problems.append('AudioManager.cs  "%s" is not a known sound' % ident)

    for beam in data.get('beams', []):
        for part in data.get('beamParts', []):
            used += 1
            if 'beam_%s_%s' % (beam, part) not in sfx: problems.append('beam sound "beam_%s_%s" is missing' % (beam, part))

    seen = {}
    for w in data['worlds']:
        if w['resolved'] != w['music'] and w['resolved'] == 'menu':
            problems.append('world %s asks for music "%s", which falls back to the menu theme' % (w['id'], w['music']))
        seen.setdefault(w['resolved'], []).append(w['id'])
    for track, worlds in seen.items():
        if len(worlds) > 1: problems.append('worlds %s share the music track "%s"' % (', '.join(worlds), track))

    for p in problems: print('PROBLEM  ' + p)
    print('%d sound reference(s) checked against %d sounds and %d music tracks; %d problem(s)' % (used, len(sfx), len(music), len(problems)))
    sys.exit(1 if problems else 0)

if __name__ == '__main__':
    main()
