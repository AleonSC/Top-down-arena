#!/usr/bin/env python3
"""Checks the code map (Docs/CodeMap/*.md) against the source: every file it names exists, no file has two lines, every
source file under Assets/Scripts/Core and Assets/Scripts/Game (subfolders too, e.g. Game/Views/) has a line, and the docs
every session reads stay short (MAX_DESC, MAX_KB). Usage: Tools/CodeMap/check.py (exit 1 on a problem)."""
import glob, os, re, sys
from collections import Counter

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
src = os.path.join(root, "Assets", "Scripts")
MAX_DESC = 200                                                       # characters after a line's file names
MAX_LINE = 340
MAX_KB = {"CODEMAP.md": 24, "README.md": 24, "CLAUDE.md": 10, "HANDOFF.md": 30}        # raise one only if the owner agrees

def read(rel):
    return open(os.path.join(root, rel), encoding="utf-8").read()

core = {}  # file name -> its paths, in any folder of Core
for dirpath, _, names in sorted(os.walk(os.path.join(src, "Core"))):
    for f in names:
        core.setdefault(f, []).append(os.path.normpath(os.path.join(dirpath, f)))

def resolve(name):
    """A backticked name in a file line: `X.cs` (or `Core/X.cs`) is in any folder of Core, else Game/X.cs; `Game/Views/A/X.cs` is explicit."""
    p = os.path.join(src, name)
    if os.path.isfile(p):
        return os.path.normpath(p)
    short = name[len("Core/"):] if name.startswith("Core/") else name
    if short in core:
        return core[short][0]
    p = os.path.join(src, "Game", name)
    return os.path.normpath(p) if os.path.isfile(p) else None

lead = Counter()
where = {}         # file -> the line numbers of its entries
lead = Counter()   # files that head a line (their own entry): the run of names the line starts with
listed = set()     # files named anywhere on a line
missing = set()
joiner = re.compile(r"^[\s,]*(?:and|&)?[\s,]*(?:\((?:Core|Game)\))?[\s,]*(?:and|&)?[\s,]*$")
long = []
for path in sorted(glob.glob(os.path.join(root, "Docs", "CodeMap", "*.md"))):
    part = os.path.basename(path)
    lines = open(path, encoding="utf-8").read().splitlines()
    for no, line in enumerate(lines, 1):
        if not line.lstrip().startswith("- "):
            continue
        k = no
        while k < len(lines) and lines[k].startswith("  ") and not lines[k].lstrip().startswith("- "):
            line += " " + lines[k].strip()  # an entry's wrapped lines
            k += 1
        hits = list(re.finditer(r"`((?:(?:Core|Game)/(?:\w+/)*)?[\w.]+\.cs)`", line))
        for m in hits:
            p = resolve(m.group(1))
            if p:
                listed.add(p)
        run = []
        if line.startswith("- `") and hits and hits[0].start() == 2:  # an entry: "- `A.cs`, `Game/B.cs`: what they hold" (other lines only mention files)
            for i, m in enumerate(hits):
                if i > 0 and not joiner.match(line[hits[i - 1].end():m.start()]):
                    break
                run.append(m)
            if not run or not re.match(r"\s*(\([^)]*\))?\s*:", line[run[-1].end():]):
                run = []
            run = [m.group(1) for m in run]
        for n in run:
            p = resolve(n)
            if p is None:
                missing.add(n)
            else:
                lead[p] += 1
                where.setdefault(p, []).append(f"{part}:{no}")
        m = re.search(r"[`)]\s*: ", line) if line.startswith("- `") else None
        d = line[m.end() if m else 2:].strip()
        if len(d) > MAX_DESC:
            long.append(f"{part}:{no}: description of {len(d)} characters, at most {MAX_DESC}: say what the file is for, drop the rest")
        elif len(line) > MAX_LINE:
            long.append(f"{part}:{no}: {len(line)} characters with its file names, at most {MAX_LINE}: split it or drop the asides")

problems = long
for no, line in enumerate(read("CODEMAP.md").splitlines(), 1):
    if re.match(r"- `[\w./]+\.cs`", line):
        problems.append(f"CODEMAP.md:{no}: a file's line goes in its part, Docs/CodeMap/<part>.md")
for name, kb in MAX_KB.items():
    size = len(read(name).encode("utf-8"))
    if size > kb * 1024:
        problems.append(f"{name} is {size / 1024:.1f} KB, at most {kb}: every session pays for it, so shorten it")
problems += [f"two Core files share a name (a name finds one file): {', '.join(os.path.relpath(p, src) for p in ps)}" for f, ps in sorted(core.items()) if len(ps) > 1]
problems += [f"names a file that doesn't exist: {n}" for n in sorted(missing)]
problems += [f"listed {c} times ({', '.join(where[p])}): {os.path.relpath(p, src)}" for p, c in sorted(lead.items()) if c > 1]
for d in ("Core", "Game"):
    for dirpath, _, names in sorted(os.walk(os.path.join(src, d))):
        for f in sorted(names):
            p = os.path.normpath(os.path.join(dirpath, f))
            if f.endswith(".cs") and p not in listed:
                problems.append(f"no line: {os.path.relpath(p, src)}")
for p in problems:
    print("code map: " + p)
print("code map: OK" if not problems else f"code map: {len(problems)} problem(s)")
sys.exit(1 if problems else 0)
