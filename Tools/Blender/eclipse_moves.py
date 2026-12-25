"""The Eclipse's moves, animated in Blender: every attack from its wind-up to its follow-through. Its crown is a hoop of eight blades it can drop round its chin, lay flat
over the floor, whirl, close over its face like a bud or burst open; its flames and its loops are strips of cloth, blown about and dragged round by the crown.
`Tools/Blender/build.sh eclipsemoves` writes Assets/Resources/Models/EclipseMoves.bytes, played by Game/Views/Models/EclipseMoves.cs on the parts of eclipse.py.
BLEND=<file.blend> saves the rig, its keys and the flames too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (EclipseMoves.cs has the same times):
  Spit, Shout, Fling, Stomp, Blaze, Storm at 0 (= the end: they go round)   Drop, DropDark, DropMad at their end (the first shot of a spiral)   Breathe, Cough, Call at 0 and halfway
  Lash: the flares' warning at 0, live from 1.0 to 1.45 (Storm too: its crescents at 0.8)   Flash, Shove at 3.0   Close at 0.75 and 4.15 (the rings)   Aim: the beams warn at 0.75, burn at its
  end   Disk: its orbs at 0.75, the pull until 4.25   Nova at 1.6   Shift: the moon's next step at 1.9 of its 2.5 s

The controls:
  at: its middle, off its place: toward what it's after, to the left of that, up   head: nod, look (to the right), tip   big, tall: its size, stretched up   eyes, brow, mouth, puff (its cheeks)
  watch: how far its head follows what it's after   lie: its crown, from round its face (0) to flat over the floor (1); drop: how far down; tilt: and tipped (nod, look); wide: its size
  spin: how fast it goes round; turn: besides what the game turns it by (radians, as the game counts them: clockwise seen from above)
  flames, loops: how long; lash: how much longer the loops that make for something are; glare; stare (an echo's colour in its eyes)
  veil: its moon, from its phase's place (0) to right over its face (1), or pushed off (below 0); moon: moved besides (right, up); mroll; sink: drawn back round its head; burn: its cracks
  slide: a change of phase: how far the moon has come from the old place to the new
  b0 .. b7: a blade, from its own eighth of the crown: how far round it, how far out, how long, its tip swept round, its tip tilted toward you (up, when the crown lies flat)"""
import math, os, sys
import numpy as np
import bpy
from mathutils import Matrix
from moves_kit import Rig, FPS, UNIT

pi = math.pi; BLADES = ['b%d' % i for i in range(8)]; RIM, BLADE = 23.6, 17.0                 # (eclipse.py; OmenBlender.cs)
SIZES = dict(at=3, head=3, big=1, tall=1, eyes=1, brow=1, mouth=1, puff=1, watch=1, lie=1, drop=1, tilt=2, wide=1, spin=1, turn=1, flames=1, loops=1, lash=1, glare=1, stare=1, veil=1, moon=2, mroll=1, sink=1, burn=1, slide=1, **{b: 5 for b in BLADES})
STRIPS = [(0.3927 + 0.7854 * i, 12.5, 'flames') for i in range(8)] + [(0.59 + 1.571 * i, 11.5, 'lashed') for i in range(4)] + [(1.38 + 2.1 * i, 11.5, 'loops') for i in range(3)]   # where round the crown, how long, by which control
ROWS = 4                                                                                      # (kept: a quarter, half, three quarters of the way out, and the tip)


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns."""
    cp, sp, cy, sy, cr, sr = math.cos(pitch), math.sin(pitch), math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll)
    return np.array([[cy * cp, sy * cp, -sp], [-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], [sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr]]).T


TO = np.array([math.cos(math.radians(40)), 0, math.sin(math.radians(40))]); FACING = np.array([TO, (0, 1, 0), np.cross(TO, (0, 1, 0))]).T                  # toward the camera, right, up the screen
DOWN = math.radians(50)                                                                       # (from there to flat over the floor)


class Sun(Rig):
    def __init__(self, rest):
        super().__init__('Eclipse', rest); self.obs = {}
        for c, n in SIZES.items():
            for q in range((n + 2) // 3): self.obs[c, q] = self.empty('%s%d' % (c, q), self.world)
    def where(self, chan): return [(self.obs[chan, i // 3], 'location', i % 3) for i in range(SIZES[chan])]

    def pose(self):
        """Every control on every frame; its blades besides, each on a spring: they bend back as the crown whips round and dip as it's thrown up or down."""
        v = self.v = {c: self.every(c) for c in SIZES}; n = self.last; dt = 1 / FPS
        rate = v['spin'][:, 0] + np.gradient(v['turn'][:, 0]) * FPS; high = v['at'][:, 2] + v['drop'][:, 0]; soft = lambda a, k: np.convolve(np.pad(a, k, 'edge'), np.ones(2 * k + 1) / (2 * k + 1), 'valid')
        round_ = np.gradient(soft(rate, 2)) * FPS; heave = np.gradient(np.gradient(soft(high, 2))) * FPS * FPS * v['lie'][:, 0]
        for c in self.clips:  # (between clips it jumps: nothing to bend for)
            a = c.lead - 1; round_[max(0, a - 3):a + 4] = 0; heave[max(0, a - 3):a + 4] = 0
        for j, (push, by, most) in enumerate(((round_, 0.55, 0.5), (-heave / BLADE, 0.40, 0.45))):
            for i, b in enumerate(BLADES):
                w = 2 * pi * (5.4 + 0.35 * ((i * 3) % 5)); x = y = 0.0
                for f in range(n):
                    for _ in range(2): y += (-w * w * x - 2 * 0.24 * w * y + by * push[f]) * dt / 2; x += y * dt / 2
                    v[b][f, 3 + j] += most * math.tanh(x / most)
        return v

    def flames(self):
        """Its flames and its loops: a strip of cloth each, held by its root on the crown and, softly, to where it means to be; Blender's cloth, a wind up and a gusting one do the rest. How far each
        kept spot of one is from there, on its own piece of the rim: toward you (up, when the crown lies flat), out, round."""
        n = self.last; v = self.v; rows = 9; U = np.linspace(0, 1, rows); P = []; keys = dict(wide=[], flames=[], lashed=[], loops=[]); faces = []
        for i, (a, l, by) in enumerate(STRIPS):
            d = np.array([0, math.cos(a), math.sin(a)]); t = np.array([0, -math.sin(a), math.cos(a)])
            for r, u in enumerate(U):
                for s in (-1, 1): P.append(d * (RIM + l * u) + t * s * 1.1); keys['wide'].append(d * RIM); [keys[k].append(d * l * u if k == by else 0 * d) for k in ('flames', 'lashed', 'loops')]
                if r: k = len(P); faces.append((k - 4, k - 3, k - 1, k - 2))
        flat = np.array(P); me = bpy.data.meshes.new('flames'); me.from_pydata([tuple(p) for p in flat], [], faces); ob = bpy.data.objects.new('flames', me); self.scene.collection.objects.link(ob); ob.parent = self.world; ob.rotation_mode = 'QUATERNION'; ob.shape_key_add(name='Basis')
        size = dict(wide=v['big'][:, 0] * v['wide'][:, 0] - 1, flames=np.maximum(0.2, v['flames'][:, 0]) * v['big'][:, 0] - 1, loops=np.maximum(0.15, v['loops'][:, 0]) * v['big'][:, 0] - 1, lashed=np.maximum(0.15, v['loops'][:, 0] + v['lash'][:, 0]) * v['big'][:, 0] - 1); want = np.repeat(flat[None], n, 0)
        for name, d in keys.items():
            k = ob.shape_key_add(name=name); k.slider_min, k.slider_max = -10, 10; d = np.array(d); k.data.foreach_set('co', (flat + d).ravel()); self.lay_dense(me.shape_keys, ('key_blocks["%s"].value' % name, 0), size[name]); want = want + size[name][:, None, None] * d
        go = -(np.cumsum(v['spin'][:, 0]) / FPS + v['turn'][:, 0]); M = np.array([FACING @ turned(v['tilt'][f, 0] - v['lie'][f, 0] * DOWN, v['tilt'][f, 1], 0) @ turned(0, 0, go[f]) for f in range(n)])
        q = np.array([tuple(Matrix(m.tolist()).to_quaternion()) for m in M])
        for i in range(1, n):
            if q[i] @ q[i - 1] < 0: q[i] = -q[i]
        for i in range(4): self.lay_dense(ob, ('rotation_quaternion', i), q[:, i])
        for i in range(3): self.lay_dense(ob, ('location', i), v['at'][:, i] + (v['drop'][:, 0] if i == 2 else 0))
        bpy.ops.object.effector_add(type='WIND', location=(0, 0, -3)); f = bpy.context.object; f.field.strength = 1.6; f.field.flow = 0.2; f.field.noise = 0.6
        bpy.ops.object.effector_add(type='TURBULENCE', location=(0, 0, 0)); f = bpy.context.object; f.field.strength = 5.0; f.field.flow = 0.2; f.field.size = 0.45; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), -np.arange(n) / FPS * 1.6)
        g = ob.vertex_groups.new(name='pin')
        for i in range(len(flat)): u = U[(i // 2) % rows]; g.add([i], 1.0 if u < 0.01 else 0.62 * (1 - u) ** 1.2 + (0.42 if 8 <= i // (2 * rows) < 12 else 0.10), 'REPLACE')  # (what's lashed is there at once)
        md = ob.modifiers.new('Cloth', 'CLOTH'); st = md.settings; st.vertex_group_mass = 'pin'
        for k, val in dict(quality=6, mass=0.10, air_damping=1.2, tension_stiffness=5, compression_stiffness=5, shear_stiffness=2, bending_stiffness=0.10, tension_damping=2, compression_damping=2, shear_damping=1, bending_damping=0.3, pin_stiffness=1.6).items(): setattr(st, k, val)
        st.use_dynamic_mesh = True; st.effector_weights.gravity = 0; md.collision_settings.use_collision = False
        off = (want if os.environ.get('CLOTH') == '0' else self.simulate(ob, md, len(flat))) - want; off = off.reshape(n, len(STRIPS), rows, 2, 3).mean(3); out = np.zeros((n, ROWS, len(STRIPS), 3))
        for i, (a, l, by) in enumerate(STRIPS):
            d = np.array([0, math.cos(a), math.sin(a)]); t = np.array([0, -math.sin(a), math.cos(a)])
            for r in range(ROWS): o = off[:, i, (r + 1) * (rows - 1) // ROWS]; o = o * np.minimum(1, 16 / np.maximum(1e-6, np.linalg.norm(o, axis=1)))[:, None]; out[:, r, i] = np.stack([o[:, 0], o @ d, o @ t], 1)
        return out


# --- Its crown ---
def crown(f): return {'b%d' % i: tuple(f(i)) for i in range(8)}


def moved(base, long=1.0, sweep=0.0, lean=0.0, out=0.0, some=lambda i: True):
    """A crown's blades, `long` times as long, swept and tilted that much further."""
    return {b: ((k[0], k[1] + out, k[2] * long, k[3] + sweep, k[4] + lean) if some(i) else k) for i, (b, k) in enumerate(base.items())}


def even(i): return i % 2 == 0
def odd(i): return i % 2 == 1


def streams(at, long, stub, sweep=0.24, lean=-0.16):
    """The blades named in `at` = {blade: degrees round}, long, their tips swept back but on their streams; the others drawn in."""
    return crown(lambda i: (math.radians(at[i] - 45 * i) - 0.42 * sweep, 0, long, sweep, lean) if i in at else (0, -1, stub, sweep, 0.25))


SPREAD = crown(lambda i: (0, 0, 1 if even(i) else 0.72, 0, 0)); FOUR = streams({0: 0, 2: 90, 4: 180, 6: 270}, 1.35, 0.55); FIVE = streams({0: 0, 1: 72, 3: 144, 5: 216, 7: 288}, 1.40, 0.35, 0.30)
THREE = streams({0: -8, 1: 8, 2: 112, 3: 128, 5: 232, 6: 248}, 1.35, 0.30, 0.10)               # (a pair to each stream, like jaws)
BUD = crown(lambda i: (0, 0, 1.62 if even(i) else 1.45, 0, 2.32 if even(i) else 2.18)); BURST = crown(lambda i: (0, 1, 2.0 if even(i) else 1.5, 0, -0.30))
GRIP = crown(lambda i: (0, 0, 2.5 if even(i) else 2.1, 0, 1.82 if even(i) else 1.66))         # (round the moon before its face)
SCYTHES = crown(lambda i: (0, 0, 1.35 if even(i) else 1.0, 0.95, 0.10)); WHEEL = crown(lambda i: (0, 1.5, 1.6 if even(i) else 1.3, 1.02, 0)); STAR = crown(lambda i: (0, 0, 1.75 if even(i) else 1.3, 0, -0.12))
RAILS = crown(lambda i: {0: (0, 0, 0.62, 0, 0.95), 1: (-0.52, 0, 1.7, -0.26, -0.10), 7: (0.52, 0, 1.7, 0.26, -0.10), 3: (0.52, 0, 1.7, 0.26, -0.10), 4: (0, 0, 0.62, 0, 0.95), 5: (-0.52, 0, 1.7, -0.26, -0.10)}.get(i, (0, 0, 0.85, 0, 0.55)))   # a pair along each side of either beam, a hammer over it
REIN = crown(lambda i: {0: (0, 0, 1.75, 0, -0.10), 1: (-0.40, 0, 1.35, -0.25, -0.05), 7: (0.40, 0, 1.35, 0.25, -0.05)}.get(i, (0, 0, 0.95 if i in (3, 4, 5) else 0.7, 0, 0.30)))      # three toward what it hauls, the rest its weight against it
ON = dict(lie=0, drop=0, wide=1, tilt=(0, 0)); LOW = dict(lie=1, drop=-11, wide=1.06, tilt=(0, 0))
REST = dict(at=(0, 0, 0), head=(0.03, 0, 0), big=1, tall=1, eyes=1, brow=0, mouth=0, puff=0, watch=0.35, spin=0.10, turn=0, flames=1, loops=1, lash=0, glare=0, stare=0, veil=0, moon=(0, 0), mroll=0, sink=0, burn=0, slide=0, **ON, **SPREAD); BARE = {k: v for k, v in REST.items() if k not in BLADES}


def clips(m):
    # --- Between attacks: hanging there, breathing, looking it over ---
    c = m.clip('Stand', 5.0, True); c(0.0, **REST); c(1.2, None, at=(0, 0, 1.4), head=(-0.03, 0.10, 0.03), big=1.012, loops=1.12, flames=1.08, mroll=0.05, moon=(0.4, 0.5), **moved(SPREAD, 1.06, lean=0.05)); c(2.5, None, at=(0, 0, 0.2), head=(0.05, 0.02, -0.02), big=1.0, loops=0.92, flames=0.95, brow=0.1, mroll=0, moon=(0, 0.8), **SPREAD)
    c(3.8, None, at=(0, 0, -1.2), head=(0.02, -0.11, -0.04), big=0.99, loops=1.06, flames=1.05, brow=-0.1, mroll=-0.05, moon=(-0.4, 0.2), **moved(SPREAD, 1.04, lean=0.04, some=odd)); c(3.95, None, eyes=1); c(4.02, None, eyes=0.08); c(4.09, None, eyes=1)

    # --- A breath of shots: its cheeks filled, its head back, and blown out (0) ---
    c = m.clip('Spit', 1.0, True); c(0.0, 'kick', at=(-2, 0, 1), head=(-0.16, 0, 0), big=1.03, tall=1.02, eyes=0.45, brow=-0.5, mouth=0.10, puff=1.0, watch=1, flames=0.8, spin=0.1, **moved(SPREAD, 0.92, lean=0.42))
    c(0.09, 'out', at=(8, 0, -1.5), head=(0.20, 0, 0), big=0.99, tall=0.96, eyes=0.85, brow=-0.7, mouth=1.15, puff=-0.35, glare=0.25, flames=1.35, **moved(SPREAD, 1.12, lean=-0.34)); c(0.24, None, at=(4, 0, -0.5), head=(0.12, 0, 0), mouth=0.75, puff=0.05, glare=0, flames=1.1, **moved(SPREAD, 1.0, lean=0.08))
    c(0.46, None, at=(0, 0, 0), head=(0.03, 0, 0), big=1, tall=1, eyes=1, brow=0, mouth=0.05, puff=0, watch=0.7, flames=1, **SPREAD); c(0.84, None, at=(-3.5, 0, 1.5), head=(-0.20, 0, 0), big=1.035, tall=1.03, eyes=0.5, brow=-0.3, mouth=0.08, puff=0.9, watch=1, **moved(SPREAD, 0.9, lean=0.38))

    # --- The spirals: its crown lifted, wound back, dropped round its chin and let go: a blade to every stream, whirling with them ---
    def drop(name, blades, back, **low):
        c = m.clip(name, 0.75); c(0.0); c(0.26, None, at=(0, 0, 3), head=(-0.16, 0, 0.04), big=1.03, tall=1.05, eyes=0.7, brow=-0.3, mouth=0.1, lie=0.45, drop=5, wide=0.94, turn=-0.45 * back, spin=0, watch=0.4, **moved(SPREAD, 0.85, lean=0.55))
        c(0.40, 'fall', lie=0.9, drop=6, wide=0.94, turn=-0.95 * back, at=(0, 0, 3.5), **moved(blades, 0.75, lean=0.75)); c(0.55, 'kick', at=(0, 0, -4), head=(0.16, 0, -0.03), big=0.99, tall=0.90, lie=1, drop=-14, wide=1.14, turn=-1.10 * back, eyes=1.1, mouth=0.5, glare=0.35, **moved(blades, 1.05, lean=-0.12))
        c(0.75, None, **dict(dict(REST, **LOW), turn=0, **blades, **low))
    MILL = dict(at=(0, 0, -2), head=(0.06, 0, 0), eyes=0.75, brow=-0.45, mouth=0.28, flames=1.15, glare=0.10, watch=0.5, spin=3.0)
    drop('Drop', FOUR, 1, **MILL); c = m.clip('Whirl', 1.2, True); c(0.0, **dict(dict(REST, **LOW), **FOUR, **MILL))
    for k in range(4): a = k * pi / 2; c(0.3 * k, None, tilt=(0.09 * math.sin(a), 0.09 * math.cos(a)), at=(0, 0, -2 + 0.9 * math.cos(2 * a)), head=(0.06 + 0.04 * math.cos(a), 0.10 * math.sin(a), 0.07 * math.sin(a + 0.6)), wide=1.06 + 0.03 * (k % 2), mouth=0.28 + 0.12 * (k % 2), **moved(FOUR, 1.0 + 0.05 * (k % 2), lean=0.05 * (k % 2)))
    DUSK = dict(at=(0, 0, -3), head=(0.20, 0, 0), eyes=0.40, brow=-0.7, mouth=0.10, flames=1.25, watch=0.5, spin=1.9, burn=0.35, veil=0.12)
    drop('DropDark', THREE, 1, **DUSK); c = m.clip('Gloom', 1.6, True); c(0.0, **dict(dict(REST, **LOW), **THREE, **DUSK))
    for k in range(4): a = k * pi / 2; c(0.4 * k, None, tilt=(0.06 * math.sin(a), 0.06 * math.cos(a)), at=(0, 0, -3 + 0.8 * math.cos(2 * a)), head=(0.20 + 0.03 * math.cos(a), 0.08 * math.sin(a), 0.05 * math.sin(a)), eyes=0.40 - 0.10 * (k % 2), burn=0.35 + 0.35 * (k % 2), **{b: (q[0] + (0.10 if (q[0] + i * pi / 4) % (2 * pi / 3) > 1 else -0.10) * (k % 2) * (q[2] > 1), *q[1:]) for i, (b, q) in enumerate(THREE.items())})
    RAGE = dict(veil=-0.45, at=(0, 0, -2), head=(-0.04, 0, 0), eyes=1.30, brow=-0.9, mouth=0.75, flames=1.55, loops=1.25, glare=0.28, watch=0.3, burn=0.7)
    drop('DropMad', FIVE, 1, **RAGE, spin=3.17)
    for name, s in (('Frenzy', 1), ('Frenzy2', -1)):  # (it goes one way, then the other)
        c = m.clip(name, 0.8, True); way = FIVE if s > 0 else crown(lambda i: (FIVE['b%d' % i][0] + 0.84 * 0.30 * (FIVE['b%d' % i][2] > 1), *FIVE['b%d' % i][1:3], -0.30, FIVE['b%d' % i][4])); c(0.0, **dict(dict(REST, **LOW), **way, **RAGE, spin=3.17 * s))
        for k in range(4): a = k * pi / 2; c(0.2 * k, None, tilt=(0.17 * math.sin(a) * s, 0.17 * math.cos(a)), at=(1.5 * math.cos(a), 1.5 * math.sin(a) * s, -2 + 1.5 * math.cos(2 * a)), head=(-0.04 + 0.12 * math.cos(a), 0.16 * math.sin(a) * s, 0.12 * math.cos(a) * s), mouth=0.75 + 0.35 * (k % 2), **moved(way, 1.0 + 0.08 * (k % 2), lean=0.08 * (k % 2)))
        c.shake(0.0, 0.8, 'at', (0.7, 0.7, 0.5), 0.05)

    # --- The rings: a breath drawn up, its crown gathered over its brow, then slammed down flat and shouted out (0) ---
    def shout(c, L, k, **more):
        c(0.0, 'kick', **dict(dict(at=(0, 0, 5), head=(0.10, 0, 0), big=0.97, tall=1.09, eyes=0.35, brow=-0.6, mouth=0.10, puff=0.5, watch=0.4, lie=0.92, drop=5, wide=0.80, tilt=(0, 0), flames=0.7, loops=0.8, glare=0.15 * k, spin=0.6, **moved(SPREAD, 0.9, sweep=0.5, lean=1.0)), **more))
        c(0.08, 'out', at=(0, 0, -5), head=(-0.24, 0, 0), big=1.05 + 0.02 * k, tall=0.86, eyes=1.35, brow=0.8, mouth=1.35, puff=-0.2, lie=1, drop=-13, wide=1.30 + 0.05 * k, flames=1.7, loops=1.5, glare=0.45 * k, **moved(STAR, 1.0, lean=-0.12)); c(0.22, None, at=(0, 0, -1), head=(-0.18, 0, 0), big=1.03, tall=1.04, eyes=1.25, mouth=1.15, wide=1.22, drop=-11, glare=0.15 * k, flames=1.35, **moved(STAR, 0.88, lean=0.10))
        c(0.42, None, at=(0, 0, -2), head=(-0.02, 0, 0), big=1, tall=1, eyes=1.0, brow=0, mouth=0.55, puff=0, wide=1.08, drop=-9, glare=0, flames=1, loops=1, **moved(SPREAD, 1.1, lean=0.05)); c(L - 0.16, None, at=(0, 0, 4), head=(0.06, 0, 0), big=0.98, tall=1.07, eyes=0.5, brow=-0.4, mouth=0.22, puff=0.2, lie=0.92, drop=4, wide=0.84, flames=0.75, loops=0.8, **moved(SPREAD, 0.92, sweep=0.35, lean=0.85))
    c = m.clip('Shout', 1.0, True); shout(c, 1.0, 1)
    c = m.clip('Blaze', 1.4, True); shout(c, 1.4, 2, sink=1, burn=0.9); c(0.80, None, at=(0, 0, 1), head=(0.10, 0.10, 0.05), burn=0.6, glare=0.1, **moved(SPREAD, 1.15, sweep=0.15, lean=0.25)); c.shake(0.85, 1.39, 'at', (0.9, 0.9, 0.7), 0.05)

    # --- The flares: its loops pressed back into the crown while the lanes glow, then lashed out down them (1.0 to 1.45) ---
    PRESS = dict(at=(0, 0, 1), head=(0.12, 0, 0), big=0.95, tall=0.95, eyes=0.45, brow=-0.9, mouth=0.05, puff=0.3, watch=1, lie=1, drop=-9, wide=0.86, lash=-0.75, loops=0.9, flames=0.7, glare=0.40); THROW = dict(at=(0, 0, -4), head=(-0.10, 0, 0), big=1.05, tall=0.90, eyes=1.3, brow=-0.4, mouth=1.05, puff=0, lash=3.0, wide=1.20, drop=-12, flames=1.6, glare=0.55)
    c = m.clip('Lash', 2.0, True); c(0.0, None, **dict(dict(REST, **LOW), at=(0, 0, 0), eyes=0.8, brow=-0.5, watch=1, **moved(SPREAD, 1.0, lean=0.2))); c(0.34, None, at=(0, 0, 1.5), head=(-0.06, 0, 0), eyes=0.9, lash=0.35, big=1.02, tall=1.03, **moved(SPREAD, 0.95, sweep=0.2, lean=0.4)); c(0.78, None, **PRESS, spin=0.5, **moved(SPREAD, 0.8, sweep=0.6, lean=0.85)); c(0.94, 'hit', **dict(PRESS, big=0.94, glare=0.6, lash=-0.85), **moved(SPREAD, 0.78, sweep=0.65, lean=0.95)); c.shake(0.55, 0.98, 'at', (0.9, 0.9, 0.6), 0.05)
    c(1.02, None, **THROW, spin=0.1, **moved(SPREAD, 1.35, lean=-0.22)); c(1.14, None, lash=2.5, mouth=0.9, at=(0, 0, -2.5), tall=1.0, big=1.02, **moved(SPREAD, 1.2, lean=0.02)); c(1.42, None, lash=2.7, mouth=0.8, glare=0.35, **moved(SPREAD, 1.22, lean=-0.05)); c.shake(1.03, 1.45, 'at', (0.8, 0.8, 0.5), 0.05); c(1.68, None, **dict(LOW, wide=1.05), at=(0, 0, -1), head=(0.05, 0, 0), big=1, tall=1, eyes=0.9, brow=-0.3, mouth=0.2, lash=-0.1, flames=1, glare=0, **moved(SPREAD, 1.0, lean=0.12))

    # --- Its moon: caught on a rein of fire and hauled round, its weight thrown the other way ---
    HAUL = dict(at=(-10, 0, 0), head=(0.0, 0, 0), eyes=0.7, brow=-0.8, mouth=0.35, watch=1, lash=1.0, flames=1.3, spin=1.2, tilt=(0, 0), moon=(0, 0))
    c = m.clip('Catch', 0.75); c(0.0); c(0.24, None, at=(-3, 0, 2), head=(-0.08, 0, 0), eyes=1.1, watch=1, lie=0.7, drop=0, wide=0.95, turn=0.9, **moved(REIN, 0.7, lean=0.5)); c(0.36, 'hit', at=(-4, 0, 2.5), lie=0.95, drop=0, turn=1.15, mouth=0.1, **moved(REIN, 0.7, lean=0.6)); c(0.47, None, at=(9, 0, -3), head=(0.08, 0, 0), lie=1, drop=-11, wide=1.08, turn=-0.12, lash=1.6, mouth=0.8, eyes=1.2, **moved(REIN, 1.15)); c(0.75, None, **dict(dict(BARE, **LOW), **HAUL), **REIN)
    c = m.clip('Haul', 1.0, True); c(0.0, **dict(dict(BARE, **LOW), **HAUL), **REIN); c(0.30, None, at=(-3, -1.5, 1), head=(0.05, 0.05, 0.05), mouth=0.2, tilt=(0.07, -0.05), turn=-0.12, lash=1.15, **moved(REIN, 1.08, lean=0.05)); c(0.52, 'hit', at=(-2.5, -1.5, 1.2), turn=-0.14, tall=1.02, **moved(REIN, 1.08, lean=0.06)); c(0.66, None, at=(-15, 2.5, -3), head=(-0.08, -0.05, -0.05), mouth=0.75, tall=0.95, tilt=(-0.08, 0.06), turn=0.12, lash=0.8, **moved(REIN, 0.95, sweep=-0.10)); c(0.84, None, at=(-12, 1, -1), tall=1, turn=0.03)

    # --- The flash: its moon shoved off, its crown shut over its face like a bud on its held breath, then burst open (3.0). `Shove`: when the moon is all over its face: gripped, and torn off it ---
    for name, held, off, near in (('Flash', BUD, -0.42, 0.0), ('Shove', GRIP, -1.1, 0.35)):
        c = m.clip(name, 4.2); c(0.0); c(0.30, None, at=(0, 0, 3), head=(-0.20, 0, 0), big=1.03, eyes=1.35, brow=0.9, mouth=0.75, puff=-0.4, wide=1.06, flames=1.2, veil=-0.12 if near == 0 else 0.0, **moved(SPREAD, 1.1, lean=-0.25)); c(0.62, None, at=(0, 0, 1), head=(0.10, 0, 0), eyes=0.10, brow=-0.6, mouth=0.0, puff=1.0, big=1.0, wide=1.0, flames=0.8, loops=0.7, glare=0.10, spin=0.2, veil=off * 0.8 if near == 0 else near, **moved(held, 0.9, lean=-0.35))
        c(0.95, None, at=(0, 0, 0), head=(0.12, 0, 0), eyes=0.06, puff=1.0, big=1.01, glare=0.15, loops=0.35, flames=0.6, veil=off if near == 0 else near, spin=0.3, **held); c(2.0, None, at=(0, 0, 2), big=1.09, tall=1.0, glare=0.45, flames=0.8, loops=0.3, puff=1.25, spin=0.8, head=(0.08, 0, 0), burn=0.5, **moved(held, 1.05, lean=-0.10)); c(2.72, None, at=(0, 0, 3), big=1.15, glare=0.78, flames=1.1, loops=0.35, puff=1.4, spin=1.6, burn=1, **moved(held, 1.06, lean=-0.22)); c(2.92, 'hit', at=(0, 0, 1.5), big=1.02, tall=0.94, glare=0.9, spin=1.6, eyes=0.05, flames=0.6, loops=0.3, wide=0.94, veil=off if near == 0 else near, **moved(held, 0.95, lean=0.06))
        for t0, t1, a in ((1.2, 2.0, 0.4), (2.0, 2.6, 0.9), (2.6, 3.0, 1.6)): c.shake(t0, t1, 'at', (a, a, a * 0.7), 0.05)
        c(3.0, 'out', at=(0, 0, 1), head=(-0.10, 0, 0), big=1.10, tall=1.0, eyes=0.6, mouth=0.6, glare=1, wide=1.05, spin=1.0, **moved(held, 0.9, lean=-0.7)); c(3.07, None, at=(0, 0, 4), head=(-0.30, 0, 0), big=1.38, tall=1.05, eyes=1.6, brow=1, mouth=1.45, puff=-0.3, glare=1, wide=1.25, flames=2.4, loops=2.1, veil=off * (1.6 if near == 0 else 1.0), mroll=0.8, **BURST)
        c(3.30, None, at=(0, 0, 2), big=1.18, glare=0.8, wide=1.12, flames=1.8, loops=1.6, veil=off * 1.3 if near == 0 else off * 0.8, **moved(BURST, 0.86, lean=0.14)); c(3.62, None, at=(0, 0, -2.5), head=(0.16, 0, 0.05), big=0.96, tall=0.96, eyes=0.45, brow=0.2, mouth=0.40, puff=0, glare=0.15, wide=1.0, flames=0.7, loops=0.7, spin=0.1, burn=0.2, veil=off * 0.4, **moved(SPREAD, 0.9, lean=0.30)); c(4.2, None, **dict(REST, at=(0, 0, -0.5)))

    # --- The pull: its mouth wide and everything drawn in, a gulp with each volley, its crown clicking round to the next (0 and 0.5). `Cough`: once it's full, blown back out ---
    GAPE = dict(at=(2, 0, -2), head=(0.22, 0, 0), big=1.0, tall=1.05, eyes=0.55, brow=0.35, mouth=1.30, puff=-0.9, watch=0.7, flames=0.7, loops=0.7, spin=0.6)
    c = m.clip('Gape', 0.75); c(0.0); c(0.30, None, at=(-3, 0, 2), head=(-0.15, 0, 0), eyes=0.4, mouth=0.05, puff=0.3, tall=0.94, lie=0.5, drop=2, wide=1.0, **moved(SPREAD, 0.9, lean=0.5)); c(0.52, 'over', at=(-1, 0, 0), head=(-0.05, 0, 0), mouth=0.5, lie=0.95, drop=-6, wide=1.2, **moved(FOUR, 1.1, lean=0.1)); c(0.75, None, **dict(dict(BARE, **LOW), **GAPE, wide=1.22), **FOUR)
    for name, open_, pull in (('Breathe', 1.30, True), ('Cough', 0.55, False)):
        c = m.clip(name, 1.0, True)
        for h in range(2):
            t = 0.5 * h; w = 0.08 if h else -0.08
            c(t, 'kick', **dict(dict(BARE, **LOW), **dict(GAPE, mouth=open_ if pull else 0.08, puff=-0.9 if pull else 1.0, tilt=(0.0, w * 0.5)), wide=1.10 if pull else 0.94, turn=0.0), **moved(FOUR, 0.95, lean=0.22 if pull else 0.45))
            c(t + 0.07, 'out', at=(4 if pull else 7, 0, -4), head=(0.28, w, w), tall=0.94, big=1.02, mouth=open_ + 0.15 if pull else 1.1, puff=-0.5 if pull else -0.3, wide=1.26, turn=-0.05, flames=1.3, glare=0.2, **moved(FOUR, 1.12, lean=-0.10)); c(t + 0.24, None, at=(1, 0, -1), head=(0.18, w * 0.5, 0), tall=1.03, big=0.99, mouth=open_ if pull else 0.4, puff=-1.0 if pull else 0.3, wide=1.16, turn=-0.145, flames=0.75, glare=0, **moved(FOUR, 1.0, sweep=0.15, lean=0.08)); c(t + 0.36, 'hit', turn=-0.21, wide=1.14, at=(0, 0, 0), **moved(FOUR, 0.98, sweep=0.18, lean=0.14))

    # --- The crescents: its blades turned to scythes, its whole crown wound back and whipped round, one flung off it (0) ---
    WOUND = dict(at=(-6, 3, 2), head=(-0.08, -0.30, -0.34), big=1.0, eyes=0.6, brow=-0.9, mouth=0.25, watch=1, wide=0.95, tilt=(-0.05, -0.30), turn=-1.25, flames=1.0, spin=0)
    c = m.clip('Fling', 1.2, True); c(0.0, 'out', at=(4, 1, 0), head=(0.08, 0.05, 0.05), big=1.03, eyes=1.1, brow=-0.7, mouth=0.9, watch=1, wide=1.12, tilt=(0.10, 0.10), turn=-0.15, flames=1.5, glare=0.25, spin=0, mroll=0.15, **moved(SCYTHES, 1.20, sweep=-0.25)); c(0.11, 'out', at=(8, -3, -2), head=(0.14, 0.28, 0.32), mouth=1.0, tilt=(0.10, 0.32), turn=0.95, wide=1.15, glare=0.15, mroll=0.3, **moved(SCYTHES, 1.1, sweep=-0.45)); c(0.34, None, at=(4, -2, -1), head=(0.08, 0.20, 0.20), big=1.0, eyes=0.9, mouth=0.4, turn=1.12, tilt=(0.03, 0.15), wide=1.02, flames=1.1, glare=0, mroll=0.1, **moved(SCYTHES, 0.95, sweep=-0.2))
    c(0.62, None, at=(-1, 1, 1), head=(0, -0.08, -0.08), mouth=0.15, turn=0.25, tilt=(0, -0.08), mroll=0, **moved(SCYTHES, 0.9)); c(1.0, None, **WOUND, **moved(SCYTHES, 1.0, sweep=0.12)); c(1.10, 'fall', **dict(WOUND, at=(-7, 3.4, 2.4), turn=-1.32), **moved(SCYTHES, 1.0, sweep=0.18))

    # --- The dark drawn in: its crown flung wide to the far edge of it, then hauled shut, heave by heave, with the ring (thrown out at 0.75 and 4.15) ---
    WIDE = dict(at=(0, 0, 4), head=(-0.26, 0, 0), big=1.04, tall=1.05, eyes=1.1, brow=0.6, mouth=0.9, puff=0, lie=1, drop=-6, wide=1.55, flames=1.6, loops=1.5, burn=1, veil=0.10); c = m.clip('Close', 7.45); c(0.0)
    c(0.42, None, at=(0, 0, -2), head=(0.22, 0, 0), eyes=0.35, brow=-0.6, big=0.96, tall=0.94, mouth=0.05, lie=0.7, drop=-2, wide=0.80, flames=0.6, **moved(SPREAD, 0.7, sweep=0.5, lean=0.9))
    for h, t0 in enumerate((0.75, 4.15)):
        if h: c(t0 - 0.25, None, at=(0, 0, -2), head=(0.24, 0, 0), eyes=0.25, wide=0.78, drop=-4, big=0.96, burn=0.8, **moved(SPREAD, 0.75, sweep=0.6, lean=1.05))
        c(t0 - 0.10, 'hit', wide=0.80, **moved(SPREAD, 0.7, sweep=0.6, lean=1.0)); c(t0, 'out', **WIDE, spin=0.2, **moved(STAR, 1.35, lean=-0.06)); c(t0 + 0.25, None, wide=1.48, at=(0, 0, 3), head=(-0.18, 0, 0), mouth=0.5, burn=0.6, **moved(STAR, 1.25, lean=0.06))
        for k in range(3):  # (three heaves)
            t = t0 + 0.55 + 0.85 * k; w = 1.42 - 0.20 * k; s = 1 if (k + h) % 2 else -1
            c(t, 'hit', wide=w, at=(0, 0, 3 - k), head=(-0.10 + 0.06 * k, 0.10 * s, 0.05 * s), eyes=0.6 - 0.12 * k, brow=-0.5, mouth=0.15, tall=1.04, flames=1.1, **moved(STAR, 1.15 - 0.10 * k, sweep=0.12 * k, lean=0.10 + 0.22 * k)); c(t + 0.26, 'out', wide=w - 0.27, at=(0, 0, -3), head=(0.16 + 0.05 * k, -0.06 * s, -0.04 * s), eyes=0.28, brow=-0.9, mouth=0.45, tall=0.93, spin=1.2, veil=0.10 + 0.08 * k, flames=0.8, **moved(STAR, 1.0 - 0.10 * k, sweep=0.30 + 0.12 * k, lean=0.36 + 0.24 * k)); c(t + 0.60, None, wide=w - 0.21, tall=1.0, spin=0.2, mouth=0.1)
    c(7.45, None, **dict(REST, eyes=0.7))

    # --- The Colossus's stomp: heaved up, hung there, and brought down on the floor (0) ---
    c = m.clip('Stomp', 1.6, True); c(0.0, 'kick', at=(0, 0, -8), head=(0.20, 0, 0), big=1.02, tall=0.80, veil=0, eyes=0.4, brow=-1, mouth=0.15, lie=1, drop=-13, wide=1.10, flames=0.8, loops=0.8, stare=1, spin=0, moon=(0, -3), burn=1, **moved(SPREAD, 1.2, lean=0.10)); c(0.07, 'out', at=(0, 0, -9.5), tall=0.70, big=1.06, mouth=1.3, eyes=1.4, wide=1.40, flames=1.9, loops=1.7, veil=-0.55, moon=(0, -4), glare=0.4, **moved(STAR, 1.05, lean=0.20)); c(0.22, None, at=(0, 0, -3), tall=1.08, big=1.0, mouth=0.9, wide=1.18, flames=1.2, loops=1.1, veil=-0.45, moon=(0, 3), mroll=0.3, burn=0.7, glare=0, **moved(SPREAD, 1.2, lean=-0.10)); c(0.40, None, at=(0, 0, -5), head=(0.08, 0, 0), tall=0.96, mouth=0.4, wide=1.08, moon=(0, -0.5), mroll=0, **moved(SPREAD, 1.05, lean=0.08))
    c(0.72, None, at=(0, 0, -7), head=(0.18, 0, 0), tall=0.90, eyes=0.6, mouth=0.1, lie=1, drop=-11, burn=0.5, **moved(SPREAD, 0.95, lean=0.15)); c(1.18, None, at=(0, 0, 21), head=(-0.24, 0, 0), tall=1.12, veil=-0.10, eyes=1.1, brow=-0.5, mouth=0.5, lie=0.75, drop=7, wide=0.95, burn=0.9, **moved(SPREAD, 1.1, sweep=0.2, lean=0.50)); c(1.40, 'fall', at=(0, 0, 25), head=(0.10, 0, 0), tall=1.04, veil=0, lie=0.9, drop=8, wide=0.92, mouth=0.2, **moved(SPREAD, 1.1, sweep=0.2, lean=0.65)); c.shake(0.0, 0.30, 'at', (1.0, 1.0, 0.5), 0.05)

    # --- The Lich's beams: its blades paired into two barrels, the hammers cocked (warning at 0.75), dropped at its end; then round with them ---
    AIMED = dict(veil=-0.30, at=(0, 0, -3), head=(0.06, 0, 0), eyes=0.6, brow=-0.8, mouth=0.2, stare=1, burn=0.7, watch=0.6, flames=0.9, **LOW)
    c = m.clip('Aim', 1.75); c(0.0); c(0.34, None, at=(0, 0, 3), head=(-0.15, 0, 0), lie=0.6, drop=3, wide=0.95, eyes=0.8, stare=0.5, **moved(SPREAD, 0.8, lean=0.6)); c(0.66, None, **AIMED, **moved(RAILS, 0.85, lean=0.15)); c(0.80, None, at=(0, 0, -4), **moved(RAILS, 1.05)); c(1.45, None, at=(0, 0, -2), big=0.95, tall=1.04, glare=0.35, eyes=0.45, wide=0.98, puff=0.7, **moved(RAILS, 0.92, lean=0.10)); c(1.66, 'hit', at=(0, 0, -1.5), big=0.94, glare=0.5, **moved(RAILS, 0.88, lean=0.16)); c.shake(1.1, 1.75, 'at', (0.7, 0.7, 0.4), 0.05); fired = crown(lambda i: (0, 0, 1.0, 0, 0.05) if i in (0, 4) else RAILS['b%d' % i])
    c(1.75, None, **dict(AIMED, at=(0, 0, -5), tall=0.92, big=1.04, eyes=1.3, mouth=0.9, glare=0.5, wide=1.16), **moved(fired, 1.12, out=-1))
    c = m.clip('Beams', 1.0, True); c(0.0, **dict(dict(BARE, **AIMED), mouth=0.6, wide=1.08, spin=0.61), **fired); c(0.25, None, at=(0, 0, -2), mouth=0.75, tilt=(0.03, 0.02), burn=1, **moved(fired, 1.04, out=-1)); c(0.5, None, at=(0, 0, -3), mouth=0.6, tilt=(0, -0.03), **fired); c(0.75, None, at=(0, 0, -2.4), mouth=0.8, tilt=(-0.03, 0.02), burn=0.8, **moved(fired, 1.03, out=-0.6)); c.shake(0.0, 1.0, 'at', (0.8, 0.8, 0.4), 0.05)
    for i in (1, 3, 5, 7): c.shake(0.0, 1.0, 'b%d' % i, (0.012, 0.35, 0, 0.02, 0.03), 0.05 + 0.006 * i)

    # --- The Herald's storm: its face thrown up to it, half its crown and then the other half stabbed up to call each volley down (0 and 0.6) ---
    c = m.clip('Call', 1.2, True); SKY = dict(veil=-0.35, at=(-2, 0, 4), head=(-0.40, 0, 0), eyes=1.1, brow=0.5, mouth=0.55, watch=0.2, stare=1, flames=1.35, lie=-0.25, wide=1.05, spin=0.25)
    for h, half in enumerate((even, odd)):
        t = 0.6 * h; s = 1 if h else -1; other = odd if h == 0 else even; tall = crown(lambda i: (0, 1.5, 1.95, 0, -0.10) if half(i) else (0, -1, 0.70, 0, 0.45)); c(t, 'kick', **dict(BARE, **dict(SKY, at=(-3, 0, 7), head=(-0.52, 0.08 * s, 0.08 * s), mouth=1.1, burn=1, glare=0.35)), **tall)
        c(t + 0.10, None, at=(3, 0, -1), head=(-0.12, 0.05 * s, -0.10 * s), mouth=0.8, eyes=1.35, brow=-0.4, tall=0.95, glare=0.1, flames=1.6, **moved(tall, 0.92, lean=0.25)); c(t + 0.28, None, at=(0, 0, 1), head=(-0.25, 0, -0.04 * s), mouth=0.35, eyes=1.0, tall=1.0, burn=0.5, glare=0, flames=1.2, **moved(SPREAD, 1.1, lean=0.15)); c(t + 0.47, 'hit', at=(-1, 0, 3), head=(-0.34, -0.05 * s, 0), mouth=0.3, brow=0.4, tall=1.05, **crown(lambda i: (0, -1, 0.75, 0, 0.35) if other(i) else (0, 0, 1.0, 0, 0.30)))

    # --- The Singularity's disk: its moon swallows it to a black sun, its crown swept flat into a wheel round it, everything drawn in, then flung wider and wider (its orbs at 0.75, the pull until 4.25) ---
    HOLE = dict(sink=1, veil=1, lie=1, drop=0, stare=1, burn=1, eyes=0.5, mouth=0, watch=0, spin=1.1, mroll=0); c = m.clip('Disk', 6.45); c(0.0); c(0.28, None, at=(0, 0, 3), head=(-0.18, 0, 0), eyes=1.4, brow=0.9, mouth=0.9, veil=-0.3, wide=1.1, stare=0.4, **moved(SPREAD, 1.1, lean=-0.2)); c(0.60, 'hit', at=(0, 0, 0), big=0.80, wide=0.86, **dict(HOLE, sink=0.95, lie=0.9), **moved(WHEEL, 0.8, lean=0.4)); c(0.75, 'out', big=0.72, wide=0.88, **HOLE, **moved(WHEEL, 0.8, lean=0.3)); c(0.92, None, at=(0, 0, -1), big=1.0, wide=1.6, glare=0.3, flames=1.6, loops=1.4, **moved(WHEEL, 1.15))
    for k in range(5): t = 1.35 + 0.56 * k; c(t, None, big=0.90, wide=1.25, glare=0, spin=2.4, flames=0.8, loops=0.7, at=(0, 0, -1), tilt=(0.10 * math.sin(k * 1.9), 0.10 * math.cos(k * 1.9)), **moved(WHEEL, 0.95, sweep=0.14, lean=0.15)); c(t + 0.26, None, big=1.0, wide=1.48, at=(0, 0, 0.5), flames=1.1, **moved(WHEEL, 1.05, lean=0.02))
    c(4.10, 'hit', big=0.78, wide=0.95, spin=1.5, tilt=(0, 0), **moved(WHEEL, 0.85, sweep=0.1, lean=0.35)); c(4.25, 'out', big=0.80, wide=1.0, glare=0.4, **WHEEL); c(4.42, None, big=1.12, wide=1.9, flames=2.0, loops=1.9, glare=0.2, spin=3.2, **moved(WHEEL, 1.3, sweep=-0.35)); c(5.3, None, big=1.02, wide=1.75, flames=1.5, loops=1.4, glare=0, spin=2.4, at=(0, 0, 1), tilt=(0.08, 0), **moved(WHEEL, 1.2, sweep=-0.25, lean=0.05)); c(5.85, None, tilt=(0, 0), **dict(HOLE, spin=1.0), wide=1.35, **moved(WHEEL, 1.05, sweep=-0.3)); c(6.45, None, **dict(REST, at=(0, 0, 1), eyes=1.1))

    # --- The solar storm: the loops pressed back (the lanes at 0), its crown whipped round for the crescents (0.8), the loops lashed (1.0 to 1.45), all at once ---
    c = m.clip('Storm', 1.6, True); LOWS = moved(SCYTHES, 0.95, lean=0.05); c(0.0, None, **dict(dict(BARE, **LOW), at=(0, 0, 0), eyes=1.0, brow=-0.8, mouth=0.3, watch=1, flames=1.3, lash=0, turn=0.45, spin=0, burn=0.8, veil=-0.35), **LOWS); c(0.36, None, at=(-3, 2, 2), head=(-0.08, -0.12, -0.12), big=0.98, eyes=0.7, mouth=0.1, lash=-0.4, turn=-0.75, drop=-7, tilt=(0.05, -0.12), **moved(LOWS, 1.0, lean=0.25)); c(0.66, 'fall', at=(-5, 3, 3), head=(-0.10, -0.24, -0.24), big=0.95, eyes=0.5, puff=0.4, lash=-0.75, turn=-1.25, tilt=(0.08, -0.20), glare=0.3, **moved(LOWS, 1.0, sweep=0.15, lean=0.30))
    c(0.80, 'out', at=(3, 1, -1), head=(0.06, 0.06, 0.05), big=1.0, eyes=1.2, mouth=0.9, puff=0, lash=-0.8, turn=-0.20, drop=-11, tilt=(0, 0.05), wide=1.1, glare=0.35, **moved(LOWS, 1.25, sweep=-0.25)); c(0.93, 'hit', at=(6, -2, -2), head=(0.10, 0.22, 0.22), lash=-0.6, turn=0.75, tilt=(0, 0.16), **moved(LOWS, 1.1, sweep=-0.40)); c(1.02, None, at=(1, -1, -4), head=(-0.12, 0.10, 0.10), big=1.06, tall=0.92, eyes=1.35, mouth=1.15, lash=3.0, turn=0.95, wide=1.24, tilt=(0, 0.05), flames=1.8, glare=0.5, **moved(LOWS, 1.25, sweep=-0.7, lean=-0.15)); c(1.20, None, lash=2.5, at=(0, 0, -2), tall=1, glare=0.3, turn=0.9); c(1.40, None, lash=2.6, mouth=0.7, turn=0.75, big=1.02, wide=1.15, flames=1.4, **moved(LOWS, 1.1, sweep=-0.45)); c.shake(0.4, 0.8, 'at', (0.8, 0.8, 0.5), 0.05); c.shake(1.02, 1.45, 'at', (0.8, 0.8, 0.5), 0.05)

    # --- The nova: all of it drawn in behind the black moon, shut in its crown, and let go (1.6) ---
    c = m.clip('Nova', 2.8); BLACK = dict(sink=1, burn=1, watch=0.2); c(0.0, **dict(REST, **BLACK, lie=0.5, drop=-4)); c(0.35, None, at=(0, 0, 6), head=(-0.28, 0, 0), big=1.08, eyes=1.4, brow=0.8, mouth=1.1, lie=0.1, drop=0, wide=1.25, flames=1.8, loops=1.6, glare=0.2, **moved(STAR, 1.1)); c(0.80, None, at=(0, 0, 2), head=(0.05, 0, 0), big=0.86, eyes=0.5, brow=-0.6, mouth=0.1, puff=0.6, lie=0, wide=0.92, flames=0.7, loops=0.5, glare=0.45, spin=2.5, **moved(BUD, 0.95, lean=-0.25)); c(1.35, None, at=(0, 0, 1), big=0.70, eyes=0.25, wide=0.82, glare=0.8, spin=6, flames=0.4, **moved(BUD, 0.95)); c(1.52, 'hit', big=0.62, wide=0.76, glare=0.95, spin=7, **moved(BUD, 0.9, lean=0.08))
    for t0, t1, a in ((0.6, 1.1, 0.8), (1.1, 1.6, 1.8)): c.shake(t0, t1, 'at', (a, a, a * 0.8), 0.05)
    c(1.60, 'out', big=0.90, wide=0.95, glare=1, eyes=1.2, mouth=1, spin=2, **moved(BUD, 0.8, lean=-0.9)); c(1.68, None, at=(0, 0, 6), head=(-0.30, 0, 0), big=1.55, eyes=1.7, brow=1, mouth=1.5, wide=1.65, flames=3.0, loops=2.8, glare=1, moon=(0, 3), **moved(BURST, 1.2)); c(1.95, None, big=1.30, wide=1.40, flames=2.2, loops=2.0, glare=0.7, moon=(0, 1), **moved(BURST, 1.0, lean=0.15)); c(2.3, None, at=(0, 0, -3), head=(0.18, 0, 0), big=0.95, eyes=0.6, brow=-0.3, mouth=0.4, wide=1.0, flames=0.8, loops=0.8, glare=0.1, spin=0.2, moon=(0, 0), **moved(SPREAD, 0.9, lean=0.3)); c(2.8, None, **dict(REST, **BLACK, at=(0, 0, -1), eyes=0.9, lie=0.5, drop=-4))

    # --- A change of phase: its moon comes on and it fights it: caught in its blades, held, shoved back, and lost (1.9: home) ---
    CLAWS = moved(GRIP, 1.0); c = m.clip('Shift', 2.5); c(0.0); c(0.16, 'out', at=(-3, 0, 5), head=(-0.24, 0.14, 0.10), eyes=1.6, brow=1, mouth=1.1, big=1.03, wide=1.12, flames=1.6, loops=1.4, veil=-0.10, burn=0.4, **moved(SPREAD, 1.2, lean=-0.25)); c(0.42, 'hit', at=(0, 0, 2), head=(0.05, -0.10, -0.08), eyes=0.9, brow=-0.6, mouth=0.4, slide=0.10, wide=1.0, burn=0.8, **moved(CLAWS, 0.95, lean=-0.35)); c(0.54, None, slide=0.28, at=(0, 0, -1), mouth=0.8, mroll=0.25, big=0.97, **CLAWS)
    for k, (t, s, a) in enumerate(((0.82, -0.12, 1), (1.12, 0.42, -1), (1.42, 0.12, 1))): c(t, None, slide=s, at=(0, 2.5 * a, 1.5 * a), head=(-0.10 * a, 0.12 * a, 0.12 * a), eyes=0.35 if a > 0 else 1.1, brow=-1, mouth=1.0 if a > 0 else 0.3, puff=0.8 if a < 0 else 0, mroll=-0.3 * a, big=1.04 if a > 0 else 0.96, tilt=(0.10 * a, -0.10 * a), flames=1.7 if a > 0 else 0.8, glare=0.3 if a > 0 else 0.05, **moved(CLAWS, 1.05 if a > 0 else 0.92, lean=-0.14 * a))
    c(1.72, 'hit', slide=0.08, at=(0, -2, 2), eyes=0.3, mouth=1.1, big=1.05, glare=0.35, mroll=0.2, tilt=(0, 0), **moved(CLAWS, 1.08, lean=-0.25)); c(1.90, 'out', slide=1.0, at=(-2, 0, -4), head=(0.20, 0.10, 0.12), eyes=1.5, brow=1, mouth=0.8, big=0.94, tall=0.92, wide=1.18, glare=0, flames=0.5, loops=0.6, mroll=-0.1, burn=1, **moved(SPREAD, 1.25, lean=-0.55)); c(2.12, None, slide=1.0, at=(0, 0, 1.5), head=(0.05, 0, 0), eyes=0.4, brow=-0.5, mouth=0.2, big=1.02, tall=1.03, wide=1.0, flames=1.4, loops=1.2, burn=0.5, mroll=0, **moved(SPREAD, 0.95, lean=0.25)); c(2.5, None, **dict(REST, slide=1)); c.shake(0.55, 1.72, 'at', (1.1, 1.1, 0.8), 0.05); c.shake(1.90, 2.1, 'at', (1.6, 1.6, 1.0), 0.05)

    # --- How it comes (3.1 s, BossShow.cs: the game brings the bare sun up; its moon slides on from 1.2, and shuts it at 2.2) and how it goes (3.3 s: its moon cracks at 0.1 and 1.7, it shakes, and burns out at 2.4) ---
    c = m.clip('Spawn', 3.1); SUN = dict(veil=-2.2, sink=0, burn=0, at=(0, 0, 0), head=(0.25, 0, 0), eyes=0.05, brow=0, mouth=0, puff=0.2, watch=0, flames=1.2, loops=1.2, spin=0.6, glare=0.35)
    c(0.0, None, **SUN, big=0.9, **moved(BUD, 0.7)); c(0.70, None, **dict(SUN, glare=0.2), big=1, **moved(SPREAD, 1.1, lean=-0.1)); c(1.05, None, eyes=0.05, head=(0.05, 0, 0), veil=-2.2); c(1.16, 'kick', eyes=1.3, brow=0.5, head=(-0.12, 0, 0), mouth=0.3, big=1.04); c(1.30, None, glare=0.05, veil=-1.6)                     # (it wakes)
    c(1.70, None, veil=-0.5, head=(0.0, 0.25, 0.15), eyes=1.4, brow=0.9, mouth=0.7, watch=0, big=1.0, flames=1.6, mroll=-0.4, **moved(CLAWS, 0.8, lean=-0.7)); c(2.04, 'hit', veil=0.8, at=(0, 0, 1), head=(0.08, 0, 0), eyes=0.35, brow=-0.7, mouth=0.2, big=0.92, burn=0.6, mroll=0, **moved(CLAWS, 0.9, lean=-0.3)); c.shake(1.5, 2.18, 'at', (0.9, 0.9, 0.6), 0.05)
    c(2.20, 'kick', veil=1.0, burn=1, big=0.94, eyes=0.1, **moved(BUD, 0.9)); c(2.28, None, big=1.18, wide=1.35, flames=2.8, loops=2.5, glare=0.7, eyes=1.6, brow=-0.6, mouth=1.1, head=(-0.22, 0, 0), at=(0, 0, 5), **BURST); c(2.56, None, veil=0.9, big=1.08, wide=1.2, flames=2.0, loops=1.8, glare=0.15, **moved(STAR, 1.1)); c(3.1, None, **dict(REST, eyes=1.1, brow=-0.3))

    c = m.clip('Death', 3.3); c(0.0, 'kick'); c(0.10, None, at=(-6, 0, 3), head=(-0.30, 0.2, 0.2), eyes=1.6, brow=1, mouth=1.2, big=0.96, burn=1, watch=0, flames=0.7, loops=0.8, tilt=(-0.14, 0.12), moon=(1.5, 2), mroll=0.2, **moved(SPREAD, 1.25, lean=-0.5)); c(0.45, None, at=(-2, 0, -3), head=(0.22, -0.1, -0.15), eyes=0.4, mouth=0.3, tilt=(0.10, -0.10), veil=-0.2, moon=(-1, 0), mroll=-0.15, glare=0, **moved(SPREAD, 0.8, sweep=0.3, lean=0.5))
    for i, (t, k) in enumerate(((0.80, 1), (1.12, -1), (1.42, 1))): c(t, None, at=(0, 2.5 * k, 2 + i), head=(-0.10, 0.14 * k, 0.14 * k), eyes=1.3 if k > 0 else 0.4, brow=0.8, mouth=0.9 if k > 0 else 0.3, big=1.05 + 0.03 * i if k > 0 else 0.95, tilt=(0.12 * k, -0.12 * k), flames=1.8 if k > 0 else 0.8, loops=1.6 if k > 0 else 0.8, glare=0.12 * (i + 1), spin=1 + i, moon=(1.2 * k, k), mroll=0.2 * k, **moved(CLAWS, 1.1 if k > 0 else 0.85, lean=-0.5 * k))
    c(1.68, 'hit', at=(0, 0, 0), big=0.90, **moved(CLAWS, 0.85)); c(1.74, 'kick', veil=-0.9, moon=(-4, 3), mroll=0.7, at=(0, 0, 3), eyes=1.7, brow=1, mouth=1.4, big=1.08, flames=2.0, glare=0.45, tilt=(0, 0), head=(-0.2, 0, 0), **moved(BURST, 0.9)); c.shake(0.1, 1.7, 'at', (1.0, 1.0, 0.8), 0.05); c.shake(1.7, 2.4, 'at', (1.9, 1.9, 1.4), 0.045)     # (its moon breaks loose of it)
    c(2.22, None, veil=-2.0, big=0.72, wide=0.85, eyes=0.2, brow=0.6, mouth=0.1, flames=0.5, loops=0.4, glare=0.85, spin=7, head=(0.1, 0, 0), **moved(BUD, 0.9)); c(2.36, 'hit', big=0.66, glare=1); c(2.44, 'out', big=1.5, wide=1.7, flames=3.0, loops=2.8, glare=1, eyes=0, mouth=0, spin=2, **moved(BURST, 1.2)); c(3.3, None, big=1.7, flames=1, loops=1)
    # (a control left at rest partway through a clip would drift toward its next key)
    for c in m.clips:
        if not c.loops:
            for k in ('puff', 'glare', 'sink', 'burn', 'veil', 'lash', 'stare', 'slide'):
                first = min((t for t, _, kw in c.keys if k in kw and t > 0), default=None)
                if first is not None and not any(k in kw for t, _, kw in c.keys if t <= 0): c(max(0.0, first - 0.35), None, **{k: REST[k]})


CHANNELS = list(SIZES)


def main(out):
    m = Sun(REST); clips(m); m.lay(); m.pose(); v = m.v; loose = m.flames()
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    at = 0
    for c in CHANNELS: print('  %s %d' % (c, at), end=''); at += v[c].shape[1]
    print('  = %d numbers; a flame goes %.0f off at most, %.1f as a rule' % (at, np.linalg.norm(loose, axis=3).max(), np.linalg.norm(loose[:, -1], axis=2).mean())); m.save(out, np.hstack([v[c] for c in CHANNELS]), np.zeros(m.last, np.uint8), loose)


if __name__ == '__main__': main(sys.argv[1])
