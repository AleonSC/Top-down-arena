#!/bin/bash
# The finisher camera (Game/Views/ThreeD/FinisherCam.cs) as videos, without it and with it side by side (ShotFinisher.cs): the wave's last kill, or a boss's fall.
#   Tools/Preview/finisher.sh <out> wave|<EnemyType> [<frames a second>]   -> out/<out>.mp4
here="$(dirname "$0")"; out="$1"; what="${2:-wave}"; fps="${3:-20}"
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 ZOOM="${ZOOM:-1.35}"
cd "$here"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; exe="fin.$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > "out/$exe.log" || { grep error "out/$exe.log"; exit 1; }
rm -f "out/$exe.log"; cd out; rm -f "$out"-[ab]-[0-9]*.gpu
for v in a b; do FINCLIP="$what,$fps$([ $v = a ] && echo ,0)" mono "$exe" "$out-$v" 3 0.5 2 hud > /dev/null 2> "$out-$v.log" & done; wait
SHEET=0 python3 ../katana.py 1280x720 "$out-a" "$out-b" || exit 1
ffmpeg -y -loglevel error -i "$out-a.mp4" -i "$out-b.mp4" -filter_complex "[0]scale=960:-2[a];[1]scale=960:-2[b];[a][b]hstack,setpts=PTS*60/$fps" -r "$fps" -c:v libx264 -crf 21 -pix_fmt yuv420p "$out.mp4" && rm -f "$out-a.mp4" "$out-b.mp4" "$out"-[ab].*
echo "Tools/Preview/out/$out.mp4"
