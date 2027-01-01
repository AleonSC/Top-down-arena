#!/bin/bash
# The Blood Lash's rework acted out in the 3D view (ShotLashMock.cs, Docs/BloodLashRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/lashmock.sh <every>[,<from>,<to>] <clip> ...   -> out/ls-<clip>.mp4 (60 a second) and .png (a sheet)
# Clips: chain (the proposed chain), a-hangman a-cyclone a-serpent a-thousand a-constrict (the Alts), today today-alt (the weapon in the game, played by the game); c-<move>: a move cut out for the
# chain builder; or a move by itself: flay undertow crossfang reap spine impaler viper.
# Env: LKZOOM, LKLABEL=1 (the move's own time on the sheet), LKBUILD=0 (keep the last build), CROP (1120x620), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/lssrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 NOHUD=1
if [ "$LKBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1LkFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)b\.K\.Stepped = true;/\1LsPose(p, b, v);\n&/' $M/HemoMoves.cs > $S/HemoMoves.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ LkFloor();/}; /void DrawMeleeHeldIdle(Player p)/{n;s/{/{ if (LsHold(p)) return;/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&LkLift(e, out float lk) ? lk : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/bool taut = p.LeashOn;/bool taut = p.LeashOn; if (LsOn(p)) { for (int k = 0; k < p.Chains.Count; k++) if (game.Enemies.TryGetValue(p.Chains[k], out var le)) DrawLashChain(hand, le, p.ChainLinks[k], LashMocks.Taut(LkT), t, LkReal); return; }/' $R/Game/BloodLashLook.cs > $S/BloodLashLook.cs
  sed '/void DrawAirTrails(/{n;s/{/{ if (LkNow != null) return;/}' $R/Game/AirTrailLooks.cs > $S/AirTrailLooks.cs
  sed 's/if (StageClip(name)/if (LashClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in LkFx:KatanaMoves LsPose:HemoMoves LkFloor:MeleeLooks LsHold:MeleeLooks LkLift:LaunchLook LsOn:BloodLashLook LashClip:ShotGpu "if (LkNow:AirTrailLooks"; do
    grep -q "${h%:*}" "$S/${h#*:}.cs" || { echo "the game's code has moved: the hook ${h%:*} found no place in ${h#*:}.cs"; exit 1; }; done
  skip=$(ls $S/*.cs | xargs -n1 basename | grep -v ShotGpu | sed 's/^/\//; s/$/$/' | paste -sd'|')
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/lashmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $S/*.cs $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -vE "$skip") > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
cd out; names=()
for s in "$@"; do rm -f "ls-$s"-[0-9]*.gpu; echo "$s"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'LASHCLIP="$1,'"$how"'" mono "$0" "ls-$1" 3 0.5 1 hud > /dev/null 2> "ls-$1.log"' lashmock.exe
for s in "$@"; do names+=("ls-$s"); done
python3 ../katana.py "${CROP:-1120x620}" "${names[@]}"
