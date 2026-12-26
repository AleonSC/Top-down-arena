"""The boss gate as pictures or a video, through the game's own shaders with its bloom (ShotGateClip.cs records them).
  gateclip.py <name> shots <fill:in:open:go,...>   out/<name>-0.png, -1.png, ...
  gateclip.py <name> clip                          out/<name>.mp4
Env: GATELOOK (1: the game's), GATEBOSS, GATEZOOM, GATEUP, GATECLIP=<fps> (24). Build out/shot.exe first (any shot.sh run)."""
import os, shutil, subprocess, sys, time
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import gpu
name, how = sys.argv[1], sys.argv[2]; out = os.path.join(HERE, 'out'); work = os.path.join(out, 'gate-' + name)
shutil.rmtree(work, ignore_errors=True); os.makedirs(work)
os.symlink(os.path.join(out, 'shot.exe'), os.path.join(work, 'shot.exe'))
os.environ.setdefault('GATELOOK', '1'); env = dict(os.environ, GPU='1', VIEW='3d', NINJA='0', NOHUD='1', GATE='0', GATEIN='0', ZOOM=os.environ.get('GATEZOOM', '2.7'), TMPDIR=work)
if how == 'shots': env['GATESHOTS'] = sys.argv[3]
log = open(os.path.join(work, 'log'), 'w+')
run = subprocess.Popen(['mono', 'shot.exe', 'x', '10', '2', '3', 'hud'], cwd=work, env=env, stdout=log, stderr=log)
card = gpu.Card(1280, 720, 2); bloom = gpu.Bloom(card.gl); card.gl.gc_mode = 'auto'
video = None
if how == 'clip':
    video = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '1280x720', '-r', os.environ.get('GATECLIP', '24'), '-i', '-', '-c:v', 'libx264', '-preset', 'medium',
        '-crf', '23', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', os.path.join(out, name + '.mp4')], stdin=subprocess.PIPE)
i = 0
while True:  # each frame drawn as it comes (the next one there, or the game done: it's whole), then gone: a clip is over a gigabyte of them
    f, nxt = (os.path.join(work, 'x-%04d.gpu' % k) for k in (i, i + 1))
    done = run.poll() is not None
    if not os.path.exists(nxt) and not done: time.sleep(0.01); continue
    if not os.path.exists(f): break
    im = bloom.draw(card.draw(f)); [os.remove(f[:-3] + e) for e in ('gpu', 'sheet', 'bumps') if os.path.exists(f[:-3] + e)]
    if video: video.stdin.write(im.tobytes())
    else: Image.fromarray(im).save(os.path.join(out, '%s-%d.png' % (name, i)))
    i += 1
if video: video.stdin.close(); video.wait()
if not i: log.seek(0); print(log.read()[-1500:])
shutil.rmtree(work, ignore_errors=True)
print(name, i, 'frames')
