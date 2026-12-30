"""The squad portal's and the Data Gate's 3D looks (mockups: ShotPortalMock.cs), through the game's own shaders with its bloom.
  portalclip.py <name> shots <PORTALSHOTS>   out/<name>-0.png, -1.png, ... (ShotPortalMock.cs says what a shot is)
  portalclip.py <name> clip <PORTALCLIP>     out/<name>.mp4
Env: BIG=1 pictures twice the size. Build out/shot.exe first (any shot.sh run). Needs what gpu.py needs."""
import os, shutil, subprocess, sys, time
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import gpu
name, how, what = sys.argv[1:4]; out = os.path.join(HERE, 'out'); work = os.path.join(out, 'portal-' + name)
shutil.rmtree(work, ignore_errors=True); os.makedirs(work); os.symlink(os.path.join(out, 'shot.exe'), os.path.join(work, 'shot.exe'))
env = dict(os.environ, GPU='1', VIEW='3d', MYKIT='Soldier', NOHUD='1', NOOFFER='1', TMPDIR=work, **{'PORTALSHOTS' if how == 'shots' else 'PORTALCLIP': what})
log = open(os.path.join(work, 'log'), 'w+'); run = subprocess.Popen(['mono', 'shot.exe', 'x', '8', '0.1', '1', 'hud'], cwd=work, env=env, stdout=log, stderr=log)
big = 2 if os.environ.get('BIG') else 1; card = gpu.Card(1280, 720, 2 * big); bloom = gpu.Bloom(card.gl); card.gl.gc_mode = 'auto'; video = None; i = 0
if how == 'clip':
    video = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (1280 * big, 720 * big), '-r', what.split(':')[2], '-i', '-', '-c:v', 'libx264', '-preset', 'medium', '-crf', '21',
        '-pix_fmt', 'yuv420p', '-movflags', '+faststart', os.path.join(out, name + '.mp4')], stdin=subprocess.PIPE)
while True:  # each frame drawn as it comes (the next one there, or the game done: it's whole), then gone
    f, nxt = (os.path.join(work, 'x-%04d.gpu' % k) for k in (i, i + 1)); done = run.poll() is not None
    if not os.path.exists(nxt) and not done: time.sleep(0.01); continue
    if not os.path.exists(f): break
    im = bloom.draw(card.draw(f)); [os.remove(f[:-3] + e) for e in ('gpu', 'sheet', 'bumps') if os.path.exists(f[:-3] + e)]
    if video: video.stdin.write(im.tobytes())
    else: Image.fromarray(im).save(os.path.join(out, '%s-%d.png' % (name, i)))
    i += 1
if video: video.stdin.close(); video.wait()
if not i: log.seek(0); print(log.read()[-2500:])
shutil.rmtree(work, ignore_errors=True); print(name, i, 'frames')
