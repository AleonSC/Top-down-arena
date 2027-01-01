# ballclip.sh's and frostclip.sh's frames drawn with the game's shaders (gpu.py): loopclip.py <w>x<h> <name> ...; run in out/
import glob, multiprocessing as mp, os, subprocess, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
W, H = [int(x) for x in sys.argv[1].split('x')]
card = bloom = None

def draw(f):
    global card, bloom
    if card is None:
        import gpu
        card = gpu.Card(1280, 720, int(os.environ.get('SS', '2'))); bloom = gpu.Bloom(card.gl)
    px = bloom.draw(card.draw(os.path.abspath(f))); os.remove(f)
    for more in ('.sheet', '.bumps'):
        if os.path.exists(f[:-4] + more): os.remove(f[:-4] + more)
    x, y = (px.shape[1] - W) // 2, (px.shape[0] - H) // 2
    out = f[:-4] + '.png'; Image.fromarray(px[y:y + H, x:x + W]).save(out, compress_level=1); return out

if __name__ == '__main__':
    jobs = [(n, sorted(glob.glob(n + '-[0-9]*.gpu'))) for n in sys.argv[2:]]
    with mp.get_context('spawn').Pool(int(os.environ.get('JOBS', '4')), maxtasksperchild=2) as pool:
        for name, files in jobs:
            if not files: sys.exit(name + ': no frames: ' + open(name + '.log').read()[-900:])
            made = pool.map(draw, files, chunksize=12)
            if os.environ.get('BALLAT'): print(*made); continue
            still = made[min(len(made) - 1, int(float(os.environ.get('BALLSTILL', '1.55')) * 30))]; Image.open(still).save(name + '.png')
            subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-r', '30', '-i', name + '-%03d.png', '-c:v', 'libx264', '-crf', '20', '-preset', 'medium', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', name + '.mp4'], check=True)
            for f in made: os.remove(f)
            print(name + '.mp4', len(made), 'frames')
