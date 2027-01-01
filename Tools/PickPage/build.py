#!/usr/bin/env python3
"""Builds a pick page from a spec: cards with clips or stills (pick one, add any, or compare) and chain builders that
play a chain move after move while moves are added, replaced and reordered. Picks and notes are kept in the page's db.
Usage: Tools/PickPage/build.py <spec.json> [<out-dir>]    (out-dir: Tools/PickPage/out/<spec name>)
Writes the page and its media to <out-dir>, and <out-dir>.files.json: the `files` list for publish_files. The spec's
fields, publishing and reading the picks back: Tools/PickPage/README.md."""
import html, json, os, re, shutil, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
VIDEO, STILL = (".mp4", ".webm"), (".png", ".jpg", ".jpeg")
ID = re.compile(r"^[A-Za-z0-9][A-Za-z0-9_-]{0,40}$")
CARD_KEYS = {"id", "name", "what", "chips", "file", "trim", "still", "replaces", "new"}
MAX_FILES, MAX_FILE, MAX_CALL = 256, 32 << 20, 64 << 20  # publish_files' limits


def problems(spec, base):
    """Everything wrong with the spec, as lines."""
    out, seen = [], set()
    if not spec.get("title"):
        out.append("no title")
    if not spec.get("sections") and not spec.get("chains"):
        out.append("no sections and no chains")

    def card(c, where):
        i = c.get("id", "")
        if not ID.match(i) or i.startswith("chain-"):
            out.append(f"{where}: bad id {i!r} (letters, digits, - and _; not starting chain-)")
        elif i in seen:
            out.append(f"{where}: id {i!r} used twice")
        seen.add(i)
        if not c.get("name"):
            out.append(f"{i}: no name")
        for k in c.keys() - CARD_KEYS:
            out.append(f"{i}: unknown field {k!r}")
        f = c.get("file", "")
        if os.path.splitext(f)[1].lower() not in VIDEO + STILL:
            out.append(f"{i}: file {f!r} is not one of {' '.join(VIDEO + STILL)}")
        elif not os.path.isfile(os.path.join(base, f)):
            out.append(f"{i}: no file {os.path.join(base, f)}")
        elif "trim" in c and os.path.splitext(f)[1].lower() in STILL:
            out.append(f"{i}: a still can't be trimmed")

    for ch in spec.get("chains", []):
        kinds = {os.path.splitext(m.get("file", ""))[1].lower() for m in ch.get("moves", [])} & set(VIDEO)
        if len(kinds) > 1:
            out.append(f"chain {ch.get('id')}: its clips must be all .mp4 or all .webm, to play joined")
    for s in spec.get("sections", []):
        if not ID.match(s.get("id", "")):
            out.append(f"section {s.get('title')!r}: bad id")
        if s.get("pick") not in ("one", "any", "none"):
            out.append(f"section {s.get('id')}: pick must be one, any or none")
        for c in s.get("cards", []):
            card(c, f"section {s.get('id')}")
    chain_ids = set()
    for ch in spec.get("chains", []):
        cid = ch.get("id", "")
        if not ID.match(cid) or cid in chain_ids:
            out.append(f"chain {cid!r}: bad or repeated id")
        chain_ids.add(cid)
        moves = [m.get("id") for m in ch.get("moves", [])]
        for m in ch.get("moves", []):
            card(m, f"chain {cid}")
            if "replaces" in m and (m["replaces"] not in moves or m["replaces"] == m.get("id")):
                out.append(f"{m.get('id')}: replaces {m['replaces']!r}, which is not another move of chain {cid}")
        today = ch.get("today", [])
        if not today or len(today) > ch.get("max", 10):
            out.append(f"chain {cid}: today needs 1 to {ch.get('max', 10)} steps")
        for step in today:
            if step not in moves:
                out.append(f"chain {cid}: today has {step!r}, which is not one of its moves")
    parts = [x.get("id") for x in spec.get("sections", []) + spec.get("chains", [])]
    if "order" in spec and sorted(map(str, spec["order"])) != sorted(map(str, parts)):
        out.append(f"order must name every section and chain once: {' '.join(map(str, parts))}")
    return out


def ffmpeg(*args):
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", *args], check=True)


def seconds(path):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                       check=True, capture_output=True, text=True)
    return float(r.stdout.strip())


def stream(path, webm):
    """Rewrites a chain move's clip so the page can join it to the others; returns its media type."""
    tmp = path + ".part" + os.path.splitext(path)[1]
    ffmpeg("-i", path, "-map", "0:v:0", "-c", "copy",
           *([] if webm else ["-movflags", "frag_keyframe+empty_moov+default_base_moof+negative_cts_offsets"]), tmp)
    os.replace(tmp, path)
    if webm:
        r = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=codec_name",
                            "-of", "csv=p=0", path], check=True, capture_output=True, text=True)
        return f'video/webm; codecs="{r.stdout.strip()}"'
    with open(path, "rb") as f:
        data = f.read()
    at = data.find(b"avcC")
    if at < 0:
        sys.exit(f"{os.path.basename(path)}: a chain's .mp4 clip must be H.264")
    return f'video/mp4; codecs="avc1.{data[at + 5:at + 8].hex()}"'


def media(card, base, out, chain_ext=None):
    """Puts the card's media in the page as <id>.<ext> (a video also gets a poster, <id>.jpg); returns what the page needs.
    chain_ext: the container of the card's chain (a chain's still becomes a short clip in it)."""
    src = os.path.join(base, card["file"])
    ext = os.path.splitext(src)[1].lower()
    name = card["id"] + (".jpg" if ext == ".jpeg" else ext)
    dst = os.path.join(out, name)
    if "trim" in card:
        a, b = card["trim"]
        codec = ["-c:v", "libx264", "-crf", "19", "-movflags", "+faststart"] if ext == ".mp4" else ["-c:v", "libvpx-vp9"]
        ffmpeg("-i", src, "-ss", str(a), "-to", str(b), "-an", *codec, "-pix_fmt", "yuv420p", dst)
    else:
        shutil.copyfile(src, dst)
    if ext in STILL and not chain_ext:
        return {"src": name}, [name]
    if ext in STILL:  # a chain's still is shown for a moment, as a clip like the rest
        still, name = dst, card["id"] + chain_ext
        dst = os.path.join(out, name)
        codec = ["-c:v", "libvpx-vp9"] if chain_ext == ".webm" else ["-c:v", "libx264", "-crf", "19"]
        ffmpeg("-loop", "1", "-framerate", "30", "-t", "0.9", "-i", still, "-vf", "scale=trunc(iw/2)*2:trunc(ih/2)*2",
               *codec, "-pix_fmt", "yuv420p", dst)
        os.remove(still)
    poster = card["id"] + ".jpg"
    at = card.get("still", seconds(dst) * 0.45)  # (the first frame is every clip's idle pose: the middle tells them apart)
    ffmpeg("-ss", f"{at:.3f}", "-i", dst, "-frames:v", "1", "-q:v", "4", os.path.join(out, poster))
    made = {"src": name, "poster": poster}
    if chain_ext:
        made["type"] = stream(dst, chain_ext == ".webm")
    return made, [name, poster]


def build(spec_path, out):
    with open(spec_path, encoding="utf-8") as f:
        spec = json.load(f)
    base = os.path.join(os.path.dirname(os.path.abspath(spec_path)), spec.get("clips", "."))
    bad = problems(spec, base)
    if bad:
        sys.exit("Pick page not built:\n  " + "\n  ".join(bad))
    out = os.path.abspath(out)
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    files = ["index.html"]
    cards = [(c, None) for s in spec.get("sections", []) for c in s["cards"]]
    for ch in spec.get("chains", []):
        webm = [m["file"].lower().endswith(".webm") for m in ch["moves"] if os.path.splitext(m["file"])[1].lower() in VIDEO]
        cards += [(m, ".webm" if webm and all(webm) else ".mp4") for m in ch["moves"]]
    for c, chain_ext in cards:
        made, names = media(c, base, out, chain_ext)
        files += names
        for k in ("file", "trim", "still"):
            c.pop(k, None)
        c.update(made)
    spec.pop("clips", None)
    with open(os.path.join(HERE, "page.html"), encoding="utf-8") as f:
        page = f.read()
    search = spec.get("search") or f"{spec['title']}: watch each clip, pick the ones you want and leave notes."
    data = json.dumps(spec, ensure_ascii=False).replace("<", "\\u003c")
    fill = {"TITLE": html.escape(spec["title"]), "SEARCH": html.escape(search), "SPEC": data}
    page = re.sub(r"\{\{(TITLE|SEARCH|SPEC)\}\}", lambda m: fill[m.group(1)], page)
    with open(os.path.join(out, "index.html"), "w", encoding="utf-8") as f:
        f.write(page)
    sizes = {n: os.path.getsize(os.path.join(out, n)) for n in files}
    with open(out + ".files.json", "w", encoding="utf-8") as f:
        json.dump([{"as": n, "path": os.path.join(out, n)} for n in files], f)
    total = sum(sizes.values())
    print(f"Built {out}: {len(files)} files, {total / (1 << 20):.1f} MiB; publish_files list: {out}.files.json")
    if len(files) > MAX_FILES or total > MAX_CALL:
        print(f"NOTE: more than one publish_files call ({MAX_FILES} files, {MAX_CALL >> 20} MiB a call): publish, then republish the rest.")
    for n, size in sizes.items():
        if size > MAX_FILE:
            sys.exit(f"{n} is over {MAX_FILE >> 20} MiB: publish_files refuses it (trim it)")


if __name__ == "__main__":
    if len(sys.argv) not in (2, 3):
        sys.exit(__doc__)
    spec_file = sys.argv[1]
    build(spec_file, sys.argv[2] if len(sys.argv) == 3 else os.path.join(HERE, "out", os.path.splitext(os.path.basename(spec_file))[0]))
