#!/usr/bin/env python3
"""The code map board's data (the board itself is a published page; https://claude.ai/artifact/JRaz16RYqk9LKsiVg5LyoT; its saved edits are its db doc board/state).

  Tools/CodeMap/board.py seed [out.json]   every source file under Assets/Scripts with its CODEMAP group, its
                                           CODEMAP line (else its first /// comment), a one-line summary of it
                                           and the types it declares (default Tools/CodeMap/out/board.json)
  Tools/CodeMap/board.py plan state.json   the owner's edits (the board's saved state) as a Markdown plan, checked
                                           against the code as it is now

The board stores only edits on top of the seed, so a fresh seed never loses them:
  groupsAdded [{id, name}]   groupNames {gid: name}      fileGroup {path: gid}      newFiles {path: gid}
  typeMoves {"path#Type": path}   marks {path or "path#Type": "split"|"delete"}   renames {path: name}
  links [{a, b, k}] (a, b: a path or "group:gid"; k: uses | must-not-use | merge-into)   notes {path, "path#Type" or "group:gid": text}
"""
import glob, json, os, re, subprocess, sys

root = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
src = os.path.join(root, "Assets", "Scripts")

DECL = re.compile(r"^(\s*)(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|"
                  r"readonly|ref|unsafe|new|file)\s+)*(class|struct|enum|interface|record)\s+(\w+)")
KIND = {"class": "c", "struct": "s", "enum": "e", "interface": "i", "record": "r"}


CORE = {f: os.path.join(d, f) for d, _, names in os.walk(os.path.join(src, "Core")) for f in names}  # (its folders too; no two share a name)


def resolve(name):
    for p in (os.path.join(src, name), CORE.get(name[len("Core/"):] if name.startswith("Core/") else name, ""), os.path.join(src, "Game", name)):
        if os.path.isfile(p):
            return os.path.relpath(os.path.normpath(p), src)
    return None


def codemap():
    """The code map's groups (Docs/CodeMap/*.md) and, per file, (group index, its line's text) from the first line it heads (else names it)."""
    lines = []
    for path in sorted(glob.glob(os.path.join(root, "Docs", "CodeMap", "*.md"))):
        part = open(path, encoding="utf-8").read().splitlines()
        lines += ["#" + part[0]] + part[1:]  # a part's title is its group
    groups, lead, named = [], {}, {}
    for no, line in enumerate(lines):
        if line.startswith("## "):
            if line.startswith("## Where to look"):
                break
            groups.append(line[3:].strip())
            continue
        if not line.lstrip().startswith("- ") or not groups:
            continue
        k = no + 1
        while k < len(lines) and lines[k].startswith("  ") and not lines[k].lstrip().startswith("- "):
            line += " " + lines[k].strip()
            k += 1
        hits = list(re.finditer(r"`((?:(?:Core|Game)/(?:\w+/)*)?[\w.]+\.cs)`", line))
        colon = line.find(":", hits[0].end()) if hits else -1
        desc = line[colon + 1:].strip() if colon >= 0 else line[2:].strip()
        heads = line.startswith("- `") and hits and hits[0].start() == 2
        for i, m in enumerate(hits):
            p = resolve(m.group(1))
            if not p:
                continue
            if heads and (colon < 0 or m.start() < colon):
                lead.setdefault(p, (len(groups) - 1, desc))
            else:
                named.setdefault(p, (len(groups) - 1, ""))
    return groups, lead, named


def types_of(path):
    """The types a file declares: [name, kind letter, partial 0/1, parent or ""] (nesting by indentation)."""
    out, stack = [], []
    text = open(path, encoding="utf-8", errors="replace").read()
    text = re.sub(r"/\*.*?\*/", lambda m: "\n" * m.group(0).count("\n"), text, flags=re.S)
    for line in text.splitlines():
        m = DECL.match(line.split("//")[0])
        if not m:
            continue
        ind = len(m.group(1).expandtabs(4))
        while stack and stack[-1][0] >= ind:
            stack.pop()
        out.append([m.group(3), KIND[m.group(2)], 1 if re.search(r"\bpartial\b", line[:m.end()]) else 0,
                    stack[-1][1] if stack else ""])
        stack.append((ind, m.group(3)))
    return out


def doc_comment(path):
    """The file's first /// comment block (XML tags dropped), for files with no CODEMAP line of their own."""
    run = []
    for line in open(path, encoding="utf-8", errors="replace"):
        t = line.strip()
        if t.startswith("///"):
            run.append(t[3:].strip())
        elif run:
            break
    return re.sub(r"\s+", " ", re.sub(r"<[^>]+>", "", " ".join(run))).strip()


def short(d):
    """A one-line summary of a description: no code ticks, no (asides), the first clause, about 110 characters."""
    d = d.replace("`", "").replace("**", "")
    prev = None
    while prev != d:
        prev, d = d, re.sub(r"\s*\([^()]*\)", "", d)
    d = re.sub(r"\s+([:;,.])", r"\1", re.sub(r"\s+", " ", d)).strip()
    d = re.split(r";\s|\.\s", d)[0].rstrip(":,. ")
    if len(d) > 110:
        d = d[:110].rsplit(" ", 1)[0].rstrip(":,;") + "…"
    return d[:1].upper() + d[1:]


def seed(out):
    groups, lead, named = codemap()
    files = []
    for dirpath, _, names in sorted(os.walk(src)):
        for f in sorted(names):
            if not f.endswith(".cs"):
                continue
            full = os.path.join(dirpath, f)
            p = os.path.relpath(full, src)
            g, d = lead.get(p) or named.get(p) or (-1, "")
            d = d or doc_comment(full)
            files.append({"p": p, "g": g, "d": d[:400], "s": short(d), "n": sum(1 for _ in open(full, encoding="utf-8", errors="replace")),
                          "t": types_of(full)})
    if any(f["g"] < 0 for f in files):
        groups.append("Not in CODEMAP")
        for f in files:
            if f["g"] < 0:
                f["g"] = len(groups) - 1
    try:
        rev = subprocess.run(["git", "-C", root, "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip()
    except OSError:
        rev = ""
    data = {"rev": rev, "groups": [{"id": f"g{i}", "name": n} for i, n in enumerate(groups)], "files": files}
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    with open(out, "w", encoding="utf-8") as fh:
        json.dump(data, fh, separators=(",", ":"))
    print(f"board seed: {len(files)} files, {sum(len(f['t']) for f in files)} types, {len(groups)} groups -> {os.path.relpath(out)}")


def plan(state_path):
    seedfile = os.path.join(root, "Tools", "CodeMap", "out", "board.json")
    if not os.path.isfile(seedfile):
        seed(seedfile)
    s = json.load(open(seedfile, encoding="utf-8"))
    st = json.load(open(state_path, encoding="utf-8"))
    st = st.get("state", st)
    names = {g["id"]: g["name"] for g in s["groups"]}
    names.update({g["id"]: g["name"] for g in st.get("groupsAdded", [])})
    names.update(st.get("groupNames", {}))
    home = {f["p"]: f["g"] for f in s["files"]}
    known = set(home) | set(st.get("newFiles", {}))
    types = {f"{f['p']}#{t[0]}" for f in s["files"] for t in f["t"]}

    def gone(key):
        if key.startswith("group:"):
            return "" if key[6:] in names else " **(no such group)**"
        return "" if key.split("#")[0] in known and ("#" not in key or key in types) else " **(not in the code now)**"

    out = ["# Code map board: plan", ""]

    def section(title, rows):
        if rows:
            out.extend([f"## {title}", *rows, ""])

    section("Groups", [f"- New group **{g['name']}**" for g in st.get("groupsAdded", [])] +
            [f"- Rename **{dict((g['id'], g['name']) for g in s['groups']).get(k, k)}** to **{v}**"
             for k, v in st.get("groupNames", {}).items() if k in {g['id'] for g in s['groups']}])
    section("New files", [f"- `{p}` in **{names.get(g, g)}**" for p, g in st.get("newFiles", {}).items()])
    section("Files moved to another group", [f"- `{p}`: {names.get(f'g{home.get(p, -1)}', '?')} -> **{names.get(g, g)}**{gone(p)}"
                                             for p, g in st.get("fileGroup", {}).items() if f"g{home.get(p, -1)}" != g])
    section("Files renamed", [f"- `{p}` -> `{n}`{gone(p)}" for p, n in st.get("renames", {}).items()])
    section("Types moved to another file", [f"- `{k.split('#')[1]}` from `{k.split('#')[0]}` -> `{v}`{gone(k)}"
                                            for k, v in st.get("typeMoves", {}).items()])
    section("Marked", [f"- {m.upper()}: `{k}`{gone(k)}" for k, m in st.get("marks", {}).items()])
    def show(k):
        return f"group **{names.get(k[6:], k[6:])}**" if k.startswith("group:") else f"`{k}`"

    section("Links", [f"- {show(l['a'])} **{l['k']}** {show(l['b'])}{gone(l['a'])}{gone(l['b'])}" for l in st.get("links", [])])
    section("Notes", [f"- {show(k)}: {v}" for k, v in st.get("notes", {}).items() if v.strip()])
    if len(out) == 2:
        out.append("No edits yet.")
    print("\n".join(out))


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] == ["seed"]:
        seed(a[1] if len(a) > 1 else os.path.join(root, "Tools", "CodeMap", "out", "board.json"))
    elif a[:1] == ["plan"] and len(a) == 2:
        plan(a[1])
    else:
        print(__doc__)
        sys.exit(2)
