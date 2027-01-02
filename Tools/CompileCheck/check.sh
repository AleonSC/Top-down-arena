#!/bin/bash
shopt -s globstar  # (Game/**/*.cs: the views live in Game/Views/<view>/)
# Fast compile check of the game scripts without Unity. The Unity APIs come from the preview's stubs
# (Tools/Preview/Stubs.cs, shared with RenderCheck and SoundCheck): when the game starts using a Unity member they lack, add it there.
# check.sh -w also lists the warnings that are normally hidden (unused locals and fields, never-assigned fields).
# check.sh -W fails on any warning (CI runs it: the game compiles with none; a field only Tools/Preview sets
# gets `#pragma warning disable 0649` around it).
# check.sh -r compiles with Roslyn, the compiler Unity uses, instead of mono's older mcs, which misses some errors
# (CI runs it: about 40 s, and mono-devel must be installed). It downloads Roslyn from NuGet the first time.
cd "$(dirname "$0")/../.."
if ! command -v mcs >/dev/null 2>&1; then
    echo "FAILED: mcs (mono) isn't installed, so nothing was checked. See HANDOFF.md section 3 to install it."
    exit 2
fi
sources=(Tools/Preview/Stubs.cs Assets/Scripts/Core/**/*.cs Assets/Scripts/Game/**/*.cs Assets/Editor/*.cs)
if [ "$1" = "-r" ]; then
    lib=/usr/lib/mono/4.5
    if [ ! -f "$lib/Facades/netstandard.dll" ]; then
        echo "FAILED: Roslyn needs mono-devel, so nothing was checked: apt-get install -y mono-devel"
        exit 2
    fi
    version=4.8.0
    sha=37333f4f1e2ce55e621355d6da651dc23d4cb5f94a8f76b9478816e87f110ad9
    dir="${ROSLYN_DIR:-$HOME/.cache/arena-roslyn}"
    zip="$dir/$version.nupkg"
    mkdir -p "$dir"
    if ! echo "$sha  $zip" | sha256sum -c --status 2>/dev/null; then
        pkg=microsoft.net.compilers.toolset
        curl -sSfL --retry 4 -o "$zip" "https://api.nuget.org/v3-flatcontainer/$pkg/$version/$pkg.$version.nupkg" \
            && echo "$sha  $zip" | sha256sum -c --status \
            || { rm -f "$zip"; echo "FAILED: couldn't download Roslyn $version (or its checksum is wrong), so nothing was checked"; exit 2; }
    fi
    tmp=$(mktemp -d)
    trap 'rm -rf "$tmp"' EXIT
    unzip -q "$zip" 'tasks/net472/*' -d "$tmp" || { echo "FAILED: couldn't unpack Roslyn, so nothing was checked"; exit 2; }
    # (C# 9 is Unity 6's version. Warnings are left to -W: Roslyn's set differs from mcs's.)
    out=$(mono "$tmp/tasks/net472/csc.exe" -nologo -noconfig -langversion:9 -warn:0 -target:library -out:"$tmp/arena-check.dll" \
        -nostdlib -r:$lib/mscorlib.dll -r:$lib/System.dll -r:$lib/System.Core.dll "${sources[@]}" 2>&1)
    status=$?
    errors=$(echo "$out" | grep -E "error CS[0-9]+")
    if [ $status -ne 0 ] || [ -n "$errors" ]; then echo "${errors:-$out}"; exit 1; fi
    echo "OK: compiles with Roslyn"
    exit 0
fi
nowarn="-nowarn:414,169,649,219"
[ "$1" = "-w" ] || [ "$1" = "-W" ] && nowarn=""
tmp=$(mktemp -d)  # (its own output: two checks at once don't overwrite each other)
trap 'rm -rf "$tmp"' EXIT
out=$(mcs -langversion:7.2 $nowarn -target:library -out:"$tmp/arena-check.dll" "${sources[@]}" 2>&1)
status=$?
errors=$(echo "$out" | grep -E "error CS[0-9]+")  # (a compiler error, not any line that happens to contain "error")
[ "$1" = "-w" ] && echo "$out" | grep -E "warning CS[0-9]+"
warnings=$(echo "$out" | grep -E "warning CS[0-9]+")
if [ $status -ne 0 ] || [ -n "$errors" ]; then echo "${errors:-$out}"; exit 1; fi
if [ "$1" = "-W" ] && [ -n "$warnings" ]; then echo "$warnings"; echo "FAILED: $(echo "$warnings" | wc -l) warning(s); the game compiles with none"; exit 1; fi
[ "$1" = "-W" ] && echo "OK: compiles, no warnings" || echo "OK: compiles"
