"""Mockups: the mystery door in the arena's hologram look, the ones the owner didn't pick (mystery_door.py is the one in the game, whose `in_light` makes them).

  python mystery_door_holo.py <folder> [DoorSignal ...]      QUICK=1: only the finest level
writes <folder>/Assets/Resources/Models/<Look>.bytes, as mystery_door_looks.py does; the poses are in Tools/Preview/ShotDoorMock.cs.
DoorSignal is its own; the others are mystery_door_looks.py's, turned to light."""
import mystery_door_looks as solid
from mystery_door_looks import *

solid.rivets = lambda *a, **k: Part()      # (dots of light all over: too much)
light = in_light


# --- Signal: the arena's own wall, not coming through: rows that slide and tear, a "?" of scan lines across them ---------------------

ROWS = 8; Z0 = 2.2; PITCH = 8.45


def question(z, size=62.0, th=9.4):
    """Where a "?" `size` tall about 0 is lit at the height z: [(y0, y1)]."""
    r = size / 4.35; up = 0.85 * r; a = np.linspace(rad(172), rad(-38), 40); L = [(r * math.cos(t), r * math.sin(t) + up) for t in a] + [(0.34 * r, -1.02 * r + up), (0.02 * r, -1.40 * r + up), (0, -1.90 * r + up)]
    ys = np.arange(-30, 30, 0.2); on_ = np.zeros(len(ys), bool)
    for (ay, az), (by, bz) in zip(L, L[1:]):
        d = np.array([by - ay, bz - az]); u = np.clip(((ys - ay) * d[0] + (z - az) * d[1]) / d.dot(d), 0, 1); on_ |= np.hypot(ys - ay - u * d[0], z - az - u * d[1]) < th / 2
    if abs(z - (-2.85 * r + up)) < th * 0.56: on_ |= np.abs(ys) < th * 0.56
    e = np.flatnonzero(np.diff(np.r_[False, on_, False].astype(int))); return [(ys[i], ys[j - 1]) for i, j in zip(e[::2], e[1::2]) if ys[j - 1] - ys[i] > 1.0]


def signal():
    def frame():
        q = Part()
        for s in (-1, 1): q.add(case((0, s * 97.2, 37.0), (17.0, 3.4, 37.0), GLASS, LINE, 1.1, 1.8), case((0, s * 97.2, 75.0), (18.4, 5.0, 1.8), GLASS, LINE, 0.9, 1.8), case((0, s * 97.2, 2.0), (18.4, 5.0, 2.0), GLASS, FAINT, 0.9, 1.8))
        return q
    def row(x):  # half of one, from the seam to its post on +y, about its own height
        q = case((0, 47.0, 0), (x, 47.0, 4.0), GLASS, FAINT, 0.45, 0); return q
    def cap():
        q = case((0, 47.0, 71.8), (15.6, 47.0, 2.2), GLASS, LINE, 1.1, 0); return q
    def bits(r):  # the "?" on row r, both faces
        q = Part()
        for k in range(3):
            z = (k - 1) * 2.75
            for a, b in question(Z0 + (r + 0.5) * PITCH + z - 36.6): q.add(case((15.6, (a + b) / 2, z), (1.7, (b - a) / 2, 0.80), LIVE(1.2), LIVE(1.2), 0))
        return both(q)
    def go():
        g = light(dict(frame=frame(), rowa=row(12.8), rowb=row(14.2), cap=cap(), **solid.pip())); g['topmark'] = qmark(15, 1.5, WHITE, 0.6)
        for r in range(ROWS):
            q = bits(r)
            if q.f: g['q%d' % r] = q
        return g
    return go


STILL = ('frame', 'face', 'crown', 'veins')
FREE = tuple(g + s for g in PIECES + ('rowa', 'rowb', 'cap') for s in ('', '0', '1')) + tuple('q%d' % r for r in range(ROWS))
H = lambda g, **kw: (lambda out, name: write_model(out, name, g, free=FREE, reach=12.0, **dict(BIG, **kw)))
HOLOS = dict(DoorSignal=H(signal()), DoorHoloBlocks=H(lambda: light(blocks_()())), DoorHoloKeeper=H(lambda: light(keeper_()(), bright=0.43, faint=0.29), longest=(10.0, 14.0, 24.0)))
blocks_, keeper_ = solid.blocks, solid.keeper

if __name__ == '__main__':
    sys.argv[1] = os.path.join(sys.argv[1], 'Assets/Resources/Models'); os.makedirs(sys.argv[1], exist_ok=True); main(HOLOS)
