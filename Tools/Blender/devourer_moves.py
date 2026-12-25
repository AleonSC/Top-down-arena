"""The Devourer's moves, animated in Blender: every attack from its wind-up to its follow-through, its flesh simulated as a soft body that drags after its head, wobbles
and spreads on the floor, and the floor it breaks as rigid bodies. `Tools/Blender/build.sh devourermoves` writes Assets/Resources/Models/DevourerMoves.bytes, played
by Game/Views/Models/DevourMoves.cs on the parts of devourer.py. BLEND=<file.blend> saves the rig, its keys and the flesh too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (DevourMoves.cs has the same times):
  Whirl, Feast   go round with its spiral's streams: x is the way the first one leaves   Curl at its end (the first shots)   Coil at its end (it lunges)   Bite, Crunch at 0.06
  Cough at 0.35 (the morsels) and 0.65 (the first ring)   Heave, Lob at 0 (= the end: they go round)   Gobble at 0.4   Inhale at 0.3 (the breath) and 2.3 (it's over)
  Hurl at 0.35   Dive at 0.5 (it's under from there on)   Breach at 0.35 (out) and 1.05 (in again)   Erupt at 0.35   Retch at its end   Jaws at 0.2 (the teeth show), 0.8 (they fly), 3.09 (they meet)

The controls (x ahead, z up, in the figure's own frame; its middle at 0):
  s0-s9: its spine from the neck's end to the tail (`lie`: laid along a path; a pose never has to say how far apart they are: `held` keeps the body as long as it is, times `long`)
  on, slide: how much of it goes along the clip's track instead, and how far along that its neck is (Follow Path)
  mouth: which way the maw looks; open (0 shut, 1 wide, 1.5 torn open), grab (its upper and lower hooks: -0.9 flung out, 0.7 shut over it), grind (how fast its teeth go round)
  lump, bulge: something in its body, how far down (0-1) and how big; fat (swollen all along); green (bile in its throat); hot (its throat's fire)
  crawl, lag, track: how much the game adds of its own crawling, of the body dragging after it as it turns, and of its going where the head has been"""
import math, os, sys
import numpy as np
from moves_kit import *
import colossus_moves
from colossus_moves import rubble, CHIPS

pi = math.pi; W = lambda *a: np.array(a, float)
REST = np.array([(13, 0, 27.5), (4, 0, 24.5), (-8, 0, 20.5), (-22, 2, 18.5), (-36, 6, 16.0), (-49, 6, 12.5), (-60, 0, 9.0), (-69, -7, 6.0), (-76, -10, 7.0), (-80, -9, 12.0)])  # (devourer.py's PATH: DevourRest in DevourerBlender.cs)
RAD = W(17.0, 19.0, 18.6, 17.4, 15.4, 12.6, 9.6, 6.6, 3.6, 0.5); LINK = np.linalg.norm(np.diff(REST, axis=0), axis=1); FAR = np.concatenate([[0], np.cumsum(LINK)])
SPINE = ['s%d' % i for i in range(10)]; SIZES = dict({s: 3 for s in SPINE}, on=1, slide=1, long=1, mouth=3, open=1, grab=2, grind=1, lump=2, bulge=2, fat=1, green=1, hot=1, crawl=1, lag=1, track=1)
CHANNELS = [c for c in SIZES if c not in ('on', 'slide', 'long')]; STEPS = 45; COLS = 8; KEPT = ('on', 'grab', 'grind', 'crawl', 'lag')
AHEAD = 13.0  # (from the neck's end to its lips)


def curve_at(P, d):
    """A smooth line through the points `P`, at the lengths `d` along it (straight on past its ends)."""
    P = np.asarray(P, float); a = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); f = np.linspace(0, 1, 17)[:-1, None]; out = []
    for k in range(len(P) - 1): p, q, r, s = a[k:k + 4]; out.append((q * 2 + (r - p) * f + (p * 2 - q * 5 + r * 4 - s) * f ** 2 + (q * 3 - p - r * 3 + s) * f ** 3) / 2)
    L = np.vstack(out + [P[-1:]]); far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]); d = np.asarray(d, float)
    q = np.stack([np.interp(d, far, L[:, i]) for i in range(3)], -1); way0, way1 = unit(L[1] - L[0]), unit(L[-1] - L[-2])
    return q + np.maximum(0, d - far[-1])[..., None] * way1 - np.maximum(0, -d)[..., None] * way0


def lie(*P, long=1.0):
    """The body along a path, its neck's end first (a whole number: the points of its rest from there on down)."""
    pts = []
    for p in P: pts += [tuple(q) for q in REST[p:]] if isinstance(p, int) else [p]
    return dict({s: tuple(v) for s, v in zip(SPINE, curve_at(pts, FAR * long))}, long=long)


def frames(S):
    """The spine's frames, x toward its head, y its left: BmLaySpine (DevourerBlender.cs), every frame of the animation at once."""
    n = len(S); O = np.empty((n, STEPS + 1, 3))
    for i in range(STEPS + 1):
        k = min(8, i // 5); f = i / 5 - k; b, c = S[:, k], S[:, k + 1]; a = S[:, k - 1] if k > 0 else b * 2 - c; d = S[:, k + 2] if k < 8 else c * 2 - b
        O[:, i] = (b * 2 + (c - a) * f + (a * 2 - b * 5 + c * 4 - d) * f * f + (b * 3 - a - c * 3 + d) * f ** 3) / 2
    X = np.empty_like(O); Y = np.empty_like(O); side = np.tile(W(0, 1, 0), (n, 1)); norm = lambda v: v / np.maximum(1e-9, np.linalg.norm(v, axis=1, keepdims=True))
    for i in range(STEPS + 1):
        x = norm(O[:, max(0, i - 1)] - O[:, min(STEPS, i + 1)]); side = norm(side - x * (side * x).sum(1, keepdims=True)); level = np.stack([-x[:, 1], x[:, 0], 0 * x[:, 0]], 1); flat = (level ** 2).sum(1) > 0.04
        to = norm(norm(level) * np.where((side * level).sum(1) < 0, -1.0, 1.0)[:, None] * 0.6 + side * 0.4); side = np.where(flat[:, None], to, side); X[:, i] = x; Y[:, i] = side
    return O, X, Y, np.cross(X, Y)


class Worm(Rig):
    FIRST = tuple(SPINE)
    def __init__(self, rest):
        super().__init__('Devourer', rest); self.obs = {c: self.empty(c, self.world) for c in SIZES}
    def where(self, chan): return [(self.obs[chan], 'location', i) for i in range(SIZES[chan])]

    def lay(self):
        """As the kit lays them, but a control stays where its last key has it to the clip's end, and one of KEPT until just before its next: neither creeps toward a far key."""
        for c in self.clips:
            c.keys.sort(key=lambda k: k[0]); more = []
            for chan in sorted(set(k for _, _, kw in c.keys for k in kw)):
                own = [(t, kw[chan]) for t, _, kw in c.keys if chan in kw]
                if not c.loops and own[-1][0] < c.length: more.append((c.length, None, {chan: own[-1][1]}))
                if chan in KEPT: more += [(t1 - 0.2, None, {chan: v}) for (t0, v), (t1, _) in zip(own, own[1:]) if t1 - t0 > 0.35]
            c.keys += more
        super().lay()

    def pose(self):
        """Every control on every frame: the spine as long as it is, or along the clip's track."""
        v = self.v = {c: self.every(c) for c in SIZES}; n = self.last; S = np.stack([v[s] for s in SPINE], 1); own = LINK[None] * v['long']
        for i in range(1, 10): d = S[:, i] - S[:, i - 1]; S[:, i] = S[:, i - 1] + d * (own[:, i - 1] / np.maximum(1e-6, np.linalg.norm(d, axis=1)))[:, None]
        m = v['mouth'] / np.maximum(1e-6, np.linalg.norm(v['mouth'], axis=1, keepdims=True)); self.under = np.zeros(n, bool); self.led = np.zeros(n)
        for c in self.clips:
            if getattr(c, 'line', None) is None: continue
            a, b = c.lead - 1, min(n, c.end); k = np.clip(v['on'][a:b, 0], 0, 1)[:, None]; at = v['slide'][a:b]; T = np.stack([curve_at(c.line, at[:, 0] - FAR[i] * v['long'][a:b, 0]) for i in range(10)], 1)
            S[a:b] = S[a:b] * (1 - k[..., None]) + T * k[..., None]; way = curve_at(c.line, at[:, 0] + 9) - curve_at(c.line, at[:, 0] - 2); m[a:b] = m[a:b] * (1 - k) + way / np.linalg.norm(way, axis=1, keepdims=True) * k; self.under[a:b] = k[:, 0] > 0; self.led[a:b] = k[:, 0]
        self.led = np.maximum(self.led, v['track'][:, 0]); v['mouth'] = m; self.S = S; return v

    # --- Its flesh ---
    def girth(self, S):
        """How thick it is down its length, times its own (DvGirth, DevourMoves.cs): swollen, a lump in it, thinner where it's drawn out and thicker where it's pushed together."""
        v = self.v; u = np.arange(19) / 18; w = v['fat'] * np.sin(pi * np.minimum(1, u * 1.15))[None]
        for c in ('lump', 'bulge'): w = w + v[c][:, 1:] * np.exp(-((u[None] - v[c][:, :1]) / 0.075) ** 2)
        k = np.clip(np.sqrt(LINK / np.maximum(1e-6, np.linalg.norm(np.diff(S, axis=1), axis=2))), 0.74, 1.28); k = np.concatenate([k[:, :1], (k[:, :-1] + k[:, 1:]) / 2, k[:, -1:]], 1)
        thick = np.stack([np.interp(u * 9, range(10), row) for row in k]); return (1 + w) * thick * np.interp(u * 9, range(10), RAD)

    def tube(self, S):
        """Nineteen rings round it: every frame's corners, the frames they're in, and how thick each is."""
        O, X, Y, Z = frames(S); at = np.arange(19) * STEPS / 18; i = np.minimum(STEPS - 1, at.astype(int)); f = (at - i)[None, :, None]; mix = lambda A: A[:, i] * (1 - f) + A[:, i + 1] * f
        o, x, y, z = map(mix, (O, X, Y, Z)); g = self.girth(S); a = np.arange(COLS) * 2 * pi / COLS
        ring = y[:, :, None] * np.sin(a)[None, None, :, None] + z[:, :, None] * np.cos(a)[None, None, :, None]; return o[:, :, None] + ring * g[:, :, None, None], (o, x, y, z), g

    def flesh(self):
        """Blender's soft body: every corner pulled back to where its pose has it, exactly at the head, the more loosely toward the tail. Leaves the spine through the middles of its
        rings, and how far each corner is from round it."""
        want, _, _ = self.tube(self.S); n, rows, cols = want.shape[:3]; me = bpy.data.meshes.new('worm'); q = lambda r, c: r * cols + c % cols
        if os.environ.get('CLOTH') == '0': out = want.copy()
        else:
            me.from_pydata([tuple(p) for p in want[0].reshape(-1, 3)], [], [(q(r, c), q(r, c + 1), q(r + 1, c + 1), q(r + 1, c)) for r in range(rows - 1) for c in range(cols)] + [tuple(q(0, c) for c in range(cols))[::-1], tuple(q(rows - 1, c) for c in range(cols))])
            ob = bpy.data.objects.new('worm', me); self.scene.collection.objects.link(ob); ob.parent = self.world
            path = os.environ.get('BLEND', os.path.join(tempfile.gettempdir(), 'worm-%d.blend' % os.getpid())) + '.pc2'
            with open(path, 'wb') as f: f.write(b'POINTCACHE2\0' + struct.pack('<iiffi', 1, rows * cols, 1.0, 1.0, n)); f.write(want.reshape(n, -1).astype('<f4').tobytes())
            c = ob.modifiers.new('Pose', 'MESH_CACHE'); c.cache_format = 'PC2'; c.filepath = path; c.interpolation = 'NONE'; c.frame_start = 1; c.up_axis = 'POS_Z'; c.forward_axis = 'POS_Y'
            g = ob.vertex_groups.new(name='held')
            for r in range(rows): g.add(list(range(r * cols, (r + 1) * cols)), 1.0 - 0.36 * min(1.0, max(0.0, r / (rows - 1) - 0.08) * 1.3) ** 0.7, 'REPLACE')
            md = ob.modifiers.new('Softbody', 'SOFT_BODY'); s = md.settings; s.use_goal = True; s.vertex_group_goal = 'held'; s.goal_min = 0.0; s.goal_max = 1.0; s.goal_default = 1.0
            s.goal_spring = 0.90; s.goal_friction = 9.0; s.mass = 0.5; s.friction = 0.5; s.speed = 1.0; s.effector_weights.gravity = 0.25
            s.use_edges = True; s.pull = 0.6; s.push = 0.6; s.damping = 6; s.bend = 3; s.use_stiff_quads = True; s.shear = 0.4; s.step_min = 6; s.step_max = 60
            out = self.simulate(ob, md, rows * cols).reshape(want.shape)
            if 'BLEND' not in os.environ: os.remove(path)
        self.swung = np.abs(out - want).max((1, 2, 3)); out = out + (want - out) * (0.92 * self.led)[:, None, None, None]  # (through the floor it goes where its head went)
        mid = out.mean(2); S = mid[:, ::2].copy(); S[:, 0] = self.S[:, 0]
        for i in range(1, 10): d = S[:, i] - S[:, i - 1]; far = np.linalg.norm(d, axis=1); own = LINK[i - 1] * self.v['long'][:, 0]; S[:, i] = S[:, i - 1] + d * (np.clip(far, own * 0.88, own * 1.10) / np.maximum(1e-6, far))[:, None]
        for i, s in enumerate(SPINE): self.v[s] = S[:, i]
        # its skin round that spine: what the simulation left it off round, and its belly flat on the floor it lies on, as much wider
        round_, (o, x, y, z), g = self.tube(S); own = out - mid[:, :, None] - (want - want.mean(2)[:, :, None]); far = np.linalg.norm(own, axis=3, keepdims=True); own = own * np.minimum(1, 0.28 * g[:, :, None, None] / np.maximum(1e-6, far)); q = round_ + own
        lies = np.clip((0.75 - np.abs(x[..., 2])) / 0.3, 0, 1) * np.clip((o[..., 2] + 1) / 4, 0, 1); lo, hi = q[..., 2].min(2), q[..., 2].max(2); k = np.clip((hi - 0.8) / np.maximum(1e-6, hi - lo), 0.4, 1); flat = q.copy(); c = q.mean(2, keepdims=True)
        flat[..., 2] = hi[..., None] - (hi[..., None] - q[..., 2]) * k[..., None]; flat[..., :2] = c[..., :2] + (q[..., :2] - c[..., :2]) * (k ** -0.45)[..., None, None]; q = q + (flat - q) * lies[..., None, None]
        off = (q - round_)[:, ::2]; at = lambda A: (off * A[:, ::2, None]).sum(3); return np.stack([at(x), at(y), at(z)], 3)  # (ten rings of eight: along it, to its left, up)

    def warn(self, a, b):
        if a >= len(self.swung) or self.rubble_from is not None and a >= self.rubble_from: return '  rubble'
        x = self.S[a:b, 0] - self.S[a:b, 1]; bent = np.degrees(np.arccos(np.clip((x / np.linalg.norm(x, axis=1, keepdims=True) * self.v['mouth'][a:b]).sum(1), -1, 1))); low = (self.v['s1'][a:b, 2] - 15.5).min()
        return '  its skin swings %.0f%s%s' % (self.swung[a:b].max(), '  the maw is bent %.0f degrees at %.2f' % (bent.max(), bent.argmax() / FPS) if bent.max() > 62 else '', '  its neck in the floor at %.2f' % (self.v['s1'][a:b, 2].argmin() / FPS) if low < 0 and not self.under[a:b].any() else '')


# --- The moves ------------------------------------------------------------------------------------------------------------------------

STAND = dict(lie(0), on=0, slide=0, mouth=(1, 0, 0.42), open=0.42, grab=(0.0, 0.0), grind=0.5, lump=(0, 0), bulge=(0, 0), fat=0, green=0, hot=0.3, crawl=1, lag=1, track=0)
FLUNG, SHUT = (-0.75, -0.75), (0.62, 0.62)


def runs(c, chan, t0, t1, a, b, size, ends=0.12):
    """A lump going down it (or up) from `a` to `b` of its length."""
    c(t0, 'line', **{chan: (a, 0)}); c(t0 + ends, 'line', **{chan: (a + (b - a) * ends / (t1 - t0), size)}); c(t1 - ends, 'line', **{chan: (b - (b - a) * ends / (t1 - t0), size)}); c(t1, 'hold', **{chan: (b, 0)})


def around(turn, r0, r1, z0, z1, n=6, start=0.0, wide=1.0):
    """A path along one of its spiral's streams: out from its middle, so far back for every unit out."""
    return [(r * math.cos(start - turn * r), wide * r * math.sin(start - turn * r), z) for r, z in zip(np.linspace(r0, r1, n), np.linspace(z0, z1, n))]


def clips(m):
    # --- It breathes, nosing about: it has no eyes to speak of ---
    c = m.clip('Stand', 4.0, loops=True)
    c(0, None, **lie((13, 3, 28), (3, 1, 25), 2), mouth=(1, 0.16, 0.44), open=0.40, fat=0.0); c(0.8, None, **lie((15, 8, 31), (4, 4, 26), 2), mouth=(1, 0.42, 0.55), open=0.56, fat=0.035); c(1.25, None, mouth=(1, 0.50, 0.30), open=0.34); c(1.5, None, mouth=(1, 0.40, 0.50), open=0.50)
    c(2.0, None, **lie((16, -1, 25), (5, 0, 24), (-8, -1, 21), (-22, 0, 18.5), (-36, 4, 16), (-49, 7, 12.5), (-60, 3, 9), (-69, -4, 6), (-76, -10, 8), (-81, -12, 14)), mouth=(1, -0.10, 0.20), open=0.46, fat=0.0)
    c(2.7, None, **lie((14, -9, 30), (3, -4, 26), 2), mouth=(1, -0.46, 0.50), open=0.58, fat=0.035); c(3.1, None, mouth=(1, -0.52, 0.28), open=0.36); c(3.4, None, mouth=(1, -0.30, 0.42), open=0.48)
    runs(c, 'lump', 1.3, 2.5, 0.05, 0.6, 0.07)

    # --- The Maw: never shut, panting, its hooks working ---
    c = m.clip('Gape', 3.2, loops=True)
    for i in range(4): t = i * 0.8; s = 1 if i % 2 else -1; c(t, None, **lie((13 + 2 * (i % 2), 5 * s, 27), (3, 2 * s, 25), 2), mouth=(1, 0.18 * s, 0.36), open=0.92, fat=-0.01, grab=(-0.25, -0.15), hot=0.6); c(t + 0.42, None, **lie((16, 2 * s, 30), (5, 1 * s, 26), 2), mouth=(1, 0.08 * s, 0.30), open=1.16, fat=0.07, grab=(-0.55, -0.5), hot=1.0)
    c(0, None, grind=1.1)

    # --- Spiral: it lies along the two streams it spits, one out of each end, and spins like a wheel ---
    turn = 0.0158; out = around(turn, 40, 0, 27, 20, 5); back = around(turn, 0, 74, 20, 9, 7, start=pi); S0 = lie(*(out + back[1:]))
    c = m.clip('Curl', 0.6)
    c(0, None, **lie(0)); c(0.34, 'out', **lie((6, 16, 26), (0, 8, 25), (-6, -4, 21), (-20, -12, 18.5), (-36, -6, 16), (-46, 6, 13), (-44, 20, 10), (-32, 28, 9), (-20, 30, 13)), mouth=(0.5, 0.9, 0.2), open=0.15, grab=(0.4, 0.4), lag=1, crawl=0.4); runs(c, 'lump', 0.05, 0.5, 0.65, 0.35, 0.30)
    c(0.6, 'hit', **S0, mouth=(0.7, -0.75, 0.05), open=1.1, grab=(-0.6, -0.6), lag=0, crawl=0, grind=3)
    c = m.clip('Whirl', 2 * pi / 2.125, loops=True); L = c.length; c(0, None, grind=3.2, lag=0, crawl=0, hot=0.9)
    for i in range(3):
        t = i * L / 3; hi = around(turn, 42, 0, 35, 21, 5); lo = around(turn, 40, 0, 22, 19, 5); b1 = around(turn, 0, 74, 21, 26, 7, start=pi); b2 = around(turn, 0, 74, 19, 7, 7, start=pi + 0.10)
        c(t, None, **lie(*(hi + b2[1:])), mouth=(0.70, -0.72, 0.16), open=1.15, grab=(-0.7, -0.6)); c(t + L / 6, None, **lie(*(lo + b1[1:])), mouth=(0.70, -0.72, -0.10), open=0.82, grab=(-0.3, -0.3)); runs(c, 'lump', t + 0.01, t + L / 3 - 0.02, 0.42, 0.02, 0.22, 0.2); runs(c, 'bulge', t + 0.01, t + L / 3 - 0.02, 0.42, 0.94, 0.26, 0.2)
    c = m.clip('Dizzy', 0.95)  # (it has spun itself giddy)
    c(0, None, **S0, mouth=(0.7, -0.75, 0.05), open=0.9, lag=0, crawl=0); c(0.20, None, **lie((18, -14, 24), (6, -8, 23), (-6, 0, 20), (-22, 8, 18), (-38, 12, 16), (-52, 6, 12), (-64, -4, 9), (-74, -8, 7)), mouth=(0.9, 0.3, 0.1), open=0.3, lag=0.5, crawl=0.6)
    c(0.40, None, **lie((14, 13, 30), (4, 6, 26), 2), mouth=(0.8, 0.5, 0.6), open=0.7, lag=1, crawl=1); c(0.54, None, **lie((17, 6, 22), (5, 3, 23), 2), mouth=(1, -0.5, 0.0), open=0.2)
    c(0.64, None, **lie((14, -8, 26), (4, -3, 24), 2), mouth=(1, 0.5, 0.2)); c(0.74, None, **lie((14, 6, 28), (4, 3, 25), 2), mouth=(1, -0.4, 0.4), open=0.6); c(0.95, None, **lie(0), mouth=(1, 0, 0.42), open=0.42)

    # --- Snap and Frenzy: drawn back into a spring, let go flat out, shut on whoever's there ---
    COIL = lie((-8, 0, 38), (-15, -5, 31), (-22, -13, 22), (-30, -2, 19), (-22, 14, 18), (-32, 25, 15), (-48, 19, 12), (-60, 5, 9), (-72, -6, 7), (-80, -9, 13))
    c = m.clip('Coil', 0.7)
    c(0, None, **lie(0)); c(0.16, None, **lie((17, 0, 25), (5, 0, 24), 2), mouth=(1, 0, 0.1), open=0.25, grab=(0.35, 0.35)); c(0.52, 'out', **COIL, mouth=(1, 0, -0.05), open=1.25, grab=FLUNG, crawl=0, grind=2.4, hot=1.0, fat=0.05)
    c(0.62, None, **dict(COIL, s0=(-11, 0, 39), s1=(-18, -5, 32))); c(0.70, 'hit', **lie((4, 0, 32), (-10, -3, 28), (-22, -9, 21), (-32, 0, 18), (-28, 12, 17), (-40, 18, 14), (-56, 10, 11), (-70, -2, 8)), mouth=(1, 0, -0.12)); c.shake(0.34, 0.66, 's0', (0.8, 0.8, 0.5), 0.05)
    FLAT = lie((34, 0, 18.5), (20, 0, 19), (0, 0, 19), (-30, 0, 17), (-60, 0, 12), (-90, 0, 8), (-130, 0, 6), long=1.36)
    c = m.clip('Dash', 0.55)
    c(0, None, **lie((4, 0, 32), (-10, -3, 28), (-22, -9, 21), (-32, 0, 18), (-28, 12, 17), (-40, 18, 14), (-56, 10, 11), (-70, -2, 8)), mouth=(1, 0, -0.12), open=1.3, grab=FLUNG, crawl=0, grind=4, hot=1); c(0.09, 'kick', **FLAT, mouth=(1, 0, -0.06), open=1.5, grab=(-0.9, -0.9))
    for i, t in enumerate((0.20, 0.31, 0.42, 0.55)): s = 1 if i % 2 else -1; c(t, None, **lie((34, 1.5 * s, 18.5), (20, -2 * s, 19), (0, -6 * s, 19), (-30, 5 * s, 17), (-60, -8 * s, 12), (-90, 8 * s, 8), (-130, 0, 6), long=1.34))
    SNAP = dict(lie((44, 0, 18), (30, 0, 19), (8, 0, 20), (-20, 0, 17), (-48, 0, 13), (-76, 0, 8), (-110, 0, 6), long=1.24), mouth=(1, 0, -0.14), open=0.0, grab=SHUT, crawl=0, grind=0, hot=0.6)
    c = m.clip('Bite', 0.95)
    c(0, None, **FLAT, mouth=(1, 0, -0.06), open=1.5, grab=(-0.9, -0.9), crawl=0, grind=4); c(0.06, 'hit', **SNAP); c(0.13, 'kick', **lie((38, 0, 21), (26, 0, 26), (8, 0, 34), (-10, 0, 24), (-26, 6, 17), (-40, 0, 14), (-54, -8, 10), (-66, -4, 8), (-76, 6, 12)), fat=0.10)  # (the rest of it piles up behind)
    for i in range(4): s = 1 if i % 2 else -1; c(0.21 + 0.085 * i, None, **lie((33 - 3 * i, 13 * s, 22 + 2 * i), (22 - 2 * i, 5 * s, 25), (6 - i, -3 * s, 27 - i), (-12, 0, 20), (-28, 5 * s, 17), (-42, 2, 14), (-56, -5 * s, 10), (-68, -4, 8), (-78, 8 * s, 14)), mouth=(1, 0.75 * s, 0.05), open=0.05 if i < 3 else 0.2, fat=0)  # (worrying it)
    c(0.62, 'out', **lie((14, 0, 47), (6, 0, 36), (-5, 0, 25), 3), mouth=(0.45, 0, 1), open=0.85, grab=(-0.1, -0.1), grind=2, crawl=0.6); runs(c, 'lump', 0.60, 0.92, 0.02, 0.42, 0.24, 0.08); c(0.95, None, **lie((14, 0, 31), (4, 0, 26), 2), mouth=(1, 0, 0.5), open=0.35, crawl=1)
    c = m.clip('Crunch', 0.85)  # (the Frenzy's: hammered into the floor, a ring of shots off it)
    c(0, None, **FLAT, mouth=(1, 0, -0.06), open=1.5, grab=(-0.9, -0.9), crawl=0, grind=4, hot=1); c(0.06, 'hit', **lie((42, 0, 19), (30, 0, 25), (12, 0, 24), (-14, 0, 18), (-44, 0, 13), (-72, 0, 8), (-100, 0, 6), long=1.18), mouth=(0.80, 0, -0.62), open=0.0, grab=SHUT, grind=0)
    c(0.14, 'kick', **lie((35, 0, 20), (24, 0, 30), (6, 0, 38), (-12, 0, 26), (-28, 0, 17), (-44, 4, 14), (-60, 0, 10), (-72, -8, 8)), fat=0.16); c(0.26, None, **lie((33, 5, 19), (22, 3, 27), (6, 0, 31), (-12, -2, 21), (-28, 4, 17), (-44, 4, 14), (-60, -4, 10), (-74, -8, 10)), mouth=(0.85, 0.25, -0.5), open=0.12, fat=0)
    c(0.36, None, **lie((32, -6, 20), (21, -3, 27), (6, 0, 28), (-12, 2, 20), 4), mouth=(0.85, -0.3, -0.45), open=0.05); c(0.56, 'out', **lie((8, 0, 42), (0, 0, 33), (-10, 0, 23), 3), mouth=(0.85, 0, 0.6), open=1.35, grab=FLUNG, grind=2.6, crawl=0.6); c(0.85, None, **lie((14, 0, 28), (4, 0, 25), 2), mouth=(1, 0, 0.34), open=1.0, grab=(-0.4, -0.4), crawl=1)

    # --- Hungry: it brings its morsels up, and goes after them, belly to the floor; a ring off its body each time it heaves ---
    LOW = lie((24, 0, 18.5), (11, 0, 20), (-6, 0, 19.5), 3)
    c = m.clip('Cough', 0.65)
    c(0, None, **lie(0)); c(0.22, None, **lie((0, 0, 40), (-6, 0, 31), (-13, 0, 22), (-24, 3, 18.5), 4), mouth=(1, 0, 0.35), open=0.12, grab=(0.4, 0.4), fat=0.06); runs(c, 'lump', 0.0, 0.33, 0.55, 0.02, 0.42, 0.06); runs(c, 'bulge', 0.05, 0.36, 0.72, 0.06, 0.34, 0.06)
    c(0.35, 'hit', **lie((23, 0, 33), (10, 0, 27), (-7, 0, 20.5), 3), mouth=(1, 0, 0.45), open=1.45, grab=FLUNG, fat=-0.04); c(0.42, None, **lie((26, 0, 29), (12, 0, 26), (-6, 0, 21), 3), mouth=(1, 0, 0.15), open=1.2); c(0.55, None, **lie((10, 0, 34), (0, 0, 33), (-14, 0, 31), (-28, 2, 25), (-42, 5, 18), (-54, 4, 12), (-64, -2, 8), (-74, -8, 7), long=0.9), fat=-0.14)
    c(0.65, 'hit', **LOW, mouth=(1, 0, 0.05), open=1.2, fat=0.24, grab=(-0.5, -0.6), grind=1.6)
    c = m.clip('Heave', 1.2, loops=True); c(0, 'hit', **LOW, mouth=(1, 0, 0.05), open=1.2, fat=0.26, grab=(-0.5, -0.6), grind=1.6, hot=0.8)
    c(0.09, 'kick', **lie((23, 0, 20), (10, 0, 21), (-7, 0, 19), 3), fat=-0.05, open=0.8); c(0.20, None, fat=0.07); c(0.32, None, fat=0.0, **lie((26, 7, 19), (12, 4, 20), (-6, 1, 19.5), 3), mouth=(1, 0.35, -0.12), open=1.1); c(0.5, None, mouth=(1, 0.2, -0.2), open=0.6, grab=(0.3, 0.2))
    c(0.68, None, **lie((26, -7, 19), (12, -4, 20), (-6, -1, 19.5), 3), mouth=(1, -0.35, -0.12), open=1.1, grab=(-0.4, -0.5)); c(0.86, None, open=0.6, grab=(0.2, 0.2)); c(1.08, None, **lie((14, 0, 28), (3, 0, 30), (-12, 0, 30), (-27, 2, 24), (-41, 5, 18), (-53, 4, 12), (-64, -2, 8), (-74, -8, 7), long=0.9), mouth=(1, 0, 0.1), open=0.4, fat=-0.15)
    c = m.clip('Gobble', 1.0)
    c(0, None, **LOW, mouth=(1, 0, 0.0), open=1.0); c(0.24, 'out', **lie((9, 0, 42), (0, 0, 33), (-11, 0, 23), 3), mouth=(1, 0, -0.35), open=1.35, grab=FLUNG, crawl=0.7); c(0.40, 'hit', **lie((44, 0, 19), (30, 0, 26), (12, 0, 25), (-8, 0, 20), (-28, 2, 17), (-46, 5, 13), (-62, -2, 9), (-78, -9, 8), long=1.10), mouth=(0.78, 0, -0.66), open=0.0, grab=SHUT, grind=0)
    c(0.48, None, **lie((41, 3, 19), (28, 2, 25), (11, 0, 24), (-8, 0, 20), 3), mouth=(0.8, 0.2, -0.6)); c(0.66, 'out', **lie((14, 0, 48), (5, 0, 37), (-6, 0, 25), 3), mouth=(0.45, 0, 1), open=0.5, grab=(0.1, 0.1), grind=2); runs(c, 'lump', 0.62, 0.98, 0.02, 0.46, 0.30, 0.08); c(1.0, None, **lie((19, 0, 24), (8, 0, 23), (-7, 0, 20), 3), mouth=(1, 0, 0.1), open=0.9, crawl=1)

    # --- Inhale: everything out, then two seconds of drawing it all in, swelling from the throat back ---
    BRACED = [(-9, 0, 20), (-23, -7, 18.5), (-37, -7, 16), (-49, 2, 12.5), (-58, 12, 9.5), (-68, 14, 7), (-78, 6, 6)]
    c = m.clip('Inhale', 2.75)
    c(0, None, **lie(0)); c(0.24, None, **lie((4, 0, 24), (-3, 0, 25), (-13, 0, 22), (-26, -5, 18), (-38, -5, 15.5), (-49, 2, 12), (-58, 10, 9), (-68, 12, 7)), mouth=(1, 0, 0.15), open=0.18, grab=(0.3, 0.3), fat=-0.17, crawl=0)
    c(0.34, 'kick', **lie((24, 0, 24), (10, 0, 23), *BRACED), mouth=(1, 0, 0.02), open=1.5, grab=(-0.9, -0.9), grind=4, hot=1.0, fat=-0.10); c(2.26, None, fat=0.36, **lie((21, 0, 27), (8, 0, 25), *BRACED), mouth=(1, 0, 0.12), open=1.42)
    for i in range(4):  # (gasp after gasp, thrown from side to side: each goes down it and leaves it bigger)
        t = 0.40 + 0.46 * i; s = 1 if i % 2 else -1; f = -0.06 + 0.10 * i; HUMP = [(-9, 0, 25), (-23, -7, 24), (-37, -8, 19), (-49, 1, 13), (-58, 12, 9.5), (-68, 14, 7), (-78, 6, 6 + 6 * (i % 2))]
        c(t + 0.14, None, **lie((29, 8 * s, 20), (14, 4 * s, 22), *BRACED), mouth=(1, 0.26 * s, -0.08), open=1.62, fat=f, grab=(-0.95, -0.95)); c(t + 0.38, 'fall', **lie((15, 3 * s, 33), (3, 1 * s, 30), *HUMP), mouth=(1, 0.10 * s, 0.14), open=1.12, fat=f + 0.13, grab=(-0.55, -0.55))
        runs(c, 'lump' if i % 2 == 0 else 'bulge', t + 0.14, t + 0.92, 0.02, 0.62, 0.24, 0.14)
    c.shake(0.4, 2.24, 's0', (0.7, 0.9, 0.6), 0.055); c.shake(0.4, 2.24, 'mouth', (0, 0.04, 0.04), 0.05)
    c(2.32, 'hit', **lie((14, 0, 33), (3, 0, 28), *BRACED), mouth=(1, 0, 0.4), open=0.0, grab=SHUT, fat=0.38, grind=0, hot=0.3); c(2.46, None, **lie((12, 0, 35), (2, 0, 29), *BRACED), mouth=(1, 0, 0.6), open=0.03); c(2.54, 'kick', open=0.95, fat=0.02, mouth=(1, 0, 0.3), grab=(-0.3, -0.3), **lie((19, 0, 30), (6, 0, 26), 2)); c(2.75, None, **lie(0), mouth=(1, 0, 0.42), open=0.4, crawl=1)

    # --- Somebody inside it: down they go, and they don't lie still ---
    c = m.clip('Gulp', 0.75)
    c(0, None, **lie((24, 0, 24), (10, 0, 23), 2), mouth=(1, 0, 0.0), open=1.2, grab=FLUNG, crawl=0); c(0.07, 'hit', open=0.0, grab=SHUT, mouth=(1, 0, 0.2), **lie((27, 0, 25), (13, 0, 24), (-6, 0, 20.5), 3)); c(0.30, 'out', **lie((9, 0, 50), (3, 0, 38), (-6, 0, 25), 3), mouth=(0.4, 0, 1), open=0.02)
    c(0.44, None, **lie((11, 0, 53), (4, 0, 40), (-6, 0, 26), 3), open=0.10); c(0.05, 'line', lump=(0.0, 0.10)); c(0.12, 'line', lump=(0.04, 0.42)); c(0.30, 'line', lump=(0.10, 0.44)); c(0.60, 'line', lump=(0.36, 0.42)); c(0.75, None, **lie((14, 0, 25), (4, 0, 23), (-8, 0, 21), (-20, 5, 19), (-31, 9, 17), 5), mouth=(1, 0, 0.3), open=0.0, lump=(0.40, 0.40), grab=(0.5, 0.5))
    c = m.clip('Full', 1.3, loops=True); c(0, None, crawl=0.3, grind=0, grab=(0.5, 0.5))
    for i, (t, y, big, at) in enumerate(((0, 8, 0.38, 0.40), (0.18, -7, 0.52, 0.37), (0.36, 3, 0.34, 0.42), (0.60, 13, 0.50, 0.44), (0.80, 2, 0.36, 0.40), (0.98, -10, 0.54, 0.38), (1.14, -2, 0.36, 0.41))):  # (kicking)
        hump = 21 + (5 if big > 0.45 else 0); c(t, None, **lie((15, -0.4 * y, 25 + (4 if i % 2 else 0)), (4, -0.2 * y, 23), (-8, 0.4 * y, hump), (-21, 1.0 * y + 2, hump + 1), (-34, 0.6 * y + 5, 17), 5), mouth=(1, -0.03 * y, 0.35 if i % 2 else 0.12), open=0.12 if i in (3,) else 0.0, lump=(at, big))
    c = m.clip('Hurl', 1.2)
    c(0, None, **lie((14, 0, 25), (4, 0, 23), 2), mouth=(1, 0, 0.2), open=0.0, lump=(0.40, 0.42), grab=(0.5, 0.5), crawl=0.3); c(0.24, None, **lie((-3, 0, 44), (-8, 0, 33), (-14, 0, 23), (-25, 3, 18.5), 4), mouth=(1, 0, 0.5), open=0.05, fat=0.10); c(0.28, 'line', lump=(0.14, 0.50)); c(0.34, 'line', lump=(0.02, 0.45))
    c(0.35, 'hit', **lie((34, 0, 27), (20, 0, 24), (0, 0, 20.5), (-18, 1, 18), 4, long=1.08), mouth=(1, 0, 0.12), open=1.5, grab=(-0.9, -0.9), fat=-0.08, green=0.7); c(0.38, 'hold', lump=(0, 0)); c(0.46, None, **lie((36, 0, 23), (22, 0, 23), (2, 0, 20.5), (-17, 1, 18), 4, long=1.08), mouth=(1, 0, -0.1), open=1.3)
    c(0.72, None, **lie((26, 0, 19), (13, 0, 20.5), (-5, 0, 20), 3), mouth=(0.9, 0, -0.5), open=0.7, grab=(-0.1, -0.1), fat=0, green=0.4); c(0.90, None, open=0.85, mouth=(0.9, 0.1, -0.45)); c(1.2, None, **lie(0), mouth=(1, 0, 0.42), open=0.42, green=0, crawl=1)

    # --- Bile: brought up from its belly into its throat, thrown back, and lobbed ---
    c = m.clip('Lob', 1.5, loops=True); BACK = lie((-8, 0, 51), (-12, 0, 39), (-16, 0, 26), (-28, 3, 19), 4)
    c(0, 'hit', **lie((23, 0, 45), (12, 0, 33), (-5, 0, 22), 3), mouth=(0.85, 0, 0.62), open=1.35, grab=FLUNG, green=1, fat=-0.06, crawl=0.5); c(0.09, None, **lie((32, 0, 36), (18, 0, 29), (-2, 0, 21), 3), mouth=(1, 0, 0.05), open=1.15, green=0.9); c(0.28, None, **lie((24, 0, 21), (11, 0, 22), (-6, 0, 20), 3), mouth=(1, 0, -0.35), open=0.5, grab=(0, 0), green=0.5, fat=0)
    c(0.55, None, **lie((15, 3, 25), (4, 1, 24), 2), mouth=(1, 0.1, 0.1), open=0.25, green=0.25); c(0.80, None, **lie((9, 0, 34), (1, 0, 29), (-9, 0, 22), 3), mouth=(1, 0, 0.3), open=0.10, grab=(0.35, 0.35)); c(1.30, 'out', **BACK, mouth=(0.6, 0, 1.0), open=0.04, grab=SHUT, green=0.7, fat=0.03); c(1.39, None, **dict(BACK, s0=(-10, 0, 52)), mouth=(0.55, 0, 1.0), open=0.12)
    runs(c, 'lump', 0.66, 1.49, 0.66, 0.05, 0.38, 0.16); runs(c, 'bulge', 0.86, 1.49, 0.72, 0.17, 0.32, 0.10); c.shake(1.05, 1.42, 's0', (0.5, 0.7, 0.5), 0.05)

    # --- Burrow: over the top and in, head first; along under the floor with its back out of it; up again ---
    c = m.clip('Dive', 1.2); c.line = [tuple(p) for p in REST[:1:-1]] + [(4, 0, 27), (14, 0, 42), (25, 0, 46), (34, 0, 34), (37, 0, 14), (37.5, 0, -10), (37.5, 0, -60), (37.5, 0, -200)]; top = far_to(c.line, (25, 0, 46)); hole = far_to(c.line, (37, 0, 14))
    c(0, None, **lie(0)); c(0.30, 'out', **lie((-3, 0, 50), (-9, 0, 39), (-14, 0, 26), (-25, 3, 19), 4), mouth=(1, 0, 0.45), open=1.1, grab=FLUNG, crawl=0, lag=1, grind=3); c(0.34, 'line', on=0, slide=top - 6); c(0.42, 'line', on=1, slide=top + 3, lag=0); c(0.50, 'fall', slide=hole, open=1.4); c(0.60, None, open=0.6, grab=SHUT); c(1.10, 'fall', slide=hole + 134); c(1.2, None, slide=hole + 150)
    c = m.clip('Swim', 1.2, loops=True); c(0, None, crawl=0, lag=0, track=1, mouth=(1, 0, 0), open=0.1, grab=SHUT, grind=0)
    for i in range(8): t = i * 0.15; c(t, None, **{s: (13 - FAR[k] * 0.97, 5 * math.sin(2 * pi * (t / 1.2 - k * 0.13) + 1), -14 + 9 * math.sin(2 * pi * (t / 1.2 * 1 - k * 0.19)) * min(1, k / 2.5) - 9 * max(0, 1 - k / 2)) for k, s in enumerate(SPINE)})
    c = m.clip('Breach', 1.9); c.line = [(0, 0, -260), (0, 0, -60), (0, 0, -20), (0, 0, 12), (3, 0, 34), (12, 0, 49), (25, 0, 50), (36, 0, 36), (40, 0, 12), (40.5, 0, -12), (40.5, 0, -60), (40.5, 0, -260)]; up = far_to(c.line, (0, 0, 12)); top = far_to(c.line, (18, 0, 51)); down = far_to(c.line, (40, 0, 12))
    c(0, None, on=1, slide=up - 34, crawl=0, lag=0, open=1.3, grab=(-0.2, -0.2), grind=4, hot=1); c(0.24, None, slide=up - 21, open=0.9, grab=(-0.5, -0.5)); c(0.35, 'hit', slide=up + 6, open=1.5, grab=(-0.9, -0.9)); c(0.62, 'out', slide=top, open=0.7, grab=(-0.2, -0.2)); c(0.86, None, slide=top + 16, open=1.2, grab=FLUNG); c(1.05, 'fall', slide=down, open=1.4); c(1.15, None, open=0.5, grab=SHUT); c(1.68, 'fall', slide=down + 134); c(1.9, None, slide=down + 160)
    c = m.clip('Erupt', 1.65); c.line = [(0, 0, -260), (0, 0, -60), (0, 0, -20), (0, 0, 12), (1, 0, 40), (3, 0, 72), (6, 0, 110)]; up = far_to(c.line, (0, 0, 12))
    c(0, None, on=1, slide=up - 34, crawl=0, lag=0, open=1.3, grab=(-0.2, -0.2), grind=4, hot=1); c(0.24, None, slide=up - 21, open=0.9, grab=(-0.5, -0.5)); c(0.35, 'hit', slide=up + 10, open=1.5, grab=(-0.9, -0.9), fat=0.12); c(0.56, 'out', slide=up + 62, fat=0.0); c(0.70, 'line', on=1, slide=up + 66, open=1.3)
    UP = [(4, 0, 77), (2, 0, 62), (1, 0, 40), (0, 0, 14), (0, 0, -20), (0, 0, -60)]; c(0, None, **lie(*UP)); c(0.68, None, **lie(*UP), mouth=(0.35, 0, 1)); c(0.82, 'line', on=0, lag=0.5); c(0.94, None, **lie((17, 0, 58), (8, 0, 58), (-6, 0, 56), (-18, 0, 44), (-24, 0, 24), (-22, 0, 4), (-12, 0, -12), (-6, 0, -26)), mouth=(1, 0, 0.0), open=1.0)  # (and hauls the rest out after it)
    c(1.10, 'fall', **lie((22, 0, 19), (9, 0, 24), (-8, 0, 36), (-26, 0, 44), (-44, 0, 36), (-56, 0, 20), (-60, 0, 4)), mouth=(1, 0, -0.25), open=0.2, grab=(0.3, 0.3)); c(1.25, 'fall', **lie((20, 0, 20), (8, 0, 22), (-8, 0, 21), (-25, 0, 18), (-42, 0, 15), (-58, 0, 10), (-72, 0, 6), (-84, 0, 6)), fat=0.14); c(1.33, 'kick', fat=-0.03, open=0.6); c(1.65, None, **lie(0), mouth=(1, 0, 0.42), open=0.42, grab=(0, 0), fat=0, crawl=1, lag=1)

    # --- Jaws: tears its own mouth wide, claps it shut, and grinds the two rows together from there ---
    HIGH = lie((8, 0, 46), (0, 0, 35), (-10, 0, 24), 3)
    c = m.clip('Jaws', 3.4)
    c(0, None, **lie((13, 0, 28), (3, 0, 25), 2), mouth=(1, 0, 0.36), open=1.0, grab=(-0.4, -0.4)); c(0.18, None, **lie((15, 0, 27), (4, 0, 25), 2), open=0.5, grab=(0.45, 0.45), mouth=(1, 0, 0.1), crawl=0.4)
    c(0.32, 'kick', **HIGH, mouth=(1, 0, 0.25), open=1.15, grab=(-0.8, -0.1), hot=1, grind=1); c(0.50, 'kick', open=1.35, grab=(-0.8, -0.95), **dict(HIGH, s0=(6, 0, 48))); c(0.70, None, open=1.6, grab=(-1.05, -1.05), **dict(HIGH, s0=(3, 0, 49)), mouth=(1, 0, 0.35)); c.shake(0.34, 0.76, 's0', (0.8, 0.9, 0.7), 0.05); c.shake(0.34, 0.76, 'grab', 0.06, 0.06)
    c(0.80, 'hit', **lie((27, 0, 30), (13, 0, 27), (-6, 0, 21), 3), mouth=(1, 0, -0.05), open=0.0, grab=(0.75, 0.75), grind=0, fat=0.08); c(0.90, None, **lie((23, 0, 29), (10, 0, 27), (-7, 0, 21), 3), fat=0, open=0.14, grind=2.6)
    for i in range(5): t = 1.10 + 0.38 * i; s = 1 if i % 2 else -1; c(t, None, **lie((23 + 0.6 * i, 7 * s, 28 - 1.4 * i), (10, 3.5 * s, 26 - 0.6 * i), (-7, 0, 21), 3), mouth=(1, -0.32 * s, -0.08 - 0.03 * i), open=0.24, grab=(0.35, 0.35)); c(t + 0.17, 'hit', open=0.05, grab=(0.72, 0.72))
    c(2.96, None, **lie((14, 0, 32), (3, 0, 28), (-9, 0, 22), 3), mouth=(1, 0, 0.1), open=0.75, grab=(-0.5, -0.5)); c(3.09, 'hit', **lie((31, 0, 19.5), (17, 0, 23), (-3, 0, 21), 3), mouth=(1, 0, -0.35), open=0.0, grab=(0.75, 0.75), fat=0.14); c(3.17, None, fat=0); c(3.4, None, **lie((14, 0, 28), (4, 0, 25), 2), mouth=(1, 0, 0.36), open=1.0, grab=(-0.4, -0.4), crawl=1, grind=1.1)

    # --- Vomit: two retches, then heave after heave of it ---
    SPOUT = lambda y, z: lie((25, y, 23 + z), (12, y * 0.6, 23 + z * 0.6), (-6, -y * 0.3, 20.5), (-21, -y * 0.8, 18.5), (-36, 4, 16), (-49, 7, 12.5), (-60, 3, 9), (-70, -5, 7), (-77, -9, 9))
    c = m.clip('Retch', 0.75)
    c(0, None, **lie((13, 0, 27), (3, 0, 25), 2), mouth=(1, 0, 0.3), open=0.95); c(0.14, None, **lie((2, 0, 33), (-4, 0, 31), (-14, 0, 26), (-27, 2, 20), 4), mouth=(1, 0, 0.0), open=0.3, fat=0.05, crawl=0); c(0.24, 'hit', **lie((22, 0, 24), (9, 0, 24), (-7, 0, 20.5), 3), mouth=(1, 0, -0.35), open=1.1, green=0.3, fat=-0.05); c(0.36, None, open=0.5)
    c(0.60, 'out', **lie((-5, 0, 42), (-10, 0, 35), (-17, 0, 26), (-28, 3, 20), 4), mouth=(1, 0, 0.15), open=0.06, grab=SHUT, green=0.6, fat=0.10); runs(c, 'lump', 0.0, 0.24, 0.5, 0.05, 0.25, 0.05); runs(c, 'bulge', 0.22, 0.75, 0.75, 0.02, 0.50, 0.08); c(0.75, 'hit', **SPOUT(0, 0), mouth=(1, 0, -0.06), open=1.4, grab=(-0.9, -0.9), green=1, fat=-0.05)
    c = m.clip('Spew', 0.9, loops=True); c(0, None, **SPOUT(3, 0), mouth=(1, 0.05, -0.06), open=1.42, grab=(-0.9, -0.8), green=1, crawl=0, grind=0.4, hot=0.2, fat=-0.05); c(0.22, None, **SPOUT(-1, 6), mouth=(1, 0, -0.16), open=1.05, fat=0.07); c(0.45, 'hit', **SPOUT(-3, 0), mouth=(1, -0.05, -0.06), open=1.42, fat=-0.05); c(0.67, None, **SPOUT(1, 5), mouth=(1, 0, -0.14), open=1.08, fat=0.07)
    runs(c, 'lump', 0.02, 0.88, 0.78, 0.02, 0.34, 0.12); runs(c, 'bulge', 0.0 + 0.45, 0.89, 0.40, 0.02, 0.30, 0.10); c(0.02, 'line', bulge=(0.78, 0.0)); c(0.12, 'line', bulge=(0.68, 0.30)); c(0.43, 'line', bulge=(0.41, 0.30))
    c = m.clip('Dribble', 0.9)
    c(0, None, **SPOUT(0, 0), mouth=(1, 0, -0.1), open=1.2, green=0.9, crawl=0.3); c(0.22, 'fall', **lie((26, 0, 17.5), (13, 0, 20), (-5, 0, 20), 3), mouth=(0.8, 0, -0.65), open=0.7, green=0.7); c(0.36, 'kick', **lie((27, 0, 20), (13, 0, 21), (-5, 0, 20), 3), open=1.1); c(0.48, None, open=0.6, **lie((25, 2, 18), (12, 1, 20), (-6, 0, 20), 3)); c(0.58, 'kick', open=1.0, mouth=(0.8, 0.2, -0.5)); c(0.9, None, **lie((14, 0, 27), (4, 0, 25), 2), mouth=(1, 0, 0.35), open=0.95, green=0.1, crawl=1)

    # --- The last meal: wound up on itself in the middle, its mouth turned up in the midst of it, and everything goes down ---
    ring = lambda r, a0, a1, z0, z1, k=8: [(r * math.cos(a), r * math.sin(a), z) for a, z in zip(np.linspace(a0, a1, k), np.linspace(z0, z1, k))]
    nest = lambda x, z, lift=0.0, tight=1.0: lie((x, 0, z), (x * 0.5 - 1, -1, z - 13), (-6, -6, 24 + lift), *ring(26 * tight, 4.2, 4.2 - 3.6, 18 + lift, 9, 7), (36 * tight, 14, 12 + 2 * lift), (44 * tight, 5, 24 + 2 * lift))
    c = m.clip('Wind', 1.0)
    c(0, None, **lie((14, 0, 28), (4, 0, 25), 2), mouth=(1, 0, 0.35), open=1.0); c(0.30, None, **lie((18, 10, 24), (8, 4, 23), (-6, 0, 20), (-20, -8, 18), (-34, -12, 16), (-46, -4, 13), (-50, 10, 10), (-42, 24, 8), (-28, 30, 9)), mouth=(0.7, 0.8, 0.1), open=0.5, lag=0.5, crawl=0.3); c(0.62, None, **lie((10, 4, 38), (3, 0, 31), (-6, -8, 23), (-22, -18, 18), (-32, -2, 16), (-28, 16, 13), (-12, 28, 10), (8, 28, 9), (24, 20, 11)), mouth=(0.6, 0.2, 0.9), open=0.3, lag=0, crawl=0)
    c(1.0, 'over', **nest(9, 47), mouth=(0.42, 0, 1), open=1.4, grab=FLUNG, grind=4, hot=1)
    c = m.clip('Feast', 2 * pi / 1.0625, loops=True); L = c.length; c(0, None, grind=4, lag=0, crawl=0, hot=1, green=0)
    for i in range(4):
        t = i * L / 4; s = 1 if i % 2 else -1
        c(t, None, **nest(11, 50, 2, 0.96), mouth=(0.46, 0.06 * s, 1), open=1.5, grab=(-0.95, -0.9), fat=0.05); c(t + 0.50, None, **nest(13, 48, 0, 1.0), mouth=(0.55, 0.10 * s, 1), open=1.36, grab=(-0.6, -0.7), fat=0.02); c(t + 0.86, 'fall', **nest(6, 40, 3, 0.94), mouth=(0.34, 0, 1), open=0.62, grab=(0.1, 0.1), fat=0.10); c(t + 1.02, None, **nest(5, 39, 4, 0.94), open=0.7, fat=0.12)  # (a gulp, and up for more)
        runs(c, 'lump' if i % 2 else 'bulge', t + 0.80, t + 1.46, 0.03, 0.55, 0.30, 0.14)

    # --- The phases ---
    c = m.clip('ToGorging', 2.0)
    c(0, None, **lie(0)); c(0.16, 'kick', **lie((10, 0, 19), (2, 0, 24), (-10, 0, 30), (-24, 2, 25), (-38, 6, 17), 5), mouth=(1, 0, -0.4), open=0.1, grab=SHUT, crawl=0); fat = 0.0
    for i, t in enumerate((0.42, 0.80, 1.16)):  # (three great gulps, each leaves it bigger)
        s = 1 if i % 2 else -1; c(t - 0.10, None, **lie((16, 6 * s, 40 + 3 * i), (6, 4 * s, 31 + i), (-6, 0, 22), (-22, -5 * s, 19), (-37, 0, 17), (-50, 8 * s, 13), (-61, 6 * s, 10), (-71, -4 * s, 8), (-78, -12 * s, 14)), mouth=(0.75, 0.3 * s, 0.8), open=1.1, grab=(-0.5, -0.5)); c(t + 0.04, 'hit', open=0.1, grab=SHUT, fat=fat + 0.10, **lie((13, -4 * s, 32), (3, -2 * s, 27), (-8, 0, 22), (-22, 6 * s, 20), (-37, 5 * s, 18), (-50, -2, 14), (-61, -4 * s, 10), (-71, 2, 7), (-78, 8 * s, 9)))
        runs(c, 'lump' if i % 2 == 0 else 'bulge', t, t + 0.44, 0.04, 0.55, 0.42, 0.10); fat += 0.13; c(t + 0.24, None, fat=fat)
    c(1.50, None, **lie((2, 0, 30), (-5, 0, 28), (-14, 0, 24), (-26, 4, 20), (-38, 8, 17), 5), mouth=(1, 0, 0.0), open=0.1, fat=0.30, green=0.5); c(1.74, 'kick', **lie((10, 0, 54), (4, 0, 42), (-4, 0, 28), (-19, 1, 20), 4), mouth=(0.55, 0, 0.95), open=1.5, grab=(-0.9, -0.9), green=1, fat=0.34); c.shake(1.72, 1.94, 's0', (1.0, 1.4, 1.0), 0.05); c(1.90, None, open=1.4)
    c(2.0, 'hit', **lie((17, 0, 26), (5, 0, 25), 2), mouth=(1, 0, 0.2), open=0.9, fat=0.10, green=0.4)
    c = m.clip('ToRavenous', 2.0)
    c(0, None, **lie(0)); c(0.22, None, **lie((6, 0, 20), (-1, 0, 25), (-12, 0, 28), (-26, 2, 22), 4), mouth=(1, 0, -0.35), open=0.15, grab=(0.75, 0.75), crawl=0, hot=0.6); c.shake(0.2, 1.8, 's0', (0.7, 0.9, 0.7), 0.05)
    for i, (t, w) in enumerate(((0.44, 0.85), (0.86, 1.2), (1.30, 1.65))):  # (it hooks its own lips and tears them wider)
        s = 1 if i % 2 else -1; c(t, 'kick', **lie((12, 9 * s, 38 + 4 * i), (4, 5 * s, 30 + 2 * i), (-7, 0, 22), (-22, -8 * s, 19), (-37, -3 * s, 17), (-50, 9 * s, 14), (-61, 8 * s, 12), (-71, -4 * s, 10), (-78, -14 * s, 16)), mouth=(1, 0.45 * s, 0.35 + 0.15 * i), open=w, grab=(-0.5 - 0.25 * i, -0.5 - 0.25 * i), hot=1, fat=0.10); c(t + 0.24, None, open=w * 0.72, grab=(0.35, 0.35), fat=0.0, **lie((10, -5 * s, 26), (2, -3 * s, 26), (-9, 0, 22), (-22, 6 * s, 19), (-37, 7 * s, 17), (-50, -4 * s, 14), (-61, -7 * s, 11), (-71, 3, 8), (-78, 10 * s, 10)), mouth=(1, -0.3 * s, 0.0))
    c(1.60, None, **lie((4, 0, 34), (-3, 0, 30), (-13, 0, 24), 3), mouth=(1, 0, 0.1), open=0.9, grab=(0.2, 0.2)); c(1.78, 'kick', **lie((14, 0, 52), (6, 0, 41), (-4, 0, 28), (-19, 1, 20), 4), mouth=(0.75, 0, 0.8), open=1.7, grab=(-1.1, -1.1), fat=0.12); c.shake(1.76, 1.95, 's0', (1.2, 1.4, 1.0), 0.05); c(1.92, None, open=1.55); c(2.0, 'hit', **lie((18, 0, 25), (6, 0, 25), 2), mouth=(1, 0, 0.15), open=1.1, fat=0.0, grab=(-0.5, -0.5))


    # --- How it comes (2.9 s, BossShow.cs, which lifts it out of the floor from 1.0, to the top of its leap at 1.45 and down at 1.67; it roars at 1.95) ---
    c = m.clip('Spawn', 2.9); PIKE = lie((6, 0, 52), (4, 0, 40), (1, 0, 24), (-1, 0, 4), (-2, 0, -20), (-2, 0, -60)); DROOP = lie((26, 0, 34), (15, 0, 42), (0, 0, 40), (-13, 0, 26), (-20, 0, 6), (-21, 0, -16), (-16, 0, -40))
    c(0, None, **PIKE, mouth=(0.25, 0, 1), open=1.5, grab=FLUNG, grind=4, hot=1, crawl=0, lag=0); c(1.22, None, **PIKE, mouth=(0.25, 0, 1), open=1.5, grab=FLUNG); c(1.46, None, **DROOP, mouth=(1, 0, -0.1), open=0.8, grab=(-0.3, -0.3), lag=0.4)
    c(1.67, 'fall', **lie((20, 0, 19), (8, 0, 21), (-8, 0, 20), (-25, 0, 18), (-42, 0, 15), (-58, 0, 10), (-72, 0, 6), (-84, 0, 6)), mouth=(1, 0, -0.25), open=0.15, grab=(0.3, 0.3), fat=0.16); c(1.76, 'kick', fat=-0.03, open=0.4, grind=2); c(1.86, None, **lie((4, 0, 22), (-3, 0, 24), (-13, 0, 22), (-26, 4, 19), 4), mouth=(1, 0, -0.1), open=0.1, grab=SHUT, fat=0.08)
    c(1.98, 'kick', **lie((12, 0, 53), (5, 0, 41), (-5, 0, 28), (-20, 1, 20), 4), mouth=(0.8, 0, 0.75), open=1.7, grab=(-1.1, -1.1), fat=0.0, hot=1, grind=4); c.shake(1.96, 2.5, 's0', (1.3, 1.6, 1.1), 0.05); c.shake(1.96, 2.5, 'mouth', (0.02, 0.05, 0.05), 0.05); c(2.46, None, **lie((13, 0, 50), (6, 0, 39), (-5, 0, 27), (-20, 1, 20), 4), open=1.5, grab=(-0.9, -0.9))
    c(2.9, None, **lie(0), mouth=(1, 0, 0.42), open=0.5, grab=(0, 0), grind=0.8, hot=0.4, fat=0, crawl=1, lag=1)

    # --- How it goes (3.1 s): struck, it writhes; it swells (1.0) with what it has eaten, and turns its mouth on itself (1.6 to 2.3: the game shrinks it into its hole) ---
    c = m.clip('Death', 3.1); c(0, 'kick', crawl=0, lag=0.4)
    c(0.12, None, **lie((2, 6, 48), (-3, 4, 38), (-10, 0, 27), (-23, -8, 20), (-37, -3, 17), (-50, 9, 14), (-61, 8, 12), (-71, -4, 12), (-78, -14, 18)), mouth=(0.6, 0.3, 0.9), open=1.5, grab=(-1, -1), hot=1, fat=0.08); c.shake(0.05, 0.4, 's0', (1.4, 1.6, 1.0), 0.05)
    for i, t in enumerate((0.36, 0.62, 0.86)):
        s = 1 if i % 2 else -1; c(t, None, **lie((14, 13 * s, 24 + 6 * i), (6, 9 * s, 25 + 2 * i), (-6, 2 * s, 21), (-22, -11 * s, 19), (-37, -5 * s, 17), (-50, 11 * s, 14), (-61, 11 * s, 11), (-71, -5 * s, 12), (-78, -17 * s, 18)), mouth=(1, 0.6 * s, 0.1 + 0.2 * i), open=0.5 + 0.4 * (i % 2), grab=(-0.2, -0.2), fat=0.05 + 0.06 * i, green=0.3 * i)
        runs(c, 'lump' if i % 2 == 0 else 'bulge', t, t + 0.5, 0.6, 0.05, 0.40, 0.10)
    c(1.05, 'kick', **lie((4, 0, 30), (-3, 0, 28), (-12, 0, 24), (-25, 3, 20), 4), mouth=(1, 0, 0.1), open=0.15, grab=SHUT, fat=0.34, green=0.6, grind=0); c.shake(0.95, 1.6, 's0', (0.8, 1.0, 0.8), 0.045); c(1.30, None, fat=0.26); c(1.44, 'kick', fat=0.46, open=0.3, green=1); c(1.58, None, fat=0.38)
    RING = lambda r, z: [(r * math.cos(a), r * math.sin(a), z0) for a, z0 in zip(np.linspace(0.15, 5.6, 9), np.linspace(z + 10, z - 4, 9))]
    c(1.80, 'hit', **lie((20, -8, 28), (14, 4, 26), *RING(22, 19)[1:]), mouth=(-0.1, -1, -0.2), open=1.6, grab=(-1, -1), fat=0.2, grind=4, green=0.3); c(1.94, 'kick', open=0.5, grab=SHUT); c(2.24, None, **lie((12, -4, 22), (8, 3, 21), *RING(12, 16)[1:], long=0.8), mouth=(-0.2, -1, -0.2), open=1.2, grab=(-0.6, -0.6), fat=0.1); c(3.1, None, fat=0)


def far_to(P, p):
    """How far along a line through `P` the place nearest `p` is."""
    d = np.linspace(0, 700, 2801); q = curve_at(P, d); return float(d[np.linalg.norm(q - W(*p), axis=1).argmin()])


# --- The floor it breaks ---
colossus_moves.BURSTS.update({'bOut': dict(at=[((0, 0, 0), 1, 17)], out=(16, 62), up=(46, 104), size=(1.3, 4.3)), 'bIn': dict(at=[((0, 0, 0), 1, 17)], out=(16, 46), up=(20, 62), size=(1.0, 3.4))})


def main(out):
    m = Worm(STAND); clips(m); m.lay(); own = list(m.clips); m.rubble_from = None; v = m.pose(); D = m.flesh(); n = m.last; P = np.hstack([v[c].reshape(n, -1) for c in CHANNELS]); wide = P.shape[1]
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    print('  its spine goes %.0f up at most, its skin at most %.1f off round' % (P[:, 2:30:3].max(), np.abs(D).max())); i = 0
    for c in CHANNELS: print('%s = %d' % (c, i), end=', '); i += SIZES[c]
    print('of %d' % wide)
    if not os.environ.get('ONLY'):  # (after the rest of the timeline: a clip each of nothing but the pieces, their places and two of their axes one after the other)
        bursts = []; at = n + 10; m.rubble_from = n
        for name in ('bOut', 'bIn'): c = Clip(name, 1.9); c.lead = at; c.start = at + 3; c.frames = int(round(c.length * FPS)) + 1; c.end = c.start + c.frames - 1; at = c.end + 6; bursts.append(c)
        N = at + 4; P = np.vstack([P, np.zeros((N - n, wide))]); D = np.concatenate([D, np.zeros((N - n,) + D.shape[1:])]); tracks, sizes = rubble(m, bursts)
        for k, c in enumerate(bursts):
            a = c.start - 1; flat = np.zeros((c.frames, 80, 3)); flat[:, :3 * CHIPS] = tracks[k, :c.frames].reshape(c.frames, 3 * CHIPS, 3); D[a:a + c.frames] = flat.reshape(c.frames, 10, 8, 3); D[c.lead - 1:a] = D[a]; D[a + c.frames:c.end + 5] = D[a + c.frames - 1]; P[a:a + c.frames, :CHIPS] = sizes[k]
        m.clips = own + bursts
    m.save(out, P, np.zeros(len(P), np.uint8), D)


if __name__ == '__main__': main(sys.argv[1])
