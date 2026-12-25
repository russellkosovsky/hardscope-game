"""Photographs CC0 Poly Haven grass as four tussock cards and dries the colour out: T_DeadGrass_BC.png (2 x 2 cells, each 0.7 m square).
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/blackridge/grass_cards.py -- <grass_medium_01.gltf> <grass_medium_02.gltf> <out.png>
  $VENV/python Tools/maps/blackridge/grass_cards.py dry <out.png>          (second step: green to straw)"""
import sys
if 'dry' in sys.argv:
    import numpy as np
    from PIL import Image
    p = sys.argv[-1]; a = np.asarray(Image.open(p).convert('RGBA')).astype(np.float32) / 255; l = a[..., :3] @ np.array([.35, .55, .1], np.float32); m = a[..., 3] > .5; lo, hi = np.percentile(l[m], (3, 97)); t = np.clip((l - lo) / (hi - lo), 0, 1)[..., None]
    y = np.linspace(0, 1, a.shape[0] // 2)[:, None]; y = np.vstack([y, y])[..., None]; rng = np.random.default_rng(5)
    dark, mid, straw = (np.array(c, np.float32) for c in ((.17, .135, .075), (.40, .33, .19), (.70, .61, .41))); c = np.where(t < .5, dark + (mid - dark) * t * 2, mid + (straw - mid) * (t * 2 - 1)); c *= 1 - .45 * y ** 3  # darker at the root
    keep = a[..., :3] * np.array([.62, .55, .42], np.float32); c = c * .8 + keep * .2; c = np.where(m[..., None], c, c[m].mean(0)); Image.fromarray((np.clip(np.dstack([c, a[..., 3]]), 0, 1) * 255).astype(np.uint8), 'RGBA').save(p); print('dried', p); sys.exit()
import bpy, random
from mathutils import Vector, Euler
a, b, out = sys.argv[sys.argv.index('--') + 1:][:3]; random.seed(4); C = 0.7
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a); bpy.ops.import_scene.gltf(filepath=b); sc = bpy.context.scene; src = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
def put(key, cx, cz, x, s, tilt=0):
    o = next(v for k, v in src.items() if key in k); n = bpy.data.objects.new('g', o.data); sc.collection.objects.link(n); n.scale = (s, s, s); n.rotation_euler = Euler((random.uniform(-.1, .1), tilt, random.uniform(0, 6.28))); n.location = (cx + x, random.uniform(-.05, .05), cz)
cells = [[('02_e', -.14, 1.25), ('02_e', .13, 1.1), ('02_d', 0, 1.4), ('tall_a', .05, 1.7), ('tall_b', -.2, 1.5)], [('tall_a', -.18, 1.7), ('tall_b', -.06, 1.9), ('tall_c', .07, 1.8), ('tall_a', .19, 1.5), ('mid_a', 0, 1.3), ('02_c', .1, 1.2), ('02_c', -.14, 1.1)], [('02_d', -.12, 1.3), ('02_c', .14, 1.3), ('mid_b', .02, 1.4), ('mid_c', -.2, 1.2), ('mid_a', .2, 1.1)], [('02_e', 0, 1.45), ('tall_c', -.17, 1.6), ('tall_b', .18, 1.7), ('02_b', -.1, 1.3), ('02_b', .12, 1.2)]]
for i, c in enumerate(cells):
    for k, x, s in c: put(k, (i % 2 + .5) * C, (1 - i // 2) * C + .004, x, s, -x * .9)
for o in src.values(): o.hide_render = True
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2 * C; cam.location = (C, -5, C); cam.rotation_euler = (1.5708, 0, 0); sc.camera = cam
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.5; l.rotation_euler = (.6, .3, 0); sc.collection.objects.link(l)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = 1024; sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
