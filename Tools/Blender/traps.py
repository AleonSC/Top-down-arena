"""The room traps (Assets/Scripts/Game/Views/Models/TrapModels.cs lays and poses them): the spike plate, the slow field, the set laser's posts, rails and hub;
and the map turrets (TurretModels.cs), standing and in a wall.

  python traps.py <folder> [Name ...]      QUICK=1: only the finest level, to look at while shaping
A plate is laid square by square: `tile` is one 50 by 50 floor square, `edge` a rail along its +y side, `corner` stands on its (+x, +y) corner. What moves, turns
or repeats is a piece (PIECES), modelled about its own 0. `light`, `strip`, `orb`, `lens` and `ring` are lights the pose colours (bmHot)."""
from ability_kit import *
from engines import ang, rect, ngon, stack, prism, case, side_, front, rod, decal, put, rivets, vents, hazard, LIVE

IRON = Mat(0.115, 0.115, 0.135, 0.45); STEEL = Mat(0.30, 0.31, 0.36, 0.75); BRIGHT = Mat(0.74, 0.77, 0.84, 1.0); PIT = Mat(0.012, 0.010, 0.014, 0.0, ink=False)
RED = look('RoomTrapRed', 0.5); REDDARK = Mat(0.34, 0.07, 0.08, 0.35); NIGHT = Mat(0.095, 0.080, 0.150, 0.5); PLUM = Mat(0.235, 0.180, 0.370, 0.7); COIL = Mat(0.52, 0.34, 0.62, 0.95)
H = 25.0                       # half a floor square
SOCKETS = [(x, y) for x in (-12.5, 12.5) for y in (-12.5, 12.5)]


def slab(m, top, seam=0.35, z=1.1): return prism(rect(H - seam, H - seam), 0, z, m, lighter(m, 0.22), 0.4, False, top)


def rail(m, lt, w=2.6, z=3.2):
    """A tile's border along its +y side, end to end with the next one's; its light runs in a groove along the top."""
    q = prism(rect(H, w / 2, 0, 0, H - w / 2), 0, z, m, lt, 0.6, False)
    if fine(): q.add(*[case((x, H - w - 0.7, 0.9), (2.0, 0.9, 0.9), m, lt, 0.3) for x in (-16.7, 0, 16.7)])
    return q


def strip(m, w=2.6, z=3.2): return decal(rect(H, 0.42, 0, 0, H - w / 2), z + 0.08, m, 0.8)


# --- The spike plate --------------------------------------------------------------------------------------------------------

def spike_plate():
    L = LIVE(3.0)
    def tile():
        q = slab(IRON, darker(IRON, 0.25))
        for x, y in SOCKETS:  # a bolted steel seat with a square throat the spike comes up
            q.add(prism(rect(9.4, 9.4, 2.6, x, y), 1.0, 2.1, STEEL.mix(IRON, 0.45), STEEL, 0.45, False), decal(ngon(4.8, 4) + (x, y), 2.14, PIT, 1.5))
            if fine(): q.add(*[tube([(x + 5.7 * math.cos(a), y + 5.7 * math.sin(a), 2.25) for a in ang(4)], 0.62, on(BRIGHT.mix(STEEL, 0.5), 0.6), 4, closed=True, up=(0, 0, 1))])
            q.add(rivets([(x + i * 7.3, y + j * 7.3, 2.1) for i in (-1, 1) for j in (-1, 1)], BRIGHT.mix(STEEL, 0.6), 0.75))
        if fine():  # what lies between the seats: drain slots, and the drive's cover in the middle
            for a in range(4): q.add(*[decal(rect(1.0, 0.55, 0, r, 0), 1.14, PIT, 0.4).turn('z', a * pi / 2) for r in (8.0, 11.5, 15.0, 18.5)])
            q.add(prism(ngon(2.9, 8, pi / 8), 1.0, 2.3, STEEL, BRIGHT.mix(STEEL, 0.4), 0.4, False))
        return q
    def light():
        q = Part()
        for x, y in SOCKETS: q.add(tube([(x + 7.0 * math.cos(a), y + 7.0 * math.sin(a), 2.2) for a in ang(4)], 0.40, L, 4 if best() else 3, closed=True, up=(0, 0, 1), least=3))
        return q
    def edge():
        q = rail(IRON.mix(STEEL, 0.35), STEEL)
        if fine(): q.add(*[decal([(x, 22.75), (x + 2.2, 22.75), (x + 3.4, 24.0), (x + 1.2, 24.0)], 3.24, RED.mix(REDDARK, 0.4), 0.5) for x in np.arange(-24.0, 21.0, 4.55)])
        return q
    def corner():
        q = prism(rect(4.4, 4.4, 1.4, H - 2.2, H - 2.2), 0, 4.6, STEEL.mix(IRON, 0.35), STEEL, 0.8, False)
        if fine(): q.add(prism(ngon(2.1, 6) + (H - 2.2, H - 2.2), 4.5, 5.8, BRIGHT.mix(STEEL, 0.4), BRIGHT, 0.4, False))
        return q
    def spike():
        """A four-edged point, 20 over its throat: a collar, a waisted shank, a long blade, red with old heat at its foot."""
        a, b = np.array(REDDARK.rgb), np.array(BRIGHT.rgb); m = BRIGHT.but(); m.ramp = lambda x, y, z: tuple(a + (b - a) * ss(1.0, 11.0, z)); e = lighter(m, 0.35); e.ramp = lambda x, y, z: tuple(np.minimum(1, (a + (b - a) * ss(0.0, 7.0, z)) * 1.18))
        q = stack([(-1.0, ngon(3.0, 4), m), (4.6, ngon(2.5, 4), m), (6.8, ngon(4.0, 4), m), (20.0, ngon(0.12, 4), m)])
        if best(): q.add(*[tube([(4.0 * math.cos(t), 4.0 * math.sin(t), 6.8), (0.1 * math.cos(t), 0.1 * math.sin(t), 20.1)], (0.34, 0.12), on(e, 0.3), 4, True, True, up=(-math.sin(t), math.cos(t), 0), least=3) for t in ang(4)])
        return q
    return lambda: dict(tile=tile(), light=light(), edge=edge(), strip=strip(L), corner=corner(), spike=spike())


# --- The slow field ---------------------------------------------------------------------------------------------------------

def slow_field():
    L = LIVE(3.2)
    def tile():
        q = slab(NIGHT, darker(NIGHT, 0.3))
        q.add(prism(ngon(20.5, 32 if best() else 16), 1.0, 1.9, NIGHT.mix(PLUM, 0.35), PLUM, 0.4, False), decal(ngon(14.0, 28 if best() else 14), 1.94, darker(NIGHT, 0.55), 1.6))
        q.add(hoop((0, 0, 2.2), (0, 0, 1), 15.6, 1.35, PLUM.but(bias=2.0), 36, 6, 0.8))  # the coil: a ring wound in bands
        if fine():
            for a in ang(12 if best() else 8): q.add(case((0, 0, 0), (0.95, 2.1, 1.35), COIL, lighter(COIL, 0.3), 0.3).turn('x', 0).turn('z', pi / 2).move(15.6, 0, 2.2).turn('z', a))
            for x, y in ((1, 1), (1, -1), (-1, 1), (-1, -1)): q.add(decal([(x * 23.2, y * 23.2), (x * 23.2, y * 17.2), (x * 17.2, y * 23.2)], 1.14, PLUM.mix(NIGHT, 0.4), 0.4))
        q.add(stack([(1.9, ngon(6.2, 12 if best() else 8), PLUM), (3.0, ngon(5.2, 12 if best() else 8), PLUM), (3.0, ngon(3.6, 12 if best() else 8), PIT), (2.2, ngon(3.3, 12 if best() else 8), PIT)]))
        return q
    def light():
        q = ball((0, 0, 2.4), (3.2, 3.2, 1.5), L, 10, 5)  # the lens in the middle, and what it throws along three grooves
        q.add(*[decal([(r * math.cos(a - w), r * math.sin(a - w)), ((r + 1.0) * math.cos(a - w), (r + 1.0) * math.sin(a - w)), ((r + 1.0) * math.cos(a + w), (r + 1.0) * math.sin(a + w)), (r * math.cos(a + w), r * math.sin(a + w))], 2.02, L, 3.2) for r, w, n in ((8.4, 0.30, 6), (11.4, 0.16, 12)) for a in ang(n if fine() else n // 2)])
        return q
    def corner():
        """A squat gravity anchor: a clawed foot holding a star of heavy light."""
        q = Part(); foot = prism(rect(7.6, 7.6, 2.4), 0, 3.4, PLUM.mix(NIGHT, 0.5), PLUM, 0.8, False); foot.add(stack([(3.3, ngon(5.6, 8, pi / 8), PLUM), (5.0, ngon(4.0, 8, pi / 8), PLUM), (5.0, ngon(3.0, 8, pi / 8), PIT)])); q.add(foot)
        for a in ang(4, pi / 4): q.add(claw([(5.0, 0, 3.0), (7.2, 0, 7.4), (5.4, 0, 12.2), (2.6, 0, 14.6)], 1.45, PLUM.mix(COIL, 0.35), n=6, steps=6).turn('z', a))
        if fine(): q.add(rivets([(i * 6.2, j * 6.2, 3.4) for i in (-1, 1) for j in (-1, 1)], COIL, 0.8))
        return q
    def orb(): q = ball((0, 0, 9.4), 3.0, L, 12, 8); q.add(hoop((0, 0, 9.4), (0.3, 0.2, 1), 4.3, 0.30, LIVE(0.9), 20, 4)); return q
    return lambda: dict(tile=tile(), light=light(), edge=rail(NIGHT.mix(PLUM, 0.5), PLUM), strip=strip(L), corner=corner(), orb=orb())


# --- The set laser ----------------------------------------------------------------------------------------------------------

GUN = 16.0                     # how high the beam runs (TrapModels.cs, LaserZ)

def laser_post():
    dark = Mat(0.105, 0.115, 0.145, 0.55); mid = Mat(0.215, 0.230, 0.285, 0.7); L = LIVE(0.7)
    def base():
        q = prism(ngon(11.0, 8, pi / 8), 0, 2.4, dark, mid, 0.7, False); q.add(prism(ngon(8.4, 8, pi / 8), 2.3, 4.6, mid, lighter(mid, 0.3), 0.7, False))
        for a in ang(4, pi / 4):
            q.add(side_([(5.0, 4.4), (9.2, 2.3), (9.2, 3.5), (5.4, 9.4), (4.4, 9.4)], 1.7, dark, mid, 0.4).turn('z', a))
            q.add(rivets([(9.6 * math.cos(a + 0.42), 9.6 * math.sin(a + 0.42), 2.4), (9.6 * math.cos(a - 0.42), 9.6 * math.sin(a - 0.42), 2.4)], BRIGHT.mix(STEEL, 0.5), 0.8))
        q.add(rod((0, 0, 4), (0, 0, 10.6), (4.6, 3.9), dark, 12)); q.add(rod((0, 0, 9.4), (0, 0, 11.4), 5.0, mid, 14, 0.5)); return q
    def ring(): return hoop((0, 0, 4.9), (0, 0, 1), 6.3, 0.50, L, 24, 4)
    def head():
        """The gun about its own neck, facing x: a finned housing and a hooded barrel."""
        z = GUN; q = side_([(-8.2, z - 3.4), (-6.4, z - 5.0), (4.6, z - 5.0), (6.4, z - 3.2), (6.4, z + 3.4), (4.2, z + 5.2), (-5.8, z + 5.2), (-8.2, z + 3.4)], 9.6, dark, mid, 0.8)
        if fine(): q.add(*[side_([(x, z + 4.8), (x + 1.1, z + 4.8), (x + 0.7, z + 7.2), (x - 0.4, z + 7.2)], 7.0, mid, lighter(mid, 0.35), 0.3) for x in (-5.6, -3.2, -0.8, 1.6)])
        for s in (-1, 1): q.add(case((-1.0, s * 5.2, z), (4.4, 0.7, 2.7), mid, lighter(mid, 0.3), 0.4))
        q.add(rod((5.8, 0, z), (9.6, 0, z), (4.0, 3.5), mid, 14, 0.4)); q.add(rod((9.2, 0, z), (13.0, 0, z), (2.9, 2.5), dark, 14, 0.4, BRIGHT.mix(STEEL, 0.4)))
        q.add(front(ngon(1.95, 10) + (0, z), 12.9, 13.06, on(PIT, 0.4), None, 0)); return q
    def lens():
        q = ball((13.0, 0, GUN), (1.2, 1.9, 1.9), L, 10, 6); q.add(hoop((9.5, 0, GUN), (1, 0, 0), 3.75, 0.40, L, 18, 4)); q.add(*[case((-1.0, s * 6.0, GUN), (3.4, 0.16, 0.55), L, L, 0) for s in (-1, 1)]); return q
    def track():
        """A sweeping post's rail, 50 along x: two bright runners on sleepers, a toothed rack between."""
        q = prism(rect(H, 5.4), 0, 0.7, darker(dark, 0.2), dark, 0.3, False); q.add(*[prism(rect(H, 0.75, 0, 0, s * 3.9), 0.6, 2.0, mid, BRIGHT.mix(STEEL, 0.4), 0.35, False) for s in (-1, 1)])
        if fine(): q.add(*[case((x, 0, 1.0), (0.8, 1.5, 0.55), mid, lighter(mid, 0.3), 0.2) for x in np.arange(-23.4, 25, 3.12)])
        return q
    def stop(): q = case((0, 0, 2.8), (1.8, 6.4, 2.8), dark, mid, 0.7); q.add(hazard(-1.5, 1.5, -5.6, 5.6, 5.64, REDDARK, RED, 1.6)); return q
    def hub():
        """What a spinning laser turns about: a drum on a bolted foot."""
        q = prism(ngon(17.0, 12), 0, 2.2, dark, mid, 0.7, False); q.add(turned([(2.1, 12.4, dark), (3.2, 13.0, mid), (6.6, 13.0, mid), (7.8, 11.8, lighter(mid, 0.25)), (8.0, 7.0, dark), (10.4, 6.2, mid), (11.0, 5.2, lighter(mid, 0.2))], 28).turn('y', -pi / 2))
        q.add(rivets([(14.8 * math.cos(a), 14.8 * math.sin(a), 2.2) for a in ang(12, pi / 12)], BRIGHT.mix(STEEL, 0.5), 0.95)); return q
    def hubring(): q = hoop((0, 0, 7.9), (0, 0, 1), 9.6, 0.65, L, 28, 4); q.add(ball((0, 0, 11.0), (3.0, 3.0, 1.3), L, 12, 5)); return q
    def arm():
        """The hub's arm to a post, 50 along x, low enough to step over: two tubes laced together."""
        q = Part().add(*[rod((0, s * 3.2, 2.2), (2 * H, s * 3.2, 2.2), 1.05, mid, 7) for s in (-1, 1)])
        if fine(): q.add(*[rod((x, -s * 3.2, 2.2), (x + 6.25, s * 3.2, 2.2), 0.62, dark, 5, cap=False) for i, x in enumerate(np.arange(0, 49, 6.25)) for s in ((1,) if i % 2 else (-1,))])
        return q
    return lambda: dict(base=base(), ring=ring(), head=head(), lens=lens(), track=track(), stop=stop(), hub=hub(), hubring=hubring(), arm=arm())


# --- The map turrets --------------------------------------------------------------------------------------------------------

BORE = 20.0                    # how high they fire (TurretModels.cs, PvTurretGunZ)
DARK = Mat(0.105, 0.112, 0.140, 0.55); MID = Mat(0.215, 0.228, 0.280, 0.7); ENAMEL = Mat(0.46, 0.075, 0.095, 0.75); ENAMELLT = Mat(0.80, 0.24, 0.24, 0.8); HOT = Mat(1.0, 0.80, 0.30, glow=True, bias=3.4, ink=False)


def half(prof, m, n, x=0.0, edge=None):
    """Half of a thing turned on z, the half ahead of `x`: (radius, z[, its colour from here up])."""
    n = max(8, int(round(n * Q.k / 2)) * 2); t = np.linspace(-pi / 2, pi / 2, n + 1); q = skin([np.c_[x + r * np.cos(t), r * np.sin(t), np.full(n + 1, float(z))] for r, z, *_ in prof], m, False, False, closed=False); c = m
    for k, row in enumerate(prof[:-1]):
        c = row[2] if len(row) > 2 else c
        for j in range(n): q.m[k * n + j] = c
    return q


def gun_barrel():
    """One of the twin barrels, its breech at 0, its mouth 15 out: a jacket, a cooling sleeve, a square brake."""
    q = barrel(-3, 14.6, 1.35, MID, n=10, bore=0.6); q.add(turned([(-2.0, 2.0, DARK), (-1.4, 2.4, MID), (3.4, 2.4, lighter(MID, 0.25)), (4.2, 1.8, DARK)], 10))
    q.add(turned([(9.8, 1.7, MID), (10.4, 2.25, STEEL), (14.3, 2.25, BRIGHT.mix(STEEL, 0.4)), (15.0, 1.9, DARK), (15.0, 1.1, VOID), (12.8, 1.0)], 10, cap1=False))
    if fine(): q.add(*[turned([(x, 1.5, DARK), (x + 0.2, 1.95, MID), (x + 0.9, 1.95, lighter(MID, 0.3)), (x + 1.1, 1.5, MID)], 10) for x in (5.6, 7.4)], *[case((12.4, s * 2.2, 0), (0.9, 0.3, 0.75), VOID, VOID, 0, 0) for s in (-1, 1)])
    return q


def gun_tip(): return hoop((15.0, 0, 0), (1, 0, 0), 1.85, 0.42, LIVE(0.9), 14, 4)


def gun_fire():
    """A barrel's fire at 0 along x: a red burst, a white-hot tongue in it."""
    red = Mat(1.0, 0.40, 0.26); q = Part()
    for i in range(6): a = i * tau / 6; q.add(solid_out(lathe([(0, 1.3), (5.2 if i % 2 else 3.8, 0.03)], shine(red, 0.75), 4, True, False, 3).aim((0, 0, 0), np.array([0.55, math.cos(a), math.sin(a)]), (1, 0, 0))))
    q.add(lathe([(-0.6, 1.2), (3.0, 2.5), (13.0, 0.04)], shine(red, 0.55), 10, True, False), lathe([(-0.4, 1.0), (2.6, 1.6), (9.4, 0.03)], shine(Mat(1.0, 0.95, 0.84), 1.0, 5.0), 8, True, False)); return q


def crack_(lines, w=0.55, out=(0, 0, 1)):
    """Split steel, the heat showing through."""
    q = Part()
    for L in lines: r = np.linspace(w, w * 0.2, len(L)); q.add(tube([np.asarray(p, float) + np.asarray(out, float) * 0.10 for p in L], r * 2.1, on(PIT, 1.6), 4, flat=0.25, up=out), tube([np.asarray(p, float) + np.asarray(out, float) * 0.34 for p in L], r, HOT, 4, flat=0.4, up=out))
    return q


def floor_turret():
    """Stands on one floor square (20 out), turns about its middle."""
    B = BORE
    def base():
        q = prism(ngon(20.0, 8, pi / 8), 0, 2.4, IRON, STEEL, 0.7, False); q.add(prism(ngon(15.2, 8, pi / 8), 2.3, 4.4, DARK, MID, 0.6, False), prism(ngon(10.4, 16 if best() else 8), 4.3, 6.4, MID, lighter(MID, 0.3), 0.6, False))
        for a in ang(4, pi / 4):  # four claws bolted through the plate, red over the knee
            q.add(side_([(8.6, 2.4), (20.6, 1.2), (21.6, 2.8), (18.6, 5.2), (11.4, 7.6), (8.6, 7.6)], 5.4, DARK, MID, 0.7).turn('z', a), side_([(10.6, 7.0), (18.0, 4.8), (19.6, 5.4), (18.2, 6.4), (11.6, 8.7), (10.4, 8.4)], 3.2, ENAMEL, ENAMELLT, 0.5).turn('z', a))
            q.add(rivets([(18.2 * math.cos(a + w), 18.2 * math.sin(a + w), 2.4) for w in (-0.27, 0.27)], BRIGHT.mix(STEEL, 0.5), 0.95))
        if fine():
            for a in ang(4): q.add(*[decal([(16.0, y), (18.2, y), (18.2, y + 1.6), (16.0, y + 1.6)], 2.46, ENAMEL, 0.5).turn('z', a) for y in (-4.6, -1.6, 1.4)])
        q.add(rod((0, 0, 6), (0, 0, 11), (6.4, 5.4), DARK, 14)); return q
    def ring(): q = hoop((0, 0, 4.7), (0, 0, 1), 12.8, 0.62, L, 32, 4); return q
    L = LIVE(1.0)
    def yoke():
        q = rod((0, 0, 9.6), (0, 0, 12.0), 8.6, MID, 18, 0.6)
        for s in (-1, 1): q.add(side_([(-5.6, 11.6), (5.2, 11.6), (3.8, B - 1.6), (2.4, B + 3.4), (-2.8, B + 3.4), (-4.4, B - 1.6)], 2.2, MID, lighter(MID, 0.3), 0.6, s * 7.9), rod((0, s * 8.6, B), (0, s * 10.2, B), 2.5, STEEL, 10, 0.5))
        return q
    def head():
        """The gun house between the yoke's arms, about the bores' height: a red hood over dark steel, its shells in a drum behind."""
        q = side_([(-9.6, B - 3.4), (-7.2, B - 5.8), (3.6, B - 5.8), (8.4, B - 3.6), (8.4, B + 1.8), (4.6, B + 5.4), (-6.6, B + 5.8), (-9.6, B + 3.4)], 12.4, DARK, MID, 0.8)
        q.add(side_([(7.0, B + 2.6), (4.4, B + 5.9), (-6.8, B + 6.4), (-9.0, B + 4.8), (-9.2, B + 6.0), (-6.8, B + 8.0), (3.2, B + 7.4), (8.2, B + 3.4)], 10.6, ENAMEL, ENAMELLT, 0.6))
        q.add(rod((-10.6, -6.6, B - 0.6), (-10.6, 6.6, B - 0.6), 4.7, STEEL.mix(IRON, 0.35), 14, 0.7, STEEL)); q.add(*[rod((-10.6, y - 0.5, B - 0.6), (-10.6, y + 0.5, B - 0.6), 5.0, MID, 14, 0.2) for y in ((-3.4, 0, 3.4) if fine() else (0,))])
        q.add(front([(-6.0, B - 3.0), (6.0, B - 3.0), (6.0, B + 1.4), (3.4, B + 2.8), (-3.4, B + 2.8), (-6.0, B + 1.4)], 7.4, 9.8, MID, lighter(MID, 0.3), 0.6, True)); q.add(*[rod((8.6, s * 3.5, B), (11.4, s * 3.5, B), 2.75, DARK, 12, 0.5, MID) for s in (-1, 1)])
        q.add(case((1.6, 0, B + 9.0), (4.2, 2.9, 1.9), DARK, MID, 0.6), rod((5.0, 0, B + 9.0), (7.2, 0, B + 9.0), 2.3, MID, 12, 0.4, lighter(MID, 0.4)))  # the sight
        if fine(): q.add(vents(-5.8, -2.2, -3.6, 3.6, B + 8.0, 3, VOID, 0.8), rivets([(x, s * 4.4, B + 7.7) for x in (-5.0, 1.0) for s in (-1, 1)], BRIGHT.mix(STEEL, 0.6), 0.7))
        return q
    def cheek():
        """The armour on its left arm, hinged along its top at 0: it hangs loose once the turret is worn."""
        o = [(-6.4, -1.0), (-4.6, 1.2), (3.6, 1.2), (7.4, -2.0), (6.2, -8.6), (3.0, -10.4), (-4.4, -10.4), (-6.8, -7.0)]; q = side_(o, 1.5, ENAMEL, ENAMELLT, 0.5); q.add(rivets([(x, 0.8, z) for x in (-4.4, 3.2) for z in (-0.9, -8.4)], BRIGHT.mix(STEEL, 0.6), 0.75, (0, 1, 0)))
        if fine(): q.add(put(decal(rect(3.4, 0.6), 0, CREAM), (-0.6, 0.78, -4.8), (-1, 0, 0), (0, 1, 0)))
        return q
    def eye(): return ball((7.3, 0, B + 9.0), (1.2, 1.75, 1.75), LIVE(1.4), 12, 7)
    def trim(): return Part().add(*[rod((-6.4, s * 5.5, B + 7.2), (3.4, s * 5.5, B + 6.8), 0.42, LIVE(1.0), 5) for s in (-1, 1)])
    def scar1(): return crack_([[(13.0, -13.4, 2.5), (9.6, -16.0, 2.5), (6.4, -14.8, 2.5), (2.4, -17.4, 2.5)], [(9.6, -16.0, 2.5), (9.0, -18.2, 2.5)]])
    def scar2(): return crack_([[(-13.6, -12.6, 2.5), (-15.4, -8.4, 2.5), (-18.0, -4.6, 2.5)], [(-15.4, -8.4, 2.5), (-17.6, -8.6, 2.5)]]).add(crack_([[(12.0, 13.6, 2.5), (15.6, 9.6, 2.5), (15.2, 5.2, 2.5), (18.2, 1.4, 2.5)]]))
    def scar3(): return crack_([[(2.8, -4.6, B + 7.5), (0.4, -1.2, B + 7.7), (-2.6, 0.8, B + 7.9), (-4.4, 4.4, B + 8.0)], [(0.4, -1.2, B + 7.7), (-2.2, -3.4, B + 7.9)]], 0.6)
    return lambda: dict(base=base(), ring=ring(), yoke=yoke(), head=head(), cheek=cheek(), eye=eye(), trim=trim(), barrel=gun_barrel(), tip=gun_tip(), flash=gun_fire(), scar1=scar1(), scar2=scar2(), scar3=scar3())


def wall_turret():
    """Set in a wall's face (x 0), 48 along it: a bolted plate, a dome split by the slot its guns swing in. They turn about (3.5, 0)."""
    B = BORE; F = 3.0; X = 3.5; R0 = 17.0; w = 23.6; top = 46.0
    face_ = lambda o, x, m, bias=0.5: put(decal(o, 0, m, bias), (x, 0, 0), (0, 1, 0), (1, 0, 0))
    S = lambda e, r=R0: (r * math.cos(math.radians(e)), B + r * math.sin(math.radians(e)))
    def plate_():
        q = front([(-w, 1.6), (-w + 1.6, 0), (w - 1.6, 0), (w, 1.6), (w, top - 6), (w - 6, top), (-w + 6, top), (-w, top - 6)], 0, F, IRON.mix(STEEL, 0.25), STEEL, 0.8, False)
        q.add(front([(-w + 3.4, 40.4), (w - 3.4, 40.4), (w - 6.6, 43.8), (-w + 6.6, 43.8)], F - 0.2, F + 0.5, DARK, MID, 0.2))
        if fine():  # hazard ticks along its top
            for y in np.arange(-15.5, 14.0, 5.0): q.add(face_([(y, 40.9), (y + 2.4, 40.9), (y + 4.6, 43.3), (y + 2.2, 43.3)], F + 0.56, ENAMELLT, 0.7))
        for s in (-1, 1):
            q.add(front([(s * 20.0 - 1.7, 6), (s * 20.0 + 1.7, 6), (s * 20.0 + 1.7, 36), (s * 20.0 - 1.7, 36)], F - 0.2, F + 1.7, MID, lighter(MID, 0.3), 0.5))  # a rib down each side
            q.add(rivets([(F + 0.2, s * 15.6, 4.2), (F + 0.2, s * 15.6, 36.4), (F + 1.7, s * 20.0, 9), (F + 1.7, s * 20.0, 33)], BRIGHT.mix(STEEL, 0.5), 1.15, (1, 0, 0)))
        return q
    def dome():
        lo = [S(e) for e in (-62, -48, -34, -22)]; hi = [S(e) for e in (17, 30, 44, 58, 72, 84)]
        q = half([(17.2, 1.2, DARK), (17.6, 2.2, MID), (16.0, 3.4, DARK), lo[0] + (DARK,), lo[1], lo[2], lo[3] + (MID,), S(-15) + (lighter(MID, 0.35),), S(-13, 15.6) + (PIT,), S(-13, 12.0)], DARK, 24, X)
        q.add(half([S(-13, 13.0), S(0, 13.2), S(13, 13.0)], PIT.but(ink=False), 16, X))  # the dark in the slot
        q.add(half([S(13, 12.0) + (PIT,), S(13, 15.6) + (ENAMELLT,), S(15) + (ENAMELLT,), hi[0] + (ENAMEL,), *hi[1:], (0.15, B + R0)], ENAMEL, 24, X))
        for a in (-0.86, 0.0, 0.86) if fine() else ():  # straps over the hood
            q.add(tube([(X + 0.35 + S(e, R0 + 0.15)[0] * math.cos(a), S(e, R0 + 0.15)[0] * math.sin(a), S(e, R0 + 0.15)[1]) for e in np.linspace(17, 80, R(8, 4))], 1.25, MID.but(bias=0.6), 5, flat=0.5, up=(math.cos(a), math.sin(a), 0.7)))
        q.add(front([(19.0 * math.cos(t), B + 19.0 * math.sin(t)) for t in np.linspace(0.02, pi - 0.02, R(18, 9))] + [(-19.0, 5.0), (19.0, 5.0)], F - 0.2, F + 0.9, MID, lighter(MID, 0.3), 0.3)); return q
    def rim(): return tube([(F + 1.2, 18.4 * math.cos(t), B + 18.4 * math.sin(t)) for t in np.linspace(-0.62, pi + 0.62, R(26, 12))], 0.55, LIVE(1.2), 4, up=(1, 0, 0))
    def strip_(): q = Part(); q.add(*[rod((F + 0.5, s * 15.4, top - 1.3), (F + 0.5, s * 2.0, top - 1.3), 0.5, LIVE(0.8), 5) for s in (-1, 1)], *[rod((F + 2.0, s * 20.0, 13), (F + 2.0, s * 20.0, 29), 0.5, LIVE(0.8), 5) for s in (-1, 1)]); return q
    def shield():
        """The mantlet, about the dome's middle: it rides the slot, its guns through it."""
        q = side_([(12.6, -3.0), (17.0, -6.6), (20.0, -5.4), (21.0, -2.4), (21.0, 2.4), (19.0, 6.6), (16.6, 7.6), (12.6, 3.0)], 13.4, DARK, MID, 0.8); q.add(side_([(20.2, 3.6), (18.4, 7.4), (14.8, 8.6), (14.6, 7.4), (17.6, 6.2), (19.4, 3.2)], 11.8, ENAMEL, ENAMELLT, 0.4))
        q.add(*[rod((19.6, s * 3.5, 0), (22.4, s * 3.5, 0), 2.75, MID, 12, 0.5, lighter(MID, 0.3)) for s in (-1, 1)]); q.add(rod((18.0, 0, 4.2), (21.9, 0, 4.2), 2.0, DARK, 12, 0.4, lighter(MID, 0.3))); return q
    def eye(): return ball((21.9, 0, 4.2), (1.0, 1.5, 1.5), LIVE(1.4), 12, 7)
    def scar1(): return crack_([[(F + 0.1, -16.0, 38.6), (F + 0.1, -13.4, 35.4), (F + 0.1, -16.4, 32.6), (F + 0.1, -14.6, 29.6)], [(F + 0.1, -13.4, 35.4), (F + 0.1, -9.6, 37.2)]], 0.6, (1, 0, 0))
    def on_dome(a, e): r, z = S(e, R0 + 0.1); return np.array([X + r * math.cos(a), r * math.sin(a), z])
    def scar2(): return crack_([[on_dome(*p) for p in ((0.55, 22), (0.34, 34), (0.62, 44), (0.30, 58))], [on_dome(*p) for p in ((0.34, 34), (0.10, 40), (-0.20, 36))]], 0.7, (0.75, 0.2, 0.62)).add(crack_([[(F + 0.1, 15.6, 37.4), (F + 0.1, 12.2, 38.8), (F + 0.1, 9.4, 37.6)]], 0.6, (1, 0, 0)))
    return lambda: dict(plate=plate_(), dome=dome(), rim=rim(), strip=strip_(), shield=shield(), eye=eye(), barrel=gun_barrel(), tip=gun_tip(), flash=gun_fire(), scar1=scar1(), scar2=scar2())


W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, **kw))
BIG = dict(longest=(26.0, 30.0, 60.0))  # (stiff and flat: nothing on it bends)
PIECES = ('spike', 'edge', 'strip', 'corner', 'track', 'stop', 'hub', 'arm')
GUNS = ('yoke', 'head', 'cheek', 'shield', 'barrel', 'tip', 'flash', 'eye', 'trim', 'scar1', 'scar2', 'scar3')  # (what turns on a turret)
G = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=GUNS, **kw))
TRAPS = dict(SpikePlate=W(spike_plate(), **BIG), SlowField=W(slow_field(), **BIG), LaserPost=W(laser_post(), **BIG),
             FloorTurret=G(floor_turret(), **BIG), WallTurret=G(wall_turret(), **BIG))

if __name__ == '__main__': main(TRAPS)
