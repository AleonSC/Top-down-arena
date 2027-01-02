"""The robot dog of Rescue Hounds in Blender (the Healer Soldier's: Docs/RescueHounds.md): `Tools/Blender/build.sh rescue_hound` writes
Assets/Resources/Models/RescueHound.bytes; posed by Game/Views/Models/RescueHoundsLook.cs. QUICK=1: only the finest level.

Groups of RescueHound: body, neckF, head, jaw stand as modelled (x ahead, z up, the ground at 0); foreU foreL hindU hindL paw tail needle are pieces (ability_kit.py)."""
from ability_kit import *
from engines import rect, ngon, stack, prism, case, side_, front, rod, put, cross, CHROME

PIECES = ('foreU', 'foreL', 'hindU', 'hindL', 'paw', 'tail', 'needle')
WHITE_ = Mat(0.90, 0.92, 0.93, 0.7); EDGE = Mat(1.0, 1.0, 1.0, 0.9); GREY = Mat(0.55, 0.60, 0.64, 0.8); IRON_ = Mat(0.20, 0.22, 0.26, 0.7); DEEP = Mat(0.09, 0.10, 0.12, 0.5); STEEL = Mat(0.72, 0.76, 0.82, 1.0)
GREEN = Mat(0.10, 0.62, 0.36, 0.5); GREENHI = Mat(0.36, 0.86, 0.58, 0.6); GLOW = lit(0.42, 1.0, 0.66, bias=0.8); CORE = lit(0.86, 1.0, 0.92, bias=1.3); OLIVE = Mat(0.33, 0.37, 0.24, 0.3); OLIVEHI = Mat(0.50, 0.55, 0.37, 0.4)


def both(f): return f(1).add(f(-1))


def ram(a, b, r):
    a, b = np.asarray(a, float), np.asarray(b, float); c = a + (b - a) * 0.5; return rod(a, c, r, IRON_, 7).add(rod(c, b, r * 0.55, CHROME, 6))


def hound():
    def body():
        # the frame: a deep chest, a waist you could close your hands on, hips
        b = Trunk([(12.5, 0, 17.6), (8, 0, 17.2), (2, 0, 17.6), (-4, 0, 18.4), (-9, 0, 17.8), (-13.5, 0, 17.2)], (2.4, 5.2, 4.2, 2.8, 4.2, 2.0), (3.0, 6.0, 4.8, 3.0, 4.2, 2.2)); q = b.body(IRON_, 14, 11)
        if fine(): q.add(*[hoop((x, 0, 18.2), (1, 0, 0), 3.5, 0.6, DEEP, 16, 4) for x in (-2.0, -4.0, -6.0)])
        # plate: breast, shoulders, hips, a spine of overlapping scales
        q.add(front([(-3.6, 21.0), (-4.6, 16.0), (-1.6, 10.6), (1.6, 10.6), (4.6, 16.0), (3.6, 21.0)], 9.4, 13.8, WHITE_, EDGE, 0.8, True), front(cross(2.3, 0.85), 13.6, 14.2, GLOW, None, 0).move(0, 0, 16.8))
        q.add(both(lambda s: side_([(11.6, 21.6), (12.4, 16.4), (9.0, 12.2), (4.6, 12.0), (2.2, 15.4), (2.6, 21.4), (6.6, 23.4)], 2.0, WHITE_, EDGE, 0.6, s * 5.7)), both(lambda s: side_([(10.4, 18.0), (10.0, 15.2), (8.6, 13.6), (5.8, 13.4), (5.2, 14.4), (8.4, 14.8), (9.4, 18.2)], 1.0, GREEN, GREENHI, 0.2, s * 6.5)))
        q.add(both(lambda s: side_([(-5.8, 21.0), (-5.2, 16.6), (-8.0, 13.0), (-12.2, 13.4), (-14.6, 17.0), (-13.4, 21.2), (-9.6, 22.4)], 2.0, WHITE_, EDGE, 0.6, s * 4.7)), both(lambda s: side_([(-12.0, 19.8), (-13.2, 17.2), (-11.8, 14.8), (-10.8, 14.8), (-11.8, 17.2), (-10.8, 19.8)], 1.0, GREEN, GREENHI, 0.2, s * 5.5)))
        for i, x in enumerate((9.6, 5.4) if fine() else (7.5,)): q.add(side_([(x + 3.0, 21.6), (x + 1.4, 24.0), (x - 2.8, 24.4), (x - 2.2, 21.8)], 5.6 - 0.6 * i, WHITE_, EDGE, 0.5))
        for x in ((-8.6, -11.8) if fine() else (-10,)): q.add(side_([(x + 2.2, 20.6), (x + 1.0, 22.8), (x - 2.2, 22.8), (x - 1.8, 20.4)], 5.0, WHITE_, EDGE, 0.5))
        # the medic's pack: olive saddlebags with a white panel and a lit cross, two lit canisters on top under a roll bar
        for s in (-1, 1):
            q.add(case((-1.6, s * 7.0, 17.0), (4.7, 2.3, 4.2), OLIVE, OLIVEHI, 0.7), case((-1.6, s * 7.4, 20.6), (5.0, 2.5, 1.2), OLIVE, OLIVEHI, 0.5), case((-1.6, s * 9.2, 16.4), (3.2, 0.5, 3.0), WHITE_, EDGE, 0.3))
            c = front(cross(2.3, 0.82), 0, 0.5, GLOW, None, 0); q.add(c.turn('z', s * pi / 2).move(-1.6, s * 9.6, 16.4))
            if fine(): q.add(*[case((x, s * 9.1, 20.2), (0.7, 0.5, 1.5), STEEL, CHROME, 0.2) for x in (-4.4, 1.2)])
            q.add(rod((-6.2, s * 2.5, 24.6), (3.2, s * 2.5, 24.6), 2.1, GLOW, 10), rod((-6.9, s * 2.5, 24.6), (-5.4, s * 2.5, 24.6), 2.5, IRON_, 10, 0.3, STEEL), rod((2.2, s * 2.5, 24.6), (3.9, s * 2.5, 24.6), 2.5, IRON_, 10, 0.3, STEEL))
            if fine(): q.add(hoop((-1.6, s * 2.5, 24.6), (1, 0, 0), 2.35, 0.45, STEEL, 14, 4))
        q.add(case((-1.6, 0, 22.3), (5.2, 4.8, 0.8), OLIVE, OLIVEHI, 0.4), tube(smooth_path([(-5.6, 0, 22.6), (-5.8, 0, 28.2), (-1.6, 0, 29.2), (2.6, 0, 28.2), (2.4, 0, 22.6)], 10), 0.75, STEEL, 6, up=(0, 1, 0)))
        return q

    def neck():
        q = tube(smooth_path([(6.5, 0, 19.0), (10.5, 0, 23.0), (14.5, 0, 26.4)], 7), [4.3, 4.0, 3.8, 3.5, 3.3, 3.1, 2.9], IRON_, 12)
        if fine(): q.add(*[hoop((6.9 + 1.9 * i, 0, 19.6 + 1.75 * i), (0.74, 0, 0.67), 4.3 - 0.28 * i, 0.55, DEEP, 16, 4) for i in range(4)])
        q.add(side_([(5.4, 23.0), (9.4, 27.8), (12.6, 29.4), (11.0, 25.6), (8.0, 21.8)], 4.6, WHITE_, EDGE, 0.6)); q.add(both(lambda s: ram((7.0, s * 3.9, 18.4), (13.2, s * 3.1, 23.6), 0.85)))
        q.add(hoop((9.9, 0, 22.5), (0.74, 0, 0.67), 4.35, 1.0, GREEN, 18, 5))
        return q

    def head():
        # a wedge: a broad skull, heavy cheeks, a blunt muzzle
        q = side_([(10.6, 25.4), (10.8, 30.4), (13.4, 33.0), (17.6, 32.6), (20.6, 29.8), (20.6, 25.0), (14.0, 23.8)], 7.4, IRON_, GREY, 0.8); q.add(side_([(19.0, 25.6), (19.0, 29.4), (26.0, 28.2), (27.6, 26.6), (27.4, 25.2)], 4.6, IRON_, GREY, 0.6))
        q.add(side_([(11.0, 30.4), (13.4, 34.0), (18.0, 33.4), (21.4, 30.2), (20.0, 30.0), (17.2, 31.4), (13.8, 31.4)], 6.8, WHITE_, EDGE, 0.6), side_([(19.6, 28.6), (20.6, 30.8), (26.4, 29.0), (28.4, 27.2), (27.6, 26.8)], 3.9, WHITE_, EDGE, 0.5))
        for s in (-1, 1):
            q.add(side_([(10.8, 24.8), (11.0, 29.0), (14.6, 29.4), (18.6, 27.0), (19.6, 24.8), (15.0, 23.4)], 1.6, WHITE_, EDGE, 0.5, s * 4.2), side_([(20.2, 25.4), (20.2, 27.6), (26.0, 27.0), (26.8, 25.4)], 0.9, WHITE_, EDGE, 0.25, s * 2.7))
            # an eye: a slash of light under the brow
            q.add(side_([(15.0, 29.6), (15.4, 31.4), (21.6, 29.8), (20.6, 28.2)], 1.0, DEEP, None, 0, s * 3.75), side_([(16.0, 30.0), (16.2, 31.0), (21.0, 29.6), (20.2, 28.9)], 1.0, GLOW, None, 0, s * 4.1), side_([(18.6, 29.5), (18.7, 30.2), (20.8, 29.5), (20.3, 29.1)], 1.0, CORE, None, 0, s * 4.25))
            # ears: swept blades, lit on their inner edge
            e = side_([(15.4, 0.0), (11.8, 0.0), (6.4, 9.4), (8.6, 9.0), (13.4, 4.6)], 1.2, WHITE_, EDGE, 0.35); e.add(side_([(14.2, 0.4), (12.9, 0.4), (8.2, 7.6), (9.6, 6.8)], 1.5, GREEN, GREENHI, 0)); q.add(e.turn('x', -s * 0.30).move(0, s * 3.1, 32.0))
            q.add(put(turned([(-0.5, 1.8, IRON_), (0.9, 1.8, GREEN), (1.3, 1.2)], 10), (12.8, s * 4.9, 26.8), (0, s, 0), (0, 0, 1)))
            if fine(): q.add(claw([(26.0, s * 1.8, 25.6), (26.3, s * 1.95, 24.0), (26.0, s * 1.9, 22.4)], 0.62, STEEL, n=5, steps=4), teeth([(24.6, s * 2.1, 25.5), (20.6, s * 2.4, 25.4)], 1.3, STEEL, 4, 0.4, (0, 0, -1)))
        q.add(case((27.9, 0, 27.0), (0.7, 1.3, 0.9), DEEP, IRON_, 0.3), put(front(cross(1.7, 0.6), 0, 0.5, GLOW, None, 0), (15.9, 0, 33.6), (-0.1, 0, 1), (-1, 0, -0.1)))
        return q

    def jaw():
        q = side_([(14.2, 24.6), (15.0, 22.4), (20.0, 21.4), (26.2, 22.4), (26.6, 24.0), (20.0, 24.0)], 3.9, IRON_, GREY, 0.5); q.add(side_([(18.6, 22.8), (20.4, 20.8), (26.8, 21.8), (27.2, 23.4), (22.0, 23.2)], 4.5, WHITE_, EDGE, 0.5), rod((14.6, -4.2, 24.6), (14.6, 4.2, 24.6), 1.1, STEEL, 8))
        if fine():
            for s in (-1, 1): q.add(claw([(25.2, s * 1.5, 23.8), (25.5, s * 1.7, 25.2), (25.2, s * 1.6, 26.4)], 0.55, STEEL, n=5, steps=4), teeth([(23.8, s * 1.6, 23.8), (19.6, s * 1.8, 23.8)], 1.2, STEEL, 4, 0.38))
        return q

    def upper(l, big):
        q = side_([(-1.8, -1.5 * big), (-1.6, 1.6 * big), (l * 0.5, 1.5), (l + 0.4, 1.1), (l + 0.4, -1.1), (l * 0.45, -1.6)], 2.6, IRON_, GREY, 0.4); q.add(rod((0, -1.9, 0), (0, 1.9, 0), 2.0, GREEN, 12, 0.3, GREENHI), side_([(-1.2, -2.6 * big), (1.0, 2.0 * big), (l * 0.62, 2.0), (l * 0.8, 0.2), (l * 0.5, -2.2)], 1.5, WHITE_, EDGE, 0.4, 1.5))
        return q.add(ram((1.2, -0.7, -1.9), (l * 0.95, -0.7, -1.3), 0.65))

    def fore_lower():
        q = rod((0, -1.7, 0), (0, 1.7, 0), 1.6, IRON_, 10, 0.3, STEEL); q.add(side_([(-0.4, -1.1), (-0.4, 1.1), (4.0, 0.9), (7.8, 0.8), (7.8, -0.8), (4.0, -1.2)], 1.9, IRON_, GREY, 0.3), side_([(0.9, -1.9), (1.2, 0.3), (6.4, 0.2), (7.0, -1.1), (4.0, -2.0)], 2.7, WHITE_, EDGE, 0.4)); return q.add(rod((7.6, -1.3, 0), (7.6, 1.3, 0), 1.15, STEEL, 8))

    def hind_lower():
        q = rod((0, -1.7, 0), (0, 1.7, 0), 1.7, IRON_, 10, 0.3, STEEL); q.add(side_([(-0.5, -0.9), (-0.5, 1.2), (2.4, 0.2), (4.6, -1.0), (8.4, 0.8), (8.4, -0.9), (5.0, -3.1), (2.2, -2.0)], 1.9, IRON_, GREY, 0.3), side_([(3.0, -3.4), (4.2, -0.6), (7.6, 0.8), (8.0, -0.6), (5.4, -3.4)], 2.7, WHITE_, EDGE, 0.4)); return q.add(rod((8.2, -1.3, 0), (8.2, 1.3, 0), 1.15, STEEL, 8))

    def foot():
        q = side_([(-2.0, 0.0), (-2.0, 1.6), (-0.4, 2.6), (1.8, 2.3), (3.2, 1.2), (3.2, 0.0)], 3.2, IRON_, GREY, 0.4); q.add(side_([(-1.0, 1.4), (-0.2, 3.0), (1.8, 2.8), (3.4, 1.4)], 2.7, WHITE_, EDGE, 0.3)); return q.add(*[claw([(2.6, y, 1.1), (4.2, y, 1.0), (5.3, y, 0.05)], 0.62, STEEL, n=5, steps=4) for y in (-1.2, 0, 1.2)])

    def tail():
        q = tube([(0, 0, 0), (5, 0, 0), (10, 0, 0), (16, 0, 0)], [1.3, 1.0, 0.8, 0.6], IRON_, 7); q.add(*[hoop((x, 0, 0), (1, 0, 0), 1.35 - 0.05 * x, 0.4, STEEL, 10, 4) for x in ((1.5, 4, 6.5, 9, 11.5) if fine() else (4,))]); return q.add(ball((17.0, 0, 0), 1.7, GLOW, 10, 6))

    def needle():  # the injector that comes out over its shoulder: x along it, from its mount
        q = rod((0, 0, 0), (7, 0, 0), 1.7, GLOW, 10); q.add(rod((-1.4, 0, 0), (0.6, 0, 0), 2.1, IRON_, 10, 0.3, STEEL), rod((6.4, 0, 0), (8.2, 0, 0), 2.1, IRON_, 10, 0.3, STEEL), rod((8, 0, 0), (13, 0, 0), (0.55, 0.12), CHROME, 6)); return q
    return dict(body=body(), neckF=neck(), head=head(), jaw=jaw(), tail=tail(), foreU=upper(7.4, 1.0), foreL=fore_lower(), hindU=upper(7.8, 1.35), hindL=hind_lower(), paw=foot(), needle=needle())


if __name__ == '__main__': main(dict(RescueHound=lambda o, n: write_model(o, n, hound, PIECES)))
