#!/bin/bash
# The Mender's Bow's other looks (Tools/Blender/weapon_bow_looks.py) in the real 3D view, beside the one in the game.
#   Tools/Preview/bowlooks.sh <looks' folder> [<look> ...]   -> out/bow-<look>.png (at rest | drawn | side on | full draw in play); `now`: today's bow
# Needs what gpu.py needs (HANDOFF.md, section 3).
here="$(cd "$(dirname "$0")" && pwd)"; looks="$(cd "$1" && pwd)"; shift; [ $# = 0 ] && set -- now leafwood hardlight caduceus heartwood
export GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="bowlooks.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" 2>&1 || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"
one() {  # <look> <shot>: run where the look's own Assets/Resources is found before the game's
  cd "$looks/$1" 2>/dev/null || cd "$here/out"
  case $2 in
    rest) export BOWFOCUS=rest,0 BOWCLOSE=9,30 ;;
    draw) export BOWFOCUS=draw,0.85 BOWCLOSE=9,30 ;;
    turn) export BOWFOCUS=draw,0.85 BOWCLOSE=9,130 ;;
    play) export BOWFOCUS=bar,0.4 BOWCLOSE=3.2,-20,120 ;;
  esac
  mono "$here/out/$exe" "bow-$1-$2" 3 1 1 hud > /dev/null 2> "$here/out/bow-$1-$2.log"
  [ "$PWD" = "$here/out" ] || mv "bow-$1-$2".* "$here/out/"
  cd "$here/out" && SS=2 BIG=1 python3 ../gpu.py "bow-$1-$2" -o > /dev/null && rm -f "bow-$1-$2".{gpu,cpu,tris,ui,sheet,bumps}
}
for l in "$@"; do for s in rest draw turn play; do one $l $s & done; [ $(jobs -rp | wc -l) -lt "$(nproc)" ] || wait; done; wait
cd out; python3 - "$@" <<'P'
import sys
from PIL import Image
for l in sys.argv[1:]:
    p = [Image.open('bow-%s-%s-bloom.png' % (l, s)).convert('RGB') for s in ('rest', 'draw', 'turn', 'play')]; w, h = p[0].size; c = int(h * 0.56); o = Image.new('RGB', (1920, 640 + 1080))
    for i, (q, x) in enumerate(zip(p, (0.055, 0.055, -0.045))): x = int(w * (0.5 + x)) - c // 2; y = int(h * 0.41) - c // 2; o.paste(q.crop((x, y, x + c, y + c)).resize((640, 640), 1), (640 * i, 0))
    o.paste(p[3].resize((1920, 1080), 1), (0, 640)); o.save('bow-%s.png' % l)
P
