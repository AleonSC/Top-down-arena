#!/bin/bash
# A contact sheet of cell drafts (Docs/CellDesigner.md step 4): every draft in a text file drawn by the Cell Editor's own canvas
# code, problems ringed, to Tools/Preview/out/<name>.png.
#   Tools/CellEdits/sheet.sh Docs/CellDrafts/examples.txt [out-name]
set -e
[ -f "$1" ] || { echo "usage: $0 <drafts file> [out-name]"; exit 1; }
file="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
name="${2:-$(basename "$1" .txt)-sheet}"
cd "$(dirname "$0")/../.."
DRAFTS="$file" Tools/Preview/shot.sh "$name" drafts
