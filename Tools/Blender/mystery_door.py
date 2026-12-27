"""The mystery door (Assets/Scripts/Game/Views/Models/MysteryVault.cs poses it): a bank's vault in light, in the look the arena begins in, the hologram
(Game/Views/Arena/ArenaGlitch.cs), its colours the other way round, violet with a cyan fringe.

  python mystery_door.py <folder> [MysteryVault]      QUICK=1: only the finest level, to look at while shaping

It fills a doorway 200 wide (y -100 to 100) and 73 tall in a wall 25 thick, and looks the same from both sides: what stands on a face is made for +x and
hung again turned half round. A group comes in up to three, which the pose colours: `<name>` its bright lines, `<name>1` its faint ones, `<name>0` the dark
glass between them (a grey, by which way it faces). `in_light` makes them of an ordinary model, by how bright its materials are."""
import sys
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


# --- Light --------------------------------------------------------------------------------------------------------------------------

GLASS = Mat(0.17, 0.17, 0.17); FAINT = Mat(0.33, 0.33, 0.33); LINE = Mat(0.46, 0.46, 0.46)      # what in_light makes glass, faint and bright
HOLE = Mat(0.030, 0.022, 0.050, glow=True, ink=False); SETS = ('', '1', '0'); FINEST = {}


def in_light(groups, bright=0.40, faint=0.27):
    """The groups as light: a material's brightness says what it becomes."""
    out = {}
    for name, q in groups.items():
        sets = {k: ([], []) for k in SETS}
        for f, m in zip(q.f, q.m):
            k = np.cross(q.v[f[1]] - q.v[f[0]], q.v[f[2]] - q.v[f[0]]); k = k / max(1e-9, np.linalg.norm(k)); g = sum(m.rgb) / 3
            if m.glow: to = ''
            elif g < 0.03: to, m = '', HOLE.but(bias=m.bias)
            elif g >= bright: to, m = '', LIVE(m.bias)
            elif g >= faint: to, m = '1', LIVE(m.bias)
            else: g = (0.18 if k[2] > 0.5 else 0.36 if abs(k[0]) > 0.6 else 0.13) * (0.8 + min(g, 0.2)); to, m = '0', Mat(g, g, g, glow=True, bias=m.bias)
            sets[to][0].append(f); sets[to][1].append(m)
        for to, (f, m) in sets.items():
            use = sorted({i for t in f for i in t}); at = {i: j for j, i in enumerate(use)}
            out[name + to] = Part(q.v[use], [tuple(at[i] for i in t) for t in f], m) if f else Part()     # (one a coarser level lacks keeps the finer one's: write_model)
    if Q.k == 1.0: FINEST[tuple(groups)] = {k for k, q in out.items() if q.f}
    return {k: q for k, q in out.items() if k in FINEST[tuple(groups)]}


# --- The vault: a wheel on a round lock, three bolts thrown each way, two leaves that slide into the wall ----------------------------

def mystery_vault():
    def frame():
        q = Part()
        for s in (-1, 1): q.add(case((0, s * 91.5, 37), (22.0, 8.5, 36.5), GLASS, LINE, 1.1, 2.2), case((0, s * 91.5, 4.5), (24.6, 9.6, 4.5), GLASS, FAINT, 1.0, 2.2), case((0, s * 91.5, 73.8), (24.4, 10.2, 3.6), GLASS, LINE, 0.9, 2.2))
        q.add(case((0, 0, 69.4), (15.0, 84, 4.4), GLASS, LINE, 1.0), case((0, 0, 1.0), (15.0, 84, 1.0), GLASS, FAINT, 0.4))
        for y in (-73, -32, 32, 73): q.add(case((0, y, 69.6), (17.0, 3.0, 5.2), GLASS, LINE, 0.7))
        q.add(case((0, 0, 70.4), (17.6, 15.5, 5.6), GLASS, LINE, 1.1, 2.2)); return q
    def light():  # runs along the lintel's foot and up the posts' inner edges, both faces
        q = Part()
        for f in (-1, 1): q.add(rod((f * 15.2, -82.5, 65.6), (f * 15.2, 82.5, 65.6), 0.75, LIVE(1.2), 5), *[rod((f * 20.0, s * 82.9, 9.5), (f * 20.0, s * 82.9, 69.0), 0.75, LIVE(1.2), 5) for s in (-1, 1)])
        return q
    def leaf():
        """The leaf on +y: from the seam to its post, both faces."""
        q = case((0, 42.0, 33.2), (8.0, 41.8, 31.6), GLASS, FAINT, 0.9); g = Part()
        g.add(front([(1.0, 3.0), (82, 3.0), (82, 9.6), (1.0, 9.6)], 7.6, 10.6, GLASS, LINE, 0.6, False), front([(1.0, 57), (82, 57), (82, 63.6), (1.0, 63.6)], 7.6, 10.6, GLASS, FAINT, 0.6, False))
        g.add(front([(30, 12.6), (75, 12.6), (75, 54), (30, 54), (36, 33.3)], 7.6, 9.2, GLASS, LINE, 0.5, False))  # the panel behind the bolts
        for z in (18.5, 33.3, 48.1): g.add(case((11.6, 67.0, z), (5.0, 4.6, 5.6), GLASS, FAINT, 0.5, 0.9), case((11.6, 45.0, z), (5.0, 3.0, 5.6), GLASS, FAINT, 0.5, 0.9))  # what the bolts run through
        q.add(g, g.copy().scale(-1, 1, 1)); return q
    def hub():  # the lock's drum about 0, ahead of +x: a dished face, its rims lit, studs round it
        q = turned([(7.6, 31.2, GLASS), (9.0, 32.0, GLASS), (12.6, 32.0, LINE), (14.0, 30.6, GLASS), (14.0, 27.4, GLASS), (12.4, 26.6, GLASS), (12.4, 24.6, GLASS), (15.2, 23.4, GLASS), (16.4, 21.0, LINE), (16.4, 19.6, GLASS), (15.0, 17.6, PIT), (15.0, 0.4)], 40)
        for a in ang(12, tau / 24): q.add(put(case((0, 0, 0), (1.9, 1.3, 1.0), LINE, LINE, 0.3), (12.9, 29.2 * math.cos(a), 29.2 * math.sin(a)), (0, math.cos(a), math.sin(a)), (1, 0, 0)))
        return q
    def groove(): return hoop((12.9, 0, 0), (1, 0, 0), 25.6, 0.95, LIVE(1.2), 40, 4)
    def lens(): return ball((14.6, 0, 0), (3.6, 17.4, 17.4), LIVE(1.0), 28, 10)
    def mark(): return qmark(28, 2.3, WHITE).move(19.4, 0, 0)
    def wheel():  # turns about x: a ring between two lit ones, on five spokes, a knob past it on each
        q = hoop((21.4, 0, 0), (1, 0, 0), 23.6, 2.3, FAINT, 40, 8); q.add(*[hoop((22.6, 0, 0), (1, 0, 0), 23.6 + s * 2.1, 0.62, LIVE(0.8), 40, 4) for s in (-1, 1)])
        for a in ang(5, pi / 2):
            d = np.array([0, math.cos(a), math.sin(a)]); q.add(rod(d * 18.4 + (16.0, 0, 0), d * 21.4 + (20.4, 0, 0), 1.6, FAINT, 8), rod(d * 26.0 + (22.0, 0, 0), d * 30.8 + (22.4, 0, 0), 1.3, LINE, 8), ball(d * 32.0 + (22.6, 0, 0), 2.6, LINE, 10, 7))
        return q
    def bolt():  # one of three on a leaf, its root at 0 by the lock, along +y (the pose draws it back), its edges and collars lit
        q = case((0, 26, 0), (3.7, 26, 3.7), FAINT, LINE, 0.5, 1.4); q.add(*[case((0, y, 0), (4.5, 0.7, 4.5), LINE, LINE, 0.4, 1.4) for y in (13.0, 27.0)]); return q
    return dict(frame=frame(), light=light(), leaf=leaf(), hub=hub(), groove=groove(), lens=lens(), mark=mark(), wheel=wheel(), bolt=bolt(), topmark=qmark(15, 1.5, WHITE, 0.6), **pip())


FREE = tuple(g + s for g in ('leaf', 'hub', 'groove', 'lens', 'mark', 'wheel', 'bolt', 'topmark', 'pip', 'seat', 'light') for s in SETS)
DOOR = dict(MysteryVault=lambda out, name: write_model(out, name, lambda: in_light(mystery_vault()), free=FREE, reach=12.0, longest=(26.0, 34.0, 60.0)))

if __name__ == '__main__': main(DOOR)
