"""Mockups of the mystery door as a real model (nothing in the game uses them yet; today's is Game/Views/Models/MysteryDoorModel.cs, plain blocks).

  python mystery_door_looks.py <folder> [DoorVault ...]      QUICK=1: only the finest level
writes <folder>/Assets/Resources/Models/<Look>.bytes; Tools/Preview/doorlooks.py draws them, posed by Tools/Preview/ShotDoorMock.cs.

A door fills a doorway 200 wide (y -100 to 100) and 73 tall in a wall 25 thick, and looks the same from both sides: what stands on a face is made for +x and
hung again turned half round. LIVE lights take the pose's colour (violet; lime once saved; a tier's own on its lamps)."""
import os, sys
from engines import *

S0 = Mat(0.085, 0.080, 0.110, 0.45); S1 = Mat(0.165, 0.155, 0.205, 0.65); S2 = Mat(0.300, 0.285, 0.360, 0.8); BR = Mat(0.70, 0.69, 0.80, 1.0)
PLUM = Mat(0.215, 0.110, 0.275, 0.7); PLUMLT = Mat(0.46, 0.25, 0.57, 0.8); PIT = Mat(0.014, 0.008, 0.020, 0.0, ink=False)
WHITE = Mat(1.0, 0.96, 1.0, glow=True, bias=4.0, ink=False)
STEELY = Mat(0.43, 0.42, 0.51, 0.95)
rad = math.radians


def both(q):
    """What stands on the +x face, and the same on the other, turned half round."""
    return q.copy().add(q.copy().turn('z', pi))


def qmark(size, th, m, flat_=1.0, seg=8):
    """A question mark standing across x, `size` tall about 0, its line `th` thick."""
    r = size / 4.35; a = np.linspace(rad(172), rad(-38), R(18, 9)); P = [(0, -r * math.cos(t) * -1, r * math.sin(t)) for t in a]
    P += [(0, 0.34 * r, -1.02 * r), (0, 0.06 * r, -1.36 * r), (0, 0, -1.95 * r)]; up = 0.85 * r
    q = tube([(x, y, z + up) for x, y, z in P], th, m, seg, up=(1, 0, 0), flat=flat_); q.add(ball((0, 0, -2.85 * r + up), (th * 1.15, th * 1.4, th * 1.4), m, 9, 6)); return q


def diamond(r, m, t=1.2, edge=None): return front([(r, 0), (0, r), (-r, 0), (0, -r)], -t, t, m, edge, 0.4)


def pip(): return dict(pip=diamond(3.9, LIVE(2.4), 1.4), seat=both_seat())


def both_seat():
    """A lamp's socket: a dark diamond in a steel rim."""
    q = front([(6.2, 0), (0, 6.2), (-6.2, 0), (0, -6.2)], -1.0, 0.5, S2, BR.mix(S2, 0.4), 0.5); q.add(front([(4.8, 0), (0, 4.8), (-4.8, 0), (0, -4.8)], 0.4, 0.62, PIT.but(bias=0.6), None, 0)); return q


# --- Vault: a bank's door: a wheel on a round lock, three bolts thrown each way, two leaves that slide into the wall ------------------

def vault():
    def frame():
        q = Part()
        for s in (-1, 1):
            q.add(case((0, s * 91.5, 37), (22.0, 8.5, 36.5), S1, S2, 1.3, 2.6), case((0, s * 91.5, 4.5), (24.6, 9.6, 4.5), S0, S2, 1.2, 2.6), case((0, s * 91.5, 73.8), (24.4, 10.2, 3.6), S1.mix(PLUM, 0.5), PLUMLT, 1.0, 2.6))
            for f in (-1, 1): q.add(rivets([(f * 22.1, s * 91.5 + i * 6.0, z) for i in (-1, 1) for z in (12.5, 28.5, 45.5, 62)], BR.mix(S2, 0.4), 1.0, (f, 0, 0)))
        q.add(case((0, 0, 69.4), (15.0, 84, 4.4), S1, S2, 1.0), case((0, 0, 1.0), (15.0, 84, 1.0), S0, S1, 0.4))
        for y in (-73, -32, 32, 73): q.add(case((0, y, 69.6), (17.0, 3.0, 5.2), S1.mix(PLUM, 0.5), PLUMLT, 0.8))
        q.add(case((0, 0, 70.4), (17.6, 15.5, 5.6), S1.mix(PLUM, 0.6), PLUMLT, 1.2, 2.6)); return q
    def light():  # runs along the lintel's foot and up the posts' inner edges, both faces
        q = Part()
        for f in (-1, 1): q.add(rod((f * 15.2, -82.5, 65.6), (f * 15.2, 82.5, 65.6), 0.75, LIVE(1.2), 5), *[rod((f * 20.0, s * 82.9, 9.5), (f * 20.0, s * 82.9, 69.0), 0.75, LIVE(1.2), 5) for s in (-1, 1)])
        return q
    def leaf():
        """The leaf on +y: from the seam to its post, both faces."""
        q = case((0, 42.0, 33.2), (8.0, 41.8, 31.6), S0, S1, 1.0); g = Part()
        g.add(front([(1.0, 3.0), (82, 3.0), (82, 9.6), (1.0, 9.6)], 7.6, 10.6, S1, S2, 0.8, False), front([(1.0, 57), (82, 57), (82, 63.6), (1.0, 63.6)], 7.6, 10.6, S1, S2, 0.8, False), front([(77, 9), (82, 9), (82, 58), (77, 58)], 7.6, 10.6, S1, S2, 0.8, False))
        g.add(front([(30, 12.6), (75, 12.6), (75, 54), (30, 54), (36, 33.3)], 7.6, 9.2, PLUM, PLUMLT, 0.8, False))  # the panel behind the bolts
        for z in (18.5, 33.3, 48.1):
            g.add(case((11.6, 67.0, z), (4.0, 4.6, 5.4), S1, S2, 0.8, 1.2), case((11.6, 45.0, z), (4.0, 3.0, 5.4), S1, S2, 0.8, 1.2))  # what the bolts run through
            g.add(rivets([(15.6, 67 + i * 2.8, z + j * 3.4) for i in (-1, 1) for j in (-1, 1)], BR.mix(S2, 0.4), 0.8, (1, 0, 0)))
        g.add(rivets([(10.7, y, z) for y in np.arange(7, 80, 9.1) for z in (6.3, 60.3)], BR.mix(S2, 0.4), 1.05, (1, 0, 0)))
        q.add(g, g.copy().scale(-1, 1, 1)); return q
    def hub():  # the lock's drum about 0, ahead of +x: turned steel, a lit groove, a dished face
        q = turned([(7.6, 31.2, S0), (9.0, 32.0, S1), (12.6, 32.0, S2), (14.0, 30.6, S0), (14.0, 27.4, S0), (12.4, 26.6, S0), (12.4, 24.6, S1), (15.2, 23.4, S1), (16.4, 21.0, S2), (16.4, 19.0, S0), (15.0, 17.6, PIT), (15.0, 0.4)], 40)
        for a in ang(12, tau / 24): q.add(put(case((0, 0, 0), (1.9, 1.5, 1.2), BR.mix(S2, 0.45), BR, 0.4), (12.9, 29.6 * math.cos(a), 29.6 * math.sin(a)), (0, math.cos(a), math.sin(a)), (1, 0, 0)))
        return q
    def groove(): q = hoop((12.9, 0, 0), (1, 0, 0), 25.6, 0.95, LIVE(1.2), 40, 4); return q
    def lens(): return ball((14.6, 0, 0), (3.6, 17.4, 17.4), LIVE(1.0), 28, 10)
    def mark(): return qmark(27, 2.1, WHITE).move(19.4, 0, 0)
    def wheel():  # turns about x: a rim on five spokes, a grip past the rim on each
        q = hoop((21.4, 0, 0), (1, 0, 0), 23.6, 2.1, STEELY, 40, 7)
        for a in ang(5, pi / 2):
            d = np.array([0, math.cos(a), math.sin(a)]); q.add(rod(d * 18.4 + (16.0, 0, 0), d * 23.6 + (21.4, 0, 0), 1.9, S2, 8), rod(d * 23.6 + (21.4, 0, 0), d * 30.8 + (22.4, 0, 0), (1.5, 1.7), S2, 8), ball(d * 32.0 + (22.6, 0, 0), 2.9, PLUMLT, 10, 7))
        return q
    def bolt():  # one of three on a leaf, its root at 0 by the lock, along +y (the pose draws it back)
        q = rod((0, 0, 0), (0, 52, 0), 3.4, STEELY, 12, 0.6); q.add(rod((0, 12.0, 0), (0, 14.2, 0), 4.2, S2, 12, 0.4), rod((0, 26, 0), (0, 28.2, 0), 4.2, S2, 12, 0.4)); return q
    return lambda: dict(frame=frame(), light=light(), leaf=leaf(), hub=hub(), groove=groove(), lens=lens(), mark=mark(), wheel=wheel(), bolt=bolt(), topmark=qmark(15, 1.5, WHITE, 0.6), **pip())


# --- Chained: old planks in iron with something lit behind them, chains to a great padlock ------------------------------------------

WOODS = [Mat(0.360, 0.215, 0.205, 0.18), Mat(0.420, 0.255, 0.225, 0.18), Mat(0.315, 0.185, 0.190, 0.18)]; IRON = Mat(0.105, 0.105, 0.130, 0.7); IRONLT = Mat(0.34, 0.34, 0.41, 0.85)
SLATE = Mat(0.255, 0.240, 0.310, 0.15); SLATELT = Mat(0.46, 0.43, 0.54, 0.2); BRASS = Mat(0.80, 0.54, 0.20, 0.95); BRASSLT = Mat(1.0, 0.83, 0.46, 1.0); BRASSDK = Mat(0.42, 0.26, 0.09, 0.8)


def chained():
    def frame():
        q = Part()
        for s in (-1, 1):  # posts of four cut stones, an iron eye let into each
            for i, (z, h, w) in enumerate(((9.5, 9.5, 9.2), (28.0, 8.6, 7.8), (45.6, 8.6, 8.6), (63.4, 8.8, 7.8))): q.add(block((0, s * 97.4, z), (18.6 + (i % 2) * 1.2, w, h), SLATE, 11 + i + (5 if s > 0 else 0), 1.0, 5, 0.05, SLATELT))
            q.add(block((0, s * 97.4, 76.0), (21.4, 11.0, 4.2), SLATE, 31 + s, 1.1, 5, 0.05, SLATELT))
        for i, y in enumerate(np.linspace(-73.2, 73.2, 5)): q.add(block((0, y, 70.4), (17.0 + (2.4 if i == 2 else 0), 18.0, 5.6 + (2.2 if i == 2 else 0)), SLATE, 51 + i, 1.0, 5, 0.04, SLATELT))
        return q
    def eye():  # what a chain hangs from, on a post's face at 0, looking along +x
        q = front(ngon(6.4, 8, pi / 8), -1.2, 1.4, IRON, IRONLT, 0.7); q.add(hoop((5.2, 0, 0), (0, 0, 1), 4.0, 1.35, IRONLT, 16, 6)); return q
    def light(): return case((0, 0, 32.5), (2.6, 90, 32.0), LIVE(0.0), LIVE(0.0), 0)  # seen between the planks and under them
    def leaf():
        q = Part(); w = 90.0 / 5
        for i in range(5):
            y0 = 0.9 + i * w; z0 = 2.4 + 1.6 * rnd(i, 3); z1 = 62.6 + 1.6 * rnd(i, 5); m = WOODS[(i * 2) % 3]; e = lighter(m, 0.16)
            q.add(case((0, y0 + w / 2 - 0.4, (z0 + z1) / 2), (7.2 + 0.8 * rnd(i, 9), w / 2 - 1.05, (z1 - z0) / 2), m, e, 1.0, 1.4))
            if fine():
                for f in (-1, 1):  # the grain: long dark cuts
                    for k in range(3): u = y0 + w * (0.24 + 0.24 * k + 0.06 * rnd(i, k)); a, b = sorted((z0 + 4 + 22 * rnd(i, k, 1), z0 + 26 + 32 * rnd(i, k, 2))); q.add(put(decal([(-0.34, 0), (0, -2.4), (0.34, 0), (0.34, b - a), (0, b - a + 2.4), (-0.34, b - a)], 0, darker(m, 0.45), 0.5), (f * (8.06), u, a), (0, f, 0), (f, 0, 0)))
        g = Part()
        for z in (13.6, 51.4):
            g.add(front([(4.0, z), (9.0, z - 5.4), (12.4, z - 4.0), (89.6, z - 4.0), (89.6, z + 4.0), (12.4, z + 4.0), (9.0, z + 5.4)], 7.6, 10.4, IRON, IRONLT, 0.8, False))
            g.add(*[stud((10.4, y, z), (1, 0, 0), 2.0, IRONLT, 0.5, h=1.6) for y in np.arange(16, 88, 11.8)])
        q.add(g, g.copy().scale(-1, 1, 1)); return q
    def link():  # one, its middle at 0, along x: 13 long
        a = np.arange(sides(18, 8)) * tau / sides(18, 8); return tube([(4.7 * math.cos(t) + (1.0 if math.cos(t) > 0 else -1.0) * 0.5, 3.0 * math.sin(t), 0) for t in a], 1.42, IRONLT.mix(BR, 0.25), 6, closed=True, up=(0, 0, 1))
    SH = [(-17.5, 11.5), (-19.5, 4), (-18.5, -7), (-12, -15.5), (0, -20), (12, -15.5), (18.5, -7), (19.5, 4), (17.5, 11.5), (13, 15.0), (-13, 15.0)]
    def lock():  # the padlock's body, 40 wide about 0, facing +x
        q = front(SH, -5.4, 5.4, BRASS, BRASSLT, 1.6, True); q.add(front(inset(ccw(SH), 3.6), 5.0, 6.6, BRASSDK, BRASSLT, 0.7, False), front(inset(ccw(SH), 5.8), 6.3, 6.9, PIT.mix(PLUM, 0.35, ink=False), PLUM, 0.2, False))
        q.add(*[stud((5.6, y, z), (1, 0, 0), 1.5, BRASSLT, 0.6, h=1.4) for y, z in ((-14.6, 11.2), (14.6, 11.2), (-16.4, -4.6), (16.4, -4.6), (0, -17.8))])
        for s in (-1, 1): q.add(rod((0, s * 10.6, 14.4), (0, s * 10.6, 17.6), 4.4, BRASSDK, 12, 0.6, BRASSLT))
        return q
    def shackle(): a = np.linspace(0, pi, R(16, 8)); return tube([(0, 10.6, 13.0)] + [(0, 10.6 * math.cos(t), 19.0 + 11.6 * math.sin(t)) for t in a] + [(0, -10.6, 13.0)], 2.9, BR.mix(S2, 0.3), 9, up=(1, 0, 0))
    def lens(): return front(inset(ccw(SH), 6.6), 6.9, 7.1, LIVE(1.4), LIVE(1.4), 0)
    def mark(): return qmark(21.5, 1.9, WHITE).move(8.4, 0, -0.4)
    return lambda: dict(frame=frame(), eye=eye(), light=light(), leaf=leaf(), link=link(), lock=lock(), shackle=shackle(), lens=lens(), mark=mark(), topmark=qmark(15, 1.5, WHITE, 0.6), **pip())


# --- Blocks: a wall of cubes that shift in and out, a "?" standing out of them -------------------------------------------------------

CW, CH = 11.75, 11.6            # a block's place: 16 across, 6 up


def blocks():
    def frame():
        q = Part()
        for s in (-1, 1): q.add(case((0, s * 97.6, 36.6), (17.0, 3.4, 36.6), S1, S2, 0.9, 1.6), case((0, s * 97.6, 74.0), (18.6, 5.0, 2.0), PLUM, PLUMLT, 0.7, 1.6), case((0, s * 97.6, 2.2), (18.6, 5.0, 2.2), S0, S2, 0.7, 1.6))
        q.add(case((0, 0, 0.7), (15.0, 95, 0.7), S0, S1, 0.3)); return q
    def light(): q = case((0, 0, 36.4), (3.0, 93.6, 34.6), LIVE(0.0), LIVE(0.0), 0); q.add(*[rod((f * 17.2, s * 97.6, 6), (f * 17.2, s * 97.6, 70), 0.8, LIVE(1.0), 5) for s in (-1, 1) for f in (-1, 1)]); return q
    X, Y, Z = 12.6, CW / 2 - 0.62, CH / 2 - 0.62
    def cube(kind):
        """A dark one: a dished panel on each face with a line of circuitry cut into it."""
        m = (S0.mix(PLUM, 0.30), S1.mix(PLUM, 0.35), S0.mix(PLUM, 0.12))[kind]; e = (PLUMLT.mix(S1, 0.45), PLUMLT.mix(S2, 0.4), S2.mix(PLUM, 0.4))[kind]; q = case((0, 0, 0), (X, Y, Z), m, e, 0.75)
        if fine():
            for f in (-1, 1):
                p = Part()
                if kind == 0: p.add(put(decal(rect(3.0, 3.0), 0, darker(m, 0.45), 0.5), (X + 0.05, 0, 0), (0, 1, 0), (1, 0, 0)))
                if kind == 1: p.add(put(decal(rect(3.6, 0.55), 0, darker(m, 0.55), 0.5), (X + 0.05, 0, 1.5), (0, 1, 0), (1, 0, 0)), put(decal(rect(3.6, 0.55), 0, darker(m, 0.55), 0.5), (X + 0.05, 0, -1.5), (0, 1, 0), (1, 0, 0)))
                if kind == 2: p.add(put(decal(ngon(2.2, 4), 0, darker(m, 0.5), 0.5), (X + 0.05, 0, 0), (0, 1, 0), (1, 0, 0)))
                q.add(p if f > 0 else p.turn('z', pi))
        return q
    def lit():  # one of the "?": the pose's light in a bevel of its own, white in the middle of its face
        L = LIVE(0.3); q = case((0, 0, 0), (X, Y + 0.45, Z + 0.45), PLUM, PLUMLT, 0.75); q.add(*[case((f * X, 0, 0), (1.3, Y + 0.1, Z + 0.1), L, L, 0.7) for f in (-1, 1)], *[put(decal(rect(4.5, 4.4, 0.8), 0, WHITE.but(bias=1.4)), (f * (X + 1.36), 0, 0), (0, f, 0), (f, 0, 0)) for f in (-1, 1)]); return q
    def gem(): L = LIVE(0.3); q = case((0, 0, 0), (X, Y - 0.6, Z - 0.6), S0, S2, 0.75); q.add(*[case((f * X, 0, 0), (1.0, 3.6, 3.5), L, L, 0.5) for f in (-1, 1)], case((0, 0, Z - 0.6), (8.4, 3.2, 0.8), L, L, 0.4)); return q  # a tier's
    return lambda: dict(frame=frame(), light=light(), cube0=cube(0), cube1=cube(1), cube2=cube(2), lit=lit(), gem=gem(), topmark=qmark(15, 1.5, WHITE, 0.6), **pip())


# --- Keeper: a stone face across the doorway; its eyes follow you, as many open as its tier; the "?" burns in its mouth ---------------

STONE = Mat(0.235, 0.220, 0.290, 0.12); STONELT = Mat(0.44, 0.41, 0.53, 0.18); STONEDK = Mat(0.130, 0.120, 0.170, 0.1); IVORY = Mat(0.78, 0.74, 0.70, 0.4)
EYES = [(0.0, 60.5, 0.80), (-59.0, 43.0, 1.28), (59.0, 43.0, 1.28)]     # (y, z, size): the brow's, then the two


def keeper():
    def cut(o, x0, x1, m=STONE, e=STONELT, bev=1.2): return front(o, x0, x1, m, e, bev, False)
    def almond(k, w=15.0, h=7.6, n=16): t = np.arange(n) * tau / n; return np.array([(k * w * math.cos(a), k * h * math.sin(a) * (abs(math.sin(a)) ** 0.25) * (1 - 0.12 * math.cos(a))) for a in t])
    def face():
        """All of it but the jaw, on +x, over a slab through the wall."""
        q = Part()
        for s in (-1, 1): q.add(case((0, s * 63.4, 36.6), (13.0, 36.6, 36.4), STONEDK, STONE, 1.4, 2.0))
        q.add(case((0, 0, 60.4), (13.0, 28, 12.6), STONEDK, STONE, 1.4)); g = Part()
        for s in (-1, 1):
            m = lambda o: [(s * y, z) for y, z in o]
            g.add(cut(m([(100, 0.6), (100, 30), (84, 31), (72, 24), (46, 24), (32, 30), (27.5, 24), (27.5, 0.6)]), 12.0, 18.0))                      # the cheek
            g.add(cut(m([(94, 5), (94, 24), (84, 25), (74, 18), (50, 18), (41, 21), (36, 16), (36, 5)]), 17.4, 20.4, STONE.mix(STONELT, 0.18)))
            g.add(cut(m([(100, 34), (100, 72.6), (76, 72.6), (84, 60), (80, 47), (88, 38)]), 12.0, 17.0))                                          # the temple
            g.add(cut(m([(84, 58.5), (90, 66), (84, 74), (60, 72), (34, 66.5), (24, 57), (25, 47.5), (36, 53), (58, 56.6), (74, 56.4)]), 12.0, 24.4, STONE.mix(STONELT, 0.10), STONELT, 1.8))  # the heavy brow over its eye
            g.add(cut(m([(28, 26.5), (38, 33), (38, 44), (30, 46), (23, 40), (21, 30)]), 12.0, 19.0))                                               # beside the nose
            for i, (y, z) in enumerate(((92, 14.6), (92, 50), (60, 11.6))): g.add(put(prism(ngon(3.4 - 0.5 * (i == 1), 6), 0, 1.3, STONEDK, STONE, 0.5, False), (20.2 if i != 1 else 16.8, s * y, z), (0, 1, 0), (1, 0, 0)))
        g.add(cut([(-14, 47), (-23, 58), (-15, 73.4), (15, 73.4), (23, 58), (14, 47)], 12.0, 22.0, STONE, STONELT, 1.6))                                   # the brow's middle, its eye in it
        g.add(cut([(-6.0, 50.0), (-10.6, 44.4), (-6.6, 41.8), (6.6, 41.8), (10.6, 44.4), (6.0, 50.0)], 12.0, 25.0, STONE.mix(STONELT, 0.12), STONELT, 1.6))     # the nose
        for j, y in enumerate((-21.6, -13.0, -4.4, 4.4, 13.0, 21.6)): g.add(solid_out(lathe([(0, 3.5), (3.0, 3.2), (15.0 if j in (0, 5) else 8.0, 0.25)], IVORY, 6, True, True, 5).aim((17.0, y, 43.0), (0.22, 0, -1), (1, 0, 0))))  # its upper teeth
        for i, (y, z, k) in enumerate(EYES): g.add(front(almond(k * 1.22) + (y, z), 12.0, 15.0 if i else 23.2, STONEDK, STONE, 0.6, False), front(almond(k * 1.03) + (y, z), 14.8 if i else 23.0, 15.3 if i else 23.5, PIT, None, 0))
        q.add(both(g)); return q
    def crown():  # along its top, seen from above: a ridge, notched
        q = Part()
        for i, y in enumerate(np.linspace(-84, 84, 9)):
            if abs(y) > 24: q.add(block((0, y, 75.2), (9.0, 8.4, 3.4 + 1.6 * (i % 2)), STONE, 70 + i, 0.9, 4, 0.06, STONELT))
        return q
    def veins():  # light in its cracks
        q = Part(); w = 0.62
        for L in ([(20.7, 88, 8), (20.7, 78, 15), (20.7, 66, 12.5), (20.7, 54, 17)], [(20.7, 78, 15), (20.7, 75, 7.5)], [(17.3, 96, 40), (17.3, 90, 46), (17.3, 95, 56), (17.3, 88, 68)], [(20.7, -44, 9), (20.7, -56, 14), (20.7, -70, 9), (20.7, -84, 18), (20.7, -90, 14)], [(17.3, -92, 68), (17.3, -94, 58), (17.3, -89, 50), (17.3, -96, 42)]):
            q.add(tube(L, np.linspace(w * 1.3, w * 0.5, len(L)), LIVE(0.9), 4, up=(1, 0, 0), flat=0.5))
        return both(q)
    def jaw():  # slides into the floor as it opens
        q = case((0, 0, 3.4), (13.0, 27.2, 3.2), STONEDK, STONE, 1.0); g = cut([(-27, 0.6), (-27, 6.8), (-20, 8.4), (20, 8.4), (27, 6.8), (27, 0.6)], 12.0, 20.6, STONE.mix(STONELT, 0.10), STONELT, 1.4)
        g.add(*[solid_out(lathe([(0, 3.2), (2.2, 2.9), (9.0 if j in (0, 4) else 5.0, 0.25)], IVORY, 6, True, True, 5).aim((16.6, y, 7.6), (0.05, 0, 1), (1, 0, 0))) for j, y in enumerate((-17.4, -8.7, 0, 8.7, 17.4))]); q.add(both(g)); return q
    def throat(): q = case((0, 0, 27), (6.0, 28, 26), PIT, PIT, 0); q.add(both(front(rect(27, 17.0, 6, 0, 25), 6.1, 6.3, LIVE(0.4), LIVE(0.4), 0))); return q
    def eyeball(): return ball((0, 0, 0), (2.4, 12.4, 6.4), LIVE(1.6), 20, 9)       # an open eye's light, size 1, about its middle
    def pupil(): q = ball((2.2, 0, 0), (0.9, 2.3, 5.6), Mat(0.05, 0.0, 0.07, glow=True, bias=3.0, ink=False), 10, 7); return q
    def lid(): return front(almond(1.02), -0.8, 1.6, STONE, STONELT, 0.7, False).add(put(decal([(-13, -0.5), (13, -0.5), (13, 0.5), (-13, 0.5)], 0, STONEDK, 0.6), (1.65, 0, -1.0), (0, 1, 0), (1, 0, 0)))   # a shut one
    def mark(): return qmark(22.5, 2.2, WHITE).move(17.0, 0, 0)
    return lambda: dict(face=face(), crown=crown(), veins=veins(), jaw=jaw(), throat=throat(), eyeball=eyeball(), pupil=pupil(), lid=lid(), mark=mark(), topmark=qmark(15, 1.5, WHITE, 0.6), **pip())


BIG = dict(longest=(26.0, 34.0, 60.0)); PIECES = ('leaf', 'hub', 'groove', 'lens', 'mark', 'wheel', 'bolt', 'topmark', 'pip', 'seat', 'eye', 'link', 'lock', 'shackle', 'cube0', 'cube1', 'cube2', 'lit', 'gem', 'eyeball', 'pupil', 'lid', 'jaw', 'light', 'throat')
W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, reach=12.0, **dict(BIG, **kw)))
DOORS = dict(DoorVault=W(vault()), DoorChained=W(chained()), DoorBlocks=W(blocks()), DoorKeeper=W(keeper(), longest=(10.0, 14.0, 24.0)))

if __name__ == '__main__':
    sys.argv[1] = os.path.join(sys.argv[1], 'Assets/Resources/Models'); os.makedirs(sys.argv[1], exist_ok=True); main(DOORS)
