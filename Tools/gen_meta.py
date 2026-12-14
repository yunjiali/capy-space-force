#!/usr/bin/env python3
"""Creates missing Unity .meta files with deterministic GUIDs.

Unity normally writes .meta files itself. This project is also edited without the Editor, so every
asset gets a stable GUID derived from its path (md5 of "czf:" + path). Existing .meta files are never
touched. For asset types with rich import settings (textures, audio, fonts, style sheets) only the
GUID is written; Unity fills in the default importer block on first import and keeps the GUID.

Usage: python3 Tools/gen_meta.py [--check]
"""
import hashlib, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, 'Assets')

FOLDER = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
MONO = ("MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n"
        "  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
ASMDEF = "AssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
TEXT = "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
DEFAULT = "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
SHADER = ("ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n"
          "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
SHADER_INCLUDE = "ShaderIncludeImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
NATIVE = "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

BY_EXT = {'.cs': MONO, '.asmdef': ASMDEF, '.json': TEXT, '.txt': TEXT, '.md': TEXT, '.bytes': TEXT, '.unity': DEFAULT,
          '.shader': SHADER, '.hlsl': SHADER_INCLUDE, '.cginc': SHADER_INCLUDE, '.asset': NATIVE}


def guid_for(rel):
    return hashlib.md5(('czf:' + rel.replace(os.sep, '/')).encode('utf-8')).hexdigest()


def main():
    check = '--check' in sys.argv
    missing = []
    for base, dirs, files in os.walk(ASSETS):
        dirs[:] = sorted(d for d in dirs if not d.startswith('.') and not d.endswith('~'))
        entries = [(d, True) for d in dirs] + [(f, False) for f in sorted(files) if not f.endswith('.meta') and not f.startswith('.')]
        for name, is_dir in entries:
            path = os.path.join(base, name)
            meta = path + '.meta'
            if os.path.exists(meta):
                continue
            rel = os.path.relpath(path, ROOT)
            missing.append(rel)
            if check:
                continue
            body = FOLDER if is_dir else BY_EXT.get(os.path.splitext(name)[1].lower(), '')
            with open(meta, 'w', newline='\n') as f:
                f.write('fileFormatVersion: 2\nguid: %s\n%s' % (guid_for(rel), body))
    # stale metas (asset deleted)
    stale = []
    for base, dirs, files in os.walk(ASSETS):
        for f in files:
            if f.endswith('.meta') and not os.path.exists(os.path.join(base, f[:-5])):
                stale.append(os.path.relpath(os.path.join(base, f), ROOT))
    if check:
        for m in missing: print('missing meta:', m)
        for s in stale: print('stale meta:', s)
        return 1 if (missing or stale) else 0
    for s in stale:
        os.remove(os.path.join(ROOT, s)); print('removed stale', s)
    print('created %d meta file(s)' % len(missing))
    return 0


if __name__ == '__main__':
    sys.exit(main())
