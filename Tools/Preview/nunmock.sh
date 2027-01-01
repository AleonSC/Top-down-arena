#!/bin/bash
# The Nunchaku's rework acted out in the 3D view (ShotNunMock.cs, Docs/NunchakuRework.md), several clips at once, as videos and sheets.
#   Tools/Preview/nunmock.sh <every> <name>=<move>[+<move>...][,<tail s>] ...   -> out/nu-<name>.mp4 (60 a second) and .png (a sheet)
# Moves (NunMocks in ShotNunMock.cs): today's t1-t4 (the combo), t5 (the Twin Counter); Storm snap coil drum clap; Windmill saw gate cross rise link; the switches whirl-in burst-out noose-in
# throw-out rotor-in fall-out; alt-<move>: one as the Alt of a weapon with no stances; burst-volley: burst-out with every shot it has
# turned round; hold:<s>: standing in the guard under fire; wait:<s>. First move game-fire or game-alt: the game's own presses only. Each goes on at the moment the next press would count; the last one plays out. Env: NUNZOOM (3.5), NUNSAY=1 (the stance and move on it), NUNSWATS (shots
# already swatted), NUNBUILD=0 (keep the last build; no clips: build only), CROP (1080x560), SHEET (columns), SHEETK, ONLYSHEET=1, JOBS (4).
# The game's code has nothing of it: copies of a few of its files are compiled here, changed to ask the mockup first.
cd "$(dirname "$0")"; shopt -s globstar; S=out/nusrc; mkdir -p $S; R=../../Assets/Scripts; how="$1"; shift
export GPU=1 VIEW=3d NINJA=0 KNIGHT=1 NOHUD=1
if [ "$NUNBUILD" != 0 ]; then
  M=$R/Game/Views/Models
  sed 's/^\( *\)OaDraw(glow);/\1NunMockFx(glow); OaDraw(glow);/' $M/KatanaMoves.cs > $S/KatanaMoves.cs
  sed 's/^\( *\)WpDraw(w, at, x, w.Px \/ mU);/\1NunMockSee(p, w, at, x); WpDraw(w, at, x, w.Px \/ mU);/' $M/WeaponBlender.cs > $S/WeaponBlender.cs
  sed '/void DrawNunIdle(Player p, float t)/{n;s/{/{ if (NunMockDraw(p, t)) return;/}' $R/Game/NunchakuLook.cs > $S/NunchakuLook.cs
  sed '/void DrawHammerFloor()/{n;s/{/{ NunMockFloor();/}' $R/Game/MeleeLooks.cs > $S/MeleeLooks.cs
  sed 's/float LiftOf(Enemy e) => /&NunLift(e, out float nl) ? nl : /' $R/Game/LaunchLook.cs > $S/LaunchLook.cs
  sed 's/if (StageClip(name)/if (NunMockClip(name, frame) || StageClip(name)/' ShotGpu.cs > $S/ShotGpu.cs
  for h in KatanaMoves:NunMockFx WeaponBlender:NunMockSee NunchakuLook:NunMockDraw MeleeLooks:NunMockFloor LaunchLook:NunLift ShotGpu:NunMockClip; do grep -q "${h#*:}" "$S/${h%%:*}.cs" || { echo "the game's code has moved: no place for the hook $h"; exit 1; }; done
  mcs -langversion:7.2 -nowarn:414,168,1717,169,649,219,618 -out:out/nunmock.exe Stubs.cs $(ls Shot*.cs | grep -v '^ShotGpu.cs$') $R/Core/*.cs $(ls $R/Game/**/*.cs | grep -v '/KatanaMoves.cs$\|/WeaponBlender.cs$\|/NunchakuLook.cs$\|/MeleeLooks.cs$\|/LaunchLook.cs$') $S/*.cs > $S/log 2>&1 || { grep error $S/log | head -30; exit 1; }
fi
[ $# -gt 0 ] || exit 0; cd out; names=()
for s in "$@"; do n="nu-${s%%=*}"; names+=("$n"); rm -f "$n"-[0-9]*.gpu; v="${s#*=}"; t="${v#*,}"; [ "$t" = "$v" ] && t=0; echo "$n ${v%%,*} $t"; done | xargs -P "${JOBS:-4}" -L1 sh -c 'NUNCLIP="$2,'"$how"',$3" mono "$0" "$1" 3 0.5 1 hud > /dev/null 2> "$1.log"' nunmock.exe
for s in "$@"; do names+=("nu-${s%%=*}"); done
python3 ../katana.py "${CROP:-1080x560}" "${names[@]}"
