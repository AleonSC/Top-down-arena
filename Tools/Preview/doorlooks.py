"""The mystery door's looks (Tools/Blender/mystery_door_looks.py) in the real 3D view, through the game's own shaders with its bloom.
  doorlooks.py <looks' folder> <name> shots <DOORSHOTS>    out/<name>-0.png, -1.png, ... (ShotDoorMock.cs says what a shot is)
  doorlooks.py <looks' folder> <name> clip <DOORCLIP>      out/<name>.mp4
Env: BIG=1 pictures twice the size, DOORN=<n> which door. Build out/shot.exe first (any shot.sh run). Needs what gpu.py needs."""
import os, shutil, subprocess, sys, time
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import gpu
looks, name, how, what = sys.argv[1:5]; out = os.path.join(HERE, 'out'); work = os.path.join(out, 'door-' + name)
shutil.rmtree(work, ignore_errors=True); os.makedirs(work); os.symlink(os.path.join(out, 'shot.exe'), os.path.join(work, 'shot.exe')); os.symlink(os.path.join(os.path.abspath(looks), 'Assets'), os.path.join(work, 'Assets'))
env = dict(os.environ, GPU='1', VIEW='3d', NINJA='0', NOHUD='1', NOOFFER='1', MYSTERY='1', MYSTERYAT='1', EXPANDMAP='0', GRIDCORE='1', TMPDIR=work, **{'DOORSHOTS' if how == 'shots' else 'DOORCLIP': what})
log = open(os.path.join(work, 'log'), 'w+'); run = subprocess.Popen(['mono', 'shot.exe', 'x', '3', '0.1', '1', 'hud'], cwd=work, env=env, stdout=log, stderr=log)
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
