"""The Singularity's faction, the Infall, in Blender: rock, stars and cultists falling into its hole, in its void metal and its light (white at
the hottest, then pink, then violet; the Pulsar, the Lens and the White Dwarf in the cyan of its rim).
`Tools/Blender/build.sh infall [Debris ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/InfallBlender.cs.

Groups (the pose code places them, round their own middle or joint unless said):
  SmallWell    ball, ring (seen along x), arms (flat, z its pole), chip: also the holes the Void Acolyte and the Graviton hold, and the Implosion's
  Debris       rock0..2, chip0, chip1
  Pulsar       star, hoopa (round z), hoopb (round y), pole (along x from the star's middle), field (the lines from pole to pole, round x)
  Orbiter      shell, eye, lid (the upper one; turned over, the lower), orb
  Collapsar    star, crust0..2 (x out from the star), arc (flat), loop (standing on the star, x out)
  WhiteDwarf   star, ray (along x from the middle), ring (round x)
  VoidAcolyte, Lens   robe (its weight: how far down it hangs), chest, hood: where they stand; sleeve (24 long along x), hand; the Lens's glass
  Graviton     hips, chest, helm: where they stand; pad, swirl; thigh, shin, upper, fore along x from the joint, z the way it bends; boot, fist, palm"""
from shapes import *
from hive import best, far, claw, unit, orient_out, dome
from singularity import BLACK, HOT

PINK = lit(1.0, 0.47, 0.86); VIOLET = lit(0.85, 0.35, 1.0); CYAN = lit(0.50, 0.84, 1.0); WHITE = lit(1.0, 0.98, 1.0); ROSE = lit(1.0, 0.80, 0.96); ICE = lit(0.80, 0.95, 1.0)
GEM = Mat(0.66, 0.36, 0.98, 1.0); GEMLT = Mat(0.88, 0.68, 1.0, 1.0); STONE = Mat(0.36, 0.285, 0.50, 0.14); STONELT = Mat(0.62, 0.50, 0.82, 0.2)
STEEL = Mat(0.50, 0.63, 0.82, 0.9); STEELLT = Mat(0.76, 0.88, 1.0, 1.0); STEELDK = Mat(0.17, 0.23, 0.36, 0.8)


def heat(k):
    """The light of what falls in: white (0), pink, violet, dark (1)."""
    c = [(0, (1.0, 0.97, 0.98)), (0.18, (1.0, 0.82, 0.96)), (0.45, (1.0, 0.50, 0.88)), (0.72, (0.84, 0.36, 1.0)), (1.0, (0.44, 0.17, 0.84))]
    return tuple(float(np.interp(k, [a for a, _ in c], [b[i] for _, b in c])) for i in range(3))


def section(w, h, c):
    """A ring's bevelled section: half as wide as `w` along its axis, `h` thick, its corners cut by `c`."""
    if far(): return [(-w, -h), (w, -h), (w, h), (-w, h)]
    return [(-w, -h + c), (-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c)]


def hooped(r, prof, m, n=40, a=(0.0, tau), least=10, ry=None, taper=None):
    """A machined ring round x with the section `prof` (along x, out from `r`); part of one between the angles `a`; an oval with `ry`. `m`: one, or
    `m(j)` for the section's j-th side."""
    full = a[1] - a[0] > tau - 1e-6; k = sides(n, least); T = a[0] + (a[1] - a[0]) * np.arange(k if full else k + 1) / k; s = len(prof); mx, mo = np.mean(prof, 0); ry = ry or r
    grow = lambda t: 1.0 if taper is None else taper((t - a[0]) / (a[1] - a[0]))
    v = [(mx + (x - mx) * grow(t), (ry + mo + (o - mo) * grow(t)) * math.cos(t), (r + mo + (o - mo) * grow(t)) * math.sin(t)) for t in T for x, o in prof]; f, mm = [], []
    for i in range(len(T) if full else len(T) - 1):
        for j in range(s): e = (i + 1) % len(T); f.append((i * s + j, i * s + (j + 1) % s, e * s + (j + 1) % s, e * s + j)); mm.append(m(j) if callable(m) else m)
    if not full: f += [tuple(range(s)), tuple((len(T) - 1) * s + j for j in range(s))]; mm += [m(0) if callable(m) else m] * 2
    ends = [np.array([0, -math.sin(t), math.cos(t)]) * q for t, q in ((T[0], -1), (T[-1], 1))]
    def out(c):
        t = math.atan2(c[2] / r, c[1] / ry); return c - np.array([mx, (ry + mo) * math.cos(t), (r + mo) * math.sin(t)])
    q = Part(v, f, mm)
    if full: return orient(q, out)
    b = Part(v, f[:-2], mm[:-2]); orient(b, out); caps = [Part(v, [f[-2 + i]], [mm[-1]]) for i in (0, 1)]
    for c, d in zip(caps, ends): orient(c, lambda p, d=d: d)
    return b.add(*caps)


def onring(q, t, r, x=0.0, ry=None):
    """A small part made with z out and x along the ring's axis, moved onto it at the angle t."""
    return q.aim((x, (ry or r) * math.cos(t), r * math.sin(t)), (1, 0, 0), (0, math.cos(t), math.sin(t)))


# --- Rock -----------------------------------------------------------------------------------------------------------------

def shard(r, seed, n, planes=(), bev=0.5, m=STONE, edge=STONELT, cut=VIOLET, jit=0.42, dent=0.2):
    """A chiselled boulder cut by `planes` (the way in, how far from the middle): its broken faces are `cut`."""
    n = R(n, 9); g = np.random.RandomState(seed); i = np.arange(n) + 0.5; ph = np.arccos(1 - 2 * i / n); th = pi * (1 + 5 ** 0.5) * i + seed
    d = np.stack([np.sin(ph) * np.cos(th), np.sin(ph) * np.sin(th), np.cos(ph)], 1) + g.randn(n, 3) * jit * 0.4; d /= np.linalg.norm(d, axis=1)[:, None]; bm = bmesh.new()
    for v in d * np.broadcast_to(np.asarray(r, float), 3) * (1 - dent * g.rand(n)[:, None]): bm.verts.new(v)
    h = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({v for v in h['geom_interior'] + h['geom_unused'] if isinstance(v, bmesh.types.BMVert)}), context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(22), verts=bm.verts, edges=bm.edges)
    for way, off in planes:
        way = unit(way); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=way * off, plane_no=-way, clear_outer=True)
        for f in bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])['faces']: f.material_index = 2
    if bev > 0 and fine(): bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bev, offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True, material=1)
    bm.verts.index_update(); q = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [(m, edge, cut)[f.material_index] for f in bm.faces]); bm.free()
    return orient_out(q, q.v.mean(0))


def crystal(at, way, long, r, m=GEM, tip=GEMLT, n=6):
    """A six-sided spar, its point paler."""
    way = unit(way); q = lathe([(-0.12 * long, r * 0.72), (0.62 * long, r), (long, r * 0.06)], m, n / Q.k if not far() else 4 / Q.k, False, True, 4)
    q.paint(lambda c, w: tip if c[0] > 0.62 * long else w); return q.aim(at, way, (0, 0, 1) if abs(way[2]) < 0.9 else (1, 0, 0))


def debris():
    """A piece of a broken world, split open on the violet fire inside it, crystals grown in the breaks; two chips of it drift along."""
    CUT = lit(0.60, 0.24, 0.92, ink=True); FIRE = lit(1.0, 0.74, 1.0)
    def stone(seed, r, p1, p2, spars, turn):
        a, b = unit(p1), unit(p2); q = Part(); g = 1.1
        for k, (way, more) in enumerate(((a, ()), (-a, ((b, g),)), (-a, ((-b, g),)))):  # three pieces of one boulder, a finger apart
            c = shard(np.array(r) * 0.94, seed, 24, ((way, g),) + more, 0.9, STONE.mix(STONELT, 0.25 * (k == 1)), cut=CUT); q.add(c.move(*(way * 1.3 + (np.array(more[0][0]) * 1.3 if more else 0))))
        q.add(ball((0, 0, 0), np.array(r) * 0.60, FIRE.but(bias=-5.0), 13, 8))
        for i, (at, way, l, w) in enumerate(spars if not far() else spars[:2]): q.add(crystal(at, way, l, w))
        return q.turn('z', turn)
    s0 = [((2, 11, 8), (0.1, 0.75, 0.65), 11, 2.7), ((6, 10, 7), (0.55, 0.65, 0.45), 8, 2.1), ((-3, 12, 6), (-0.35, 0.85, 0.35), 7.5, 1.9)]
    s1 = [((10, -3, 9), (0.7, -0.15, 0.7), 11, 2.8), ((12, 1, 5), (0.95, 0.15, 0.25), 7.5, 2.0), ((7, -8, 8), (0.4, -0.65, 0.6), 8, 2.1)]
    s2 = [((-9, -7, 8), (-0.6, -0.5, 0.65), 12, 2.8), ((-11, -2, 7), (-0.85, 0.1, 0.5), 8, 2.2), ((-5, -11, 5), (-0.25, -0.9, 0.35), 7.5, 1.9)]
    q = dict(rock0=stone(3, (18, 16, 16), (0.35, 0.9, 0.3), (0.9, -0.2, 0.45), s0, 0.0), rock1=stone(11, (17, 17, 15.5), (0.9, 0.25, 0.4), (0.1, 0.9, -0.45), s1, 0.6), rock2=stone(23, (18.5, 15.5, 16), (-0.55, -0.6, 0.6), (0.7, -0.7, 0.2), s2, 1.1))
    q['chip0'] = shard((5.0, 4.4, 4.2), 5, 14, (((0.3, 0.2, 1), -1.6),), 0.45, cut=CUT); q['chip1'] = shard((3.9, 3.6, 3.4), 9, 12, (), 0.4)
    if not far(): q['chip0'].add(crystal((0.6, 0.8, -1.6), (0.2, 0.3, -1), 4.6, 1.2))
    return q, {}


# --- The hole -------------------------------------------------------------------------------------------------------------

def smallwell():
    """A hole 13 across its half: black, the light bent round its rim, three arms of what falls in winding down to it."""
    r = 13.0
    def ring(): return Part().add(hoop((0, 0, 0), (1, 0, 0), r * 1.05, 0.95 if not far() else 1.2, on(HOT, 3.0), 46, 5 if not far() else 3), hoop((-0.6, 0, 0), (1, 0, 0), r * 1.20, 0.5, on(PINK.but(alpha=0.75), 1.0), 44, 4) if fine() else Part())
    def arms():
        q = Part(); n = 22 if best() else 14 if fine() else 7; C = (-1.0, -0.55, 0.1, 1.0) if not far() else (-1.0, 0.0, 1.0)
        for k in range(3):
            U = np.linspace(0, 1, n); v, f, m = [], [], []
            for u in U:
                a = k * tau / 3 - 2.75 * u; rr = r * (1.25 + 1.33 * u ** 1.05); w = r * (0.05 + 0.42 * math.sin(pi * min(1, 0.06 + 0.94 * u ** 0.62)) ** 0.9) * (1 - 0.25 * u)
                for c in C: v.append(((rr + w * c) * math.cos(a), (rr + w * c) * math.sin(a), 1.5 * (1 - c * c) * (1 - 0.6 * u)))
            for i in range(n - 1):
                for j in range(len(C) - 1):
                    u, c = (U[i] + U[i + 1]) / 2, (C[j] + C[j + 1]) / 2; f.append((i * len(C) + j, i * len(C) + j + 1, (i + 1) * len(C) + j + 1, (i + 1) * len(C) + j))
                    m.append(lit(*heat(min(1, 0.02 + 0.80 * u + 0.20 * max(0, c))), alpha=round(max(0.2, (1.0 - 0.55 * u ** 2) * (1.0 if c < 0.3 else 0.72)) * 12) / 12))
            q.add(orient(Part(v, f, m), lambda c: (0, 0, 1)))
        if fine():  # a veil of dust between them
            k = sides(48, 20); B = (1.24, 1.55, 1.95, 2.35); v = [(r * b * math.cos(tau * i / k), r * b * math.sin(tau * i / k), -0.8) for i in range(k) for b in B]; f = [(i * 4 + j, i * 4 + j + 1, (i + 1) % k * 4 + j + 1, (i + 1) % k * 4 + j) for i in range(k) for j in range(3)]
            q.add(orient(Part(v, f, [lit(0.70, 0.30, 0.95, alpha=(0.34, 0.20, 0.09)[j], bias=-1.0) for i in range(k) for j in range(3)]), lambda c: (0, 0, 1)))
        return q
    return dict(ball=ball((0, 0, 0), r, BLACK, 34, 18), ring=ring(), arms=arms(), chip=shard((2.6, 2.1, 2.0), 7, 11, (), 0.3)), {}


# --- The stars ------------------------------------------------------------------------------------------------------------

def winding(r, turns, w, m, a0=0.0, u0=0.10, u1=0.90, n=26, lift=0.12):
    """A ribbon of light wound over a ball from one pole (-x) to the other."""
    k = 26 if best() else 15 if fine() else 8; U = np.linspace(u0, u1, k); at = lambda u, o: (r + lift) * np.array([-math.cos(pi * u), math.sin(pi * u) * math.cos(a0 + turns * tau * u + o / max(0.25, math.sin(pi * u))), math.sin(pi * u) * math.sin(a0 + turns * tau * u + o / max(0.25, math.sin(pi * u)))])
    G = [[at(u, s * w * math.sin(pi * (u - u0) / (u1 - u0)) ** 0.6) for s in (-1, 0, 1)] for u in U]
    return orient_out(surf(np.array(G), on(m, 1.0), 0.1), (0, 0, 0))


def pulsar():
    """A neutron star hung in two turned hoops like an old navigator's sphere: light winding round it from pole to pole, a lamp at each where its
    beams leave, and the lines of its field when it lights them."""
    SEA = Mat(0.30, 0.58, 0.88, 1.0); r = 11.5
    def star():
        q = ball((0, 0, 0), r, SEA, 26, 15).turn('y', pi / 2)
        for i in range(3): q.add(winding(r, 0.55, 0.30, ICE if i else WHITE, i * tau / 3))
        for s in (-1, 1): q.add(lathe([(r * 0.90, 5.4), (r * 0.99, 5.0), (r * 1.06, 3.2)], STEELDK.but(bias=1.2), 16, False, False).scale(s, 1, 1))
        return q
    def hoop_(rr, w, h, lamps, ticks):
        LINE = CYAN.but(bias=0.4); q = hooped(rr, section(w, h, 0.45), lambda j: STEELLT if j in (4, 6) else STEEL, 56, least=14)
        if fine(): q.add(*[hoop((s * (w + 0.02), 0, 0), (1, 0, 0), rr, 0.30, on(CYAN, 1.0), 48, 4) for s in (-1, 1)])  # a lit line let into each side
        if best():
            for i in range(ticks): t = tau * i / ticks; q.add(onring(box((0, 0, 0), (w * (0.95 if i % 3 == 0 else 0.55), 0.22, 0.25), on(STEELDK if i % 3 else ICE, 1.0)), t, rr + h + 0.05))
        for t in lamps: q.add(onring(lathe([(-1.7, 1.7), (-1.3, 2.2), (1.3, 2.2), (1.9, 1.5)], STEELLT.but(bias=0.8), 12, True, True, 5).turn('y', -pi / 2), t, rr), *([onring(ball((0, 0, 2.4), (1.1, 1.1, 0.8), on(ICE, 1.6), 8, 5), t, rr)] if fine() else []))
        return q
    def pole():
        q = lathe([(r * 1.0, 3.5), (r * 1.10, 3.9), (13.6, 3.2), (16.2, 2.5), (17.4, 3.1), (19.0, 3.3), (19.8, 2.5)], STEELDK, 16, False, False); q.paint(lambda c, m: STEEL if c[0] > 16.2 else m)
        q.add(ball((19.6, 0, 0), (2.3, 2.5, 2.5), on(CYAN, 1.0), 12, 7))
        if fine():
            q.add(ball((20.9, 0, 0), (1.3, 1.3, 1.3), on(WHITE, 1.6), 8, 5), hoop((17.9, 0, 0), (1, 0, 0), 3.2, 0.42, on(STEELLT, 0.8), 18, 4))
            for i in range(3): a = i * tau / 3 + 0.5; q.add(plate([(-0.35, 2.4), (0.35, 2.4), (0.35, 5.6), (-0.35, 4.6)], 4.4, STEEL, 0.15).move(16.6, 0, 0).turn('x', a))
        return q
    def field():  # r = L sin^2 of the angle from the pole
        q = Part(); k = 20 if best() else 12 if fine() else 8
        for i in range(6 if not far() else 4):
            L = 25.0 if i % 2 == 0 else 19.0; T = np.linspace(0.62 if i % 2 == 0 else 0.72, pi - (0.62 if i % 2 == 0 else 0.72), k); a = i * tau / (6 if not far() else 4); p = np.stack([L * np.sin(T) ** 2 * np.cos(T), L * np.sin(T) ** 3 * math.cos(a), L * np.sin(T) ** 3 * math.sin(a)], 1)
            q.add(tube(p, 0.42 * np.sin(T) + 0.12, CYAN.but(alpha=0.55), 4, least=3, up=(0, -math.sin(a), math.cos(a))))
        return q
    a = hoop_(17.0, 1.5, 0.85, (0, pi), 48).turn('y', pi / 2).turn('z', pi / 2); b = hoop_(20.6, 1.3, 0.80, (pi / 2, -pi / 2), 54).turn('z', pi / 2)
    return dict(star=star(), hoopa=a, hoopb=b, pole=pole(), field=field()), {}


def orbiter():
    """An idol of void metal round one great eye: six plates drawn up into horns, light in the seams between them, a drop below like a plumb bob's."""
    NIGHT = Mat(0.165, 0.115, 0.26, 0.85); NIGHTLT = Mat(0.42, 0.28, 0.62, 0.9); r = 13.2; TIP = lit(0.95, 0.62, 1.0)
    def shell():
        q = ball((0, 0, 0), r - 1.3, VIOLET.but(ink=True, bias=-0.6) if not far() else NIGHT, 20, 11)
        for i, a in enumerate((0.84, 1.80, 2.72, -2.72, -1.80, -0.84)):
            d = np.array([math.cos(a), math.sin(a), 0.0]); q.add(dome((0, 0, 0), (r, r, r), NIGHT, (a - 0.42, a + 0.42), (-0.10, 1.34), 8, 7, 1.5, NIGHT, NIGHTLT if fine() else None, 0.42))
            h = [d * 10.6 + (0, 0, 8.0), d * 15.6 + (0, 0, 10.6), d * 19.6 + (0, 0, 15.2), d * 20.4 + (0, 0, 21.0)]
            q.add(claw(h, 3.7, NIGHTLT, n=8, steps=8).paint(lambda c, m, d=d: TIP if c[2] > 16.6 else m))
            if best(): q.add(hoop(d * 13.2 + (0, 0, 9.4), d * 0.8 + (0, 0, 0.5), 3.5, 0.5, on(GOLD, 0.9), 16, 4), stud(d * r * 0.86 + (0, 0, r * 0.52), d * 0.86 + (0, 0, 0.52), 0.9, VIOLET, 1.6))
        q.add(dome((0, 0, 0), (r, r, r), NIGHT, (-0.36, 0.36), (0.72, 1.34), 6, 5, 1.5, NIGHT, NIGHTLT if fine() else None, 0.42))  # its brow
        q.add(lathe([(11.0, 3.4), (12.8, 2.8), (14.0, 1.5), (14.3, 0.1)], NIGHTLT.but(bias=0.6), 12, False, False).turn('y', -pi / 2))  # a cap over the crown
        q.add(skin([oval(0, 0, z, k, k, sides(24, 8)) for z, k in ((-18.2, 0.2), (-15.4, 2.2), (-13.6, 3.2), (-11.6, 7.4), (-7.6, 11.2), (-3.4, 13.2), (-1.4, 13.5))], NIGHT, False, False).paint(lambda c, m: NIGHTLT if c[2] < -13.4 else m))
        for z, k in ((-1.2, 13.5), (-7.6, 11.3)) if fine() else ((-1.2, 13.5),): q.add(hoop((0, 0, z), (0, 0, 1), k, 0.62, on(GOLD, 0.8), 34, 5 if not far() else 3))
        if best(): q.add(*[stud((12.7 * math.cos(a), 12.7 * math.sin(a), -4.4), (math.cos(a), math.sin(a), -0.35), 0.8, VIOLET, 1.6) for a in np.arange(12) * tau / 12 + 0.26])
        return q
    def eye():  # looking along x, its middle at 0
        BALL = Mat(0.93, 0.80, 1.0, 1.0); q = ball((0, 0, 0), 7.2, BALL, 22, 13).turn('y', pi / 2); at = lambda rr, o=0.0: (math.sqrt(max(0.0, 7.2 ** 2 - rr * rr)) + o, rr)
        q.add(lathe([at(5.0, 0.12), at(4.0, 0.2), at(2.6, 0.25)], on(VIOLET, 1.4), 22, False, False), lathe([at(2.7, 0.3), at(1.4, 0.35), at(0.05, 0.4)], on(PINK, 1.8), 16, False, False))
        q.add(plate([(-1.15, 0), (0, -4.6), (1.15, 0), (0, 4.6)], 0.3, on(BLACK, 2.4)).warp(lambda x, y, z: (x + at(min(7.0, math.hypot(y, z)), 0.75)[0], y, z)))
        if best(): q.add(*[tube([(*at(2.8, 0.35)[:1], 2.8 * math.cos(a), 2.8 * math.sin(a)), (*at(4.7, 0.3)[:1], 4.7 * math.cos(a), 4.7 * math.sin(a))], [0.10, 0.34], on(ROSE, 2.0), 3, least=3, up=(1, 0, 0)) for a in np.arange(14) * tau / 14])
        if not far(): q.add(ball((6.7, 2.0, 2.6), (0.6, 1.1, 1.1), on(WHITE, 3.0), 7, 4))
        return q
    def lid():  # over the eye, its edge level with the middle
        n, k = R(13, 6), R(7, 3); g = np.array([[(8.3 * math.cos(b) * math.cos(a), 8.3 * math.sin(a), 8.3 * math.sin(b) * math.cos(a)) for a in np.linspace(-1.30, 1.30, n)] for b in np.linspace(1.75, 0.0, k)])
        q = surf(g, NIGHTLT, 0.9, NIGHT, False, (0, 0, 0), walls='b' if not far() else ''); q.add(tube(g[-1], 0.55, on(GOLD, 0.9), 5, least=3)) if fine() else None; return q
    def orb():
        q = ball((0, 0, 0), 7.4, Mat(0.80, 0.36, 1.0, 0.8), 18, 11).turn('y', pi / 2)
        if not far(): q.add(*[winding(7.4, 0.45, 0.34, ROSE if i else WHITE, i * pi) for i in range(2)])
        else: q.add(ball((1.2, 0, 3.4), (4.4, 4.4, 4.4), on(ROSE, 1.0), 6, 4))
        q.add(hooped(11.0, section(0.40, 0.90, 0.3), Mat(0.86, 0.66, 1.0, 0.9), 34, least=10).turn('y', pi / 2)); return q
    return dict(shell=shell(), eye=eye(), lid=lid(), orb=orb()), {}


def collapsar():
    """A dying star in the last of its crust: slabs of cooled dark afloat over pink fire, loops of it leaping between them, what it has thrown off
    falling back in two streams."""
    FIRE = Mat(0.98, 0.45, 0.80, 0.25); r = 16.8
    def star():
        q = ball((0, 0, 0), r, FIRE, 30, 17)
        for i in range(6 if not far() else 3): q.add(winding(r, 0.55, (0.13, 0.24, 0.10)[i % 3], (ROSE, WHITE, lit(1.0, 0.24, 0.62))[i % 3 if not far() else 1], i * pi / (3 if not far() else 1.5), 0.06, 0.94).turn('y', 1.1))
        return q
    def crust(i):
        s = (8.6, 7.4, 6.2)[i]; CUT = lit(1.0, 0.42, 0.80, ink=True); q = shard((3.9, s, s * (0.92, 1.05, 0.98)[i]), 31 + 7 * i, 22, (((1, 0, 0), -1.5),), 0.7, STONE.mix(Mat(0.42, 0.16, 0.42), 0.45), STONELT.mix(Mat(0.8, 0.4, 0.75), 0.35), CUT, 0.5, 0.22)
        if fine():
            T = q.tree(); q.add(crack(T, [(-s * 0.72, s * 0.30), (-s * 0.15, 0.05 * s), (s * 0.25, s * 0.28), (s * 0.72, 0.0)], PINK, 0.62, 1.4, (60, 0, 0), 0.5, i), crack(T, [(-s * 0.15, 0.05 * s), (0.05 * s, -s * 0.66)], PINK, 0.5, 1.4, (60, 0, 0), 0.5, i + 5))
        return q
    def arc():  # a stream of fire three fifths of the way round, thinning at both ends
        n = 44 if best() else 26 if fine() else 13; U = np.linspace(0, 1, n); C = (-1.0, -0.3, 0.4, 1.0) if not far() else (-1.0, 1.0); v, f, m = [], [], []
        for u in U:
            a = 4.3 * u; w = 2.3 * math.sin(pi * min(1, 0.04 + 0.96 * u ** 0.7)) ** 0.8 + 0.1; rr = 29.2 + 1.4 * math.sin(3 * a)
            for c in C: v.append(((rr + w * c) * math.cos(a), (rr + w * c) * math.sin(a), 0.8 * (1 - c * c) + 0.7 * math.sin(2 * a)))
        k = len(C)
        for i in range(n - 1):
            for j in range(k - 1): u = (U[i] + U[i + 1]) / 2; c = (C[j] + C[j + 1]) / 2; f.append((i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j)); m.append(lit(*heat(min(1, 0.10 + 0.9 * abs(u - 0.62) + 0.22 * max(0, c))), alpha=round(max(0.25, 1.0 - 1.1 * abs(u - 0.62)) * 12) / 12))
        q = Part(v, f, m); return orient(q, lambda c: (0, 0, 1)).add(orient(Part(np.array(v) - (0, 0, 0.1), f, m), lambda c: (0, 0, -1)))
    def loop():  # fire leaping off it and back
        k = 23 if best() else 13 if fine() else 6; U = np.linspace(0, 1, k); P = np.array([(-2.5 + 10.5 * math.sin(pi * u), -6.6 * math.cos(pi * u) * (1 + 0.25 * math.sin(pi * u)), 2.0 * math.sin(tau * u)) for u in U]); q = tube(P, 1.0 + 0.7 * np.sin(pi * U), PINK, 6, least=3, up=(0, 0, 1))
        if fine(): q.add(tube(P + (0.25, 0, 0), 0.5 + 0.45 * np.sin(pi * U), on(WHITE, 1.4), 4, up=(0, 0, 1)))
        return q
    return dict(star=star(), crust0=crust(0), crust1=crust(1), crust2=crust(2), arc=arc(), loop=loop()), {}


def whitedwarf():
    """A star burnt down to a diamond: a cut stone with light along its edges, six long points, a fine ring round it."""
    ICES = (Mat(0.66, 0.84, 0.98, 1.0), Mat(0.50, 0.72, 0.95, 1.0), Mat(0.34, 0.56, 0.88, 1.0)); r = 13.0
    def star():
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        if fine(): bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.55, offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True, material=1)
        bm.verts.index_update(); q = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [None if f.material_index == 0 else WHITE.but(ink=True) for f in bm.faces]); bm.free()
        q.m = [m or ICES[int(rnd(*np.round(q.v[list(f)].mean(0), 2)) * 2.99)] for f, m in zip(q.f, q.m)]; return orient_out(q, (0, 0, 0))
    def spike(x0, x1, long, w):  # four-sided, light and dark by turns
        P = [(x0, w * 0.55), (x1, w), (long, 0.03)]; t = np.arange(4) * pi / 2; q = skin([np.stack([np.full(4, a), k * np.cos(t), k * np.sin(t)], 1) for a, k in P], ICES[0], False, False); q.m = [ICES[0].mix(WHITE, 0.7, glow=False) if i % 4 % 2 == 0 else ICES[2] for i in range(len(q.f))]
        return q
    def ring():
        q = hooped(r * 1.38, section(0.5, 0.75, 0.25), lambda j: STEELLT if not far() else ICE.but(ink=True), 46, least=12)
        if fine(): q.add(hooped(r * 1.54, section(0.25, 0.28, 0.1), CYAN.but(ink=True), 40, least=12))
        for i in range(8 if not far() else 4): t = tau * i / (8 if not far() else 4); big = 1.0 if i % 2 == 0 else 0.62; q.add(onring(ball((0, 0, 0), (1.5 * big, 1.7 * big, 2.5 * big), ICE.but(ink=True, bias=0.8), 4 / Q.k, 2 / Q.k), t, r * 1.45))
        return q
    return dict(star=star(), ray=spike(r * 0.55, r * 0.78, 26.0, 4.4), ring=ring()), {}


# --- The cultists ---------------------------------------------------------------------------------------------------------

def cowl(m, void, trim, tip, wide=1.0, trim_r=0.62):
    """A deep hood looking along x, the face's middle at 0, its peak along `tip` behind."""
    n, st = R(28, 8), R(14, 5); path = [(7.0, 0, -0.4), (4.6, 0, 0.3), (0.4, 0, 0.9), (-4.0, 0, 2.2)] + list(tip); W = [6.5, 7.4, 7.9, 6.6, 4.4, 2.3, 0.3]; H = [7.4, 8.3, 8.6, 7.2, 4.6, 2.4, 0.3]
    P = smooth_path(path, st); u = np.linspace(0, 1, st); k = np.linspace(0, 1, len(path)); W = np.interp(u, k, W) * wide; H = np.interp(u, k, H); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; y = np.array([0, 1.0, 0]); rows = []
    for i in range(st):
        up = np.cross(d[i], y); up = up if up @ (0.35, 0, 1) > 0 else -up; row = []
        for j in range(n):
            a = tau * j / n; c, q = math.cos(a), math.sin(a); f = 1 + 0.045 * math.sin(a * 5 + 8 * u[i]) * ss(0.08, 0.35, u[i]) * fine(); lean = (2.2 * max(0, q) ** 2 - 1.9 * max(0, -q) ** 1.5) * (1 - ss(0, 0.28, u[i]))
            row.append(P[i] + y * W[i] * c * f + up * H[i] * q * f * (1 + 0.14 * max(0, q) ** 6) + np.array([lean, 0, 0]))
        rows.append(row)
    rows = np.array(rows); q = surf(rows, m, closed=True, mid=P); lip = rows[0]; mid = lip.mean(0)
    inn = [mid + (lip - mid) * 0.90 + (-0.2, 0, 0), mid + (lip - mid) * 0.80 + (-4.2, 0, 0)]; q.add(orient(skin(inn, void, False, False), lambda c: (1.0, *(-(c - mid)[1:] * 0.3))))  # the dark in it
    q.add(orient(Part(np.vstack([inn[1], inn[1].mean(0)[None]]), [(j, (j + 1) % n, n) for j in range(n)], void), lambda c: (1, 0, 0)))
    q.add(tube(lip + (0.1, 0, 0), trim_r, on(trim, 1.0), 6, closed=True, up=(1, 0, 0), least=3)); return q


def robe(prof, m, inner, trim, tear, seed, teeth, fold=0.075, band_=None):
    """To the floor, its hem in rags, the last of it dyed `band_`."""
    n, rows = (R(46, 22), R(13, 7)) if not far() else (13, 4); g = cloak(prof, tear, seed, teeth, fold, rows, n); q = surf(g, m, 0.7, inner if not far() else None, True, middle(g), wall=trim)
    if band_: q.m = [band_ if i < (rows - 1) * n and i // n == rows - 2 else w for i, w in enumerate(q.m)]
    return q


def sleeve_(r0, r1, m, inner, trim):
    """24 long along x, bent past its middle by the pose; its mouth droops to +z."""
    if not far(): return straight_sleeve(r0, r1, m, inner, trim, 12, 2.8, 11)
    return tube([(0, 0, 0), (7, 0, 0), (12, 0, 0), (17, 0, 0), (24, 0, 0.8)], [r0 * 0.8, r0, (r0 + r1) * 0.45, r1 * 0.8, r1 * 1.1], m, 5, False, True, least=5)


def spread(m, nail):
    """An open right hand from the wrist, fingers along x, its palm to +z, its thumb at +y."""
    if far(): return ball((3.2, 0.4, 0), (4.2, 2.4, 1.4), m, 5, 3)
    q = Part().add(ball((2.0, 0, 0), (2.7, 2.2, 1.2), m, 11, 7), lathe([(-2.5, 1.5), (0.4, 1.35)], m, 8, True, False))
    for y, l, a in ((-1.75, 3.9, -0.22), (-0.62, 4.9, -0.07), (0.55, 5.0, 0.06), (1.65, 4.3, 0.20)):
        o = np.array([3.7, y, 0.1]); d = np.array([math.cos(a), math.sin(a), 0]); q.add(tube(smooth_path([o, o + d * l * 0.55 - (0, 0, 0.25), o + d * l + (0, 0, 0.8)], R(6, 4)), np.linspace(0.68, 0.42, R(6, 4)), m, 6, least=4), claw([o + d * l * 0.88 + (0, 0, 0.55), o + d * (l + 1.0) + (0, 0, 1.0), o + d * (l + 1.7) + (0, 0, 1.9)], 0.46, nail, n=5, steps=3))
    return q.add(tube(smooth_path([(1.0, 1.7, 0.2), (2.4, 3.6, 0.9), (4.2, 4.2, 1.8)], R(6, 4)), np.linspace(0.85, 0.45, R(6, 4)), m, 6, least=4))


def closed(m, plate_=None, s=1.0):
    """A right hand shut round a rod along y at (3.2, 0, 0), its wrist at 0 behind; knuckles ahead."""
    if far(): return ball((2.8, 0, 0), (3.2, 2.9, 2.7), m, 6, 4).scale(s)
    q = Part().add(ball((2.0, 0, 0.5), (2.8, 2.7, 2.2), m, 11, 7), lathe([(-2.5, 1.7), (0.6, 1.6)], m, 8, True, False))
    for i, y in enumerate((-2.0, -0.68, 0.64, 1.9)): q.add(tube(smooth_path([(2.4, y, 2.3), (4.9, y, 1.9), (5.9, y, 0.0), (4.9, y, -1.9), (2.9, y, -1.9)], R(9, 5)), 0.86 - 0.06 * (i == 0), m, 6, least=4, up=(0, 1, 0)))
    q.add(tube(smooth_path([(1.4, 2.2, -0.8), (3.4, 2.7, -2.2), (5.0, 1.3, -2.7)], R(6, 4)), 0.88, m, 6, least=4))
    if plate_ is not None: q.add(dome((2.0, 0, 0.6), (3.4, 3.3, 2.8), plate_, (-1.25, 1.25), (0.45, 1.45), 7, 4, 0.6).paint(lambda c, w: w.but(bias=0.8)))
    return q.scale(s)


def crystal_drop(at, r, h, m):
    """A small prism hung point down."""
    return lathe([(-h * 0.45, 0.05), (0, r), (h, 0.05)], m, 6, False, False, 4).turn('y', pi / 2).move(*at)


def mark(kind, m, s=1.0):
    """A sign sewn or cut on cloth, flat across x: the eclipse in its rays, or a star bent into arcs by a lens."""
    q = Part()
    if kind == 'eclipse':
        q.add(hoop((0, 0, 0), (1, 0, 0), 2.1, 0.34, m, 20, 4), ball((0.1, 0, 0), (0.25, 1.35, 1.35), on(BLACK, 3.2), 12, 5))
        if fine(): q.add(*[tube([(0, 2.8 * math.cos(a), 2.8 * math.sin(a)), (0, l * math.cos(a), l * math.sin(a))], [0.34, 0.06], m, 3, least=3, up=(1, 0, 0)) for a, l in ((i * tau / 8, 4.4 if i % 2 == 0 else 3.5) for i in range(8))])
    else:
        q.add(ball((0, 0, 0), (0.3, 0.75, 0.75), m, 8, 4))
        for r, a in ((1.9, 0.95), (3.2, 0.75)) if fine() else ((2.4, 0.9),):
            for c in (0, pi): q.add(tube([(0, r * math.cos(t), r * math.sin(t)) for t in np.linspace(c - a, c + a, R(9, 4))], 0.34 * np.sin(np.linspace(0.25, pi - 0.25, R(9, 4))) + 0.05, m, 4, least=3, up=(1, 0, 0)))
    return q.scale(s)


def tabard(T, half, z0, z1, m, edge, sign, kind, zs):
    """A long strip down the front with bright edges, its foot cut to a point, signs of light on it."""
    c = [[((half - 0.25 * half * v) * w, z0 + (z1 - z0) * v - 2.6 * (1 - abs(w)) * (v > 0.99)) for w in (-1, -0.80, 0, 0.80, 1)] for v in np.linspace(0, 1, R(9, 4))]; q = cloth(T, c, 0.8, 0.7, on(m, 1.2)); e = on(edge, 1.7)
    for i in range(len(c) - 1): q.m[i * 4] = q.m[i * 4 + 3] = e
    for z, k in zs if not far() else zs[:1]: at, out = spot(T, 0, z, 1.15); q.add(mark(kind, on(sign, 2.6), k).aim(at, out))
    return q


SKIN = Mat(0.66, 0.53, 0.76, 0.2); NAIL = Mat(0.20, 0.13, 0.28, 0.6); CLOTH = Mat(0.235, 0.135, 0.33, 0.08); CLOTHLT = Mat(0.42, 0.22, 0.52, 0.1); CLOTHDK = Mat(0.105, 0.065, 0.165, 0.08); PINKTRIM = Mat(0.92, 0.44, 0.80, 0.25)
FACE = lambda q, up=0.30: q.turn('y', -up).move(1.4, 0, 40.6)  # (a head's own frame to where it stands: looking up a little, at you)


def voidacolyte():
    """A cultist of the hole: a ragged violet robe hemmed in pink, a cape cut in points and clasped with a black sun, a tall cowl with only its
    eyes in it, long pale hands cupped round the little hole it feeds."""
    def gown():
        q = robe([(0, 31, 6.6, 8.4, 0), (0.25, 24, 6.5, 7.8, 0), (0.45, 18, 7.7, 8.9, -0.3), (0.75, 8, 11.2, 11.9, -1.5), (1, 0.6, 14.6, 14.4, -3.4)], CLOTH, CLOTHDK, PINKTRIM, 0.34, 2.3, 13, 0.08, CLOTHLT)
        return q.add(tabard(q.tree(), 0.40, 25.5, 4.5, CLOTHDK, PINKTRIM, PINK, 'eclipse', ((14.6, 0.92), (8.4, 0.55))))
    def chest():
        q = Part().add(loft([(21, 0, 6.7, 8.0), (26, 0.2, 7.2, 9.6), (31, 0.2, 7.2, 10.6), (33.5, -0.4, 5.2, 7.4), (35.4, -1.4, 3.6, 4.4)], CLOTHDK, 18, False, True)); n, rows = (R(44, 22), R(9, 5)) if not far() else (12, 3)
        g = cloak([(0, 35.8, 4.6, 5.6, -1.4), (0.35, 33.8, 8.0, 10.8, -0.2), (0.7, 30.4, 10.0, 13.6, -0.3), (1, 25.0, 11.2, 14.8, -0.8)], 0.42, 4.7, 11, 0.04, rows, n, (0.0, 0.05), 0.25)
        q.add(surf(g, CLOTHLT, 0.7, CLOTHDK if not far() else None, True, middle(g), wall=PINKTRIM), hem(np.concatenate([g, g[:, :1]], 1), 0.46, on(PINKTRIM, 0.8)) if not far() else Part())
        q.add(band(20.6, 6.9, 8.2, 1.3, 0.7, GOLDDK.but(bias=0.6), 2.1, 24)) if not far() else None
        C = (9.8, 0, 32.4); q.add(lathe([(-0.8, 3.3), (0.5, 3.3), (1.2, 2.6), (1.0, 2.1)], on(GOLD, 2.0), 18, False, False, 6).aim(C, (1, 0, 0.55)), ball((0, 0, 0), (1.5, 2.3, 2.3), on(BLACK, 2.6), 14, 7).aim(np.array(C) + (0.3, 0, 0.2), (1, 0, 0.55)))
        if best(): q.add(*[tube(smooth_path([(9.4, s * 3.0, 32.8), (9.8, s * 6.6, 31.2), (7.4, s * 10.0, 33.0)], 8), 0.36, on(GOLD, 2.4), 4) for s in (-1, 1)])
        if fine(): q.add(tube([(7.0, -5.0, 20.4), (8.6, -5.6, 15.4), (9.4, -5.8, 12.6)], 0.32, on(GOLD, 1.4), 4, up=(0, 1, 0)), ball((9.6, -5.8, 11.0), (1.6, 1.6, 1.6), VIOLET.but(ink=True, bias=1.4), 9, 6), hoop((9.6, -5.8, 11.0), (0.3, 0.3, 1), 2.4, 0.26, on(GOLD, 1.6), 14, 3))
        return q
    def head():
        q = cowl(CLOTH, VOID, PINKTRIM, ((-8.0, 0, 6.4), (-11.0, 0, 11.6), (-12.4, 0, 17.6)), 0.94); q.add(eyes(ROSE, 2.6, 0.2, 5.6, 2.15, 1.35, 0.38, 1.0, 0))
        if best(): q.add(tube(smooth_path([(7.6, 0, 8.4), (2.0, 0, 10.2), (-4.0, 0, 11.4), (-8.4, 0, 13.2)], 12), 0.30, on(PINKTRIM, 1.0), 4, up=(0, 1, 0)))
        return FACE(q.scale(0.95), 0.58)
    drop = lambda x, y, z: min(1.0, max(0.0, (27.0 - z) / 27.0))
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.7, 5.6, CLOTH, VOID, PINKTRIM), hand=spread(SKIN, NAIL)), dict(robe=drop, sleeve=past_elbow())


def lens():
    """A pilgrim of the lens in steel-blue wool: a glass taller than it is, set in a claw-footed ring of steel and carried by the bar behind it, the
    stars it looks at drawn out into arcs; a loupe for one eye, spare glasses at its belt."""
    WOOL = Mat(0.175, 0.24, 0.37, 0.08); WOOLLT = Mat(0.30, 0.41, 0.58, 0.1); WOOLDK = Mat(0.075, 0.105, 0.175, 0.08); TRIM = Mat(0.52, 0.80, 0.95, 0.4); GLOVE = Mat(0.27, 0.32, 0.44, 0.35)
    def gown():
        q = robe([(0, 31, 6.8, 8.8, 0), (0.25, 24, 6.8, 8.4, 0), (0.45, 18, 7.9, 9.4, -0.2), (0.75, 8, 10.6, 11.8, -1.0), (1, 0.6, 13.0, 13.8, -2.2)], WOOL, WOOLDK, TRIM, 0.16, 1.3, 9, 0.06, WOOLLT)
        return q.add(tabard(q.tree(), 0.42, 25.5, 5.0, WOOLDK, TRIM, CYAN, 'lens', ((14.4, 1.0), (8.2, 0.6))))
    def chest():
        q = Part().add(loft([(21, 0, 7.0, 8.6), (26, 0.2, 7.5, 10.0), (31, 0.2, 7.5, 11.0), (33.8, -0.4, 5.6, 7.8), (35.6, -1.4, 3.8, 4.6)], WOOLDK, 18, False, True)); n, rows = (R(44, 22), R(9, 5)) if not far() else (12, 3)
        g = cloak([(0, 36.0, 4.8, 5.8, -1.4), (0.35, 34.2, 8.4, 11.4, -0.2), (0.7, 31.2, 10.4, 14.2, -0.2), (1, 27.0, 11.4, 15.0, -0.6)], 0.05, 4.7, 8, 0.03, rows, n, (0.0, 0.05), 0.25)
        q.add(surf(g, WOOLLT, 0.7, WOOLDK if not far() else None, True, middle(g), wall=TRIM), hem(np.concatenate([g, g[:, :1]], 1), 0.50, on(TRIM, 0.8)) if not far() else Part())
        if not far():
            q.add(band(20.4, 7.2, 8.8, 1.6, 0.8, LEATHER_.but(bias=0.6), 2.1, 24), box((8.4, 0, 20.4), (0.6, 1.9, 1.9), on(STEELLT, 1.6), 0.4))
            for i, y in enumerate((-6.4, -4.4, 5.4) if best() else (-5.4, 5.4)):  # spare glasses
                at = np.array([6.6 if abs(y) > 5 else 7.6, y, 15.6 - 0.8 * (i % 2)]); q.add(tube([at + (-0.4, 0, 4.4), at + (0.2, 0, 1.9)], 0.28, on(STEELLT, 1.6), 4, up=(0, 1, 0)), hoop(at + (0.4, 0, 0), (1, 0, 0.1), 1.8, 0.42, on(STEELLT, 1.6), 14, 4), ball(at + (0.4, 0, 0), (0.35, 1.6, 1.6), on(CYAN, 1.4), 9, 4))
        if fine(): q.add(*[tube(smooth_path([(9.2, k * 0.6, 33.4), (9.6, k * 3.6, 31.4), (8.6, k * 7.0, 32.0), (6.0, k * 9.6, 33.6)], 10), 0.42, on(STEELLT, 2.0), 4) for k in (-1, 1)])  # a chain across the cape, a small prism hung from it
        q.add(crystal_drop((10.4, 0, 30.6), 1.7, 3.4, on(ICE, 2.6)))
        return q
    def head():
        q = cowl(WOOL, VOID, TRIM, ((-8.2, 0, 4.8), (-12.0, 0, 5.6), (-15.0, 0, 3.6)), 1.0); g = eyes(ICE, 2.6, 0.3, 5.6, 2.1, 1.25, 0.32, 1.0, 0.0); q.add(g.drop(lambda c: c[1] < 0))
        q.add(lathe([(3.2, 2.5), (6.6, 2.7), (7.3, 2.9), (7.6, 2.3)], on(STEEL, 1.0), 14, False, False, 6).move(0, -2.3, 0.4), ball((7.3, -2.3, 0.4), (0.8, 2.2, 2.2), on(ICE, 2.0), 12, 6))  # the loupe
        if best(): q.add(tube(smooth_path([(6.6, -4.9, 0.6), (3.0, -7.4, 1.6), (-1.0, -8.2, 2.4)], 8), 0.42, on(STEELLT, 1.4), 4))
        return FACE(q.scale(0.95), 0.52)
    def glass():
        ry, rz = 26.2, 23.2; at = lambda u, t: (4.6 * (1 - u * u) + 0.4, ry * u * math.cos(t), rz * u * math.sin(t)); k = sides(44, 14); U = (0.0, 0.42, 0.68, 0.86, 1.0) if not far() else (0.0, 0.62, 1.0)
        q = Part(); v = [at(u, tau * j / k) for u in U[1:] for j in range(k)] + [at(0, 0)]; c = len(v) - 1; pane = lambda i: Mat(0.42, 0.78, 1.0, 1.0, alpha=((0.13, 0.17, 0.26, 0.42) if not far() else (0.16, 0.34))[i], ink=False, bias=1.0)
        f = [(j, (j + 1) % k, c) for j in range(k)] + [(i * k + j, i * k + (j + 1) % k, (i + 1) * k + (j + 1) % k, (i + 1) * k + j) for i in range(len(U) - 2) for j in range(k)]; q.add(orient(Part(v, f, [pane(0)] * k + [pane(i + 1) for i in range(len(U) - 2) for _ in range(k)]), lambda c: (1, 0, 0)))
        def streak(u, t0, t1, w, m): n = R(18, 5); T = np.linspace(t0, t1, n); return tube([np.array(at(u, t)) + (0.35, 0, 0) for t in T], w * np.sin(np.linspace(0.12, pi - 0.12, n)) ** 0.8 + 0.05, on(m, 2.4), 4, least=3, up=(1, 0, 0), flat=1.0)
        for u, t, l, w in ((0.70, 0.55, 0.85, 0.95), (0.70, 0.55 + pi, 0.70, 0.80), (0.42, 2.15, 0.62, 0.60), (0.42, 2.15 + pi, 0.50, 0.55)) if not far() else ((0.70, 0.55, 0.85, 1.2), (0.70, 0.55 + pi, 0.70, 1.0)): q.add(streak(u, t - l, t + l, w, WHITE.but(alpha=0.85) if w > 0.7 else ICE.but(alpha=0.7)))
        q.add(hooped(24.2, section(1.9, 1.5, 0.55), lambda j: STEELLT if j in (4, 6) else STEEL if j == 5 else STEELDK if not far() else STEELLT, 56, least=14, ry=27.2)) if not far() else q.add(hooped(24.2, section(1.6, 1.5, 0.5), STEELLT, 48, least=14, ry=27.2))
        if not far(): q.add(tube([(2.0, 27.2 * math.cos(t), 24.2 * math.sin(t)) for t in np.arange(sides(56, 16)) * tau / sides(56, 16)], 0.36, on(CYAN, 1.2), 4, closed=True, up=(1, 0, 0)))
        for i in range(8 if not far() else 0):  # claws holding the glass
            t = tau * i / 8 + tau / 16; d = np.array([0, math.cos(t), math.sin(t)]); b = np.array([0, 27.2 * math.cos(t), 24.2 * math.sin(t)]); q.add(claw([b + d * 1.6 + (0.4, 0, 0), b + d * 0.2 + (3.0, 0, 0), b - d * 3.4 + (2.6, 0, 0)], 1.35, STEELLT.but(bias=2.0), n=6, steps=6))
        for t, l in ((pi / 2, 3.4), (0, 3.4), (pi, 3.4)):  # its finials
            d = np.array([0, math.cos(t), math.sin(t)]); b = np.array([0, 27.2 * math.cos(t), 24.2 * math.sin(t)]); q.add(claw([b + d * 1.0, b + d * l * 0.6, b + d * (1.5 + l)], 2.0, STEEL, n=6, steps=4), *([ball(b + d * 1.9 + (1.0, 0, 0), (1.5, 1.7, 1.7), on(CYAN, 2.0), 9, 6)] if not far() else []))
        q.add(tube([(-2.6, -23.0, -11.0), (-2.6, 23.0, -11.0)], 1.0, STEELDK.but(bias=-0.5), 7, least=4))  # the bar it is carried by
        if fine(): q.add(*[tube([(-2.6, s * 13 + a, -11.0) for a in (-3.4, 3.4)], 1.35, LEATHER_, 8) for s in (-1, 1)], *[tube([(-2.6, s * 22.4, -11.0), (-0.6, s * 24.4, -10.8)], 1.1, STEEL, 6) for s in (-1, 1)])
        return q
    drop = lambda x, y, z: min(1.0, max(0.0, (27.0 - z) / 27.0))
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.8, 5.0, WOOL, VOID, TRIM), hand=closed(GLOVE), glass=glass()), dict(robe=drop, sleeve=past_elbow())


LEATHER_ = Mat(0.17, 0.15, 0.22, 0.3)


def graviton():
    """A squat bearer in void plate that carries a hole in its open hand: coils on its forearms to hold it, a reactor on its back with two pylons, a
    ridged helm with one long slit of light."""
    SUIT = Mat(0.115, 0.080, 0.175, 0.15); PLATE = Mat(0.36, 0.25, 0.54, 0.75); PLATELT = Mat(0.58, 0.44, 0.80, 0.85); DARK_ = Mat(0.17, 0.12, 0.27, 0.7); ORB = lit(0.86, 0.58, 1.0)
    def hips():
        q = Part().add(loft([(11.5, 0, 4.0, 5.4), (13.5, 0, 7.0, 9.0), (17.5, 0, 7.6, 9.8), (21, 0, 7.0, 9.0)], SUIT, 18, True, False)); q.add(band(18.4, 7.4, 9.6, 1.6, 0.9, DARK_, 2.3, 26))
        for a in (0, 0.95, -0.95, 2.1, -2.1) if not far() else (0, 1.1, -1.1):  # plates hung from the belt
            d = np.array([math.cos(a), math.sin(a), 0]); w = np.array([-math.sin(a), math.cos(a), 0]); b = np.array([7.6 * d[0], 9.8 * d[1], 17.2]); g = np.array([[b + d * (0.9 + 2.2 * v) + w * u * (3.3 - 0.5 * v) - (0, 0, 8.6 * v + 1.2 * v * (1 - abs(u))) + d * 0.7 * (1 - u * u) for u in (-1, 0, 1)] for v in ((0, 0.5, 1) if not far() else (0, 1))]); q.add(surf(g, PLATE, 0.8, DARK_, False, (0, 0, 14), walls='bs' if fine() else ''))
            if fine(): q.add(tube(g[-1], 0.42, on(GOLD, 0.8), 4))
        if fine(): q.add(lathe([(0, 2.6), (0.9, 2.6), (1.4, 1.9)], on(GOLD, 1.2), 14, False, False).move(8.0, 0, 18.4), ball((9.2, 0, 18.4), (0.7, 1.8, 1.8), on(VIOLET, 1.8), 10, 5))
        return q
    def chest():
        q = Part().add(loft([(18, 0, 6.8, 8.6), (22, 0.3, 7.8, 10.2), (27, 0.6, 9.4, 13.2), (32, 0, 8.6, 12.6), (35.5, -0.4, 5.6, 7.6), (37, -0.4, 4.4, 5.2)], SUIT, 22, False, True))
        for s in (-1, 1): a = sorted((s * 0.05, s * 1.12)); q.add(dome((0.4, 0, 28.2), (10.8, 14.2, 9.0), PLATE, a, (-0.42, 0.72), 9, 7, 1.3, DARK_, PLATELT if fine() else None, 0.42))
        for i, z in enumerate((21.0, 23.4)) if not far() else (): q.add(dome((0.4, 0, z), (8.8 + 0.6 * i, 10.4 + 1.0 * i, 4.0), DARK_.mix(PLATE, 0.35), (-0.95, 0.95), (-0.30, 0.30), 9, 3, 0.8))  # the belly's bands
        q.add(lathe([(-1.2, 4.6), (0.6, 4.6), (1.5, 3.7), (0.9, 3.1)], on(GOLD, 1.0), 20, False, False, 7).aim((10.6, 0, 29.4), (1, 0, 0.18)), ball((0, 0, 0), (0.7, 3.2, 3.2), on(VIOLET, 1.2), 12, 5).aim((11.2, 0, 29.5), (1, 0, 0.18)))  # its heart: a hole behind glass
        if fine(): q.add(ball((0, 0, 0), (0.9, 1.6, 1.6), on(BLACK, 2.2), 10, 5).aim((11.5, 0, 29.5), (1, 0, 0.18)), hoop((12.1, 0, 29.6), (1, 0, 0.18), 1.8, 0.28, on(WHITE, 2.6), 16, 3))
        q.add(tube([(5.6 * math.cos(t) - 0.4, 7.6 * math.sin(t), 35.6 + 0.6 * math.cos(t)) for t in np.arange(sides(24, 8)) * tau / sides(24, 8)], 1.35, PLATELT, 6, closed=True, least=4))  # the collar
        # the reactor
        q.add(lathe([(7.0, 8.0), (10.5, 8.4), (13.2, 8.0), (14.4, 6.8), (14.4, 5.6)], DARK_, 22, False, False, 8).turn('y', pi).move(0, 0, 28.6)); q.add(lathe([(13.4, 5.6), (13.4, 0.1)], VOID, 18, False, False, 8).turn('y', pi).move(0, 0, 28.6)); q.add(hoop((-14.5, 0, 28.6), (1, 0, 0), 6.2, 0.75, on(GOLD, 0.8), 28, 5))
        if fine(): q.add(*[box((-10.6, 8.7 * math.cos(a), 28.6 + 8.7 * math.sin(a)), (2.0, 0.55, 0.55), PLATELT, 0.2) for a in np.arange(12) * tau / 12 + 0.26])
        for s in (-1, 1):  # the pylons: a horn wound with coils, a light held at its tip
            P = smooth_path([(-10.0, s * 5.6, 34.0), (-14.6, s * 8.6, 39.4), (-15.2, s * 10.4, 45.6)], R(9, 4)); u = np.linspace(0, 1, len(P)); q.add(tube(P, 2.3 - 1.0 * u, DARK_, 8, least=4))
            for v in (0.30, 0.50, 0.70, 0.88) if fine() else ((0.6,) if not far() else ()): c = np.array([np.interp(v, u, P[:, i]) for i in range(3)]); q.add(hoop(c, P[-1] - P[0], 2.75 - 1.0 * v, 0.55, on(GOLD, 0.7), 14, 4))
            q.add(ball(P[-1] + (0, s * 0.4, 2.2), 2.5, ORB.but(ink=True), 11, 7))
        return q
    def helm():
        q = Part().add(ball((0, 0, 0), (7.2, 6.8, 7.2), PLATE, 20, 12)); q.add(dome((0, 0, 0), (7.6, 7.1, 7.4), DARK_, (-1.1, 1.1), (-1.0, -0.22), 9, 4, 0.8).paint(lambda c, w: w.but(bias=0.8)))
        q.add(dome((0, 0, 0), (7.55, 7.1, 7.5), VOID.but(ink=False), (-1.05, 1.05), (-0.26, 0.32), 11, 3, 0.2).paint(lambda c, w: w.but(bias=1.0)), dome((0, 0, 0), (7.8, 7.3, 7.8), ROSE, (-0.92, 0.92), (-0.08, 0.17), 11, 2, 0.2).paint(lambda c, w: w.but(bias=1.8)))  # the slit
        q.add(dome((0, 0, 0), (8.4, 7.7, 8.1), PLATELT, (-1.15, 1.15), (0.28, 0.62), 11, 3, 0.9, DARK_).paint(lambda c, w: w.but(bias=1.0)))  # its brow
        n = R(12, 5); T = np.linspace(0.45, 2.75, n); q.add(skin([[(r * math.cos(t), w, r * math.sin(t)) for r, w in ((6.6, -1.2), (8.6 + 1.2 * math.sin(t), -0.7), (9.6 + 1.6 * math.sin(t), 0), (8.6 + 1.2 * math.sin(t), 0.7), (6.6, 1.2))] for t in T], PLATELT.but(bias=1.2), True, True))
        for s in (-1, 1): q.add(lathe([(5.8, 3.0), (7.4, 3.0), (8.0, 2.2), (8.0, 0.1)], DARK_, 14, False, False, 6).turn('z', s * pi / 2), *([hoop((0, s * 7.7, 0), (0, 1, 0), 2.5, 0.4, on(GOLD, 0.9), 16, 4)] if fine() else []))
        if fine(): q.add(*[plate([(-0.32, -1.5), (0.32, -1.5), (0.32, 1.3), (-0.32, 1.3)], 0.4, on(VOID, 2.0)).move(7.3 - 0.10 * y * y, y, -3.6).turn('y', 0.18) for y in (-2.4, -0.8, 0.8, 2.4)])
        return q.turn('y', -0.22).move(1.6, 0, 42.4)
    def pad():  # the right shoulder's: three plates one under the other, a fin like the helm's over the top
        q = Part()
        for i, (k, z) in enumerate(((1.0, 0.0), (0.97, -2.4), (0.90, -4.6)) if not far() else ((1.0, 0.0),)): q.add(dome((0, 0.5 * i, z), (7.0 * k, 6.4 * k, 5.6 * k), PLATE if i == 0 else DARK_, (-pi + 0.01, pi - 0.01), (-0.10, 1.45) if i == 0 else (-0.12, 0.75), 18, 6 if i == 0 else 4, 1.0, DARK_))
        q.add(hoop((0, 0, -0.5), (0, 0, 1), 7.0, 0.55, on(GOLD, 0.8), 28, 5, ry=6.4)) if not far() else None
        n = R(12, 4); T = np.linspace(0.35, pi - 0.35, n); q.add(skin([[(rr * 1.2 * math.cos(t), w, rr * math.sin(t)) for rr, w in ((5.2, -1.3), (6.6 + 0.9 * math.sin(t), -0.8), (7.3 + 1.3 * math.sin(t), 0), (6.6 + 0.9 * math.sin(t), 0.8), (5.2, 1.3))] for t in T], PLATELT.but(bias=1.0), True, True))
        if fine(): q.add(*[ball((6.9 * 0.82 * math.cos(a), 6.3 * 0.82 * math.sin(a), 3.1), 0.62, on(GOLD, 1.2), 7, 5) for a in (0.75, 1.25, 1.9, 2.4, -0.75, -1.25, -1.9, -2.4)])
        return q.turn('x', -0.32)
    def limb(long, r0, r1, m, guard=None, knee=None, coils=0):
        q = lathe([(-0.4, r0 * 0.8), (long * 0.25, r0), (long * 0.7, r1 * 1.05), (long + 0.3, r1 * 0.85)], m, 12, not far(), not far(), 5)
        if guard is not None and not far(): q.add(dome((0, 0, 0), (1, 1, 1), guard, (-1.2, 1.2), (-1.2, 1.2), 7, 5, 0.12).warp(lambda x, y, z: (long * (0.52 + 0.40 * z), -y * (r0 + r1) * 0.62, x * (r0 + r1) * 0.62)))
        elif guard is not None: q.paint(lambda c, w: guard if c[2] > 0 else w)
        if knee is not None: q.add(ball((0, 0, r0 * 0.55), (r0 * 0.95, r0 * 0.9, r0 * 0.8), knee, 10, 6))
        for i in range(coils): x = long * (0.42 + 0.17 * i); q.add(hoop((x, 0, 0), (1, 0, 0), (r0 + r1) * 0.60 + 0.35 * i, 0.62, on(GOLD, 0.8), 18, 5)) if fine() else None
        return q
    def boot():  # from the ankle, 4 over the floor
        q = Part().add(lathe([(-3.0, 4.0), (0.6, 3.5), (2.4, 3.9)], DARK_, 12, True, False, 5).turn('y', -pi / 2)); q.add(skin([oval(1.6, 0, z, rx, ry, sides(20, 8), 3.0) for z, rx, ry in ((-4.0, 6.8, 4.5), (-2.6, 6.9, 4.6), (-0.6, 5.6, 4.0), (1.0, 3.4, 3.0))], PLATE, False, True)); q.paint(lambda c, w: DARK_ if c[2] < -2.6 else w)
        if fine(): q.add(hoop((0, 0, 1.6), (0, 0, 1), 3.9, 0.5, on(GOLD, 0.8), 16, 4))
        return q
    def palm():  # open, palm up (+z), a lit ring in it, five claws round where the hole floats
        q = Part().add(ball((2.6, 0, 0), (4.3, 4.1, 2.1), DARK_, 13, 7), lathe([(-3.0, 3.0), (0.4, 2.8)], PLATE, 10, True, False, 5))
        q.add(lathe([(1.2, 3.0), (2.3, 2.7), (2.3, 1.7)], on(GOLD, 0.8), 16, False, False, 6).turn('y', -pi / 2).move(2.6, 0, 0), ball((2.6, 0, 1.9), (1.8, 1.8, 0.5), on(VIOLET, 1.6), 9, 4)) if not far() else None
        for a, l in ((-1.15, 6.0), (-0.42, 6.8), (0.30, 6.8), (1.02, 6.0), (2.35, 5.0)): d = np.array([math.cos(a), math.sin(a), 0]); c = np.array([2.6, 0, 0.2]); q.add(claw([c + d * 3.0, c + d * (3.0 + l * 0.55) + (0, 0, 0.6), c + d * (3.2 + l * 0.72) + (0, 0, l * 0.75)], 1.35, PLATELT, n=6, steps=6))
        return q
    def swirl():  # the reactor's light, seen along x
        q = Part()
        for i in range(3): n = R(10, 5); U = np.linspace(0, 1, n); q.add(tube([(0, (1.0 + 4.2 * u) * math.cos(i * tau / 3 + 2.6 * u), (1.0 + 4.2 * u) * math.sin(i * tau / 3 + 2.6 * u)) for u in U], 0.25 + 0.95 * np.sin(pi * (0.15 + 0.8 * U)), ORB, 5, least=3, up=(1, 0, 0), flat=0.5))
        return q.add(ball((0, 0, 0), 1.5, on(WHITE, 0.8), 9, 6))
    return dict(hips=hips(), chest=chest(), helm=helm(), pad=pad(), swirl=swirl(), thigh=limb(7.5, 4.8, 4.2, SUIT, DARK_), shin=limb(7.5, 4.2, 3.8, SUIT, PLATE, PLATELT), boot=boot(), upper=limb(10.5, 3.7, 3.2, SUIT), fore=limb(10.5, 3.3, 4.3, DARK_, PLATE, PLATE, 3), fist=closed(DARK_, PLATELT, 1.45), palm=palm()), {}


KIN = dict(SmallWell=smallwell, Debris=debris, Pulsar=pulsar, Orbiter=orbiter, Collapsar=collapsar, WhiteDwarf=whitedwarf, VoidAcolyte=voidacolyte, Lens=lens, Graviton=graviton)
STANDS = dict(VoidAcolyte=('robe', 'chest', 'hood'), Lens=('robe', 'chest', 'hood'), Graviton=('hips', 'chest', 'helm'))  # what stands as it was modelled: groups that shade themselves, and lose what can't be seen from above


def write(out, name):
    """Its groups at each fineness, and how far each corner of one follows its bend."""
    m = Model(); stands = STANDS.get(name, ())
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts, weights = KIN[name]()
        for g, p in parts.items(): m.put(li, g, p, weights.get(g))
    m.save(out, near=lambda n: [o for o in stands if o != n] if n in stands else [], against=lambda n: [], longest=(6.0, 9.0, 24.0), rays=48, reach=3.0 if name == 'Debris' else 8.0, dark=0.58, angle=14 if name == 'WhiteDwarf' else 38, free=[g for g in m.groups if g not in stands])


if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or KIN: write('%s/%s.bytes' % (sys.argv[1], name), name)
