#!/bin/bash
# Writes out/cards.json, every upgrade card (Dump.cs), for build.py's check and sheets. Needs mono.
set -e
cd "$(dirname "$0")"
mkdir -p out
mcs -langversion:7.2 -nowarn:414,169,649,219,618,67 -out:out/dump.exe Dump.cs -recurse:'../../Assets/Scripts/Core/*.cs' >/dev/null
mono out/dump.exe out/cards.json
