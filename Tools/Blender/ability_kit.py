"""What the abilities' models share in Blender (beasts.py, stones.py, relics.py, engines.py, spirits.py): the looks' own colours, furred bodies, limbs, paws, horns.

Two kinds of group (Assets/Scripts/Game/Views/Models/Ability*.cs places them):
  standing     a body, a head, a jaw: modelled where it is on the whole figure, x ahead, z up, the ground at 0, so a pose turns it about a joint of that figure
  a piece      a limb's half, a paw, a wing, a tail: x along it from its joint, z toward the side its joint bends to (a paw: the ground at 0)
What comes in pairs is made for +y and mirrored by the pose. A tail, a neck, a tentacle runs straight along x: the pose lays it along a curve (AbAlong)."""
import glob, re
from hive import *
from weapon_kit import hx, ang, solid_out, turned, flat, side, barrel, facet, stock

GAME = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Scripts')
_said = {}
# Colours the game's code no longer has (its looks were reworked, these models keep them): as they last were.
_GONE = {'CoverInk': (0.149, 0.169, 0.192), 'CoverHazard': (0.85, 0.643, 0.227), 'MfCrack': (0.95, 0.62, 0.25)}


def look(name, gloss=0.12, dark=0.0, **kw):
    """The colour a look's code calls that."""
    if not _said:
        for f in glob.glob(GAME + '/**/*.cs', recursive=True):
            s = open(f, encoding='utf-8').read()
            for m in re.finditer(r'\b(\w+)\s*=\s*(?:new Rgba\(([^()]*)\)|Hx\(0x([0-9a-fA-F]{6})\))', s):
                if m[1] in _said: continue
                if m[3]: c = int(m[3], 16); _said[m[1]] = (c >> 16 & 255) / 255, (c >> 8 & 255) / 255, (c & 255) / 255
                else:
                    try: v = [float(q.strip().rstrip('f')) for q in m[2].split(',')]
                    except ValueError: continue
                    if len(v) >= 3: _said[m[1]] = tuple(v[:3])
        for n, v in _GONE.items(): _said.setdefault(n, v)
    return Mat(*[c * (1 - dark) for c in _said[name]], gloss, **kw)


BLACK = Mat(0.03, 0.03, 0.035, 0.7); CREAM = Mat(0.98, 0.95, 0.86, 0.6); MAW = Mat(0.30, 0.05, 0.06, 0.5); PINK = Mat(0.72, 0.30, 0.32, 0.4)


def shine(m, alpha=1.0, bias=1.2): return Mat(*m.rgb, glow=True, alpha=alpha, bias=bias, ink=False)
def lighter(m, k=0.3, **kw): return m.mix(Mat(1, 1, 1), k, **kw)
def darker(m, k=0.3, **kw): return m.mix(Mat(0, 0, 0), k, **kw)


class Trunk(Belly):
    """A body along a curve of places, half as wide as `wide` and half as tall as `tall` there (hive.Belly: `at`, `tuft`)."""
    def body(self, m, n=20, steps=15, u0=0.0, u1=1.0): return solid_out(skin([self.ring(u, sides(n, 6)) for u in np.linspace(u0, u1, R(steps, 5))], m))
    def rel(self, x, z):
        """How high a place is on the body at that x: -1 its belly, 1 its back."""
        i = int(np.argmin(np.abs(self.P[:, 0] - x))); return (z - self.P[i, 2]) / max(0.4, self.h(i / 80))
    def coat(self, m, belly=None, back=None, low=(-0.9, -0.2), high=(0.35, 0.8)):
        """The material `m`, fading to `belly` under it and to `back` over it."""
        q = m.but(); b = np.array(m.rgb)
        def ramp(x, y, z):
            r = self.rel(x, z); c = b
            if belly is not None: c = c + (np.array(belly.rgb) - c) * (1 - ss(low[0], low[1], r))
            if back is not None: c = c + (np.array(back.rgb) - c) * ss(high[0], high[1], r)
            return tuple(c)
        q.ramp = ramp; return q
    def fur(self, us, long, m, k=13, seed=1, wild=0.35, lift=0.30, off=0.0, tips=1.16):
        """Rows of tufts round it at each u, darker at their roots."""
        q = Part()
        for i, u in enumerate(us):
            t = self.tuft(u, long[i] if isinstance(long, (list, tuple)) else long, m, k, seed + i, off, wild=wild, lift=lift); n = max(6, R(k)) * 2; o = t.own(); o[:n, :3] = 0.80; o[n:2 * n, :3] = tips; q.add(t)
        return q


def limb(st, m, n=9, steps=9, cap=True):
    """A limb's half along x: stations (x, how far toward its bend, half as wide, half as deep)."""
    st = [q if len(q) == 4 else (q[0], q[1], q[2], q[2]) for q in st]; t = Trunk([(q[0], 0, q[1]) for q in st], [q[2] for q in st], [q[3] for q in st]); q = t.body(m, n, steps); q.trunk = t; return q


def horn(path, r, m, tip=None, n=8, steps=9, rings=0, rm=None):
    """A horn or a tusk, darker or paler to its tip; `rings`: ridges round it."""
    k = R(steps, 4); P = smooth_path(path, k); u = np.linspace(0, 1, k); d = np.abs(np.asarray(path[-1], float) - np.asarray(path[0], float)); up = np.eye(3)[int(np.argmin(d))]
    q = tube(P, r * np.maximum(0.05, (1 - u ** 1.6)), m, n, up=up); nn = sides(n, 4)
    if tip is not None:
        o = q.own(); a, b = np.array(m.rgb), np.array(tip.rgb)
        for i in range(k): o[i * nn:(i + 1) * nn, :3] = (a + (b - a) * ss(0.2, 1.0, u[i])) / np.maximum(1e-3, a)
    if rings and fine():
        for i in range(rings): v = 0.06 + 0.6 * i / rings; j = v * (k - 1); a = int(j); p = P[a] + (P[min(a + 1, k - 1)] - P[a]) * (j - a); q.add(hoop(p, P[min(a + 1, k - 1)] - P[a], r * (1 - v ** 1.6) * 1.05, r * 0.14, on(rm or darker(m, 0.3), 0.4), 14, 4))
    return q


def paw(l, w, h, m, claws=None, toes=4, long=1.0):
    """A foot on the ground from its ankle over 0, x ahead."""
    q = ball((l * 0.18, 0, h * 0.62), (l * 0.82, w, h * 0.72), m, 11, 7).warp(lambda x, y, z: (x, y, max(0.0, z)))
    if fine():
        for i in range(toes):
            y = (i - (toes - 1) / 2) * w * 1.7 / toes; x = l * (0.92 - 0.10 * abs(i - (toes - 1) / 2)); q.add(ball((x, y, h * 0.42), (l * 0.30, w * 0.95 / toes * 1.25, h * 0.44), m.but(bias=0.3), 7, 5))
            if claws is not None: q.add(claw([(x + l * 0.16, y, h * 0.42), (x + l * 0.36 + 0.3 * long, y, h * 0.40), (x + l * 0.42 + 0.8 * long, y, h * 0.04)], w * 0.16, on(claws, 0.6), n=5, steps=4))
    elif claws is not None: q.add(*[claw([(l * 0.9, y, h * 0.4), (l * 1.35 + 0.5 * long, y, h * 0.05)], w * 0.22, claws, n=4, steps=3) for y in (-w * 0.5, w * 0.5)])
    return q


def ear(a, tip, w, t, m, inn=None, cup=0.35, face=(1, 0, 0)):
    """A pointed ear from `a` to `tip`, `w` half as wide, hollow toward `face`."""
    a, tip = np.asarray(a, float), np.asarray(tip, float); d = tip - a; L = np.linalg.norm(d); st = [(0, 0.75), (0.25, 1.0), (0.6, 0.68), (0.88, 0.22), (1.0, 0.03)]; f = lambda s, tt: Trunk([(L * u, 0, 0) for u, _ in st], [s * w * k for _, k in st], [tt * max(0.25, k) for _, k in st]).body(m if s == 1 else inn, 9 if s == 1 else 7, 8)
    q = f(1, t)
    if inn is not None and fine(): q.add(f(0.62, t * 0.5).move(L * 0.04, 0, t * 0.62).paint(lambda c, k: k.but(bias=0.6, ink=False)))
    return q.warp(lambda x, y, z: (x, y, z + cup * w * (y / w) ** 2 * 0.6)).aim(a, d, face)


def lamp(at, r, m, out=(1, 0, 0), rim=None, slit=None, glint=True, tilt=0.0):
    """An eye that burns: its light, a dark socket behind it, a slit."""
    q = Part(); r = np.broadcast_to(np.asarray(r, float), 3)
    if rim is not None: q.add(ball((-r[0] * 0.35, 0, 0), r * 1.32, rim.but(bias=0.5), 10, 7))
    q.add(ball((0, 0, 0), r, shine(m), 10, 7))
    if slit is not None and fine(): q.add(ball((r[0] * 0.55, 0, 0), (r[0] * 0.55, r[1] * 0.20, r[2] * 0.86), shine(slit, 1.0, 1.8), 7, 5))
    if glint and best(): q.add(ball((r[0] * 0.72, r[1] * 0.35, r[2] * 0.45), r * 0.24, lit(1, 1, 1, bias=2.2), 6, 4))
    q.turn('x', tilt); out = np.asarray(out, float); return q.aim(at, out, (0, 0, 1) if abs(unit(out)[2]) < 0.95 else (1, 0, 0))


def teeth(path, long, m, n, r=0.3, way=(0, 0, 1), wild=0.3, seed=1):
    """A row of points along a line."""
    q = Part(); P = smooth_path(path, max(2, R(n, 3)))
    for i, p in enumerate(P): l = long * (1 - wild * rnd(i, seed)); q.add(claw([p, p + np.asarray(way, float) * l], r, m, n=5, steps=3))
    return q


def web(rows, m, thick=0.16, alpha=None):
    """A skin stretched between bones, seen from both sides: rows[i][j], i along the wing, j from its leading edge back."""
    G = np.array(rows, float); m = m if alpha is None else m.but(alpha=alpha); mid = G.reshape(-1, 3).mean(0) - np.array([0, 0, 40.0]); return surf(G, m, thick, m, False, mid, walls='')


def lace(tree, pts, m, w, eye=(0, 0, 200), n=20, bias=1.0, depth=0.08, seg=4, flat=0.5, taper=True):
    """A line drawn on a body through 3D places, laid on its skin as seen from `eye`."""
    P = smooth_path(pts, R(n, 4)); L, N = [], []
    for p in P: h, k = touch(tree, eye, p + (p - np.asarray(eye, float)) * 0.02); L.append(h + k * depth); N.append(k)
    u = np.linspace(0, 1, len(P)); return tube(L, w * (np.interp(u, [0, 0.12, 0.88, 1], [0.35, 1, 1, 0.35]) if taper else 1), on(m, bias), seg, up=np.mean(N, 0), flat=flat)


def write_model(out, name, groups, free=(), near=None, longest=(5.0, 8.0, 16.0), rays=48, reach=9.0, dark=0.60, **kw):
    """`groups()`: {name: Part, or (Part, its weight at x, y, z)} at Q.k, to <out>/<name>.bytes. The pieces (`free`) shade only themselves; the rest shade each other as they stand."""
    m = Model(); kept = {}; pieces = set(free)
    for li, k in enumerate(Model.LODS):
        Q.k = k
        for g, p in groups().items():
            p, w = p if isinstance(p, tuple) else (p, None)
            if not len(p.f) and g in kept: p, w = kept[g]
            if len(p.f): m.put(li, g, p, w); kept[g] = (p, w)
    stand = [g for g in m.groups if g not in pieces]
    m.save('%s/%s.bytes' % (out, name), near=near or (lambda g: [g] if g in pieces else [o for o in stand if o != g] or [g]), against=lambda g: [], free=tuple(m.groups), longest=longest, rays=24 if os.environ.get('QUICK') else rays, reach=reach, dark=dark, **kw)


def main(models):
    """`script.py <folder> [Name ...]`: those, or all of `models`."""
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.32)
    for name in sys.argv[2:] or models: models[name](sys.argv[1], name)
