#!/bin/bash
# A captioned video of a boss's attacks in the 3D view, drawn by the real game code and shaders (no Unity), bots fighting it.
#   Tools/Preview/bossclip.sh <boss> [turn ...]          -> out/<boss>-attacks.mp4 (all its turns, or those), with their times printed; a minute of video takes about 12 on 4 cores
#   BOARD=1 Tools/Preview/bossclip.sh <boss> [turn ...]  -> out/<boss>-board.png: a frame a second of each attack instead (quick: to choose settings)
#   Tools/Preview/bossclip.sh <boss> list                -> its turns: phase, turn, seconds, the health its phase starts and ends at
# <boss>: an EnemyType (Warden, HiveQueen, ReaperOfDusk, ...). Its titles, times and camera: bossclips/<boss>.txt; without one, every turn, 3 to 7 s each.
# Env: SIZE=1920x1080, SECS=7 (the longest a turn runs without a list), JOBS (clips made at once), BOSSCLIPSET="zoom=1.5 ..." (settings for every clip: ShotBossClip.cs).
# e.g. Tools/Preview/bossclip.sh Warden       BOARD=1 Tools/Preview/bossclip.sh Lich
exec python3 "$(dirname "$0")/bossclip.py" "$@"
