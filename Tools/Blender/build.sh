#!/bin/bash
# Usage: Tools/Blender/build.sh <model>   (e.g. warden)
# Runs Tools/Blender/<model>.py in Blender (the bpy package, no window) and writes Assets/Resources/Models/<Model>.bytes: about 10 s.
# The first run installs Blender into Tools/Blender/.venv (1 GB, not in git; BVENV=<folder> elsewhere). Blender 5.3 needs Python 3.13.
set -e
cd "$(dirname "$0")"
V="${BVENV:-$PWD/.venv}"
if [ ! -x "$V/bin/python" ]; then
  "${PYTHON:-python3.13}" -m venv "$V"
  "$V/bin/pip" install -q bpy==5.3.1 numpy
fi
"$V/bin/python" "$1.py" "../../Assets/Resources/Models/${1^}.bytes"
