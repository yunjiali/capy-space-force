#!/usr/bin/env python3
"""Checks that every character in the Unity layer's string literals has a glyph in the interface font.

A character the font lacks is drawn as an empty box (or by a fallback font that may not exist on a console), and
nothing warns about it. The content database's own text is covered by ScopeTests; this covers the UI code.
Needs fontTools (pip install fonttools).

    python3 Tools/check_ui_glyphs.py
"""
import os, re, sys
from fontTools.ttLib import TTFont

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
GAME = os.path.join(ROOT, 'Assets', '_CapybaraZenForce', 'Scripts', 'Game')
FONTS = os.path.join(ROOT, 'Assets', '_CapybaraZenForce', 'Resources', 'UI', 'Fonts')

covered = None
for name in sorted(os.listdir(FONTS)):
    if name.endswith('.ttf'):
        cmap = set(TTFont(os.path.join(FONTS, name)).getBestCmap().keys())
        covered = cmap if covered is None else covered & cmap      # a character must exist in every weight

problems = {}
for folder, _, files in os.walk(GAME):
    for name in files:
        if not name.endswith('.cs'): continue
        path = os.path.join(folder, name)
        for n, line in enumerate(open(path, encoding='utf-8'), 1):
            code = line.split('//')[0] if '"' not in line.split('//')[0][-1:] else line
            for literal in re.findall(r'"((?:[^"\\]|\\.)*)"', code):
                for ch in literal:
                    if ord(ch) > 126 and ord(ch) not in covered:
                        problems.setdefault(ch, '%s:%d' % (os.path.relpath(path, ROOT), n))
for ch, where in sorted(problems.items()):
    print('MISSING GLYPH  U+%04X %s   first used at %s' % (ord(ch), ch, where))
print('%d character(s) in UI string literals are missing from the font (%d code points covered)' % (len(problems), len(covered)))
sys.exit(1 if problems else 0)
