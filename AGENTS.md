# AGENTS.md — CAPYBARA Space Force

Persistent working instructions for any coding agent (or human) continuing this project.
Read this file, then `docs/PROGRESS.md`, before touching anything.

## What this is

A Unity 6.3 LTS (URP, C#) vertical-scrolling shoot 'em up / bullet hell / roguelite called
**CAPYBARA Space Force** — *Stay Calm. Blast Everything.* The full specification of record is
`docs/GAME_DESIGN.md` (a faithful condensation of the owner's master prompt). The scope is fixed:
12 aircraft, 12 worlds, 24 bosses, 120+ upgrades, 8 premium beams, 12 primary + 8 secondary weapon
families, 4 game modes. Do not shrink the scope silently; record any shortfall in
`docs/KNOWN_ISSUES.md` and `docs/CONTENT_MANIFEST.json`.

## Golden rules

1. **Never fabricate verification.** No invented screenshots, test results, compile results,
   benchmark numbers, platform claims or builds. Every claim in `docs/` must say how it was verified
   (see "Verification vocabulary" below).
2. **Unity only.** Do not port the game to another engine or a browser. The WebGL/three.js tools in
   `Tools/Preview` are *preview harnesses* for shader maths and procedural meshes, not the game.
3. **Simulation is engine-free.** Everything under `Assets/_CapybaraZenForce/Scripts/Sim` must
   compile with `noEngineReferences` (no `UnityEngine`), stay deterministic for a given seed, and be
   covered by tests that run under plain `dotnet test`.
4. **Data-driven content.** Weapons, upgrades, enemies, bosses, worlds and aircraft are defined in
   the content database (`Scripts/Sim/Content`) with stable string identifiers. Never hardcode a
   one-off enemy attack in a view script.
5. **Placeholders are labelled.** A placeholder asset must never be marked "Production ready" in the
   manifest.
6. **Family friendly.** No loot boxes, ads, pay-to-win, dark patterns, accounts, or data collection.
7. **Language.** All in-game text is polished British English. C# 9, .NET Standard 2.1 (Unity 6).
8. **No secrets in git** (`*.ulf`, keystores, tokens).

## Repository layout

    Assets/_CapybaraZenForce/
      Scripts/Sim/        engine-free simulation, content DB, procedural generation, save logic
      Scripts/Game/       Unity runtime: bootstrap, rendering, VFX, UI Toolkit screens, audio, input
      Scripts/GameUrp/    the only assembly that references URP volume types (post-processing backend)
      Editor/             ProjectBuilder (Tools > CAPYBARA Space Force > Build Game Content)
      Tests/              Unity Test Framework tests (EditMode tests are also run by dotnet)
      Shaders/            URP-compatible HLSL shaders (beam core maths lives in *.hlsl includes)
      Resources/          runtime-loaded assets (UI theme, USS, baked audio, settings)
      Scenes/ Data/ Art/ Audio/ Prefabs/   generated + authored assets
    Tools/
      SimTests/           dotnet solution that compiles Scripts/Sim and runs the test-suite
      UnityCompileCheck/  compiles Scripts/Game + Editor against Unity reference assemblies
      Preview/            headless Chromium harness rendering beam shaders + procedural meshes
      Bake/               dotnet tools that bake audio / content JSON / debug renders
      ShaderCheck/        glslang-based static check of every shader pass
      CI/                 continuous-integration template (not installed under .github)
    .github/workflows/    webgl-netlify.yml: browser test build (GameCI) published to Netlify
    docs/                 design, architecture, progress, known issues, manifests

## Everyday commands

    # Engine-free tests (always run before committing)
    dotnet test Tools/SimTests/SimTests.sln

    # Compile-check the Unity layer against real Unity reference assemblies (needs UNITY_REF)
    Tools/UnityCompileCheck/check.sh

    # Static checks: shaders (glslang), sound identifiers, style classes, font glyphs, asset GUIDs
    python3 Tools/ShaderCheck/check.py
    python3 Tools/check_sound_ids.py
    python3 Tools/check_uss_classes.py
    python3 Tools/check_ui_glyphs.py       # needs fonttools
    python3 Tools/check_guids.py           # scene / meta / build-list cross-references

    # Keep generated files in step after adding files, worlds or content
    python3 Tools/gen_meta.py
    python3 Tools/gen_world_scenes.py
    python3 Tools/gen_manifest.py          # docs/CONTENT_MANIFEST.{json,md}; states live in this script

    # Headless balance runner: validate | catalogue | sounds | world | dps | stress | probe | trace
    dotnet run --project Tools/SimTests/Balance -c Release -- world all

    # Rebuild generated content inside Unity (requires a licensed Editor)
    Unity -batchmode -quit -projectPath . -executeMethod CapybaraZenForce.Editor.ProjectBuilder.BuildAll

See `docs/TESTING.md` and `docs/BUILD_GUIDE.md` for details.

## Verification vocabulary (use exactly these states in the manifest)

`Not started` → `Prototype` → `Implemented` → `Compiled` → `Tested` → `Visually verified` → `Production ready`

- *Compiled* means compiled by a real compiler (dotnet for Sim; Unity reference assemblies or the
  Unity Editor for the Game layer) — say which.
- *Tested* means an automated test exercising the feature passed — name the suite.
- *Visually verified* means a human or agent looked at real rendered output — say whether it was the
  Unity Editor/player or only the preview harness.

## Session hand-over protocol

At the end of every milestone (and before running out of context/time):

1. Run the test-suite; commit and push to the working branch.
2. Update `docs/PROGRESS.md` (done / files / verification / failures / remaining / decisions / next).
3. Update `docs/CONTENT_MANIFEST.json` and `docs/KNOWN_ISSUES.md`.
4. Leave the repository compiling and the tests green.

## Environment notes

The original implementation session ran in a cloud container **without** the Unity Editor, a Unity
licence, or a GPU. See `docs/PROGRESS.md` → "Environment" for exactly what could and could not be
verified there, and what must be re-verified in a licensed Unity Editor.
