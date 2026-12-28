"""What the eight player classes share in Blender (heroes.py): a body, limbs, hands, boots, straps, pouches, cloth and streamers.

The figure frame: x ahead, z up, y the way its `mSide` is (its right in the game, whose y runs down), about 50 tall: hips at z 17.5, shoulders at
(0, 10.4, 31.5), the head's middle at z 40.5, its hands held at z 24.5. What comes in pairs is made for +y and mirrored by the pose.

Groups (HeroBlender.cs places them; a number at the end: that role's own, 0 Tank, 1 Healer, 2 DPS; a T before it: its trim, white here, in the
role's colour there):
  body, gear0..2, trim0..2     the torso, 1 wide (a role's build widens it), and what a role wears over it; its weight: how far it bends from the waist
  head0..2, headT0..2          the head
  pad0..2, padT0..2            a shoulder's plate
  arm, thigh, shin             along x from the joint: 24 to the wrist (its weight: past the elbow), 7.5 and 7.5; +z the elbow's outer side, behind the knee
  fist                         closed round a rod along z (the thumb's end), its middle at 0, the arm coming along x, its back to +y
  palm                         the same hand open (the Elementalist's, casting): the fingers along x
  foot                         from the ankle, x ahead, the ground at -3.6
  skirt0..2, cape0..2, capeT   cloth, its weight how far down it hangs (BmCloth)
  stream...                    ribbons, a plume, a scarf: its weight how far along (BmStream)"""
from shapes import *

WD = (1.2, 1.0, 0.94)
TRIM = Mat(0.96, 0.96, 0.96, 0.25); TRIMDK = Mat(0.62, 0.62, 0.62, 0.25)  # (the game turns these to the role's colour)
WHITE = Mat(0.93, 0.95, 0.93, 0.12); STEEL = Mat(0.62, 0.67, 0.76, 1.0); SILVER = Mat(0.82, 0.86, 0.93, 1.0); GUNM = Mat(0.17, 0.185, 0.225, 0.8)
LEATHER = Mat(0.36, 0.225, 0.135, 0.3); LEATHERDK = Mat(0.215, 0.135, 0.09, 0.3); ROPE = Mat(0.72, 0.60, 0.40, 0.1); SKIN = Mat(0.85, 0.63, 0.47, 0.14)
RUBBER = Mat(0.115, 0.115, 0.135, 0.35)


def hx(c, gloss=0.12, **kw): return Mat((c >> 16 & 255) / 255, (c >> 8 & 255) / 255, (c & 255) / 255, gloss, **kw)
def best(): return Q.k > 0.8
def far(): return Q.k < 0.45
def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))
def up_from(z0=18.0, z1=31.0): return lambda x, y, z: ss(z0, z1, z)
def hang(top, foot): return lambda x, y, z: (top - z) / (top - foot)
def ang(n): return np.arange(n) * tau / n


# --- The body -------------------------------------------------------------------------------------------------------------

def torso(m, prof=None, n=34, pecs=0.45, fold=0.25, waist=20.5):
    """A clothed torso, hips to neck: its chest's halves, the small of its back, folds at the waist."""
    prof = prof or [(13.0, 0, 5.6, 7.2), (15.5, 0, 6.2, 7.8, 2.2), (18.5, 0.0, 5.9, 7.3, 2.2), (21.0, 0.2, 6.0, 7.6, 2.3), (24.4, 0.5, 6.7, 9.0, 2.4), (28.0, 0.7, 7.0, 9.9, 2.5), (31.2, 0.2, 6.0, 9.6, 2.4), (33.2, 0, 4.7, 7.2, 2.2), (34.8, 0.1, 3.4, 4.2, 2.0), (36.6, 0.3, 2.9, 3.1, 2.0)]
    def f(x, y, z):
        a = math.atan2(y, x - 0.3); k = math.exp(-((z - 27.5) / 3.6) ** 2)
        g = pecs * k * math.exp(-((abs(a) - 0.52) / 0.36) ** 2) - 0.6 * pecs * k * math.exp(-(a / 0.16) ** 2) - 0.7 * math.exp(-((z - 21.5) / 5) ** 2) * math.exp(-((abs(a) - pi) / 0.6) ** 2)
        g += fold * math.sin(a * 11 + 0.7) * math.exp(-((z - waist) / 2.4) ** 2); return x + math.cos(a) * g, y + math.sin(a) * g, z
    return loft(prof, m, n).warp(f)


class On:
    """A torso (or a head) to lay things on, `wd` wide."""
    def __init__(self, base, wd=1.0, mid=(0, 0)): self.part = base.copy().scale(1, wd, 1); self.t = self.part.tree(); self.wd = wd; self.mid = mid
    def at(self, a, z, off=0.0): return spot(self.t, a, z, off, self.mid)
    def lay(self, grid, off, thick, m, **kw): return cloth(self.t, grid, off, thick, m, **kw)
    def round(self, z0, z1, off, m, n=28, rows=2, lip=0.0, thick=0.7, a0=0.0, a1=tau):
        """A belt round it (or a piece, a0 to a1)."""
        n = R(n, 14); zs = np.linspace(z0, z1, max(2, rows)); return self.lay([[(a, z) for a in np.linspace(a0, a1, n + 1)] for z in zs], (lambda u, v: off + lip * math.sin(pi * u)) if lip else off, thick, m)
    def strap(self, pts, w, off, m, thick=0.6, n=11, edge=None, bulge=0.0, r=9.0):
        """A strap along (angle, z) places, `w` wide; `edge`: its two sides in another colour."""
        n = R(n, 5); c = smooth_path([(a * r, z, 0) for a, z in pts], n); d = np.gradient(c, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; side = np.stack([-d[:, 1], d[:, 0]], 1)
        k = (-1, -0.72, 0.72, 1) if edge else (-1, 0, 1); g = [[((c[i, 0] + side[i, 0] * w * q / 2) / r, c[i, 1] + side[i, 1] * w * q / 2) for q in k] for i in range(n)]
        p = self.lay(g, (lambda u, v: off + bulge * math.sin(pi * v)) if bulge else off, thick, m)
        if edge:
            for i in range(n - 1): p.m[i * 3] = p.m[i * 3 + 2] = edge
        return p
    def line(self, pts, r, m, off=0.2, n=14, seg=5):
        """A cord or a seam along (angle, z) places."""
        c = smooth_path([(a * 9, z, 0) for a, z in pts], R(n, 5)); return tube([self.at(p[0] / 9, p[1], off)[0] for p in c], r, m, seg)
    def studs(self, places, r=0.5, m=GOLD, bias=2.2, off=0.0, h=0.8): return Part().add(*[stud(*self.at(a, z, off), r=r, m=m, bias=bias, h=h) for a, z in places])
    def put(self, part, a, z, off=0.0, level=True):
        """A piece made facing x, stuck on at the angle `a`."""
        p, o = self.at(a, z, off); return part.aim(p, (o[0], o[1], 0) if level else o)


def cross(s=1.0, t=0.5, m=WHITE, w=0.34, bev=0.0):
    """A cross to stick on, facing x."""
    o = [(w, w), (w, 1), (-w, 1), (-w, w), (-1, w), (-1, -w), (-w, -w), (-w, -1), (w, -1), (w, -w), (1, -w), (1, w)]; return plate([(y * s, z * s) for y, z in o], t, m, bev).move(t)


def star(r0, r1, n, t, m, turn=0.0, bev=0.0): return plate([(-r * math.sin(a), r * math.cos(a)) for a, r in [(turn + k * pi / n, r0 if k % 2 == 0 else r1) for k in range(2 * n)]], t, m, bev).move(t)
def disc(r, t, m, n=12): return plate([(r * math.cos(a), r * math.sin(a)) for a in ang(sides(n, 6))], t, m).move(t)


def pouch(w, d, h, m, flap=None, button=GOLD, bev=0.5, bias=1.4):
    """A pouch, its back at x 0: its flap and button."""
    q = box((d, 0, 0), (d, w, h), m.but(bias=bias), bev); q.add(box((d + 0.2, 0, h * 0.55), (d + 0.12, w * 1.07, h * 0.5), (flap or m.mix(Mat(1, 1, 1), 0.12)).but(bias=bias + 0.3), bev * 0.8))
    if fine(): q.add(stud((2 * d + 0.3, 0, h * 0.3), (1, 0, 0), min(0.55, w * 0.3), button, bias + 1.0))
    return q


def buckle(w, h, m=GOLD, tongue=True, bias=2.4):
    q = tube([(0, y, z) for y, z in ((-w, -h), (w, -h), (w, h), (-w, h))], 0.32 * min(w, h) ** 0.5, on(m, bias), 5, closed=True, up=(1, 0, 0))
    return q.add(box((0.1, w * 0.35, 0), (0.25, w * 0.8, 0.2), on(m, bias + 0.2))) if tongue else q


def vial(m, h=3.0, r=0.95, cap=LEATHERDK, glass=True):
    """A stoppered bottle hanging down from z 0, its own light in it."""
    q = lathe([(0, 0.5 * r), (0.5, 0.55 * r), (0.9, 0.55 * r), (1.5, r), (h - 0.4, r), (h, 0.55 * r)], m, 9).turn('y', pi / 2); q.add(lathe([(-0.7, 0.6 * r), (0.15, 0.68 * r)], cap, 7).turn('y', pi / 2))
    return q


def book(w, h, t, cover, page=Mat(0.90, 0.85, 0.70, 0.05), metal=GOLD):
    """Standing, its cover to x, its spine to -y."""
    q = box((0, 0, 0), (t, w, h), cover, 0.25); q.add(box((0, 0.25, 0), (t * 0.72, w * 0.99, h * 0.92), on(page, 0.6)), tube([(-t, -w, -h), (-t, -w, h)], t * 0.4, cover, 5, up=(1, 0, 0)))
    for y in (-1, 1):
        for z in (-1, 1): q.add(box((t + 0.05, y * w * 0.86, z * h * 0.88), (0.18, w * 0.16, h * 0.14), on(metal, 0.8)))
    return q


# --- Limbs ----------------------------------------------------------------------------------------------------------------

def bent(k=2.2): return lambda x, y, z: ss(12 - k, 12 + k, x)


def arm(m, prof=None, n=14, fold=0.22):
    """A sleeve from the shoulder to the wrist."""
    prof = prof or [(-3.6, 1.4), (-2.9, 2.9), (-1.2, 3.7), (1.0, 3.8), (3.6, 3.35), (6.4, 3.05), (8.6, 2.95), (9.9, 3.15), (10.9, 2.9), (11.8, 3.2), (12.8, 2.9), (13.8, 3.1), (15.4, 2.85), (18.5, 2.75), (21.5, 2.4), (23.6, 2.2)]
    if not best(): prof = prof[:3] + prof[3:-1][::2] + prof[-1:]
    return lathe(prof, m, n).warp(lambda x, y, z: (x + fold * z * math.exp(-((x - 11.8) / 2.6) ** 2), y, z))


def cuff(x0, x1, r0, r1, m, lip=0.45, n=16, out=0.0):
    """A cuff or a bracer round the forearm, open at both ends, `out` its mouth's flare."""
    return lathe([(x0, r0 - 0.6), (x0, r0), (x0 + lip, r0 + 0.25), (x1 - lip, r1 + 0.25 + out * 0.6), (x1, r1 + out), (x1, r1 - 0.6)], m, n, False, False)


def wraps(x0, x1, r0, r1, n, m, m2=None, wide=0.62, off=0.12, seg=12, slant=0.5):
    """Bandages wound round a limb: overlapping rings, each a little tipped."""
    q = Part(); st = (x1 - x0) / n
    for i in range(n):
        x = x0 + st * (i + 0.5); r = r0 + (r1 - r0) * (i + 0.5) / n + off; k = slant * (1 if i % 2 else -1)
        q.add(lathe([(x - st * wide, r - 0.35), (x - st * wide * 0.8, r + 0.08), (x + st * wide * 0.7, r + 0.16), (x + st * wide, r - 0.35)], m if m2 is None or i % 2 else m2, seg, False, False).warp(lambda a, b, c: (a + k * b * 0.12, b, c)))
    return q


def fist(glove, back=None, plates=None, nail=None, s=0.92, cuffed=None):
    """Closed round a rod along z: its middle at 0, its back to +y, the thumb across the top of the fingers."""
    q = box((-2.3, 0.35, 0), (1.7, 1.75, 2.7), glove, 1.0, 2); k = R(6, 4)
    for i, z in enumerate((2.1, 0.7, -0.7, -2.05)):
        r = (0.92, 1.0, 0.97, 0.84)[i]; q.add(tube(smooth_path([(-1.4, 2.0, z), (0.7, 2.15, z), (2.05, 0.5, z), (1.5, -1.4, z), (-0.3, -1.9, z)], k), r, glove, 6))
        if plates is not None:  # (a plate on each joint)
            for (x, y), a, l in (((-0.5, 2.25), 0.0, 0.95), ((1.5, 1.65), -0.95, 0.85)): q.add(box((0, 0, 0), (l, 0.6, r * 0.86), on(plates, 0.7), 0.3).turn('z', a).move(x, y + 0.3, z))
        if nail is not None: q.add(claw([(1.6, 0.9, z), (2.6, -0.4, z), (2.5, -2.0, z - 0.1)], 0.62, on(nail, 0.6), n=5, steps=5))
    q.add(tube(smooth_path([(-3.0, -1.0, 1.6), (-1.6, -2.0, 2.7), (0.3, -2.0, 2.6), (1.4, -1.6, 1.9)], k), np.interp(np.linspace(0, 1, k), [0, 0.6, 1], [1.15, 1.05, 0.85]), glove.but(bias=0.3), 6))
    if back is not None: q.add(box((-2.2, 1.75, 0), (1.5, 0.5, 2.3), on(back, 0.6), 0.4))
    if cuffed is not None: q.add(lathe([(-4.4, 2.0), (-4.2, 2.6), (-3.0, 2.5), (-2.8, 1.9)], cuffed, 12, False, False))
    return q.scale(s)


def palm(glove, back=None, s=0.92):
    """An open hand where `fist` has its closed one: the fingers along x, a little curled and spread, the back to +y, the thumb out to +z."""
    k = R(6, 4); q = box((-1.3, 0.15, 0), (2.1, 1.0, 2.6), glove, 0.9, 2)
    for i, z in enumerate((2.0, 0.68, -0.68, -1.95)):
        r = (0.80, 0.86, 0.83, 0.72)[i]; l = (0.94, 1.08, 1.02, 0.84)[i]; o = (0.34, 0.1, -0.14, -0.42)[i]
        q.add(tube(smooth_path([(0.2, 0.25, z), (2.0 * l, 0.42, z + 0.7 * o), (4.0 * l, 0.12, z + 1.6 * o), (5.7 * l, -0.85, z + 2.3 * o)], k), np.interp(np.linspace(0, 1, k), [0, 0.6, 1], [r * 1.1, r, r * 0.72]), glove, 6))
    q.add(tube(smooth_path([(-2.6, -0.3, 1.5), (-1.2, -0.7, 3.0), (0.4, -1.0, 4.1), (1.9, -1.2, 4.6)], k), np.interp(np.linspace(0, 1, k), [0, 0.6, 1], [1.2, 1.0, 0.72]), glove.but(bias=0.3), 6))
    if back is not None: q.add(box((-1.5, 1.05, 0), (1.5, 0.45, 2.1), on(back, 0.6), 0.4))
    return q.scale(s)


def shoe(m, sole, stations=None, trim=None, welt=0.35):
    """From the ankle, x ahead, the ground at -3.6: stations (x, half width, its top's height over the sole)."""
    st = stations or [(-3.6, 1.2, 2.4), (-3.3, 1.9, 3.6), (-2.0, 2.25, 4.4), (0.0, 2.35, 4.4), (1.8, 2.4, 3.3), (3.6, 2.6, 2.5), (5.2, 2.5, 2.1), (6.6, 1.9, 1.7), (7.3, 0.9, 1.1)]
    if far(): st = st[::2]
    n = sides(12, 7); t = np.linspace(0, pi, n)
    def ring(x, w, h, low): return np.array([(x, w * math.copysign(abs(math.cos(a)) ** 0.8, math.cos(a)), low + h * math.sin(a) ** 0.8) for a in t])
    q = skin([ring(x, w, h, -2.7) for x, w, h in st], m, True, True, False); q = orient(q, lambda p: p - np.array([p[0] * 0.9, 0, -2.4]))
    k = R(18, 9); o = smooth_path([(x, w, 0) for x, w, _ in st] + [(x, -w, 0) for x, w, _ in st[::-1]] + [(st[0][0], st[0][1], 0)], k + 1)[:-1][::-1]
    q.add(skin([o * (1, 1.06, 0) + np.array([0, 0, -3.6]), o * (1.03, 1.0 + welt * 0.6, 0) + np.array([0, 0, -3.4]), o * (1.03, 1.0 + welt * 0.6, 0) + np.array([0, 0, -2.75]), o * (0.97, 0.98, 0) + np.array([0, 0, -2.55])], sole, True, True))
    return q


# --- Cloth and streamers --------------------------------------------------------------------------------------------------

def down(rows, last=0.94): return [*np.linspace(0, last, R(rows, 4)), 1.0]


def cape(m, trim, top=34.6, foot=4.0, w0=8.2, w1=13.5, x0=-5.4, x1=-11.6, cols=19, rows=9, fold=0.8, folds=4.5, inner=None, tear=0.0, seed=1.0, teeth=7, wrap=0.45, cord=None):
    """A cape off the shoulders: a sheet curving round the back, its folds deepening to the hem; its edge row dyed `trim`."""
    cols = R(cols, 9) | 1; us = down(rows); g = []
    for u in us:
        row = []
        for j in range(cols):
            v = 2 * j / (cols - 1) - 1; w = w0 + (w1 - w0) * u ** 0.8; f = fold * math.cos(v * pi * folds + 0.4) * ss(0.05, 0.9, u) * (1 if cols > 11 else 0.5)
            t = tear * (tatter(j, cols, 1.0, seed, teeth)) if tear else 0.0
            row.append((x0 + (x1 - x0) * u ** 0.42 + (1 - u * 0.4) * wrap * 9 * abs(v) ** 2.2 - f, v * w * (1 - 0.03 * f), top - 1.2 * v * v * (1 - u) + (foot - top) * u * (1 - t * ss(0.3, 1, u))))
        g.append(row)
    g = np.array(g); q = surf(g, m, 0.5, None if far() else (inner or m.mix(Mat(0, 0, 0), 0.4)), mid=(12, 0, 18), wall=trim or m, walls='bs')
    if trim is not None:
        c = cols - 1
        for i in range(len(us) - 1):
            for j in range(c):
                if i == len(us) - 2: q.m[i * c + j] = trim
        if best(): q.add(tube(np.vstack([g[:-1, 0], g[-1], g[-2::-1, -1]]) - np.array([0.25, 0, 0]), 0.3, on(cord or trim, 0.6), 4))
    q.sheet = g; return q


def on_sheet(g, outline, m, u=0.5, v=0.0, size=4.0, off=0.45, thick=0.0):
    """A flat shape (across, up) laid on a sheet's outside at `u` down it, `v` across."""
    rows, cols, _ = g.shape
    def at(a, b):
        s = min(max((b + 1) / 2 * (cols - 1), 0), cols - 1.001); r = min(max(a * (rows - 1), 0), rows - 1.001); i, j = int(r), int(s); f, e = r - i, s - j
        return (g[i, j] * (1 - e) + g[i, j + 1] * e) * (1 - f) + (g[i + 1, j] * (1 - e) + g[i + 1, j + 1] * e) * f
    c = at(u, v); wide = np.linalg.norm(at(u, 0.5) - at(u, -0.5)); tall = np.linalg.norm(at(1, v) - at(0, v))
    p = np.array([at(u - z * size / tall, v + y * size / wide) for y, z in outline]) - np.array([off, 0, 0]); return orient(Part(np.vstack([p, [p.mean(0)]]), [(i, (i + 1) % len(p), len(p)) for i in range(len(p))], m), lambda q: (-1, 0, 0))


def streamer(path, w, m, steps=9, tip=0.35, edge=None, up=(0, 0, 1), thick=0.3, notch=0.0):
    """A ribbon along a path, `w` wide across it and `up`: both its sides show."""
    k = R(steps, 5); P = smooth_path(path, k); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; u = np.linspace(0, 1, k); W = np.interp(u, [0, 0.25, 0.8, 1], [0.7, 1, 0.9, tip]) * w / 2
    g = []
    for i in range(k):
        s = np.asarray(up, float) - d[i] * (np.asarray(up, float) @ d[i]); s /= np.linalg.norm(s); g.append([P[i] + s * W[i] * q for q in (-1, 0, 1)])
    g = np.array(g)
    if notch: g[-1, 1] -= d[-1] * notch
    return surf(g, m, thick, m.mix(Mat(0, 0, 0), 0.18), mid=P[k // 2] + np.cross(up, d[k // 2]) * 9, walls='bs')


def far_along(a, b):
    """A weight: how far from a to b."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; return lambda x, y, z: min(1.0, max(0.0, float((np.array([x, y, z]) - a) @ d / (d @ d))))


def fur(ring, r, long, m, m2, n=26, droop=0.55, seed=3):
    """Tufts out of a ring of (place, way out)."""
    q = Part(); n = R(n, 10); k = len(ring)
    for i in range(n):
        p, o = ring[int(i * k / n) % k]; p, o = np.asarray(p, float), unit(o); l = long * (0.75 + 0.5 * rnd(i, seed)); s = np.cross((0, 0, 1), o) * (rnd(i, seed + 2) - 0.5) * long * 0.5
        q.add(claw([p - o * 0.4, p + o * l * 0.55 + s * 0.4 + np.array([0, 0, 0.12 * l]), p + o * l + s - np.array([0, 0, droop * l])], r * (0.85 + 0.3 * rnd(i, seed + 1)), m if i % 3 else m2, n=5, steps=4))
    return q


def camo(q, tones, size=3.4, seed=1.0):
    """Its cloth in patches of `tones`, by where each face is."""
    def f(c, m):
        a, b, d = c / size; k = math.sin(1.7 * a + 2.1 * b + seed) + math.sin(2.3 * b - 1.3 * d + 2 * seed) + math.sin(1.9 * d + 1.1 * a - seed) + 0.8 * math.sin(3.1 * a - 2.7 * d)
        return tones[0 if k > 1.0 else 2 if k < -1.1 else 1].but(bias=m.bias, ink=m.ink)
    return q.paint(f)


def shell(rx, ry, rz, m, lip=None, z=0.0, y=0.0, cut=-0.15, n=20, p=2.2, thick=0.86, rows=6):
    """A dome open below: a shoulder plate, a helmet, a cap; its rim in `lip`."""
    k = R(rows, 4); t = np.linspace(cut, pi / 2, k); s = sides(n, 10); g = [oval(0, y, z + rz * math.sin(a), rx * math.cos(a), ry * math.cos(a), s, p) for a in t[:-1]] + [oval(0, y, z + rz, 0.3, 0.3, s)]
    low = oval(0, y, z + rz * math.sin(cut) - 0.5, rx * math.cos(cut) + 0.25, ry * math.cos(cut) + 0.25, s, p); q = skin([(low - (0, y, 0)) * (thick, thick, 1) + (0, y, 0), low] + g, m, False, True)
    if lip:
        for j in range(2 * s): q.m[j] = lip
    return q


def coil(at, axis, r, thick, m, turns=4, n=20, pitch=1.0):
    """Cable wound round an axis."""
    return Part().add(*[hoop(np.asarray(at, float) + unit(axis) * pitch * (i - (turns - 1) / 2), axis, r, thick, m, n, 5) for i in range(turns)])


def rod(a, b, r, m, n=7, r1=None): a, b = np.asarray(a, float), np.asarray(b, float); u = (0, 0, 1) if abs(unit(b - a)[2]) < 0.9 else (1, 0, 0); return tube([a, b], [r, r if r1 is None else r1], m, n, up=u)


# --- Robes ----------------------------------------------------------------------------------------------------------------

def skirt(m, trim, wd=1.0, prof=None, n=44, rows=8, fold=0.07, folds=11, tear=0.0, seed=1.0, teeth=11, inner=None, band=2, cord=None):
    """A robe from the belt to the ground: folds deepening to the hem, its last `band` rows dyed `trim`."""
    prof = prof or [(0, 19.8, 5.5, 6.7, 0), (0.12, 17.6, 5.9, 7.0, 0), (0.28, 15.0, 7.3, 8.3, 0), (0.6, 9.4, 9.6, 10.0, -0.4), (1.0, 2.6, 11.6, 11.8, -0.9)]; n = R(n, 14); a = ang(n); k = [p[0] for p in prof]; k2 = folds if n > 2.4 * folds else 5; g = []
    us = [*np.linspace(0, 0.84, R(rows, 4) - 1), 0.92, 1.0] if fine() else [*np.linspace(0, 0.88, R(rows, 4) - 1), 1.0]
    for u in us:
        zz, rx, ry, cx = (float(np.interp(u, k, [p[j] for p in prof])) for j in (1, 2, 3, 4)); row = []
        for j in range(n):
            f = 1 + fold * math.sin(a[j] * k2 + 1.3 * seed + 1.2 * u) * ss(0.0, 0.8, u) + 0.4 * fold * math.sin(a[j] * 4 + 2.4 * u + seed); h = tear * tatter(j, n, 1.0, seed, min(teeth, n // 2)) * ss(0.3, 1, u) if tear else 0.0
            row.append((cx + rx * f * math.cos(a[j]), ry * wd * f * math.sin(a[j]), prof[0][1] + (zz - prof[0][1]) * (1 - h)))
        g.append(row)
    g = np.array(g); q = surf(g, m, 0.5, None if far() else (inner or m.mix(Mat(0, 0, 0), 0.45)), True, middle(g), wall=trim or m)
    if trim is not None:
        for i in range(n * (len(us) - 1 - (band if fine() else 1)), n * (len(us) - 1)): q.m[i] = trim
        if best(): q.add(tube(np.vstack([g[-1]]), 0.32, on(cord or trim, 0.5), 5, closed=True))
        if best() and band > 1: q.add(tube(np.vstack([g[-1 - band]]) * (1.012, 1.012, 1), 0.24, on(cord or trim, 0.8), 4, closed=True))
    q.sheet = g; return q


def panel(g, a, w, u0, u1, m, off=0.5, edge=None, rows=8, tip=0.0, thick=0.3):
    """A piece of cloth lying on a robe's sheet: about the angle `a`, `w` wide (radians, at its top and foot), from u0 to u1 down it."""
    rs, n, _ = g.shape; w = np.broadcast_to(np.asarray(w, float), 2)
    def at(u, b):
        r = min(max(u * (rs - 1), 0), rs - 1.001); s = (b / tau * n) % n; i, j = int(r), int(s); f, e = r - i, s - j; j1 = (j + 1) % n
        return (g[i, j % n] * (1 - e) + g[i, j1] * e) * (1 - f) + (g[i + 1, j % n] * (1 - e) + g[i + 1, j1] * e) * f
    k = (-1, -0.8, -0.3, 0.3, 0.8, 1) if edge else (-1, -0.4, 0.4, 1); G = []
    for t in np.linspace(0, 1, R(rows, 4)):
        row = []
        for v in k: p = at(u0 + (u1 - u0) * t - tip * abs(v) * (t > 0.97), a + v * (w[0] + (w[1] - w[0]) * t)); o = np.array([p[0], p[1], 0.0]); row.append(p + off * o / max(1e-6, np.linalg.norm(o)))
        G.append(row)
    q = surf(G, m, thick, None, mid=(0, 0, 12)); c = len(k) - 1
    if edge:
        for i in range(len(q.f)):
            if i % c in (0, c - 1) or i >= len(q.f) - c: q.m[i] = edge
    q.sheet = np.array(G); q.at = at; return q


def stole(T, m=None, edge=None, z1=33.4, foot=19.6, w=3.0, off=0.55, a=(1.0, 0.62, 0.46, 0.42)):
    """A healer's white stole on the chest, its ends over the belt: the cloth and, for the role's colour, its crosses."""
    m = m or WHITE; q, c = Part(), Part()
    for s in (-1, 1):
        q.add(T.strap([(s * a[0], z1), (s * a[1], 30.4), (s * a[2], 25.5), (s * a[3], foot)], w, off, on(m, 1.6), edge=on(edge or m, 1.9), n=10)); c.add(T.put(cross(1.05, 0.3, on(TRIM, 2.8), 0.34), s * (a[2] + 0.02), 24.2, off + 0.05))
    return q, c


def loose(pts, w, m, edge=None, cross_m=None, thick=0.35, rows=6, notch=0.0, tip=1.0):
    """A hanging end of cloth (a sash's, a stole's) through places in front of the body, facing out."""
    k = R(rows, 4); P = smooth_path(pts, k); g = []; cols = (-1, -0.74, 0, 0.74, 1) if edge else (-1, 0, 1)
    for i, p in enumerate(P): o = unit((p[0], p[1], 0)); s = np.array([-o[1], o[0], 0]); u = i / (k - 1); g.append([p + s * w / 2 * (1 + (tip - 1) * u) * v - np.array([0, 0, notch * (1 - abs(v)) * (u > 0.97)]) for v in cols])
    q = surf(g, m, thick, m.mix(Mat(0, 0, 0), 0.25), mid=(0, 0, P[0][2]), walls='bs')
    if edge:
        for i in range((k - 1) * 4):
            if i % 4 in (0, 3) or i >= (k - 2) * 4: q.m[i] = edge
    return q


def robe(m, prof=None, fold=0.5, pecs=0.25):
    """The torso under a robe: long folds down it, gathered at the belt."""
    q = torso(m, prof or [(15.0, 0, 5.8, 7.2, 2.1), (17.6, 0, 5.8, 7.0, 2.1), (19.6, 0, 5.5, 6.7, 2.1), (22.0, 0.2, 6.0, 7.5, 2.2), (25.4, 0.5, 6.6, 8.7, 2.3), (28.6, 0.6, 6.8, 9.4, 2.4), (31.4, 0.2, 5.8, 9.0, 2.3), (33.2, 0, 4.6, 7.0, 2.2), (34.8, 0.1, 3.5, 4.2, 2.0), (36.4, 0.3, 3.0, 3.2, 2.0)], 38, pecs, 0.15)
    def f(x, y, z): a = math.atan2(y, x); g = fold * (math.sin(a * 9 + 0.6) * 0.5 + 0.5 * math.sin(a * 5 - 1)) * (0.35 + 0.65 * math.exp(-((z - 21) / 4.5) ** 2)) * (1 - ss(30, 34, z)); return x + g * math.cos(a), y + g * math.sin(a), z
    return q.warp(f)


def mantle(m, trim, wd=1.0, top=35.2, foot=28.2, neck=(4.4, 4.8), out=(8.8, 13.2), n=40, rows=6, hem_at=None, fold=0.05, folds=9, inner=None, cord=None, band=True, x=0.0):
    """A short cape round the shoulders. `hem_at(a)`: how much further its edge hangs at an angle (leaves, tatters, points)."""
    n = R(n, 14); a = ang(n); g = []; us = [*np.linspace(0, 0.86, R(rows, 4) - 1), 1.0]
    for u in us:
        k = math.sin(u * pi / 2) ** 0.8; rx, ry = neck[0] + (out[0] - neck[0]) * k, neck[1] + (out[1] * wd - neck[1]) * k; row = []
        for b in a: h = (hem_at(b) if hem_at else 0.0) * u ** 2; f = 1 + fold * math.sin(b * folds + 0.8) * ss(0.2, 1, u) * (n > 2.4 * folds); row.append((x + rx * f * math.cos(b), ry * f * math.sin(b), top + (foot - top) * u ** 1.7 - h - 1.2 * math.cos(b) * u))
        g.append(row)
    g = np.array(g); q = surf(g, m, 0.5, None if far() else (inner or m.mix(Mat(0, 0, 0), 0.4)), True, middle(g) - np.array([0, 0, 4.0]), wall=trim or m)
    if trim is not None:
        if band:
            for i in range(n * (len(us) - 2), n * (len(us) - 1)): q.m[i] = trim
        if best(): q.add(tube(g[-1], 0.32, on(cord or trim, 0.6), 5, closed=True))
    q.sheet = g; return q


def robe_arm(m, trim, inner, under, r=5.4, mouth=19.0, droop=3.2, tear=0.0, seed=1.0, n=18, cord=None, teeth=6):
    """A sleeve that widens to an open mouth hanging below the wrist, the forearm in it (its weight: `bent()`; +z hangs down)."""
    prof = [(-3.6, 1.4), (-2.9, 2.9), (-1.2, 3.8), (1.0, 3.9), (4.0, 3.5), (7.4, 3.3), (10.4, 3.5), (13.0, 3.8), (15.4, 0.55 * r + 1.6), (17.4, 0.8 * r + 0.6), (mouth, r)]; n = sides(n, 9); rows = []
    if not best(): prof = prof[:3] + prof[3:-1][::2] + prof[-1:]
    for x, q in prof:
        k = ss(11, mouth, x); rows.append([(x - 0.6 * k * max(0, math.sin(b)) + k * tear * 3.2 * (1 - tatter(j, n, 1.0, seed, teeth)) - k * tear * 1.6, q * (1 + 0.05 * math.sin(4 * b + 0.8 * x) * fine()) * math.cos(b), q * (1 + 0.05 * math.sin(4 * b + 0.8 * x) * fine()) * math.sin(b) + max(0, math.sin(b)) ** 1.5 * droop * k) for j, b in enumerate(ang(n))])
    g = np.array(rows); q = surf(g, m, 0.5, inner, True, middle(g) * (1, 0, 0) + np.array([0, 0, 0]), wall=trim or m)
    if trim is not None:
        for i in range(n * (len(prof) - 2), n * (len(prof) - 1)): q.m[i] = trim
        if best(): q.add(tube(g[-1], 0.34, on(cord or trim, 0.6), 5, closed=True, up=(1, 0, 0)))
    return q.add(lathe([(14.8, 1.9), (17.0, 2.45), (18.6, 2.45), (21.0, 2.3), (23.6, 2.2)], under, 11, True, False))  # (it starts past the elbow: at the bend it would come through the sleeve)


COWL = ((5.4, 0.3, 6.9, 8.2, 7.0, 2.4), (2.6, 0.3, 7.8, 9.0, 7.7, 1.2), (-1.6, 0.4, 7.9, 9.1, 7.5, 0), (-5.4, 0.6, 6.5, 7.6, 6.2, 0), (-8.2, 1.2, 3.9, 4.6, 3.8, 0), (-10.4, 1.4, 1.6, 1.9, 1.6, 0), (-12.0, 0.6, 0.15, 0.15, 0.15, 0))


def cowl(m, void, rim=None, st=COWL, n=36, rows=12, fold=0.035, seam=None, tear=0.0):
    """A hood looking along x, the face's middle at 0: stations (x, middle, half width, up, down, how far its brow leads its foot). Gives the hood and its rim's line."""
    n = R(n, 14); k = R(rows, 6); s = np.array(st, float); u = np.linspace(0, 1, len(s)); g = []
    for v in np.linspace(0, 1, k):
        x, zc, w, up, lo, lead = (float(np.interp(v, u, s[:, i])) for i in range(6)); row = []
        for a in ang(n):
            c, q = math.cos(a), math.sin(a); f = 1 + fold * math.sin(a * 6 + 7 * v) * ss(0.04, 0.3, v) * (1 - ss(0.8, 1, v)); h = up * (1 + 0.10 * max(0, q) ** 8) if q > 0 else lo
            row.append((x + lead * (max(0, q) ** 2 - 1.25 * max(0, -q) ** 1.4) + tear * (tatter(int(a / tau * n), n, 1.0, 2.0, 9) - 0.5) * (v < 0.01), w * c * f, zc + h * q * f))
        g.append(row)
    g = np.array(g); q = surf(g, m, 0.6, void, True, middle(g), wall=rim or m, walls='t')
    if seam is not None and best(): t = [i for i in range(n) if abs(ang(n)[i] - pi / 2) < pi / n + 1e-6][0]; q.add(tube(g[:-1, t] + np.array([0, 0, 0.12]), 0.22, on(seam, 0.7), 4, up=(0, 1, 0)))
    return q, g[0]


def face(m=SKIN, s=1.0, nose=True, ratio=0.09, dark=None):
    """A head's front to look out of a hood, its middle at the eyes' height."""
    f = lambda n: n / Q.k; q = loft([(-6.4, 0.5, 2.8, 2.8), (-5.0, 0.9, 4.4, 4.0), (-2.6, 0.7, 5.2, 4.9), (0.6, 0.3, 5.6, 5.3), (3.6, 0.1, 5.5, 5.2), (6.0, 0, 4.4, 4.2)], m, f(22))
    if nose: q.add(tube([(5.3, 0, 1.2), (5.8, 0, -0.2), (6.3, 0, -1.6)], [0.55, 0.65, 0.8], m, f(8)))
    for k in (-1, 1): q.add(ball((4.2, k * 2.7, -2.0), (1.4, 1.5, 1.2), m, f(12), f(8)))
    q.add(ball((4.8, 0, -4.6), (1.2, 1.7, 1.1), m, f(12), f(8)), tube([(5.0, -2.6, 1.7), (5.7, 0, 1.4), (5.0, 2.6, 1.7)], [0.5, 0.65, 0.5], m, f(8)))
    q.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.45)), ('SMOOTH', dict(factor=0.6, iterations=3)), ('DECIMATE', dict(ratio=ratio * Q.k ** 1.3)))
    if dark is not None: q.paint(lambda p, w: dark if ((p[0] - 5.2) / 2) ** 2 + ((abs(p[1]) - 2.2) / 1.5) ** 2 + ((p[2] - 0.4) / 0.95) ** 2 < 1 else w)
    return q.scale(s)


def cabochon(at, out, r, m, ring=GOLD, bias=2.0, h=0.6):
    """A stone in a setting."""
    k = Part().add(lathe([(0, r * 1.35), (0.35, r * 1.3), (0.5, r * 1.05)], on(ring, bias), 12, True, False), lathe([(0.3, r), (0.3 + r * h * 0.6, r * 0.8), (0.3 + r * h, 0.05)], on(m, bias + 0.4), 10, False, True)); return k.aim(at, out, (1, 0, 0) if abs(unit(out)[2]) > 0.97 else (0, 0, 1))


def gem(at, out, w, h, m, bias=2.0, ring=GOLD, up=(0, 0, 1)):
    """A cut stone, taller than wide, in a setting."""
    o = [(0, -1), (0.8, -0.35), (0.8, 0.45), (0, 1), (-0.8, 0.45), (-0.8, -0.35)]; q = plate([(y * w * 1.3, z * h * 1.22) for y, z in o], 0.5, on(ring, bias), 0.15); k = [np.array([0.3, y * w, z * h]) for y, z in o]; c = [np.array([0.75, y * w * 0.5, z * h * 0.5]) for y, z in o]
    f = [(i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i) for i in range(6)] + [tuple(range(6, 12))]; t = Part(np.array(k + c), f, on(m, bias + 0.5)); t.m = [on(m.mix(Mat(1, 1, 1), (0.0, 0.15, 0.35, 0.5, 0.35, 0.1, 0.22)[i], glow=m.glow), bias + 0.5) for i in range(7)]; q.add(orient(t, lambda p: (1, p[1] * 0.3, p[2] * 0.3))); return q.aim(at, out, up)


def leaf(l, w, m, vein=None, bend=0.25, bias=0.6, cup=0.2):
    """A leaf from its stem at 0 along x, its face to +z, drooping."""
    k = R(6, 4); g = []
    for i in range(k + 1): u = i / k; h = w * math.sin(pi * min(1, 0.06 + 0.94 * u ** 0.75)) ** 0.9; g.append([(l * u, h * v, -bend * l * u * u + cup * abs(v) * h) for v in (-1, 0, 1)])
    q = surf(g, on(m, bias), 0.18, m.mix(Mat(0, 0, 0), 0.35), mid=(l / 2, 0, -9), walls='')
    if vein is not None and fine(): q.add(tube([(l * u, 0, -bend * l * u * u + 0.14) for u in np.linspace(0, 0.95, 4)], 0.13, on(vein, bias + 0.6), 3))
    return q


# --- Writing ----------------------------------------------------------------------------------------------------------------

LIMBS = ('arm', 'fist', 'palm', 'thigh', 'shin', 'foot')


def write(out, name, parts, **kw):
    """`parts()` gives {group: Part or (Part, its weight, what else shades it)} at Q.k."""
    m = Model(); kept = {}
    for li, k in enumerate(Model.LODS):
        Q.k = k
        for g, p in parts().items():
            p, w, a = (p + (None, None))[:3] if isinstance(p, tuple) else (p, None, None)
            if not len(p.f) and g in kept: p, w, a = kept[g]  # (nothing of it left this far off: as it was one level nearer)
            if len(p.f): m.put(li, g, p, w, a); kept[g] = (p, w, a)
    m.save('%s/Hero%s.bytes' % (out, name), near=lambda n: [n], against=lambda n: [], free=LIMBS, longest=(4.5, 6.0, 9.0), rays=40 if os.environ.get('QUICK') else 72, **kw)
