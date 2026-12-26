"""The room traps (Assets/Scripts/Game/Views/Models/TrapModels.cs lays and poses them): the spike plate, the slow field, the set laser's posts, rails and hub.

  python traps.py <folder> [Name ...]      QUICK=1: only the finest level, to look at while shaping
A plate is laid square by square: `tile` is one 50 by 50 floor square, `edge` a rail along its +y side, `corner` stands on its (+x, +y) corner. What moves, turns
or repeats is a piece (PIECES), modelled about its own 0. `light`, `strip`, `orb`, `lens` and `ring` are lights the pose colours (bmHot)."""
from ability_kit import *
from engines import ang, rect, ngon, stack, prism, case, side_, front, rod, decal, rivets, hazard, LIVE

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


W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, **kw))
BIG = dict(longest=(26.0, 30.0, 60.0))  # (stiff and flat: nothing on it bends)
PIECES = ('spike', 'edge', 'strip', 'corner', 'track', 'stop', 'hub', 'arm')
TRAPS = dict(SpikePlate=W(spike_plate(), **BIG), SlowField=W(slow_field(), **BIG), LaserPost=W(laser_post(), **BIG))

if __name__ == '__main__': main(TRAPS)
