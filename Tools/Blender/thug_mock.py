"""The Thug (thug.py) with the extra clips its rework's mockups play (Docs/ThugRework.md; Tools/Preview/thugmock.sh runs this): the hooks, the slam, the throw, the crash, the roar.
  python Tools/Blender/thug_mock.py <out>/ThugMock.bytes     (needs `bpy`; the game's own Thug.blend and Thug.bytes aren't touched)"""
import math, os, subprocess, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import thug
from thug import *
S, W, T, B = thug.STAND, thug.WOUND, thug.THROWN, thug.BRACED
def mir(p):
    q = dict(p); y = lambda v: (v[0], -v[1], *v[2:])
    for k in ('fists', 'elbows', 'backs', 'feet'): q[k] = [y(p[k][1]), y(p[k][0])]
    q['root'] = y(p['root']); h = p['hips']; q['hips'] = (h[0], -h[1], -h[2] if len(h) > 2 else 0); q['yaw'] = -p['yaw']; q['roll'] = -p['roll']; q['head'] = (p['head'][0], -p['head'][1]); return q
def keys(*ks):  # (u, pose), ... eased between
    def f(u):
        if u <= ks[0][0]: return ks[0][1]
        for (a, p), (b, q) in zip(ks, ks[1:]):
            if u <= b: return blend(p, q, smooth(a, b, u))
        return ks[-1][1]
    return f
def P(**k): p = dict(S); p.update(k); return p
FT = [(-7, 1.5, 0, 0.3), (6, -1, 0, 0)]
WIDE = [(-1, 3, 0, 0), (1, -3, 0, 0)]
OUT = [(0, 1, -0.4), (0, -1, -0.4)]
# hooks: the left (y +) swung round flat, and the right the same
HK0 = P(root=(-3, 2, -3.4), hips=(0.05, 0.4, 0), lean=0.34, yaw=0.95, roll=0.14, head=(0.1, -0.05), fists=[(-12, 33, 30), (18, -6, 32)], elbows=[(-1, 0.4, 0.2), (0, -0.9, -0.8)], backs=[(-0.6, 0.2, 1), (0.7, -0.9, 0.2)], feet=FT)
HK1 = P(root=(4, 0, -3.8), hips=(0.15, 0, 0), lean=0.55, yaw=0.05, roll=0.02, fists=[(26, 32, 29), (10, -14, 31)], elbows=[(-0.6, 1, 0.5), (-0.4, -1, -0.5)], backs=[(0, 0.3, 1), (0.7, -0.9, 0.2)], feet=FT)
HK2 = P(root=(6.5, -1.5, -4.2), hips=(0.2, -0.45, 0), lean=0.66, yaw=-0.8, roll=-0.08, head=(0.08, 0.1), fists=[(36, 0, 28), (0, -20, 28)], elbows=[(0.4, 1, 0.3), (-1, -0.6, -0.2)], backs=[(0.4, 0.2, 1), (0.6, -0.9, 0.2)], feet=FT)
HK3 = P(root=(6, -2.2, -4.4), hips=(0.2, -0.6, 0), lean=0.68, yaw=-1.1, roll=-0.12, head=(0.08, 0.25), fists=[(24, -21, 27), (-3, -21, 27)], elbows=[(1, 0.5, 0.2), (-1, -0.6, -0.2)], backs=[(1, 0, 0.6), (0.4, -0.9, 0.2)], feet=FT)
hook = keys((0, S), (0.42, HK0), (0.55, HK0), (0.64, HK1), (0.71, HK2), (0.8, HK3), (1, blend(HK3, S, 0.35)))
# both fists: up over its head, down into the floor
OV = P(root=(-3, 0, 0.4), hips=(-0.12, 0, 0), lean=-0.22, head=(-0.12, 0), fists=[(-7, 8, 60), (-7, -8, 60)], elbows=[(-0.4, 1, 0.1), (-0.4, -1, 0.1)], backs=[(-1, 0.3, 0), (-1, -0.3, 0)], feet=[(-6, 2, 0, 0.3), (5, -2, 0, 0)])
OV2 = P(root=(-4, 0, 1.6), hips=(-0.16, 0, 0), lean=-0.32, head=(-0.1, 0), fists=[(-13, 7, 56), (-13, -7, 56)], elbows=[(-0.4, 1, 0.1), (-0.4, -1, 0.1)], backs=[(-1, 0.3, 0), (-1, -0.3, 0)], feet=[(-6, 2, 0, 0.6), (5, -2, 0, 0)])
MID = P(root=(4, 0, -2), hips=(0.2, 0, 0), lean=0.55, head=(0.1, 0), fists=[(27, 7, 42), (27, -7, 42)], elbows=[(0, 1, 0.2), (0, -1, 0.2)], backs=[(0.4, 0.2, 1), (0.4, -0.2, 1)], feet=FT)
DN = P(root=(5, 0, -7.4), hips=(0.5, 0, 0), lean=1.22, head=(-0.25, 0), fists=[(31, 7, 5.5), (31, -7, 5.5)], elbows=[(-0.2, 1, 0.3), (-0.2, -1, 0.3)], backs=[(1, 0.2, 0.3), (1, -0.2, 0.3)], feet=[(-10, 3, 0, 0.6), (6, -3, 0, 0)])
slam = keys((0, S), (0.4, OV), (0.6, OV2), (0.68, MID), (0.74, DN), (1, DN))
# spent: bent double, hands on its knees, heaving
def winded(u):
    b = math.sin(math.tau * u); return P(root=(-1, 0, -4.6 + 0.8 * b), hips=(0.35, 0, 0), lean=1.12 - 0.13 * b, head=(0.42 - 0.12 * b, 0.05), fists=[(12, 11.5, 12.5), (12, -11.5, 12.5)], elbows=[(-0.4, 1, 0.5), (-0.4, -1, 0.5)], backs=[(1, 0.3, 0.3), (1, -0.3, 0.3)], feet=WIDE)
# a throw: down for him, up over its head, thrown
GR = P(root=(2, 0, -6.6), hips=(0.5, 0, 0), lean=1.12, head=(0.1, 0), fists=[(27, 11, 12), (27, -11, 12)], elbows=[(-0.3, 1, 0.2), (-0.3, -1, 0.2)], backs=[(1, 0.6, 0.2), (1, -0.6, 0.2)], feet=[(-5, 3, 0, 0), (4, -3, 0, 0)])
HU = P(root=(-1, 0, -2.2), hips=(0, 0, 0), lean=0.02, head=(-0.12, 0), fists=[(1, 14, 59), (1, -14, 59)], elbows=[(-0.2, 1, 0), (-0.2, -1, 0)], backs=[(-0.4, 0.2, -1), (-0.4, -0.2, -1)], feet=[(-3, 3, 0, 0), (4, -3, 0, 0)])
CK = P(root=(-4.5, 0, -3), hips=(-0.15, 0, 0), lean=-0.34, head=(0.1, 0), fists=[(-16, 13, 53), (-16, -13, 53)], elbows=[(-0.2, 1, 0), (-0.2, -1, 0)], backs=[(-0.4, 0.2, -1), (-0.4, -0.2, -1)], feet=[(-8, 3, 0, 0.3), (5, -3, 0, 0)])
TH = P(root=(6, 0, -3), hips=(0.25, 0, 0), lean=0.7, head=(0, 0), fists=[(33, 12, 38), (33, -12, 38)], elbows=[(0, 1, -0.2), (0, -1, -0.2)], backs=[(0.3, 0.2, 1), (0.3, -0.2, 1)], feet=[(-9, 2, 0, 0.75), (8, -2, 0, 0)])
FO = P(root=(6, 0, -4), hips=(0.3, 0, 0), lean=0.95, head=(-0.2, 0), fists=[(26, 14, 16), (26, -14, 16)], elbows=[(-0.2, 1, 0), (-0.2, -1, 0)], backs=[(1, 0.4, 0.3), (1, -0.4, 0.3)], feet=[(-9, 2, 0, 0.6), (8, -2, 0, 0)])
heft = keys((0, S), (0.35, GR), (0.5, GR), (1, HU))
def aloft(u): p = dict(HU); b = math.sin(math.tau * u); p['root'] = (-1, 1.0 * b, -2.4 + 0.4 * math.cos(2 * math.tau * u)); p['fists'] = [(1, 14, 59 + 0.8 * b), (1, -14, 59 - 0.8 * b)]; return p
toss = keys((0, HU), (0.32, CK), (0.42, CK), (0.54, TH), (0.72, FO), (1, blend(FO, S, 0.5)))
# into a wall: thrown back off it, then swaying on its feet
C0 = P(root=(5, 0, -2), hips=(0, 0, 0), lean=0.3, head=(-0.5, 0), fists=[(16, 21, 40), (16, -21, 40)], elbows=OUT, feet=FT, plate=1.0)
C1 = P(root=(-8, 0, -4), hips=(-0.35, 0.1, 0), lean=-0.5, yaw=0.2, roll=0.15, head=(-0.5, 0.2), fists=[(4, 34, 36), (6, -34, 42)], elbows=[(-0.3, 1, -0.6), (-0.3, -1, -0.6)], feet=[(-12, 2, 0, 0), (2, -2, 3, -0.4)])
crash = keys((0, C0), (0.25, C0), (0.7, C1), (1, P(root=(-3, 0, -3), lean=0.62, head=(0.4, 0.2), fists=[(8, 21, 10), (11, -20, 9)], feet=[(-6, 3, 0, 0), (2, -3, 0, 0)])))
def daze(u):
    a = math.tau * u; s, c = math.sin(a), math.cos(a); return P(root=(-2 + 1.4 * c, 2.2 * s, -3.4), hips=(0.12, 0.1 * s, 0.05 * s), lean=0.6 + 0.12 * c, yaw=0.18 * s, roll=0.16 * s, head=(0.3 + 0.12 * c, 0.3 * s), fists=[(9 + 2 * c, 20 + 2 * s, 10), (9 - 2 * c, -20 + 2 * s, 10)], feet=[(-4, 3, 0, 0), (2, -3, 0, 0)])
# the roar: crouched, then thrown open
R0 = P(root=(-1, 0, -6), hips=(0.3, 0, 0), lean=1.0, head=(0.35, 0), fists=[(17, 6, 23), (17, -6, 23)], elbows=[(-0.2, 1, 0), (-0.2, -1, 0)], feet=WIDE)
R1 = P(root=(0, 0, -2.4), hips=(-0.1, 0, 0), lean=-0.28, head=(-0.55, 0), fists=[(2, 36, 25), (2, -36, 25)], elbows=[(-0.7, 0.8, -0.3), (-0.7, -0.8, -0.3)], backs=[(1, 0.6, 0.6), (1, -0.6, 0.6)], feet=[(-3, 4, 0, 0), (3, -4, 0, 0)])
roar = keys((0, S), (0.28, R0), (0.36, R0), (0.48, R1), (0.92, R1), (1, blend(R1, S, 0.5)))
# after it: a fast stalk, fists up
def stalk(u):
    p = dict(S); a = math.tau * u; s = math.cos(a); p['feet'] = [stride(u, 11, 5.5, 0.8), stride(u + 0.5, 11, 5.5, 0.8)]; p['root'] = (2.5, 1.2 * math.sin(a), -3.4 - 0.9 * math.cos(2 * a)); p['hips'] = (0.25, -0.18 * s, 0); p['lean'] = 0.78; p['yaw'] = 0.22 * s; p['roll'] = 0.06 * math.sin(a); p['head'] = (0.2, 0)
    f = lambda k: (17 - 5 * k * s, k * 13, 26 + 2 * max(0, -k * s)); p['fists'] = [f(1), f(-1)]; p['elbows'] = [(-0.4, 1, -0.5), (-0.4, -1, -0.5)]; p['backs'] = [(1, 0.7, 0.2), (1, -0.7, 0.2)]; p['chain'] = (-0.8, 0.3 * math.sin(a)); return p
thug.CLIPS = thug.CLIPS + [('HookL', hook, 25, False), ('HookR', lambda u: mir(hook(u)), 25, False), ('Slam', slam, 25, False), ('Winded', winded, 12, True), ('Heft', heft, 14, False), ('Aloft', aloft, 10, True), ('Toss', toss, 20, False), ('Crash', crash, 12, False), ('Daze', daze, 16, True), ('Roar', roar, 24, False), ('Stalk', stalk, 16, True)]
if __name__ == '__main__':
    out = os.path.abspath(sys.argv[1]); file = out[:-6] + '.blend'; sys.argv = [sys.argv[0], file]; make('ThugMock', BONES, build, thug.CLIPS, pose)
    subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'export.py'), file, '-o', out], check=True)
