"""Lightning Rod's copper rods (Docs/LightningRodRework.md).
`Tools/Blender/build.sh thunderrod` writes Assets/Resources/Models/ThunderRod.bytes; stood up and lit by Game/Views/Models/Thunderhead.cs.

Groups: rod (78 tall, its point at 0, along z), orb (the light in its crown, round 0)"""
from stones import *
from weapon_kit import turned

PIECES = ('rod', 'orb')
IRON = rgb(0.20, 0.23, 0.31, 0.75); IRONHI = rgb(0.42, 0.47, 0.58, 0.95); COPPER = rgb(0.86, 0.45, 0.20, 0.95); COPPERDK = rgb(0.46, 0.20, 0.09, 0.8); GLASS = rgb(0.25, 0.68, 0.74, 0.95); GLASSDK = rgb(0.07, 0.30, 0.38, 0.9)


def thunder_rod():
    up = lambda prof, n=12: turned(prof, n).turn('y', -pi / 2)  # (turned on z)
    q = up([(0, 0.15, IRONHI), (7, 1.9, IRON), (9, 2.3, COPPER), (11, 2.3, IRON), (12, 1.7), (52, 1.25, COPPER), (53.5, 2.5, COPPERDK), (55.5, 2.5, IRON), (57, 1.5), (60, 1.2)])
    for z, r in ((20, 4.9), (25.5, 4.4), (31, 3.9)):  # glass bells, one over another
        q.add(up([(z - 2.4, r * 0.95, GLASSDK), (z - 1.7, r, GLASS), (z + 0.4, r * 0.62, GLASS), (z + 1.9, r * 0.42, GLASSDK), (z + 2.5, r * 0.34)], 15))
        if fine(): q.add(hoop((0, 0, z - 2.0), (0, 0, 1), r * 1.0, 0.42, on(COPPER, 0.8), 18, 4))
    n = R(70, 24); u = np.linspace(0, 1, n); a = u * tau * 6.5; r = 2.9 - 0.9 * u; q.add(tube(np.stack([r * np.cos(a), r * np.sin(a), 35 + 16.5 * u], 1), 0.62, COPPER, 5, up=(0, 0, 1)))
    for k in range(3):  # the crown: three hooked tines of copper round a light
        t = k * tau / 3; c, s = math.cos(t), math.sin(t); P = lambda x, z, w=0: (x * c - w * s, x * s + w * c, z)
        q.add(claw([P(1.0, 56), P(6.4, 58.5), P(7.6, 65), P(4.4, 72)], 1.35, COPPER, n=7, steps=10), claw([P(5.6, 58.2), P(9.6, 57.4), P(12.6, 60.6)], 0.9, COPPERDK.mix(COPPER, 0.5), n=6, steps=6))
    q.add(up([(58, 0.9, IRONHI), (70, 0.6), (78, 0.05)], 7))
    for k in range(4): t = k * tau / 4 + 0.4; q.add(claw([(1.4 * math.cos(t), 1.4 * math.sin(t), 13), (4.6 * math.cos(t), 4.6 * math.sin(t), 11.5), (5.8 * math.cos(t), 5.8 * math.sin(t), 7.5)], 0.9, IRONHI, n=6, steps=6))
    o = ball((0, 0, 0), 3.0, lit(0.62, 0.86, 1.0, bias=1.0), 12, 8).add(ball((0, 0, 0), 1.9, lit(0.97, 1.0, 1.0, bias=2.4), 10, 6)); return dict(rod=q, orb=o)


if __name__ == '__main__': main(dict(ThunderRod=lambda out, name: write_model(out, name, thunder_rod, free=PIECES)))
