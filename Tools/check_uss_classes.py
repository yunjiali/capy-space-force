#!/usr/bin/env python3
"""Checks, without Unity, that every USS class the UI code uses is defined in a style sheet (and reports unused ones).

UI Toolkit ignores an unknown class silently, so a mistyped class name only shows up as a wrong-looking screen.
This script collects every `czf-…` token found in string literals under Scripts/Game and compares them with the
selectors in Resources/UI/*.uss. A token that ends in "-" is a prefix assembled at run time ("czf-card--" + rarity):
at least one defined class must start with it.

    python3 Tools/check_uss_classes.py            # exit code 1 if a used class is undefined
    python3 Tools/check_uss_classes.py --unused   # also list defined classes that no code refers to
"""
import os, re, sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
GAME = os.path.join(ROOT, 'Assets', '_CapybaraZenForce', 'Scripts', 'Game')
UI = os.path.join(ROOT, 'Assets', '_CapybaraZenForce', 'Resources', 'UI')

defined = set()
for name in os.listdir(UI):
    if name.endswith('.uss') or name.endswith('.tss'):
        text = re.sub(r'/\*.*?\*/', '', open(os.path.join(UI, name), encoding='utf-8').read(), flags=re.S)
        for selector in re.findall(r'([^{}]+)\{', text):
            defined.update(re.findall(r'\.(czf-[A-Za-z0-9_-]+)', selector))

used = {}
for folder, _, files in os.walk(GAME):
    for name in files:
        if not name.endswith('.cs'): continue
        path = os.path.join(folder, name)
        for n, line in enumerate(open(path, encoding='utf-8'), 1):
            if line.lstrip().startswith('//'): continue
            for literal in re.findall(r'"((?:[^"\\]|\\.)*)"', line):
                for token in literal.split():
                    if re.fullmatch(r'czf-[A-Za-z0-9_-]*', token):
                        used.setdefault(token, '%s:%d' % (os.path.relpath(path, ROOT), n))

missing = []
for token, where in sorted(used.items()):
    if token.endswith('-'):
        if not any(d.startswith(token) for d in defined): missing.append((token + '*', where))
    elif token not in defined:
        missing.append((token, where))
for token, where in missing: print('UNDEFINED  .%-34s first used at %s' % (token, where))
if '--unused' in sys.argv:
    prefixes = [t for t in used if t.endswith('-')]
    for d in sorted(defined):
        if d not in used and not any(d.startswith(p) for p in prefixes): print('unused     .' + d)
print('%d class name(s) used in code, %d defined in style sheets, %d undefined' % (len(used), len(defined), len(missing)))
sys.exit(1 if missing else 0)
