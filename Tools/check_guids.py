#!/usr/bin/env python3
"""Static check of asset GUIDs. The scenes, settings and .meta files in this repository were written
without a Unity Editor, so nothing has ever resolved their cross-references. This checks what can be
checked from text:

  1. no two .meta files share a GUID;
  2. every script a scene refers to (m_Script) is either a script in this repository or one of the
     known Universal Render Pipeline components listed below;
  3. every other GUID a scene refers to is defined in this repository or is a Unity built-in;
  4. inside each scene, every local object reference ({fileID: N}) points at an object the scene
     defines, and no two objects share an identifier;
  5. every scene in the build list (ProjectSettings/EditorBuildSettings.asset) exists and is listed
     with its own GUID.

GUIDs that belong to Unity packages (the render-pipeline settings under Assets/.../Settings refer to
many) cannot be verified here; they are counted and can be listed with --external.

    python3 Tools/check_guids.py [--external]

Exit code 1 when a problem is found. This does not prove that Unity will import the files.
"""
import os
import re
import sys
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SKIP = ("/.git", "/node_modules", "/bin", "/obj", "/.claude", "/Library", "/Temp", "/Logs")
REFERRERS = (".unity", ".asset", ".mat", ".prefab", ".controller", ".renderTexture")

# Components from the Universal Render Pipeline / core render-pipeline packages that the scenes use.
# These GUIDs are the packages' own and are copied from the Unity URP project template.
KNOWN_PACKAGE_SCRIPTS = {
    "a79441f348de89743a2939f4d699eac1": "UniversalAdditionalCameraData",
    "474bcb49853aa07438625e644c072ee6": "UniversalAdditionalLightData",
    "172515602e62fb746b5d573b38a5fe58": "Volume",
}
BUILT_IN = {"0000000000000000e000000000000000", "0000000000000000f000000000000000", "0" * 32}

GUID_LINE = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
REFERENCE = re.compile(r"guid:\s*([0-9a-f]{32})")
SCRIPT_REFERENCE = re.compile(r"m_Script:\s*\{[^}]*guid:\s*([0-9a-f]{32})")
ANCHOR = re.compile(r"^--- !u!\d+ &(\d+)", re.M)
LOCAL_REFERENCE = re.compile(r"\{fileID:\s*(\d+)\}")


def walk(suffixes):
    for folder, _, files in os.walk(ROOT):
        rel = folder[len(ROOT):].replace(os.sep, "/")
        if any(part in rel + "/" for part in (s + "/" for s in SKIP)):
            continue
        for name in files:
            if name.endswith(suffixes):
                yield os.path.join(folder, name)


def read(path):
    with open(path, encoding="utf-8", errors="replace") as handle:
        return handle.read()


def main():
    problems = []
    defined = {}
    for path in walk((".meta",)):
        match = GUID_LINE.search(read(path))
        rel = os.path.relpath(path, ROOT)
        if not match:
            problems.append("%s: no guid line" % rel)
            continue
        guid = match.group(1)
        if guid in defined:
            problems.append("duplicate GUID %s: %s and %s" % (guid, defined[guid], rel))
        defined[guid] = rel

    external = defaultdict(set)
    scenes = scripts = references = local = 0
    for path in walk(REFERRERS):
        rel = os.path.relpath(path, ROOT).replace(os.sep, "/")
        text = read(path)
        is_scene = path.endswith(".unity")
        if is_scene:
            scenes += 1
            for guid in SCRIPT_REFERENCE.findall(text):
                scripts += 1
                if guid in KNOWN_PACKAGE_SCRIPTS:
                    continue
                target = defined.get(guid)
                if target is None:
                    problems.append("%s: script %s is not in this repository and is not a known package component" % (rel, guid))
                elif not target.endswith(".cs.meta"):
                    problems.append("%s: m_Script %s points at %s, which is not a script" % (rel, guid, target))
            anchors = ANCHOR.findall(text)
            if len(anchors) != len(set(anchors)):
                problems.append("%s: two objects share a fileID" % rel)
            known = set(anchors)
            for identifier in LOCAL_REFERENCE.findall(text):
                local += 1
                if identifier != "0" and identifier not in known:
                    problems.append("%s: local reference {fileID: %s} points at nothing in the scene" % (rel, identifier))
        for guid in REFERENCE.findall(text):
            references += 1
            if guid in defined or guid in BUILT_IN:
                continue
            if is_scene and guid not in KNOWN_PACKAGE_SCRIPTS:
                problems.append("%s: reference %s is not defined in this repository" % (rel, guid))
            external[guid].add(rel)

    build = os.path.join(ROOT, "ProjectSettings", "EditorBuildSettings.asset")
    listed = 0
    if os.path.exists(build):
        for scene_path, guid in re.findall(r"path:\s*(\S+)\s*\n\s*guid:\s*([0-9a-f]{32})", read(build)):
            listed += 1
            if not os.path.exists(os.path.join(ROOT, scene_path)):
                problems.append("build list: %s does not exist" % scene_path)
            elif defined.get(guid, "").replace(os.sep, "/") != scene_path + ".meta":
                problems.append("build list: %s is listed with GUID %s, which belongs to %s" % (scene_path, guid, defined.get(guid, "nothing")))
    else:
        problems.append("ProjectSettings/EditorBuildSettings.asset is missing")

    for line in sorted(set(problems)):
        print("PROBLEM  " + line)
    if "--external" in sys.argv:
        for guid in sorted(external):
            print("external %s  %s  %s" % (guid, KNOWN_PACKAGE_SCRIPTS.get(guid, ""), ", ".join(sorted(external[guid])[:3])))
    print("%d meta file(s), %d scene(s) (%d in the build list), %d script and %d local reference(s) in scenes, "
          "%d GUID reference(s) in all; %d package GUID(s) not verifiable here; %d problem(s)"
          % (len(defined), scenes, listed, scripts, local, references, len(external), len(set(problems))))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
