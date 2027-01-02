#!/bin/bash
# The Blood Blast's rework acted out in the 3D view (ShotBlastMock.cs, its blood in ShotBlastBlood.cs; Docs/BloodBlastRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/blastmock.sh <every>[,<from>,<to>] <clip> ...   -> out/bx-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: chain, a-<alt> (the Alt alone), show-wyrm (the chain, then that Alt), today (the built weapon, played by the game); c-<move>: a move cut out for the chain builder; or a move by itself.
# Moves: scythe talons saws thorns moon cyclone volley. Alts: wyrm letting maw tide.
# The Blood Wall's rework (ShotWallMock.cs, Docs/BloodWallRework.md): w-fall w-thorns.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/bxsrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed '/b.Move >= HmMove.Flail2 && b.Move <= HmMove.Flail4/{n;s/$/ BzPose(v);/;s/HmSpin(p, v, t); BzPose(v);/{ HmSpin(p, v, t); }\n            BzPose(v);/}; s/^\( *\)b.K.At = now - 0.45f - .*$/&\n\1if (LkNow != null) b.K.At = now - 0.45f;/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed '/void GuReady(Enemy e/{n;s/{/{ if (e != null) return;/}' $R/Game/GuardLook.cs > $S/GuardLook.cs  # (their batons' reach on the floor)
  sed 's/if (StageClip(name)/if (BlastClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:LkFx HemoMoves:BzPose "HemoMoves:LkNow != null" MeleeLooks:LkFloor LaunchLook:LkLift 'GuardLook:e != null) return' ShotGpu:BlastClip; do
    f="${h%%:*}"; grep -q "${h#*:}" "$S/$f.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }
  done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/blastmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/**/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/HemoMoves.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$\|/GuardLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "bx-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -I{} sh -c 'BLASTCLIP="{},'"$how"'" mono blastmock.exe "bx-{}" 3 0.5 1 hud > /dev/null 2> "bx-{}.log"'
for s in "$@"; do names+=("bx-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"
