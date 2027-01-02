#!/bin/bash
# The whole of Who's playing? on the 3D desk to a PNG: the scene the game builds, drawn with its own shaders (desk3d.js), and the menu over it.
# Usage: [DESKHUE=.93 DESKMOUSE=.8,.4 DESKCLICK=1 DESKKEY=ENTER DESKPLAIN=1 DESKAGE=.4 DESKDISKS=1 WIDTH=1920 NOUI=1] desk3d.sh <out-name> [open | hue | load,<s> | eject,<s>]
# (the settings: ShotDesk.cs.) Needs what shot.sh does, glslang-tools and spirv-cross (apt), Playwright's Chromium. Output: Tools/Preview/out/<out-name>.png
set -e
cd "$(dirname "$0")"
[ -n "$KEEP" ] || rm -f "out/$1".rt*
DESK="3d${2:+,$2}" ./shot.sh "$1" who >/dev/null 2>&1 || { DESK="3d${2:+,$2}" ./shot.sh "$1" who 2>&1 | grep -m5 "error\|Exception"; exit 1; }
cd out
for t in "$1".rt*.ui; do SS=1 python3 ../shot.py "${t%.ui}" "${t%.ui}.png" & done
node ../desk3d.js "$1" "$1.png" "${WIDTH:-1920}" 2>/dev/null || { wait; node ../desk3d.js "$1" "$1.png" "${WIDTH:-1920}"; }
wait
if [ -z "$NOUI" ]; then
  python3 - "$1" <<'P'
import subprocess, sys, os
import numpy as np
from PIL import Image
n = sys.argv[1]
base = Image.open(n + '.png').convert('RGB')
base.resize((1280, 720), Image.LANCZOS).save(n + '.under.png')
subprocess.run(['python3', '../shot.py', n, n + '.over.png'], env=dict(os.environ, BASE=n + '.under.png'), check=True)
u, o = (np.asarray(Image.open(n + e).convert('RGB'), np.int16) for e in ('.under.png', '.over.png'))
d = Image.fromarray(np.clip((o - u) / 2 + 128, 0, 255).astype(np.uint8)).resize(base.size, Image.BICUBIC)  # what the menu changed, laid on the full-size picture
Image.fromarray(np.clip(np.asarray(base, np.float32) + (np.asarray(d, np.float32) - 128) * 2, 0, 255).astype(np.uint8)).save(n + '.png')
P
fi
echo "Tools/Preview/out/$1.png"
