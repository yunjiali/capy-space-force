#!/usr/bin/env python3
"""Static validation of the project's shaders outside Unity.

For every .shader under Assets/_CapybaraZenForce the HLSL of each pass is extracted, local #includes are inlined,
URP's Core.hlsl is replaced by a small stub (urp_stub.hlsl) and the result is parsed + type-checked for the
vertex and the fragment stage by glslang's HLSL front-end (glslangValidator -D).

This catches syntax and type errors. It does not replace Unity's shader compiler: the shaders must still be
imported in a Unity Editor (see docs/TESTING.md).
"""
import os, re, subprocess, sys, tempfile, shutil

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
ASSETS = os.path.join(ROOT, 'Assets', '_CapybaraZenForce')
STUB = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'urp_stub.hlsl')).read()

def inline(src, base, seen):
    def repl(m):
        name = m.group(1)
        if name.startswith('Packages/'):
            return STUB if 'Core.hlsl' in name and 'stub' not in seen and not seen.add('stub') else ''
        path = os.path.normpath(os.path.join(base, name))
        if path in seen:
            return ''
        seen.add(path)
        return inline(open(path).read(), os.path.dirname(path), seen)
    return re.sub(r'^[ \t]*#include\s+"([^"]+)"[ \t]*$', repl, src, flags=re.M)

def passes(shader_text):
    common = '\n'.join(re.findall(r'HLSLINCLUDE(.*?)ENDHLSL', shader_text, flags=re.S))
    for i, body in enumerate(re.findall(r'HLSLPROGRAM(.*?)ENDHLSL', shader_text, flags=re.S)):
        yield i, common + '\n' + body

def main():
    exe = shutil.which('glslangValidator')
    if not exe:
        print('glslangValidator not found (apt-get install glslang-tools)'); return 2
    failed = 0; checked = 0
    for dirpath, _, files in os.walk(ASSETS):
        for f in sorted(files):
            if not f.endswith('.shader'): continue
            path = os.path.join(dirpath, f)
            text = open(path).read()
            for index, body in passes(text):
                src = inline(body, dirpath, set())
                entry = dict(re.findall(r'#pragma\s+(vertex|fragment)\s+(\w+)', src))
                src = re.sub(r'^[ \t]*#pragma.*$', '', src, flags=re.M)
                for stage, key in (('vert', 'vertex'), ('frag', 'fragment')):
                    with tempfile.NamedTemporaryFile('w', suffix='.' + stage, delete=False) as tmp:
                        tmp.write(src); name = tmp.name
                    out = name + '.spv'
                    r = subprocess.run([exe, '-D', '-V', '--auto-map-locations', '--auto-map-bindings', '-S', stage, '-e', entry.get(key, stage), '-o', out, name], capture_output=True, text=True)
                    checked += 1
                    label = '%s pass %d %s' % (os.path.relpath(path, ROOT), index, key)
                    if r.returncode != 0:
                        failed += 1
                        print('FAILED  ' + label)
                        lines = src.split('\n')
                        for line in (r.stdout + r.stderr).split('\n'):
                            if 'ERROR' in line:
                                print('        ' + line.replace(name, ''))
                                m = re.search(r':(\d+):', line.replace(name, ''))
                                if m and 0 < int(m.group(1)) <= len(lines): print('          > ' + lines[int(m.group(1)) - 1].strip())
                    else:
                        print('OK      ' + label)
                    for p in (name, out):
                        if os.path.exists(p): os.remove(p)
    print('%d stage(s) checked, %d failed' % (checked, failed))
    return 1 if failed else 0

if __name__ == '__main__':
    sys.exit(main())
