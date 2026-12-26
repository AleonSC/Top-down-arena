"""What the players' weapons share in Blender (weapons.py): blades, barrels, stocks, grips, shafts.

A weapon's frame: its grip at 0 where the fist closes, x ahead along it (its point, its muzzle), y to its right, z up. Its size is the look's own
(the top-down drawing's units), so a point or a muzzle is where the game has it. A blade lies flat, its edges to the sides, as it is swung.
Game/Views/Models/WeaponBlender.cs holds, swings and turns the groups; what is GLOW-named there takes a live colour (bmHot)."""
from hero_kit import *

WOOD = hx(0x8a5a30, 0.3); WOODDK = hx(0x553419, 0.25); WOODLT = hx(0xb98552, 0.3); GUN = hx(0x3c4450, 0.85); GUNLT = hx(0x66717f, 0.95); GUNDK = hx(0x20252c, 0.6); POLY = hx(0x2a2f36, 0.2)
BRASS = hx(0xc48f38, 0.95); BRASSDK = hx(0x7c5520, 0.8); BLADE = hx(0x8e9bb2, 1.0); BLADEDK = hx(0x5b667a, 0.9); EDGE = hx(0xc6d1e0, 1.0); IRON = hx(0x434a58, 0.7); IRONDK = hx(0x282d37, 0.6)
GILT = hx(0xd6a238, 0.95); GILTDK = hx(0x8d611c, 0.8); WRAP = hx(0x3a2417, 0.2); WRAPLT = hx(0x6b4528, 0.25); INK = hx(0x15161d, 0.4); IVORY = hx(0xe8dcc0, 0.4)


def _wind(o): o = np.asarray(o, float); return o if np.sum(o[:, 0] * np.roll(o[:, 1], -1) - np.roll(o[:, 0], -1) * o[:, 1]) > 0 else o[::-1]


def flat(o, t, m, bev=0.0, z=0.0):
    """A shape cut from a sheet that lies flat: its outline (x, y), `t` thick, its middle at z."""
    q = plate(_wind(o), t, m, bev); v = q.v; q.v = np.stack([v[:, 1], v[:, 2], v[:, 0] + t / 2 + z], 1); return q


def side(o, t, m, bev=0.0, y=0.0):
    """The same standing: its outline seen from the side (x, z)."""
    q = plate(_wind(o), t, m, bev); v = q.v; q.v = np.stack([v[:, 1], -v[:, 0] - t / 2 + y, v[:, 2]], 1); return q


def turned(prof, n=14, at=(0, 0, 0), flat=1.0, cap0=True, cap1=True):
    """Turned on x, each stretch in its own colour: (along, radius, its colour from here on)."""
    q = lathe([(p[0], p[1]) for p in prof], prof[0][2], n, cap0, cap1); k = sides(n, 6); m = prof[0][2]; i = 0
    for j, p in enumerate(prof[:-1]):
        m = p[2] if len(p) > 2 else m
        for _ in range(k): q.m[i] = m; i += 1
    if len(q.m) > i and cap1: q.m[-1] = m
    q.v[:, 2] *= flat; return q.move(*at)


def barrel(x0, x1, r, m, y=0.0, z=0.0, n=12, bore=0.62, lip=0.0, band=None):
    """A barrel with a dark mouth; `lip`: how much wider its end is."""
    k = r + lip; p = [(x0, r * 0.98, m), (x1 - 2.2 * r if lip else x1 - 0.5 * r, r, m)]
    if lip: p += [(x1 - 1.7 * r, k, band or m)]
    return turned(p + [(x1 - 0.15, k), (x1, k * 0.9), (x1, k * bore, GUNDK), (x1 - 1.2 * r, k * bore * 0.94, VOID), (x1 - 1.25 * r, 0.02)], n, (0, y, z), cap1=False)


def grip(x0, x1, r, m=WRAP, m2=WRAPLT, turns=6, flat=0.86, n=10, over=0.0):
    """A wrapped grip along x. `over`: how thick the pole it's wound round is there (the whole wrap lies clear of it: two surfaces in one place flicker)."""
    if over: r = (over * 1.06 + 0.04) / 0.92; flat = 1.0
    p = []; w = (x1 - x0) / turns; t = max(3, R(turns, 3)); w = (x1 - x0) / t
    for i in range(t): a = x0 + i * w; p += [(a, r * 0.92, m2), (a + 0.12 * w, r * 0.92, m), (a + 0.3 * w, r * 1.08), (a + 0.75 * w, r * 1.08), (a + 0.97 * w, r * 0.92, m2)]
    return turned(p + [(x1, r * 0.92, m2)], n, flat=flat)


def blade(st, m=BLADE, edge=EDGE, bevel=0.3, fuller=0.0, fm=None, back=None, dip=0.35, soft=False):
    """A blade along x by its stations (x, one edge's y, the other's, half its thickness), the last one its point. `fuller`: a groove that much
    of its width; `back`: its second edge is a back in that colour, not an edge."""
    rings = []; f = fuller * 0.5
    for x, a, b, h in st:
        w = b - a; c = (a + b) / 2; k0 = a + w * (0.06 if back is not None else bevel); k1 = b - w * bevel; ha = h * (0.8 if back is not None else 0.1); top = [(b, 0.1 * h), (k1, h)]
        top += [(c + w * f, h * 0.98), (c + w * f * 0.55, h * (1 - dip)), (c - w * f * 0.55, h * (1 - dip)), (c - w * f, h * 0.98)] if fuller else [(c, h * (1.0 if soft else 1.12))]
        top += [(k0, h), (a, ha)]; ring = top + [(y, -z) for y, z in reversed(top)]; rings.append(np.array([(x, y, z) for y, z in ring]))
    n = len(rings[0]); half = n // 2; q = skin(rings, m); fm = fm or m.mix(Mat(0, 0, 0), 0.25)
    col = [m] * n; col[0] = col[n - 2] = edge
    if back is None: col[half - 2] = col[half] = edge
    else: col[half - 2] = col[half] = back; col[half - 1] = back
    if fuller:
        for j in (2, 3, 4): col[j] = col[n - 2 - j] = fm
    for i in range((len(rings) - 1) * n): q.m[i] = col[i % n]
    return q


def taper(L, w, tip, n=7, x0=0.0, h=0.8, bow=0.0, waist=0.0, end=0.16):
    """Stations of a straight blade: `w` half its width at the root, `tip` long at its point; `bow`: how far it curves to its right."""
    k = R(n, 3); st = []
    for i in range(k + 1): u = i / k; x = x0 + (L - tip) * u; c = bow * (x / (x0 + L)) ** 2; g = w * (1 - end * u) * (1 - waist * math.sin(pi * u)); st.append((x, c - g, c + g, h * (1 - 0.35 * u)))
    c = bow * 0.98; st.append((x0 + L - 0.5 * tip, c - 0.56 * st[-1][2] + 0.56 * bow * ((L - tip) / L) ** 2, c + 0.56 * (st[-1][2] - bow * ((L - tip) / L) ** 2), h * 0.5)); return st + [(x0 + L, bow - 0.05, bow + 0.05, 0.05)]


def guard(x, w, r, m, tips=None, sweep=0.0, n=7, h=0.8, gemm=None):
    """A crossguard: `w` to each side, its arms swept by `sweep` along x, a ball or a point at their ends."""
    q = Part()
    for s in (-1, 1):
        k = R(6, 4); u = np.linspace(0, 1, k); q.add(tube([(x + sweep * v * v, s * w * v, 0) for v in u], [r * (1.25 - 0.55 * v) for v in u], m, n, up=(0, 0, 1), flat=h)); q.add(ball((x + sweep, s * w, 0), r * 1.05, tips or m, 9, 6))
    q.add(box((x, 0, 0), (r * 1.25, r * 1.7, r * 1.3 * h), m, 0.35))
    if gemm is not None: q.add(cabochon((x, 0, r * 1.25 * h), (0, 0, 1), r * 0.85, gemm, m, 1.0), cabochon((x, 0, -r * 1.25 * h), (0, 0, -1), r * 0.85, gemm, m, 1.0))
    return q


def shaft(x0, x1, r, m, rings=(), rm=GILT, n=9, r1=None):
    """A pole, collars on it at `rings`."""
    q = turned([(x0, r * 0.7, m), (x0 + 0.4, r), (x1, r1 or r)], n)
    for x in rings: q.add(turned([(x - 0.9, r * 1.02, rm), (x - 0.6, r * 1.36), (x + 0.6, r * 1.36), (x + 0.9, r * 1.02)], n))
    return q


def pistol_grip(m=POLY, l=5.2, w=1.05, lean=0.35, x=0.0, z=0.4):
    """A pistol grip under the hand, its trigger and guard before it."""
    q = side([(x - 1.4, z), (x + 1.5, z), (x + 1.5 - lean * l, z - l), (x - 1.5 - lean * l, z - l + 0.3), (x - 1.9 - 0.2 * l * lean, z - l * 0.45)], 2 * w, m, 0.45)
    q.add(tube([(x + 1.2, 0, z), (x + 1.7, 0, z - 2.3), (x + 4.0, 0, z - 2.4), (x + 4.6, 0, z)], 0.3, GUNDK, 4, up=(0, 1, 0)), tube([(x + 2.6, 0, z), (x + 2.9, 0, z - 0.9), (x + 2.5, 0, z - 1.7)], 0.28, GUNLT, 4, up=(0, 1, 0)))
    if fine():
        for i in range(3): q.add(*[box((x - 0.4 - lean * (1.2 + 1.1 * i), s * w, z - 1.2 - 1.1 * i), (0.85, 0.16, 0.22), on(GUNDK, 0.4)) for s in (-1, 1)])
    return q


def stock(m=WOOD, x0=-12.5, x1=-1.0, top=3.4, drop=1.6, h=4.6, t=2.6, pad=RUBBER, cheek=None):
    """A shoulder stock, its butt pad at x0."""
    q = side([(x0, top - drop - h * 0.55), (x0, top - drop + h * 0.45), (x0 + 0.35 * (x1 - x0), top - drop * 0.5 + h * 0.32), (x1, top), (x1, top - 3.0), (x0 + 0.62 * (x1 - x0), top - 3.4), (x0 + 0.4 * (x1 - x0), top - drop - h * 0.38)], t, m, 0.7)
    q.add(side([(x0 - 0.9, top - drop - h * 0.56), (x0 - 0.9, top - drop + h * 0.46), (x0, top - drop + h * 0.46), (x0, top - drop - h * 0.56)], t * 1.04, pad, 0.35))
    if cheek is not None: q.add(box((x0 + 0.42 * (x1 - x0), 0, top - drop * 0.35 + h * 0.18), (2.6, t * 0.56, 0.5), cheek, 0.3))
    return q


def bolts(places, m=GUNLT, r=0.42, bias=0.6): return Part().add(*[stud(at, out, r, m, bias) for at, out in places]) if fine() else Part()


def rail(x0, x1, z, m=GUNDK, w=0.8, step=1.1):
    """A toothed sight rail along the top."""
    q = box(((x0 + x1) / 2, 0, z), ((x1 - x0) / 2, w, 0.28), m); k = max(2, int((x1 - x0) / step * (1 if best() else 0.5)))
    for i in range(k if fine() else 0): q.add(box((x0 + (i + 0.5) * (x1 - x0) / k, 0, z + 0.4), ((x1 - x0) / k * 0.3, w * 1.15, 0.22), m))
    return q


def magazine(x, z, l, w, m=GUNDK, d=1.5, lean=0.25, curve=0.0, base=GUNLT):
    """A magazine hanging from z."""
    q = side([(x - d, z), (x + d, z), (x + d + lean * l, z - l), (x - d + lean * l, z - l)], 2 * w, m, 0.35); q.add(side([(x - d + lean * l - 0.25, z - l + 0.1), (x + d + lean * l + 0.25, z - l + 0.1), (x + d + lean * l + 0.3, z - l - 0.6), (x - d + lean * l - 0.2, z - l - 0.6)], 2.25 * w, base, 0.15))
    for i in range(3 if fine() else 0): u = 0.25 + 0.22 * i; q.add(box((x + lean * l * u, 0, z - l * u), (d * 0.7, w * 1.08, 0.18), on(m.mix(Mat(1, 1, 1), 0.18), 0.4)))
    return q


def cage(x0, x1, r, m, n=6, t=0.35, belly=0.0):
    """Bars round x from x0 to x1."""
    return Part().add(*[tube([(x0 + (x1 - x0) * u, (r + belly * math.sin(pi * u)) * math.cos(a), (r + belly * math.sin(pi * u)) * math.sin(a)) for u in np.linspace(0, 1, R(5, 3))], t, m, 4) for a in ang(R(n, 4))])


def facet(x0, x1, r, m, lt=None, n=6, base=0.55, shoulder=0.62, at=(0, 0, 0), d=(1, 0, 0), turn=0.0):
    """A cut crystal from x0 to x1 along `d`, `r` at its widest; its facets in turn a little lighter."""
    l = x1 - x0; ring = lambda x, k: np.array([(x, k * r * math.cos(a + turn), k * r * math.sin(a + turn)) for a in ang(n)]); q = skin([ring(x0, base), ring(x0 + 0.22 * l, 1.0), ring(x0 + shoulder * l, 0.72), ring(x1, 0.02)], m)
    if lt is not None:
        for i in range(3 * n): q.m[i] = m.mix(lt, (0.0, 0.55, 0.2, 0.85, 0.1, 0.45)[(i + i // n) % n % 6], glow=m.glow)
    return q.aim(at, d, (1, 0, 0) if abs(unit(d)[2]) > 0.97 else (0, 0, 1))


def swirl(r, turns, m, w=0.5, a0=0.0, h=0.0, c=(0, 0, 0), n=14, tilt=0.0, r1=None):
    """A ribbon of wind or water round a point, thin at both ends."""
    k = R(n, 7); u = np.linspace(0, 1, k); p = np.array([((r + ((r if r1 is None else r1) - r) * v) * math.cos(a0 + turns * tau * v), (r + ((r if r1 is None else r1) - r) * v) * math.sin(a0 + turns * tau * v), h * (v - 0.5)) for v in u])
    q = tube(p, [max(0.05, w * math.sin(pi * (0.04 + 0.92 * v))) for v in u], m, 5, up=(0, 0, 1)); return (q.turn('x', tilt) if tilt else q).move(*c)


def solid_out(q):
    """Its faces turned outward (a closed skin whose rings may have run the other way)."""
    v = np.asarray(q.v, float); vol = sum(np.dot(v[f[0]], np.cross(v[f[j]], v[f[j + 1]])) for f in q.f for j in range(1, len(f) - 1)); q.f = [tuple(reversed(f)) for f in q.f] if vol < 0 else q.f; return q


def bottle(x, y, z, r, l, glass, liquid, cap=BRASS, axis='x', fill=0.7):
    """A glass flask in a metal cage; `liquid` shows in it."""
    q = turned([(-l / 2, 0.05, cap), (-l / 2, r * 0.8), (-l / 2 + 0.6, r * 1.06), (-l / 2 + 1.0, r * 1.06), (-l / 2 + 1.0, r, liquid), (l / 2 - 1.0, r), (l / 2 - 1.0, r * 1.06, cap), (l / 2 - 0.6, r * 1.06), (l / 2, r * 0.8), (l / 2, 0.05)], 14)
    q.add(*[tube([(-l / 2 + 0.8, r * 1.04 * math.cos(a), r * 1.04 * math.sin(a)), (l / 2 - 0.8, r * 1.04 * math.cos(a), r * 1.04 * math.sin(a))], 0.24, cap, 4) for a in ang(4) + 0.4]); q.add(box((0, 0, r * 0.99), (l * 0.3, r * 0.12, 0.08), on(glass, 0.6)))
    if axis == 'z': q.turn('y', -pi / 2)
    if axis == 'y': q.turn('z', pi / 2)
    return q.move(x, y, z)


def write_weapons(out, name, parts, **kw):
    """`parts()` gives {group: Part} at Q.k."""
    m = Model(); kept = {}
    for li, k in enumerate(Model.LODS):
        Q.k = k
        for g, p in parts().items():
            p, w = p if isinstance(p, tuple) else (p, None)
            if not len(p.f) and g in kept: p, w = kept[g]  # (nothing of it left this far off: as it was one level nearer)
            if len(p.f): m.put(li, g, p, w); kept[g] = (p, w)
    m.save('%s/Weapons%s.bytes' % (out, name), near=lambda n: [n], against=lambda n: [], free=tuple(m.groups), longest=(5.0, 7.0, 10.0), rays=40 if os.environ.get('QUICK') else 72, **kw)
