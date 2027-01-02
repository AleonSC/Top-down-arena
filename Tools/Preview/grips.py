# ShotGrip.cs's recordings: how much of each fist is buried in what it holds, and how much of the weapon is in the body. grips.py <file.grip> ... -> a line each (grips.sh)
#   fistR, fistL   % of the fist's outside that is inside the weapon, a typical frame and the worst; gripR, gripL: how thick what it holds is there (radius; the plain fist is made for 1.1)
#   twice          frames in which the fists are drawn a second time, over the weapon (ClassFigure.cs PvFigureFists)
#   head, body, arm  % of the weapon's surface inside them, a typical frame and the worst (and when)
import struct, sys
import numpy as np

class R:
    def __init__(s, b): s.b = b; s.i = 0
    def u(s, f):
        v = struct.unpack_from('<' + f, s.b, s.i); s.i += struct.calcsize('<' + f); return v if len(v) > 1 else v[0]
    def a(s, n, t='<f4'):
        v = np.frombuffer(s.b, t, n, s.i); s.i += n * 4; return v
    def name(s):
        n = k = 0
        while True:
            c = s.b[s.i]; s.i += 1; n |= (c & 127) << k; k += 7
            if c < 128: break
        v = s.b[s.i:s.i + n].decode(); s.i += n; return v

def inside(p, v, t):
    """Whether each point is inside the closed shapes of v, t (how often they wind round it)."""
    out = np.zeros(len(p), bool)
    if not len(t) or not len(p): return out
    near = np.all((p > v.min(0)) & (p < v.max(0)), 1); idx = np.nonzero(near)[0]; tri = v[t]
    for k in range(0, len(idx), 64):
        q = idx[k:k + 64]; d = tri[None] - p[q][:, None, None]; l = np.linalg.norm(d, axis=3); a, b, c = d[:, :, 0], d[:, :, 1], d[:, :, 2]
        num = np.einsum('ijk,ijk->ij', a, np.cross(b, c)); den = l.prod(2) + (a * b).sum(2) * l[:, :, 2] + (b * c).sum(2) * l[:, :, 0] + (c * a).sum(2) * l[:, :, 1]
        out[q] = np.abs(2 * np.arctan2(num, den).sum(1)) > 2 * np.pi
    return out

def spread(v, t, n, rng):
    tri = v[t]; w = np.linalg.norm(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]), axis=1)
    if w.sum() <= 0: return np.zeros((0, 3))
    k = rng.choice(len(t), n, p=w / w.sum()); a = np.sqrt(rng.random(n))[:, None]; b = rng.random(n)[:, None]
    return tri[k, 0] * (1 - a) + tri[k, 1] * a * (1 - b) + tri[k, 2] * a * b

def thick(f, arms):
    """How far out the weapon's surface is round the middle of a fist (units of the fist's model), in the middle of its directions."""
    o, x, y, z = f; m = np.linalg.inv(np.array([x, y, z]).T); best = 0
    for v, t in arms:
        q = (v - o) @ m.T; tri = q[t]; r = []
        for a in np.linspace(0, 2 * np.pi, 16, endpoint=False):
            for h in (-1.2, 1.2):
                d = np.array([np.cos(a), np.sin(a), 0]); e1 = tri[:, 1] - tri[:, 0]; e2 = tri[:, 2] - tri[:, 0]; pv = np.cross(d, e2); det = (e1 * pv).sum(1); ok = np.abs(det) > 1e-9; inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
                s = np.array([0, 0, h]) - tri[:, 0]; u = (s * pv).sum(1) * inv; w = np.cross(s, e1); vv = (w @ d) * inv; far = (e2 * w).sum(1) * inv
                hit = far[ok & (u >= 0) & (vv >= 0) & (u + vv <= 1) & (far > 0)]; r.append(hit.min() if len(hit) else 0)
        best = max(best, float(np.median(r)))
    return best

def read(path):
    b = R(open(path, 'rb').read()); meshes = {}
    while b.i < len(b.b):
        t, n = b.u('fi'); parts = []
        for _ in range(n):
            id, new = b.u('i?')
            if new:
                name = b.name(); v = b.a(b.u('i') * 3).reshape(-1, 3).astype(float); tr = b.a(b.u('i'), '<i4').reshape(-1, 3); meshes[id] = (name, v, tr)
            held, bent = b.u('??'); f = b.a(12).reshape(4, 3).astype(float); name, v, tr = meshes[id]
            parts.append((name.split('.', 1)[1], name.startswith('Weapons'), held, f, b.a(len(v) * 3).reshape(-1, 3).astype(float) if bent else f[0] + v @ f[1:], tr, v))
        yield t, parts

def look(path):
    rng = np.random.default_rng(1); rows = {k: [] for k in ('fistR', 'fistL', 'gripR', 'gripL', 'head', 'body', 'arm')}; twice = 0; names = set()
    for t, parts in read(path):
        arms = [(v, tr) for n, w, held, f, v, tr, m in parts if w and held]; names |= {n for n, w, held, *_ in parts if w and held}
        fists = [(i, p) for i, p in enumerate(parts) if p[0] == 'fist']; over = [p for i, p in fists if i == 0 or parts[i - 1][0] != 'arm']; twice += bool(over) and bool(arms)
        if not arms: continue
        for _, (n, w, held, f, v, tr, m) in [q for q in fists if not any(q[1] is o for o in over)][-2:]:
            outer = v[np.hypot(m[:, 0], m[:, 1]) > 2.1][::3]; side = 'R' if np.linalg.det(f[1:]) > 0 else 'L'; r = thick(f, arms)
            if r > 0: rows['fist' + side].append((100 * np.mean(np.any([inside(outer, *a) for a in arms], 0)), t)); rows['grip' + side].append((r, t))
        s = np.concatenate([spread(v, tr, 160, rng) for v, tr in arms])
        for k, of in (('head', ('head',)), ('body', ('body', 'gear', 'skirt')), ('arm', ('arm',))):
            rows[k].append((100 * np.mean(np.any([inside(s, v, tr) for n, w, held, f, v, tr, m in parts if not w and n.startswith(of) and not n.startswith('headT')] or [np.zeros(len(s), bool)], 0)), t))
    out = []
    for k, r in rows.items():
        if not r: out.append('%s    -    ' % k); continue
        a = np.array(r); out.append('%s %4.1f %4.1f' % (k, np.median(a[:, 0]), a[:, 0].max()) + ('@%.1f' % a[a[:, 0].argmax(), 1] if k in ('head', 'body', 'arm') else ''))
    return '%-28s %s  twice %d  %s' % (path.split('/')[-1][:-5], '  '.join(out), twice, ','.join(sorted(names))[:60])

if __name__ == '__main__':
    import multiprocessing as mp, os
    with mp.Pool(int(os.environ.get('JOBS', '4'))) as pool:
        for line in pool.imap(look, sys.argv[1:]): print(line, flush=True)
