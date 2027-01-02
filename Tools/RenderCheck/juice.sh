#!/bin/bash
shopt -s globstar  # (Game/**/*.cs: the views live in Game/Views/<view>/)
# Usage: Tools/RenderCheck/juice.sh   Checks the visual effects (Game/Juice.cs) frame by frame, without Unity. Needs mono.
#        Tools/RenderCheck/juice.sh robes   only whether the robed players' legs stay in their robes (RobeCheck.cs), a line a figure
#        Tools/RenderCheck/juice.sh held    only whether what players hold is sorted with their bodies on the graphics card (HeldCheck.cs)
set -e
cd "$(dirname "$0")/../.."
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mcs -langversion:7.2 -nowarn:414,169,649,219,618 -out:"$tmp/j.exe" Tools/RenderCheck/JuiceCheck.cs Tools/RenderCheck/RobeCheck.cs Tools/RenderCheck/HeldCheck.cs Tools/Preview/Stubs.cs Assets/Scripts/Core/**/*.cs Assets/Scripts/Game/**/*.cs >/dev/null
mono "$tmp/j.exe" "$@"
