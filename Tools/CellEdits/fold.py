#!/usr/bin/env python3
"""Writes layouts edited in the game (F1 > LABS > CELL EDITOR) into the code: cell layouts (CellLayoutEdits.txt) into Core/CellLayouts.cs and hub
floor plans (HubLayoutEdits.txt) into Core/HubLayouts.Generated.cs, core floor plans (CoreLayoutEdits.txt) into Core/CoreLayouts.cs and
hand-made rooms (RoomDesigns.txt, the whole set) into Core/RoomDesigns.Generated.cs.

Each line of the file replaces the `new CellLayout { Name = "...", ... }` entry with that name. Folded lines are removed from
the file (the file is deleted when none is left). A hub line replaces the line of the same name in HubLayouts.Generated.cs.

Usage: python3 Tools/CellEdits/fold.py [--dry-run] [repo root]
"""
import os
import re
import sys

dry = '--dry-run' in sys.argv
args = [a for a in sys.argv[1:] if not a.startswith('--')]
root = args[0] if args else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
edits_path = os.path.join(root, 'CellLayoutEdits.txt')
code_path = os.path.join(root, 'Assets', 'Scripts', 'Core', 'CellLayouts.cs')


def points(text, n, fn):
    if not text:
        return 'new int[0][]'
    items = [tuple(int(v) for v in p.split(',')) for p in text.split(';')]
    return 'new[] { ' + ', '.join('%s(%s)' % (fn, ', '.join(str(v) for v in it)) for it in items) + ' }'


def set_traps(text):
    """Set traps (kind,x,y,w,h,phase;...) as Turret(x, y) / Spike(x, y, w, h, phase) / Slow(x, y, w, h)."""
    out = []
    for p in text.split(';'):
        v = [int(n) for n in p.split(',')]
        k, x, y, w, h, ph = v[:6]
        laser = 'Laser(%d, %d, %d, %d, %d)' % (x, y, w, h, ph) if len(v) < 8 or v[6] == 0 else 'Laser(%d, %d, %d, %d, %d, %d, %d)' % (x, y, w, h, ph, v[6], v[7])
        if k == 9:  # (a trap square with odds, CellLayout.TrapOdds)
            out.append('Odds(%d, %d, %d, %d, %d, %d, %d, %d)' % (x, y, w, h, ph, v[6], v[7], v[8] if len(v) > 8 else 0))
            continue
        out.append('Turret(%d, %d)' % (x, y) if k == 0 else 'Spike(%d, %d, %d, %d, %d)' % (x, y, w, h, ph) if k == 1
                   else 'Slow(%d, %d, %d, %d)' % (x, y, w, h) if k == 2 else laser)
    return 'new[] { ' + ', '.join(out) + ' }'


CHESTS = ['Upgrade', 'Gold', 'Vector', 'Relic', 'Piece', 'Buildable', 'Gadget', 'Generic']  # (ChestKind order, Props.cs)


def pits_of(text):
    """Pits (x,y,w,h or x,y,r;...) as W(...) boxes and C(...) round pits."""
    items = [[int(v) for v in p.split(',')] for p in text.split(';')]
    return 'new[] { ' + ', '.join(('C(%d, %d, %d)' if len(it) == 3 else 'W(%d, %d, %d, %d)') % tuple(it) for it in items) + ' }'


def entry(name, walls, sleepers, traps, loot, placed='', pits='', chest='', spawns='', chests='', tier='', made=''):
    more = ''
    if placed:
        more += ',\n                SetTraps = ' + set_traps(placed)
    if pits:
        more += ',\n                Pits = ' + pits_of(pits)
    if chest and int(chest) != 0:
        c = int(chest)
        more += ',\n                Chest = ' + ('CellLayout.ChestNever' if c < 0 else '(int)ChestKind.%s + 1' % CHESTS[c - 1])
    if spawns:
        items = []
        for p in spawns.split(';'):
            enemy, nums = p.split(':')
            x, y, n = (int(v) for v in nums.split(','))
            items.append('SBasic(%d, %d, %d)' % (x, y, n) if enemy == 'Basic' else 'S(EnemyType.%s, %d, %d, %d)' % (enemy, x, y, n))
        more += ',\n                Spawns = new[] { ' + ', '.join(items) + ' }'
    if chests:
        items = []
        for p in chests.split(';'):
            k, x, y = (int(v) for v in p.split(','))
            items.append('Ch(ChestKind.%s, %d, %d)' % (CHESTS[k - 1], x, y))
        more += ',\n                Chests = new[] { ' + ', '.join(items) + ' }'
    if tier and int(tier) != 0:
        more += ',\n                Tier = %d' % int(tier)
    if made == '1':
        more += ',\n                Made = true'
    return ('new CellLayout { Name = "%s",\n'
            '                Walls = %s,\n'
            '                Sleepers = %s,\n'
            '                Traps = %s,\n'
            '                Loot = %s%s }') % (name, points(walls, 4, 'W'), points(sleepers, 2, 'P'), points(traps, 3, 'T'), points(loot, 2, 'P'), more)


hub_path = os.path.join(root, 'HubLayoutEdits.txt')
hub_code = os.path.join(root, 'Assets', 'Scripts', 'Core', 'HubLayouts.Generated.cs')


def fold_hub():
    if not os.path.exists(hub_path):
        return
    text = open(hub_code).read()
    m = re.search(r'Data = "(.*)";', text)
    old = m.group(1).replace('\\t', '\t').replace('\\n', '\n') if m else ''
    lines = {}
    for ln in old.split('\n'):
        if ln:
            lines[ln.split('\t')[0]] = ln
    folded, keep = [], []
    for raw in open(hub_path).read().split('\n'):
        ln = raw.rstrip('\r')
        if not ln or ln.startswith('#!'):
            continue
        if len(ln.split('\t')) == 4:
            lines[ln.split('\t')[0]] = ln
            folded.append(ln.split('\t')[0])
        else:
            keep.append(ln)  # (a line it can't read stays in the edits file)
    data = ''.join(l + '\n' for l in (lines[k] for k in sorted(lines)))
    esc = data.replace('\t', '\\t').replace('\n', '\\n')
    print('Folded hub plans:', ', '.join(folded) if folded else 'nothing')
    if not dry:
        open(hub_code, 'w').write(text[:m.start(1)] + esc + text[m.end(1):])
        if keep:
            open(hub_path, 'w').write('\n'.join(keep) + '\n')
        else:
            os.remove(hub_path)



def unfold_core(name, items):
    W, H = 2400, 1200
    def flip(p, across_x):
        q = list(p)
        if across_x:
            q[1] = W - p[1] - p[3] if p[0] == 0 else W - p[1]
        else:
            q[2] = H - p[2] - p[4] if p[0] == 0 else H - p[2]
        return q
    out, seen = [], set()
    for p in items:
        both = flip(flip(p, True), False)
        for q in ([p, both] if name in ('Shattered Plaza', 'Trenches') else [p, flip(p, True), flip(p, False), both]):
            if tuple(q) not in seen:
                seen.add(tuple(q))
                out.append(q)
    return out


def fold_core():
    path = os.path.join(root, 'CoreLayoutEdits.txt')
    if not os.path.exists(path):
        return
    cpath = os.path.join(root, 'Assets', 'Scripts', 'Core', 'CoreLayouts.cs')
    code = open(cpath).read()
    keep, folded = [], []
    text = open(path).read()
    whole = '#! whole rooms' in text  # (a file from before Dec 2 holds quarters or halves: unfolded into whole rooms, as CoreLayouts.Unfold does)
    for raw in text.split('\n'):
        ln = raw.rstrip('\r')
        if not ln or ln.startswith('#!'):
            continue
        f = ln.split('\t')
        span = pieces_span(code, f[0]) if len(f) == 2 else None
        if not span:
            keep.append(ln)
            print('No core layout named', f[0], '(or its Pieces is not its last field)')
            continue
        items = [[int(v) for v in p.split(',')] for p in f[1].split(';') if p]
        if not whole:
            items = unfold_core(f[0], items)
        calls = ['P(%s)' % ', '.join(str(v) for v in p) for p in items]
        pieces = 'new[] { ' + ', '.join(calls) + ' }' if calls else 'new int[0][]'  # (`new[] { }` wouldn't compile)
        code = code[:span[0]] + pieces + ' ' + code[span[1]:]
        folded.append(f[0])
    print('Folded core plans:', ', '.join(folded) if folded else 'nothing')
    if not dry:
        open(cpath, 'w').write(code)
        if keep:
            open(path, 'w').write('\n'.join(keep) + '\n')
        else:
            os.remove(path)


def append_cell(code, f):
    """A new entry put last in CellLayouts.cs's `All` (LayoutFold.AppendCell); None if `All` isn't found."""
    a = code.find('CellLayout[] All =')
    o = code.find('{', a) if a >= 0 else -1
    end = block_end(code, o) if o >= 0 else -1
    if end < 0:
        return None
    close = end - 1
    line_start = code.rfind('\n', 0, close) + 1
    before = code.rfind('}', 0, line_start)
    if before < o:
        return None
    after = before + 1
    if after < len(code) and code[after] == ',':
        after += 1
    return code[:before + 1] + ',\n            ' + entry(*f) + ',' + code[after:]


def block_end(text, start):
    """Just past the } closing the { at start (an entry ends there whatever its last field is; LayoutFold.BlockEnd).
    Braces in comments, strings and char literals don't count."""
    depth, i = 0, start
    while i < len(text):
        c = text[i]
        if text.startswith('//', i):
            i = text.find('\n', i)
            if i < 0:
                return -1
        elif text.startswith('/*', i):
            i = text.find('*/', i + 2)
            if i < 0:
                return -1
            i += 1
        elif c in '"\'':
            j = i + 1
            while j < len(text) and text[j] not in (c, '\n'):
                j += 2 if text[j] == '\\' else 1
            if j >= len(text) or text[j] != c:
                return -1
            i = j
        elif c == '{':
            depth += 1
        elif c == '}':
            depth -= 1
            if depth == 0:
                return i + 1
        i += 1
    return -1


def pieces_span(code, name):
    """Where core plan name's Pieces value is (after 'Pieces = ' to its entry's closing brace), or None (LayoutFold.PiecesSpan)."""
    key = 'Name = "%s",' % name
    at = code.find(key)
    if at < 0 or code.find(key, at + 1) >= 0:
        return None
    open_ = code.rfind('{', 0, at)
    end = block_end(code, open_) if open_ >= 0 else -1
    if end < 0:
        return None
    p = code.find('Pieces = ', at, end)
    if p < 0:
        return None
    frm, to = p + len('Pieces = '), end - 1
    if re.search(r'[,{]\s*\w+ = ', code[frm:to]):
        return None
    return frm, to


FIELD = re.compile(r'^\s*(?:new CellLayout \{ )?(\w+) = ')


def with_comments(new, old):
    """new with the old entry's line comments put back after their fields (LayoutFold.WithComments)."""
    notes = {}
    for ln in old.split('\n'):
        m = re.match(r'^\s*(?:new CellLayout \{ )?(\w+) = .*?,(\s*//.*)$', ln)
        if m:
            notes[m.group(1)] = m.group(2)
    out = []
    for ln in new.split('\n'):
        m = FIELD.match(ln)
        if m and ln.endswith(',') and m.group(1) in notes:
            ln += notes[m.group(1)]
        out.append(ln)
    return '\n'.join(out)


room_path = os.path.join(root, 'RoomDesigns.txt')
room_code = os.path.join(root, 'Assets', 'Scripts', 'Core', 'RoomDesigns.Generated.cs')


def fold_rooms():
    """The hand-made rooms (RoomDesigns.txt holds the whole set) replace RoomDesigns.Generated.cs's Data (as LayoutFold.Rooms does)."""
    if not os.path.exists(room_path):
        return
    text = open(room_code).read()
    m = re.search(r'Data = "((?:[^"\\]|\\.)*)";', text)
    if not m:
        print('No Data in', room_code)
        return
    lines = [ln.rstrip('\r') for ln in open(room_path).read().split('\n')]
    lines = [ln for ln in lines if ln and not ln.startswith('#!')]
    data = ''.join(ln + '\n' for ln in lines)
    esc = data.replace('\\', '\\\\').replace('"', '\\"').replace('\t', '\\t').replace('\n', '\\n')
    names = [ln.split('\t')[1] for ln in lines if ln.startswith('room\t')]
    print('Folded rooms:', ', '.join(names) if names else 'nothing')
    if not dry:
        open(room_code, 'w').write(text[:m.start(1)] + esc + text[m.end(1):])
        os.remove(room_path)


fold_hub()
fold_core()
fold_rooms()
if not os.path.exists(edits_path):
    sys.exit(0)

code = open(code_path).read()
keep, folded = [], []
for raw in open(edits_path).read().split('\n'):
    line = raw.rstrip('\r')
    if not line or line.startswith('#!'):
        continue
    f = line.split('\t')
    if len(f) not in (5, 6, 7, 8, 9, 10, 11, 12):
        keep.append(line)
        continue
    at = code.find('new CellLayout { Name = "%s",' % f[0])
    end = block_end(code, at + len('new CellLayout ')) if at >= 0 else -1
    if end >= 0 and 'new CellLayout' in code[at + 1:end]:
        end = -1  # (the entry's end ran into the next one: leave the code alone)
    if end < 0 and at < 0 and len(f) == 12 and f[11] == '1':
        new = append_cell(code, f)  # (one of your cells: a new entry at the end of `All`)
        if new is not None:
            code = new
            folded.append(f[0])
            continue
    if end < 0:
        keep.append(line)
        print('No layout named', f[0])
        continue
    code = code[:at] + with_comments(entry(*f), code[at:end]) + code[end:]
    folded.append(f[0])

print('Folded:', ', '.join(folded) if folded else 'nothing')
if not dry:
    open(code_path, 'w').write(code)
    if keep:
        open(edits_path, 'w').write('\n'.join(keep) + '\n')
    else:
        os.remove(edits_path)
