"""What is thrown and never held (weapons.py): it flies by itself (Game/Views/Models/ShotModels.cs). Frame: weapon_kit.py, its middle at 0 and
its point along x, one unit a px in the arena; the crane's wings carry a weight, 0 at the body and 1 at the tip, to beat by."""
from weapon_kit import *
from weapon_elementalist import ROCKM, ROCKDK, AMBER
from mathutils import Vector

UP = (0, 0, 1); OLIVE = hx(0x5c6b38, 0.35); OLIVEDK = hx(0x3c4726, 0.3); OLIVELT = hx(0x7d8f4e, 0.35); NOSE = hx(0xd2472e, 0.5)
GLASS = hx(0x4f9a43, 1.0); GLASSDK = hx(0x2f6a2d, 0.9); LABEL = hx(0xe9dfc3, 0.1); LABELR = hx(0xb8402e, 0.15); RAG = hx(0xd9cdb0, 0.08); RAGDK = hx(0x7d6a4c, 0.08); FIRE = lit(1.0, 0.62, 0.18); FIREHOT = lit(1.0, 0.92, 0.62)
NEEDLE = hx(0xb9c4d6, 1.0); THREAD = hx(0xc02c34, 0.2); THREADDK = hx(0x7a1820, 0.2); VENOM = lit(0.72, 1.0, 0.36); JACK = hx(0xaab4c8, 1.0); JACKDK = hx(0x5d687e, 0.9); ROSE = lit(1.0, 0.45, 0.62)
CRANE = hx(0xf3ecdc, 0.08); CRANELT = hx(0xffffff, 0.08); CRANEDK = hx(0xcfc3dd, 0.08); SEALR = hx(0xc93030, 0.1)


def stone_spear():
    """An earth spear, 46 long: a rough six-sided point on a broken root, amber glowing in its cracks."""
    n = 6; st = [(-19.5, 0.62), (-13.0, 0.80), (-4.0, 0.88), (4.6, 1.0), (12.0, 0.70), (18.0, 0.34), (23.0, 0.02)]; rows = []
    for i, (x, k) in enumerate(st):
        j = lambda a, s: 1 + (0.0 if k < 0.05 else 0.13) * math.sin(i * 2.3 + a * 1.9 + s)
        rows.append(np.array([(x + (0 if k < 0.05 else 1.1 * math.sin(a * 2.1 + i)), 5.6 * k * j(a, 0) * math.cos(b), 4.4 * k * j(a, 2) * math.sin(b)) for a, b in enumerate(ang(n) + 0.26)]))
    q = solid_out(skin(rows, ROCKM)); lt = hx(0xb3a798, 0.15)
    for i in range((len(st) - 1) * n): q.m[i] = ROCKM.mix(lt, 0.55).mix(ROCKDK, 0.35) if (i + i // n) % 3 == 1 else ROCKM.mix(ROCKDK, (0.35, 0.0, 0.7)[(i + i // n) % 3])
    q.add(rock((-18.5, 0.6, 0.2), (4.6, 5.0, 4.0), ROCKDK, 5, 14), rock((-21.5, -2.2, 1.0), (2.6, 2.4, 2.0), ROCKM, 8, 10), rock((-21.0, 2.8, -0.8), (2.2, 2.0, 1.8), ROCKDK, 3, 10)); t = q.tree()
    for pts in ([(15, 0.2), (8, -0.5), (2.5, 0.6), (-5, -0.4), (-12.5, 0.5)], [(2.5, 0.6), (0.5, 2.6)], [(-5, -0.4), (-7.5, -2.6)]):
        for s in (-1, 1):
            at = [t.ray_cast(Vector((x, y, s * 20.0)), Vector((0, 0, -s)))[0] for x, y in pts]; q.add(tube([np.array(p[:]) for p in at if p is not None], 0.5, on(AMBER, 0.8), 4))
    return q


def grenade():
    """The Grenade Launcher's round: brass case, olive body with a driving band, red nose."""
    q = turned([(-6.0, 0.05, BRASSDK), (-6.0, 2.7), (-5.4, 3.4, BRASS), (-3.0, 3.4), (-2.9, 3.0, OLIVEDK), (-2.4, 3.0, OLIVE), (0.6, 3.15), (0.7, 3.45, BRASS), (1.5, 3.45), (1.6, 3.1, OLIVE), (2.8, 3.0), (2.9, 2.9, NOSE), (4.2, 2.6), (5.4, 1.8), (6.1, 0.7), (6.2, 0.05)], 16)
    return q.add(*[tube([(-2.2, 3.12 * math.cos(a), 3.12 * math.sin(a)), (0.4, 3.24 * math.cos(a), 3.24 * math.sin(a))], 0.24, on(OLIVELT, 0.5), 4) for a in ang(4) + 0.4]) if fine() else q


def senbon():
    """A throwing needle, 19 long: steel, red thread round its tail, its point wet with venom."""
    q = turned([(-8.6, 0.05, NEEDLE), (-8.2, 0.5), (-1.0, 0.62), (6.0, 0.5), (9.4, 0.16), (10.5, 0.03)], 7); p = []
    for i in range(R(5, 2)): x = -7.4 + 3.6 * i / R(5, 2); p += [(x, 0.72, THREADDK), (x + 0.12, 0.98, THREAD), (x + 3.2 / R(5, 2), 0.98)]
    q.add(turned(p + [(-3.7, 0.6)], 8), streamer([(-7.0, 0.3, 0.2), (-9.4, 1.3, -0.6), (-12.2, 0.5, -1.6)], 0.9, THREAD, 5, 0.3), ball((9.0, 0, 0), (1.7, 0.72, 0.72), VENOM, 8, 6)); return q


def caltrop():
    """A caltrop: four ground spikes, one always up, a rose glint at its heart."""
    q = ball((0, 0, 0), 1.35, JACKDK, 9, 7); tip = [(0, 0, 1)] + [(math.cos(a) * 0.943, math.sin(a) * 0.943, -0.333) for a in ang(3)]
    for d in tip: d = np.array(d); q.add(tube([d * 0.6, d * 3.2, d * 5.8], [1.05, 0.7, 0.04], JACK, 6))
    return q.add(cabochon((0.55, 0.0, 1.0), unit((0.6, 0, 1)), 0.62, ROSE, JACKDK, 0.8))


def paper_crane():
    """A folded crane, beak ahead: the body's two folds, neck, tail, and the wings (weight 1 at their tips)."""
    q = Part()
    def tri(p, m):
        a = len(q.v); n = np.cross(np.subtract(p[1], p[0]), np.subtract(p[2], p[0])); n = n / np.linalg.norm(n) * 0.14; r = Part(); r.v = np.array([np.add(c, n) for c in p] + [np.subtract(c, n) for c in p]); r.f = [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]; r.m = [m] * 5; q.add(solid_out(r))
    back, belly = (-0.6, 0, 1.9), (-0.4, 0, -2.6)
    for s in (-1, 1):
        side_ = (0.0, s * 2.1, -0.2); tri([(5.4, 0, 0.5), side_, back], CRANELT if s > 0 else CRANEDK); tri([(5.4, 0, 0.5), belly, side_], CRANE); tri([(-6.4, 0, 0.4), back, side_], CRANE); tri([(-6.4, 0, 0.4), side_, belly], CRANEDK)
        tri([(4.4, s * 0.55, -0.4), (5.2, s * 0.5, 1.0), (10.4, 0, 5.4)], CRANELT if s > 0 else CRANE); tri([(-5.4, s * 0.5, -0.5), (-5.6, s * 0.45, 0.9), (-12.2, 0, 4.2)], CRANE if s > 0 else CRANEDK)
        tri([(3.6, s * 0.6, 1.3), (-3.8, s * 0.6, 1.3), (-1.4, s * 7.6, 2.5)], CRANELT); tri([(3.6, s * 0.6, 1.3), (-1.4, s * 7.6, 2.5), (0.6, s * 13.6, 2.7)], CRANE); tri([(-3.8, s * 0.6, 1.3), (0.6, s * 13.6, 2.7), (-1.4, s * 7.6, 2.5)], CRANEDK)
    tri([(10.4, 0, 5.4), (9.6, 0.3, 4.4), (13.2, 0, 3.4)], SEALR)
    q.add(cabochon((-0.3, 0, 2.1), UP, 1.15, SEALR, SEALR, 0.4)); return q, lambda x, y, z: min(1.0, max(0.0, (abs(y) - 2.2) / 11.4))


def bottle_bomb():
    """A Rioter's bottle: green glass, a torn label, a burning rag stuffed in its neck."""
    q = turned([(-8.6, 0.05, GLASSDK), (-8.6, 3.0), (-7.9, 3.7, GLASS), (1.0, 3.7), (3.4, 2.7), (4.6, 1.5), (7.6, 1.35), (7.7, 1.75, GLASSDK), (8.8, 1.7), (8.9, 0.9)], 14, cap1=False)
    q.add(turned([(-5.8, 3.72, LABELR), (-5.2, 3.86), (-5.1, 3.86, LABEL), (-1.4, 3.86), (-1.3, 3.86, LABELR), (-0.8, 3.86), (-0.2, 3.72)], 14, cap0=False, cap1=False), tube([(-6.6, 1.7, 3.2), (0.2, 1.7, 3.2)], [0.2, 0.34], on(EDGE, 0.7), 4))
    q.add(tube([(7.0, 0, 0), (9.6, 0.2, 0.3), (11.2, 1.0, 0.1), (12.6, 0.4, -0.9)], [1.0, 1.35, 1.0, 0.5], RAG, 7), tube([(9.0, 0, 0.4), (10.2, -1.4, 0.2), (11.4, -2.0, -0.9)], [0.9, 0.7, 0.3], RAGDK, 6)); return q


def bottle_flame():
    q = Part()
    for i, (y, z, l, r) in enumerate(((0, 0, 9.0, 2.1), (1.5, 0.7, 6.2, 1.4), (-1.4, -0.4, 6.8, 1.5))): q.add(claw([(10.4, y * 0.5, z * 0.5), (12.4, y, z), (10.6 + l * 0.7, y * 1.5, z * 1.4), (10.6 + l, y * 0.8, z * 2.0)], r, FIRE, n=6, steps=5))
    return q.add(claw([(10.6, 0, 0), (12.6, 0.2, 0.1), (15.6, 0, 0.3)], 1.3, FIREHOT, n=6, steps=4))


JADE = lit(0.25, 1.0, 0.5); JADEHOT = lit(0.85, 1.0, 0.9)


def rev_magnum():
    """The Revolver's round, 24 long: a gilt jacket on a brass base, a glowing groove round it, its nose a drop of green light."""
    q = turned([(-11.0, 0.05, BRASSDK), (-11.0, 3.4), (-10.2, 4.2, GILT), (-7.0, 4.2), (-6.8, 3.7, JADE), (-5.2, 3.7), (-5.0, 4.3, GILT), (1.0, 4.3), (1.2, 4.6, BRASSDK), (2.2, 4.6), (2.4, 4.1, GILT), (6.0, 3.3), (8.2, 2.5, JADE), (10.6, 1.5, JADEHOT), (12.4, 0.6), (13.0, 0.03)], 16)
    return q.add(*[tube([(-4.4, 4.2 * math.cos(a), 4.2 * math.sin(a)), (-1.8, 4.3 * math.cos(a + 0.4), 4.3 * math.sin(a + 0.4)), (0.8, 4.2 * math.cos(a + 0.8), 4.2 * math.sin(a + 0.8))], 0.42, on(JADE, 0.6), 4) for a in ang(5)]) if fine() else q


def parts(): return dict(RevMagnum=rev_magnum(), StoneSpear=stone_spear(), Grenade=grenade(), Senbon=senbon(), Caltrop=caltrop(), PaperCrane=paper_crane(), Bottle=bottle_bomb(), BottleFlame=bottle_flame())
