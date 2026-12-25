"""The Hive Queen's moves, animated in Blender: every attack from its wind-up to its follow-through, her egg sac simulated as a soft body that swings, sloshes and
slaps the floor. `Tools/Blender/build.sh queenmoves` writes Assets/Resources/Models/QueenMoves.bytes, played by Game/Views/Models/QueenMoves.cs on the parts of
queen.py. BLEND=<file.blend> saves the rig, its keys and the sac too, to look at.

What she does leaves her on a set frame, and the game plays each clip so that frame falls on it (QueenMoves.cs has the same times):
  FlingR, FlingL, Spit, Slam, Mortar, Reel   at 0 (= the end: they go round)
  Drum at 0 (cells light up) and 0.9 (they seal)   Call, Cloud at 0.6   Lay at 0.9   SprayUp at its end   Dive: up at 0.35, down at 1.65

The controls (the figure frame: x ahead, y to her left in the game, z up; angles as BmBone.Turn has them):
  at (x, y, z off her place), turn (nose down, to her left, tipped to her right): the thorax; up (how high she's flying)
  head (down, to the left, tipped), jaw (how far open: left, right), aL, aR (an antenna: down, in)
  wL, wR (a wing: how far swept back, how high), buzz (how hard they beat), span (how large they're spread)
  l0-l2, r0-r2: the feet, front to back (x, y, z); `B(x, y, z)`: a place that goes along with the thorax
  curl (the sac up: from its root, from its middle), wag (to her right: the same two), fat (swollen; a bulge in it: how big, how far along, 0-1)
  walk (how much of her own steps show in her legs), glow (how hot her eggs burn)"""
import math, os, sys
import numpy as np
from moves_kit import *

pi = math.pi
JOINT = np.array([9.0, 0, 21.0]); NECK = np.array([24.0, 0, 24.0]); ROOT = np.array([9.0, 0, 22.5])                             # (QueenBlender.cs)
HIP = [(22.5, 6.6, 19.0), (18.5, 6.6, 19.0), (14.0, 6.6, 19.0)]; KNEE = [(31.0, 17.5, 25.0), (20.0, 24.5, 28.0), (6.5, 27.5, 27.0)]
FOOT = [(35.5, 22.5, 0.6), (19.5, 32.5, 0.6), (-2.5, 34.0, 0.6)]; FEET = ['l0', 'l1', 'l2', 'r0', 'r1', 'r2']
LEAD = 4
SIZES = dict(at=3, turn=3, up=1, head=3, jaw=2, aL=2, aR=2, wL=2, wR=2, buzz=1, span=1, walk=1, glow=1, curl=2, wag=2, fat=3, **{f: 3 for f in FEET})


class B(tuple):
    """A place that goes along with her thorax."""
    def __new__(cls, x, y, z): return super().__new__(cls, (x, y, z))


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns, a frame each."""
    cp, sp, cy, sy, cr, sr = np.cos(pitch), np.sin(pitch), np.cos(yaw), np.sin(yaw), np.cos(roll), np.sin(roll)
    return np.stack([np.stack([cy * cp, sy * cp, -sp], -1), np.stack([-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], -1), np.stack([sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr], -1)], -1)


class QueenRig(Rig):
    FIRST = ('at', 'turn', 'up')
    def __init__(self, rest):
        super().__init__('HiveQueen', rest); self.obs = {c: self.empty(c, self.world) for c in SIZES}
    def where(self, chan): return [(self.obs[chan], 'location', i) for i in range(SIZES[chan])]
    def place(self, k, v, fr):
        if not isinstance(v, B): return v
        return turned(*self.at('turn', fr)) @ (np.array(v) - JOINT) + JOINT + self.at('at', fr) + np.array([0, 0, self.at('up', fr)[0]])

    def pose(self):
        self.v = v = {c: self.every(c) for c in SIZES}; n = self.last
        self.M = turned(*v['turn'].T); self.by = v['at'] + v['up'] * np.array([[0, 0, 1.0]])
        self.head = self.M @ turned(*v['head'].T); self.neck = np.einsum('nij,j->ni', self.M, NECK - JOINT) + JOINT + self.by
        late = lambda a, k: np.vstack([np.repeat(a[:1], k, 0), a[:-k]])                  # the hind wings: the same, a moment later
        for s in 'LR': v['h' + s] = late(v['w' + s], 3) * np.array([[1.0, 0.85]]) + np.array([[0.45, -0.14]])
        self.stretch = np.zeros((n, 6))
        for i, f in enumerate(FEET):
            s = np.array([1, 1 if f[0] == 'l' else -1, 1]); k = int(f[1]); hip = np.einsum('nij,j->ni', self.M, np.array(HIP[k]) * s - JOINT) + JOINT + self.by
            self.stretch[:, i] = np.linalg.norm(v[f] - hip, axis=1) / (math.dist(HIP[k], KNEE[k]) + math.dist(KNEE[k], FOOT[k]))
        return v

    def feelers(self):
        """Her antennae whip after her head: a weight on a spring at each tip, dragged by where the head takes it."""
        n = self.last; v = self.v
        for name, s in (('aL', 1), ('aR', -1)):
            arm = np.array([16.0, 9.0 * s, 9.0]); to = self.neck + np.einsum('nij,j->ni', self.head, arm); x = to[0].copy(); go = np.zeros(3); off = np.zeros((n, 3)); sub = 4; dt = 1 / FPS / sub
            for i in range(n):
                a = to[max(0, i - 1)]
                for j in range(sub): go += (900 * (a + (to[i] - a) * (j + 1) / sub - x) - 15 * go) * dt; x = x + go * dt
                off[i] = self.head[i].T @ (x - to[i])
            v[name] = v[name] + np.clip(np.stack([-off[:, 2], -s * off[:, 1]], 1) / 17, -0.8, 0.8)

    # --- The sac ---
    def sheet(self, rows, cols):
        """Rings round it where it stands at rest, from her waist to its tip: what queen.py's belly measures there."""
        from queen import skinat
        P = np.array([[skinat(u, a)[0] for a in np.linspace(0, 2 * pi, 40, endpoint=False)] for u in np.linspace(0, 1, 160)]).reshape(-1, 3); out = np.empty((rows, cols, 3)); self.mid = np.empty((rows, 3))
        for r in range(rows):
            x = 6 - 49 * r / (rows - 1); near = P[np.abs(P[:, 0] - x) < 1.2]; lo, hi, wide = near[:, 2].min(), near[:, 2].max(), near[:, 1].max(); T, W = max(4.0, (hi - lo) / 2), max(4.0, wide); z = (hi + lo) / 2
            a = np.arange(cols) * 2 * pi / cols; self.mid[r] = (x, 0, z); out[r] = np.stack([np.full(cols, x), W * np.sin(a), z + T * np.cos(a)], 1)
        return out

    def posed(self, sheet):
        """The sac every frame as its controls have it, before it's let loose: a chain of rings, each on from the last."""
        v = dict(self.v); n = self.last; rows = len(sheet); w = np.arange(rows) / (rows - 1); out = np.empty((n,) + sheet.shape)
        for c in ('curl', 'wag'): v[c] = np.vstack([v[c][LEAD:], np.repeat(v[c][-1:], LEAD, 0)])  # (let loose it comes that much later: its whips end on their frame)
        o = np.einsum('nij,j->ni', self.M, ROOT - JOINT) + JOINT + self.by; tip = lambda c, r: v[c][:, 0] * min(1, w[r] / 0.35) + v[c][:, 1] * max(0.0, (w[r] - 0.35) / 0.65) ** 1.3
        level = 0.62; at = o.copy(); last = ROOT
        for r in range(rows):
            R = turned(v['turn'][:, 0] * (1 - level * min(1, 0.4 + w[r])) + tip('curl', r), v['turn'][:, 1] + tip('wag', r), v['turn'][:, 2] * (1 - 0.7 * w[r]))
            at = at + np.einsum('nij,j->ni', R, self.mid[r] - last); last = self.mid[r]; fat = v['fat']
            big = 1 + (0.24 * fat[:, 0] + 0.6 * fat[:, 1] * np.exp(-((w[r] - fat[:, 2]) / 0.13) ** 2)) * min(1, w[r] * 5)
            out[:, r] = at[:, None] + np.einsum('nij,cj->nci', R, sheet[r] - self.mid[r]) * big[:, None, None]
        return out

    def sac(self, sheet):
        """Blender's soft body: every corner pulled back to where `posed` has it, loosely, the more so toward the tip."""
        rows, cols = sheet.shape[:2]; want = self.posed(sheet); n = self.last; ob = self.soft = self.mesh('sac', sheet)
        path = os.environ.get('BLEND', os.path.join(tempfile.gettempdir(), 'sac-%d.blend' % os.getpid())) + '.pc2'
        with open(path, 'wb') as f: f.write(b'POINTCACHE2\0' + struct.pack('<iiffi', 1, rows * cols, 1.0, 1.0, n)); f.write(want.reshape(n, -1).astype('<f4').tobytes())
        c = ob.modifiers.new('Pose', 'MESH_CACHE'); c.cache_format = 'PC2'; c.filepath = path; c.interpolation = 'NONE'; c.frame_start = 1; c.up_axis = 'POS_Z'; c.forward_axis = 'POS_Y'
        g = ob.vertex_groups.new(name='held')
        for r in range(rows): g.add(list(range(r * cols, (r + 1) * cols)), 1.0 - 0.42 * min(1.0, 1.15 * r / (rows - 1)) ** 0.8, 'REPLACE')
        md = ob.modifiers.new('Softbody', 'SOFT_BODY'); s = md.settings; s.use_goal = True; s.vertex_group_goal = 'held'; s.goal_min = 0.0; s.goal_max = 1.0; s.goal_default = 1.0
        s.goal_spring = 0.90; s.goal_friction = 12.0; s.mass = 0.5; s.friction = 0.6; s.speed = 1.0; s.effector_weights.gravity = 0.25
        s.use_edges = True; s.pull = 0.6; s.push = 0.6; s.damping = 8; s.bend = 3; s.use_stiff_quads = True; s.shear = 0.4; s.step_min = 6; s.step_max = 60
        out = self.simulate(ob, md, rows * cols).reshape(n, rows, cols, 3)
        if 'BLEND' not in os.environ: os.remove(path)
        print('  the sac swings at most %.1f units from its pose' % np.abs(out - want).max())
        return self.floored(self.taut(out))

    def mesh(self, name, sheet):
        rows, cols = sheet.shape[:2]; me = bpy.data.meshes.new(name); q = lambda r, c: r * cols + c % cols
        me.from_pydata([tuple(p) for p in sheet.reshape(-1, 3)], [], [(q(r, c), q(r, c + 1), q(r + 1, c + 1), q(r + 1, c)) for r in range(rows - 1) for c in range(cols)] + [tuple(q(rows - 1, c) for c in range(cols))])
        ob = bpy.data.objects.new(name, me); self.scene.collection.objects.link(ob); ob.parent = self.world; return ob

    def taut(self, out, short=0.88, long=1.08):
        """The solver lets a whip draw the sac out like dough: each ring's no further from the last than she's built."""
        mid = out.mean(2); link = np.diff(mid, axis=1); far = np.linalg.norm(link, axis=2); own = np.linalg.norm(np.diff(self.mid, axis=0), axis=1)
        held = link * (np.clip(far, own * short, own * long) / np.maximum(1e-6, far))[..., None]
        return out + (np.concatenate([mid[:, :1], mid[:, :1] + np.cumsum(held, 1)], 1) - mid)[:, :, None]

    @staticmethod
    def floored(out, floor=0.8):
        """Where it comes to rest on the floor it lies flat, and as much wider."""
        lo = out[..., 2].min(2, keepdims=True); hi = out[..., 2].max(2, keepdims=True); k = np.clip((hi - floor) / np.maximum(1e-6, hi - lo), 0.35, 1.0); mid = out.mean(2, keepdims=True); q = out.copy()
        q[..., 2] = np.maximum(floor, hi - (hi - out[..., 2]) * k); q[..., :2] = mid[..., :2] + (out[..., :2] - mid[..., :2]) * (k ** -0.6)[..., None]
        return q

    CHANNELS = ['at', 'turn', 'up', 'head', 'jaw', 'aL', 'aR', 'wL', 'hL', 'wR', 'hR'] + FEET + ['buzz', 'span', 'walk', 'glow']
    def warn(self, a, b): return ''.join('  %s %.2f at %.2f' % (f, self.stretch[a:b, i].max(), self.stretch[a:b, i].argmax() / FPS) for i, f in enumerate(FEET) if self.stretch[a:b, i].max() > 1.06)


# --- How she stands -----------------------------------------------------------------------------------------------------------------

def feet(**k):
    """Both feet of a pair alike: f0=(x, y, z), y out to its own side (a B: with her thorax)."""
    out = {}
    for name, p in k.items(): out['l' + name[1]] = p; out['r' + name[1]] = type(p)(*((p[0], -p[1], p[2]) if isinstance(p, B) else ((p[0], -p[1], p[2]),)))
    return out
def both(a, *b): return dict(aL=a, aR=a) if not b else dict(wL=(a, b[0]), wR=(a, b[0]))
def mirror(d):
    """The same, the other way round."""
    out = {}
    for k, v in d.items():
        k2 = {'r': 'l', 'l': 'r'}[k[0]] + k[1] if k in FEET else {'aL': 'aR', 'aR': 'aL', 'wL': 'wR', 'wR': 'wL'}.get(k, k)
        if k in FEET or k == 'at': v = type(v)(*((v[0], -v[1], v[2]) if isinstance(v, B) else ((v[0], -v[1], v[2]),)))
        elif k in ('turn', 'head'): v = (v[0], -v[1], -v[2])
        elif k == 'jaw': v = (v[1], v[0])
        elif k == 'wag': v = (-v[0], -v[1])
        out[k2] = v
    return out


STOOD = feet(f0=FOOT[0], f1=FOOT[1], f2=FOOT[2])
REST = dict(at=(0, 0, 0), turn=(0, 0, 0), up=0, head=(0.04, 0, 0), jaw=(0.12, 0.12), buzz=0.12, span=1, walk=1, glow=0, curl=(0, 0), wag=(0, 0), fat=(0, 0, 0.5), **both((0, 0)), **both(0.95, 0.42), **STOOD)
CLAW = B(41, 15, 17); OPEN = both(0.25, 0.85); FOLD = both(1.30, 0.20)
SCREAM = dict(at=(-4, 0, 6), turn=(-0.70, 0, 0), head=(-0.10, 0, 0), jaw=(0.85, 0.85), buzz=1, span=1.6, curl=(0.25, 0.2), walk=0.3, **OPEN, **both((-0.5, -0.2)), **feet(f0=B(43, 17, 24)))
CROUCH = dict(at=(-1, 0, -7), turn=(0.12, 0, 0), head=(0.16, 0, 0), jaw=(0.05, 0.05), **FOLD)


def clips(m):
    # --- Between attacks: breathing, feeling about, a foreleg drawn over an antenna ---
    c = m.clip('Stand', 2.4, True)
    c(0.0, at=(0, 0, 0), head=(0.04, 0.10, 0), curl=(0.04, 0.03), wag=(0.06, 0.05), aL=(0, 0), aR=(-0.1, 0.1), l0=FOOT[0], fat=(0, 0, 0.5))
    c(0.5, aL=(-0.2, -0.15), aR=(0.18, 0.05)); c(0.8, at=(0, 0, -1.2), head=(0.02, -0.12, 0.05), curl=(-0.03, 0.02), fat=(0.15, 0, 0.5), jaw=(0.2, 0.2))
    c(1.1, l0=FOOT[0], aL=(0.05, 0)); c(1.35, l0=B(38, 9, 27), aL=(0.35, 0.2), head=(0.16, 0.10, 0.10), turn=(0, 0, 0.05)); c(1.7, l0=B(42, 8, 15), aL=(0.5, 0.25), head=(0.10, 0.06, 0.06), at=(0, 0, -0.6)); c(2.05, l0=FOOT[0], aL=(-0.1, 0), turn=(0, 0, 0), wag=(-0.06, -0.05), fat=(0, 0, 0.5), jaw=(0.12, 0.12))

    # --- Drones: coiled down small, then up with a scream and her wings thrown open, and they burst out of her (0.6) ---
    c = m.clip('Call', 2.2)
    c(0.0); c(0.30, None, **dict(CROUCH, fat=(0.5, 0, 0.5), curl=(0.2, 0.25), buzz=0.5)); c(0.48, 'hit', **dict(CROUCH, at=(-2, 0, -9), fat=(0.8, 0, 0.5), curl=(0.25, 0.4), buzz=0.7, head=(0.3, 0, 0)))
    c(0.60, 'kick', **dict(SCREAM, fat=(-0.1, 0, 0.5))); c(0.68, None, at=(-5, 0, 8), turn=(-0.80, 0, 0)); c.shake(0.60, 1.45, 'head', (0.05, 0.10, 0.06), 0.05); c.shake(0.60, 1.45, 'jaw', (0.10, 0.10), 0.05)
    c(1.0, None, l0=B(45, 20, 20), r0=B(41, -14, 27)); c(1.25, None, l0=B(41, 14, 27), r0=B(45, -20, 20)); c(1.45, None, at=(-4, 0, 5), turn=(-0.62, 0, 0), **OPEN)
    c(1.80, 'fall', at=(0, 0, 0), turn=(-0.05, 0, 0), head=(0, 0, 0), jaw=(0.3, 0.3), curl=(0.3, 0.3), span=1.2, **feet(f0=FOOT[0])); c(2.2, None, **HIDE)

    # --- Behind them: low, her forelegs before her face, the sac waggling out what they're to do; she peers over one side, then the other ---
    c = m.clip('Hide', 2.4, True); c(0.0, **HIDE)
    for i in range(8): c(0.15 + 0.3 * i, None, wag=(0.22 if i % 2 else -0.22, 0.24 if i % 2 else -0.24))
    c(0.5, None, head=(0.12, 0.42, 0.12), aL=(-0.5, 0), at=(-2, 1, -6)); c(0.95, None, head=(0.16, 0.38, 0.1)); c(1.25, None, head=HIDE['head'], aL=(-0.2, 0.2), at=HIDE['at']); c(1.65, None, head=(0.12, -0.42, -0.12), aR=(-0.5, 0), at=(-2, -1, -6)); c(2.05, None, head=(0.16, -0.38, -0.1))

    # --- Bombers: the sac swung back the other way, then whipped round past her side, and one is flung off its tip (0) ---
    for name, way in (('FlingL', lambda d: d), ('FlingR', mirror)):
        c = m.clip(name, 0.9, True); k = lambda t, ease, c=c, way=way, **d: c(t, ease, **way(d))
        k(0.0, 'kick', at=(1, -3, 1.5), turn=(0.10, -0.55, -0.16), head=(-0.05, 0.50, 0.08), jaw=(0.6, 0.6), wag=(-0.55, -0.40), curl=(0.26, 0.30), fat=(-0.05, 0.35, 1.0), buzz=1, wL=(0.95, 0.75), wR=(0.15, 0.95), walk=0.5, l0=FOOT[0], r0=(38, -20, 0.6))
        k(0.06, None, at=(1, -4, 1), turn=(0.10, -0.66, -0.20), wag=(-0.72, -0.55), curl=(0.22, 0.16), fat=(-0.05, 0, 1.0))
        k(0.22, None, at=(0, -2, -2), turn=(0.06, -0.35, -0.08), wag=(-0.60, -0.30), curl=(0.10, 0.05), head=(0.02, 0.32, 0.03), jaw=(0.3, 0.3))
        k(0.45, None, at=(0, 0, -2), turn=(0.02, 0, 0), head=(0.02, 0, 0), jaw=(0.25, 0.25), wag=(0, 0), curl=(0.22, 0.15), fat=(0, 0, 0.35), buzz=0.6, wL=(0.6, 0.6), wR=(0.6, 0.6), r0=(35.5, -22.5, 0.6))
        k(0.66, None, at=(-1, 2, -4), turn=(-0.04, 0.32, 0.10), head=(-0.02, -0.22, -0.05), wag=(0.42, 0.28), curl=(0.35, 0.30), fat=(0.1, 0.40, 0.70), buzz=0.8, wL=(0.3, 0.8), wR=(0.8, 0.5), r0=(36, -21, 5))
        k(0.79, 'hit', at=(-1, 3, -5), turn=(-0.05, 0.42, 0.14), head=(-0.02, -0.28, -0.05), wag=(0.55, 0.42), curl=(0.40, 0.42), fat=(0.1, 0.55, 0.90), jaw=(0.12, 0.12))

    # --- Fan: her head drawn right back, jaws gaping, then a lunge and a snap that spits them out (0) ---
    c = m.clip('Spit', 0.9, True)
    c(0.0, 'kick', at=(6, 0, -4), turn=(0.20, 0, 0), head=(0.22, 0, 0), jaw=(0.0, 0.0), curl=(0.22, 0.10), wag=(0, 0), fat=(-0.05, 0.0, 0.15), buzz=0.9, walk=0.4, **both(1.05, 0.95), **both((0.2, 0.1)), **feet(f0=(39, 21, 0.6)))
    c(0.06, None, at=(7, 0, -5), turn=(0.23, 0, 0), head=(0.28, 0, 0)); c(0.22, None, at=(3, 0, -2), turn=(0.08, 0, 0), head=(0.06, 0, 0), jaw=(0.3, 0.3), buzz=0.4, fat=(0, 0, 0.6), **both(0.8, 0.5))
    c(0.46, None, at=(0, 0, -1), turn=(0, 0, 0), head=(-0.02, 0, 0), jaw=(0.2, 0.2), curl=(0.08, 0.05), **both((0, 0)), **feet(f0=FOOT[0])); c(0.52, None, fat=(0.1, 0.25, 0.6))
    c(0.70, None, at=(-5, 0, 2), turn=(-0.24, 0, 0), head=(-0.34, 0, 0), jaw=(0.8, 0.8), curl=(0.10, 0.12), fat=(0.1, 0.35, 0.25), buzz=0.7, **both(0.35, 0.8), **both((-0.3, -0.1)))
    c(0.80, 'hit', at=(-6, 0, 2.5), turn=(-0.28, 0, 0), head=(-0.42, 0, 0), jaw=(0.95, 0.95), fat=(0.1, 0.35, 0.10))

    # --- Rings: up on her hind legs, wings beating, then her whole weight down on the floor (0) ---
    c = m.clip('Slam', 1.6, True); DOWN = feet(f0=(38, 24, 0.6), f1=(21, 35, 0.6))
    c(0.0, 'kick', at=(3, 0, -11), turn=(0.12, 0, 0), head=(0.10, 0, 0), jaw=(0.05, 0.05), curl=(-0.10, -0.08), fat=(0.25, 0, 0.5), buzz=0.2, span=1, walk=0, **both(0.35, -0.10), **DOWN)
    c(0.06, None, at=(3, 0, -13), turn=(0.15, 0, 0), head=(0.24, 0, 0)); c(0.20, None, at=(2, 0, -5), turn=(0.02, 0, 0), head=(-0.04, 0, 0), fat=(-0.05, 0, 0.5), curl=(0.06, 0.05)); c(0.36, None, at=(1, 0, -6), turn=(0.05, 0, 0), head=(0.05, 0, 0), jaw=(0.2, 0.2), **both(0.8, 0.35))
    c(0.70, None, at=(0, 0, -3), turn=(0, 0, 0), head=(0.02, 0, 0), curl=(0.05, 0.05), fat=(0, 0, 0.5), walk=0.6, **both(0.9, 0.4), **STOOD)
    c(0.86, None, at=(1, 0, -6), turn=(0.10, 0, 0), walk=0.2); c(1.14, None, at=(-4, 0, 4), turn=(-0.62, 0, 0), head=(0.05, 0, 0), jaw=(0.6, 0.6), curl=(0.10, 0.10), buzz=1, span=1.5, **OPEN, **feet(f0=B(42, 16, 22)))
    c(1.38, 'fall', at=(-5, 0, 8), turn=(-0.84, 0, 0), head=(0.02, 0, 0), jaw=(0.8, 0.8), **both(0.15, 1.15), **feet(f0=B(44, 18, 28))); c(1.48, 'fall', at=(-4, 0, 8), turn=(-0.80, 0, 0))

    # --- Barrage: the sac up over her back like a scorpion's tail, and two lobbed off it over her head (0) ---
    c = m.clip('Mortar', 0.9, True); PROP = feet(f0=(38, 25, 0.6), f2=(-6, 36, 0.6))
    c(0.0, 'kick', at=(3, 0, -5), turn=(0.26, 0, 0), head=(-0.10, 0, 0), jaw=(0.7, 0.7), curl=(1.05, 1.25), fat=(-0.05, 0.40, 1.0), buzz=1, wag=(0, 0), walk=0.4, **both(0.45, 0.25), **PROP)
    c(0.06, None, at=(4, 0, -6.5), turn=(0.32, 0, 0), curl=(1.16, 1.50), fat=(-0.05, 0.15, 1.0)); c(0.22, None, at=(2, 0, -3), turn=(0.12, 0, 0), curl=(0.85, 0.85), jaw=(0.35, 0.35), fat=(0, 0, 1.0))
    c(0.45, None, at=(0, 0, -2), turn=(0.02, 0, 0), head=(-0.02, 0, 0), curl=(0.62, 0.55), jaw=(0.25, 0.25), buzz=0.6, fat=(0, 0, 0.3), **both(0.55, 0.55)); c(0.52, None, fat=(0.1, 0.35, 0.35))
    c(0.70, None, at=(-3, 0, 1), turn=(-0.16, 0, 0), head=(0.06, 0, 0), curl=(0.42, 0.10), fat=(0.2, 0.55, 0.75), **both(0.3, 0.9)); c(0.80, 'hit', at=(-4, 0, 1), turn=(-0.20, 0, 0), curl=(0.38, -0.05), fat=(0.2, 0.6, 0.92))

    # --- Cells: tapped out on the wax and they light up (0), then both forelegs driven down and they seal (0.9) ---
    c = m.clip('Drum', 1.5, True); UP = (35, 20, 11)
    c(0.0, None, at=(1, 0, -4), turn=(0.16, 0, 0), head=(0.24, 0.10, 0), jaw=(0.1, 0.1), curl=(0.20, 0.15), wag=(0, 0), fat=(0, 0, 0.5), buzz=0.3, span=1, walk=0, glow=0, **both(1.0, 0.4), **both((0.35, 0.1)), l0=(37, 20, 0.6), r0=(35, -20, 8))
    for i in range(1, 5): on, off = ('r0', 'l0') if i % 2 else ('l0', 'r0'); q = lambda f, z, i=i: (36.5 + 0.8 * i, 20 if f == 'l0' else -20, z); c(0.10 * i, None, **{on: q(on, 0.6), off: q(off, 8)}, head=(0.24, -0.10 if i % 2 else 0.10, 0), at=(1, 0, -4 - 0.5 * (i % 2)))
    c(0.62, None, at=(-4, 0, 3), turn=(-0.42, 0, 0), head=(0.20, 0, 0), jaw=(0.5, 0.5), curl=(0.42, 0.40), fat=(0.3, 0, 0.5), buzz=0.9, span=1.4, **OPEN, **feet(f0=B(43, 14, 20))); c(0.79, 'hit', at=(-5, 0, 5), turn=(-0.54, 0, 0), curl=(0.50, 0.55), jaw=(0.7, 0.7), **both(0.15, 1.05), **feet(f0=B(45, 14, 25)))
    c(0.90, 'kick', at=(5, 0, -9), turn=(0.24, 0, 0), head=(0.24, 0, 0), jaw=(0, 0), curl=(-0.06, -0.10), fat=(0.15, 0, 0.5), buzz=0.3, span=1.15, glow=1, **both(0.5, 0.0), **feet(f0=(41, 14, 0.6))); c(0.96, None, at=(5, 0, -10.5), turn=(0.27, 0, 0)); c(1.18, None, at=(3, 0, -5), turn=(0.16, 0, 0), curl=(0.10, 0.08), glow=0.3, span=1, head=(0.16, 0, 0), **both(0.9, 0.35), **feet(f0=(40, 15, 0.6)))
    c(1.34, None, r0=(37, -18, 9), l0=(38, 18, 0.6), at=(2, 0, -4), glow=0)

    # --- Spray: a breath in, down on her elbows, and honey out of her jaws, squeezed forward out of the sac ---
    SPEW = dict(at=(4, 0, -5), turn=(0.10, 0, 0), head=(-0.16, 0, 0), jaw=(0.95, 0.95), curl=(0.45, 0.35), buzz=0.5, walk=0.7, **both(0.8, 0.75), **both((-0.55, -0.2)), **feet(f0=(39, 26, 0.6)))
    c = m.clip('SprayUp', 0.5)
    c(0.0); c(0.24, None, at=(-4, 0, 2), turn=(-0.26, 0, 0), head=(-0.20, 0, 0), jaw=(0.3, 0.3), curl=(0.25, 0.15), fat=(0.7, 0, 0.5), **both(0.4, 0.8)); c(0.38, 'hit', at=(-6, 0, 3), turn=(-0.34, 0, 0), head=(-0.30, 0, 0), jaw=(0.2, 0.2), fat=(1.0, 0.2, 0.8)); c(0.5, None, **dict(SPEW, fat=(0.8, 0.3, 0.5)))
    c = m.clip('Spray', 0.8, True); c(0.0, 'line', **dict(SPEW, fat=(0.55, 0, 1.0))); c(0.12, 'line', fat=(0.55, 0.42, 0.84)); c(0.66, 'line', fat=(0.55, 0.42, 0.14)); c(0.79, 'line', fat=(0.55, 0, 0.0))
    c(0.2, None, at=(4.6, 0, -5.6), curl=(0.40, 0.30)); c(0.6, None, at=(3.4, 0, -4.4), curl=(0.50, 0.42)); c.shake(-0.8, 1.6, 'head', (0.025, 0.05, 0.04), 0.045); c.shake(-0.8, 1.6, 'jaw', (0.07, 0.07), 0.05)
    c = m.clip('SprayOff', 0.9); c(0.0, 'hit', **dict(SPEW, fat=(0.4, 0, 0.2))); c(0.09, 'kick', at=(1, 0, -2), turn=(-0.05, 0, 0), head=(0.10, 0, 0), jaw=(0, 0), fat=(-0.1, 0, 0.5))
    c(0.30, None, l0=B(43, 9, 19), head=(0.14, 0.14, 0.12), at=(0, 0, -1), curl=(0.1, 0.1), **both(0.95, 0.42)); c(0.44, None, l0=B(43, 1, 17), head=(0.10, -0.06, 0.05)); c(0.58, None, l0=B(41, 10, 16), head=(0.06, 0.05, 0)); c(0.9, None, **REST)

    # --- Eggs: straining, swollen, then the sac thrown up over her back and they fly from its tip (0.9) ---
    PUSH = dict(at=(-1, 0, -7), turn=(-0.08, 0, 0), head=(-0.20, 0, 0), jaw=(0.5, 0.5), buzz=0.4, walk=0.2, **both(1.2, 0.35), **both((-0.5, 0)), **PROP); THROW = dict(at=(4, 0, -2), turn=(0.34, 0, 0), head=(-0.18, 0, 0), jaw=(0.8, 0.8), curl=(1.05, 1.15), buzz=1, **both(0.3, 0.2), **PROP)
    c = m.clip('Lay', 2.3)
    c(0.0); c(0.40, None, **dict(PUSH, curl=(0.30, 0.10), fat=(0.8, 0, 0.5))); c(0.76, 'hit', **dict(PUSH, at=(-3, 0, -9), curl=(0.12, -0.30), fat=(1.25, 0.25, 0.85), jaw=(0.1, 0.1), head=(0.1, 0, 0))); c.shake(0.35, 0.80, 'at', (0.5, 0.7, 0.3), 0.05)
    c(0.90, 'kick', **dict(THROW, fat=(0.2, 0.7, 0.98))); c(0.97, None, at=(6, 0, -4), turn=(0.42, 0, 0), curl=(1.18, 1.45), fat=(-0.1, 0.4, 0.98)); c(1.16, None, curl=(0.80, 0.75), turn=(0.2, 0, 0), fat=(-0.2, 0, 0.98), at=(2, 0, -5), jaw=(0.4, 0.4)); c(1.28, None, curl=(0.98, 1.0), fat=(-0.2, 0.3, 0.98)); c(1.44, None, curl=(0.55, 0.40), fat=(-0.25, 0, 0.98), head=(0.12, 0, 0))
    c(1.75, None, at=(0, 0, -7), turn=(0.06, 0, 0.03), curl=(0.05, 0.02), head=(0.26, 0.08, 0.05), jaw=(0.4, 0.4), buzz=0.1, **both(1.1, 0.15)); c(2.3, None, **REST)

    # --- The swarm: her wings clapped up over her back, then swept down and forward, and it pours off them (0.6) ---
    c = m.clip('Cloud', 1.5); SWEPT = dict(at=(3, 0, 1), turn=(-0.26, 0, 0), head=(-0.06, 0, 0), jaw=(0.85, 0.85), curl=(0.62, 0.55), fat=(-0.1, 0, 0.5), buzz=0.7, span=1.75, walk=0.4, glow=1, **both(-0.35, -0.05), **both((-0.4, -0.2)), **feet(f0=B(46, 20, 17)))
    c(0.0); c(0.32, None, at=(-3, 0, -6), turn=(0.06, 0, 0), head=(0.14, 0, 0), jaw=(0.1, 0.1), curl=(0.25, 0.15), fat=(0.6, 0, 0.5), buzz=0.2, span=1.6, **both(0.75, 1.5)); c(0.48, 'hit', at=(-5, 0, -7), turn=(0.02, 0, 0), fat=(0.8, 0, 0.5), **both(0.85, 1.75))
    c(0.60, 'kick', **SWEPT); c(0.84, None, **both(0.7, 1.35), at=(-1, 0, 2), curl=(0.5, 0.4)); c(0.96, 'kick', **dict(SWEPT, at=(1, 0, 2))); c(1.5, None, **HERD)

    # --- Driving it on: great slow sweeps, one side then the other ---
    c = m.clip('Herd', 1.2, True); c(0.0, **HERD); c(0.25, None, wL=(-0.25, 0.10), wR=(0.8, 1.25), at=(1, -1, 0), turn=(-0.16, 0.06, 0.08), wag=(0.18, 0.15), head=(0, 0.10, 0)); c(0.6, None, wL=(0.5, 0.75), wR=(0.5, 0.75), at=(0, 0, -1), turn=(-0.14, 0, 0), wag=(0, 0), head=(-0.02, 0, 0)); c(0.85, None, wR=(-0.25, 0.10), wL=(0.8, 1.25), at=(1, 1, 0), turn=(-0.16, -0.06, -0.08), wag=(-0.18, -0.15), head=(0, -0.10, 0))

    # --- Taking it back in: forelegs held wide, drawing it to her ---
    c = m.clip('Home', 1.0, True); c(0.0, at=(1, 0, 1), turn=(-0.34, 0, 0), head=(0.02, 0, 0), jaw=(0.6, 0.6), curl=(0.20, 0.15), fat=(0, 0, 0.5), buzz=0.2, span=1.5, walk=0.4, glow=0.6, **both(0.35, 0.35), **both((-0.3, -0.3)), **feet(f0=B(43, 27, 18)))
    c(0.5, None, at=(-2, 0, 0), turn=(-0.30, 0, 0), head=(0.12, 0, 0), jaw=(0.35, 0.35), fat=(0.2, 0.2, 0.3), glow=1, **both(0.55, 0.55), **feet(f0=B(39, 13, 16)))

    # --- The dive: down on her haunches, up (0.35), hung there, the sac swung under her sting first, and down flat (1.65) ---
    c = m.clip('Dive', 2.35); TUCK = feet(f0=B(34, 12, 8), f1=B(20, 17, 5), f2=B(6, 18, 6)); SPLAY = feet(f0=(43, 30, 0.6), f1=(21, 42, 0.6), f2=(-9, 41, 0.6))
    c(0.0, None, at=(0, 0, -3)); c(0.20, None, at=(-2, 0, -10), turn=(0.10, 0, 0), head=(0.05, 0, 0), jaw=(0.1, 0.1), curl=(0.12, 0.05), buzz=0.3, walk=0, **both(0.35, 1.10)); c(0.29, 'hit', at=(-2, 0, -12), turn=(0.06, 0, 0), curl=(0.08, 0.02), **both(0.30, 1.35))
    c(0.35, 'out', at=(0, 0, -4), up=0, turn=(-0.30, 0, 0), buzz=1, span=1.7, **both(0.30, -0.25), **STOOD); c(0.48, None, turn=(-0.55, 0, 0), curl=(-0.30, -0.25), head=(-0.05, 0, 0), jaw=(0.6, 0.6), **both(0.15, 0.2))
    c(0.65, None, at=(0, 0, 0), up=40, **TUCK); c(0.90, None, up=45, turn=(-0.10, 0, 0), curl=(0.10, 0.15), jaw=(0.3, 0.3), **both(0.05, 0.45), **TUCK); c(1.15, None, up=47, turn=(-0.35, 0, 0), curl=(-0.45, -0.60), head=(0.30, 0, 0), jaw=(0.9, 0.9), **both(0.35, 1.0), **TUCK)
    c(1.38, 'fall', up=45, turn=(-0.55, 0, 0), curl=(-0.70, -0.95), head=(0.38, 0, 0), **both(0.75, 1.45), **TUCK); c.shake(1.15, 1.6, 'at', (0.5, 0.5, 0.3), 0.05)
    c(1.65, 'kick', at=(0, 0, -14), up=0, turn=(0.04, 0, 0), curl=(-0.05, -0.05), head=(0.10, 0, 0), jaw=(0.9, 0.9), fat=(0.45, 0, 0.5), buzz=0, span=1.2, **both(0.25, -0.30), **SPLAY); c(1.71, None, at=(0, 0, -15.5), head=(0.28, 0, 0))
    c(1.87, None, at=(0, 0, -1), turn=(-0.05, 0, 0), curl=(0.10, 0.08), head=(-0.08, 0, 0), fat=(-0.12, 0, 0.5), jaw=(0.4, 0.4), **both(0.7, 0.55)); c(2.03, None, at=(0, 0, -5), turn=(0.02, 0, 0), head=(0.06, 0, 0), fat=(0.05, 0, 0.5), **SPLAY); c(2.12, None, **feet(f0=(37, 25, 5), f1=(20, 36, 4), f2=(-5, 37, 4))); c(2.35, None, **dict(REST, at=(0, 0, -3)))

    # --- The last stand: something in her gives; then reeling round and round, spewing, a bomber heaved out with every spasm (0) ---
    REEL = dict(at=(0, 0, -7), turn=(0.06, 0, 0.10), head=(0.12, 0.10, 0.14), jaw=(0.55, 0.45), curl=(0.02, -0.05), wag=(-0.12, -0.15), fat=(-0.1, 0, 0.5), buzz=0.3, walk=0.8, glow=0.6, wL=(1.25, -0.05), wR=(0.8, 0.45), aL=(0.5, 0.2), aR=(0.2, 0))
    c = m.clip('Break', 1.0); c(0.0, 'kick', at=(-5, 3, 3), turn=(-0.35, 0.20, 0.30), head=(-0.30, 0.2, 0.2), jaw=(0.95, 0.95), curl=(0.35, 0.3), wag=(0.4, 0.3), buzz=1, wL=(0.1, 0.9), wR=(0.2, 1.1), walk=0.2, l0=B(40, 20, 20)); c.shake(0.0, 0.5, 'head', (0.08, 0.14, 0.1), 0.05)
    c(0.26, 'fall', at=(-1, 5, -9), turn=(0.10, 0.10, 0.38), head=(0.30, 0.1, 0.3), curl=(0, 0), wag=(-0.2, -0.1), buzz=0.2, l0=(40, 27, 0.6), wL=(1.2, -0.1), wR=(0.6, 0.6)); c(0.34, None, at=(0, 6, -12)); c(0.60, None, at=(0, 1, -4), turn=(-0.04, 0, 0.02), head=(-0.05, -0.1, 0), jaw=(0.7, 0.7)); c(1.0, None, **dict(REEL, **STOOD))
    c = m.clip('Reel', 2.0, True, spin=-2.2)
    c(0.0, 'kick', **dict(REEL, at=(3, 0, -6), turn=(0.28, 0, 0.05), head=(-0.15, 0, 0), jaw=(0.95, 0.95), curl=(0.85, 0.95), wag=(0, 0), fat=(-0.15, 0.5, 1.0), buzz=1, glow=1, wL=(0.7, 0.4), wR=(0.4, 0.8))); c(0.08, None, curl=(0.95, 1.2), fat=(-0.15, 0.1, 1.0)); c(0.34, 'fall', curl=(0.30, 0.10), at=(1, 1, -8), turn=(0.12, 0, 0.16), jaw=(0.5, 0.4), wL=(1.2, 0.0))
    c(0.50, None, curl=(0.0, -0.05), at=(0, 2, -10), head=(0.26, 0.16, 0.22)); c(0.80, None, **dict(REEL, at=(0, -1, -5), turn=(0.02, 0, -0.10), head=(0.05, -0.18, -0.12), wag=(0.10, 0.12))); c(1.15, None, at=(0, 2, -8), turn=(0.08, 0, 0.14), head=(0.18, 0.14, 0.18), wag=(-0.15, -0.15), buzz=0.7, wR=(0.6, 0.7)); c(1.45, None, at=(0, -1, -6), turn=(0.02, 0, -0.06), head=(0.05, -0.05, 0), wag=(0, 0), buzz=0.3, fat=(0, 0.2, 0.4))
    c(1.72, None, at=(-3, 0, -9), turn=(-0.10, 0, 0), head=(0.20, 0, 0), jaw=(0.1, 0.1), curl=(0.10, -0.15), fat=(0.25, 0.45, 0.75)); c(1.89, 'hit', at=(-4, 0, -10), turn=(-0.14, 0, 0), curl=(0.08, -0.25), fat=(0.3, 0.6, 0.92)); c.shake(1.55, 1.9, 'at', (0.5, 0.8, 0.3), 0.05)

    # --- Changing phase: rocked by the blow, a scream, and wound up for what she opens the next one with (2 s) ---
    def struck(c): c(0.0, 'kick', at=(-6, -2, 1), turn=(-0.28, -0.16, -0.22), head=(-0.30, -0.1, -0.1), jaw=(0.6, 0.6), wag=(0.25, 0.2), buzz=0.8, walk=0.2, wL=(0.5, 0.8), wR=(0.2, 1.0)); c(0.24, None, at=(-2, -2, -7), turn=(0.10, -0.08, -0.08), head=(0.26, 0, 0), jaw=(0.2, 0.2), wag=(-0.1, -0.1), buzz=0.2, **both(1.1, 0.25))
    def scream(c, a, b): c(a - 0.12, 'hit', **dict(CROUCH, turn=(0.14, 0, 0), at=(-1, 0, -9), wag=(0, 0))); c(a, 'kick', **SCREAM); c(a + 0.08, None, at=(-5, 0, 8), turn=(-0.80, 0, 0)); c(b, None, at=(-4, 0, 6), turn=(-0.72, 0, 0), l0=B(45, 20, 20), r0=B(41, -14, 27)); c.shake(a, b, 'head', (0.05, 0.12, 0.07), 0.05); c.shake(a, b, 'jaw', (0.1, 0.1), 0.05)
    c = m.clip('ToHoneycomb', 2.0); struck(c); scream(c, 0.56, 1.05)
    c(1.34, None, **dict(PUSH, curl=(0.30, 0.10), fat=(0.8, 0, 0.5), span=1)); c(1.86, 'hit', **dict(PUSH, at=(-3, 0, -9), curl=(0.12, -0.30), fat=(1.25, 0.25, 0.85), jaw=(0.1, 0.1), head=(0.1, 0, 0))); c.shake(1.3, 1.9, 'at', (0.5, 0.7, 0.3), 0.05); c(2.0, None, **dict(THROW, fat=(0.2, 0.7, 0.98)))
    c = m.clip('ToFrenzy', 2.0); struck(c); c(0.40, None, at=(0, 0, -5), turn=(0.12, 0.10, 0), head=(0.20, 0.30, 0.2), glow=0.2, l0=(38, 18, 10)); c(0.52, None, l0=(40, 18, 0.6), r0=(38, -18, 10), turn=(0.12, -0.10, 0), head=(0.20, -0.30, -0.2)); c(0.64, None, r0=(40, -18, 0.6))
    scream(c, 0.86, 1.42); c(0.86, 'kick', glow=1, fat=(0.3, 0, 0.5)); c(1.70, None, at=(-3, 0, -6), turn=(0.06, 0, 0), head=(0.14, 0, 0), jaw=(0.1, 0.1), curl=(0.25, 0.15), fat=(0.6, 0, 0.5), buzz=0.2, span=1.6, **both(0.75, 1.5), **STOOD); c(1.88, 'hit', at=(-5, 0, -7), turn=(0.02, 0, 0), fat=(0.8, 0, 0.5), **both(0.85, 1.75)); c(2.0, None, **SWEPT)
    shows(m)


def shows(m):
    """How she comes (3 s: down out of her swarm, on the floor at 1.55, up on her hind legs at 2.05, the shriek at 2.25) and how she goes (3 s: struck up into the air, down in a heap at 0.75, the sac
    bursts at 1.3, nothing but bees at 2.1); BossShow.cs."""
    TUCK = feet(f0=B(34, 12, 8), f1=B(20, 17, 5), f2=B(6, 18, 6)); HANG = dict(turn=(-0.42, 0, 0), curl=(-0.28, -0.40), head=(0.22, 0, 0), jaw=(0.3, 0.3), buzz=1, span=1.7, walk=0, glow=0.6, **both(0.1, 0.35), **both((-0.2, 0.0)), **TUCK)
    SPLAY = feet(f0=(43, 30, 0.6), f1=(21, 42, 0.6), f2=(-9, 41, 0.6))
    c = m.clip('Spawn', 3.0); c(0.0, **HANG)
    c(0.40, None, turn=(-0.36, 0.14, 0.12), wag=(0.18, 0.15), head=(0.20, 0.2, 0)); c(0.80, None, turn=(-0.44, -0.14, -0.12), wag=(-0.18, -0.15), head=(0.24, -0.2, 0)); c(1.20, None, turn=(-0.34, 0, 0), wag=(0, 0), head=(0.30, 0, 0), curl=(-0.40, -0.55))
    c(1.42, 'fall', turn=(-0.24, 0, 0), jaw=(0.6, 0.6), **both(0.0, 0.9), **feet(f0=B(40, 20, 0), f1=B(20, 30, -4), f2=B(0, 32, -2)))
    c(1.55, 'kick', at=(0, 0, -13), turn=(0.10, 0, 0), curl=(0.0, 0.0), head=(0.26, 0, 0), jaw=(0.9, 0.9), fat=(0.45, 0, 0.5), buzz=0, span=1.2, **both(0.30, -0.25), **SPLAY); c(1.63, None, at=(0, 0, -15), head=(0.34, 0, 0))
    c(1.82, None, at=(0, 0, -5), turn=(0.02, 0, 0), fat=(-0.1, 0, 0.5), head=(0.12, 0, 0), jaw=(0.3, 0.3), curl=(0.1, 0.08), **both(1.1, 0.4)); c(2.10, 'hit', **dict(CROUCH, turn=(0.16, 0, 0), at=(-2, 0, -10), wag=(0, 0)), **STOOD)
    c(2.25, 'kick', **dict(SCREAM, glow=1, l0=B(47, 24, 22), r0=B(47, -24, 22))); c(2.33, None, at=(-5, 0, 9), turn=(-0.84, 0, 0)); c(2.86, None, at=(-4, 0, 6), turn=(-0.74, 0, 0)); c.shake(2.25, 2.86, 'head', (0.05, 0.14, 0.08), 0.05); c.shake(2.25, 2.86, 'jaw', (0.12, 0.12), 0.05); c(3.0, None, at=(-3, 0, 3), turn=(-0.55, 0, 0))

    c = m.clip('Death', 3.0)
    c(0.0, 'kick', at=(-6, -2, 4), up=6, turn=(-0.55, -0.20, -0.30), head=(-0.40, -0.2, -0.2), jaw=(0.95, 0.95), wag=(0.35, 0.3), curl=(0.3, 0.3), buzz=1, span=1.7, walk=0, glow=1, wL=(0.1, 0.9), wR=(0.2, 1.2), **both((-0.5, -0.2)), **TUCK); c.shake(0.0, 0.55, 'head', (0.10, 0.18, 0.12), 0.05)
    c(0.30, 'out', up=20, turn=(-0.70, 0.25, 0.35), wag=(-0.3, -0.3)); c(0.60, 'fall', up=8, turn=(0.10, 0.10, 0.60), buzz=0.4, wL=(0.9, 0.9), wR=(0.2, 1.2))
    HEAP = dict(at=(0, 4, -15), up=0, turn=(0.14, 0.05, 0.34), head=(0.42, 0.1, 0.35), jaw=(0.7, 0.4), buzz=0, wL=(1.3, -0.2), wR=(0.7, 0.5), l0=(41, 34, 0.6), l1=(20, 44, 0.6), l2=(-8, 43, 0.6), r0=(39, -20, 0.6), r1=(18, -30, 0.6), r2=(-6, -30, 0.6), wag=(0.1, 0.1), curl=(-0.05, -0.05))
    c(0.75, 'kick', **HEAP, fat=(0.4, 0, 0.5)); c(0.84, None, at=(0, 5, -17)); c(1.02, None, at=(0, 2, -9), turn=(-0.12, -0.05, 0.10), head=(0.05, -0.1, 0), fat=(0.8, 0, 0.5), r0=B(42, -16, 14), jaw=(0.9, 0.9), glow=1)     # (she tries to get up: the sac swells)
    c(1.24, 'hit', fat=(1.35, 0.3, 0.6), curl=(0.10, 0.06), at=(-1, 2, -10)); c.shake(0.95, 1.3, 'at', (0.6, 0.9, 0.4), 0.05)
    c(1.30, 'kick', fat=(-0.55, 0, 0.5), curl=(-0.10, -0.15), at=(4, 2, -9), turn=(-0.30, 0, 0), head=(-0.45, 0, 0), jaw=(1, 1), wL=(0.3, 0.9), wR=(0.3, 0.9), buzz=0.8)
    c(1.62, 'fall', **HEAP, glow=0.3); c(1.70, None, at=(0, 5, -17), head=(0.55, 0.1, 0.4)); c(1.86, None, r0=B(40, -14, 10), head=(0.30, -0.1, 0.2)); c(2.08, None, r0=(43, -20, 0.6), head=(0.58, 0.1, 0.4), jaw=(0.2, 0.1), glow=0); c.shake(1.7, 2.2, 'wL', (0.06, 0.10), 0.05); c(3.0, None, at=(0, 5, -18))


HIDE = dict(at=(-3, 0, -8), turn=(0.12, 0, 0), head=(0.26, 0, 0), jaw=(0.08, 0.08), curl=(0.42, 0.35), wag=(0, 0), fat=(0, 0, 0.5), buzz=0.35, span=1, walk=0.8, l0=(38, 5, 13), r0=(36, -2, 17), aL=(-0.2, 0.2), aR=(-0.2, 0.2), **both(1.30, 0.12))
HERD = dict(at=(0, 0, -1), turn=(-0.14, 0, 0), head=(-0.02, 0, 0), jaw=(0.3, 0.3), curl=(0.45, 0.35), wag=(0, 0), fat=(0, 0, 0.5), buzz=0.35, span=1.6, walk=0.8, glow=0.7, **both(0.5, 0.75), **both((-0.2, -0.1)), **STOOD)


def main(out):
    m = QueenRig(REST); clips(m); m.lay(); m.pose(); m.travel(); fine = m.sheet(19, 16)
    loose = m.floored(m.posed(fine)) if os.environ.get('CLOTH') == '0' else m.sac(fine); m.feelers()
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    v = m.v; m.save(out, np.hstack([v[c] for c in m.CHANNELS]), np.zeros(m.last, np.uint8), (loose - fine)[:, ::2, ::2], fine[::2, ::2])


if __name__ == '__main__': main(sys.argv[1])
