"""The Warden's moves, animated in Blender: every attack from its wind-up to its follow-through, his coat simulated as cloth. `Tools/Blender/build.sh wardenmoves`
writes Assets/Resources/Models/WardenMoves.bytes, played by Game/Views/Models/WardenMoves.cs on the parts of warden.py. BLEND=<file.blend> saves the
rig, its keys and the cloth too, to look at.

An attack's shot leaves on a set frame, and the game plays each clip so that frame falls on the shot itself (WardenMoves.cs has the same times):
  RingR, RingL, Fan, Guard, LastStand   at 0 (= the end: they go round)
  Cross at 1.0 (his dash ends, the baton hits the floor)   GasThrow at 0.45   ChargeUp at its end   NetThrow at 0

The controls (the figure frame of warden_kit.py: x ahead, y to his right in the game, z up; a unit is 4 cm):
  hips (x, y, z off their place), yaw (turned to his right), roll (tipped to his right), lean (bent forward from the waist): the body
  head (pitch: down, yaw: right, roll: right), its own whatever the back does
  gun, aim, gup / bat, dir: where the shotgun's grip and the baton's are, which way each points (gup: the gun's top)
  R, L: the hands; Rh, Lh: what each holds on to (below); Ro, Lo: open; eR, eL: which way the elbow goes
  prop, pdir, held: the radio, gas cans, net or keys (PROPS), where and which way
  fR, fL: the feet (x, y, z of the ankle, toes down, toes out)
  pump (0 home, 1 racked), glow (the baton's head), walk (how much of his own steps show in the legs), lift (the shield off the floor)
Places and ways are in the chest's frame, as if he stood at rest, so they go along as he bends and turns; `F(x, y, z)` gives one in the figure's instead."""
import math, os, sys
import numpy as np
from moves_kit import *

WAIST = 19.0
FREE, GUN, PUMP, BATON, POMMEL = 0, 1, 2, 3, 4          # Rh, Lh: nothing, the shotgun's grip, its pump, the baton, the baton below the other hand
PROPS = {None: 0, 'radio': 1, 'cans': 2, 'net': 3, 'keys': 4}
SHOULDER = {'R': np.array([0, 13.0, 32.0]), 'L': np.array([0, -13.0, 32.0])}; ARM = 24.0

BODY = [('hips', 3), ('yaw', 1), ('roll', 1), ('lean', 1)]
WAYS = {'aim': 'gun', 'gup': 'gun', 'dir': 'bat', 'pdir': 'prop'}      # a way: keyed as a place 20 along it from what it belongs to
PLACES = ['gun', 'bat', 'R', 'L', 'prop']
HINTS = ['eR', 'eL']
PLAIN = [('head', 3), ('fR', 5), ('fL', 5), ('pump', 1), ('glow', 1), ('walk', 1), ('lift', 1)]
STEPS = ['Rh', 'Lh', 'Ro', 'Lo', 'held']


def rot(yaw=0.0, roll=0.0, lean=0.0):
    cy, sy, cr, sr, cl, sl = math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll), math.cos(lean), math.sin(lean)
    return np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[1, 0, 0], [0, cr, -sr], [0, sr, cr]]) @ np.array([[cl, 0, sl], [0, 1, 0], [-sl, 0, cl]])


class Moves(Rig):
    FIRST = [b for b, _ in BODY]; STEPS = STEPS
    def __init__(self, rest):
        super().__init__('Warden', rest); self.obs = {}
        self.hips = self.empty('hips', self.world); self.chest = self.empty('chest', self.hips)
        for n in PLACES + list(WAYS) + HINTS: self.obs[n] = self.empty(n, self.chest)
        for n in ('fR', 'fL', 'head', 'dials', 'steps', 'more'): self.obs[n] = self.empty(n, self.world)

    def where(self, chan):
        """The curves a control's numbers are on."""
        if chan == 'hips': return [(self.hips, 'location', i) for i in range(3)]
        if chan == 'yaw': return [(self.hips, 'rotation_euler', 2)]
        if chan == 'roll': return [(self.hips, 'rotation_euler', 0)]
        if chan == 'lean': return [(self.chest, 'rotation_euler', 1)]
        if chan == 'head': return [(self.obs['head'], 'location', i) for i in range(3)]
        if chan in ('fR', 'fL'): return [(self.obs[chan], 'location', i) for i in range(3)] + [(self.obs[chan], 'rotation_euler', i) for i in (1, 2)]
        if chan in ('pump', 'glow', 'walk'): return [(self.obs['dials'], 'location', ('pump', 'glow', 'walk').index(chan))]
        if chan == 'lift': return [(self.obs['dials'], 'rotation_euler', 0)]
        if chan in STEPS: i = STEPS.index(chan); return [(self.obs['steps'] if i < 3 else self.obs['more'], 'location', i % 3)]
        return [(self.obs[chan], 'location', i) for i in range(3)]
    def key(self, chan, frame, val, ease): super().key(chan, frame, np.asarray(val, float) + np.array([0, 0, WAIST]) if chan == 'hips' else val, ease)
    def at(self, chan, frame):
        v = super().at(chan, frame); return v - np.array([0, 0, WAIST]) if chan == 'hips' else v

    def frame(self, f):
        """The chest's turn and place at a frame (a place at rest p goes to M (p - waist) + o)."""
        return rot(self.at('yaw', f)[0], self.at('roll', f)[0], self.at('lean', f)[0]), self.at('hips', f) + np.array([0, 0, WAIST])

    def place(self, k, v, fr):
        if k in HINTS or k in WAYS or k in PLACES:
            M, o = self.frame(fr)
            if k in PLACES: return M.T @ (np.array(v) - o) + np.array([0, 0, WAIST]) if isinstance(v, F) else v
            return unit(M.T @ np.array(v) if isinstance(v, F) else v) * 20
        return PROPS[v] if k == 'held' else v

    # --- What each frame has ---
    def pose(self):
        """Every control on every frame, places resolved into the figure's frame."""
        n = self.last; get = self.every
        v = {c: get(c) for c, _ in BODY + PLAIN}; v['hips'] = v['hips'] - np.array([0, 0, WAIST]); step = {c: np.round(get(c)[:, 0]).astype(int) for c in STEPS}
        M = np.array([rot(v['yaw'][i, 0], v['roll'][i, 0], v['lean'][i, 0]) for i in range(n)]); o = v['hips'] + np.array([0, 0, WAIST])
        to = lambda p: np.einsum('nij,nj->ni', M, p - np.array([0, 0, WAIST])) + o
        turn = lambda d: np.einsum('nij,nj->ni', M, d); norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))
        for p in PLACES: v[p] = to(get(p))
        for w in list(WAYS) + HINTS: v[w] = norm(turn(get(w)))
        v['gup'] = norm(v['gup'] - v['aim'] * (v['gup'] * v['aim']).sum(1, keepdims=True))
        self.stretch = {}
        for s in 'RL':
            free = v[s]; h = step[s + 'h']
            spots = [free, v['gun'], v['gun'] + v['aim'] * (18.4 - 5.2 * v['pump']) - v['gup'] * 1.2, v['bat'], v['bat'] - v['dir'] * 4.4]
            up = turn(np.tile([0.0, 0.0, 1.0], (n, 1)))
            grips = [up, norm(v['gup'] - 0.35 * v['aim']), v['aim'], v['dir'], v['dir']]
            hand = np.choose(h[:, None], spots); rod = np.choose(h[:, None], grips)
            for i in range(1, n):  # (taking hold and letting go: over a few frames)
                if h[i] != h[i - 1]:
                    for j in range(5):
                        if i + j < n: k = (j + 1) / 6; k = k * k * (3 - 2 * k); hand[i + j] = spots[h[i - 1]][i + j] * (1 - k) + hand[i + j] * k; rod[i + j] = grips[h[i - 1]][i + j] * (1 - k) + rod[i + j] * k
            sh = to(np.tile(SHOULDER[s], (n, 1))); d = hand - sh; far = np.linalg.norm(d, axis=1, keepdims=True); self.stretch[s] = far[:, 0] / ARM
            v[s] = sh + d * np.minimum(1.0, ARM * 1.04 / np.maximum(1e-6, far)); v[s + 'rod'] = norm(rod)
        v['step'] = step; self.v = v; self.M = M; self.o = o
        return v

    # --- The coat ---
    def coat(self, sheet, cols, rows, legs, **settings):
        """`sheet`: the coat's corners at rest, (rows + 1) x (cols + 1); its top row stays on the belt. `legs`: [(name, radius, [(from, to)] a frame)] it must
        hang round. Simulated as Blender's cloth, each clip from rest; the clips are shared out among a few Blenders at once (this script again, with PART)."""
        n = self.last; W = np.array([0, 0, WAIST])
        me = bpy.data.meshes.new('coat'); wide = cols + 1
        faces = [(r * wide + c, r * wide + c + 1, (r + 1) * wide + c + 1, (r + 1) * wide + c) for r in range(rows) for c in range(cols)]
        me.from_pydata([tuple(p - W) for p in sheet.reshape(-1, 3)], [], faces); coat = self.cloth = bpy.data.objects.new('coat', me); self.scene.collection.objects.link(coat); coat.parent = self.hips
        for name, radius, line in legs: self.capsule(name, radius, line)
        bpy.ops.mesh.primitive_plane_add(size=600); floor = bpy.context.object; floor.name = 'floor'; self.solid(floor, 5)
        g = coat.vertex_groups.new(name='belt'); g.add(list(range(wide)), 1.0, 'REPLACE'); g.add(list(range(wide, 2 * wide)), 0.35, 'REPLACE')
        md = coat.modifiers.new('Cloth', 'CLOTH'); s = md.settings; s.vertex_group_mass = 'belt'
        for k, val in dict(dict(quality=6, mass=0.35, air_damping=1.0, tension_stiffness=25, compression_stiffness=25, shear_stiffness=8, bending_stiffness=1.2, tension_damping=8, compression_damping=8, shear_damping=6, bending_damping=1.0, pin_stiffness=6), **settings).items(): setattr(s, k, val)
        md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
        return (self.simulate(coat, md, (rows + 1) * wide) - (sheet.reshape(-1, 3) - W)).reshape(n, rows + 1, wide, 3)  # (on his hips: how far each corner is from where it hangs at rest)

    # --- Out ---
    CHANNELS = [('hips', 3), ('yaw', 1), ('roll', 1), ('lean', 1), ('head', 3), ('R', 3), ('Rrod', 3), ('eR', 3), ('L', 3), ('Lrod', 3), ('eL', 3), ('fR', 5), ('fL', 5), ('gun', 3), ('aim', 3), ('gup', 3), ('bat', 3), ('dir', 3),
                ('prop', 3), ('pdir', 3), ('pump', 1), ('glow', 1), ('walk', 1), ('lift', 1)]

    def out(self, path, cloth, cols, downs):
        """`cloth` thinned to `cols` columns and the rows `downs`."""
        v = self.v; P = np.hstack([v[c].reshape(len(v[c]), -1) for c, _ in self.CHANNELS]); st = v['step']; bits = (st['Ro'] | st['Lo'] << 1 | st['held'] << 2 | (st['Rh'] == GUN) << 5 | (st['Lh'] == PUMP) << 6).astype(np.uint8)
        pick = np.round(np.linspace(0, cloth.shape[2] - 1, cols)).astype(int); self.save(path, P, bits, cloth[:, downs][:, :, pick])
    def warn(self, a, b):
        over = {s: self.stretch[s][a:b].max() for s in 'RL'}; return ''.join('  %s arm %.2f at %.2f' % (s, x, self.stretch[s][a:b].argmax() / FPS) for s, x in over.items() if x > 1.04)


pi = math.pi
SLUNG = dict(gun=(-12.5, 8.5, 32), aim=(-0.18, -0.60, -0.78), gup=(0, 0.78, -0.60))     # the shotgun on his back, its grip over his right shoulder
HUNG = dict(bat=(-0.5, -14.6, 20.5), dir=(-0.42, -0.16, -0.89))                          # the baton on his belt, at his left
UP = dict(gup=(0, 0, 1)); OUT_R = (-0.2, 1, 0.1); OUT_L = (-0.2, -1, 0.1)
CARRY = dict(bat=(6, 16.5, 20.5), dir=(0.9, 0.1, 0.35))                                  # the baton in his right hand
REST = dict(hips=(0, 0, 0), yaw=0, roll=0, lean=0.03, head=(-0.16, 0, 0), R=(6, 16.5, 20.5), L=(4.6, -16, 19), eR=(-0.4, 1, -0.5), eL=(-0.4, -1, -0.5), Rh=BATON, Lh=FREE, Ro=0, Lo=0,
            held=None, prop=(8, -8, 22), pdir=(1, 0, 0), fR=(0, 7.3, 4, 0, 0.14), fL=(0, -7.3, 4, 0, -0.14), pump=0, glow=0.6, walk=1, lift=0, **SLUNG, **CARRY)
AIMED = dict(gun=F(6.5, 8.6, 30.5), aim=F(1, -0.16, 0.0), gup=F(0, 0, 1))                # the shotgun at his shoulder
BRACED = dict(hips=(-0.5, 0, -3), yaw=0.62, roll=0, lean=0.12, fR=(-9, 9, 4, 0, 0.75), fL=(9.5, -6.5, 4, 0, -0.1), head=(-0.02, 0.12, 0.10), eR=OUT_R, eL=(0.1, -0.7, -0.8), Rh=GUN, Lh=PUMP, walk=0.6)


def foot(side, x, y, up=0.0, toes=0.0, out=None): return (x, side * y, 4 + up, toes, side * 0.14 if out is None else side * out)
def fr(*a, **k): return foot(1, *a, **k)
def fl(*a, **k): return foot(-1, *a, **k)


def clips(m):
    # --- Between attacks: he walks, slapping the baton into his palm ---
    c = m.clip('Stand', 1.6, True)
    c(0.0, 'fall', bat=(11, 9, 27), dir=(0.45, -0.45, 0.8), L=(13.5, -5.5, 20.5), Lo=1, eL=(-0.3, -1, -0.3), hips=(0, 0, 0), yaw=0.0, head=(-0.16, 0, 0), lean=0.03)
    c(0.22, 'kick', bat=(11.5, 9.5, 23), dir=(0.12, -0.98, -0.02), L=(13.5, -6, 20.2))
    c(0.30, bat=(11.5, 9.5, 22.6), dir=(0.12, -0.98, -0.05), L=(13.5, -6, 19.4), hips=(0, 0, -0.5))
    c(0.55, bat=(11.5, 9.5, 23), dir=(0.12, -0.98, 0.0), L=(13.5, -6, 20.4))
    c(0.80, 'fall', bat=(11, 9.5, 27), dir=(0.5, -0.4, 0.8), yaw=0.07, head=(-0.18, 0.16, 0), lean=0.05, hips=(0, 0, 0))
    c(1.02, 'kick', bat=(11.5, 9.5, 23), dir=(0.12, -0.98, -0.02), L=(13.5, -6, 20.2))
    c(1.10, bat=(11.5, 9.5, 22.6), dir=(0.12, -0.98, -0.05), L=(13.5, -6, 19.4), hips=(0, 0, -0.5))
    c(1.35, bat=(11.5, 9.5, 23), dir=(0.12, -0.98, 0.0), L=(13.5, -6, 20.4), yaw=-0.04, head=(-0.16, -0.12, 0))

    # --- Rings: arms crossed and a boot drawn up, then the stamp, arms flung wide, and the ring goes out ---
    for name, s in (('RingR', 1), ('RingL', -1)):
        up, on = ('fR', 'fL') if s > 0 else ('fL', 'fR'); c = m.clip(name, 0.9, True)
        c(0.0, 'kick', hips=(1.5, -s * 0.5, -4.5), yaw=0, roll=0, lean=-0.06, head=(-0.30, 0, 0), R=(1, 33, 36), L=(1, -33, 36), bat=(1, 33, 36), dir=(0.15, 0.72, 0.68), Lo=1, eR=(-0.5, 0.2, -0.8), eL=(-0.5, -0.2, -0.8), glow=1, walk=0.5)
        c(0.0, None, **{up: foot(s, 8.5, 9.5, 0, 0, 0.2), on: foot(-s, -5, 8, 0, 0, 0.3)})
        c(0.07, hips=(0.5, -s * 0.5, -6), lean=-0.24, head=(-0.42, 0, 0), bat=(-4, 34, 39), dir=(-0.1, 0.72, 0.69), L=(-4, -34, 39))
        c(0.28, hips=(0, 0, -4), lean=-0.16, head=(-0.34, 0, 0), bat=(-2, 33, 35), dir=(0.1, 0.8, 0.6), L=(-2, -33, 35), glow=0.8)
        c(0.42, None, bat=(9, 20, 25), dir=(0.5, 0.3, 0.8), L=(9, -20, 25), lean=0.12, hips=(0, 0, -3), head=(0.02, 0, 0), eR=(-0.2, 1, -0.4), eL=(-0.2, -1, -0.4))
        c(0.46, None, **{up: foot(s, 6, 9), on: foot(-s, -3, 7.5)})
        c(0.62, bat=(13, -5.5, 27), dir=(0.15, -0.55, 0.82), L=(14.5, 5.5, 25), Lo=0, lean=0.38, hips=(-1, -s * 1.5, -5.5), head=(0.22, 0, 0), roll=-s * 0.04, glow=0.7)
        c(0.62, None, **{up: foot(s, 1, 8, 1, 0.3), on: foot(-s, -1, 6)})
        c(0.80, 'hit', bat=(11, -7.5, 31), dir=(0.05, -0.5, 0.86), L=(12.5, 7.5, 29), lean=0.10, hips=(-0.5, -s * 2.5, 1.5), head=(-0.02, 0, 0), roll=-s * 0.09, glow=1)
        c(0.79, 'hit', **{up: foot(s, 7.5, 8, 13, 0.45), on: foot(-s, -1, 5.5)})

    # --- The shotgun off his back and on again: the baton to his belt, a hand over the shoulder ---
    c = m.clip('GunOut', 0.75)
    c(0.0, None, L=(6, -13, 22))
    c(0.20, None, **HUNG, yaw=-0.26, lean=0.08, eR=(0.1, 0.5, -0.8), head=(-0.1, -0.1, 0), L=(-2, -17, 21))
    c(0.21, None, Rh=FREE, R=(-1, -13.5, 19.5))
    c(0.30, None, R=(8, 13, 36), eR=(0.4, 1, 0.2), yaw=0.1)
    c(0.42, None, Rh=FREE, R=(-12, 8.5, 33), eR=(0.5, 0.7, 0.7), yaw=0.34, lean=0.0, **SLUNG, L=(8, -11, 24))
    c(0.43, None, Rh=GUN)
    c(0.52, None, gun=(-6, 13, 45), aim=(-0.35, -0.15, 0.95), gup=(-0.9, 0.2, -0.3), eR=(0.4, 0.9, 0.5), hips=(0, 0, -1), yaw=0.42, L=(16, -6, 30))
    c(0.61, None, gun=(6, 13, 37), aim=(0.62, -0.12, 0.78), gup=(-0.75, 0.05, 0.65), yaw=0.55)
    c(0.62, None, Lh=PUMP)
    c(0.75, None, **AIMED, **{k: v for k, v in BRACED.items() if k not in ('Rh', 'Lh')})

    c = m.clip('GunAway', 0.75)
    c(0.0, None, **AIMED, **BRACED)
    c(0.13, None, gun=(6, 13, 36), aim=(0.6, -0.12, 0.8), gup=(-0.75, 0.05, 0.65), yaw=0.5, Lh=FREE, L=(17, -4, 32))
    c(0.24, None, gun=(-6, 13, 45), aim=(-0.35, -0.15, 0.95), gup=(-0.9, 0.2, -0.3), eR=(0.4, 0.9, 0.5), yaw=0.4, L=(8, -14, 24))
    c(0.36, 'kick', **SLUNG, eR=(0.5, 0.7, 0.7), yaw=0.32, lean=0.04, hips=(0, 0, -1), **HUNG)
    c(0.37, None, Rh=FREE, R=(-12, 8.5, 33))
    c(0.47, None, R=(8, 13, 34), yaw=0.0, eR=(0.2, 1, 0))
    c(0.57, None, R=(-1, -13.5, 19.5), yaw=-0.26, eR=(0.1, 0.5, -0.8), **HUNG)
    c(0.58, None, Rh=BATON)
    c(0.75, None, **CARRY, yaw=0, lean=0.03, hips=(0, 0, 0), eR=REST['eR'], eL=REST['eL'], L=REST['L'], head=REST['head'], fR=REST['fR'], fL=REST['fL'], walk=1)

    # --- Fan: at the shoulder, fired, the kick through his whole back, the pump racked, sighted again ---
    c = m.clip('Fan', 0.8, True)
    c(0.0, 'kick', **AIMED, **BRACED, pump=0)
    c(0.04, None, gun=F(0.5, 9.2, 32), aim=F(1, -0.12, 0.34), hips=(-4, 0.5, -4), lean=-0.12, yaw=0.72, head=(-0.14, 0.1, 0.05))
    c(0.13, None, gun=F(3.5, 8.8, 31.2), aim=F(1, -0.14, 0.16), hips=(-3, 0.3, -4), lean=0.02, yaw=0.66)
    c(0.20, 'kick', gun=F(4.5, 9.4, 28.5), aim=F(0.92, -0.26, 0.40), gup=F(-0.35, 0.35, 0.87), pump=0, hips=(-2, 0, -3.5), lean=0.06, head=(0.06, 0.2, 0.06))
    c(0.28, None, gun=F(5.5, 9.8, 29.5), aim=F(0.90, -0.28, 0.46), pump=1, yaw=0.78, roll=0.05)
    c(0.33, 'kick', pump=1)
    c(0.40, None, gun=F(4.5, 9.4, 28.5), aim=F(0.93, -0.25, 0.32), gup=F(-0.2, 0.25, 0.95), pump=0, yaw=0.60, roll=0.0)
    c(0.54, None, **AIMED, hips=(0.2, 0, -3.2), lean=0.17, yaw=0.62, head=(0.0, 0.1, 0.14))
    c(0.74, None, gun=F(6.7, 8.6, 30.5), aim=F(1, -0.16, 0.0), hips=(0.5, 0, -3.4), lean=0.18)

    # --- Spiral: shotgun out in one hand, the baton in the other, turning on his heel step by step ---
    SPREAD = dict(gun=F(0, 21, 31.5), aim=F(0.05, 1, 0.02), gup=F(0, 0, 1), bat=F(0, -22, 31.5), dir=F(-0.05, -1, 0.02), Rh=GUN, Lh=BATON, eR=(-0.6, 0, -0.8), eL=(0.4, 0, -0.9))
    c = m.clip('BothOut', 0.7)
    c(0.0, None, L=(6, -13, 22))
    c(0.14, None, bat=(14, -2, 24), dir=(0.3, -0.6, 0.75), L=(14, -4, 21), yaw=-0.1)
    c(0.15, None, Lh=BATON, Rh=FREE, R=(14, 0, 25))
    c(0.36, None, Rh=FREE, R=(-12, 8.5, 33), eR=(0.5, 0.7, 0.7), yaw=0.34, **SLUNG, bat=(12, -15, 24), dir=(0.6, -0.6, 0.5))
    c(0.37, None, Rh=GUN)
    c(0.47, None, gun=(-6, 14, 45), aim=(-0.35, 0.2, 0.92), gup=(-0.9, 0.2, -0.3), eR=(0.4, 0.9, 0.5), yaw=0.2, hips=(0, 0, 1))
    c(0.70, None, **{k: v for k, v in SPREAD.items() if k not in ('Rh', 'Lh')}, yaw=-0.1, hips=(0, 0, -3), lean=0.05, glow=1, head=(-0.1, 0, 0))

    c = m.clip('BothAway', 0.7)
    c(0.0, None, **SPREAD, hips=(0, 0, -2), glow=1)
    c(0.18, None, gun=(-6, 14, 45), aim=(-0.35, 0.2, 0.92), gup=(-0.9, 0.2, -0.3), eR=(0.4, 0.9, 0.5), yaw=0.3, bat=(10, -17, 25), dir=(0.6, -0.5, 0.6), hips=(0, 0, 0))
    c(0.32, 'kick', **SLUNG, eR=(0.5, 0.7, 0.7), yaw=0.34)
    c(0.33, None, Rh=FREE, R=(-12, 8.5, 33))
    c(0.50, None, R=(14, 0, 25), bat=(14, -2, 24), dir=(0.5, -0.2, 0.85), yaw=-0.06, eR=REST['eR'])
    c(0.51, None, Rh=BATON, Lh=FREE, L=(14, -4, 21))
    c(0.70, None, **CARRY, L=REST['L'], yaw=0, lean=0.03, glow=0.6, eL=REST['eL'])

    turn = 2 * pi / 2.7; c = m.clip('Spin', turn, True, spin=6.5); steps = 8
    c(0.0, None, **SPREAD, glow=1, walk=0, head=(-0.12, 0.34, 0))
    for i in range(steps):
        t = turn * i / steps; k = (-1) ** i
        c(t, 'fall', hips=(0.6 * k, 1.0 * k, -2.0), roll=0.05 * k, lean=0.10, yaw=0.05 * k)
        c(t + turn / steps * 0.45, None, hips=(0, 0, -4.0), roll=0.0, lean=0.14)
        c(t, None, gun=F(0.8 * k, 21, 32.5 + 1.2 * k), aim=F(0.05, 1, 0.06 * k), bat=F(-0.8 * k, -22, 32.5 - 1.2 * k), dir=F(-0.05, -1, -0.06 * k))
    n = 48
    for i in range(n):  # (each boot planted on the turning floor, then lifted round ahead of him)
        t = turn * i / n; row = {}
        for s, name in ((1, 'fR'), (-1, 'fL')):
            q = (t / turn * steps / 2 + (0.0 if s > 0 else 0.5)) % 1.0; reach = 2.7 * turn / (steps / 2) * 0.62  # how far it's turned past while planted
            if q < 0.62: a = reach * (0.5 - q / 0.62); up = 0.0
            else: k = (q - 0.62) / 0.38; k = k * k * (3 - 2 * k); a = reach * (-0.5 + k); up = 5.0 * math.sin(pi * (q - 0.62) / 0.38)
            b = s * pi / 2 + a; row[name] = (9.0 * math.cos(b), 9.0 * math.sin(b), 4 + up, 0.05 * up, a + s * 0.25)
        c(t, 'line', **row)

    # --- The searchlight: he calls the tower, points you out, then whirls a net over his head and throws it ---
    c = m.clip('Radio', 1.2)
    c(0.0, None, L=(6, -13, 22), prop=(1, -13, 20), pdir=(0.9, -0.3, 0), eL=(-0.2, -1, -0.4))
    c(0.13, None, L=(1, -13.5, 20), prop=(1, -13, 20), lean=0.08, head=(0.12, -0.25, 0), eL=(-0.6, -0.8, 0))
    c(0.14, None, held='radio')
    c(0.32, None, L=(10, -7.5, 39.5), prop=(10, -6.5, 40.5), pdir=(0.75, 0.6, 0), eL=(0.2, -1, -0.5), head=(-0.2, -0.22, -0.12), yaw=0.1, lean=-0.04)
    c(0.46, None, bat=(8, 18, 33), dir=(0.35, 0.3, 0.9), eR=(-0.2, 1, -0.5), head=(-0.28, -0.2, -0.1))
    c(0.62, None, bat=(12, 17, 28), dir=(0.75, 0.2, 0.6), head=(-0.12, -0.22, -0.12), hips=(0, 0, -0.6))
    c(0.80, None, bat=(7, 18, 36), dir=(0.2, 0.3, 0.93), head=(-0.3, -0.18, -0.1), hips=(0, 0, 0))
    c(0.98, None, bat=(7, 18, 35), L=(10, -7.5, 39.5), prop=(10, -6.5, 40.5), yaw=0.1)
    c(1.18, None, L=(1, -13.5, 20), prop=(1, -13, 20), pdir=(0.9, -0.3, 0), bat=(16, 14, 34), dir=(0.9, 0.0, 0.42), yaw=-0.12)
    c(1.19, None, held=None)

    POINT = dict(yaw=-0.42, lean=0.12, hips=(1.5, 0, -2), bat=F(23, 7, 33), dir=F(1, -0.08, 0.06), eR=(-0.1, 0.7, -0.7), L=(-1, -15.5, 20), eL=(-0.5, -1, 0.1), fR=fr(7, 7.5), fL=fl(-6, 8, out=0.6), head=(-0.08, 0.0, 0), glow=1, walk=0.7)
    c = m.clip('Point', 2.0, True)
    c(0.0, 'kick', **POINT)
    c(0.10, None, bat=F(25.5, 6.5, 33.5), hips=(3, 0, -2.6), lean=0.2)
    c(0.40, None, bat=F(22, 7.5, 32.5), hips=(1.5, 0, -2), lean=0.12)
    c(1.0, None, bat=F(22.5, 7, 34), dir=F(1, -0.1, 0.14), yaw=-0.38, head=(-0.12, -0.05, 0.04))
    c(1.55, None, bat=F(18, 9, 34), dir=F(0.9, 0, 0.42), lean=0.06, hips=(0.5, 0, -1.6), yaw=-0.34)
    c(1.86, 'hit', bat=F(16, 10, 35), dir=F(0.85, 0, 0.52), lean=0.02, hips=(0, 0, -1.4))

    c = m.clip('NetWind', 0.6)
    c(0.0, None, **dict(POINT, L=(-4, -14, 20), prop=(-4, -14, 18), pdir=(-0.3, -0.2, -1), eL=(-0.8, -0.8, 0)), held='net')
    ring = [(0.16, 0.0), (0.205, 1.57), (0.25, 3.14), (0.295, 4.71), (0.34, 6.28), (0.385, 7.85), (0.43, 9.42), (0.475, 11.0)]
    for t, a in ring: c(t, 'line', L=(3 + 2.5 * math.cos(a), -9 + 2.5 * math.sin(a), 51), prop=(3 + 15 * math.cos(a), -9 + 15 * math.sin(a), 53), pdir=(math.cos(a), math.sin(a), 0.12), hips=(0.5 * math.cos(a), 0.5 * math.sin(a), -1), eL=(0.3, -1, 0.3))
    c(0.20, None, yaw=-0.25, lean=-0.02, bat=F(21, 9, 32), dir=F(1, -0.05, 0.12))
    c(0.60, None, L=(-9, -15, 47), prop=(-22, -20, 47), pdir=(-0.9, -0.35, 0.1), yaw=-0.70, lean=-0.26, hips=(-3, 0, -2), bat=F(19, 12, 31), dir=F(0.95, 0.2, 0.2), fL=fl(-2, 8, 5, 0.2), fR=fr(5, 8))

    c = m.clip('NetThrow', 0.9)
    c(0.0, 'hit', **dict(POINT, L=(-9, -15, 47), prop=(-22, -20, 47), pdir=(-0.9, -0.35, 0.1), yaw=-0.70, lean=-0.26, hips=(-3, 0, -2), bat=F(19, 12, 31), dir=F(0.95, 0.2, 0.2), fL=fl(-2, 8, 5, 0.2), fR=fr(5, 8)), held='net', Lo=0)
    c(0.05, 'kick', L=(16, -8, 45), prop=(34, -5, 44), pdir=(1, 0.1, 0), yaw=0.1, lean=0.2, fL=fl(11, 7), hips=(3, 0, -3))
    c(0.06, None, held=None, Lo=1)
    c(0.16, None, L=(21, -5, 26), yaw=0.42, lean=0.42, hips=(5, 0, -5), bat=F(-6, 21, 27), dir=F(-0.5, 0.5, 0.7), head=(-0.2, 0, 0))
    c(0.40, None, L=(22, -6, 27), yaw=0.36, lean=0.32, hips=(4, 0, -4), fL=fl(11, 7))
    c(0.44, 'kick', Lo=0)
    c(0.56, None, L=(6, -15, 25), yaw=-0.30, lean=-0.08, hips=(-1, 0, -3), bat=F(6, 18, 26), dir=F(0.6, 0.3, 0.7))  # (it closes: he hauls it in)
    c(0.90, None, **{k: v for k, v in POINT.items()})

    # --- Cross: the run, a leap with the baton over his head, down into the floor as he lands; held there while it pours out ---
    def runs(s, t, gait, reach, lift):
        """A running boot at its place in the round: down and back, kicked up behind, through."""
        q = (t / gait + (0 if s > 0 else 0.5)) % 1.0
        if q < 0.4: k = q / 0.4; return (reach * (1 - 2 * k), s * 5.5, 4 + 2.0 * max(0, k - 0.7) / 0.3, 0.9 * max(0, k - 0.55), s * 0.08)
        k = (q - 0.4) / 0.6; e = k * k * (3 - 2 * k); return (reach * (-1 + 2 * e), s * 5.5, 6 + lift * math.sin(pi * k) - 2 * k, 0.9 * (1 - k) - 0.5 * math.sin(pi * k) * k, s * 0.08)
    c = m.clip('Cross', 3.0, True, run=lambda t: 165 * min(1, t / 0.12) if t < 0.94 else 0.0)
    c(0.0, None, hips=(2, 0, -3), lean=0.42, yaw=0.0, head=(-0.1, 0, 0), bat=(9, 14, 25), dir=(0.5, 0.2, 0.8), L=(10, -13, 25), Rh=BATON, Lh=FREE, walk=0, glow=0.8, eR=REST['eR'], eL=REST['eL'], roll=0)
    for i in range(18):
        t = 0.04 + i * 0.04; c(t, 'line', fR=runs(1, t, 0.40, 12, 8), fL=runs(-1, t, 0.40, 12, 8))
    for i in range(8): t = 0.05 + i * 0.1; c(t, None, hips=(3, 0, -3.5 + 1.5 * (i % 2))) if t < 0.66 else None
    c(0.12, None, lean=0.55, yaw=0.25, bat=(-9, 19, 24), dir=(-0.85, 0.35, 0.2), L=(17, -10, 28), eL=(0, -1, -0.4), eR=(-0.7, 0.8, 0.2))
    c(0.32, None, yaw=-0.12, bat=(-7, 20, 25), dir=(-0.8, 0.45, 0.35), L=(-6, -17, 24))
    c(0.52, None, yaw=0.22, bat=(-9, 19, 25), dir=(-0.8, 0.35, 0.4), L=(16, -10, 29), lean=0.5)
    c(0.66, None, hips=(2, 0, -5), lean=0.34, L=(9, -4, 40), bat=(4, 9, 41), dir=(-0.4, 0.2, 0.9), eR=(0.4, 1, 0.2), eL=(0.4, -1, 0.2), yaw=0.05)
    c(0.67, None, Lh=POMMEL)
    c(0.76, None, fR=fr(-8, 6, 5, 0.7), fL=fl(5, 6, 6, -0.1))
    c(0.86, 'hit', hips=(0, 0, 9), lean=-0.30, bat=(-1, 2.5, 54), dir=(-0.80, 0.0, 0.45), head=(-0.3, 0, 0), yaw=0, glow=1)
    c(0.86, 'hit', fR=fr(-9, 6, 13, 0.8), fL=fl(4, 6, 12, -0.2))
    c(1.0, 'kick', hips=(3, 0, -8), lean=0.74, bat=F(20, 1, 18.5), dir=F(0.28, 0, -0.96), head=(0.32, 0, 0), eR=(0.1, 1, 0.1), eL=(0.1, -1, 0.1))
    c(1.0, None, fR=(-11, 8, 5, 0.75, 0.2), fL=fl(12, 8, out=0.2))
    c(1.06, None, hips=(4, 0, -10), lean=0.86, bat=F(20.5, 1, 17), head=(0.40, 0, 0))
    c(1.22, None, hips=(3, 0, -8.5), lean=0.70, bat=F(20, 1, 19), dir=F(0.22, 0, -0.97), head=(0.12, 0, 0))
    c(1.70, None, hips=(2.5, 0, -8), lean=0.62, bat=F(19.5, 1, 19.5), dir=F(0.18, 0, -0.98), head=(-0.14, 0.1, 0))
    c(2.40, None, hips=(3, 0, -8.5), lean=0.66, bat=F(20, 1, 19), dir=F(0.22, 0, -0.97), head=(-0.10, -0.12, 0), fR=(-11, 8, 5, 0.75, 0.2), fL=fl(12, 8, out=0.2))
    c(2.62, None, hips=(4, 0, -9.5), lean=0.74, bat=F(20.5, 1, 18), dir=F(0.28, 0, -0.96), head=(0.1, 0, 0), glow=1)
    c(2.66, None, Lh=FREE, L=(16, -5, 22))
    c(2.84, None, hips=(2, 0, -4), lean=0.36, bat=(14, 9, 28), dir=(0.55, 0.0, 0.8), L=(14, -10, 22), fR=fr(-6, 7), fL=fl(8, 7))
    c.shake(1.05, 2.6, 'hips', (0.35, 0.35, 0.2), 0.07); c.shake(1.05, 2.6, 'bat', (0.4, 0.4, 0.2), 0.06); c.shake(1.05, 2.6, 'roll', 0.02, 0.08)

    # --- Gas: the gun held off in his left, cans from his belt, wound right back and hurled over the top ---
    LOW = dict(gun=(8, -13, 24), aim=(0.55, -0.55, 0.55), gup=(-0.4, 0.3, 0.8))
    c = m.clip('GasThrow', 1.0)
    c(0.0, None, **AIMED, **BRACED)
    c(0.02, None, Rh=FREE, R=F(6.5, 8.6, 30.5))
    c(0.15, None, R=(-6, 13.5, 19), eR=(-0.8, 0.8, 0.2), gun=(4, -9, 27), aim=(0.75, -0.4, 0.5), gup=(-0.4, 0.3, 0.8), yaw=0.55, lean=0.2, hips=(-1, 0, -5), head=(0.0, -0.2, 0), prop=(-6, 13.5, 19), pdir=(0, 0, 1))
    c(0.16, None, held='cans')
    c(0.33, 'hit', R=(-15, 16, 46), prop=(-15, 16, 46), pdir=(-0.5, 0.2, 0.85), eR=(-0.2, 1, -0.2), yaw=0.85, roll=0.10, lean=-0.30, hips=(-5, 1, -3), head=(-0.3, -0.35, 0), fL=fl(11, 7, 9, -0.35), gun=(6, -11, 27), aim=(0.6, -0.6, 0.55))
    c(0.45, 'kick', R=(13, 11, 50), prop=(15, 11, 51), pdir=(0.8, 0, 0.6), eR=(0.0, 1, -0.2), yaw=-0.20, roll=-0.04, lean=0.22, hips=(3, 0, -3), head=(-0.15, 0, 0), fL=fl(14, 7))
    c(0.46, None, held=None, Ro=1)
    c(0.57, None, R=(20, -5, 22), eR=(0.1, 1, 0), yaw=-0.55, lean=0.62, hips=(6, 0, -6), head=(-0.25, 0.1, 0), fR=fr(-8, 8, 3, 0.7), gun=(-3, -12, 27), aim=(0.3, -0.8, 0.5))
    c(0.72, None, R=(17, 2, 22), yaw=-0.30, lean=0.40, hips=(3, 0, -5))
    c(0.80, None, Ro=0)
    c(0.88, None, R=F(5.5, 9.4, 29), gun=F(5.5, 9.4, 29), aim=F(0.9, -0.2, 0.35), gup=F(-0.2, 0.2, 0.95))
    c(0.89, None, Rh=GUN)
    c(1.0, None, **AIMED, **BRACED)

    # --- The riot shield: slammed down in front of him, the shotgun fired over its rim ---
    SHIELD = dict(L=F(19, -5, 25), eL=(0, -1, -0.5), Lh=FREE); CROUCH = dict(hips=(-1.5, 0, -6), lean=0.26, yaw=-0.08, head=(-0.05, 0, 0.0), fR=fr(-8, 8, out=0.6), fL=fl(8, 8), Rh=GUN, walk=0.7, eR=(-0.1, 1, 0.1))
    RESTED = dict(gun=F(8, 11, 43.5), aim=F(1, -0.18, 0.02), gup=F(0, 0, 1))
    c = m.clip('ShieldUp', 0.6)
    c(0.0, None, **AIMED, **dict(BRACED, Lh=FREE), L=F(6, -16, 34), lift=0)
    c(0.0, None, lift=16)
    c(0.14, 'hit', L=F(12, -9, 44), lift=20, hips=(-1, 0, 1), yaw=0.15, lean=-0.1, gun=F(4, 15, 32), aim=F(0.75, 0.2, 0.6), fL=fl(9, 7, 5, -0.2))
    c(0.24, 'kick', L=F(19, -5, 24), lift=0, hips=(2, 0, -7.5), yaw=-0.12, lean=0.40, fL=fl(9, 8), head=(0.1, 0, 0))
    c(0.36, None, hips=(-1, 0, -6), lean=0.28)
    c(0.60, None, **dict(SHIELD, **CROUCH), gun=F(3, 14, 32), aim=F(0.55, -0.02, 0.83), gup=F(-0.83, 0, 0.55))

    c = m.clip('Guard', 1.4, True)
    c(0.0, 'kick', **SHIELD, **CROUCH, **RESTED, pump=0)
    c(0.04, None, gun=F(1.5, 12, 45), aim=F(1, -0.12, 0.36), hips=(-4, 0, -6), lean=0.08, yaw=0.10, L=F(18, -5, 25.5))
    c(0.14, None, gun=F(4, 11.6, 44), aim=F(1, -0.15, 0.2), hips=(-3, 0, -6.5), lean=0.18)
    c(0.34, None, gun=F(2, 14, 32), aim=F(0.5, -0.02, 0.86), gup=F(-0.86, 0, 0.5), hips=(-2, 0, -8.5), lean=0.34, yaw=0.12, head=(0.08, 0.1, 0), pump=0, L=F(19, -5, 24))
    c(0.46, 'fall', gun=F(2, 14, 34.5), aim=F(0.45, -0.02, 0.89), pump=0)
    c(0.54, 'fall', gun=F(2.5, 14, 29.5), pump=1, hips=(-2, 0, -9))
    c(0.63, None, gun=F(2, 14, 33), aim=F(0.5, -0.02, 0.86), pump=0, hips=(-2, 0, -8))
    c(0.95, None, gun=F(2.5, 13.6, 34), aim=F(0.55, -0.04, 0.83), gup=F(-0.83, 0, 0.55), hips=(-2, 0, -8), yaw=0.06, head=(0.02, 0, 0))
    c(1.15, None, **RESTED, hips=(-0.5, 0, -5), lean=0.24, yaw=-0.08)
    c(1.32, None, gun=F(8.4, 11, 43.2), aim=F(1, -0.18, 0.0), hips=(0, 0, -5), lean=0.30, head=(0.02, 0.05, 0.08))

    # --- The baton charge: he paws the floor like a bull, goes, cutting left and right, and digs his heels in ---
    c = m.clip('ChargeUp', 0.9)
    c(0.10, None, lean=0.2, hips=(1, 0, -3), bat=(2, 20, 30), dir=(-0.1, 0.4, 0.9), L=(13, -13, 24), yaw=0.2, fL=fl(8, 8), fR=fr(-3, 7.5))
    c(0.28, None, lean=0.62, hips=(1, 0, -7), yaw=0.55, bat=(-13, 18, 32), dir=(-0.75, 0.35, 0.55), eR=(-0.6, 1, 0.2), L=F(19, -9, 12), head=(-0.2, -0.3, 0), eL=(0.2, -1, 0.2), walk=0, glow=1)
    c(0.28, None, fR=fr(-3, 8, 5, 0.2)); c(0.35, None, fR=fr(-13, 8, 0.5, 0.45)); c(0.44, None, fR=fr(-2, 8, 6, 0.2)); c(0.52, None, fR=fr(-14, 8, 0.5, 0.5)); c(0.62, None, fR=fr(-11, 8, 0.8, 0.5))
    c(0.35, None, hips=(2, 0, -6)); c(0.44, None, hips=(0, 0, -7.5)); c(0.52, None, hips=(2, 0, -6.5))
    c(0.74, 'hit', lean=0.74, hips=(-4, 0, -9.5), yaw=0.70, bat=(-16, 16, 34), dir=(-0.85, 0.25, 0.45), L=F(17, -9, 10), head=(-0.3, -0.4, 0))
    c(0.90, None, lean=0.72, hips=(5, 0, -4), yaw=0.35, bat=(-8, 21, 30), dir=(-0.6, 0.7, 0.4), L=(13, -13, 27), fL=(9, -6, 4, 0, 0), fR=(-12, 6, 6, 0.8, 0), head=(-0.35, -0.2, 0))
    c.shake(0.55, 0.78, 'hips', (0.4, 0.4, 0.2), 0.06)

    c = m.clip('ChargeRun', 0.44, True, run=lambda t: 340.0)
    c(0.0, None, lean=0.72, yaw=0.42, bat=(-6, 23, 31), dir=(-0.45, 0.85, 0.35), eR=(-0.5, 0.6, -0.2), L=(16, -9, 27), eL=(0, -1, -0.3), hips=(4, 0, -5), head=(-0.42, -0.2, 0), walk=0, glow=1, roll=0.05)
    c(0.07, None, bat=(12, 21, 29), dir=(0.55, 0.8, 0.05), hips=(4, 0, -6))
    c(0.13, None, bat=(20, 1, 26), dir=(0.35, -0.92, -0.05), yaw=-0.15)
    c(0.20, None, bat=(12, -9, 28), dir=(-0.45, -0.85, 0.2), yaw=-0.42, L=(-8, -17, 25), hips=(4, 0, -3), roll=-0.05, eR=(0.1, 1, 0.1))
    c(0.28, None, bat=(19, -2, 27), dir=(0.5, -0.85, 0.0), hips=(4, 0, -6))
    c(0.34, None, bat=(16, 17, 28), dir=(0.7, 0.7, 0.05), yaw=0.15, L=(4, -17, 25))
    c(0.40, None, bat=(-1, 23, 30), dir=(-0.2, 0.95, 0.25), hips=(4, 0, -3.5))
    for i in range(22): t = i * 0.02; c(t, 'line', fR=runs(1, t, 0.44, 15, 10), fL=runs(-1, t, 0.44, 15, 10))

    c = m.clip('Skid', 0.8, run=lambda t: 340.0 * max(0.0, 1 - t / 0.05))
    c(0.0, 'kick', lean=0.60, yaw=0.2, hips=(3, 0, -5), bat=(-4, 22, 31), dir=(-0.4, 0.85, 0.35), L=(12, -13, 27), fR=fr(6, 7, 3, -0.3), fL=fl(11, 7, 1, -0.3), head=(-0.3, 0, 0), walk=0, glow=1)
    c(0.10, None, lean=-0.40, yaw=-0.55, roll=-0.08, hips=(-7, 0, -8), bat=(10, 24, 40), dir=(0.45, 0.6, 0.65), L=(6, -26, 38), Lo=1, fR=fr(9, 8, 1, -0.35, 0.9), fL=fl(13, 8, 1, -0.35, -0.5), head=(-0.1, 0.4, 0), eR=(-0.4, 0.6, -0.5), eL=(-0.4, -0.6, -0.5))
    c(0.28, None, lean=-0.28, yaw=-0.5, hips=(-6, 0, -8.5), bat=(9, 25, 38), L=(5, -25, 35), fR=fr(9, 8, 0, 0, 0.9), fL=fl(13, 8, 0, 0, -0.5))
    c(0.46, None, lean=0.34, yaw=-0.1, roll=0, hips=(2, 0, -7), bat=(12, 17, 25), dir=(0.8, 0.2, 0.3), L=(12, -14, 22), Lo=0, head=(0.1, 0.1, 0))
    c(0.80, None, lean=0.03, yaw=0, hips=(0, 0, 0), **CARRY, L=REST['L'], fR=REST['fR'], fL=REST['fL'], head=REST['head'], walk=1, glow=0.6, eR=REST['eR'], eL=REST['eL'])

    # --- The last stand: the stamp that sends a ring out, weapons crossed, then both thrust out along two of the four streams ---
    BOTH = dict(gun=F(11, 21, 31), aim=F(0.7071, 0.7071, 0), gup=F(0, 0, 1), bat=F(11.5, -21.5, 31), dir=F(0.7071, -0.7071, 0), Rh=GUN, Lh=BATON, eR=(-0.3, 0.6, -0.8), eL=(-0.3, -0.6, -0.8), glow=1)
    STAND = dict(hips=(0, 0, -6), yaw=0, lean=0.16, head=(-0.2, 0, 0), fR=fr(-3, 12, out=0.5), fL=fl(-3, 12, out=0.5), walk=0.3)
    c = m.clip('LastStand', 3.2, True)
    c(0.0, 'kick', gun=(2, 24, 38), aim=(0.1, 0.5, 0.86), gup=(-0.9, 0, 0.1), bat=(2, -24, 38), dir=(0.1, -0.5, 0.86), Rh=GUN, Lh=BATON, glow=1, hips=(1, 0, -6.5), lean=-0.12, head=(-0.4, 0, 0), fR=fr(5, 11, out=0.4), fL=fl(-4, 10, out=0.4), walk=0.2, eR=(-0.4, 0.5, -0.7), eL=(-0.4, -0.5, -0.7), yaw=0, roll=0)
    c(0.10, None, hips=(0, 0, -8), lean=-0.24, gun=(-3, 25, 39), bat=(-3, -25, 39))
    c(0.34, None, hips=(0, 0, -4), lean=0.06, fR=fr(5, 11, out=0.4), fL=fl(-4, 10, out=0.4), head=(-0.1, 0, 0))
    c(0.46, None, fL=fl(0, 10, 4)); c(0.58, None, fL=fl(-3, 12, out=0.5), fR=fr(4, 11)); c(0.68, None, fR=fr(1, 11, 4)); c(0.80, None, fR=fr(-3, 12, out=0.5))
    c(0.56, None, gun=(13, 7, 27), aim=(0.05, -0.62, 0.78), gup=(-0.9, 0, 0), bat=(15, -7, 27), dir=(0.05, 0.62, 0.78), lean=0.34, hips=(-1, 0, -6), head=(0.15, 0, 0), eR=(-0.2, 1, -0.2), eL=(-0.2, -1, -0.2))
    c(0.86, 'hit', gun=(9, 9, 28), aim=(0.05, -0.55, 0.83), bat=(11, -9, 28), dir=(0.05, 0.55, 0.83), lean=0.42, hips=(-2, 0, -8), head=(0.2, 0, 0))
    c(1.0, 'over', **BOTH, **STAND)
    c(1.10, None, hips=(-1.5, 0, -7), lean=0.06)
    c(1.9, None, hips=(0, 0, -6.5), lean=0.20, head=(-0.3, 0.1, 0), gun=F(11, 21, 31), bat=F(11.5, -21.5, 31))
    c(2.7, None, **BOTH, **dict(STAND, lean=0.26, hips=(0.5, 0, -7), head=(-0.3, -0.1, 0)))
    c(2.80, None, **BOTH, fR=fr(-3, 12, out=0.5), fL=fl(-3, 12, out=0.5))
    c(2.96, 'hit', gun=(9, 12, 30), aim=(0.3, -0.3, 0.9), gup=(-0.9, 0, 0.1), bat=(9, -12, 30), dir=(0.3, 0.3, 0.9), hips=(-0.5, -2, -1.5), lean=0.22, head=(0, 0, 0))
    c(3.05, 'hit', fR=fr(6, 10, 12, 0.4), fL=fl(-3, 9))
    for w, a in (('gun', 0.55), ('bat', 0.45), ('hips', (0.5, 0.5, 0.25))): c.shake(1.02, 2.8, w, a, 0.055)
    c.shake(1.02, 2.8, 'yaw', 0.03, 0.07)

    # --- Caught in his own light; reeling ---
    c = m.clip('Blind', 3.0)
    c(0.0, 'kick', L=(12, -10, 30), lean=-0.05)
    c(0.14, None, L=(12, 3, 45), eL=(0.4, -1, 0.1), Lo=1, lean=-0.34, yaw=0.35, hips=(-4, 0, -3), head=(0.28, 0.35, 0.1), bat=(-2, 24, 28), dir=(0.1, 0.8, 0.6), fR=fr(-9, 8, 4, -0.2), fL=fl(2, 7))
    c(0.30, None, fR=fr(-10, 8), hips=(-5, 0, -4))
    for i, (t, k) in enumerate(((0.65, 1), (1.05, -1), (1.45, 1), (1.85, -1), (2.25, 1))):
        c(t, None, L=(12 + k, 3 - k, 45), yaw=0.30 + 0.12 * k, roll=0.07 * k, lean=-0.18 + 0.06 * k, hips=(-4 + k, k, -4), head=(0.30, 0.3 + 0.12 * k, 0.1 * k), bat=(14 if k < 0 else 2, 20, 24 + 3 * k), dir=(0.8, -0.5 * k, 0.3))
    c(2.60, None, L=(13, -4, 40), head=(0.1, 0.4, 0), lean=0.1, yaw=0.1, roll=0); c(2.72, None, head=(0.1, -0.4, 0)); c(2.84, None, head=(0, 0.2, 0))
    c(3.0, None, **{k: REST[k] for k in ('L', 'Lo', 'lean', 'yaw', 'hips', 'head', 'bat', 'dir', 'fR', 'fL', 'eL')})

    c = m.clip('Dazed', 1.5, True)
    for i in range(6):
        t = i * 0.25; a = 2 * pi * i / 6
        c(t, None, head=(0.28 + 0.14 * math.cos(a), 0.30 * math.sin(a), 0.22 * math.cos(a)), roll=0.10 * math.sin(a), yaw=0.14 * math.cos(a), lean=0.20 + 0.10 * math.cos(a), hips=(1.5 * math.cos(a), 2.2 * math.sin(a), -3.5 - 1.0 * math.cos(2 * a)))
    c(0.0, None, bat=(5, 17, 13), dir=(0.75, 0.2, -0.6), L=(5, -18, 13), Lo=1, glow=0.3, fR=fr(-3, 9), fL=fl(3, 9), walk=0.6)
    c(0.75, None, bat=(8, 16, 13), dir=(0.75, 0.0, -0.6), L=(2, -18, 13), glow=0.5)

    phase_changes(m, POINT, BOTH, STAND)
    shows(m)


def shows(m):
    """How he comes (2.9 s, WardenIntro.cs: the cell shuts by 1.3, the padlock at 1.65, it bursts at 2.6) and how he goes (3 s, BossShow.cs: the cell shuts on him at 1.45, crushed at 2.3)."""
    c = m.clip('Spawn', 2.9)
    c(0.0, None, hips=(0, 0, -1.5), lean=0.30, head=(0.50, 0, 0), bat=(3, 17, 17), dir=(0.45, 0.1, -0.88), L=(3, -17, 17), Lo=0, glow=0.0, yaw=0, fR=fr(0, 8), fL=fl(0, 8), walk=0)
    c(1.25, None, hips=(0, 0, -1.2), lean=0.26, head=(0.46, 0, 0))
    c(1.36, 'kick', hips=(0, 0, -2.2), lean=0.34, head=(0.52, 0, 0))                                       # (the door slams)
    c(1.66, None, head=(0.30, 0, 0), lean=0.22, hips=(0, 0, -1.2))
    c(1.84, None, head=(-0.12, 0.0, 0.16), lean=0.10, glow=0.7, bat=(11, 10, 26), dir=(0.45, -0.45, 0.8), L=(13.5, -5.5, 20.5), Lo=1, eL=(-0.3, -1, -0.3), hips=(0, 0, 0))   # (he looks up: a slap into his palm)
    c(1.98, 'kick', bat=(11.5, 9.5, 23), dir=(0.12, -0.98, -0.02), L=(13.5, -6, 19.6), head=(-0.16, 0, 0.16), hips=(0, 0, -0.6))
    c(2.14, None, bat=(11.5, 9.5, 23), dir=(0.12, -0.98, 0.0), L=(13.5, -6, 20.4))
    c(2.46, 'hit', bat=(13, -6, 26), dir=(0.15, -0.55, 0.82), L=(14.5, 6, 24), Lo=0, lean=0.56, hips=(-1, 0, -9), head=(0.40, 0, 0), eR=(-0.2, 1, -0.4), eL=(-0.2, -1, -0.4), glow=0.8, fR=fr(-3, 10), fL=fl(3, 10))  # (wound up, arms crossed)
    c(2.60, 'kick', bat=(-2, 34, 39), dir=(0.05, 0.72, 0.69), L=(-2, -34, 39), Lo=1, lean=-0.32, hips=(1.5, 0, 1.5), head=(-0.55, 0, 0), eR=(-0.5, 0.2, -0.8), eL=(-0.5, -0.2, -0.8), glow=1, fR=fr(-3, 12, out=0.4), fL=fl(5, 12, out=0.4))
    c(2.90, None, bat=(-1, 33, 37), L=(-1, -33, 37), lean=-0.24, hips=(1, 0, -2), head=(-0.48, 0, 0))
    c.shake(2.62, 2.9, 'head', (0.06, 0.12, 0), 0.05); c.shake(2.62, 2.9, 'hips', (0.4, 0.4, 0.2), 0.06)

    c = m.clip('Death', 3.0)
    c(0.0, 'kick', head=(-0.2, 0, 0), lean=0.1)
    c(0.10, None, lean=-0.46, yaw=0.5, roll=0.14, hips=(-6, 0, -3), head=(0.3, 0.6, 0.2), bat=(-6, 25, 34), dir=(-0.2, 0.8, 0.55), L=(8, -25, 36), Lo=1, fR=fr(-10, 8, 3, -0.2), fL=fl(3, 7, 2, -0.2), walk=0, glow=1)
    c(0.24, None, fR=fr(-12, 8), fL=fl(3, 7), hips=(-7, 0, -6), lean=-0.12)
    c(0.52, None, lean=0.30, yaw=-0.25, roll=-0.12, hips=(-3, -1, -5), head=(0.35, -0.3, -0.1), bat=(6, 21, 18), dir=(0.7, 0.4, -0.3), L=(12, 2, 24), glow=0.3)
    KNEEL = dict(hips=(0, 0, -10), lean=0.40, head=(0.34, 0, 0), eR=(-0.1, 1, 0), eL=(-0.1, -1, 0), fL=fl(11, 8), fR=(-13, 8, 5.4, 1.1, 0.1), roll=0, yaw=0)
    c(0.86, 'fall', **KNEEL, L=(12, 2, 22), Lo=0, bat=F(13, 17, 13), dir=F(0.9, 0.4, 0.15), glow=0.1)
    c(0.94, None, hips=(0, 0, -11.5), lean=0.55, head=(0.5, 0, 0))
    c(1.10, None, hips=(0, 0, -10), lean=0.38, head=(0.2, 0, 0), bat=F(14, 18, 9), dir=F(0.85, 0.5, 0.0), glow=0)
    c(1.40, 'hit', head=(-0.30, 0, 0), lean=0.16, L=(14, -8, 24), Lo=1)                                  # (he looks up: the cell's coming down)
    c(1.50, 'kick', head=(-0.10, 0, 0), lean=0.05, hips=(-1.5, 0, -10.5))
    c(1.53, None, Rh=FREE, Ro=1, R=F(15, 17, 14))
    c(1.72, None, R=F(17, 8, 31), L=F(17, -8, 31), Ro=0, Lo=0, eR=(-0.2, 1, -0.5), eL=(-0.2, -1, -0.5), lean=0.18, head=(-0.25, 0, 0), bat=F(14, 18, 5), dir=F(0.85, 0.5, 0.0))   # (both hands at the bars, shaking them)
    for i in range(5): t = 1.80 + i * 0.09; k = (-1) ** i; c(t, None, R=F(17 - 1.5 * k, 8, 31), L=F(17 - 1.5 * k, -8, 31), lean=0.18 - 0.08 * k, hips=(1.2 * k, 0, -10), head=(-0.25 + 0.1 * k, 0.2 * k, 0))
    c(2.30, 'hit', R=F(6, 6, 34), L=F(6, -6, 34), lean=0.42, hips=(0, 0, -11), head=(0.5, 0, 0), eR=(0, 0.8, 0.6), eL=(0, -0.8, 0.6))   # (it closes: he covers his head)
    c(3.0, None, hips=(0, 0, -11.5), lean=0.5)


def phase_changes(m, POINT, BOTH, STAND):
    """The three 5 s changes of phase: struck, then what each one says."""
    def struck(c):
        c(0.0, 'kick', head=(-0.2, 0, 0), lean=0.1)
        c(0.10, None, lean=-0.42, yaw=0.5, roll=0.12, hips=(-6, 0, -4), head=(0.3, 0.6, 0.2), bat=(-6, 25, 32), dir=(-0.2, 0.8, 0.55), L=(8, -25, 34), Lo=1, fR=fr(-10, 8, 3, -0.2), fL=fl(3, 7, 2, -0.2), walk=0, glow=0.4)
        c(0.24, None, fR=fr(-12, 8), fL=fl(3, 7), hips=(-6, 0, -7), lean=-0.1)
        c(0.44, None, lean=0.36, yaw=-0.2, roll=-0.08, hips=(-3, 0, -6), head=(0.35, -0.3, -0.1), bat=(6, 20, 18), dir=(0.7, 0.4, -0.3), L=(8, -16, 16))
    back = dict(roll=0, yaw=0, hips=(0, 0, 0), lean=0.03, fR=REST['fR'], fL=REST['fL'], Lo=0)

    # Lockdown: he calls the tower, shakes his keys at you, brings the baton down
    c = m.clip('ToLockdown', 5.0); struck(c)
    c(0.70, None, **back, L=(1, -13.5, 20), prop=(1, -13, 20), pdir=(0.9, -0.3, 0), bat=(6, 16.5, 21), dir=(0.9, 0.1, 0.35), head=(0.1, -0.3, 0), glow=0.6)
    c(0.71, None, held='radio')
    c(0.92, None, L=(10, -7.5, 39.5), prop=(10, -6.5, 40.5), pdir=(0.75, 0.6, 0), eL=(0.2, -1, -0.5), head=(-0.24, -0.22, -0.12), yaw=0.12)
    for i, t in enumerate((1.15, 1.35, 1.55, 1.75)): c(t, None, bat=(8 + 4 * (i % 2), 18, 35 - 7 * (i % 2)), dir=(0.3 + 0.5 * (i % 2), 0.25, 0.9 - 0.3 * (i % 2)), head=(-0.30 + 0.18 * (i % 2), -0.2, -0.12), hips=(0, 0, -0.8 * (i % 2)))
    c(2.00, None, L=(10, -7.5, 39.5), prop=(10, -6.5, 40.5), yaw=0.1)
    c(2.18, None, L=(-6, 2, 21), prop=(-6, 4, 19), eL=(0.2, -1, -0.4), lean=0.1, head=(0.1, 0.1, 0), yaw=0.4, bat=(4, 19, 21), dir=(0.8, 0.3, 0.3))
    c(2.19, None, held='keys', prop=(-6, 4, 18))
    c(2.42, None, L=(20, -7, 41), prop=(22, -7, 38.5), pdir=(1, 0, 0), eL=(0, -1, -0.5), yaw=0.2, lean=0.10, hips=(2, 0, -1), head=(-0.2, 0, 0), fL=fl(7, 7))
    for i in range(7): t = 2.55 + i * 0.12; k = (-1) ** i; c(t, None, L=(20, -7 + 2.5 * k, 41), prop=(22, -7 + 3.5 * k, 38.5 - 0.8 * k), yaw=0.2 + 0.04 * k)
    c(3.38, None, L=(6, -15, 22), prop=(6, -14, 20), bat=(4, 18, 34), dir=(-0.1, 0.3, 0.95), yaw=0.3, eR=(0.1, 1, 0.1))
    c(3.39, None, held=None)
    c(3.46, None, Lh=FREE, L=(3, -2, 48)); c(3.47, None, Lh=POMMEL)
    c(3.62, 'hit', hips=(0, 0, 5), lean=-0.28, bat=(-1, 2.5, 54), dir=(-0.8, 0, 0.45), head=(-0.3, 0, 0), yaw=0, fR=fr(-3, 7, 4, 0.5), fL=fl(5, 7, 5), eR=(0.4, 1, 0.2), eL=(0.4, -1, 0.2), glow=1)
    c(3.76, 'kick', hips=(3, 0, -8), lean=0.74, bat=F(20, 1, 18.5), dir=F(0.28, 0, -0.96), head=(0.35, 0, 0), fR=(-9, 8, 4.6, 0.6, 0.2), fL=fl(12, 8), eR=(0.1, 1, 0.1), eL=(0.1, -1, 0.1))
    c(3.82, None, hips=(4, 0, -10), lean=0.85)
    c(4.30, None, hips=(3, 0, -8), lean=0.62, head=(-0.1, 0, 0), bat=F(19.5, 1, 19.5), dir=F(0.18, 0, -0.98))
    c(4.55, None, Lh=FREE, L=(16, -5, 22))
    c(4.75, None, hips=(1, 0, -4), lean=0.22, bat=(10, 14, 27), dir=(0.6, 0.1, 0.8), L=(10, -14, 22), fR=fr(-6, 8), fL=fl(7, 8), head=(-0.2, 0, 0))
    c(5.0, None, hips=(1, 0, -3), lean=0.30, bat=(9, 14, 25), dir=(0.5, 0.2, 0.8), L=(10, -13, 25), eR=REST['eR'], eL=REST['eL'], glow=0.8)

    # Riot: two roars, the baton round the cell doors, the key turned, the shotgun racked
    c = m.clip('ToRiot', 5.0); struck(c)
    for t0 in (0.70, 1.30):
        c(t0, 'hit', roll=0, yaw=0, hips=(0, 0, -7), lean=0.46, head=(0.35, 0, 0), bat=(11, 6, 24), dir=(0.4, -0.3, 0.86), L=(12, -6, 23), Lo=0, fR=fr(-3, 9), fL=fl(3, 9), glow=0.7)
        c(t0 + 0.14, 'kick', hips=(1, 0, -2), lean=-0.24, head=(-0.5, 0, 0), bat=(-1, 32, 38), dir=(0.1, 0.6, 0.79), L=(-1, -32, 38), Lo=1, eR=(-0.4, 0.2, -0.8), eL=(-0.4, -0.2, -0.8), glow=1)
        c(t0 + 0.42, None, hips=(1, 0, -3), lean=-0.20, head=(-0.44, 0, 0), bat=(0, 32, 36), L=(0, -32, 36)); c.shake(t0 + 0.14, t0 + 0.42, 'head', (0.06, 0.1, 0), 0.05)
    for i, t in enumerate((2.02, 2.50, 2.96)):  # (WardenMoves.cs turns him from door to door between them)
        c(t, 'kick', **dict(POINT, bat=F(25, 6.5, 33.5), hips=(3, 0, -2.6)), Lo=0, roll=0)
        c(t + 0.10, None, bat=F(23, 7, 33), hips=(1.8, 0, -2.1)); c(t + 0.30, None, bat=F(16, 11, 36), dir=F(0.75, 0.1, 0.65), hips=(0, 0, -1.4))
    c(3.30, None, L=(-6, 2, 21), prop=(-6, 4, 18), yaw=0.36, lean=0.08, bat=(5, 18, 21), dir=(0.85, 0.2, 0.3), eR=REST['eR'], eL=(0.2, -1, -0.4), hips=(0, 0, -1), head=(0.1, 0.1, 0))
    c(3.31, None, held='keys')
    c(3.58, 'hit', L=(19, -8, 33), prop=(21, -8, 31), pdir=(1, 0, 0), yaw=0.24, lean=0.16, hips=(2, 0, -2), roll=0.0, fL=fl(8, 7), fR=fr(-5, 8), head=(-0.05, 0, 0), walk=0)
    c(3.74, 'over', L=(20, -5, 30), prop=(22, -4, 29), pdir=(1, 0, 0), roll=0.12, yaw=0.10, lean=0.22)
    c(3.98, None, L=(20, -5, 30), prop=(22, -4, 29))
    c(4.10, None, L=(4, -14, 21), prop=(4, -13, 19), roll=0, yaw=-0.2, eL=REST['eL'], **HUNG); c(4.11, None, held=None, Rh=FREE, R=(-1, -13.5, 19.5))
    c(4.30, None, R=(-12, 8.5, 33), eR=(0.5, 0.7, 0.7), yaw=0.34, lean=0.0, **SLUNG, L=(12, -8, 27)); c(4.31, None, Rh=GUN)
    c(4.42, None, gun=(-4, 13, 44), aim=(-0.2, -0.12, 0.97), gup=(-0.9, 0.2, -0.3), yaw=0.42, L=(17, -4, 32)); c(4.50, None, Lh=PUMP)
    c(4.56, 'kick', gun=(8, 12, 30), aim=(0.45, -0.25, 0.86), gup=(-0.8, 0.2, 0.5), pump=0, hips=(0, 0, -3)); c(4.65, 'kick', pump=1, gun=(8, 12, 32), hips=(0, 0, -4)); c(4.76, None, pump=0, gun=(8, 12, 30), aim=(0.45, -0.25, 0.86))
    c(5.0, None, **AIMED, **BRACED)

    # The last stand: down on a knee while the plates lock on, each one a blow; up with a roar, both weapons out
    c = m.clip('ToLastStand', 5.0); struck(c)
    KNEEL = dict(hips=(0, 0, -10), lean=0.44, head=(0.30, 0, 0), bat=F(15, 14, 11), dir=F(0.9, 0.3, 0.05), L=F(17, -9, 8), Lo=0, eR=(-0.1, 1, 0), eL=(-0.1, -1, 0), fL=fl(11, 8), fR=(-13, 8, 5.4, 1.1, 0.1), roll=0, yaw=0)
    c(0.95, None, **KNEEL)
    for i, t in enumerate((1.2, 1.75, 2.3, 2.85, 3.4)):
        k = (-1) ** i; c(t - 0.02, 'kick', hips=(0, 0, -10), lean=0.44, roll=0, yaw=0, head=(0.30, 0, 0)); c(t + 0.05, None, hips=(-1, -k * 1.2, -11.5), lean=0.60 if i % 2 == 0 else 0.34, roll=-0.12 * k, yaw=0.18 * k, head=(0.46, 0.2 * k, 0.1 * k)); c(t + 0.34, None, hips=(0, 0, -10), lean=0.42 - 0.03 * i, roll=0, yaw=0, head=(0.28 - 0.08 * i, 0, 0))
    c(3.80, 'hit', **dict(KNEEL, lean=0.62, hips=(0, 0, -11), head=(0.4, 0, 0)))
    c(4.02, 'kick', hips=(1, 0, 1), lean=-0.26, head=(-0.55, 0, 0), bat=(-1, 32, 38), dir=(0.1, 0.6, 0.79), L=(-1, -32, 38), Lo=1, fR=fr(-4, 11, out=0.4), fL=fl(4, 11, out=0.4), glow=1, eR=(-0.4, 0.2, -0.8), eL=(-0.4, -0.2, -0.8))
    c(4.34, None, hips=(1, 0, -2), lean=-0.20, head=(-0.46, 0, 0), bat=(0, 31, 36), L=(0, -31, 36), Lo=1); c.shake(4.02, 4.36, 'head', (0.06, 0.12, 0), 0.05)
    c(4.48, None, bat=(14, -2, 26), dir=(0.3, -0.5, 0.8), L=(14, -4, 23), Lo=0, lean=0.05, head=(-0.1, 0, 0), eR=REST['eR'], eL=REST['eL']); c(4.49, None, Lh=BATON, Rh=FREE, R=(14, 0, 27))
    c(4.66, None, R=(-12, 8.5, 33), eR=(0.5, 0.7, 0.7), yaw=0.3, **SLUNG, bat=(11, -17, 27), dir=(0.5, -0.6, 0.6)); c(4.67, None, Rh=GUN)
    c(4.78, None, gun=(-4, 14, 44), aim=(-0.25, 0.1, 0.95), gup=(-0.9, 0.2, -0.3), yaw=0.2)
    c(5.0, None, gun=(9, 12, 30), aim=(0.3, -0.3, 0.9), gup=(-0.9, 0, 0.1), bat=(9, -12, 30), dir=(0.3, 0.3, 0.9), hips=(-0.5, -1, -2), lean=0.2, yaw=0, head=(0, 0, 0))


# --- His legs under the coat, as WardenBlender.cs bends them, and the coat ------------------------------------------------------------

def legs(v, n):
    out = []
    for s, name in ((1, 'fR'), (-1, 'fL')):
        hip = v['hips'] + np.array([0, s * 5.3, 18.0]); foot = v[name][:, :3]; d = foot - hip; dist = np.linalg.norm(d, axis=1, keepdims=True); half = np.maximum(7.5, dist * 0.505); u = d / dist
        ahead = np.tile([1, 0.12 * s, 0], (n, 1)); bend = ahead - u * (ahead * u).sum(1, keepdims=True); bend /= np.linalg.norm(bend, axis=1, keepdims=True)
        knee = (hip + foot) / 2 + bend * np.sqrt(np.maximum(0, half ** 2 - dist ** 2 / 4))
        out += [('thigh' + name[1], 4.4, np.stack([hip, knee], 1)), ('shin' + name[1], 4.0, np.stack([knee, foot], 1))]
    return out


def sheet(cols, rows):
    """warden.py's skirt without its folds: (rows + 1) x (cols + 1) corners from the belt to the hem, open in front."""
    q = np.empty((rows + 1, cols + 1, 3))
    for i in range(rows + 1):
        d = i / rows; a0 = 0.10 + 0.26 * d; a = a0 + (2 * pi - 2 * a0) * np.linspace(0, 1, cols + 1); rx, ry = 9.3 + 3.7 * d ** 0.85, 11.2 + 4.0 * d ** 0.85
        q[i] = np.stack([0.05 + rx * np.cos(a), ry * np.sin(a), np.full(cols + 1, 18.6 - 14.2 * d)], 1)
    return q


def main(out):
    m = Moves(REST); clips(m); m.lay(); v = m.pose(); m.travel(); n = m.last
    cloth = np.zeros((n, 10, 33, 3)) if os.environ.get('CLOTH') == '0' else m.coat(sheet(32, 9), 32, 9, legs(v, n))
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    m.out(out, cloth, 17, [3, 6, 9])
    print('  the coat goes at most %.1f units from rest' % np.abs(cloth).max())


if __name__ == '__main__': main(sys.argv[1])
