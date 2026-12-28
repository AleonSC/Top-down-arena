#!/bin/bash
# The Bear Totem rework mockups (ShotBearMock.cs) as clips: Tools/Preview/bearmock.sh [<look>[,<from s>,<to s>,<every>] ...] -> out/bear-<look>.mp4, .png (a contact sheet). Default: all three.
# Env: BEARZOOM (3). Frames are at 30 a second with <every> 2 (the default).
cd "$(dirname "$0")"; shopt -s globstar; mkdir -p out; R=../../Assets/Scripts; [ $# = 0 ] && set -- grizzly spirit pack
export GPU=1 VIEW=3d KNIGHT=1 NINJA=0 NOHUD=1
[ -n "$NOBUILD" ] || mcs -langversion:7.2 -nowarn:414,169,649,219,618,1717,168 -out:out/bearmock.exe Stubs.cs Shot*.cs $R/Core/*.cs $R/Game/**/*.cs > /dev/null || exit 1
cd out
for q in "$@"; do ( l="${q%%,*}"; rm -f "bear-$l"-[0-9]*.gpu; BEARMOCK="$q" mono bearmock.exe "bear-$l" 3 0.5 1 hud > /dev/null 2> "bear-$l.log"; python3 ../bearmock.py "bear-$l" ) & done; wait
