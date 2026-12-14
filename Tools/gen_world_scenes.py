#!/usr/bin/env python3
"""Writes one thin scene per campaign world under Assets/_CapybaraZenForce/Scenes/Worlds.

Each world scene is the Gameplay scene with its SceneEntry preset to that world, so a designer can open
"World_06_VolcanoRealm" in the Editor and press Play. The worlds themselves are data (Scripts/Sim/Content);
the scene only says which one to start. The list of worlds is read from the game's own content database
(via the balance tool), never typed here. The Editor does the same job in
ProjectBuilder.EnsureWorldScenes; this script exists so the scenes can be produced without an Editor.

Usage: python3 Tools/gen_world_scenes.py [--check]
"""
import json, os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEMPLATE = os.path.join(ROOT, 'Assets/_CapybaraZenForce/Scenes/Gameplay/Gameplay.unity')
OUT = os.path.join(ROOT, 'Assets/_CapybaraZenForce/Scenes/Worlds')


def scene_name(index, name):
    return 'World_%02d_%s' % (index + 1, re.sub(r'[^A-Za-z0-9]', '', name.title()))


def main():
    check = '--check' in sys.argv
    out = subprocess.run(['dotnet', 'run', '--project', os.path.join(ROOT, 'Tools/SimTests/Balance'), '-c', 'Release', '--', 'catalogue'],
                         check=True, capture_output=True, text=True).stdout
    worlds = json.loads(out[out.index('{'):])['worlds']
    template = open(TEMPLATE, encoding='utf-8').read()
    marker = '  mode: 3\n'
    if template.count(marker) != 1:
        sys.exit('The Gameplay scene no longer has exactly one "mode: 3" SceneEntry; update this tool.')
    os.makedirs(OUT, exist_ok=True)
    stale = 0
    for i, w in enumerate(worlds):
        text = template.replace(marker, marker + '  worldId: %s\n  difficulty: 1\n' % w['id'])
        path = os.path.join(OUT, scene_name(i, w['name']) + '.unity')
        current = open(path, encoding='utf-8').read() if os.path.exists(path) else None
        if current == text:
            continue
        stale += 1
        if not check:
            with open(path, 'w', encoding='utf-8', newline='\n') as f:
                f.write(text)
    print('%d world scene(s) %s' % (stale, 'out of date' if check else 'written'), '(of %d)' % len(worlds))
    return 1 if check and stale else 0


if __name__ == '__main__':
    sys.exit(main())
