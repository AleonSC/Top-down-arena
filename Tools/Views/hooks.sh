#!/bin/bash
# Lists every line outside Assets/Scripts/Game/Views/ that uses a name from it (Docs/Views.md): the seam's View* hooks,
# the projection's Pv* and first person's Fpv*. Retiring a view = deleting its folder, its ViewMode value and cases, and
# the lines this lists for it.  Usage: Tools/Views/hooks.sh [Pv|Fpv|View]   (default: all; the prefix, any case)
cd "$(dirname "$0")/../.." || exit 1
pre=${1:-'View|Pv|Fpv'}
names=$(grep -rhoE "\\b($pre|$(echo "$pre" | tr 'A-Z' 'a-z'))[A-Z][A-Za-z0-9]*\\b" --include=*.cs Assets/Scripts/Game/Views | sort -u | paste -sd'|')
grep -rnE "\\b($names)\\b" --include=*.cs Assets/Scripts/Game Tools/Preview | grep -v '^Assets/Scripts/Game/Views/' | cut -c1-200
