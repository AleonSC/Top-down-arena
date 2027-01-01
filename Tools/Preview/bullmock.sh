#!/bin/bash
# The Bulldoze's rework acted out in the 3D view (ShotBullMock.cs, Docs/BulldozeRework.md), several at once, as videos and sheets: the Barrier's mockup (barriermock.sh, same settings) with more moves.
#   Tools/Preview/bullmock.sh <every>[,<from>,<to>] <id> ...   -> out/zb-<id>.mp4 (60 a second) and .png (a sheet)
# Ids: bull-today blade runaway spear furrow downs
exec "$(dirname "$0")/barriermock.sh" "$@"
