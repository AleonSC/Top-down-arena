#!/usr/bin/env python3
"""Checks that every model of the 3D view goes through the kit (Views/Models/Sculpt.cs: MsBegin ... MsEnd), so the graphics card poses and lights
it without a line of its own (Docs/ViewGpu.md step 2). Usage: Tools/Models/check.py (exit 1 on a problem; CI runs it)."""
import os, re, sys

root = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Scripts", "Game"))

# what only the kit's own files may touch, and what to do instead
KIT = {"Solids.cs", "Sculpt.cs", "BlenderModel.cs", "FigureMesh.cs", "GpuModels.cs"}
RULES = [
    (r"\bM3Flush\(", {"Solids.cs",
                      # first person (retired) and what it shares with the 3D view's kit
                      "EnemyModels.cs", "OfficerModels.cs", "WardenModel.cs", "PropModels.cs", "TurretModels.cs", "Soldier3D.cs", "Engineer3D.cs", "ClassFigure.cs", "Holo3D.cs",
                      # plain blocks, part of the wall
                      "MysteryDoorModel.cs"},
     "build the model between MsBegin and MsEnd (MsBlob, MsLimb, MsBox, BmDraw, FigureDraw, ...), not M3Begin and M3Flush"),
    (r"\b(m3W|m3Vc|m3Faces|m3Solids|msInk|bmTri|bmDeep)\s*(\.\s*Add\b|\[[^\]]*\]\s*=[^=])", KIT,
     "hand the shape to the kit (MsSkin, MsFlat, MsSheet, BmDraw, FigureDraw), not triangles of its own"),
    (r"\bGraphics\.Draw\w*\(|\bnew Mesh\b|\bGl\.NewMesh\(", {"GpuModels.cs", "GpuSolids.cs", "ProjectionGpu.cs"},
     "let the kit send meshes to the graphics card (GpuModels.cs)"),
]

bad = 0
for folder, _, files in os.walk(os.path.join(root, "Views")):
    for name in sorted(files):
        if not name.endswith(".cs") or "FirstPerson" in folder:
            continue
        for no, line in enumerate(open(os.path.join(folder, name), encoding="utf-8"), 1):
            code = line.split("//")[0]
            for pattern, may, instead in RULES:
                if name not in may and re.search(pattern, code):
                    print("%s:%d: %s\n    %s" % (os.path.relpath(os.path.join(folder, name), os.path.join(root, "..", "..", "..")), no, instead, line.strip()[:140]))
                    bad += 1
if bad:
    sys.exit("%d place(s) draw a model around the kit: the graphics card can't pose it (Docs/ViewGpu.md)" % bad)
print("OK: every 3D model goes through the kit")
