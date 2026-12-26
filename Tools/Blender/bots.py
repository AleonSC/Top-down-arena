"""What weapons and cards call in that is built or dug up, in Blender (Assets/Scripts/Game/Views/Models/AbilityBots.cs poses them): the Engineer's three
robots, the Bumble Remote's bee, the Bone Colossus, a grave's headstone and the hands clawing up out of it.

  python bots.py <folder> [Name ...]      QUICK=1: only the finest level, to look at while shaping
Sizes are those of the figures they stand in for (SculptedSummons.cs, SculptedMinions.cs, SculptedDeployables.cs). LIVE is a light the pose colours (bmHot)."""
from ability_kit import *
from engines import ang, inset, ccw, rect, ngon, stack, prism, case, side_, front, rod, decal, put, cross, LIVE, CHROME
from spirits import rgb

WHITE_ = Mat(1.0, 1.0, 1.0); ST = look('EngSteel', 0.85); IRON_ = look('EngIron', 0.75); SHELL = ST.mix(WHITE_, 0.06, gloss=0.8); SHELLHI = ST.mix(WHITE_, 0.46, gloss=0.95); MID = ST.mix(IRON_, 0.35, gloss=0.8)
DARK_ = darker(IRON_, 0.45, gloss=0.55); DEEP = darker(IRON_, 0.72, gloss=0.4); VISOR = Mat(0.05, 0.07, 0.10, 1.0); CYAN = look('EngCyan')
AMBER = Mat(1.0, 0.71, 0.28, 0.5); GREEN = Mat(0.44, 0.94, 0.66, 0.5); BLUE = CYAN.but(gloss=0.5)  # (the robots' own colours: Core/Kits.cs)


def shut(prof, m, x0, n=24):
    """Part of a turned shell (z, its middle, half deep, half wide, how square), only what lies ahead of x0: a visor's band."""
    return loft(prof, m, max(n, 12 / Q.k), False, False).drop(lambda c: c[0] < x0)


def dots(ps, m, r, out=None):
    """Small rivets, five-sided, their heads out along `out` (or one way each)."""
    return Part().add(*[put(turned([(-0.2 * r, r, m), (0.55 * r, 0.62 * r)], 5, cap0=False), p, o, (0, 0, 1) if abs(o[2]) < 0.8 else (1, 0, 0)) for p, o in zip(ps, out if isinstance(out, list) else [out] * len(ps))]) if fine() else Part()


def hydraulic(a, b, r, m=None):
    """A ram: its cylinder, its rod out of it."""
    a, b = np.asarray(a, float), np.asarray(b, float); c = a + (b - a) * 0.55; return rod(a, c, r, m or DARK_, 7).add(rod(c, b, r * 0.58, CHROME, 6))


# --- The Engineer's robots ---------------------------------------------------------------------------------------------------
#
# One frame for all three, sized by each: the hips at (0, HIP, 17), the shoulders at (0, SH, 31), the neck at (0.5, 0, 35.5). Pieces: `thigh` 7.4 and `shin` 7.6 long from the
# joint, z the side the knee bends to, `foot` its ankle 3.2 over the ground; `armU` 9 and `armL` 9.6, `hand` round a grip along y; `pad` a shoulder's plate, its joint at 0.

def bot(role):
    c = (AMBER.mix(Mat(0.75, 0.30, 0.0), 0.28), GREEN.mix(Mat(0.0, 0.42, 0.20), 0.42), BLUE.mix(Mat(0.0, 0.36, 0.66), 0.40))[role]; cl = lighter(c, 0.32, gloss=0.6); w = (1.36, 0.92, 1.0)[role]
    sh, hi = (SHELL, SHELLHI) if role != 1 else (ST.mix(WHITE_, 0.40, gloss=0.65), ST.mix(WHITE_, 0.74, gloss=0.9))

    # --- legs
    def hips():
        q = stack([(12.8, rect(2.2 * w, 1.7 * w, 0.6), DEEP), (15.0, rect(3.6 * w, 3.0 * w, 1.0), DARK_), (19.0, rect(4.0 * w, 4.2 * w, 1.2), DARK_)]); q.add(rod((0, -6.2 * w, 17), (0, 6.2 * w, 17), 2.1 * w, IRON_, 10, 0.4, ST))
        q.add(front([(-2.6 * w, 18.4), (-1.5 * w, 13.0), (1.5 * w, 13.0), (2.6 * w, 18.4)], 2.4 * w, 4.6 * w, sh, hi, 0.5, True), front([(-1.0 * w, 17.4), (-0.6 * w, 14.6), (0.6 * w, 14.6), (1.0 * w, 17.4)], 4.5 * w, 5.0 * w, c, cl, 0.2), side_([(-4.6 * w, 18.6), (-4.2 * w, 13.6), (-2.6 * w, 13.6), (-2.6 * w, 18.6)], 4.4 * w, sh, hi, 0.5)); return q
    def thigh():
        q = side_([(-1.6, -1.6 * w), (-1.6, 1.4 * w), (1.6, 2.2 * w), (6.0, 1.9 * w), (7.6, 0.9), (7.6, -0.9), (5.6, -1.6 * w)], 3.2 * w, DARK_, IRON_, 0.5); q.add(side_([(-1.4, 1.2 * w), (1.4, 3.0 * w), (5.4, 2.7 * w), (5.9, 1.5 * w)], 4.6 * w, sh, hi, 0.6))
        q.add(side_([(-1.7, -1.7 * w), (-1.9, 1.8 * w), (0.8, 2.6 * w), (3.4, 1.0 * w), (3.0, -1.6 * w)], 1.2, MID, ST, 0.35, 2.4 * w)); return q
    def shin():
        q = side_([(0, -1.4 * w), (0, 1.4 * w), (3.4, 1.5 * w), (7.4, 0.9 * w), (7.4, -0.9 * w), (3.4, -1.9 * w)], 2.6 * w, DARK_, IRON_, 0.45); q.add(rod((0, -2.7 * w, 0), (0, 2.7 * w, 0), 1.75 * w, IRON_, 10, 0.4, ST))
        q.add(side_([(1.3, 1.4 * w), (2.6, 2.7 * w), (6.8, 1.9 * w), (7.5, 0.7 * w)], 4.4 * w, sh, hi, 0.55), hydraulic((1.2, 0, -2.0 * w), (6.8, 0, -1.5 * w), 0.75 * w));
        q.add(put(turned([(-0.6, 1.9 * w, c), (0.7, 1.9 * w, cl), (1.5, 1.1 * w, c)], 6 if role != 1 else 12), (-0.2, 0, 1.6 * w), (-0.35, 0, 1), (0, 1, 0))); return q
    def foot():  # two toes ahead, a spur behind
        q = rod((0, -2.0 * w, 3.2), (0, 2.0 * w, 3.2), 1.35 * w, IRON_, 8, 0.3, ST); q.add(side_([(-2.6 * w, 0.2), (-2.9 * w, 1.3), (-1.2 * w, 3.6), (1.6 * w, 3.5), (3.0 * w, 2.0), (3.0 * w, 0.2)], 4.2 * w, DARK_, IRON_, 0.5))
        for s in (-1, 1): q.add(side_([(1.6 * w, 0.0), (1.6 * w, 2.5), (3.4 * w, 2.4), (5.9 * w, 0.8), (6.0 * w, 0.0)], 2.2 * w, sh, hi, 0.4, s * 1.35 * w))
        q.add(side_([(-3.9 * w, 0.0), (-3.4 * w, 1.6), (-1.9 * w, 2.2), (-1.9 * w, 0.0)], 2.2 * w, sh, hi, 0.35)); return q

    # --- arms
    def arm_upper():
        q = rod((0, 0, 0), (9.0, 0, 0), (1.9 * w, 1.6 * w), DARK_, 9); q.add(ball((0, 0, 0), 2.5 * w, IRON_, 9, 5), turned([(2.6, 1.7 * w, hi), (3.1, 2.5 * w, sh), (7.0, 2.3 * w, hi), (7.4, 1.6 * w, sh)], 8, cap0=False, cap1=False)); return q
    def arm_lower():
        q = rod((0, -2.1 * w, 0), (0, 2.1 * w, 0), 1.9 * w, IRON_, 10, 0.4, ST); q.add(rod((0, 0, 0), (9.0, 0, 0), 1.5 * w, DARK_, 8));
        q.add(side_([(1.2, -1.6 * w), (1.4, 2.4 * w), (3.0, 2.9 * w), (7.0, 2.2 * w), (7.6, 1.6 * w), (7.6, -1.6 * w), (4.6, -2.1 * w)], 4.6 * w, sh, hi, 0.7), side_([(2.4, 2.4 * w), (3.2, 3.2 * w), (6.0, 2.7 * w), (6.4, 2.0 * w)], 1.7 * w, c, cl, 0.25)); q.add(turned([(7.4, 1.9 * w, DARK_), (8.4, 1.9 * w, IRON_), (8.7, 1.3 * w, DARK_)], 9)); return q
    def hand():  # closed round a grip along y
        q = case((-0.9, 0, 0), (1.5 * w ** 0.5, 1.9, 1.8), IRON_, ST, 0.5, 0.5)
        F = [(-0.6, 1.0), (-0.6, 2.2), (1.2, 2.4), (2.8, 1.0), (2.6, -1.2), (1.0, -2.3), (0.4, -1.4), (1.4, -0.7), (1.5, 0.7), (0.8, 1.1)]; q.add(*[side_(F, 1.15 if fine() else 3.8, MID if i % 2 else DARK_, ST, 0.0, y) for i, y in enumerate((-1.35, 0.0, 1.35) if fine() else (0.0,))])
        q.add(rod((-1.0, 1.7, -1.0), (1.4, 1.8, -2.1), 0.7, DARK_, 6)); return q

    # --- the head: a hard hat over a dark face, a visor all round it
    H = ([(36.0, 0.9, 4.4, 4.6, 3.0), (37.6, 1.4, 6.0, 6.0, 3.2), (40.0, 1.3, 6.6, 6.6, 3.0), (43.0, 0.7, 6.4, 6.2, 2.7), (45.6, 0.0, 5.0, 4.8, 2.4), (47.1, -0.5, 2.9, 2.6, 2.2), (47.5, -0.7, 1.0, 0.9)] if role == 2 else
         [(35.0, 0.9, 5.2, 6.0, 3.4), (36.4, 1.2, 6.8, 7.8, 3.6), (40.0, 1.1, 7.2, 8.2, 3.6), (43.0, 0.6, 6.8, 7.6, 3.2), (45.2, 0.0, 5.4, 5.8, 2.8), (46.2, -0.3, 3.0, 3.2, 2.4), (46.5, -0.4, 1.2, 1.2)] if role == 0 else
         [(35.8, 0.4, 3.8, 3.8), (37.6, 0.8, 5.8, 5.6), (40.6, 0.8, 6.8, 6.6), (43.6, 0.4, 6.6, 6.4), (46.4, -0.2, 5.0, 4.8), (48.0, -0.6, 2.8, 2.6), (48.6, -0.7, 0.9, 0.8)])
    def at_(z, off):  # the helm's ring at height z, `off` out from it
        i = [float(np.interp(z, [a[0] for a in H], [(a + (2.0,))[j] for a in H])) for j in range(1, 5)]; return (z, i[0], i[1] + off, i[2] + off, i[3])
    def head():
        q = loft(H, sh, 18).paint(lambda p, m: DARK_ if p[2] < 37.4 and role != 1 else m); q.add(rod((0.2, 0, 32.5), (0.4, 0, 37), (3.4 * w ** 0.5, 3.0 * w ** 0.5), DARK_, 10)); lo, up_ = ((39.4, 42.7), (39.2, 43.5), (39.0, 42.4))[role]
        q.add(shut([at_(lo - 0.7, 0.05), at_(lo - 0.5, 0.75), at_(up_ + 0.5, 0.75), at_(up_ + 0.8, 0.05)], VISOR, (2.2, 1.0, 1.0)[role], 20))
        # the brim over it, a crest from brow to nape in its colour
        b0 = up_ + 0.5; q.add(loft([at_(b0, 0.1), at_(b0 + 0.1, 1.25), at_(b0 + 0.8, 1.15), at_(b0 + 1.2, 0.05)], hi, 20, False, False) if role != 2 else shut([at_(b0, 0.1), at_(b0 + 0.05, 2.0), at_(b0 + 0.8, 1.7), at_(b0 + 1.3, 0.05)], hi, -1.0, 20))
        P = [(at_(z, 0)[1] + s * (at_(z, 0)[2] + 0.55), 0, z) for s, zs in ((1, (b0 + 0.9, 45.0, 46.6)), (-1, (46.4, 44.6, 41.5))) for z in zs]; P.insert(3, (-0.6, 0, H[-1][0] + 0.75)); q.add(tube(smooth_path(P, R(11, 6)), 1.15 * w ** 0.5, c, 6, up=(0, 1, 0), flat=0.75 if role else 1.0) if role != 1 else Part())
        for s in (-1, 1):  # an ear's drum
            y = at_(40.4, 0)[3]; q.add(put(turned([(-0.4, 2.6, IRON_), (0.9, 2.6, c), (1.5, 2.0, cl), (1.7, 1.6)], 10), (0.2, s * y, 40.2), (0, s, 0), (0, 0, 1)))
        if role == 2:  # swept fins; a jaw of slats
            for s in (-1, 1): q.add(side_([(1.6, 0.6), (-1.6, 2.2), (-9.4, 8.6), (-6.0, 1.8), (-1.8, -1.4)], 0.9, c, cl, 0.3).turn('x', -s * 0.24).move(0, s * 8.4, 40.6))
            q.add(front([(-2.6, 36.4), (2.6, 36.4), (3.2, 38.6), (-3.2, 38.6)], 6.0, 8.0, MID, ST, 0.4), *[put(decal(rect(2.2, 0.28), 0, DEEP), (8.02, 0, z), (0, 1, 0), (1, 0, 0)) for z in ((37.0, 37.8) if fine() else (37.4,))])
        elif role == 0:  # a grille of bars, a riveted brow
            q.add(front([(-4.4, 35.4), (4.4, 35.4), (5.0, 38.9), (-5.0, 38.9)], 6.4, 8.9, MID, ST, 0.5), *[case((8.9, y, 37.1), (0.35, 0.5, 1.4), DEEP, None, 0) for y in ((-3.0, -1.0, 1.0, 3.0) if fine() else (-2, 2))], dots([(at_(b0 + 0.5, 1.2)[1] + at_(b0 + 0.5, 1.2)[2] * math.cos(a), at_(b0 + 0.5, 1.2)[3] * math.sin(a), b0 + 0.45) for a in (-0.9, -0.45, 0, 0.45, 0.9)], IRON_, 0.7, (0.8, 0, 0.6)))
        else:  # a cross over the brow, a small jaw
            q.add(put(front(cross(2.2, 0.8), -0.3, 0.7, c, cl, 0.2), (at_(45.9, 0)[1] + at_(45.9, 0)[2] - 0.25, 0, 46.0), (0.7, 0, 0.71), (-0.71, 0, 0.7)))
            q.add(front([(-1.6, 36.6), (1.6, 36.6), (2.2, 38.0), (-2.2, 38.0)], 5.4, 6.9, MID, ST, 0.35))
        return q
    def visor():
        lo, up_ = ((40.0, 42.2), (39.9, 42.8), (39.5, 41.9))[role]; q = shut([at_(lo, 0.9), at_(up_, 0.9)], LIVE(1.6), (4.6, 3.2, 3.4)[role], 20)
        return q
    def mast():  # from its foot: a whip with a lamp, the Medic's a lit cross
        if role == 1: q = rod((0, 0, 0), (0, 0, 7.4), (0.7, 0.45), IRON_, 6); q.add(front(cross(3.4, 1.2), -0.8, 0.8, LIVE(0.6), None, 0).move(0, 0, 10.4), hoop((0, 0, 10.4), (1, 0, 0), 4.6, 0.5, SHELLHI, 16, 4)); return q
        q = tube([(0, 0, 0), (-0.5, 0, 4), (-1.3, 0, 8.4)], [0.62, 0.45, 0.32], DARK_, 5); q.add(rod((0, 0, -0.6), (0, 0, 1.4), 1.0, ST, 7), ball((-1.4, 0, 9.0), 1.05, LIVE(0.6), 8, 5)); return q

    # --- the trunk
    def core():
        if role == 1: q = front(cross(3.0, 1.1), 0, 0.7, LIVE(1.4), None, 0).move(8.35, 0, 28.0); return q
        n = 6 if role == 2 else 8; r = 2.3 if role == 2 else 2.9; x = 8.9 if role == 2 else 10.8; return front(ngon(r, n, pi / 6 if n == 6 else pi / 8), x - 0.4, x + 0.5, LIVE(1.4), None, 0).move(0, 0, 28.2)
    def body():
        if role == 2: return gunner()
        return wall() if role == 0 else medic()
    def breast(s, o, x0, x1, m, e, slope, lean, z0, bev=0.6):
        """A breastplate, swept back from its keel and over its top."""
        q = front([(s * a, b) for a, b in o], x0, x1, m, e, bev, True); k = q.v; k[:, 0] -= slope * np.maximum(0, np.abs(k[:, 1]) - 1.5) + lean * np.maximum(0, k[:, 2] - z0) ** 1.2; return q
    def gunner():  # lean: a wedge of a chest, a drum of belted rounds on its back
        q = stack([(18.0, rect(3.2, 3.6, 1.0), DEEP), (21.6, rect(3.8, 4.4, 1.2), DARK_), (24.6, rect(5.2, 7.6, 2.2), IRON_), (32.0, rect(5.8, 9.4, 2.4), IRON_), (34.8, rect(4.2, 7.0, 1.8), IRON_)]); q.add(*[hoop((0, 0, z), (0, 0, 1), 4.0, 0.7, MID, 14, 4, 1.0, 4.7) for z in ((19.2, 21.0) if fine() else (20,))])
        for s in (-1, 1):
            q.add(breast(s, [(0.9, 23.4), (4.6, 23.0), (8.6, 26.6), (10.0, 31.4), (8.4, 34.2), (3.6, 34.6), (0.9, 31.6)], 4.4, 8.6, sh, hi, 0.34, 0.16, 30.0)); q.add(breast(s, [(4.0, 24.6), (5.3, 24.4), (8.7, 27.8), (9.2, 30.4)], 6.0, 8.85, c, cl, 0.34, 0.16, 30.0, 0.15))
            q.add(side_([(-4.4, 24.0), (4.0, 24.4), (4.8, 29.6), (-4.8, 30.6)], 1.4, MID, ST, 0.4, s * 8.7), rod((-7.8, s * 3.6, 22.6), (-10.4, s * 4.4, 19.4), (1.5, 1.9), DARK_, 9, 0.0), rod((-10.3, s * 4.4, 19.5), (-10.5, s * 4.43, 19.3), 1.5, VOID, 8))
        q.add(front(ngon(3.4, 6, pi / 6) + [0, 28.2], 6.2, 8.7, IRON_, ST, 0.5), hoop((0.4, 0, 34.9), (0.1, 0, 1), 5.4, 1.25, sh, 16, 4, 1.0, 6.0))
        q.add(case((-6.8, 0, 28.4), (2.6, 6.4, 5.4), MID, ST, 0.6, 1.0)); q.add(rod((-11.6, -5.6, 29.6), (-11.6, 5.6, 29.6), 5.4, MID, 14, 0.9, ST), *[rod((-11.6, s * 5.4, 29.6), (-11.6, s * 6.5, 29.6), 3.6, c, 10, 0.4, cl) for s in (-1, 1)], *[rod((-11.6, s * 6.3, 29.6), (-11.6, s * 7.2, 29.6), 1.4, ST, 7) for s in (-1, 1)], *[rod((-11.6, y - 0.6, 29.6), (-11.6, y + 0.6, 29.6), 5.75, c, 14) for y in (-2.4, 2.4)])
        q.add(case((-8.6, 4.4, 34.4), (3.0, 2.2, 1.5), DARK_, ST, 0.4)); return q
    def wall():  # a slab of a chest between two stacks, a boiler of a belly
        q = stack([(17.4, rect(4.6, 6.0, 1.6), DEEP), (20.0, rect(6.6, 9.6, 2.4), DARK_), (24.0, rect(6.4, 12.4, 3.0), IRON_), (32.4, rect(6.2, 13.2, 3.0), IRON_), (35.4, rect(4.6, 9.6, 2.4), IRON_)])
        back = lambda x, y, z: (x - 0.34 * max(0, abs(y) - 6), y, z)
        q.add(front([(-6, 22.6), (6, 22.6), (6, 35.4), (-6, 35.4)], 5.4, 9.6, sh, hi, 0.8, True))
        q.add(front(ngon(4.6, 8, pi / 8) + [0, 28.2], 8.6, 10.6, IRON_, ST, 0.6)); q.add(front([(-6.6, 18.6), (6.6, 18.6), (8.2, 21.8), (-8.2, 21.8)], 4.4, 7.2, MID, ST, 0.6, True))
        for s in (-1, 1):
            q.add(front([(s * 6, 22.6), (s * 10.2, 22.6), (s * 12.6, 25.2), (s * 12.2, 33.0), (s * 8.6, 35.4), (s * 6, 35.4)], 5.4, 9.6, sh, hi, 0.8, True).warp(back), front([(s * 7.0, 24.4), (s * 10.4, 24.4), (s * 11.6, 26.0), (s * 7.0, 26.0)], 6.0, 9.95, c, cl, 0.2, True).warp(back))
            q.add(*[front([(s * 7.0, z), (s * 11.0, z), (s * 11.0, z + 0.9), (s * 7.0, z + 0.9)], 6.6, 9.9, DEEP, None, 0).warp(back) for z in ((28.4, 30.2, 32.0) if fine() else ())])
            q.add(side_([(-6.0, 22), (5.4, 22), (6.0, 32), (-6.4, 33)], 2.0, MID, ST, 0.6, s * 12.8)); q.add(rod((-10.8, s * 7.4, 25), (-11.4, s * 7.8, 38.4), 2.5, DARK_, 9), rod((-11.35, s * 7.78, 37.6), (-11.45, s * 7.82, 39.6), 3.0, IRON_, 9, 0.5, ST), rod((-11.44, s * 7.82, 39.5), (-11.45, s * 7.82, 39.75), 2.1, VOID, 9), hoop((-11.0, s * 7.55, 30.6), (-0.04, 0.03 * s, 1), 2.65, 0.6, c, 12, 4, 1.8))
        q.add(case((-9.6, 0, 28.0), (3.2, 5.6, 6.2), sh, hi, 0.8, 1.2), case((-12.6, 0, 28.0), (0.7, 3.8, 4.2), DARK_, IRON_, 0.4)); q.add(*[case((-13.3, 0, z), (0.3, 3.0, 0.5), ST, None, 0) for z in ((25.6, 27.2, 28.8, 30.4) if fine() else (28,))]); q.add(hoop((0.4, 0, 35.4), (0.08, 0, 1), 7.0, 1.6, MID, 18, 4, 0.9, 8.4)); return q
    def medic():  # a smooth white egg of a chest, its pack a case with the cross on its lid
        q = loft([(18.0, 0, 3.0, 3.4), (20.6, 0, 3.6, 4.0), (21.6, 0.2, 5.0, 5.6, 2.4), (24.6, 0.6, 6.6, 7.6, 2.6), (28.6, 0.6, 7.4, 8.8, 2.6), (32.4, 0.1, 6.4, 8.4, 2.5), (34.8, 0, 4.6, 6.0, 2.2), (35.6, 0, 3.4, 4.2)], sh, 20).paint(lambda p, m: DARK_ if p[2] < 21.2 else m)
        q.add(*[hoop((0, 0, z), (0, 0, 1), 3.7, 0.6, MID, 12, 4, 1.0, 4.1) for z in ((18.8, 20.4) if fine() else (19.6,))])
        q.add(hoop((0.3, 0, 23.2), (0, 0, 1), 6.3, 0.75, c, 20, 4, 1.2, 7.2), hoop((0.2, 0, 34.6), (0.1, 0, 1), 4.9, 1.0, hi, 16, 4, 1.0, 5.9)); q.add(front(ngon(4.2, 16) + [0, 28.0], 5.6, 8.3, IRON_, ST, 0.4), front(ngon(3.6, 16) + [0, 28.0], 8.2, 8.5, WHITE_.but(gloss=0.5), None, 0))
        # the pack
        q.add(case((-10.8, 0, 28.4), (4.2, 6.6, 7.0), hi.but(gloss=0.5), lighter(hi, 0.5), 1.0, 1.4), case((-10.8, 0, 29.4), (4.35, 6.75, 0.5), MID, None, 0.1), front(cross(4.3, 1.55), -15.8, -14.6, c, cl, 0.3, True).move(0, 0, 28.4)); q.add(prism(cross(3.6, 1.35), 35.2, 36.1, c, cl, 0.25, False).move(-10.8, 0, 0))
        for s in (-1, 1): q.add(*[rod((-10.4, s * 8.2, z0), (-10.4, s * 8.2, z1), 2.15, MID, 9, 0.4, ST) for z0, z1 in ((21.4, 23.4), (33.0, 35.2))], rod((-10.4, s * 8.2, 23.2), (-10.4, s * 8.2, 33.2), 1.35, DARK_, 8), side_([(-6.4, 26.0), (-3.0, 32.0), (-1.0, 32.0), (-4.4, 25.0)], 1.0, MID, ST, 0.3, s * 6.6))
        q.add(tube(smooth_path([(-10.0, 8.4, 35.0), (-8.0, 9.6, 37.0), (-4.4, 9.0, 35.8), (-2.4, 7.6, 33.6)], R(9, 5)), 0.6, DARK_, 5) if fine() else Part()); return q
    def pad():  # its joint at 0, y outward
        if role == 2: q = front([(-3.6, -0.6), (3.8, -3.8), (6.6, -2.0), (6.4, 2.6), (1.4, 5.4), (-3.4, 4.0)], -5.0, 5.0, sh, hi, 0.9, True).warp(lambda x, y, z: (x * (1 - 0.05 * max(0, y)), y, z))
        if role == 2: q.add(front([(0.4, 4.4), (1.4, 5.0), (6.0, 2.4), (6.0, 1.2)], -3.4, 3.4, c, cl, 0.3, True).move(0, 0.25, 0.62), front([(6.0, -1.8), (7.0, -1.4), (6.9, 1.8), (6.0, 2.2)], -2.6, 2.6, MID, ST, 0.3, True)); return q
        if role == 1: q = ball((0, 0.6, 0.4), (4.9, 4.5, 4.7), sh, 14, 8).drop(lambda p: p[2] < -2.2); q.add(hoop((0, 0.6, -1.9), (0, 0, 1), 4.35, 0.6, c, 14, 4, 1.0, 4.0), put(front(cross(2.1, 0.75), -0.4, 0.4, c, cl, 0.15), (0, 3.6, 3.8), (0, 0.66, 0.75), (1, 0, 0))); q.add(ball((0, 0.4, -0.4), (3.9, 3.6, 3.4), DARK_, 9, 5)); return q
        q = ball((0, 0.6, 0.4), (6.4, 5.7, 6.0), c, 14, 8).drop(lambda p: p[2] < -2.4); q.add(ball((0, 0.4, -0.6), (5.0, 4.4, 4.4), DARK_, 10, 6), hoop((0, 0.6, -2.0), (0, 0, 1), 5.8, 1.1, sh, 14, 4, 1.2, 5.2))
        q.add(tube(smooth_path([(0, -4.2, 4.0), (0, 0.8, 6.7), (0, 5.4, 4.3), (0, 6.5, 0.2)], R(8, 5)), 1.4, sh, 6, up=(1, 0, 0), flat=0.5), dots([(4.6 * math.cos(a), 0.6 + 4.1 * math.sin(a), 4.1) for a in (0.7, 2.4, 3.9, 5.6)], cl, 0.85, [(0.55 * math.cos(a), 0.55 * math.sin(a), 0.75) for a in (0.7, 2.4, 3.9, 5.6)])); return q

    # --- what it holds
    def gun():  # its middle at 0: the grip under it at (-5, 0, -3), the fore grip at (4.6, -3.4, -1.6), its muzzle 16.4 ahead at z 0.6
        if role == 2:
            q = side_([(-9.0, -1.8), (-8.4, 2.6), (-1.0, 3.2), (4.0, 2.6), (4.0, -2.0), (-3.0, -2.6)], 4.8, IRON_, ST, 0.7)
            q.add(side_([(-7.4, 2.6), (-6.4, 4.3), (1.6, 4.3), (2.6, 2.8)], 2.0, c, cl, 0.35), side_([(-6.8, -0.8), (-6.4, 1.6), (1.4, 1.8), (2.4, -0.6)], 5.6, sh, hi, 0.4))
            q.add(side_([(-6.0, -2.0), (-3.8, -2.0), (-4.6, -5.6), (-6.6, -5.4)], 1.8, DARK_, None, 0.3), rod((4.6, -2.0, -1.0), (4.6, -5.4, -2.0), 0.95, DARK_, 7, 0.2), rod((3.6, 0, 0.6), (5.4, 0, 0.6), 3.0, DARK_, 12, 0.5, ST)); q.add(case((-3.0, 3.0, 0.2), (2.0, 1.0, 1.6), DARK_, ST, 0.3)); return q
        q = side_([(-8.0, -1.4), (-7.0, 1.8), (-1.0, 2.6), (5.0, 2.0), (6.0, -0.8), (-1.0, -2.0)], 3.4, sh, hi, 0.7); q.add(side_([(-6.4, 1.8), (-5.0, 2.9), (0.0, 3.2), (1.0, 2.2)], 1.6, c, cl, 0.3), side_([(-6.0, -1.4), (-3.9, -1.6), (-4.6, -5.4), (-6.5, -5.2)], 1.6, DARK_, None, 0.3), rod((4.4, -0.8, -0.8), (4.4, -4.6, -1.8), 0.85, DARK_, 7, 0.2))
        q.add(rod((5.4, 0, 0.6), (12.4, 0, 0.6), 1.25, MID, 9), *[rod((x - 0.5, 0, 0.6), (x + 0.5, 0, 0.6), 2.4, ST, 10, 0.25) for x in ((7.4, 9.4, 11.4) if fine() else (9.4,))], turned([(12.0, 1.5, IRON_), (13.0, 2.2, hi), (16.0, 3.3, sh), (16.4, 3.3, DARK_), (16.4, 2.6, DEEP), (14.0, 1.0)], 14, (0, 0, 0.6), cap1=False)); q.add(rod((-2.4, 0, -1.4), (-1.4, 0, -4.6), 1.5, IRON_, 8, 0.3, ST)); return q
    def spin():  # the Assault Bot's three barrels, turning on x
        q = Part(); q.add(*[turned([(4.8, 0.95, MID), (12.0, 0.95, ST), (16.0, 0.95), (16.0, 0.55, VOID), (14.6, 0.5)], 6, (0, 1.65 * math.cos(a), 1.65 * math.sin(a)), cap0=False) for a in ang(3, pi / 2)]); q.add(rod((8.4, 0, 0), (9.6, 0, 0), 2.85, DARK_, 9, 0.3, IRON_), rod((13.4, 0, 0), (14.6, 0, 0), 2.85, c, 9, 0.3, cl)); return q
    def belt():  # 26 long, laid from the drum under the arm to the gun: rounds side by side on a dark strap
        n = R(11, 5); q = tube([(x, 0, -0.45) for x in np.linspace(0, 26, n)], 0.95, DARK_, 4, up=(0, 0, 1), flat=0.5); B = look('BumPlate', 0.85)
        q.add(*[rod((x, -1.9, 0.1), (x, 1.9, 0.1), (0.95, 0.6) if fine() else 1.2, B if i % 3 else cl, 5 if fine() else 3) for i, x in enumerate(np.linspace(1.0, 25.0, n))]); return q
    def vial():  # what the Medic Bot heals with: lit
        if role != 1: return Part()
        q = rod((-1.2, 0, -5.0), (-0.0, 0, -8.6), 1.25, LIVE(0.4), 9); return q
    def tanks():
        q = Part(); q.add(*[turned([(23.4, 1.8, LIVE(0.4)), (33.0, 1.8)], 9).turn('y', -pi / 2).move(-10.4, s * 8.2, 0) for s in (-1, 1)]); return q
    def shield():  # the Tank Bot's: its face at x 1.6, the arm's fist at (-5, 0, -1) behind it
        O = [(-7.0, -10.6), (-4.4, -13.0), (4.4, -13.0), (7.0, -10.6), (7.6, 7.0), (4.8, 11.2), (-4.8, 11.2), (-7.6, 7.0)]; bow = lambda x, y, z: (x - 0.045 * y * y, y, z)
        q = front(O, -0.6, 1.4, sh, hi, 0.6, True); q.add(front(inset(ccw(O), 2.0), 1.3, 2.2, MID, ST, 0.5))
        q.add(front([(-1.0, -10.4), (1.0, -10.4), (1.0, 4.4), (-1.0, 4.4)], 2.0, 3.3, c, cl, 0.4), *[front([(s * 1.0, z), (s * 5.4, z + 3.0), (s * 5.4, z + 5.0), (s * 1.0, z + 2.0)], 2.0, 2.8, c, cl, 0.25) for z in (-9.0, -4.8) for s in (-1, 1)])
        q.add(front([(-4.6, 6.0), (4.6, 6.0), (4.0, 8.2), (-4.0, 8.2)], 2.0, 2.5, DEEP, None, 0), dots([(1.35, s * y, z) for s in (-1, 1) for y, z in ((6.7, 4.6), (6.3, -9.6), (4.0, -12.0), (4.4, 10.2))], hi, 0.75, (1, 0, 0))); q.warp(bow)
        q.add(rod((-4.6, 0, -4.4), (-4.6, 0, 2.6), 0.95, DARK_, 7), *[side_([(-5.2, z - 0.8), (-5.2, z + 0.8), (-0.4, z + 1.4), (-0.4, z - 1.4)], 1.6, IRON_, None, 0.2) for z in (-4.4, 2.6)]); q.add(turned([(1.8, 1.4, MID), (4.6, 1.4), (4.9, 1.9, ST), (6.4, 1.9), (6.4, 1.1, VOID), (5.2, 1.0)], 9, (0, 0, 7.1), cap0=False)); return q
    g = dict(hips=hips, thigh=thigh, shin=shin, foot=foot, armU=arm_upper, armL=arm_lower, hand=hand, head=head, visor=visor, mast=mast, core=core, body=body, pad=pad)
    if role == 0: g.update(shield=shield)
    else: g.update(gun=gun)
    if role == 2: g.update(spin=spin, belt=belt)
    if role == 1: g.update(vial=vial, tanks=tanks)
    return lambda: {k: f() for k, f in g.items()}


# --- The Bumble Remote's bee ------------------------------------------------------------------------------------------------
#
# Round the middle of its trunk, 26 over the floor. `belly` curls down by its weight; pieces: `wing` 24 and `hind` 17 long, flat, leading edge at +y; `legU` 6.4, `legL` 7.6.

def bee():
    P, PS, D = look('BumPlate', 0.75), look('BumShine', 0.9), look('BumDark', 0.65); D = D.mix(ST, 0.06, gloss=0.65); DH = D.mix(ST, 0.28, gloss=0.85); PD = darker(P, 0.42, gloss=0.6)
    b = Belly([(-1.5, 0, 0.6), (-6, 0, 1.0), (-12, 0, 0.8), (-19, 0, -0.8), (-25.5, 0, -4.2)], (4.6, 8.8, 10.2, 7.9, 2.6), (4.4, 8.4, 9.6, 7.4, 2.5))
    def belly():
        q = Part(); n = 5; U = np.linspace(0.10, 0.99, n + 1); T = (P, D, P, D, P)
        for i in range(n): q.add(b.shell(U[i], U[i + 1], T[i], 14, 0.8, trim=(PS, None, PS, None, PS)[i]))
        for s in (-1, 1):
            A = [b.at(u, s * 0.62, 1.25)[0] for u in np.linspace(0.22, 0.86, R(8, 3))]; q.add(tube(A, 0.95, DH, 5, up=(0, 0, 1), flat=0.8), tube([a + b.at(u, s * 0.62)[1] * 0.42 for a, u in zip(A, np.linspace(0.22, 0.86, len(A)))], 0.62, LIVE(1.2), 4, up=(0, 0, 1)))  # a lit seam down each side
        if fine():  # rivets along the plates' lips
            q.add(dots([b.at(U[1] - 0.03, a, 0.75)[0] for a in (-1.25, -0.3, 0.3, 1.25)], PD, 0.8, [b.at(U[1] - 0.03, a)[1] for a in (-1.25, -0.3, 0.3, 1.25)]))
        # the stinger: a turned injector, its needle
        e, w = b.mid(0.97), b.way(0.97); q.add(put(turned([(-1.0, 3.0, IRON_), (1.4, 3.0, ST), (2.0, 2.1, DARK_), (3.0, 2.1, IRON_), (3.6, 2.5, P), (4.6, 2.3, PS), (5.4, 1.2, ST), (11.0, 0.16)], 10), e, w, (0, 0, 1)))
        return q.rig(curl(-3, -24))
    def thorax():
        q = ball((3.2, 0, 0.2), (6.0, 6.9, 6.4), IRON_, 12, 7); q.add(loft([(-3.2, 0, 5.4, 5.6), (-1.6, 0, 6.2, 6.4), (0.0, 0, 5.4, 5.6)], DARK_, 14).turn('y', pi / 2))
        # two brass plates over its back, a dark seam between; a collar
        for s in (-1, 1): q.add(ball((3.0, s * 0.5, 0.7), (6.6, 7.4, 6.9), P, 16, 9).drop(lambda c: c[1] * s < 1.5 or c[2] < 0.2 or c[0] < -2.4 or c[0] > 7.6))
        q.add(hoop((8.6, 0, 0.5), (1, 0, 0.05), 4.9, 1.1, PS, 14, 4, 1.0, 4.9), rod((7.0, 0, 0.6), (11.0, 0, 0.8), 3.6, DARK_, 8))
        # what lights it: a cell in a ring on its back
        q.add(turned([(5.6, 4.0, DARK_), (7.4, 3.8, ST), (8.0, 3.2, SHELLHI), (8.0, 2.5, DARK_), (7.0, 2.3)], 12, cap0=False, cap1=False).turn('y', -pi / 2).move(3.0, 0, 0))
        for s in (-1, 1):  # the wings' hubs: a drum each side
            q.add(put(turned([(-1.6, 3.6, DARK_), (0.6, 3.5, ST), (1.4, 2.6, PS), (2.2, 1.5, IRON_)], 9), (0.6, s * 5.2, 4.9), (0, s * 0.62, 0.78), (1, 0, 0)))
        # the gun's cradle under it
        q.add(side_([(-1.6, -5.0), (0.0, -8.0), (9.0, -8.0), (10.4, -5.6), (8.0, -3.6), (0, -3.6)], 4.4, IRON_, ST, 0.6)); return q
    def core(): return ball((3.0, 0, 7.2), (2.5, 2.5, 1.5), LIVE(1.4), 10, 4)
    def gun():  # along x from its breech at 0
        q = turned([(-3.0, 1.6, DARK_), (-2.2, 2.6, IRON_), (2.6, 2.6, ST), (3.2, 1.7, DARK_)], 10); q.add(turned([(3.0, 1.4, MID), (9.6, 1.4), (9.9, 2.1, PS), (11.6, 2.2, P), (12.0, 1.8, PS), (12.0, 1.15, VOID), (10.4, 1.0)], 10, cap0=False)); q.add(*[rod((x, 0, 0), (x + 0.9, 0, 0), 2.1, P, 9) for x in ((4.4, 6.2, 8.0) if fine() else (6.0,))]); return q
    def head():  # round the neck; a dark helm, two great faceted eyes, brass brow and jaws
        q = ball((5.4, 0, 0.4), (6.6, 6.7, 6.3), D, 14, 9); q.add(ball((4.9, 0, 0.9), (6.9, 6.9, 6.6), P, 14, 9).drop(lambda c: c[2] < 3.2 or c[0] > 9.0)); q.add(tube(smooth_path([(-0.6, 0, 6.2), (3.2, 0, 7.9), (7.4, 0, 7.1), (10.6, 0, 4.4)], R(9, 5)), 0.95, PS, 6, up=(0, 1, 0), flat=1.3))
        for s in (-1, 1):
            E = np.array([7.8, s * 3.9, 1.5]); w = unit((0.74, s * 0.62, 0.25)); q.add(put(turned([(-1.8, 4.1, DARK_), (0.4, 4.1, ST), (0.9, 3.5, DARK_)], 14, cap0=False), E, w, (0, 0, 1)))
            q.add(tube(smooth_path([(8.6, s * 1.3, -4.0), (11.6, s * 2.6, -4.6), (13.8, s * 1.7, -5.0), (14.4, s * 0.5, -5.0)], R(7, 4)), np.array([1.3, 1.25, 1.1, 0.9, 0.7, 0.45, 0.15])[np.linspace(0, 6, R(7, 4)).round().astype(int)], ST, 6))
            q.add(put(turned([(-0.6, 1.5, IRON_), (0.9, 1.3, ST)], 8), (7.4, s * 2.4, 6.2), (0.45, s * 0.25, 0.86), (1, 0, 0)))
        q.add(ball((8.4, 0, -4.4), (3.4, 2.9, 2.0), IRON_, 10, 6)); return q
    def eyes():
        q = Part()
        for s in (-1, 1): E = np.array([7.8, s * 3.9, 1.5]); w = unit((0.74, s * 0.62, 0.25)); q.add(put(turned([(0.6, 3.6, LIVE(1.4)), (1.6, 3.1), (2.5, 1.6)], 10, cap0=False), E, w, (0, 0, 1)), ball(E + w * 2.3 + (0, s * 0.3, 1.9), (0.55, 0.9, 0.8), lit(1.0, 1.0, 1.0).but(bias=1.8), 6, 4))
        return q
    def feeler_():  # along x from its socket, bent once
        P_ = [(0, 0, 0), (3.4, 0, 1.2), (6.0, 0, 0.6), (8.8, 0, -1.8)]; return tube(smooth_path(P_, R(9, 4)), 0.62, DARK_, 5).add(ball((3.4, 0, 1.2), 1.0, ST, 7, 5))
    def tip(): return ball((9.2, 0, -2.2), 1.45, LIVE(0.6), 8, 5)
    def blade(L, W):  # a clear pane in a steel frame, a spar lit down it
        n = R(9, 4); U = np.linspace(0, 1, n); K = (0, 0.15, 0.45, 0.8, 1); lead = curve(K, (0.10, 0.24, 0.34, 0.30, 0.04)); back = curve(K, (-0.10, -0.24, -0.62, -0.58, -0.10)); F = lambda u, c: (L * u, W * (lead(u) * c + back(u) * (1 - c)), 0)
        pane = Mat(0.72, 0.92, 1.0, 0.9, alpha=0.36); q = surf(np.array([[F(u, c) for c in np.linspace(0, 1, 3 if fine() else 2)] for u in U]), pane, 0.14, pane, False, (L / 2, 0, -9), walls=''); q.paint(lambda c, m: m.mix(CYAN, 0.5 * (1 - ss(0, 0.6, c[0] / L))).but(alpha=round(0.36 + 0.24 * (1 - ss(0, 0.5, c[0] / L)), 2)))
        q.add(tube([F(u, 1) for u in U], 0.72 * np.interp(U, [0, 0.3, 1], [1.5, 1.05, 0.5]), on(ST, 0.8), 5), rod((-0.8, 0, 0), (2.8, W * 0.05, 0), (1.6, 0.9), IRON_, 7, 0.2, ST), tube([F(u, 0.62) for u in np.linspace(0.05, 0.93, R(6, 3))], 0.42, LIVE(1.0), 4))
        if fine(): q.add(tube([F(u, 0) for u in U[1:]], 0.34, on(ST, 0.6), 3), *[tube([F(a, c), F(a + 0.07, d)], 0.28, on(ST, 0.6), 3) for a, c, d in ((0.34, 1, 0.62), (0.62, 1, 0.62), (0.40, 0.62, 0.0), (0.64, 0.62, 0.0))])
        return q
    def leg_u(): return rod((0, 0, 0), (6.4, 0, 0), (1.15, 0.9), IRON_, 6).add(ball((0, 0, 0), 1.45, DARK_, 6, 4), side_([(1.4, 0.4), (2.2, 1.9), (5.2, 1.6), (6.0, 0.4)], 1.7, P, PS, 0.3))
    def leg_l(): return tube([(0, 0, 0), (3.0, 0, 0), (6.2, 0, 0), (7.6, 0, -0.5)], [0.85, 0.75, 0.5, 0.12], DARK_, 5).add(ball((0, 0, 0), 1.15, ST, 6, 4))
    return dict(belly=belly(), thorax=thorax(), core=core(), gun=gun(), head=head(), eyes=eyes(), feeler=feeler_(), tip=tip(), wing=blade(24, 15), hind=blade(17, 12.5), legU=leg_u(), legL=leg_l())


# --- The Bone Colossus ------------------------------------------------------------------------------------------------------
#
# The Skeleton Guard's bones (spirits.py, `soldier`) at a giant's size, more of them than one body had. Hips at (-8, 7, 22), shoulders at (0, 17, 52), its skull round (9, 0, 60).
# Pieces: `thigh` 11 and `shin` 10.4, `foot` its ankle 3.4 over the ground; `armU` 19, `armL` 20 to the wrist, `fist`; `pad` a shoulder's skull and `head` both round the eyes, `jaw` at its hinge.

def colossus():
    b = look('OssuBone', 0.3); b2 = look('OssuBone2', 0.25); dk = look('OssuBone3', 0.2); soul = look('OssuSoulHot'); iron = look('OssuIron', 0.55); rust = look('OssuRust', 0.25); rag = look('OssuCloth', 0.05); hot = shine(soul, 1.0, 1.6); wood = rgb(96, 74, 52, 0.3); steel = iron.mix(Mat(0.75, 0.78, 0.82), 0.45, gloss=0.85)
    lit_ = lambda *P: tube([p for p in P], np.interp(np.linspace(0, 1, len(P)), [0, 0.4, 1], [0.2, 0.5, 0.12]), hot, 4)
    def ridged(path, r, m, tip, n=8, steps=11):  # a horn, its ridges in its own skin
        k = R(steps, 5); u = np.linspace(0, 1, k); q = tube(smooth_path(path, k), r * np.maximum(0.05, 1 - u ** 1.6) * (1 + 0.13 * (np.arange(k) % 2) * (u < 0.75)), m, n, up=(1, 0, 0)); return q.paint(lambda c, w: w.mix(tip, ss(0.45, 1.0, abs(c[1]) / abs(path[-2][1]))))
    def fang(ps, r, m): return tube(ps, np.array([1.25, 0.9, 1.0, 0.55])[np.linspace(0, 3, len(ps)).round().astype(int)] * r, m, 5)  # a finger's bone
    def grin(s, up, n=7):  # a skull's teeth, `up` those of its upper jaw
        q = Part(); mm = on(b.mix(Mat(1, 0.98, 0.9), 0.3), 0.7)
        for i in range(n if fine() else 0): y = (i - (n - 1) / 2) * 5.2 / n; x = 5.75 - 0.10 * y * y; q.add(box((x, y, -4.2) if up else (x - 0.15, y, -5.55), (0.34, 1.9 / n, 0.75 if up else 0.55), mm, 0))
        return q.scale(s)
    def eyes_(s): return Part().add(*[ball((4.3 * s, 2.05 * s * y, 0.75 * s), (1.0 * s, 1.1 * s, 1.0 * s), shine(soul, 1.0, 1.7), 8, 4) for y in (-1, 1)])
    def vert(c, k, way=(-1, 0, 0.35), spike=6.0, wings=False):  # a vertebra: its drum, the spine it carries behind, its two wings
        c = np.asarray(c, float); w = unit(way); q = ball(c, (2.7 * k, 2.7 * k, 2.0 * k), b2, 7, 4); q.add(*[claw([c + (-0.6 * k, s * 1.6 * k, 0), c + (-1.8 * k, s * 4.4 * k, 0.9 * k)], 1.2 * k, b2, n=4, steps=2) for s in (-1, 1)] if wings and fine() else []); return q.add(claw([c - (0.8 * k, 0, 0), c + w * spike * 0.55 * k + (0, 0, 0.5 * k), c + w * spike * 1.25 * k], 1.9 * k, b, n=5, steps=4)) if spike else q
    def pelvis():
        q = ball((-8.4, 0, 23.0), (4.4, 5.0, 4.2), dk, 10, 6)
        for s in (-1, 1):
            q.add(plate([(s * 1.6, 27.6), (s * 7.4, 30.2), (s * 11.4, 28.4), (s * 11.0, 24.4), (s * 7.6, 20.6), (s * 3.0, 20.0)][::-s], 2.4, b, 0.7).warp(lambda x, y, z: (x - 8.8 + 0.055 * y * y - 0.3 * (z - 24), y, z)), ball((-8, s * 7.4, 22), (3.6, 3.2, 3.6), b2, 8, 5)); q.add(tube(smooth_path([(-3.4, s * 8.0, 23.0), (-1.4, s * 4.6, 19.4), (-1.6, 0, 18.6)], R(5, 3)), 1.6, b, 5))
        q.add(vert((-9.6, 0, 27.2), 1.0, (-1, 0, 0.1), 7, True)); q.add(hoop((-7.6, 0, 25.6), (0.10, 0, 1), 8.0, 1.0, iron.mix(rust, 0.4), 16, 4, 1.9, 11.4), put(turned([(-0.6, 3.6, iron), (0.8, 3.4, steel), (1.0, 2.4, rust), (1.6, 1.2, rust)], 10), (0.9, 0, 24.9), (1, 0, 0.1), (0, 1, 0)))
        return q
    def rags():  # what hangs off the belt before and behind, its weight how far down
        q = Part()
        for sx, x0, w0, l in ((1, 0.8, 5.6, 14.5), (-1, -15.4, 6.6, 12.0)):
            r, c = R(5, 3), R(7, 4); G = [[(x0 + sx * (1.6 * math.sin(2.0 * i / (r - 1)) + 0.8 * math.cos(2.6 * j)), y * (1 + 0.14 * i / (r - 1)), 25.0 - l * i / (r - 1) + (2.8 * abs(math.sin(j * 2.4 + sx)) if i == r - 1 else 0)) for j, y in enumerate(np.linspace(-w0, w0, c))] for i in range(r)]; q.add(surf(G, rag, 0.7, rag, False, np.array([-7.5, 0, 18.0]), wall=darker(rag, 0.3), walls='b'))
        return q.rig(lambda x, y, z: min(1.0, max(0.0, (25 - z) / 14)))
    def chest():
        q = Part()
        for i in range(5): q.add(vert((-8.6 + 1.7 * i, 0, 31.4 + 4.6 * i), 1.05, (-1, 0, 0.42), 7.6 - 0.4 * abs(i - 2)))
        q.add(vert((1.0, 0, 54.0), 0.9, (-1, 0, 0.9), 5), vert((3.4, 0, 57.0), 0.85, (-1, 0, 1), 0))
        for s in (-1, 1):
            for i in range(5):
                z = 51 - 4.4 * i; o = 14.6 - 1.1 * i; P = [(-4 - i, s * 1.0, z + 0.6), (-6.2 - i, s * o * 0.62, z + 1.8), (-1.4, s * o, z - 0.4), (7.4 - i, s * o * 0.84, z - 2.2), (12.2 - i, s * (2.0 if i < 3 else 5.4 + 0.6 * i), z - 3.2)]; k = R(9, 5)
                if i == 3 and s < 0: P = [P[0], P[1], P[2], (3.0, s * o * 0.97, z - 1.2)]; k = R(7, 4)  # (one snapped short)
                q.add(tube(smooth_path(P, k), np.interp(np.linspace(0, 1, k), [0, 0.5, 1], [1.5, 1.45, 0.95]), (b, b.mix(b2, 0.4))[i % 2], 5, up=(0, 0, 1), flat=0.85))
            q.add(tube(smooth_path([(11.4, s * 1.6, 51.6), (8.0, s * 8.6, 54.4), (1.0, s * 16.4, 53.0)], R(8, 4)), np.array([1.9, 1.5, 1.5, 1.7, 2.1])[np.linspace(0, 4, R(8, 4)).round().astype(int)], b, 6), ball((0, s * 17, 52), (4.0, 3.8, 4.0), b2, 9, 5))
            q.add(plate([(s * 4.4, 54.0), (s * 13.4, 53.6), (s * 14.6, 49.6), (s * 8.4, 38.0), (s * 5.6, 40.0)][::-s], 1.5, b2, 0.45).warp(lambda x, y, z: (x - 9.4 + 0.02 * y * y, y, z)))
        q.add(loft([(44.4, 11.0, 0.9, 1.4), (47.4, 11.8, 1.3, 2.6, 2.6), (51.2, 11.6, 1.4, 3.0, 2.6), (53.4, 10.8, 1.0, 2.0)], b2, 9), claw([(11.0, 0, 45.4), (10.8, 0, 42.6), (9.4, 0, 39.6)], 1.4, b2, n=6, steps=4))
        # what the dead left in its back: a sword to the hilt, a spear snapped off, arrows
        sw = turned([(-3.0, 0.2, steel), (0, 1.5, steel), (13.5, 1.7, steel)], 4, cap1=False).scale(1, 1, 0.32); sw.add(rod((13.0, -4.0, 0), (13.0, 4.0, 0), 0.95, rust, 6), rod((13.6, 0, 0), (18.6, 0, 0), 0.85, wood, 6), ball((19.2, 0, 0), 1.4, rust, 7, 5)); q.add(put(sw, (-5.4, 4.8, 43.0), (-0.62, 0.36, 0.70), (0.7, 0.2, 0.6)))
        q.add(rod((-3.0, -6.0, 41.0), (-16.6, -11.6, 58.0), 0.95, wood, 6), claw([(-16.4, -11.5, 57.8), (-17.4, -11.6, 59.6)], 0.95, lighter(wood, 0.3), n=5, steps=3), put(turned([(0, 1.3, iron), (2.4, 1.2, rust)], 6), (-8.6, -8.3, 48.0), (-0.605, -0.25, 0.756), (0, 1, 0)))
        for a, w in (((-4.0, 9.6, 47.0), (-0.75, 0.1, 0.62)), ((-6.2, -3.4, 36.0), (-0.86, -0.34, 0.36))) if fine() else (): a = np.array(a); w = unit(w); q.add(rod(a, a + w * 11, 0.42, wood, 5), *[put(side_([(7.8, 0.2), (8.6, 1.9), (11.4, 1.9), (10.8, 0.2)], 0.22, rag.mix(b, 0.5), None, 0), a, w, (math.cos(k) * 0.4, math.sin(k), 0.5)) for k in (0.4, 2.5, 4.6)])
        return q
    def soul_():
        q = ball((0, 0, 0), (5.4, 5.4, 5.9), shine(soul, 1.0, 0.0), 10, 6); q.add(ball((0, 0, 0), (8.0, 9.0, 9.0), on(look('OssuSoul').but(alpha=0.30, glow=True), 0.0), 10, 6), *[claw([(2.6 * math.cos(a), 2.6 * math.sin(a), 3.0), (3.6 * math.cos(a + 0.5), 3.6 * math.sin(a + 0.5), 7.6), (2.0 * math.cos(a + 1.1), 2.0 * math.sin(a + 1.1), 12.0)], 1.7, shine(soul, 0.75, 0.0), n=5, steps=5) for a in ang(3, 0.4)]); return q
    def head():
        sk = skull(b, None, None, 0, 1.76, 0.050, False, apart=True)[0].add(grin(1.76, True), eyes_(1.76))
        for s in (-1, 1): sk.add(ridged([(-1.0, s * 6.6, 5.6), (-2.6, s * 12.4, 6.6), (-2.6, s * 17.4, 10.4), (1.4, s * 20.6, 16.6), (6.4, s * 20.4, 20.6)], 3.1, dk, b), hoop((-1.6, s * 8.6, 5.9), (0.2, s * 1, 0.1), 3.1, 0.8, iron.mix(rust, 0.4), 9, 4, 1.7))
        sk.add(lit_((2.0, 1.8, 11.9), (0.4, 3.4, 11.5), (-0.6, 2.4, 12.0), (-3.4, 4.0, 11.1)), lit_((0.4, 3.4, 11.5), (0.6, 5.4, 10.4)), *[claw([(-5.0 - 2.4 * k, 0, 9.8 - 2.6 * k), (-8.6 - 2.6 * k, 0, 12.4 - 3.4 * k)], 1.5, b2, n=5, steps=4) for k in (0, 1)]); return sk
    def jaw():
        q = skull(b, None, None, 0, 1.76, 0.050, False, apart=True)[1].add(grin(1.76, False)).move(1.76, 0, 2.4 * 1.76); return q.add(*[claw([(9.0, s * 5.0, -3.4), (10.8, s * 6.4, -1.0), (10.4, s * 6.8, 3.2)], 1.3, b, n=6, steps=5) for s in (-1, 1)])
    def pad():  # an old skull worn on the shoulder, its jaw gone, a horn of bone out of its crown
        q = skull(b.mix(b2, 0.35), None, None, 0, 1.42, 0.032, False, apart=True)[0].add(grin(1.42, True, 5), eyes_(1.42)); q.add(claw([(-1.6, 2.4, 7.4), (-3.6, 6.4, 12.4), (-1.6, 9.6, 17.0)], 2.4, b2, n=6, steps=5), claw([(-5.0, 3.0, 5.0), (-9.4, 6.6, 8.4), (-10.4, 9.4, 12.0)], 1.9, b2, n=5, steps=4), hoop((-1.0, 0, -2.0), (0.1, 0, 1), 7.6, 0.9, iron.mix(rust, 0.4), 12, 4, 1.6, 7.0)); return q
    def thigh(): return bone((-0.4, 0, 0), (11.2, 0, 0), 2.5, b, 7)
    def shin():
        q = bone((-0.2, 0.7, 0), (10.6, 0.5, 0), 1.7, b2, 6).add(tube([(0.2, -1.6, -0.3), (5, -1.8, -0.3), (10.4, -1.3, 0)], 1.05, b, 5), ball((0, 0, 1.5), (2.7, 2.7, 2.3), b, 7, 4)); return q
    def foot():
        q = ball((-1.4, 0, 2.5), (3.4, 2.6, 2.4), b2, 8, 5); q.add(ball((2.0, 0, 2.0), (3.0, 3.2, 1.7), b, 7, 4)); q.add(*[tube(smooth_path([(2.6, 1.5 * j, 2.3), (6.4, 2.6 * j, 2.2), (9.0, 3.1 * j, 1.0)], R(4, 3)), np.array([1.25, 1.0, 1.35, 1.0])[np.linspace(0, 3, R(4, 3)).round().astype(int)], b, 5) for j in (-1, 0, 1)], *[claw([(8.6, 3.0 * j, 1.2), (10.4, 3.2 * j, 1.1), (11.8, 3.3 * j, 0.15)], 0.95, dk, n=4, steps=3) for j in (-1, 0, 1)]); return q
    def arm_u():
        q = bone((-0.6, 0, 0), (19.2, 0, 0), 2.7, b2, 7); q.add(*[hoop((x, 0, 0), (1, 0.1 * (x - 9), 0), 2.7, 0.55, rag, 8, 3, 1.8) for x in ((8.0, 10.6) if fine() else ())], tube(smooth_path([(4, 0, -2.0), (9.5, 0, -3.2), (15, 0, -2.1)], R(6, 3)), 1.1, b, 6)); return q
    def arm_l():  # two bones lashed together, a third along them, an iron cuff at the wrist; a blade of bone off the elbow
        q = bone((-0.4, 1.7, 0.2), (20.0, 1.4, 0.4), 2.0, b, 7).add(bone((-0.2, -1.8, 0), (20.0, -1.5, 0), 1.8, b2, 6)); q.add(claw([(1.4, 0, 0.8), (-3.2, 0, 1.6), (-8.4, 0, 0.2)], 2.3, b, n=6, steps=5), claw([(5.0, 2.6, 0.8), (8.0, 5.2, 1.4), (12.6, 6.4, 1.6)], 1.4, b2, n=5, steps=4))
        q.add(*[hoop((x, 0, 0.1), (1, 0, 0.14 * k), 2.6, 0.62, rag, 9, 3, 1.7, 4.3) for x, k in (((8.6, 1), (10.4, -1)) if fine() else ())])
        q.add(turned([(14.2, 3.4, iron), (14.6, 4.2, rust), (15.4, 4.0, iron), (17.8, 4.0, iron), (18.6, 4.2, rust), (19.0, 3.4, iron)], 12, cap0=False, cap1=False).scale(1, 1.12, 0.9), dots([(16.6, 4.4 * math.cos(a), 3.6 * math.sin(a)) for a in (0.35, 1.2, 1.95, 2.8)], steel, 0.95, [(0, math.cos(a), math.sin(a)) for a in (0.35, 1.2, 1.95, 2.8)])); return q
    def chain():  # broken links off the cuff, along x
        return Part().add(*[hoop((1.6 + 2.9 * i, 0, 0), (0, 1, 0) if i % 2 else (0, 0, 1), 1.45, 0.46, rust.mix(iron, 0.5), 7, 3, 1.0) for i in range(4 if fine() else 3)])
    def fist():  # shut: x along the forearm from the wrist, its back up
        q = ball((3.2, 0, 0.6), (4.4, 5.0, 3.8), b2, 9, 5)
        for i, y in enumerate((-4.5, -1.5, 1.5, 4.5)):
            k = 1 - 0.06 * abs(i - 1.4); q.add(fang([(2.0, y * 0.72, 2.0), (4.6 * k, y * 0.88, 2.9), (8.4 * k, y, 2.8), (9.6 * k, y, 1.6)], 1.75, b))
            q.add(fang([(9.2 * k, y, 2.2), (9.9 * k, y, 0.2), (9.4 * k, y, -2.8), (8.2 * k, y, -3.8)], 1.7, b2), fang([(9.0 * k, y, -3.2), (7.0, y * 0.97, -4.2), (4.6, y * 0.94, -3.6)], 1.45, b));
            q.add(claw([(8.0 * k, y, 3.4), (10.2 * k, y, 4.8), (12.0 * k, y * 1.04, 5.2)], 1.5, dk, n=5, steps=3))
        q.add(fang([(2.0, -5.0, -0.6), (4.2, -6.4, -1.4), (6.4, -6.9, -2.8), (7.2, -6.2, -3.6)], 1.7, b), fang([(6.4, -6.7, -3.0), (8.0, -4.8, -4.6), (8.8, -3.0, -5.0)], 1.5, b2)); return q
    def tail():  # 27 long
        q = Part(); n = 7
        for i in range(n): x = 1.4 + 3.7 * i; k = 1.05 - 0.09 * i; q.add(ball((x, 0, 0), (2.3 * k, 2.4 * k, 2.2 * k), (b, b2)[i % 2], 6, 4), claw([(x, 0, 0.8 * k), (x + 1.6, 0, 3.2 * k), (x + 3.4, 0, 4.6 * k)], 1.3 * k, b2, n=4, steps=2) if fine() else Part())
        return q.add(claw([(24.6, 0, 0), (28.4, 0, 0.2), (33.0, 0, 1.2)], 1.7, dk, n=5, steps=4), rod((0, 0, 0), (24, 0, 0), (1.3, 0.7), dk, 5))
    return dict(pelvis=pelvis(), rags=rags(), chest=chest(), soul=soul_(), head=head(), jaw=jaw(), pad=pad(), thigh=thigh(), shin=shin(), foot=foot(), armU=arm_u(), armL=arm_l(), chain=chain(), fist=fist(), tail=tail())


# --- A grave --------------------------------------------------------------------------------------------------------------------
#
# The headstone (18 half wide, 47 tall, its face at x 4): `plinth` as it stands, `slab` rising out of it, what's cut deep in it (`rune`) the light the pose gives it.

def headstone():
    st = look('LStone', 0.16); hi = look('LStoneHi', 0.2); low = darker(st, 0.32, gloss=0.08); st = st.mix(hi, 0.18); moss = Mat(0.20, 0.33, 0.19, 0.05); moss2 = Mat(0.30, 0.42, 0.20, 0.05); cut = look('LSocket'); g = np.random.RandomState(7)
    arch = lambda r, z0, n: [(r * math.cos(a), z0 + r * math.sin(a)) for a in np.linspace(0, pi, n)]
    def body(r, lo, n):  # its outline, a corner knocked off
        A = arch(r, 31, n); return [(-r, lo), (r, lo)] + [p for p in A if p[0] < r * 0.42 or p[1] < 31.5] if r > 15 else [(-r, lo), (r, lo)] + A
    def slab():
        n = R(17, 7); O = body(16, -2.0, n); k = 2 + sum(p[1] < 31.5 and p[0] > 0 for p in O[2:]); O[k:k] = [(15.4, 35.4), (12.2, 36.6), (11.6, 40.0), (8.6, 41.6)] if fine() else [(12.4, 36.6), (8.8, 41.4)]
        O = [(y * (1 + 0.012 * math.sin(3.1 * i)), z + 0.25 * math.cos(2.3 * i)) for i, (y, z) in enumerate(O)]; q = front(O, -3.8, 3.4, st, hi, 1.1)
        q.paint(lambda p, m: m.mix(low, 0.75 * (1 - ss(2, 17, p[2]))))
        # a raised border, a sunk panel inside it
        B = [(-12.6, 4.6)] + [p for p in arch(12.6, 31, R(13, 7))][::-1] + [(12.6, 4.6)]; B = [p for p in B if not (p[0] > 5.2 and p[1] > 35.0)]; q.add(tube([(3.6, y, z) for y, z in B], 1.15, hi, 4, up=(1, 0, 0)))
        # a skull carved at its head, a wing of bone each side of it
        sk = skull(hi.mix(Mat(0.7, 0.72, 0.66), 0.25), cut, None, 0, 0.66, 0.045, False, apart=True)[0]; q.add(sk.scale(0.7, 1, 1).move(3.6, 0, 38.6))
        for s_ in (-1, 1): q.add(*[tube([(3.7, s_ * 3.4, 38.6 - 1.3 * i), (4.2, s_ * (6.4 - 0.7 * i), 40.0 - 1.9 * i), (3.7, s_ * (9.6 - 1.5 * i) * (1 if s_ < 0 else 0.86), 38.4 - 2.4 * i)], [0.75, 0.85, 0.15], hi, 4, up=(1, 0, 0)) for i in range(3 if fine() else 1)])
        # its epitaph, worn to a few strokes; the crack down from the broken corner
        q.add(*[box((3.55, y, z), (0.12, w, 0.42), on(cut, 1.4), 0) for y, z, w in ((-7.6, 17.6, 2.6), (7.4, 17.6, 2.9), (-7.9, 14.8, 2.1), (7.8, 14.8, 2.3), (-7.5, 12.0, 2.8)) if fine()])
        # moss over one shoulder
        q.add(*[ball((0.4 + 0.8 * math.sin(3 * a), 16.0 * math.cos(a), 31 + 16.0 * math.sin(a)), (3.2 - 0.4 * j, 2.6, 1.5 + 0.4 * (j % 2)), (moss, moss2)[j % 2], 7, 4) for j, a in enumerate(np.linspace(2.05, 2.75, 4 if fine() else 2))], *[ball((3.7, -14.8 + 0.9 * j, 34.0 - 2.6 * j), (0.9, 1.5 - 0.2 * j, 1.9), moss, 6, 4) for j in range(3 if fine() else 0)])
        return q
    def rune():
        w = LIVE(2.0); q = tube([(3.7, 6 * math.cos(a), 27 + 6 * math.sin(a)) for a in ang(R(18, 9), 0)], 0.85, w, 4, closed=True, up=(1, 0, 0)); L = lambda P, r: tube([(3.7, y, z) for y, z in P], r, w, 4, up=(1, 0, 0))
        q.add(L([(0, 8.6), (0, 21.0), (0, 33.8)], [0.35, 0.95, 0.5]), L([(-8.6, 27), (0, 27), (8.6, 27)], [0.35, 0.95, 0.35]))
        return q.add(L([(9.4, 39.6), (7.6, 34.6), (9.2, 30.0), (8.0, 25.4)], [0.55, 0.45, 0.4, 0.1]), L([(11.6, 13.0), (9.0, 9.4), (10.4, 5.4)], [0.1, 0.4, 0.15])) if fine() else q
    def plinth():
        q = Part(); q.add(case((0, 0, 1.4), (7.0, 21.0, 2.2), low, st, 0.8, 1.2), case((0, 0, 4.2), (5.6, 18.4, 1.5), st, hi, 0.7, 1.0))
        q.add(*[rock((x, y, z), r, (st, low, hi)[i % 3], seed=i + 2, n=12, edge=hi) for i, (x, y, z, r) in enumerate(((6.6, 15.4, 1.0, (2.2, 2.8, 1.9)), (8.8, 11.0, 0.5, (1.5, 1.4, 1.2)), (6.0, -19.6, 0.8, (1.7, 1.9, 1.5))))])
        q.add(*[ball((5.6 + 0.9 * math.sin(2.7 * i), -14 + 4.2 * i, 5.0 - 0.6 * (i % 3)), (1.9 + 0.4 * (i % 2), 2.7, 1.2 + 0.4 * (i % 3)), (moss, moss2, moss)[i % 3], 7, 4) for i in range(7 if fine() else 3)])
        if fine(): q.add(*[tube([(6.8 + 0.4 * math.sin(i), y, 1.0), (7.6 + 0.5 * math.sin(2 * i), y + 0.5 * math.cos(3 * i), 3.6), (9.0 + 0.6 * math.sin(i * 1.7), y + 1.3 * math.cos(i * 2.1), 6.0 + 1.2 * math.sin(i))], [0.5, 0.36, 0.05], moss2, 3, up=(0, 1, 0)) for i, y in enumerate((-18.6, -17.4, -16.6, -3.0, -1.6, 6.8, 8.0, 17.6))])
        return q
    return dict(plinth=plinth(), slab=slab(), rune=rune())


def hands():
    """What claws its way out of a grave: the heaped `mound` round (0, 0), the light in its cracks (`veins`); a hand along x from its wrist, palm down: its arm and
    palm (`hand`), its `fingers` with the weight of their curl."""
    b = look('BoneCol', 0.3); b2 = darker(b, 0.25, gloss=0.2); soil = look('LSoil', 0.05); hi = look('LSoilHi', 0.05); g = np.random.RandomState(11)
    rim = lambda a: 1 + 0.07 * math.sin(3 * a + 1) + 0.05 * math.sin(5 * a)
    def top(x, y): a = math.atan2(y / 15.4, x / 9.4); u = math.hypot(x / 9.4, y / 15.4) / rim(a); return max(0.0, 5.4 * max(0, 1 - u * u) ** 0.62 * (1 + 0.10 * math.sin(0.9 * x + 1.3) * math.cos(0.7 * y)))
    def clod(x, y, z, r, m):
        k = 1 + 0.5 * g.rand(); q = ball((0, 0, 0), (r * k, r * (1.6 - 0.4 * k), r * 0.85), m, 7, 5); q.v = q.v * (1 + 0.11 * g.randn(len(q.v), 1)); return q.turn('z', 3 * g.rand()).move(x, y, z)
    def mound():
        r, c = R(6, 3), R(18, 9); q = surf([[(9.4 * u * rim(a) * math.cos(a), 15.4 * u * rim(a) * math.sin(a), top(9.4 * u * rim(a) * math.cos(a), 15.4 * u * rim(a) * math.sin(a))) for a in np.arange(c) * tau / c] for u in np.linspace(0.05, 1, r)], soil.mix(hi, 0.35), 0.3, None, True, np.array([0, 0, -30.0]), walls=''); q.paint(lambda p, m: m.mix(hi, 0.7 * ss(2.0, 5.2, p[2])))
        for i in range(14 if fine() else 7): a = tau * i / (14 if fine() else 7) + 0.25 * g.rand(); k = rim(a) * (0.84 + 0.14 * g.rand()); q.add(clod(9.4 * k * math.cos(a), 15.4 * k * math.sin(a), 0.8, 1.3 + 1.0 * g.rand(), hi if i % 2 else soil.mix(hi, 0.45)))
        for s in (-1, 1): q.add(*[clod(3.0 + 2.9 * math.cos(a), s * 7 + 3.1 * math.sin(a), top(3.0 + 2.9 * math.cos(a), s * 7 + 3.1 * math.sin(a)) + 0.3, 1.1 + 0.5 * g.rand(), hi.mix(Mat(0.3, 0.26, 0.2), 0.3)) for a in (ang(6, 0.4) if fine() else ang(3))])  # (thrown up round each hand)
        if fine(): q.add(bone((7.2, -1.8, 2.0), (9.6, 2.4, 0.9), 0.55, b2, 6), tube(smooth_path([(-5.6, -8.4, 2.0), (-5.0, -10.4, 5.6), (-3.4, -13.0, 5.2), (-2.2, -14.2, 1.6)], 6), [0.6, 0.6, 0.55, 0.5, 0.4, 0.2], b2, 5, up=(0, 1, 0)))
        return q
    def veins():
        q = Part()
        for P, r in (((( 4.4, -6.4), (6.4, -3.2), (4.6, -0.8), (5.8, 2.2), (4.2, 6.6)), 0.55), (((4.6, -0.8), (1.4, 0.4), (-1.2, -1.6)), 0.4), (((5.8, 2.2), (8.2, 3.6)), 0.35), (((2.6, -8.8), (3.2, -11.8)), 0.35), (((3.0, 8.8), (4.6, 11.6)), 0.35))[:5 if fine() else 1]: q.add(tube([(x, y, top(x, y) + 0.16) for x, y in P], np.linspace(r, r * 0.4, len(P)) if len(P) < 5 else [r * 0.4, r, r, r, r * 0.4], LIVE(1.0), 4))
        return q
    def hand():
        q = bone((-9.0, 0.8, 0), (0.2, 0.7, 0), 0.85, b2, 6); q.add(bone((-9.0, -0.9, 0), (0.2, -0.8, 0), 0.7, b, 6), ball((0.7, 0, 0), (1.4, 2.0, 1.1), b2, 8, 5), *[tube([(0.8, y * 0.55, 0.2), (2.6, y * 0.85, 0.6), (4.2, y * 1.05, 0.5)], [0.6, 0.5, 0.75], b, 5) for y in (-2.3, -0.8, 0.8, 2.3)]); return q
    def fingers():
        q = Part()
        for i, y in enumerate((-2.3, -0.8, 0.8, 2.3)):
            l = (0.88, 1.0, 1.0, 0.82)[i]; P = [np.array(a) for a in ((4.2, y * 1.05, 0.5), (6.9 * l + 0.4, y * 1.25, 1.0), (9.0 * l + 0.4, y * 1.34, 0.3), (11.0 * l + 0.4, y * 1.3, -1.6))]
            q.add(tube([P[0], (P[0] + P[1]) / 2, P[1]], [0.75, 0.52, 0.78], b, 5, up=(0, 1, 0)), tube([P[1], (P[1] + P[2]) / 2, P[2]], [0.72, 0.48, 0.70], b, 5, up=(0, 1, 0)), claw([P[2], (P[2] + P[3]) / 2 + (0.3, 0, 0.2), P[3]], 0.68, b2, n=5, steps=4))
        q.add(tube([(1.0, -1.8, -0.2), (3.0, -3.8, -0.6), (4.6, -4.6, -1.2)], [0.7, 0.52, 0.74], b, 5), claw([(4.6, -4.6, -1.2), (6.4, -4.8, -1.8), (7.6, -4.2, -3.0)], 0.68, b2, n=5, steps=4)); return q.rig(lambda x, y, z: ss(3.6, 10.0, x))
    return dict(mound=mound(), veins=veins(), hand=hand(), fingers=fingers())


PIECES = ('thigh', 'shin', 'foot', 'armU', 'armL', 'hand', 'mast', 'pad', 'gun', 'spin', 'belt', 'shield', 'vial', 'wing', 'hind', 'legU', 'legL', 'feeler', 'soul', 'fist', 'tail', 'chain', 'hand', 'fingers')
W = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=PIECES, **kw))
BOTS = dict(TankBot=W(bot(0)), MedicBot=W(bot(1)), AssaultBot=W(bot(2)), BumbleBot=W(bee), BoneColossus=W(colossus), Headstone=W(headstone), GraveHands=W(hands))

if __name__ == '__main__': main(BOTS)
