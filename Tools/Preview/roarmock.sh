#!/bin/bash
# The Roar's rework acted out in the 3D view (ShotRoarMock.cs, Docs/RoarRework.md), several at once, as videos and sheets.
#   Tools/Preview/roarmock.sh <every>[,<from>,<to>] <id> ...   -> out/zb-roar-<id>.mp4 (60 a second) and .png (a sheet)
# Ids: today (the game's own Roar: the Iron Lion now) lion chains drum shout echo. Env: barriermock.sh's, which plays them (CROP 1120x620 here).
how="$1"; shift; CROP="${CROP:-1120x620}" exec "$(dirname "$0")/barriermock.sh" "$how" "${@/#/roar-}"
