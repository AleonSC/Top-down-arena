"""The Guard's extra clips for the mockups of his rework (Docs/GuardRework.md): python Tools/Blender/guard_mock.py <out.bytes>
Poses only, over the game's own figure: a copy of Resources/Figures/Guard.bytes with these clips added after its own. Needs what guard.py needs."""
import struct
from guard import *

SRC = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Figures', 'Guard.bytes')
UP2 = [(-0.6, 0.9, -0.4), (-0.6, -0.9, -0.4)]
def P_(g, b, r=(6.4, -12.6, 18), rb=(0.4, 0.3, 0.85), e=UP2, lean=0.1, yaw=0.0, root=(0, 0, -1), feet=((3, 0.8, 0, 0), (-3, -0.8, 0, 0.1)), head=(0.02, 0, 0), hips=(0.04, 0, 0), roll=0.0):
    return dict(root=root, hands=[g, r], bars=[b, rb], elbows=list(e), feet=[tuple(f) for f in feet], lean=lean, yaw=yaw, head=head, hips=hips, roll=roll)
def two(g, b, gap=7.0, **k):
    """Both hands on the stick, the right one `gap` nearer its butt."""
    d = unit(V(*b)); r = V(*g) - d * gap; return P_(g, b, tuple(r), b, **k)
def flat(p):
    p = {**dict(hips=(0, 0, 0), yaw=0.0, roll=0.0, lean=0.0, head=(0, 0, 0)), **p}; return {k: ([list(map(float, x)) for x in v] if isinstance(v, (list, tuple)) and isinstance(v[0], (list, tuple)) else (list(map(float, v)) if isinstance(v, (list, tuple)) else float(v))) for k, v in p.items()}
def keys(*ks):
    """(when, pose[, how: 's' smooth, 'o' fast then slow, 'i' slow then fast]) in 0-1."""
    ks = [(k[0], flat(k[1]), k[2] if len(k) > 2 else 's') for k in ks]
    def f(u):
        for a, b in zip(ks, ks[1:]):
            if u <= b[0]:
                x = max(0.0, (u - a[0]) / (b[0] - a[0])); x = x * x * (3 - 2 * x) if b[2] == 's' else 1 - (1 - x) ** 3 if b[2] == 'o' else x * x * x; return blend(a[1], b[1], x)
        return ks[-1][1]
    return f

WIDE = ((7, 1.6, 0, 0), (-7, -1.2, 0, 0.35))
rest = ready(-1)(0)
# one, two, down
RAISED = two((-3, 3, 47), (-0.75, 0.1, 0.65), lean=-0.16, root=(-2.5, 0, 0.2), feet=((5, 1, 0, -0.1), (-5, -1, 0, 0.1)), head=(-0.06, 0, 0), e=[(0.2, 1, 0.2), (0.2, -1, 0.2)])
COCKED = two((-5, 3, 49), (-0.95, 0.1, 0.3), lean=-0.24, root=(-3.5, 0, 0.8), feet=((5, 1, 3, -0.2), (-5, -1, 0, 0.3)), head=(-0.08, 0, 0), e=[(0.2, 1, 0.2), (0.2, -1, 0.2)])
DOWN = two((23, 1, 12), (0.95, 0, -0.3), lean=0.72, root=(4, 0, -5), feet=WIDE, head=(0.25, 0, 0), hips=(0.3, 0, 0))
TUG = two((21, 1, 14), (0.95, 0, -0.26), lean=0.5, root=(0, 0, -5), feet=WIDE, head=(0.1, 0, 0), hips=(0.2, 0, 0))
OUT = two((10, 4, 30), (0.7, 0.1, 0.7), lean=-0.12, root=(-4, 0, -1), feet=((3, 1, 0, 0), (-5, -1, 0, 0)), head=(0, 0, 0))
# the twirl: the stick itself is drawn apart, round his fist
SPIN = P_((15, 7, 29), (0.1, 1, 0.1), (3, -13, 19), lean=0.14, yaw=-0.12, root=(0, 0, -1.6))
LOAD = P_((-4, 13, 27), (1, -0.05, 0.05), (14, -8, 27), (0.3, 0.3, 0.9), lean=0.1, yaw=0.6, root=(-3, 0, -3), feet=((4, 1, 0, 0), (-6, -1, 0, 0.1)), hips=(0.05, 0.25, 0))
STAB = P_((25, 2, 29), (1, 0, -0.02), (-5, -13, 22), (0.3, 0.3, 0.9), lean=0.42, yaw=-0.55, root=(6, 0, -4), feet=((11, 1, 0, 0), (-10, -1, 0, 0.6)), hips=(0.12, -0.2, 0))
PUFF = P_((12, 10, 13), (0.35, 0.1, -0.93), (8, -8, 14), (0.4, 0.5, 0.7), lean=0.55, root=(0, 0, -3), feet=((4, 1, 0, 0), (-4, -1, 0, 0)), head=(0.3, 0, 0), hips=(0.18, 0, 0))
PUFF2 = with_(PUFF, lean=0.44, head=(0.16, 0, 0), root=(0, 0, -2.4))
# the hook
HWIND = P_((0, -9, 20), (-0.4, -0.85, 0.05), (11, -13, 25), (0.4, 0.3, 0.85), lean=0.24, yaw=-0.7, root=(-3, 0, -4), feet=((-3, 1, 0, 0.1), (5, -1, 0, 0)), hips=(0.1, -0.3, 0))
HREACH = P_((24, -3, 19), (0.99, -0.12, -0.1), (-6, -13, 22), lean=0.5, yaw=0.1, root=(6, 0, -5), feet=((10, 1, 0, 0), (-9, -1, 0, 0.5)), hips=(0.15, 0, 0))
HPULL = P_((5, 13, 26), (0.98, -0.18, -0.02), (13, -7, 27), (0.3, 0.3, 0.9), lean=-0.16, yaw=0.6, root=(-5, 0, -2.4), feet=((4, 1, 0, 0), (-7, -1, 0, 0)), hips=(0, 0.25, 0))
BAR0 = P_((9, 10, 29), (0.05, 1, 0.05), (9, -9, 29), (0.05, 1, 0.05), lean=-0.04, root=(-3, 0, -2), feet=((4, 1, 0, 0), (-5, -1, 0, 0)), e=[(-0.5, 1, -0.5), (-0.5, -1, -0.5)])
BAR1 = P_((24, 10, 32), (0.05, 1, 0.05), (24, -9, 32), (0.05, 1, 0.05), lean=0.36, root=(5, 0, -3), feet=((10, 1, 0, 0), (-8, -1, 0, 0.5)), e=[(-0.5, 1, -0.5), (-0.5, -1, -0.5)], hips=(0.1, 0, 0))
REEL = P_((-2, 20, 30), (-0.3, 0.9, 0.2), (3, -19, 31), lean=-0.1, yaw=0.9, roll=0.25, root=(1, 0, -2), feet=((-4, 2, 0, 0.2), (7, -3, 0, 0)), head=(0.1, 0.3, 0.1))
REEL2 = P_((8, 17, 18), (0.3, 0.8, -0.5), (6, -18, 26), lean=0.4, yaw=0.5, roll=-0.2, root=(2, 0, -3.4), feet=((3, 2, 0, 0), (-5, -3, 0, 0.2)), head=(0.25, 0.1, -0.1))
# empty-handed
FISTS = P_((14, 6, 31), (0.1, 0.3, 0.95), (13, -8, 29), (0.1, -0.2, 0.95), lean=0.12, yaw=0.12, root=(0, 0, -1.6), e=[(-0.3, 0.8, -0.9), (-0.3, -0.8, -0.9)])
FISTS2 = with_(FISTS, root=(0, 0.4, -0.8), lean=0.16)
CATCH = P_((17, 13, 36), (0.2, 0.9, 0.3), (4, -13, 20), lean=0.02, yaw=0.2, root=(-1, 0, -0.6))
GRAB = P_((14, 8, 5), (0.7, 0.6, 0), (4, -11, 15), lean=0.95, root=(-3, 0, -7), feet=((6, 1, 0, 0), (-7, -1, 0, 0.4)), head=(0.2, 0, 0), hips=(0.5, 0, 0))
# the batter
BAT0 = two((3, -9, 35), (-0.35, -0.25, 0.9), gap=6, lean=0.08, yaw=-0.75, root=(-3, 0, -2.4), feet=((3, 1, 0, 0), (-5, -1, 0, 0)), hips=(0.02, -0.35, 0), e=[(0.4, 0.8, 0.1), (-0.5, -1, 0.2)], head=(0.03, 0.05, 0))
BAT1 = two((0, -11, 37), (-0.7, -0.3, 0.65), gap=6, lean=0.02, yaw=-0.95, root=(-5, 0, -2), feet=((6, 1, 4, -0.1), (-5, -1, 0, 0)), hips=(0, -0.5, 0), e=[(0.4, 0.8, 0.1), (-0.5, -1, 0.2)], head=(0.03, 0.05, 0))
BATM = two((21, 0, 25), (0.95, 0.15, 0.02), gap=6, lean=0.3, yaw=0.1, root=(4, 0, -4), feet=((9, 1, 0, 0), (-7, -1, 0, 0.5)), hips=(0.1, 0.1, 0))
BATE = two((3, 13, 36), (-0.75, 0.45, 0.45), gap=6, lean=0.06, yaw=0.85, root=(3, 0, -2.6), feet=((9, 1, 0, 0), (-7, -1, 0, 0.7)), hips=(0.02, 0.4, 0))
# the whistle
LIPS = dict(r=(9.6, -1.6, 37.4), rb=(0.2, 0.9, 0.2))
BLOW0 = P_((9, 16, 27), (0.45, 0.25, 0.85), lean=0.06, root=(0, 0, -0.8), e=[(-0.6, 0.9, -0.4), (0.1, -1, -0.3)], **LIPS)
BLOW1 = P_((7, 18, 41), (0.15, 0.3, 0.95), (6.8, -1.6, 39.2), (0.2, 0.9, 0.2), lean=-0.16, root=(-1.5, 0, 0), e=[(-0.3, 1, -0.2), (0.1, -1, -0.1)], head=(-0.22, 0, 0))
POINT = P_((22, 9, 35), (0.96, -0.05, 0.12), (4, -13, 21), lean=0.24, yaw=-0.3, root=(2.5, 0, -2), feet=((8, 1, 0, 0), (-6, -1, 0, 0.3)))
FLINCH = P_((2, 21, 33), (-0.2, 0.7, 0.6), (4, -20, 31), lean=-0.38, yaw=0.3, root=(-6, 0, -2.4), feet=((2, 1, 0, -0.2), (-8, -1, 0, 0)), head=(-0.3, 0.1, 0.1))

MORE = [
    ('Raise', keys((0, rest), (0.6, RAISED), (1, COCKED)), 14, False), ('Smash', keys((0, COCKED), (1, DOWN, 'i')), 6, False),
    ('Stuck', keys((0, DOWN), (0.12, with_(DOWN, root=(3, 0, -4.4))), (0.3, TUG), (0.4, DOWN), (0.58, TUG), (0.68, DOWN), (0.88, TUG, 'o'), (1, OUT, 'o')), 30, False),
    ('Spin', keys((0, SPIN), (0.5, with_(SPIN, root=(0, 0, -1.1), lean=0.17)), (1, SPIN)), 12, True), ('Load', keys((0, SPIN), (1, LOAD)), 8, False), ('Stab', keys((0, LOAD), (1, STAB, 'o')), 7, False),
    ('Puff', keys((0, STAB), (0.22, PUFF), (0.4, PUFF2), (0.58, PUFF), (0.76, PUFF2), (1, STAND)), 28, False),
    ('HookWind', keys((0, rest), (1, HWIND)), 10, False), ('HookOut', keys((0, HWIND), (1, HREACH, 'o')), 7, False), ('HookPull', keys((0, HREACH), (1, HPULL)), 8, False),
    ('Check', keys((0, HPULL), (0.5, BAR0), (0.72, BAR1, 'i'), (1, BAR1)), 16, False), ('Reel', keys((0, HREACH), (0.3, REEL), (0.62, REEL2), (1, STAND)), 24, False),
    ('Fists', keys((0, FISTS), (0.5, FISTS2), (1, FISTS)), 12, True), ('Catch', keys((0, FISTS), (0.6, CATCH, 'o'), (1, with_(CATCH, hands=[(13, 15, 31), (4, -13, 20)]))), 10, False), ('Grab', keys((0, FISTS), (0.45, GRAB), (0.6, GRAB), (1, STAND)), 18, False),
    ('BatWind', keys((0, rest), (0.45, BAT0), (0.8, BAT0), (1, BAT1)), 18, False), ('Bat', keys((0, BAT1), (0.4, BATM, 'i'), (1, BATE, 'o')), 10, False),
    ('BlowIn', keys((0, STAND), (1, BLOW0)), 8, False), ('Blow', keys((0, BLOW0), (0.25, BLOW1, 'o'), (1, BLOW1)), 12, False), ('Point', keys((0, BLOW1), (0.35, POINT, 'o'), (0.8, POINT), (1, STAND)), 18, False), ('Flinch', keys((0, STAND), (0.12, FLINCH, 'o'), (0.6, with_(FLINCH, lean=-0.26)), (1, STAND)), 20, False)]

if __name__ == '__main__':
    d = open(SRC, 'rb').read(); at = 5; n = d[4]; names = []
    for _ in range(n): k = d[at]; names.append(d[at + 1:at + 1 + k].decode()); at += 1 + k + 13
    count = at; at += 1
    for _ in range(d[count]): k = d[at]; frames = d[at + 1 + k]; at += 1 + k + 2 + frames * n * 14
    more = bytearray(); short = lambda x, k: max(-32767, min(32767, int(round(x * k))))
    for name, fn, frames, loops in MORE:
        more += struct.pack('B', len(name)) + name.encode() + struct.pack('BB', frames, loops)
        for i in range(frames):
            P = pose(**fn(i / frames if loops else i / (frames - 1)))
            for b in names: q = Matrix(P.rot[b].tolist()).to_quaternion(); more += struct.pack('<7h', *(short(x, 32767) for x in (q.x, q.y, q.z, q.w)), *(short(x, 256) for x in P.slide[b]))
    open(sys.argv[1], 'wb').write(d[:count] + bytes([d[count] + len(MORE)]) + d[count + 1:at] + bytes(more) + d[at:]); print(d[count], '+', len(MORE), 'clips')
