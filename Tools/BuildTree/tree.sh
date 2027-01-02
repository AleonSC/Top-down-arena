#!/bin/bash
# Builds the Arena build tree page from the game's code, to out/site (README.md). Needs mono; the page check needs node and Playwright (skipped without).
set -e
cd "$(dirname "$0")"
mkdir -p out
mcs -langversion:7.2 -nowarn:414,169,649,219,618,67 -out:out/dump.exe Dump.cs -recurse:'../../Assets/Scripts/Core/*.cs' >/dev/null
mono out/dump.exe out/raw.json
python3 build.py
if node -e "require('playwright')" 2>/dev/null; then node check.js; else echo "Page check skipped: no Playwright"; fi
