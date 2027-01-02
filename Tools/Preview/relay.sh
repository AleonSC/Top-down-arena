#!/bin/bash
# The themed arenas laid in part as the map changes, held against all of it laid anew, and each change's frame timed (ShotRelay.cs): a process a boss, 4 at a time.
#   Tools/Preview/relay.sh [<boss> ...]     e.g. relay.sh Warden StormHerald (none: all ten)
set -e -o pipefail; shopt -s globstar; cd "$(dirname "$0")"; mkdir -p out
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:out/relay.exe Stubs.cs Shot*.cs ../../Assets/Scripts/Core/**/*.cs ../../Assets/Scripts/Game/**/*.cs 2>&1 | { grep error && exit 1 || true; }
cd out; [ $# -gt 0 ] || set -- Warden HiveQueen ReaperOfDusk Eclipse Duelist Colossus Lich Singularity StormHerald Devourer
printf '%s\n' "$@" | VIEW=3d EXPANDMAP=0 GRIDCORE=1 xargs -P "${JOBS:-4}" -I{} sh -c 'RELAY={} mono relay.exe relay-{} 3 0.1 1 hud > relay-{}.log 2>&1; ok=$?; grep -A2 "^RELAY" relay-{}.log || tail -5 relay-{}.log; exit $ok'
