"""The Colossus's faction, the Quarry, in Blender: the diggers who woke it, the living stone that broke off it, and its two priests, in its
sandstone, its magma and the crew's canvas, leather and hi-vis orange.
`Tools/Blender/build.sh quarry [Rubble ...]` writes Assets/Resources/Models/<Name>.bytes; posed by Game/Views/Models/QuarryBlender.cs.

Groups (the pose code places them; right-hand parts only, the game mirrors them):
  Rubble        rock0..2 (round their middle), eyes (from the rock's middle, ahead)
  Stomper       hips, chest, head: where they stand; upper, fore (its fist at the end), thigh, shin: along x from the joint, z the way it bends;
                foot, stomp (the one it stamps with) from the ankle, 5 over the floor
  RockHurler    the same without stomp; its throwing arm: hurl, hurlfore, cup (from the wrist, open to +z); boulder (13 across the middle), spare, pile
  Quarryman, SlabBearer, Driller   hips, chest, head: where they stand; thigh, shin, upper, fore: along x; boot (from the ankle), fist (from the wrist)
                pick (along x from the middle of its grip, the head's points on y); slab0..3 (its middle at 0, front to +x: whole to nearly gone), fallen (on the floor);
                drill (along x), bit, hotbit (round x)
                hose (38 long along x, to the Driller's back)
  Geomancer, CinderPriest   robe (its weight: how far down it hangs), chest, hood: where they stand; sleeve (24 long along x), palm (from the wrist)
                Geomancer: grip (its hand on the staff), staff (along z from the grip), shard; CinderPriest: core, crust (x out from the core), ember"""
from shapes import *
from hive import best, far, unit, orient_out, dome
from infall import closed, cowl, robe, sleeve_, spread
from colossus import runes

# --- What they are made of ---
STONE = Mat(0.430, 0.310, 0.215, 0.06); PALE = Mat(0.610, 0.475, 0.335, 0.08); DARK = Mat(0.205, 0.150, 0.122, 0.05); WORN = Mat(0.655, 0.515, 0.365, 0.12); MID = STONE.mix(DARK, 0.45)
LAVA = lit(1.0, 0.42, 0.13); HOT = lit(1.0, 0.72, 0.28); EMBER = lit(0.86, 0.25, 0.07); AMBER = lit(1.0, 0.70, 0.24); CREAM = lit(1.0, 0.95, 0.74)


def cells(n, seed, tilt=0.0):
    """n ways out, spread evenly over a ball."""
    g = np.random.RandomState(seed); i = np.arange(n) + 0.5; ph = np.arccos(1 - 2 * i / n); th = pi * (1 + 5 ** 0.5) * i + seed + tilt
    d = np.stack([np.sin(ph) * np.cos(th), np.sin(ph) * np.sin(th), np.cos(ph)], 1) + g.randn(n, 3) * 0.12; return d / np.linalg.norm(d, axis=1)[:, None]


def cracked(r, ways, seed, gap=1.3, m=STONE, edge=WORN, wall=EMBER, n=46, jit=0.26, dent=0.12, p=2.2, bev=0.26, deep=0.72, skins=None, heat=(1, 0, 0.2), soft=22):
    """A boulder split into plates, one round each of `ways`, magma in the seams between them. `skins(i)`: a plate's own stone; `heat`: the side
    its magma is brightest on."""
    r = np.asarray(r, float); gap = gap * (1.5 if far() else 1.0); n = R(n, 13); g = np.random.RandomState(seed); i = np.arange(n) + 0.5; ph = np.arccos(1 - 2 * i / n); th = pi * (1 + 5 ** 0.5) * i + seed
    d = np.stack([np.sin(ph) * np.cos(th), np.sin(ph) * np.sin(th), np.cos(ph)], 1) + g.randn(n, 3) * jit * 0.35; d /= (np.abs(d) ** p).sum(1)[:, None] ** (1 / p); pts = d * r * (1 - dent * g.rand(n)[:, None])
    ways = np.array([unit(w) for w in ways]); q = Part()
    for a, w in enumerate(ways):
        bm = bmesh.new()
        for v in pts: bm.verts.new(v)
        h = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({v for v in h['geom_interior'] + h['geom_unused'] if isinstance(v, bmesh.types.BMVert)}), context='VERTS')
        bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(soft), verts=bm.verts, edges=bm.edges)
        def cut(at, nrm, mat):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=at, plane_no=nrm, clear_outer=True)
            for f in bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])['faces']: f.material_index = mat
        for b, o in enumerate(ways):
            if b == a: continue
            s = unit(o / r - w / r); cut((w + o) / 2 * r - s * gap / 2, s, 2)  # (halfway to its neighbour, less half the seam)
            if not bm.verts: break
        if not bm.verts: bm.free(); continue
        far_out = max(np.array(v.co[:]) @ w for v in bm.verts); cut(w * far_out * 0.45, -w, 3)
        if bev > 0 and fine(0.45):
            bmesh.ops.bevel(bm, geom=[e for e in bm.edges if not any(f.material_index == 3 for f in e.link_faces) and (e.calc_face_angle(0) or 0) > 0.42], offset=bev, offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True, material=1)
        bm.verts.index_update(); own = skins(a) if skins else m; own = own if isinstance(own, tuple) else (own, edge)
        s = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [(own[0], own[1], wall, None)[f.material_index] for f in bm.faces]); bm.free(); orient_out(s, s.v.mean(0))
        k = [j for j, w2 in enumerate(s.m) if w2 is not None]; q.add(Part(s.v, [s.f[j] for j in k], [s.m[j] for j in k]))
    if gap > 0:
        c = ball((0, 0, 0), r * deep, LAVA, 14, 8); h = unit(heat); c.paint(lambda p_, w: LAVA.mix(HOT, ss(0.2, 1.0, unit(p_) @ h) * 0.9).but(bias=-3.0)); q.add(c)
    return q


def vein(T, pts, way, w=0.5, seed=1, bias=1.6, m=LAVA, lip=True):
    """A crooked crack lit from inside, a dark lip round it, through `pts` (3D, near the skin) as seen along `-way`."""
    way = unit(way); pts = np.asarray(pts, float); n = max(len(pts), R(len(pts) * 2 + 1)); u = np.linspace(0, 1, n); s = np.linspace(0, 1, len(pts)); g = np.random.RandomState(seed)
    line = np.stack([np.interp(u, s, pts[:, k]) for k in range(3)], 1); line[1:-1] += g.randn(n - 2, 3) * 0.55; at, out = [], []
    for p in line:
        hit, nor, _, _ = T.ray_cast(Vector(p + way * 40), Vector(-way))
        if hit is not None and np.linalg.norm(np.array(hit) - p) < 9: at.append(np.array(hit)); out.append(np.array(nor) * (1 if np.array(nor) @ way > 0 else -1))
    if len(at) < 2: return Part()
    at, out = np.array(at), np.array(out); r = np.interp(np.linspace(0, 1, len(at)), [0, 0.3, 0.7, 1], [0.12, 1, 0.8, 0.1]); up = np.mean(out, 0); q = Part()
    if lip and not far(): q.add(tube(at + out * 0.05, w * 1.75 * r, on(DARK, bias - 0.8), 4, up=up, flat=0.35))
    return q.add(tube(at + out * 0.14, w * (1.5 if far() else 1.0) * r, on(m, bias), 4, up=up, flat=0.4))


# --- Rubble -----------------------------------------------------------------------------------------------------------------

def rubble():
    """A chunk of the Colossus split by the magma in it, smaller lumps welded to its sides; two gold eyes under stone brows."""
    q = {}
    for v, (n, seed, r) in enumerate(((8, 3, (19.6, 20.6, 18.8)), (9, 11, (20.0, 19.4, 19.4)), (7, 24, (18.8, 21.4, 19.6)))):
        tone = lambda a, s=seed: ((STONE, WORN), (PALE, WORN), (MID.mix(STONE, 0.5), WORN), (STONE.mix(PALE, 0.5), WORN))[int(rnd(a, s) * 4)]
        b = cracked(r, cells(n if not far() else 6, seed), seed, 1.7, skins=tone, n=52, jit=0.36, dent=0.16, p=2.0, heat=(rnd(seed) - 0.5, 0, 1))
        for k in range(4 if not far() else 2):  # lumps on its sides, clear of where the eyes ride
            a = k * tau / 4 + v; s = 1 if k % 2 else -1; b.add(rock((14.8 * math.cos(a), s * (13.4 + 2 * rnd(k, v)), 14.4 * math.sin(a)), (5.6, 5.0, 5.2), (STONE, MID, PALE)[(k + v) % 3], 60 + 7 * v + k, 14, 0.3, 0.3, WORN))
        q['rock%d' % v] = b
    e = Part()
    for s in (-1, 1):  # sockets of dark stone, a lit eye in each, a heavy brow slanting in
        if far():
            e.add(ball((18.4, s * 6.4, 6.0), (3.0, 4.2, 3.6), DARK, 6, 4), box((21.2, s * 6.2, 5.6), (0.5, 2.6, 1.7), on(AMBER, 3.0))); e.add(box((20.0, s * 6.4, 9.2), (3.0, 4.6, 1.5), PALE).turn('x', 0)); continue
        e.add(rock((18.0, s * 6.4, 5.8), (3.6, 4.9, 4.4), DARK, 5 + s, 18, 0.2, 0.25, MID))
        o = [(-2.9, -0.9), (-0.6, -1.9), (2.0, -1.5), (3.0, 0.4), (1.4, 1.25), (-2.2, 0.35)]; o = [(-a * s, b) for a, b in o]; o = o if s < 0 else o[::-1]  # (its outer corner up)
        e.add(plate(o, 1.4, on(AMBER, 3.0)).turn('y', -0.22).move(22.0, s * 6.3, 5.4), plate([(a * 0.42, b * 0.55 - 0.1) for a, b in o], 0.4, on(CREAM, 3.4)).turn('y', -0.22).move(22.3, s * 6.0, 5.4))
        e.add(ball((21.6, s * 6.3, 5.5), (1.6, 4.4, 3.0), on(LAVA.but(alpha=0.26), 3.2), 10, 6))
        b = block((0, 0, 0), (3.5, 5.1, 1.55), PALE, 14 + s, 0.5, 4, 0.12, WORN).turn('x', s * 0.30).turn('y', -0.15); e.add(b.move(20.0, s * 6.7, 9.3).paint(lambda c, w: w.but(bias=2.0)))
        e.add(block((19.6, s * 6.6, 1.1), (2.7, 4.0, 1.1), MID, 24 + s, 0.35, 2, 0.12, STONE).paint(lambda c, w: w.but(bias=1.4)))
    if not far(): e.add(block((20.4, 0, 5.6), (1.9, 1.5, 3.2), STONE, 31, 0.45, 3, 0.12, WORN, top=(0.8, 0.7)).paint(lambda c, w: w.but(bias=1.8)))
    q['eyes'] = e; return q, {}


# --- Golems -----------------------------------------------------------------------------------------------------------------

Y = [(1.0, 0.62, 0.50), (1.0, -0.62, 0.42), (1.0, 0.05, -0.80)]  # three plates in front: the seams between them a Y, as the old figure's veins

def spire(at, way, long, r, m=STONE, edge=WORN, seed=1):
    """A splinter of rock standing out of it."""
    way = unit(way); g = np.random.RandomState(seed); n = 5; t = np.arange(n) * tau / n + g.rand() * 2; k = 0.8 + 0.4 * g.rand(n)
    q = skin([np.stack([np.full(n, x * long), rr * r * k * np.cos(t) + dy, rr * r * k * np.sin(t)], 1) for x, rr, dy in ((-0.15, 1.0, 0), (0.45, 0.80, 0.1 * r), (0.86, 0.38, 0.3 * r), (1.0, 0.06, 0.35 * r))], m, False, True)
    if fine(): q.bevel(0.25, 1, 25)
    return q.aim(at, way, (1, 0, 0) if abs(way[2]) > 0.9 else (0, 0, 1))


def golem_leg(s_=1.0):
    th = rock((3.8, 0, 0), (5.4, 5.0, 5.0), MID, 91, 18, 0.2, 0.28, STONE.mix(WORN, 0.3))
    sh = Part().add(block((3.8, 0, 0), (4.6, 5.0, 5.0), STONE, 95, 0.6, 5, 0.10, WORN), block((1.2, 0, 4.4), (2.7, 3.3, 1.9), PALE, 97, 0.45, 3, 0.12, WORN)) if not far() else block((3.8, 0, 0), (4.8, 5.0, 5.2), STONE, 95, 0, 2, 0.1)
    return th.scale(1, s_, s_), sh.scale(1, s_, s_)


def golem_foot(big=1.0, hot=False):
    """From the ankle, 5 over the floor: a cut block with three toes; `hot`: split, magma in it and under its sole."""
    q = Part()
    if hot:
        q.add(cracked((8.6, 7.6, 4.6), [(1, 0.9, 0.5), (1, -0.9, 0.5), (-1, 0.8, 0.5), (-1, -0.8, 0.4), (0.1, 0, 1.3)] if not far() else [(1, 0.9, 0.5), (1, -0.9, 0.5), (-1, 0, 0.5)], 77, 1.3, STONE, n=40, p=3.4, jit=0.2, heat=(1, 0, -0.5)).move(1.2, 0, -0.5))
        if not far(): q.add(block((1.2, 0, -4.3), (8.4, 7.4, 0.9), DARK, 78, 0.35, 5, 0.05, MID))
    else: q.add(block((1.2, 0, -1.0), (7.6, 6.4, 4.0), STONE, 75, 0.65, 5, 0.08, WORN, top=(0.80, 0.82)))
    for i in range(3 if not far() else 0): q.add(block((9.2 - 0.9 * abs(i - 1), (i - 1) * 4.4, -2.7), (2.9, 1.95, 2.3), PALE, 104 + i, 0.5, 2, 0.12, WORN))
    if far(): q.add(block((9.0, 0, -2.7), (2.4, 5.8, 2.2), PALE, 104, 0, 1, 0.1))
    return q.scale(big)


def golem_fist(big=1.0):
    """Shut, its middle at 0, x along the forearm, knuckles ahead."""
    if far(): return rock((0, 0, 0), (7.0, 6.6, 6.6), PALE, 41, 12, 0.2, 0, p=3.0).scale(big)
    q = Part().add(rock((-0.4, 0, 0), (6.2, 6.0, 6.0), STONE, 41, 20, 0.16, 0.3, WORN, p=3.2))
    for i in range(4): y = (i - 1.5) * 3.1; q.add(block((4.8, y, 2.5), (2.5, 1.42, 2.3), PALE, 50 + i, 0.45, 2, 0.12, WORN), block((5.9, y, -1.9), (1.7, 1.36, 2.4), STONE, 60 + i, 0.4, 2, 0.12, WORN), block((3.4, y * 0.95, -4.7), (2.2, 1.3, 1.3), MID, 70 + i, 0.3, 1, 0.1, STONE))
    return q.add(block((2.6, 5.4, -1.8), (3.3, 1.7, 1.9), PALE, 80, 0.5, 3, 0.1, WORN)).scale(big)


def golem_arm(big=1.0, fist=True):
    """Its two pieces, 13 long each, the fist at the end of the second; z the elbow's outer side."""
    u = Part().add(rock((0.8, 0, 0), (6.0, 6.2, 6.2), STONE, 11, 20, 0.22, 0.3, WORN), rock((8.6, 0, 0), (5.6, 4.7, 4.7), MID, 15, 16, 0.2, 0.28, STONE.mix(WORN, 0.3)))
    f = Part().add(block((5.0, 0, 0.2), (6.0, 5.6, 5.8), STONE, 21, 0.75, 6, 0.08, WORN)) if not far() else block((5.0, 0, 0.2), (6.4, 5.4, 5.8), STONE, 21, 0, 2, 0.1)
    T = f.tree(); f.add(vein(T, [(1.0, 1.4, 5), (4.0, -1.6, 5), (7.0, 1.2, 5), (9.6, -1.4, 5)], (0, 0, 1), 0.6, 3))
    if not far(): f.add(block((0.6, 0, 5.4), (3.2, 3.2, 1.9), PALE, 26, 0.45, 3, 0.12, WORN))  # (a stone standing at the elbow)
    f.scale(1, big, big)
    if fist: f.add(golem_fist().move(13.0, 0, 0))
    return u.scale(1, big, big), f


def golem_head(seed=31, one=False):
    """Set low between the shoulders, looking along x, its neck's joint at 0: a wedge of stone, a heavy brow, an ember slit, a jaw."""
    if far():
        q = block((1.0, 0, 1.6), (5.4, 6.0, 5.2), STONE, seed, 0, 3, 0.1); return q.add(box((6.3, 0, 2.2), (0.6, 4.2, 1.1), on(AMBER, 2.0)), block((4.2, 0, 5.0), (3.8, 6.6, 1.5), PALE, seed + 3, 0, 2, 0.1))
    q = Part().add(block((0.4, 0, 1.6), (5.4, 6.2, 5.4), STONE, seed, 0.8, 6, 0.10, WORN, top=(0.86, 0.84)), rock((-3.0, 0, -2.6), (5.0, 6.4, 4.4), DARK, seed + 1, 16, 0.2, 0.28, MID))
    q.add(block((4.9, 0, 1.9), (1.4, 5.2, 2.2), on(VOID, 0.6), seed + 2, 0, 0, 0))
    w = 2.0 if one else 4.4  # the slit: a long one, or one eye
    q.add(plate([(-w, -0.75), (-w * 0.3, -1.1), (w * 0.4, -1.05), (w, -0.6), (w * 0.95, 0.75), (0, 1.0), (-w * 0.95, 0.8)], 0.5, on(AMBER, 2.2)).move(6.6, 0, 2.0), plate([(-w * 0.55, -0.35), (w * 0.55, -0.35), (w * 0.5, 0.4), (-w * 0.5, 0.4)], 0.4, on(CREAM, 2.6)).move(6.85, 0, 2.0), ball((6.5, 0, 2.0), (1.4, w * 1.35, 2.5), on(LAVA.but(alpha=0.28), 2.8), 12, 6))
    q.add(block((4.0, 0, 5.1), (3.7, 6.9, 1.75), PALE, seed + 3, 0.6, 6, 0.12, WORN).paint(lambda c, m: m.but(bias=m.bias + 1.0)))  # the brow
    q.add(block((4.4, 0, -2.9), (3.3, 5.0, 2.5), STONE, seed + 4, 0.6, 5, 0.10, WORN, top=(1.05, 1.12)), *[block((7.4, y, -1.7), (0.9, 0.95, 1.5), PALE.but(bias=1.0), seed + 5 + i, 0.3, 1, 0.12, WORN) for i, y in enumerate((-3.3, -1.1, 1.2, 3.4))])  # the jaw, its teeth
    for s in (-1, 1): q.add(block((0.8, s * 6.0, 0.8), (3.3, 1.4, 3.6), MID, seed + 9 + s, 0.45, 3, 0.12, STONE))
    return q


def stomper():
    """The heaviest of them: a split barrel of rock with slabs of the temple still on its shoulders, one foot molten from stamping."""
    def hips():
        q = Part().add(rock((-0.8, 0, 20), (9.6, 12.4, 6.4), DARK, 5, 22, 0.18, 0.28, MID))
        if not far(): q.add(block((8.6, 0, 16.6), (2.0, 4.6, 4.6), PALE, 14, 0.55, 5, 0.12, WORN, top=(1, 0.9)).turn('y', 0.0), *[block((5.4, s * 9.0, 17.2), (2.8, 3.0, 4.0), STONE, 16 + s, 0.5, 4, 0.12, WORN) for s in (-1, 1)])
        return q
    def chest():
        ways = Y + [(0.1, 1, 0.1), (0.1, -1, 0.0), (-1, 0.55, 0.3), (-1, -0.6, 0.2), (0, 0.25, 1), (-0.5, 0, -1)]
        tone = lambda a: ((PALE, WORN), (STONE, WORN), (STONE.mix(PALE, 0.4), WORN), (MID.mix(STONE, 0.6), WORN))[a % 4]
        q = cracked((13.4, 17.6, 12.6), ways if not far() else Y + [(-0.3, 1, 0.1), (-0.3, -1, 0.1), (-1, 0, 0.4)], 7, 1.9, skins=tone, n=54, jit=0.22, p=2.5, heat=(1, 0, -0.1)).turn('y', 0.12).move(0, 0, 31)
        for s in (-1, 1):  # a slab of the temple on each shoulder, a sign still lit in it, broken stone on top
            b = block((0, 0, 0), (9.4, 7.6, 3.2), PALE, 100 + s, 0.8, 7, 0.08, WORN); b.add(block((0.2, 0, -2.9), (7.8, 6.2, 1.6), DARK, 103 + s, 0.4, 2, 0.05, MID)) if not far() else None
            if fine(): b.add(runes(0 if s < 0 else 3, 1.45).turn('y', -pi / 2).move(1.8, s * 0.8, 3.35))
            elif not far(): b.add(box((1.8, 0, 3.3), (2.4, 0.7, 0.25), on(LAVA, 2.4)))
            b.add(rock((-5.2, -s * 0.6, 4.6), (4.4, 4.2, 3.4), MID.mix(STONE, 0.4), 121 + s, 15, 0.3, 0.3, WORN)); q.add(b.turn('x', -s * 0.34).turn('y', 0.10).move(-1.0, s * 16.8, 41.6))
        for i, (y, z, l, r) in enumerate(((-4.6, 40, 9.5, 3.2), (0.8, 41.5, 13.0, 3.9), (6.0, 39.5, 8.6, 3.0))) if not far() else ((1, (0.8, 41.0, 13.0, 4.2)),): q.add(spire((-7.6, y, z), (-0.62, 0.10 * (i - 1), 0.8), l, r, (STONE, MID, STONE)[i], WORN, 140 + i))  # splinters down its back
        return q
    u, f = golem_arm(); th, sh = golem_leg()
    return dict(hips=hips(), chest=chest(), head=golem_head(), upper=u, fore=f, thigh=th, shin=sh, foot=golem_foot(), stomp=golem_foot(1.12, True)), {}


def boulder(c=(0, 0, 0), r=13.0, seed=57, lit_=True):
    """A rock to throw: broken out of the pit, a little light left in its cracks."""
    m = Mat(0.560, 0.460, 0.350, 0.08); q = rock((0, 0, 0), (r, r, r * 0.93), m, seed, 34, 0.34, 0.36, m.mix(WORN, 0.6), 26, dent=0.22)
    if not far() and lit_:
        T = q.tree(); k = r / 13
        for i, (l, e) in enumerate((([(10, -8, 5), (11, -2, 1), (11, 2, 4), (10, 8, -2)], (1, 0, 0)), ([(11, -2, 1), (11, -4, -4), (9, 0, -9)], (1, 0, 0)), ([(-10, 7, -5), (-11, 1, -1), (-10, -6, -6)], (-1, 0, 0)), ([(-7, 3, 10), (0, -2, 11), (7, 3, 10)], (0, 0, 1)))):
            q.add(vein(T, np.array(l) * k, e, 0.55 * k, 4 + i))
    return q.move(*c)


def rockhurler():
    """Lean and crooked, one great arm: ribs of stone on its back hold the boulders it has yet to throw."""
    def hips():
        q = Part().add(rock((-0.8, 0, 20), (8.6, 10.6, 6.2), DARK, 5, 20, 0.18, 0.28, MID))
        if not far(): q.add(block((7.4, 1.0, 17.0), (1.9, 4.0, 4.0), STONE, 14, 0.5, 5, 0.12, WORN, top=(1, 0.88)))
        return q
    def chest():
        tone = lambda a: ((STONE, WORN), (PALE, WORN), (MID.mix(STONE, 0.5), WORN))[a % 3]
        q = cracked((11.6, 14.8, 12.0), Y + [(0, 1, 0.2), (0, -1, 0.2), (-1, 0.5, 0.3), (-1, -0.6, 0), (-0.2, 0.1, 1)] if not far() else Y + [(-0.3, 1, 0.1), (-0.3, -1, 0.1), (-1, 0, 0.4)], 17, 1.7, skins=tone, n=48, jit=0.26, p=2.2, heat=(1, 0, -0.1)).turn('y', 0.26).move(0.4, 0, 31)
        q.add(rock((-0.6, -15.2, 38.0), (8.6, 7.6, 7.2), PALE, 63, 20, 0.22, 0.4, WORN, p=2.8), block((-0.4, 14.6, 39.0), (6.6, 5.2, 3.2), PALE, 64, 0.7, 6, 0.1, WORN).turn('x', 0))  # the great shoulder, the small one
        if not far():
            q.add(block((0.0, -16.4, 44.6), (5.4, 4.6, 2.2), STONE, 65, 0.55, 5, 0.1, WORN))
            for s, z in ((-1, 0.0), (1, 0.6)):  # two ribs a side, curling up round the load
                for x, k in ((-9.0, 1.0), (-14.6, 0.86)): q.add(claw([(x + 3.0, s * 5.0, 30.0 + z), (x - 1.6, s * 11.0 * k, 34.0 + z), (x - 2.4, s * 11.6 * k, 42.0 + z), (x - 1.0, s * 7.2 * k, 48.0 + z)], 2.3, STONE, n=6, steps=8).bevel(0.22, 1, 30))
        q.add(rock((-12.6, 0, 33.2), (6.6, 8.6, 5.4), DARK, 66, 16, 0.2, 0.3, MID)); return q
    u, f = golem_arm(0.86); hu, hf = golem_arm(1.16, False); th, sh = golem_leg(0.92)
    def cup():  # from the wrist, x along the forearm: a broad palm, thick fingers bent up round what it holds
        if far(): return block((3.4, 0, 0.4), (5.6, 7.2, 2.4), PALE, 44, 0, 2, 0.1)
        q = Part().add(block((2.6, 0, 0.0), (5.6, 6.6, 2.7), STONE, 44, 0.7, 5, 0.1, WORN))
        for i, (x, y, a) in enumerate(((8.4, -4.3, 0.0), (9.2, 0.0, 0.0), (8.4, 4.3, 0.0), (1.4, 8.2, 1.35), (1.4, -8.0, -1.35))):
            q.add(Part().add(block((0.2, 0, 1.0), (1.9, 1.95, 2.9), PALE, 45 + i, 0.5, 3, 0.12, WORN), block((0.7, 0, 5.6), (1.5, 1.6, 2.5), STONE, 52 + i, 0.45, 2, 0.12, WORN).turn('y', -0.25)).turn('y', 0.30).turn('z', a).move(x, y, 0.4))
        return q
    pile = Part(); sort = (STONE, PALE, MID.mix(STONE, 0.5), Mat(0.560, 0.460, 0.350, 0.08))  # the boulder burst: 23 across its half, light still in the middle of it
    pile.add(ball((0, 0, 1.0), (13, 13, 5.5), EMBER, 12, 6))
    for i in range(7 if not far() else 5): a = i * tau / (7 if not far() else 5) + 0.3 * rnd(i, 5); r = 7.6 + 2.6 * rnd(i, 6); d = 15.5 + 2.0 * rnd(i, 7); pile.add(rock((0, 0, 0), (r * 1.15, r * 0.95, r * 0.85), sort[i % 4], 200 + i, 15, 0.5, 0.4, WORN, 24, 2.6, 0.3).turn('y', 0.5 * rnd(i, 8)).turn('z', a).move(d * math.cos(a), d * math.sin(a), r * 0.45))
    for i in range(3): a = i * tau / 3 + 0.9; pile.add(rock((0, 0, 0), (8.6, 7.4, 6.6), sort[(i + 1) % 4], 220 + i, 14, 0.5, 0.4, WORN, 24, 2.6, 0.3).turn('y', 0.4 - 0.5 * i).turn('z', a).move(7.0 * math.cos(a), 7.0 * math.sin(a), 8.6 + i))
    pile.add(rock((-1.2, 1.4, 14.6), (7.6, 6.6, 6.0), sort[3], 236, 14, 0.5, 0.4, WORN, 24, 2.6, 0.3))
    for i in range(9 if fine() else 0): a = i * 2.4; d = 21 + 4.5 * rnd(i, 9); pile.add(rock((d * math.cos(a), d * math.sin(a), 0.8), (2.0 + 1.5 * rnd(i, 1), 1.8 + rnd(i, 2), 1.7), sort[i % 4], 240 + i, 11, 0.4, 0.2, WORN))
    return dict(hips=hips(), chest=chest(), head=golem_head(231, True), upper=u, fore=f, hurl=hu, hurlfore=hf, cup=cup(), thigh=th, shin=sh, foot=golem_foot(0.92), boulder=boulder(), spare=boulder((0, 0, 0), 6.6, 71), pile=pile), {}


# --- The crew ---------------------------------------------------------------------------------------------------------------

SHIRT = Mat(0.565, 0.480, 0.345, 0.04); SHIRTDK = Mat(0.375, 0.310, 0.215, 0.04); TROUSER = Mat(0.300, 0.235, 0.190, 0.04); VEST = Mat(0.930, 0.430, 0.095, 0.14); TAPE = Mat(0.965, 0.935, 0.770, 0.40)
HAT = Mat(0.960, 0.680, 0.130, 0.72); HATDK = Mat(0.760, 0.470, 0.080, 0.6); HIDE = Mat(0.375, 0.225, 0.125, 0.22); HIDELT = Mat(0.560, 0.370, 0.220, 0.24); HIDEDK = Mat(0.205, 0.125, 0.080, 0.16)
SKIN = Mat(0.850, 0.570, 0.420, 0.12); STEEL = Mat(0.640, 0.670, 0.710, 0.92); EDGE = Mat(0.900, 0.925, 0.950, 0.95); HAFT = Mat(0.470, 0.315, 0.180, 0.14); HAFTDK = Mat(0.300, 0.190, 0.105, 0.12); RUBBER = Mat(0.110, 0.105, 0.115, 0.30)


def at_y(T, y, z, back=False):
    """The angle round a body where its front (or back) is `y` to the side, at the height z."""
    a, b = 0.0, pi / 2
    for _ in range(12):
        m = (a + b) / 2; k = spot(T, m, z)[0][1]
        if k < abs(y): a = m
        else: b = m
    a = (pi - a if back else a); return a if y >= 0 else -a


def dust(c, w, z0=12.0, z1=1.0, k=0.5):
    """Quarry dust, thicker toward the ground."""
    return w if w.glow or w.gloss > 0.6 else w.mix(PALE, k * ss(z0, z1, c[2] + 1.2 * math.sin(c[1] * 1.3 + c[0])))


def crew_hips(burly=1.0, tools=True):
    q = loft([(10.6, -0.3, 6.2, 7.6), (12.6, 0.0, 8.4, 10.4), (16.0, 0.5, 9.5, 12.2 * burly), (20.6, 0.8, 9.6, 12.5 * burly)], TROUSER, 24, True, True); q.add(band(18.4, 10.3, 12.9 * burly, 1.55, 0.75, HIDE.but(bias=0.8), 2.1, 28, c=(0.6, 0))); T = q.tree()
    if far(): return q.add(box((11.6, 0, 18.4), (0.6, 2.3, 1.8), on(GOLD, 2.0)))
    at, out = spot(T, 0, 18.4, 0.35); q.add(plate([(-2.9, -2.0), (2.9, -2.0), (2.9, 2.0), (-2.9, 2.0)], 0.9, on(GOLD, 1.8), 0.35).aim(at + out * 0.55, out), plate([(-1.8, -1.0), (1.8, -1.0), (1.8, 1.0), (-1.8, 1.0)], 0.2, on(HIDEDK, 2.2)).aim(at + out * 0.62, out), box((0, 0, 0), (0.22, 0.4, 1.4), on(GOLDDK, 2.6)).aim(at + out * 0.75, out))
    if fine():
        for a in (0.55, 1.75, 2.6, -0.62, -2.6, -1.95): at, out = spot(T, a, 18.4, 0.1); q.add(box((0, 0, 0), (0.45, 0.75, 2.1), on(HIDEDK, 1.4), 0.2).aim(at, out))  # loops
    if tools:
        for a, h in ((1.22, (1.9, 3.0, 3.2)), (-1.16, (1.8, 2.7, 2.8))):  # pouches, flapped and studded
            at, out = spot(T, a, 16.4, 1.5); b = box((0, 0, -0.6), h, HIDE.but(bias=1.6), 0.6); b.add(box((0.35, 0, h[2] * 0.42), (h[0] + 0.15, h[1] + 0.25, h[2] * 0.42), HIDELT.but(bias=2.0), 0.4), stud((h[0] + 0.45, 0, h[2] * 0.2), (1, 0, 0), 0.62, GOLD, 2.8)); q.add(b.aim(at, out))
        if fine():  # a chisel in a loop, a coil of cord behind
            at, out = spot(T, -1.78, 16.6, 1.0); q.add(tube([at + (0, 0, 4.4), at + (0, 0, 1.0)], [0.95, 0.75], on(HAFT, 1.8), 7, up=(1, 0, 0)), tube([at + (0, 0, 1.0), at + (0.2, 0, -5.0)], [0.6, 0.85], on(STEEL, 1.8), 4, up=(1, 0, 0), flat=0.5))
            at, out = spot(T, 2.35, 15.6, 1.3); q.add(*[hoop(at + out * o + (0, 0, 0.3 * k), out + np.array([0, 0, 0.1 * k]), 3.0 - 0.15 * k, 0.55, on(TAPE.mix(HAFT, 0.45), 1.5 + 0.1 * k), 18, 4) for k, o in enumerate((0, 0.8, 1.5))])
    return q.paint(lambda c, w: dust(c, w, 20, 8, 0.25))


def crew_chest(burly=1.0):
    """A thick canvas shirt under an orange hi-vis vest, open in front, its cream tape round it and over the shoulders."""
    b = burly; q = loft([(18.0, 0.6, 9.3, 12.1 * b), (22.0, 1.3, 10.0, 12.9 * b), (26.4, 1.2, 10.2, 13.5 * b), (30.2, 0.3, 9.3, 13.6 * b), (33.2, -0.5, 7.2, 11.0 * b), (35.4, -0.9, 4.9, 6.4)], SHIRT, 30)
    if fine(): q.warp(lambda x, y, z: (x * (1 + 0.018 * math.sin(3 * math.atan2(y, x) + z * 0.9)), y * (1 + 0.014 * math.sin(5 * math.atan2(y, x) - z * 1.1)), z))
    T = q.tree()
    if far():
        q.add(skin([oval(1.1, 0, z, 10.9, 13.9 * b, 9) for z in (21.6, 26.2)], TAPE.but(bias=1.2), False, False))
        for s in (-1, 1): q.add(tube([(11.4, s * 7.0, 20.5), (9.8, s * 7.0, 30.0), (0, s * 7.2, 35.2), (-9.0, s * 7.0, 29.0)], 1.7, on(VEST, 1.8), 4))
        return q
    rows = R(9, 6); cols = R(34, 20); Z = np.linspace(34.2, 19.6, rows); gap = lambda z: 0.13 + 0.62 * ss(25.5, 34.2, z)
    g = [[(a, z - 0.5 * (i == rows - 1) * math.sin(a * 6)) for a in np.linspace(gap(z), tau - gap(z), cols)] for i, z in enumerate(Z)]; v = cloth(T, g, 0.85, 0.8, VEST.but(bias=0.8), HATDK.mix(VEST, 0.5)); V = Part().add(q, v).tree(); q.add(v)
    q.add(cloth(V, [[(a, z) for a in np.linspace(0.15, tau - 0.15, cols)] for z in (26.0, 24.4, 22.8)], 0.42, 0.45, TAPE.but(bias=1.7)))  # its tape: round it, up over each shoulder
    for s in (-1, 1):
        for back in (False, True): q.add(cloth(V, [[(at_y(V, s * (y + 0.05 * (z - 26)), z, back), z) for y in ((6.0, 8.2) if s > 0 else (8.2, 6.0))][:: 1 if not back else -1] for z in np.linspace(33.6, 26.4, R(6, 4))], 0.34, 0.4, TAPE.but(bias=1.6)))
        if fine(): f = np.array([spot(V, s * gap(z), z, 0.3)[0] for z in np.linspace(33.6, 20.0, 8)]); q.add(tube(f, 0.42, on(VEST.mix(HIDEDK, 0.35), 1.6), 5, up=(1, 0, 0)))  # the edges of its opening
    if best():
        at, out = spot(V, 0, 27.6, 0.5); q.add(box((0, 0, 0), (0.35, 2.3, 0.6), on(HIDEDK, 2.0), 0.2).aim(at, out), stud(at + out * 0.3, out, 0.7, GOLD, 2.4))  # a strap across it
    q.add(lathe([(-1.6, 6.2), (0.6, 6.4), (1.6, 5.6)], SHIRTDK.but(bias=0.6), 16, False, False).aim((-0.8, 0, 34.8), (0.12, 0, 1), (1, 0, 0)))  # a collar
    return q


def beard(m, style, seed=1):
    """Thick locks round the jaw, a moustache over it. `style`: 'full', 'braid' (two plaits in gold rings) or 'short'."""
    lt = m.mix(HIDELT, 0.45); long = dict(full=1.0, braid=0.85, short=0.45)[style]
    if far(): return ball((4.4, 0, -4.4 + 1.0 * (1 - long)), (4.8, 5.8, 3.0 + 2.6 * long), m, 8, 4)
    q = ball((2.7, 0, -2.9), (5.4, 6.3, 3.6), m, 16, 8)
    for r, (n, z, l, w) in enumerate(((9, -2.2, 4.6, 1.75), (7, -3.6, 6.2, 1.85))) if long > 0.5 else enumerate(((11, -2.6, 3.0, 1.35),)):
        for i in range(R(n, 5)):
            a = -1.45 + 2.9 * (i + 0.5 * (r % 2)) / (R(n, 5) - 1 + 0.5 * 0); a = max(-1.5, min(1.5, a)); k = 0.75 + 0.5 * math.cos(a) + 0.15 * rnd(i, r, seed); d = np.array([math.cos(a), math.sin(a), 0]); o = np.array([2.2, 0, z]) + d * (4.7, 5.6, 0)
            q.add(claw([o, o + d * 1.3 + (0, 0, -l * long * k * 0.45), o + d * (0.4 + 0.5 * rnd(i, r)) * (1, 0.6, 0) + (0.5, 0, -l * long * k)], w, (m, lt)[int(rnd(i, r, seed) > 0.62)], n=6, steps=6))
    for s in (-1, 1):  # moustache
        q.add(claw([(6.9, s * 0.2, -1.5), (7.6, s * 2.4, -2.0), (6.6, s * 4.8, -3.6), (6.4, s * 5.9, -3.0 - 1.6 * long)], 1.35, lt.but(bias=0.8), n=6, steps=7))
        if style == 'braid':
            p = smooth_path([(6.0, s * 2.2, -5.0), (7.6, s * 2.8, -8.2), (7.4, s * 3.0, -12.4)], 7)
            for i, c in enumerate(p[:-1]): q.add(ball(c, (1.75 - 0.12 * i, 1.9 - 0.12 * i, 1.35), (m, lt)[i % 2].but(bias=0.6), 8, 5))
            q.add(lathe([(-0.9, 1.35), (-0.5, 1.75), (0.5, 1.75), (0.9, 1.35)], on(GOLD, 1.4), 9, False, False).aim(p[-2], (0, 0, 1), (1, 0, 0)), claw([p[-2], p[-1], p[-1] + (0, 0, -1.8)], 1.3, lt, n=6, steps=4))
    return q


def crew_head(hair, style='full', lamp=False, goggles=False, strap=False):
    """Its middle at 0: a broad face, a big nose, a beard, a ridged hard hat."""
    if far():
        q = Part().add(ball((0, 0, 0), (6.2, 6.2, 6.2), SKIN, 8, 5), beard(hair, style), ball((6.8, 0, -0.2), (1.6, 1.5, 1.4), SKIN.mix(VEST, 0.2).but(bias=1.0), 5, 3))
        q.add(skin([oval(1.2, 0, 2.4, 9.8, 8.9, 10), oval(1.2, 0, 3.6, 9.8, 8.9, 10), oval(0, 0, 4.2, 7.7, 7.7, 10), oval(-0.2, 0, 8.4, 5.8, 5.8, 10), oval(-0.2, 0, 10.4, 1.4, 1.4, 10)], HAT, True, True), tube([(6.4, 0, 6.6), (0, 0, 10.8), (-6.8, 0, 6.2)], 1.1, on(HATDK, 1.0), 4, up=(0, 1, 0)))
        if goggles: q.add(*[box((6.6, s * 2.7, 1.5), (0.7, 1.9, 1.6), lit(0.55, 0.88, 1.0).but(bias=2.2)) for s in (-1, 1)])
        else: q.add(*[box((6.2, s * 2.5, 1.4), (0.5, 0.8, 0.9), on(RUBBER, 1.6)) for s in (-1, 1)])
        return q.add(ball((9.2, 0, 6.4), (1.4, 2.0, 2.0), lit(1, 0.96, 0.76).but(bias=2.2), 6, 4)) if lamp else q
    red = SKIN.mix(Mat(0.86, 0.36, 0.26), 0.35); f = Part().add(ball((0, 0, 0.4), (6.1, 6.0, 6.6), SKIN, 22, 14), ball((3.0, 0, -2.6), (4.4, 5.0, 3.6), SKIN, 18, 10), ball((4.8, 0, 2.6), (1.9, 4.9, 1.3), SKIN, 14, 8))
    for s in (-1, 1): f.add(ball((4.6, s * 3.0, -0.9), (2.2, 2.2, 1.7), SKIN, 12, 8), ball((-0.6, s * 6.2, 0.2), (1.8, 1.1, 2.3), SKIN, 12, 8))
    f.add(ball((6.5, 0, 0.9), (1.5, 1.05, 1.9), SKIN, 10, 8), ball((7.5, 0, -0.4), (1.75, 1.5, 1.4), SKIN, 12, 8), *[ball((6.8, s * 1.35, -0.7), (1.2, 0.95, 0.95), SKIN, 10, 6) for s in (-1, 1)])
    f.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.62)), ('SMOOTH', dict(factor=0.6, iterations=4)), ('DECIMATE', dict(ratio=0.30 if best() else 0.12))); f.m = [SKIN] * len(f.f)
    q = f.paint(lambda c, w: red if (c[0] > 6.6 and abs(c[1]) < 2.4 and c[2] < 1.2) or math.hypot(c[1] - 3.4, c[2] + 0.9) < 1.5 and c[0] > 4 or math.hypot(c[1] + 3.4, c[2] + 0.9) < 1.5 and c[0] > 4 else w)
    for s in (-1, 1):
        if not goggles: q.add(ball((5.75, s * 2.45, 1.0), (0.75, 1.15, 1.0), on(Mat(0.93, 0.90, 0.84, 0.5), 1.4), 9, 6), ball((6.25, s * 2.25, 0.95), (0.42, 0.66, 0.72), on(RUBBER, 2.0), 8, 5), ball((6.6, s * 2.0, 1.25), (0.15, 0.22, 0.22), on(CREAM, 2.6), 5, 3) if fine() else Part())
        q.add(claw([(6.9, s * 1.0, 2.5), (7.1, s * 2.6, 3.2), (5.4, s * 4.9, 2.5)], 0.95, hair.but(bias=1.2), n=6, steps=5))  # brows
        q.add(claw([(1.4, s * 5.8, 3.2), (2.2, s * 6.2, 0.2), (3.0, s * 5.9, -2.8)], 1.5, hair, n=6, steps=5), claw([(-3.6, s * 4.8, 1.6), (-4.6, s * 5.2, -1.6), (-4.6, s * 4.6, -4.4)], 1.7, hair, n=6, steps=5))  # hair at its ears
    q.add(ball((-2.6, 0, 0.2), (4.4, 5.6, 5.4), hair, 14, 8), beard(hair, style))
    # the hat, a shade back on its head
    n = sides(30, 14); O = lambda z, r, x=0.0, y=0.0: oval(x, 0, z, r + y, r, n); front = lambda z, r: np.array([(p[0] + 0.7 * max(0, p[0] / r) ** 2, p[1], p[2] - 0.2 * max(0, p[0] / r) ** 2) for p in oval(0.3, 0, z, r + 0.3, r, n)])
    h = skin([O(3.4, 6.6), front(2.9, 8.8), front(3.2, 9.15), front(3.8, 9.0), O(4.4, 7.85), O(5.2, 7.65), O(7.2, 7.2), O(8.9, 6.1), O(10.2, 4.3), O(10.9, 2.2), O(11.05, 0.5)], HAT, False, True); h.paint(lambda c, w: HATDK if c[2] < 3.25 and math.hypot(c[0], c[1]) < 8.6 else w)
    arc = lambda y, r0, r1, z0, z1: smooth_path([(r0 * math.cos(t), y, z0 + (z1 - z0) * math.sin(t)) for t in np.linspace(0.12, pi - 0.12, 9)], R(12, 6))
    h.add(tube(arc(0, 7.9, 0, 4.9, 11.3), 1.15, HAT.but(bias=0.9), 7, up=(0, 1, 0)))
    if fine(): h.add(*[tube(arc(s * 2.9, 7.1, 0, 5.0, 10.6), 0.62, HATDK.but(bias=0.9), 6, up=(0, 1, 0)) for s in (-1, 1)], tube(front(3.5, 9.05), 0.42, on(HATDK, 0.8), 5, closed=True))
    if lamp or goggles: h.add(skin([O(4.7, 7.98), O(4.9, 8.1), O(6.0, 7.85), O(6.2, 7.6)], on(HIDEDK, 1.2), False, False))
    if lamp:
        L = Part().add(lathe([(-1.6, 1.8), (-1.2, 2.5), (1.0, 2.6), (1.5, 3.0), (2.1, 3.0), (2.1, 2.4), (1.5, 2.3)], IRON.but(bias=1.8), 16, True, False), lathe([(1.6, 2.35), (2.1, 1.7), (2.3, 0.5)], lit(1.0, 0.965, 0.80, bias=3.0), 14, False, True), hoop((2.1, 0, 0), (1, 0, 0), 2.75, 0.36, on(GOLD, 2.6), 16, 4), ball((2.8, 0, 0), (2.2, 3.7, 3.7), lit(1.0, 0.90, 0.55, 0.22, 3.4), 12, 6))
        h.add(L.turn('y', -0.05).move(8.1, 0, 6.3))
        if fine(): h.add(tube(smooth_path([(7.0, 1.8, 6.6), (4.0, 6.6, 6.7), (-2.0, 7.9, 5.9), (-7.2, 3.6, 4.8), (-8.0, 2.4, 1.0), (-7.4, 2.2, -3.0)], 14), 0.40, on(RUBBER, 1.4), 5))
    q.add(h.turn('y', -0.20).move(-1.0, 0, 0.7))
    if goggles:
        q.add(skin([[(5.4 * math.cos(a) + 0.7, 6.55 * math.sin(a), z) for a in np.linspace(-2.6, 2.6, R(18, 10))] for z in (0.2, 2.2)], on(HIDEDK, 1.2), False, False, False))
        for s in (-1, 1): q.add(lathe([(-1.0, 2.5), (0.6, 2.6), (1.4, 2.3), (1.4, 1.8)], on(GOLD, 1.8), 14, True, False).aim((5.7, s * 2.6, 1.0), (1, s * 0.22, 0.05)), lathe([(0.9, 2.0), (1.35, 1.3), (1.5, 0.3)], lit(0.50, 0.86, 1.0, bias=2.6), 12, False, True).aim((5.7, s * 2.6, 1.0), (1, s * 0.22, 0.05)), ball((7.35, s * 2.6 + 0.6, 1.9), (0.15, 0.5, 0.5), on(CREAM, 3.4), 6, 3))
        for s in (-1, 1): q.add(lathe([(-0.4, 2.5), (0.2, 3.1), (1.8, 3.0), (2.5, 2.2), (2.6, 0.5)], RUBBER.but(bias=0.8), 14, True, True).aim((-0.4, s * 5.7, 0.2), (0, s, 0.05)), lathe([(2.45, 1.7), (2.9, 1.4), (3.0, 0.4)], on(VEST, 1.4), 12, False, True).aim((-0.4, s * 5.7, 0.2), (0, s, 0.05)))  # ear defenders
        q.add(tube(smooth_path([(-0.4, -8.1, 1.4), (-0.6, -8.4, 6.6), (-0.8, -5.2, 10.6), (-0.8, 0, 12.2), (-0.8, 5.2, 10.6), (-0.6, 8.4, 6.6), (-0.4, 8.1, 1.4)], R(16, 8)), 0.75, on(RUBBER, 1.8), 6, up=(1, 0, 0), flat=0.6))
    if strap: q.add(*[tube(smooth_path([(1.6, s * 7.2, 3.8), (2.0, s * 6.9, 0.0), (3.2, s * 5.6, -4.0)], R(7, 4)), 0.55, on(HIDEDK, 1.4), 5, up=(1, 0, 0), flat=0.5) for s in (-1, 1)])
    return q


def crew_arm(burly=1.0, wrap=False):
    """10.5 long each piece: a sleeve rolled to the elbow, a bare forearm (or one bound in cloth), the glove's cuff."""
    k = burly; u = tube([(-0.6, 0, 0), (2.0, 0, 0), (5.6, 0, 0), (9.0, 0, 0), (11.4, 0, 0)] if not far() else [(-0.6, 0, 0), (5, 0, 0), (11.4, 0, 0)], np.array([4.3, 4.9, 4.7, 4.3, 3.7] if not far() else [4.4, 4.8, 3.8]) * k, SHIRT, 14, least=5, up=(0, 0, 1))
    if fine(): u.warp(lambda x, y, z: (x, y * (1 + 0.035 * math.sin(x * 2.1 + 2 * math.atan2(z, y))), z * (1 + 0.035 * math.sin(x * 1.7 - math.atan2(z, y)))))
    f = tube([(-0.6, 0, 0), (2.4, 0, 0), (5.0, 0, 0), (9.0, 0, 0), (10.8, 0, 0)] if not far() else [(-0.6, 0, 0), (4, 0, 0), (10.8, 0, 0)], np.array([3.3, 3.9, 3.8, 2.8, 2.5] if not far() else [3.5, 3.8, 2.7]) * k, SKIN, 14, least=5, up=(0, 0, 1))
    if far(): return u, f
    f.add(lathe([(-1.4, 3.6), (-1.6, 4.5), (-0.4, 5.0), (0.8, 4.9), (1.6, 4.3), (1.5, 3.6)], SHIRT.mix(TAPE, 0.35).but(bias=0.4), 14, False, False).scale(1, k, k))  # (the roll of its sleeve)
    f.add(lathe([(7.6, 3.1), (7.4, 3.9), (8.2, 4.1), (10.4, 3.4), (10.9, 2.6)], HIDE.but(bias=0.5), 13, False, False).scale(1, k, k))
    if fine() and wrap: f.add(*[hoop((x, 0, 0), (1, 0.16 * (-1) ** i, 0.12), 3.75 * k - 0.10 * i, 0.62, on(TAPE.mix(SHIRT, 0.4), 0.8), 14, 4, flat=0.6) for i, x in enumerate((2.6, 3.9, 5.2, 6.4))])
    if best(): f.add(hoop((8.3, 0, 0), (1, 0, 0), 4.05 * k, 0.32, on(HIDELT, 1.0), 14, 4))
    return u, f


def crew_leg():
    """6.8 long each piece; z the way the knee bends."""
    if far(): return tube([(-1, 0, 0), (3.4, 0, 0), (7.4, 0, 0)], [4.8, 5.0, 4.2], TROUSER, 5, least=5), tube([(-0.6, 0, 0), (3, 0, 0), (7, 0, 0)], [4.3, 4.2, 4.0], TROUSER.mix(PALE, 0.15), 5, least=5)
    t = tube([(-1.4, 0, 0), (1.0, 0, 0), (4.4, 0, 0), (7.6, 0, 0)], [4.7, 5.3, 5.0, 4.3], TROUSER, 14); s = tube([(-0.8, 0, 0), (1.6, 0, 0), (4.2, 0, -0.2), (6.0, 0, 0), (7.0, 0, 0)], [4.2, 4.4, 4.3, 4.9, 4.2], TROUSER.mix(PALE, 0.12), 14)
    if fine(): t.warp(lambda x, y, z: (x, y * (1 + 0.03 * math.sin(x * 2 + 2 * math.atan2(z, y))), z)); s.warp(lambda x, y, z: (x, y * (1 + 0.04 * math.sin(x * 2.4 + 2 * math.atan2(z, y))), z))
    s.add(dome((0.6, 0, 1.2), (4.4, 4.0, 3.9), HIDE.but(bias=1.0), (-1.05, 1.05), (0.50, 1.55), 7, 4, 0.7), *[tube([(x, 4.2 * math.sin(a), 4.0 * math.cos(a)) for a in np.linspace(1.0, tau - 1.0, 9)], 0.5, on(HIDEDK, 0.8), 4, up=(1, 0, 0)) for x in (0.4,)] if fine() else [])
    return t, s


def boot(big=1.0):
    """From the ankle, 4 over the floor."""
    if far(): return loft([(-4.0, 2.0, 7.0, 4.2, 2.6), (-1.0, 1.4, 6.0, 4.0, 2.4), (2.6, -0.6, 4.4, 4.0)], HIDE, 8).scale(big, big, 1)
    q = Part().add(loft([(-2.6, 2.1, 7.0, 4.1, 2.6), (-1.0, 1.9, 6.7, 4.2, 2.4), (0.8, 0.6, 5.2, 4.0, 2.2), (2.4, -0.6, 4.1, 3.8), (4.8, -0.8, 4.3, 4.1)], HIDE, 20, False, True), loft([(-4.0, 2.1, 7.5, 4.6, 2.8), (-3.4, 2.1, 7.7, 4.7, 2.8), (-2.5, 2.1, 7.4, 4.5, 2.8)], HIDEDK, 20, True, True))
    q.add(dome((4.6, 0, -2.4), (4.7, 4.3, 3.7), HIDELT.but(bias=0.8), (-1.5, 1.5), (0.06, 1.5), 8, 4, 0.5))  # a cap over its toes
    q.add(lathe([(0, 4.35), (0.2, 5.0), (1.5, 5.1), (1.8, 4.4)], HIDELT.but(bias=0.6), 16, False, False).aim((-0.8, 0, 3.4), (0, 0, 1), (1, 0, 0)))
    if fine(): q.add(*[tube([(x + 0.3, -2.2, z), (x + 1.1, 0, z + 0.4), (x + 0.3, 2.2, z)], 0.36, on(TAPE.mix(HIDELT, 0.4), 1.4), 4) for x, z in ((4.6, 0.6), (3.8, 1.8), (3.2, 3.0))])
    return q.scale(big, big, 1).paint(lambda c, w: dust(c + np.array([0, 0, 4.0]), w, 5, 0, 0.45))


def glove(s=1.24): return closed(HIDE, HIDELT.but(bias=0.8) if not far() else None, s)


def crew(hair, style='full', burly=1.0, head={}, arm={}, tools=True):
    th, sh = crew_leg(); u, f = crew_arm(burly, **arm)
    return dict(hips=crew_hips(burly, tools), chest=crew_chest(burly), head=crew_head(hair, style, **head), thigh=th, shin=sh, boot=boot(), upper=u, fore=f, fist=glove())


def bar4(path, w, h, m, up=(0, 0, 1), bev=0.0, edge=None):
    """A forged bar along a path: `w` half as wide across, `h` along its up."""
    path = np.asarray(path, float); d = np.gradient(path, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; r = []
    for i, p in enumerate(path): s = np.cross(up, d[i]); s /= np.linalg.norm(s); u = np.cross(d[i], s); r.append(np.array([p - s * w[i] - u * h[i], p + s * w[i] - u * h[i], p + s * w[i] + u * h[i], p - s * w[i] + u * h[i]]))
    q = skin(r, m, True, True); c = path.mean(0); orient(q, lambda x: x - path[np.argmin(((path - x) ** 2).sum(1))])
    return q.bevel(bev, 1, 30) if bev and fine() else q


def quarryman():
    """The pickman: a lamp on his hat, a pick worn bright at both ends."""
    q = crew(Mat(0.430, 0.245, 0.125, 0.10), 'full', head=dict(lamp=True)); H = 27.6; dk = STEEL.mix(IRONDK, 0.45)
    if far(): p = Part().add(tube([(-9, 0, 0), (H + 1.5, 0, 0)], 1.6, HAFT, 5), bar4([(H - 5.0, -15.4, 0), (H - 1.2, -7, 0), (H, 0, 0), (H - 1.2, 7, 0), (H - 5.0, 15.4, 0)], [0.4, 1.9, 2.4, 1.9, 0.4], [0.4, 1.4, 2.0, 1.4, 0.4], STEEL))
    else:
        p = Part().add(tube([(-10, 0, 0), (-8.6, 0, 0), (0, 0, 0), (14, 0, 0), (H, 0, 0), (H + 2.6, 0, 0)], [1.5, 1.85, 1.35, 1.45, 1.7, 1.8], HAFT, 9, up=(0, 1, 0)))
        Y_ = [-15.8, -14.4, -10.5, -6.0, -2.4, 0, 2.4, 6.0, 10.5, 14.4, 15.8]; back = lambda y: H - 0.022 * y * y  # its head: a curved bar, one end a spike, one a chisel
        p.add(bar4([(back(y), y, 0) for y in Y_], [0.10, 0.55, 1.25, 1.75, 2.3, 2.5, 2.3, 1.75, 1.35, 1.0, 0.35], [0.10, 0.55, 1.15, 1.45, 2.0, 2.2, 2.0, 1.45, 1.5, 2.1, 2.3], dk, bev=0.32).paint(lambda c, w: EDGE if abs(c[1]) > 14.0 else STEEL if abs(c[1]) > 9.0 else w))
        p.add(box((H + 0.1, 0, 0), (2.9, 2.9, 2.6), IRON.but(bias=0.5), 0.6))
        if fine(): p.add(*[stud((H, 0, s * 2.6), (0, 0, s), 0.8, STEEL, 1.4, up=(1, 0, 0)) for s in (-1, 1)], *[hoop((x, 0, 0), (1, 0.2, 0), 1.5, 0.42, on(HIDEDK if i % 2 else HIDE, 0.6), 9, 4) for i, x in enumerate(np.arange(-6.8, 4.0, 1.15))])
    q['pick'] = p; return q, {}


def snap(q, cuts, m):
    """What is left of it past each of `cuts` (a place, the way that broke off), the new faces in `m`."""
    me = q.to_mesh(); mats = q._mats + [m]; bm = bmesh.new(); bm.from_mesh(me)
    for at, way in cuts:
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=at, plane_no=unit(way), clear_outer=True)
        for f in bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])['faces']: f.material_index = len(mats) - 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.verts.index_update(); r = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [mats[min(f.material_index, len(mats) - 1)] for f in bm.faces]); bm.free(); return r


def slab(k):
    """The temple stone it hides behind, 8 thick, 56 wide, 34 tall: whole (0) to a last broken third (3)."""
    q = block((0, 0, 0), (3.6, 28, 17), STONE, 7, 0.9, 5, 0.015, WORN)
    if not far():
        for y, z, a, b in ((0, 14.4, 25.4, 1.5), (0, -14.4, 25.4, 1.5), (25.2, 0, 1.6, 12.8), (-25.2, 0, 1.6, 12.8)): q.add(box((3.7, y, z), (0.95, a, b), PALE.but(bias=0.8), 0.4))  # a raised border
        for s in (-1, 1):  # iron on its corners, gold bolts through it
            for t in (-1, 1):
                q.add(box((0, s * 24.8, t * 14.8), (4.9, 3.6, 2.6), IRON.mix(IRONDK, 0.3).but(bias=1.2), 0.5))
                if fine(): q.add(stud((5.0, s * 26.0, t * 14.8), (1, 0, 0), 0.95, GOLD, 2.4), stud((5.0, s * 22.8, t * 14.8), (1, 0, 0), 0.95, GOLD, 2.4))
        for s in (-1, 1): q.add(tube(smooth_path([(-3.4, s * 13, -5.0), (-6.4, s * 13, -4.0), (-6.4, s * 13, 4.0), (-3.4, s * 13, 5.0)], R(8, 5)), 0.95, IRON, 6, up=(0, 1, 0)))  # its grips
    else: q.add(box((0, 0, 0), (4.3, 29, 2.4), IRON.but(bias=0.8)))
    out = [[], [((0, 19, 17), (0.05, 1, 0.9)), ((0, 25, 9), (-0.1, 1, 0.35))], [((0, -20, -17), (0.1, -1, -0.8)), ((0, -26, -8), (0, -1, -0.2)), ((0, -8, 14.8), (0.1, -0.12, 1))], [((0, -14, 17), (0.05, -1, 0.75)), ((0, -20, 6), (-0.1, -1, 0.3)), ((0, 21, -17), (0, 1, -0.7)), ((0, 21, 4), (0.1, 1, 0.1))]]
    cuts = [c for l in out[:k + 1] for c in l]; q = snap(q, cuts, MID.mix(STONE, 0.5)) if cuts else q; T = q.tree()
    if fine(): q.add(runes(1, 4.0, 2.4).move(3.9, 0, 0), *[runes(3 if s < 0 else 0, 2.5, 2.2).move(3.8, s * 14.6, 0) for s in (-1, 1) if (s > 0 or k < 3)])
    elif not far(): q.add(hoop((3.9, 0, 0), (1, 0, 0), 5.4, 0.8, on(AMBER, 2.4), 4, 4))
    ink = Mat(0.10, 0.075, 0.065, 0.0)
    for i, l in enumerate(([(8, -9, 17), (8, -5, 9), (8, -8, 2), (8, -3, -5), (8, -6, -17)], [(8, 17, -17), (8, 11, -9), (8, 14, -1), (8, 7, 6), (8, 12, 15)], [(8, -27, 1), (8, -19, 4), (8, -13, -2), (8, -4, 3), (8, 6, -3), (8, 18, 1)])[:k]): q.add(vein(T, l, (1, 0, 0), 0.75, 3 + i, 3.0, ink, False), vein(T, l, (1, 0, 0), 0.32, 3 + i, 3.4, EMBER, False) if fine() else Part())
    return q


def fallen():
    """The slab where it dropped, a wall 56 wide along y with its foot on the floor: in three, each leaning its own way, chips round them."""
    q = Part()
    for i, (a, b, lean, turn, z) in enumerate(((-29, -8, 0.10, 0.10, 13.4), (-8, 9.5, -0.13, -0.07, 11.6), (9.5, 29, 0.07, 0.13, 14.6))):
        c = slab(1 if i else 0); f = lambda y, s, k: ((0, y, 6), (0.12 * s, s, 0.22 * k)); c = snap(c, [f(a + 0.5, -1, 1 if i % 2 else -1)] * (i > 0) + [f(b - 0.5, 1, 1 if i % 2 else -1)] * (i < 2), MID.mix(STONE, 0.5)); m = (a + b) / 2
        q.add(snap(c.move(0, -m, 0).turn('x', -lean).turn('y', 0.10 * (-1) ** i).turn('z', turn).move(0.8 * (-1) ** i, m, z), [((0, 0, 0.05), (0, 0, -1))], DARK))
    for i in range(9 if not far() else 3): a = i * 2.4; q.add(rock((6.2 * math.cos(a) + 2.5 * (1 if math.cos(a) > 0 else -1), -26 + 52 * ((i * 0.382) % 1), 1.0), (2.4 + 1.4 * rnd(i, 1), 2.6 + 1.6 * rnd(i, 2), 2.0 + 1.0 * rnd(i, 3)), (STONE, PALE, MID)[i % 3], 300 + i, 13, 0.3, 0.3, WORN))
    return q


def slabbearer():
    """The wall: broad as a door, studded leather on his shoulders, two plaits in gold rings, behind a stone cut out of the temple."""
    q = crew(Mat(0.560, 0.255, 0.095, 0.10), 'braid', 1.08, head=dict(strap=True), arm=dict(wrap=True), tools=False)
    if not far():
        c = q['chest']; T = c.tree()
        for s in (-1, 1):
            p = Part()
            for j, (z, r) in enumerate(((0.0, 1.0), (-2.6, 1.10))): p.add(dome((0, 0, z), (7.0 * r, 6.4 * r, 5.2), (HIDE, HIDELT)[j == 0].but(bias=1.0 + 0.3 * (1 - j)), (0, tau), (0.35, 1.50), 14, 4, 0.8, HIDEDK))
            p.add(ball((0, 0, 5.0), (1.5, 1.5, 0.9), GOLD.but(bias=1.8), 10, 5))
            if fine(): p.add(*[stud((7.0 * math.cos(a), 6.4 * math.sin(a), 1.8), (math.cos(a), math.sin(a), 0.5), 0.72, GOLD, 2.4) for a in np.arange(8) * tau / 8 + 0.2])
            c.add(p.turn('x', -s * 0.42).move(0, s * 12.6, 33.4))
        q['hips'].add(band(21.6, 10.6, 14.2, 1.6, 0.7, HIDELT.but(bias=1.2), 2.1, 28, c=(0.8, 0)))  # a brace for his back
    for k in range(4): q['slab%d' % k] = slab(k)
    q['fallen'] = fallen()
    return q, {}


def bit(m, tip):
    """An auger, from its shank at 29 to its point at 44."""
    if far(): return lathe([(29, 2.0), (36, 2.6), (44, 0.2)], m, 5, False, True, 5)
    n, st = sides(18, 9), R(22, 10); r = []
    for i, x in enumerate(np.linspace(31.5, 44.4, st)):
        u = i / (st - 1); R0 = 3.5 * (1 - 0.92 * ss(0.30, 1.0, u)) * (0.75 + 0.25 * ss(0, 0.12, u)); a = np.arange(n) * tau / n; w = R0 * (0.72 + 0.28 * np.cos(2 * (a - x * 0.72)) ** 3) if u < 0.98 else np.full(n, 0.15); r.append(np.stack([np.full(n, x), w * np.cos(a), w * np.sin(a)], 1))
    q = skin(r, m, True, True); q.paint(lambda c, w: tip if c[0] > 40.5 or math.hypot(c[1], c[2]) > 2.55 else w); return q.add(lathe([(28.6, 1.9), (31.8, 1.9)], m, 10, False, False))


def driller():
    """The drill crew: brass goggles, ear defenders, a compressor on his back, a jackhammer striped yellow and black."""
    q = crew(Mat(0.300, 0.190, 0.120, 0.10), 'short', head=dict(goggles=True)); YEL = HAT.but(gloss=0.6)
    c = q['chest']
    if not far():  # the air tanks, their straps and gauge
        for s in (-1, 1): c.add(lathe([(-7.6, 0.8), (-7.0, 2.6), (-5.6, 3.6), (5.0, 3.6), (6.6, 2.6), (7.2, 1.0), (8.4, 1.0), (8.6, 0.4)], VEST.mix(HATDK, 0.35).but(gloss=0.6), 14, True, True).aim((-12.4, s * 3.8, 26.4), (0, 0, 1), (1, 0, 0)))
        if fine(): c.add(*[tube([(-9.6, -7.8, z), (-14.0, -8.0, z), (-16.6, -4.0, z), (-15.2, 0, z), (-16.6, 4.0, z), (-14.0, 8.0, z), (-9.6, 7.8, z)], 0.7, on(IRON, 1.0), 5, flat=1.5) for z in (22.8, 29.8)], tube([(-12.4, -3.8, 35.0), (-12.4, 3.8, 35.0)], 0.8, IRON, 7, up=(1, 0, 0)), lathe([(-0.8, 1.7), (0.8, 1.9), (1.0, 1.5)], IRON.but(bias=1.0), 12, True, True).aim((-13.6, 0, 35.6), (-0.8, 0, 0.7)), lathe([(1.0, 1.45), (1.05, 0.2)], on(CREAM, 2.0), 10, False, True).aim((-13.6, 0, 35.6), (-0.8, 0, 0.7)))
    else: c.add(box((-12.6, 0, 26.4), (3.2, 7.0, 7.2), VEST.mix(HATDK, 0.35)))
    d = Part()
    if far(): d.add(lathe([(2, 4.4), (22, 4.8), (28, 2.4)], YEL, 6, True, False, 6), tube([(1, -9, 1), (1, 9, 1)], 1.6, RUBBER, 4, up=(1, 0, 0)))
    else:
        d.add(lathe([(0.4, 2.0), (1.0, 4.4), (2.0, 5.3), (6.2, 5.3), (6.8, 4.9), (11.4, 4.9)], YEL, 18, True, False), lathe([(18.4, 4.9), (20.4, 4.9), (21.4, 4.1), (21.4, 3.0)], YEL, 18, False, False))
        n = sides(16, 12) // 2 * 2; X = np.linspace(11.4, 18.4, R(5, 3)); st = skin([np.stack([np.full(n, x), 5.0 * np.cos(np.arange(n) * tau / n + 0.16 * (x - 11.4)), 5.0 * np.sin(np.arange(n) * tau / n + 0.16 * (x - 11.4))], 1) for x in X], YEL, False, False); st.m = [RUBBER if (i % n) // 1 % 2 else YEL for i in range(len(st.f))]; d.add(st)  # hazard stripes wound round it
        d.add(*[hoop((x, 0, 0), (1, 0, 0), 5.05, 0.42, on(IRON, 0.8), 18, 4) for x in (11.2, 18.6)] if fine() else [])
        d.add(lathe([(21.0, 3.2), (28.8, 2.9), (29.4, 2.2)], IRONDK, 14, False, True), *[lathe([(x - 0.42, 3.0), (x - 0.42, 4.2 - 0.08 * i), (x + 0.42, 4.2 - 0.08 * i), (x + 0.42, 3.0)], IRON.but(bias=0.4), 16, False, False) for i, x in enumerate(np.arange(22.6, 28.4, 1.45))])  # its cooling fins
        d.add(box((6.4, 0, 5.8), (3.6, 2.3, 1.5), IRON.but(bias=0.8), 0.6), tube([(1.0, -9.4, 1.0), (1.0, 9.4, 1.0)], 1.05, IRON, 8, up=(1, 0, 0)), *[tube([(1.0, s * 5.4, 1.0), (1.0, s * 10.6, 1.0)], [1.75, 1.6], RUBBER.but(bias=0.5), 9, up=(1, 0, 0)) for s in (-1, 1)])
        d.add(tube(smooth_path([(15.4, -4.0, 2.4), (14.6, -7.4, 4.4), (10.4, -8.4, 6.2), (7.2, -8.6, 8.6)], R(9, 5)), np.linspace(1.35, 1.75, R(9, 5)), STEEL, 9))  # the exhaust
        if fine(): d.add(ball((7.0, -8.6, 8.9), (1.35, 1.35, 0.5), on(VOID, 1.4), 9, 4), *[stud((x, s * 1.5, 7.3), (0, 0, 1), 0.5, GOLD, 1.8, up=(1, 0, 0)) for x in (4.0, 8.8) for s in (-1, 1)], lathe([(0, 1.5), (0.7, 1.4)], on(CREAM, 1.8), 10, False, True).aim((6.4, 0, 7.2), (0, 0, 1), (1, 0, 0)))
    q['drill'] = d; q['bit'] = bit(STEEL.mix(IRONDK, 0.45), STEEL); q['hotbit'] = bit(LAVA, HOT)
    k = R(17, 5); q['hose'] = tube(np.stack([np.linspace(0, 38, k), np.zeros(k), np.zeros(k)], 1), 1.0 + 0.18 * (np.arange(k) % 2) * fine(), RUBBER, 7, least=4)
    return q, dict(hose=lambda x, y, z: ss(3, 35, x))


# --- The priests ------------------------------------------------------------------------------------------------------------

EARTH = Mat(0.385, 0.280, 0.215, 0.05); EARTHLT = Mat(0.510, 0.385, 0.290, 0.06); EARTHDK = Mat(0.190, 0.138, 0.112, 0.04); BRASS = Mat(0.880, 0.610, 0.220, 0.62); STONESKIN = Mat(0.540, 0.420, 0.320, 0.08)
CHAR = Mat(0.185, 0.145, 0.150, 0.06); CHARLT = Mat(0.275, 0.205, 0.200, 0.07); CHARDK = Mat(0.085, 0.065, 0.072, 0.04); BASALT = Mat(0.225, 0.180, 0.178, 0.14); BASALTLT = Mat(0.330, 0.268, 0.255, 0.16); BASALTDK = Mat(0.130, 0.105, 0.108, 0.10); CINDER = Mat(0.200, 0.150, 0.140, 0.10)
FIRE = lit(1.0, 0.50, 0.15)


def spar(at, way, long, r, m=AMBER, seed=1, n=6):
    """A crystal with a light in it: six cut sides, each its own shade, a paler point."""
    way = unit(way); n = 4 if far() else n; a = np.arange(n) * tau / n + rnd(seed) * 2; k = 0.88 + 0.24 * np.array([rnd(i, seed) for i in range(n)]); ring = lambda x, s, d=0.0: np.stack([np.full(n, x * long), s * r * k * np.cos(a) + d, s * r * k * np.sin(a)], 1)
    q = skin([ring(-0.10, 0.74), ring(0.66, 1.0), ring(1.0, 0.05, 0.25 * r)], m, False, True); shade = lambda i, up: m.mix(CREAM, 0.42 + 0.3 * (i % 2)) if up else m.mix(EMBER, (0.10, 0.52, 0.0, 0.62, 0.28, 0.42)[i % 6])
    q.m = [shade(i % n, i >= n) for i in range(len(q.f))]; return q.aim(at, way, (0, 0, 1) if abs(way[2]) < 0.9 else (1, 0, 0))


def cluster(at, way, long, r, seed, n=4, m=AMBER):
    """Crystals grown out of one place, the tallest in the middle."""
    way = unit(way); u = unit(np.cross(way, (0.3, 1, 0.2))); w = np.cross(way, u); q = spar(at, way, long, r, m, seed)
    for i in range(n if not far() else 1): a = i * tau / n + rnd(seed, i); d = math.cos(a) * u + math.sin(a) * w; q.add(spar(np.asarray(at) + d * r * 0.9, way + d * (0.55 + 0.35 * rnd(i, seed, 2)), long * (0.42 + 0.28 * rnd(i, seed)), r * (0.55 + 0.2 * rnd(seed, i, 3)), m, seed + i + 1))
    return q


def shingles(rows, m, edge, seed, cx=-0.6, gap=1.0):
    """Cut stones laid round the shoulders like tiles: rows of (z, half depth, half width, lean, n, half wide, half tall), the first on top."""
    q = Part()
    for j, (z, rx, ry, lean, n, w, h) in enumerate(rows):
        k = n if not far() else max(5, n // 2)
        for i in range(k):
            a = (i + 0.5 * (j % 2 == 0)) * tau / k; c, s_ = math.cos(a), math.sin(a); g = rnd(i, j, seed); out = unit((c / rx, s_ / ry, lean / (0.5 * (rx + ry)))); wide = w * (n / k) * (0.8 + 0.35 * abs(c)) * gap
            b = block((0, 0, 0), (0.95, wide, h * (0.92 + 0.2 * g)), m[int(g * len(m)) % len(m)], seed + 13 * j + i, 0.32, 3 if fine() else 1, 0.10, edge); q.add(b.aim((cx + rx * c, ry * s_, z + 0.6 * (g - 0.5) - (2.4 if j == 0 else 1.0) * max(0, c) ** 2), out, (0, 0, 1)).paint(lambda c_, w_, j=j: w_.but(bias=w_.bias + 0.4 * (len(rows) - j))))
    return q


DROP = lambda x, y, z: min(1.0, max(0.0, (27.0 - z) / 27.0))


def geomancer():
    """The one that hears the stone: an earth-brown robe hemmed in brass, tiles of the temple over its shoulders with amber grown through them,
    a gnarled staff whose claw holds the largest."""
    def gown():
        q = robe([(0, 31, 6.8, 8.8, 0), (0.25, 24, 6.8, 8.3, 0), (0.45, 18, 8.0, 9.4, -0.3), (0.75, 8, 11.4, 12.2, -1.3), (1, 0.6, 14.6, 14.6, -3.0)], EARTH, EARTHDK, BRASS, 0.13, 3.1, 11, 0.075, EARTHLT)
        if far(): return q
        T = q.tree(); c = [[((0.42 - 0.10 * v) * w, 26.5 + (3.4 - 26.5) * v - 2.4 * (1 - abs(w)) * (v > 0.99)) for w in (-1, -0.80, 0, 0.80, 1)] for v in np.linspace(0, 1, R(9, 4))]; p = cloth(T, c, 0.8, 0.7, on(EARTHDK, 1.2))
        for i in range(len(c) - 1): p.m[i * 4] = p.m[i * 4 + 3] = on(BRASS, 1.7)
        q.add(p)
        for z, k, s in ((15.6, 1, 1.05), (9.2, 3, 0.8)) if fine() else ((13.6, 1, 1.2),): at, out = spot(T, 0, z, 1.25); q.add(runes(k, s, 2.4).aim(at, out))
        return q
    def chest():
        q = loft([(20, 0, 7.0, 8.4), (26, 0.2, 7.6, 10.0), (31, 0.0, 7.4, 10.8), (34.0, -0.8, 5.0, 7.0), (36.0, -1.6, 3.8, 4.6)], EARTHDK, 18, False, True)
        q.add(shingles([(33.8, 6.8, 9.6, 1.35, 9, 3.3, 3.0), (30.6, 9.6, 13.4, 0.62, 11, 3.6, 3.5)], (STONE, PALE, STONE.mix(PALE, 0.5), MID.mix(STONE, 0.6)), WORN, 31))
        if not far():
            q.add(band(20.4, 7.4, 8.9, 1.5, 0.8, HIDE.but(bias=0.8), 2.1, 24)); at = np.array((8.4, 0, 20.4))  # a belt, split geode for a buckle
            q.add(rock(at, (1.6, 3.4, 3.0), DARK.but(bias=1.6), 9, 14, 0.2, 0.2, STONE), lathe([(0, 2.3), (0.4, 1.9)], on(BRASS, 2.2), 9, False, True).aim(at + (1.35, 0, 0), (1, 0, 0)), *[spar(at + (1.4, y, z), (1, y * 0.35, z * 0.35), 1.9, 0.72, AMBER.but(bias=3.0), 20 + i) for i, (y, z) in enumerate(((0, 0), (1.0, 0.6), (-0.9, 0.7), (0.2, -1.1)))])
            if fine():  # stones on cords
                for y, l in ((5.4, 7.0), (-5.0, 5.4)): q.add(tube([(7.4, y, 19.8), (8.8, y * 1.06, 19.8 - l)], 0.32, on(HIDELT, 1.4), 4, up=(0, 1, 0)), rock((9.0, y * 1.08, 18.4 - l), (1.5, 1.3, 1.9), PALE.but(bias=1.4), 40 + int(l), 12, 0.2, 0.2, WORN))
        for s in (-1, 1):  # amber through the tiles, a fan over each shoulder
            q.add(cluster((-2.2, s * 11.4, 34.2), (-0.32, s * 0.62, 1.0), 13.5, 2.5, 60 + s, 4), cluster((-6.6, s * 6.6, 34.2), (-0.62, s * 0.28, 1.0), 9.4, 1.9, 70 + s, 3) if not far() else Part())
        return q
    def head():
        q = cowl(EARTH, VOID, BRASS, ((-8.0, 0, 5.4), (-11.4, 0, 8.4), (-14.0, 0, 9.6)), 0.96); q.add(eyes(AMBER, 2.6, 0.2, 5.6, 2.1, 1.25, 0.34, 1.0, 0))
        if fine(): q.add(tube(smooth_path([(7.6, 0, 8.6), (2.0, 0, 10.3), (-4.0, 0, 11.0), (-9.4, 0, 10.6)], 12), 0.34, on(BRASS, 1.0), 4, up=(0, 1, 0)))
        if not far(): q.add(rock((6.9, 0, 9.3), (1.3, 1.9, 1.7), DARK.but(bias=1.6), 5, 12, 0.2, 0.2, STONE), spar((7.5, 0, 9.3), (1, 0, 0.55), 3.0, 1.15, AMBER.but(bias=2.4), 7))
        return q.scale(0.95).turn('y', -0.58).move(1.4, 0, 40.6)
    def staff():  # along z, its grip at 0: 25 below it, the crystal's middle 27 above
        if far(): return Part().add(tube([(0, 0, -25), (0, 0, 21)], 1.6, HAFT, 4, up=(1, 0, 0)), spar((0, 0, 19.5), (0, 0, 1), 14.0, 4.0, AMBER, 3))
        z = np.linspace(-24, 20.5, R(15, 7)); p = np.stack([0.7 * np.sin(z * 0.23) * ss(3, 9, 5) + 0.35 * np.sin(z * 0.6 + 1), 0.5 * np.sin(z * 0.29 + 2), z], 1); p[np.abs(z) < 4, :2] *= 0.25
        q = Part().add(tube(p, 1.45 + 0.22 * np.sin(z * 1.1) + 0.45 * np.array([ss(12, 20, k) for k in z]), HAFT, 9, up=(1, 0, 0)), lathe([(0, 1.7), (1.6, 1.6), (5.0, 0.15)], IRON, 8, True, True).aim((p[0][0], p[0][1], -22.6), (0, 0, -1), (1, 0, 0)))
        for i in range(4):  # its claw: roots curled round the crystal
            a = i * tau / 4 + 0.5; c, s_ = math.cos(a), math.sin(a); q.add(claw([(p[-1][0] * 0.6, p[-1][1] * 0.6, 18.6), (c * 3.4, s_ * 3.4, 21.6), (c * 5.0, s_ * 5.0, 26.0), (c * 3.9, s_ * 3.9, 30.8), (c * 1.6, s_ * 1.6, 32.6)], 1.35, (HAFT, HAFTDK)[i % 2], n=7, steps=10))
        q.add(spar((0, 0, 20.6), (0, 0, 1), 13.4, 3.5, AMBER, 3), *[spar((0.9 * math.cos(b), 0.9 * math.sin(b), 20.6), (math.cos(b) * 0.5, math.sin(b) * 0.5, 1), 5.6, 1.5, AMBER, 8 + i) for i, b in enumerate((0.6, 2.8, 4.6))])
        if fine(): q.add(*[hoop((np.interp(h, z, p[:, 0]), np.interp(h, z, p[:, 1]), h), (0, 0, 1), 1.75, 0.45, on(BRASS, 0.8), 11, 4) for h in (-8.4, 8.6, 17.0)], *[hoop((np.interp(h, z, p[:, 0]), np.interp(h, z, p[:, 1]), h), (0.2, 0, 1), 1.55, 0.42, on(HIDEDK, 0.6), 9, 4) for h in np.arange(-3.6, 4.0, 1.2)], *[spar((np.interp(h, z, p[:, 0]) + 1.0 * math.cos(b), np.interp(h, z, p[:, 1]) + 1.0 * math.sin(b), h), (math.cos(b), math.sin(b), 0.9), 3.2, 0.85, AMBER, int(h) + 60) for h, b in ((12.6, 0.4), (-13.0, 2.4), (-17.0, 5.0))])
        return q
    grip = closed(STONESKIN, None, 1.06); palm = spread(STONESKIN, DARK)
    if best(): grip.add(hoop((-1.8, 0, 0), (1, 0, 0), 1.9, 0.5, on(BRASS, 0.8), 10, 4)); palm.add(hoop((-1.6, 0, 0), (1, 0, 0), 1.6, 0.45, on(BRASS, 0.8), 10, 4))
    sh = Part().add(spar((0, 0, -0.2), (0, 0, 1), 3.4, 1.35, AMBER, 5), spar((0, 0, 0.2), (0, 0, -1), 2.6, 1.35, AMBER, 5))
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.9, 5.7, EARTH, VOID, BRASS), grip=grip, palm=palm, staff=staff(), shard=sh), dict(robe=DROP, sleeve=past_elbow())


def cinderpriest():
    """The one that carries the fire: a robe burnt black, its hem still alight, basalt split by magma over its shoulders, coals standing out of its
    back, and a piece of the Colossus's heart between its hands."""
    def gown():
        q = robe([(0, 31, 6.8, 8.8, 0), (0.25, 24, 6.8, 8.3, 0), (0.45, 18, 8.0, 9.4, -0.3), (0.75, 8, 11.6, 12.4, -1.3), (1, 0.6, 15.0, 15.0, -3.2)], CHAR, CHARDK, FIRE, 0.36, 5.7, 13, 0.085, CHAR.mix(EMBER.but(glow=False), 0.45))
        if far(): T = q.tree(); return q.add(vein(T, [(14, 0, 3), (11, 1, 9), (9, 0, 15)], (1, 0, 0), 0.6, 2, 1.6, FIRE))
        q.add(tube(q.outer[-1], 0.5, on(FIRE, 0.8), 5, closed=True)); T = q.tree()
        for i, (l, w) in enumerate((([(15, -0.4, 1.5), (13, 1.0, 6), (11, -0.4, 10), (9, 0.8, 15.5), (8, 0, 20)], (1, 0, 0)), ([(13, 6.0, 2.5), (11, 5.0, 8), (9, 6.4, 13)], (1, 0.35, 0)), ([(13, -6.4, 2.5), (11, -5.2, 7), (9, -6.6, 11.5)], (1, -0.35, 0)), ([(11, 1.0, 10), (10, 3.6, 13)], (1, 0, 0)), ([(-16, 1, 3), (-12, -1, 9), (-9, 1.4, 14)], (-1, 0, 0)), ([(-1, 14, 3), (0, 12, 8.5), (-1, 10, 13)], (0, 1, 0)), ([(-1, -14, 3), (0, -12, 7.5), (1, -10, 12)], (0, -1, 0)))): q.add(vein(T, l, w, 0.62, 3 + i, 1.8, FIRE))
        return q
    def chest():
        q = loft([(20, 0, 7.0, 8.4), (26, 0.2, 7.6, 10.0), (31, 0.0, 7.4, 10.8), (34.0, -0.8, 5.0, 7.0), (36.0, -1.6, 3.8, 4.6)], CHARDK, 18, False, True)
        if not far(): q.add(loft([(27.4, -0.5, 10.0, 13.9), (30.6, -0.6, 9.5, 13.3), (33.6, -0.7, 7.2, 10.0), (35.2, -0.8, 5.4, 7.6)], EMBER, 20, True, False).paint(lambda c, w: CHARDK if c[2] < 27.6 else EMBER.mix(FIRE, 0.35 + 0.65 * ss(-6, 7, c[0]))))  # (the fire under the stones)
        q.add(shingles([(33.8, 7.0, 9.8, 1.35, 8, 3.5, 2.7), (30.2, 9.9, 13.8, 0.62, 10, 3.8, 3.2)], (BASALT, BASALTLT, BASALT, BASALTDK), BASALTLT.mix(WORN, 0.30), 47, gap=0.80))
        if not far():
            q.add(band(20.4, 7.4, 8.9, 1.4, 0.8, HIDEDK.but(bias=0.8), 2.1, 24), lathe([(-0.4, 3.0), (0.8, 3.0), (1.4, 2.4), (1.2, 2.0)], IRON.but(bias=1.6), 6, False, False, 6).aim((8.2, 0, 20.4), (1, 0, 0)), ball((8.7, 0, 20.4), (1.0, 2.1, 2.1), on(FIRE, 2.4), 10, 6))
            if fine(): q.add(*[Part().add(tube([(6.6, s * 5.2, 19.8), (8.2, s * 5.8, 14.8)], 0.36, on(IRON, 1.4), 4, up=(0, 1, 0)), lathe([(-1.9, 0.4), (-1.5, 1.5), (0.4, 1.9), (1.2, 1.2)], IRONDK.but(bias=1.6), 9, True, False).aim((8.4, s * 5.9, 13.2), (0, 0, 1), (1, 0, 0)), ball((8.4, s * 5.9, 14.0), (1.35, 1.35, 1.2), on(FIRE, 1.8), 8, 5)) for s in (-1, 1)])  # little censers of coals
        for i, (y, z, l, r) in enumerate(((0, 34.6, 18.0, 2.9), (-6.4, 33.6, 14.6, 2.6), (6.4, 33.6, 15.6, 2.6), (-10.8, 32.6, 10.6, 2.2), (10.8, 32.6, 9.8, 2.2)) if not far() else ((0, 34.6, 14.5, 3.2), (-7, 33.6, 11.0, 2.8), (7, 33.6, 11.0, 2.8))):  # coals, alight at the point
            sp = spire((-6.2 + abs(y) * 0.28, y, z), (-0.52 + abs(y) * 0.02, y * 0.055, 1.0), l, r, CINDER, BASALTLT, 150 + i); hi = sp.v[:, 2].max(); q.add(sp.paint(lambda c, w, hi=hi: FIRE.mix(HOT, ss(hi - 3.0, hi, c[2])) if c[2] > hi - 3.2 else w))
            if fine(): T = sp.tree(); q.add(vein(T, [(9, y, z + 1), (9, y * 1.1 + 0.5, z + l * 0.3), (9, y * 1.2 - 0.2, z + l * 0.6)], (1, 0, 0), 0.5, 7 + i, 1.4, FIRE, False))
        return q
    def head():
        q = cowl(CHAR, VOID, FIRE, ((-8.0, 0, 5.6), (-11.0, 0, 9.6), (-12.6, 0, 13.4)), 0.95, 0.70); q.add(eyes(AMBER, 2.6, 0.2, 5.6, 2.1, 1.25, 0.42, 1.0, 0))
        if not far(): T = q.tree(); q.add(*[vein(T, l, w, 0.48, 11 + i, 1.4, FIRE, False) for i, (l, w) in enumerate((([(7, 0.3, 12), (3, -0.9, 12), (-1.5, 0.8, 13), (-6, 0, 13)], (0, 0, 1)), ([(4, 8, 4), (0, 8, 5.6), (-5, 6, 7)], (0, 1, 0.4)), ([(4, -8, 4), (0, -8, 6.2), (-5, -6, 7)], (0, -1, 0.4))))])
        return q.scale(0.95).turn('y', -0.58).move(1.4, 0, 40.6)
    core = ball((0, 0, 0), (4.4, 4.4, 4.4), FIRE, 18, 12); core.paint(lambda c, w: FIRE.mix(HOT, 0.25 + 0.75 * ss(-0.2, 0.9, math.sin(c[0] * 1.1 + 2 * c[2]) * math.cos(c[1] * 1.3 - c[2]))))
    crust = Part()
    if not far():
        b = rock((0, 0, 0), (4.9, 4.9, 4.9), BASALTDK, 3, 40, 0.2, 0.0, BASALT); b = snap(b, [((3.5, 0, 0), (-1, 0, 0)), ((0, 2.0, 0), (0.15, 1, 0.1)), ((0, -1.8, 0), (0.1, -1, 0.3)), ((0, 0, 1.7), (0.1, 0.35, 1)), ((0, 0, -2.0), (0.2, -0.2, -1))], EMBER); crust = b.bevel(0.16, 1, 30).move(-4.4, 0, 0)  # (its foot at 0, on the core's skin)
    else: crust = box((0.2, 0, 0), (0.5, 1.6, 1.6), BASALTDK)
    grip = spread(CINDER, FIRE)
    if fine(): T = grip.tree(); grip.add(vein(T, [(0, 0, 2), (2, 0.4, 2), (4, -0.3, 2)], (0, 0, 1), 0.3, 3, 1.2, FIRE, False), vein(T, [(0, 0, -2), (2, -0.4, -2), (4, 0.5, -2)], (0, 0, -1), 0.34, 4, 1.2, FIRE, False))
    em = Part().add(spar((0, 0, 0), (0, 0, 1), 1.5, 0.6, FIRE, 2, 4), spar((0, 0, 0.2), (0, 0, -1), 0.9, 0.6, FIRE, 2, 4))
    return dict(robe=gown(), chest=chest(), hood=head(), sleeve=sleeve_(3.9, 5.7, CHAR, VOID, FIRE), palm=grip, core=core, crust=crust, ember=em), dict(robe=DROP, sleeve=past_elbow())


KIN = dict(Rubble=rubble, Stomper=stomper, RockHurler=rockhurler, Quarryman=quarryman, SlabBearer=slabbearer, Driller=driller, Geomancer=geomancer, CinderPriest=cinderpriest)
STONEBORN = ('Rubble', 'Stomper', 'RockHurler')  # (cut stone: every face flat)
STANDS = dict(Stomper=('hips', 'chest'), RockHurler=('hips', 'chest'), Quarryman=('hips', 'chest'), SlabBearer=('hips', 'chest'), Driller=('hips', 'chest'), Geomancer=('robe', 'chest', 'hood'), CinderPriest=('robe', 'chest', 'hood'))  # what stands as it was modelled: groups that shade each other


def write(out, name):
    """Its groups at each fineness, and how far each corner of one follows its bend."""
    m = Model(); stands = STANDS.get(name, ())
    for li, k in enumerate(Model.LODS):
        Q.k = k; parts, weights = KIN[name]()
        for g, p in parts.items():
            if k < 0.4: p.paint(lambda c, w: w.but(ink=False) if w.bias > 0.9 else w)  # (small: only its outside is edged)
            m.put(li, g, p, weights.get(g))
    m.save(out, near=lambda n: [o for o in stands if o != n] if n in stands else [], against=lambda n: [], longest=(3.4 if name in STONEBORN else 5.5, 8.0, 26.0), rays=48, reach=8.0, dark=0.62, angle=14 if name in STONEBORN else 34, free=[g for g in m.groups if g not in stands])


Q.sharp = 0.42  # (only a stone's sharper edges are worn)

if __name__ == '__main__':
    Model.LODS = Model.LODS if len(Model.LODS) == 1 else (1.0, 0.58, 0.30)
    if os.environ.get('LEVEL'): Model.LODS = (float(os.environ['LEVEL']),)
    for name in sys.argv[2:] or KIN: write('%s/%s.bytes' % (sys.argv[1], name), name)
