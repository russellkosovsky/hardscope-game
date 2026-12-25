"""Scatters the pieces of a multi-part model into one natural-looking group.  Blender ... -P cluster.py -- src out.glb regex count radius seed min max"""
import bpy, math, random, re, sys
from mathutils import Matrix, Vector
src, dst, rx, n, rad, seed, a, b = sys.argv[sys.argv.index('--') + 1:]; R = random.Random(int(seed)); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); bpy.context.view_layer.update()
ms = [o for o in bpy.data.objects if o.type == 'MESH' and re.search(rx, o.name)]; parts = []
for o in ms: o.data = o.data.copy(); o.data.transform(o.matrix_world); v = [x.co for x in o.data.vertices]; lo = Vector(map(min, zip(*v))); hi = Vector(map(max, zip(*v))); o.data.transform(Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z + .18 * (hi.z - lo.z)))))
for i in range(int(n)):
    m = R.choice(ms).data.copy(); s = R.uniform(float(a), float(b)); r = float(rad) * R.random() ** .8; t = R.uniform(0, 6.283); m.transform(Matrix.Translation((r * math.cos(t), r * math.sin(t), 0)) @ Matrix.Rotation(R.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(R.gauss(0, .25), 4, 'X') @ Matrix.Scale(s, 4)); o = bpy.data.objects.new('p', m); bpy.context.scene.collection.objects.link(o); parts.append(o)
bpy.ops.object.select_all(action='DESELECT')
for o in parts: o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; t = sum(len(p.vertices) - 2 for p in o.data.polygons)
if t > 60000: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = 60000 / t; bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.export_scene.gltf(filepath=dst, use_selection=True, export_apply=True)
