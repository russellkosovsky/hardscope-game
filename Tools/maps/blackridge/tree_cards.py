"""Photographs CC0 Poly Haven conifers as flat cards for the far hillside: atlas T_Firs_BC.png (three trees side by side, alpha).
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/blackridge/tree_cards.py -- <fir_sapling_medium.gltf> <out.png>"""
import bpy, sys
from mathutils import Vector
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); sc = bpy.context.scene; x = 0; H = 9.0; W = 5.6
for o in sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name):
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]; lo = Vector(map(min, zip(*bb))); hi = Vector(map(max, zip(*bb))); o.location += Vector((x * W + W / 2 - (lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)); x += 1
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(W * x, H); cam.location = (W * x / 2, -30, H / 2); cam.rotation_euler = (1.5708, 0, 0); sc.camera = cam
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.1
l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 1.5; l.rotation_euler = (0.7, 0.3, 0); sc.collection.objects.link(l)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.film_transparent = True; sc.render.resolution_x = 2048; sc.render.resolution_y = int(2048 * H / (W * x)); sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
