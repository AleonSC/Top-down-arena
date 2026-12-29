"""Mockup parts for the Blood Brawler's rework (Docs/BloodBrawler.md, "Rework"; drawn by Tools/Preview/ShotBrawlerMock.cs): the phantom hand open and
clawed, to go with the game's PhantomFist, and the blood boxer (his bust, his arms' lengths, his horned head).
  python weapon_brawler_looks.py <folder>   (needs `bpy`)  -> <folder>/WeaponsBrawler.bytes"""
import os, sys
from weapon_hemomancer import *

SKINB = BLOOD; NAIL = BONEC


def wrist():
    """What every phantom hand has behind it: its cuff of iron, torn off in streamers."""
    q = Part(); q.add(hoop((-11.6, 0, 0), X, 6.3, 1.1, IRONLT, 24, 6), *[stud((-11.6, 6.6 * math.cos(a), 5.9 * math.sin(a)), (0, math.cos(a), math.sin(a)), 0.9, BONEC, 0.6) for a in ang(8)])
    q.add(*[claw([(-13.6, 4.6 * math.cos(a), 4.2 * math.sin(a)), (-18.4, 5.4 * math.cos(a + 0.3), 4.8 * math.sin(a + 0.3)), (-22.0 - 4.0 * rnd(i, 3), 4.2 * math.cos(a + 0.7), 4.0 * math.sin(a + 0.7))], 1.9, BLOODLT if i % 2 else BLOODDK) for i, a in enumerate(ang(8))]); return q


def hand(curl, spread, thumb, lean=0.0):
    """A hand of set blood, palm down (-z), fingers ahead: `curl` rad each joint, `spread` rad between fingers; bone at its knuckles and nails."""
    q = loft([(-15, 0, 4.4, 5.2), (-12.4, 0, 5.2, 6.4), (-9, 0, 4.6, 5.6), (-4.6, 0, 5.0, 7.8), (1.4, 0, 4.6, 9.4), (4.6, 0, 3.6, 9.0), (5.6, 0, 2.6, 7.8)], SKINB, 20, p=2.5); v = q.v; q.v = np.stack([v[:, 2], v[:, 1], -v[:, 0]], 1); q = solid_out(q)
    for i, y in enumerate((-6.9, -2.3, 2.3, 6.9)):
        L = (6.6, 7.8, 7.4, 6.0)[i]; r = (2.2, 2.4, 2.35, 2.05)[i]; yaw = (i - 1.5) * spread; a = lean; at = np.array([4.6, y, 0.8]); pts = [at]
        for j, k in enumerate((1.0, 0.8, 0.66)):
            a += curl * (0.7, 1.0, 0.9)[j]; at = at + L * k * np.array([math.cos(a) * math.cos(yaw), math.sin(yaw) * math.cos(a), -math.sin(a)]); pts.append(at)
        q.add(tube(pts[:2], [r, r * 0.94], BLOOD, 9), tube(pts[1:3], [r * 0.94, r * 0.84], BLOODLT, 9), claw([pts[2], pts[3], pts[3] + (pts[3] - pts[2]) * 0.75], r * 0.86, NAIL, n=8), *[ball(p, r * 1.05, BLOODLT, 8, 6) for p in pts[1:3]])
        q.add(ball((5.2, y, 2.4), (2.1, 1.9, 1.6), BONEC, 9, 6), tube([(-2.0, y * 0.72, 4.6), (2.6, y * 0.95, 4.3), (4.8, y, 3.6)], [0.25, 0.7, 0.4], on(BLOODG, 0.4), 5))
    a = thumb; p0 = np.array([-3.4, -7.0, -0.6]); p1 = p0 + 6.2 * np.array([math.cos(a), -math.sin(a), -0.25]); p2 = p1 + 5.4 * np.array([math.cos(a * 0.55), -math.sin(a * 0.55), -0.4 - curl * 0.4])
    q.add(tube([p0, p1], [2.7, 2.3], BLOODLT, 9), ball(p1, 2.35, BLOODLT, 8, 6), claw([p1, p2, p2 + (p2 - p1) * 0.6], 2.1, NAIL, n=8), veins([[(-9, 1.0, 4.8), (-4, -0.6, 5.2), (1, 1.4, 4.7)], [(-7, -3.0, 4.4), (-2, -4.4, 4.7), (2, -4.0, 4.3)]], 0.5, on(BLOODG, 0.4))); q.add(wrist()); return q


def bust():
    """The blood boxer from the waist up, facing along x, the middle of his chest at 0, his waist run out into strands. Shoulders at (0, +-19, 7)."""
    st = [(-22, -2.0, 1.4, 1.4), (-17, -1.4, 4.2, 5.0), (-11, -0.6, 7.0, 9.4), (-4, 0.2, 9.0, 13.6), (3, 0.8, 10.2, 17.0), (8, 0.0, 9.0, 16.6), (11.6, -0.6, 6.0, 10.4), (14.0, -0.4, 4.4, 5.6), (16.4, 0.2, 3.8, 4.4)]
    q = solid_out(loft(st, BLOOD, 26, p=2.4))
    q.add(*[ball((7.6, s * 7.2, 3.4), (4.4, 7.4, 5.2), BLOODLT, 14, 9) for s in (-1, 1)], *[ball((7.0 - 0.25 * i, s * 3.2, -4.4 - 4.0 * i), (3.0, 3.0, 2.1), BLOODLT, 10, 7) for s in (-1, 1) for i in range(3)])  # chest, belly
    q.add(*[ball((-1.0, s * 18.6, 7.4), (7.4, 6.6, 7.2), BLOOD, 14, 9) for s in (-1, 1)], *[claw([(-1.0, s * 20, 12.6), (-2.0, s * 24.0, 17.0), (-4.0, s * 25.0, 23.0)], 2.6, BONEC) for s in (-1, 1)], *[claw([(3.0, s * 22, 11.6), (3.4, s * 26.0, 14.6), (2.6, s * 28.0, 18.6)], 1.9, BONEC) for s in (-1, 1)])
    q.add(*[tube(smooth_path([(8.8, s * 1.0, 8.0), (10.6, s * 5.0, 4.6), (11.6, s * 9.6, 1.4), (8.8, s * 14.2, 2.2)], R(12, 6)), 0.6, on(BLOODG, 0.6), 5) for s in (-1, 1)], ball((10.2, 0, 4.6), (1.6, 2.4, 2.6), BLOODHOT, 10, 7))  # veins off a lit heart
    q.add(*[hoop((-5.4, 0, z), UP, w, 0.55, BONEC, 26, 5, ry=w * 1.45) for z, w in ()])
    q.add(*[claw([(-6.6 - 0.4 * i, 0, 9.4 - 5.4 * i), (-11.4, 0, 11.4 - 5.4 * i), (-14.6, 0, 9.0 - 5.4 * i)], 1.7, BONEC) for i in range(4)])  # his spine
    q.add(*[claw([(-1 + 3.0 * math.cos(a), 3.6 * math.sin(a), -15.0), (-3 + 6.4 * math.cos(a + 0.5), 6.4 * math.sin(a + 0.5), -24.0), (-5 + 3.6 * math.cos(a + 1.3), 3.6 * math.sin(a + 1.3), -32.0 - 7 * rnd(i, 5))], 2.2, BLOODLT if i % 2 else BLOODDK) for i, a in enumerate(ang(9))]); return q


def head():
    """His head, its neck at 0: a boxer's jaw under a bone brow, two horns, lit eyes."""
    q = solid_out(loft([(-1.0, 0.0, 3.6, 3.8), (2.0, 0.6, 4.6, 4.4), (4.6, 1.2, 5.8, 5.2), (8.0, 0.6, 6.4, 5.8), (11.6, -0.2, 6.0, 5.6), (14.4, -0.8, 3.6, 3.6)], BLOOD, 20, p=2.3))
    q.add(tube(smooth_path([(1.6, -6.0, 9.0), (6.0, -4.0, 10.0), (7.4, 0, 9.2), (6.0, 4.0, 10.0), (1.6, 6.0, 9.0)], R(14, 7)), 1.5, BONEC, 8), *[claw([(2.4, s * 5.0, 11.0), (1.0, s * 10.4, 13.4), (4.6, s * 13.0, 18.6), (9.6, s * 11.4, 21.4)], 2.4, BONEC, n=9, steps=9) for s in (-1, 1)])
    q.add(*[ball((6.5, s * 2.5, 7.2), (1.0, 1.5, 0.8), BLOODHOT, 9, 6) for s in (-1, 1)], *[claw([(6.4, y, 2.6), (7.0, y, 3.8), (6.8, y, 5.0)], 0.75, BONEC) for y in (-2.8, 2.8)], tube([(6.6, -2.6, 2.6), (7.2, 0, 2.3), (6.6, 2.6, 2.6)], 0.42, on(VOID, 0.6), 5)); return q


def limb(r0, r1, belly, m, band=False):
    """A length of his arm, 20 along x."""
    q = turned([(-1.0, r0 * 0.7, m), (0, r0), (6.0, belly, BLOODLT), (11.0, belly * 0.94, m), (17.0, r1), (20.6, r1 * 0.8)], 14); q.add(veins([[(1, 0.4, belly * 0.9), (8, -1.0, belly * 0.98), (17, 0.6, r1 * 0.95)], [(3, 2.8, belly * 0.72), (10, 3.0, belly * 0.7), (16, 1.8, r1 * 0.8)]], 0.55, on(BLOODG, 0.4)))
    if band: q.add(*[hoop((x, 0, 0), X, r1 * 1.12, 0.8, IRONLT, 18, 5) for x in (15.0, 18.0)])
    return q


def parts(): return dict(PhantomPalm=hand(0.10, 0.16, 0.95, -0.12), PhantomClaw=hand(0.52, 0.10, 0.75, -0.25), BoxerBust=bust(), BoxerHead=head(), BoxerUpper=limb(5.6, 4.6, 6.4, BLOOD), BoxerFore=limb(4.8, 4.8, 6.2, BLOOD, True))


if __name__ == '__main__':
    os.makedirs(sys.argv[1], exist_ok=True); from weapon_kit import write_weapons; write_weapons(sys.argv[1], 'Brawler', parts)
