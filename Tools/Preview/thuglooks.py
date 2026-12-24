#!/usr/bin/env python3
"""The Thug mockups (Game/ThugLooks.cs): renders each look's walk, punch, charge and rage loops and a mob at play size.
  Tools/Preview/thuglooks.py <out folder> [looks, e.g. 0,2]     (build Tools/Preview/out/shot.exe with shot.sh first)
Writes <look>-<scene>.webp (looping), <look>-<scene>.png (one telling frame) and <look>-mob.png. STILLS=1: only the PNGs."""
import glob, os, subprocess, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
from raster import raster
KEYS = dict(walk=[4], punch=[17, 19], charge=[20], rage=[44, 20], mob=[0])

def scene(job):
    """One look's scene: the game draws its frames, then each is painted over what all of them share (the floor)."""
    out, look, name, stills = job
    tris = os.path.join(out, 'tris', f'{look}-{name}'); os.makedirs(tris, exist_ok=True)
    for f in glob.glob(tris + '/*.tris'): os.remove(f)
    env = dict(os.environ, THUGLOOKS=tris, THUGSCENE=f'{look},{name}', KNIGHT='1')
    if stills: env['THUGKEYS'] = ','.join(map(str, KEYS[name]))
    subprocess.run(['mono', 'shot.exe', tris + '/base', '3', '1', '1', 'hud'], cwd=here + '/out', env=env, check=True, stdout=subprocess.DEVNULL)
    w, h = (720, 400) if name == 'mob' else (480, 480)
    frames = {}
    for f in sorted(glob.glob(f'{tris}/{look}-*.tris')):
        v = np.fromfile(f, np.float32).reshape(-1, 3, 6)
        v[:, :, 0] -= (1280 - w) / 2; v[:, :, 1] -= (720 - h) / 2
        xs, ys = v[:, :, 0], v[:, :, 1]
        frames[int(f[:-5].split('-')[-1])] = v[(xs.max(1) > 0) & (xs.min(1) < w) & (ys.max(1) > 0) & (ys.min(1) < h)]
    all_, n = list(frames.values()), min(len(v) for v in frames.values())
    same = np.ones(n, bool)
    for v in all_[1:]: same &= (v[:n] == all_[0][:n]).all((1, 2))
    shared = n if same.all() else int(np.argmin(same))
    base = raster(all_[0][:shared], w, h, 2) if len(all_) > 1 and shared else None
    pics = {i: Image.fromarray(raster(v[shared:] if base is not None else v, w, h, 2, base=base)) for i, v in frames.items()}
    for k, i in enumerate(KEYS[name]): pics[i].save(f'{out}/{look}-{name}{k or ""}.png')
    if len(pics) > 2:
        fr = [pics[i] for i in sorted(pics)]
        fr[0].save(f'{out}/{look}-{name}.webp', save_all=True, append_images=fr[1:], duration=50, loop=0, quality=80, method=4)
    return f'{look}-{name}: {len(all_[0])} tris, {shared} shared'

if __name__ == '__main__':
    out = os.path.abspath(sys.argv[1]); os.makedirs(out, exist_ok=True)
    looks = sys.argv[2].split(',') if len(sys.argv) > 2 else '01234'
    jobs = [(out, l, s, bool(os.environ.get('STILLS'))) for s in ('rage', 'charge', 'punch', 'walk', 'mob') for l in looks]
    with ProcessPoolExecutor() as ex:
        for line in ex.map(scene, jobs): print(line)
