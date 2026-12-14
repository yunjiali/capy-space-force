#!/usr/bin/env bash
# Compile-checks the Unity-side C# outside the Editor against real Unity reference assemblies.
#
#   UNITY_REF  …/Editor/Data of the pinned Unity version (see ProjectSettings/ProjectVersion.txt)
#   UNITY_PKG  a directory containing the extracted Input System package at inputsystem/package
#              (tar -xzf $UNITY_REF/Resources/PackageManager/Editor/com.unity.inputsystem-*.tgz -C $UNITY_PKG/inputsystem)
#
# This proves the code compiles; it does not run Unity, import assets or render anything.
# GameUrp (the one file that touches the Universal Render Pipeline) is compiled against UrpStubs: hand-written
# declarations of the few URP members it uses, copied from the package source shipped with the Editor. That
# checks our side of the calls, not URP itself.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
: "${UNITY_REF:?Set UNITY_REF to a Unity Editor Data directory}"
: "${UNITY_PKG:?Set UNITY_PKG to the directory holding the extracted Input System package}"
[ -f "$UNITY_REF/Managed/UnityEngine/UnityEngine.CoreModule.dll" ] || { echo "UNITY_REF does not look like an Editor Data directory" >&2; exit 2; }
[ -d "$UNITY_PKG/inputsystem/package/InputSystem" ] || { echo "UNITY_PKG/inputsystem/package is missing" >&2; exit 2; }
status=0
for p in Game GamePlayer GameUrp Editor TestsEditMode TestsPlayMode; do
  log="$(mktemp)"
  if dotnet build "$here/$p/$p.csproj" -c Release -nologo -v q >"$log" 2>&1; then
    echo "OK      $p  ($(grep -c ' warning CS' "$log" || true) compiler warning line(s))"
  else
    echo "FAILED  $p"; grep -E ' error ' "$log" | sed 's/^/        /' | sort -u | head -80; status=1
  fi
  rm -f "$log"
done
python3 "$here/../gen_meta.py" --check || status=1
exit $status
