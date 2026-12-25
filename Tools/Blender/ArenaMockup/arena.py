"""MOCKUP: the 3D view's arena as Blender could make it. The walls, crates, turrets, figures, shots and the camera are the game's own (scene.py);
only the modelling, the materials and the light are new.
  LOOK  steel | cellblock | circuit | glass, for the Hive Queen comb | apiary | royal, for the Twin Reapers cathedral | harvest | chains,
        for the Duelist ballroom | opera | maze, for the Lich ossuary | graveyard | library,
        for the Eclipse observatory | temple | totality, for the Colossus colossus_temple | quarry | basalt,
        for the Devourer throat | coldroom | warren, for the Singularity orrery | torn | collider | horizon | moon,
        for the Storm Herald powerhouse | shrine | struck | stormpalace | galleon | stormcoast | cyclone
  SHOT  play | wide (the game's camera at zoom 1.5 and 1) | close (one the game never shows)
  W, SPP  the picture's width, samples         BLEND=<file>  save the scene, packed      ONLYBUILD=1  don't render      BORDER=x0,x1,y0,y1  a part
Usage: LOOK=steel SHOT=play W=960 SPP=24 python arena.py <work folder of scene.py> <out.exr>   (then ../Desk/post.py)"""
import os, time
from stage import B, E, LOOK, OUT, PW, S, SHOT, SPP, bpy, camera, figures, shots, strikes
import colossus_looks, devourer_looks, duelist_looks, eclipse_looks, hive_looks, hole_looks, lich_looks, looks, reaper_looks, storm_looks, gale_looks, void_looks

t0 = time.time()
camera()
EXPO = next(getattr(m, LOOK) for m in (looks, hive_looks, reaper_looks, duelist_looks, lich_looks, eclipse_looks, colossus_looks, devourer_looks, hole_looks, void_looks, storm_looks, gale_looks) if hasattr(m, LOOK))()
figures()
shots()
strikes()
B.done('Arena')
r = S.render
r.engine = 'CYCLES'
r.resolution_x, r.resolution_y, r.resolution_percentage = PW, PW * 9 // 16, 100
c = S.cycles
c.device, c.samples, c.use_adaptive_sampling, c.adaptive_threshold = 'CPU', SPP, True, .02
c.use_denoising, c.denoiser = True, 'OPENIMAGEDENOISE'
c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transparent_max_bounces, c.transmission_bounces = 6, 2, 3, 48, 4
c.sample_clamp_indirect, c.caustics_reflective, c.caustics_refractive, c.use_light_tree = 5., False, False, True
S.view_layers[0].use_pass_mist = True
S.view_settings.view_transform, S.view_settings.look = 'AgX', 'AgX - Medium High Contrast'
c.film_exposure = 2 ** EXPO
print(LOOK, SHOT, 'built in', round(time.time() - t0, 1), 's:', len(bpy.data.objects), 'objects,', sum(len(m.polygons) for m in bpy.data.meshes), 'faces', flush=True)
if E('BLEND'):
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(E('BLEND')), compress=True)
if E('ONLYBUILD') != '1':
    r.image_settings.media_type = 'MULTI_LAYER_IMAGE'
    r.image_settings.file_format = 'OPEN_EXR_MULTILAYER'
    r.image_settings.color_depth = '16'
    r.filepath = OUT
    if E('BORDER'):
        r.use_border = True
        r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = (float(v) for v in E('BORDER').split(','))
    bpy.ops.render.render(write_still=True)
    print('rendered in', round(time.time() - t0, 1), 's', flush=True)
