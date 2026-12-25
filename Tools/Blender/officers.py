"""What security_guard.py, taser_guard.py and gas_grenadier.py share: an officer's uniform (the lineup's pieces, WardenLineup/parts.py), hard-edged
things (a gun's), and how the three stand and walk. Their guns are held by the lineup's own grips (prisonfolk.py Held)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prisonfolk import *
import lineup

O, FRONT, BACK, UP = parts.INK, V(-1, 0, 0), V(1, 0, 0), V(0, 0, 1); lin = np.linspace  # (FRONT, BACK: the way onto his chest, onto his back)
CLOTHES = dict(Slacks=(0.03, 0.04, 0.08), Stripe=(0.35, 0.36, 0.4), Tie=(0.02, 0.02, 0.025), Belt=(0.015, 0.015, 0.02), Pouch=(0.1, 0.045, 0.02), Radio=(0.03, 0.035, 0.05), Lamp=(1.0, 0.1, 0.08), Boot=(0.015, 0.015, 0.02), Sole=(0.05, 0.05, 0.06), Glove=(0.02, 0.022, 0.03), Cuff=(0.05, 0.055, 0.07))
FACE = dict(Skin=(0.78, 0.47, 0.29), Hair=(0.045, 0.02, 0.012), Eye=(0.9, 0.88, 0.8), Pupil=(0.02, 0.015, 0.012), Cap=(0.03, 0.045, 0.12), Band=(0.015, 0.015, 0.02), Peak=(0.012, 0.012, 0.015))
SHINE = dict(Peak=(0.15, 0), Badge=(0.25, 1), Boot=(0.35, 0), Belt=(0.4, 0), Glove=(0.5, 0), Eye=(0.2, 0), Glass=(0.08, 0), Slide=(0.25, 1), Gun=(0.4, 0.5), Steel=(0.3, 1))


def painted(mats, lamps=('Lamp',)): return {m: material(m, c, *SHINE.get(m, (0.8, 0)), glow=2.0 if m in lamps else 0) for m, c in mats.items()}


# --- hard edges ---
def block(f, *slabs, soft=0.4, far=9):
    """Slabs in the frame f: (its outline in f's x and z, going round, never bent inward; half its thickness along y, or a pair: from, to), their edges bevelled `soft` (not far off, where only the first `far` of them are)."""
    def at(l):
        P, T = [], []; n = 0; s = soft if l == 0 else 0.0
        for line, half in slabs[:far] if l == 2 else slabs:
            o = np.asarray(line, float); m = len(o); y0, y1 = (-half, half) if np.isscalar(half) else half; c = o.mean(0); r = o + (c - o) / np.linalg.norm(c - o, axis=1)[:, None] * s * 1.3; put = lambda q, y: np.stack([q[:, 0], np.full(m, y), q[:, 1]], 1)
            rows = [put(r, y0), put(o, y0 + s), put(o, y1 - s), put(r, y1)] if s else [put(o, y0), put(o, y1)]; p = np.concatenate(rows); k = len(rows); t = [clay.quads(k, m, False, True)]; j = np.arange(1, m - 1)
            t += [np.stack([0 * j, j, j + 1], 1), np.stack([0 * j, j + 1, j], 1) + (k - 1) * m]; t = np.concatenate(t); mid = p.mean(0); e = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]); t = np.where((np.einsum('ij,ij->i', e, p[t].mean(1) - mid) < 0)[:, None], t[:, ::-1], t); P.append(p); T.append(t + n); n += len(p)
        return clay.Mesh(f.w(np.concatenate(P)), np.concatenate(T))
    return Made(at)


def rod(f, a, b, r, sides=(8, 5, 4), end=None): return Made(lambda l: clay.tube([f.w(*a), f.w(*b)], (lambda t: (r + ((r if end is None else end) - r) * t) * f.s), 2, sides[l]))
def bead(at, r): return Made(lambda l: gem(np.asarray(at, float), r))
def gem(at, r):
    """An eight-sided bead."""
    P = at + np.array([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], float) * np.asarray(r, float); T = np.array([(i, j, k) for i in (0, 1) for j, k in ((2, 4), (4, 3), (3, 5), (5, 2))]); e = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]])
    return clay.Mesh(P, np.where((np.einsum('ij,ij->i', e, P[T].mean(1) - at) < 0)[:, None], T[:, ::-1], T))


# --- the uniform ---
class Uniform:
    """His clothes in fields (t.f: the lineup's names): boots, trousers, a shirt, gloves with cuffs, a belt. broad: his shoulders; top: his boots'; over: what's worn over the shirt."""
    def __init__(self, R, seed, broad=1.0, top=8.6, bag=0.0, end=0.3, trigger=True, buckle=1.0, belly=0.0):
        t, p = Take(), R.p; self.t, self.R, self.p, self.H, self.C = t, R, p, p.hip, p.chest; self.mid = R.hip - 0.6; A = R.arm; w = A.up + A.fore; self.broad = broad
        for k in (-1, 1): parts.boot(t, 'Boot' + 'RL'[k > 0], p.feet[k > 0], k, top=top, laces=False)
        self.legs = parts.trousers(t, p, O, (4.9, 4.1, 3.5), hem=R.hem - 0.5, end=end, amp=0.35, seed=seed, bag=bag); self.shirt = parts.shirt(t, p, O, R.wrists(), broad=broad, seed=seed + 3, cuff=False, bend=((-1, -0.1, 0), (-1, 0.1, 0)), reach=w, r=(4.1, 3.4, 2.6), tuck=0.35, belly=belly)
        self.belt = parts.belt(t, p, lambda P: parts.any_(self.shirt.torso(P), self.legs(P)), z=-0.6, w=1.7, off=0.75, big=buckle); self.trigger = trigger
        def cuff(k): a, b = (np.asarray(A.at(w + s, k=k), clay.F) for s in (-2.4, 0.9)); return lambda P: parts.any_(clay.cyl(P, a, b, 2.95, 0.5), clay.tor(P, a, b - a, 2.75, 0.42))
        l, r = cuff(1), cuff(-1); self.cuffs = lambda P: np.minimum(l(P), r(P)); self.body = self.shirt.body

    def rows(self, tris=(1450, 460, 130), over=(), strap='Strap', flaps='Trim', hands=None):
        """Shirt, slacks, gloves, belt, buckle, boots, shoulder boards, breast pockets; over: fields worn over the shirt, which hide it."""
        t, R, H = self.t, self.R, self.H; legs, shirt = self.legs, self.shirt; hip = R.hip; b = self.broad; shin = lambda l: lin(hip - 2.4, R.hem + 0.6, 7 if l == 0 else 4)
        stripes = [Laid(legs, V(0, -k, 0), lambda l, k=k: [bar([(0.2, k * 30, z) for z in shin(l)], 0.75, X)], 0.15) for k in (-1, 1)]
        board = Laid(shirt, V(0, 0, -1), lambda l: [bar([(-0.6, k * y, hip + 40) for y in lin(5.4 * b, 11.6 * b, 4 if l == 0 else 2)], (2, 2, 1.9, 1.5) if l == 0 else 1.9, X) for k in (-1, 1)], 0.35)
        rows = [('Shirt', 'Shirt', shirt, tris, R.top, dict(cuts=[(above(self.mid + 0.9), 0), (self.cuffs, 0.5)] + [(f, 0.35) for f in over])), ('Slacks', 'Slacks', legs, (880, 300, 90), R.legs, dict(cuts=[(below(self.mid - 0.9), 0)], keep=lambda c: c[:, 2] > R.hem - 0.7)),
                ('Cuffs', 'Cuff', self.cuffs, (240, 76, 0), R.cuffs, dict(h=0.2)), ('Boards', strap, board, (9, 9, 9), 'chest', {}), ('StripeR', 'Stripe', stripes[0], (9, 9, 0), R.legs, {}), ('StripeL', 'Stripe', stripes[1], (9, 9, 0), R.legs, {}),
                ('Belt', 'Belt', self.belt, (250, 86, 30), 'pelvis', dict(h=0.24, cuts=[(shirt.torso, 0.6)])), ('Buckle', 'Badge', t.f['BeltBuckle'], (90, 20, 8), 'pelvis', dict(h=0.14, cuts=[(self.belt, 0.05)]))]
        for k in (-1, 1):
            f = hands[k > 0] if hands and hands[k > 0] else R.fist(k, trigger=self.trigger and k > 0); rows.append(('Hand' + 'RL'[k > 0], 'Glove', f, (420, 120, 26), R.fists, dict(h=0.16, cuts=[(self.cuffs, 0.3), (shirt, 0.3)])))
        return rows + boot_rows(t, legs, R)

    def pockets(self, lift=0.4):
        """The flaps of two breast pockets and their pleats, laid on the shirt."""
        hip = self.R.hip; body = self.body
        return [('Flaps', 'Trim', Laid(body, FRONT, lambda l: [[[(30, k * 5.2 + y, hip + z) for z in (9.6 - (0.8 if y == 0 else 0), 11.3)] for y in (-2.5, 0, 2.5)] for k in (-1, 1)], lift), (9, 9, 0), 'chest', {}),
                ('Pockets', 'Trim', Laid(body, FRONT, lambda l: [bar([(30, k * 5.2, hip + z) for z in lin(6.3, 10.6, 3)], 2.2, (0, 1, 0)) for k in (-1, 1)], 0.15), (9, 0, 0), 'chest', {})]

    def tied(self, thin=False):
        """A collar and tie."""
        t, hip = self.t, self.R.hip; body = self.body; parts.collar(t, self.p, body, O, self.broad, tie=O)
        tie = Laid(body, FRONT, lambda l: [bar([(30, 0, hip + z) for z in ((14.8, 12, 9, 6, 4, 2.4) if l == 0 else (14.8, 9, 4, 2.4))], (0.9, 1.1, 1.4, 1.7, 1.75, 0.1) if l == 0 else (0.9, 1.4, 1.75, 0.1), (0, 1, 0))])
        return [('Collar', 'Trim', t.f['Collar'], (250, 80, 0), 'chest', dict(h=0.16, cuts=[(body, 0.2)])), ('Knot', 'Tie', t.f['TieKnot'], (50, 0, 0), 'chest', dict(h=0.2, cuts=[(body, 0.2)])), ('Tie', 'Tie', tie, (9, 9, 9), self.R.torso, {})]

    def carried(self, *pouches, radio=(-2.15, -0.8), mic=None):
        """On the belt: pouches (material, how far round from ahead, half its width, half its height, triangles), the radio, its microphone on the shoulder (mic: what it is clipped to; False: none)."""
        w = Take(); g = self.belt; rows = []
        for i, (mat, th, wide, high, tris) in enumerate(pouches): parts.pouch(w, f'P{i}', g, self.H, th, -1.0, O, wide, high); rows.append((f'Pouch{i}', mat, w.f[f'P{i}'], tris, 'pelvis', dict(h=0.2, cuts=[(g, 0.1)])))
        parts.radio(w, g, self.H, *radio, mic or self.shirt, self.C); rows.append(('Radio', 'Radio', w.f['Radio'], (110, 26, 0), 'pelvis', dict(h=0.16, cuts=[(g, 0.1)])))
        return rows if mic is False else rows + [('Mic', 'Radio', w.f['Mic'], (60, 14, 0), 'chest', dict(h=0.16, cuts=[(mic or self.body, 0.1)])), ('MicLight', 'Lamp', w.m['MicLight'], (12, 0, 0), 'chest', {})]

    def capped(self, h, badge='crest', eyes=True, cover=(), brows=True):
        """The head in its frame h (parts.head already made in t) and a peaked cap on it."""
        t, R = self.t, self.R; parts.cap_(t, h, O, O, O, crest=badge); face = t.f['Head']; band = lambda P: np.minimum(t.f['CapBand'](P), t.f['CapCrown'](P)); eye = lambda P: np.minimum(t.f['EyeL'](P), t.f['EyeR'](P)); s = h.s
        rows = [('Head', 'Skin', face, (860, 230, 44), R.neck, dict(h=0.18, cuts=[(band, 0.3), (t.f['Hair'], 0.35), (above(R.hip + 14.6), 0)] + [(c, 0.15) for c in cover])), ('Hair', 'Hair', t.f['Hair'], (150, 44, 14), 'head', dict(h=0.2, cuts=[(band, 0.2)])),
                ('Crown', 'Cap', t.f['CapCrown'], (450, 150, 50), 'head', dict(h=0.24, cuts=[(t.f['CapBand'], 0.2)])), ('Band', 'Band', t.f['CapBand'], (160, 50, 16), 'head', dict(h=0.2, keep=lambda c: h(c)[:, 2] > 3.3 - 0.1 * h(c)[:, 0] - 0.35)),
                ('Peak', 'Peak', t.m['CapPeak'], (120, 40, 12), 'head', {}), ('CapBadge', 'Badge', t.f['CapBadge'], (90, 16, 6), 'head', dict(h=0.12))]
        if brows: rows.append(('Brows', 'Hair', t.f['Brows'], (60, 16, 0), 'head', dict(h=0.14, cuts=[(face, 0.1)])))
        if eyes: rows += [('Eyes', 'Eye', eye, (80, 16, 0), 'head', dict(h=0.14, cuts=[(face, -0.02)])), ('Pupils', 'Pupil', Laid(eye, FRONT, lambda l: [disc(h.w(12, k * 2.0, 0.2), 0.66 * s, 8 if l == 0 else 4) for k in (-1, 1)], 0.05), (9, 9, 0), 'head', {})]
        return rows


# --- how they walk ---
def walked(p, u, half=11.0, stance=0.46, lift=4.6, push=0.62, wide=0.0):
    """The pose p walking, u of the way through a cycle (it covers 2 * half / stance: the game's stride); his arms are the pose's own."""
    p = dict(p); s = wave(u, 0.02); over = wave(u, 0.27); dip = wave(2 * u, 0.06)  # (s 1: his left foot ahead; over 1: his weight on the left; dip 1: both feet down)
    a, b = step(u, half, lift, push, stance), step(u + 0.5, half, lift, push, stance); p['feet'] = [(a[0], -wide, a[2], a[3]), (b[0], wide, b[2], b[3])]; p['toes'] = (0.0, 0.0); r = p.get('root', (0, 0, 0)); p['root'] = (r[0], 0.8 * over, -1.3 - 0.75 * dip)
    p['hips'] = (0.07, -0.17 * s, -0.05 * over); p['yaw'] = p.get('yaw', 0) + 0.06 * s; p['roll'] = 0.03 * over; p['lean'] = p.get('lean', 0) + 0.05 + 0.015 * dip; return p
