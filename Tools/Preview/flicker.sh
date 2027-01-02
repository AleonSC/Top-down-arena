#!/bin/bash
# Looks for surfaces of the held weapons and the players' models that fight over the same place in the 3D view (they flicker): every weapon held by its own
# class standing, running and firing, close up (ShotFlicker.cs), drawn with the game's own shader without a graphics card (zfight.py). About half a minute.
#   Tools/Preview/flicker.sh [Weapon ...]     (none: all of them; ROW=<frames of each>, default 1; ZOOM=<how close>, default 6)
# Writes out/flicker/<weapon>-<pose>-<frame>.png (the fights in magenta) and out/flicker/all.tsv, the worst first: how many pixels fight, how many the
# models cover, which, and between which surfaces (<draw>.<group>, group -1: built in code). A few dozen pixels where parts cross are nothing; a patch is.
# Needs what gpu.py needs, and mono.
shopt -s globstar; cd "$(dirname "$0")" || exit 1; R=../../Assets/Scripts; O=out/flicker; mkdir -p "$O"; exe="flicker$$.exe"; trap 'rm -f "out/$exe"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"out/$exe" Stubs.cs Shot*.cs $R/Core/**/*.cs $R/Game/**/*.cs > /dev/null || exit 1
rm -f out/flicker/*; only=$(printf ',%s' "$@"); [ $# = 0 ] && only=
for i in 0 1 2 3; do
  ( cd out && GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1 FLICKERROW=${ROW:-1} FLICKERZOOM=${ZOOM:-6} FLICKER=$i/4$only mono "$exe" flicker/w 3 0.5 1 hud > /dev/null 2> flicker/log$i ) &
done; wait
for i in 0 1 2 3; do
  ( f=$(ls $O/*.gpu | awk "NR%4==$i"); [ -z "$f" ] || ZFPIC=$O python3 zfight.py $O/part$i.tsv $f ) &
done; wait
cat $O/part*.tsv | sort -rn > $O/all.tsv; rm -f $O/part*.tsv $O/*.gpu $O/*.bumps $O/*.sheet; head -12 $O/all.tsv
awk -F'\t' '{ n += $1; b += $2 } END { printf "%d of %d pixels fight in %d pictures\n", n, b, NR }' $O/all.tsv
