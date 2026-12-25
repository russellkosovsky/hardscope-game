"""PianoGrand: a free model (sketchfab:371090c279ff4e77a59acdebc25b5892, CC BY), its seventeen colours replaced by the map's own materials, lid open. Keys towards +Z.   Blender ... -P piano.py"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
sys.path.insert(0, ROOT + '/Tools/assets'); from common import RAW
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=RAW + '/objaverse/371090c279ff4e77a59acdebc25b5892/model.glb'); ms = [o for o in bpy.data.objects if o.type == 'MESH']; pts = [o.matrix_world @ v.co for o in ms for v in o.data.vertices]; lo = Vector(map(min, zip(*pts))); hi = Vector(map(max, zip(*pts))); k = 1.55 / (hi.x - lo.x)
M = Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))); g = Mesh()
for o in ms:
    m = o.data.materials[0]; n = next((x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'), None); c = list(n.inputs['Base Color'].default_value[:3]); tex = n.inputs['Base Color'].is_linked; P = [M @ o.matrix_world @ v.co for v in o.data.vertices]; a = [min(p[i] for p in P) for i in range(3)]; b = [max(p[i] for p in P) for i in range(3)]; l = sum(c) / 3
    if tex: im = n.inputs['Base Color'].links[0].from_node; im = im.image if im.type == 'TEX_IMAGE' else next(x.image for x in m.node_tree.nodes if x.type == 'TEX_IMAGE'); px = im.pixels[:]; c = [sum(px[i::4 * 97]) / len(px[i::4 * 97]) for i in range(3)]; l = sum(c) / 3
    name = 'LacquerBlack' if o.name in ('Object_11', 'Object_12', 'Object_19') else 'Ivory' if l > .7 and b[1] < -.5 else 'GoldLeaf' if c[0] > c[2] * 1.35 and l > .25 and a[2] < 1 and b[1] > .5 else 'Brass' if c[0] > c[2] * 1.35 and l > .2 else 'VelvetRed' if o.name == 'Object_3' else 'SteelDark' if .3 < l <= .7 else 'LacquerBlack'; print('@@', o.name, [round(x, 2) for x in c], tex, [round(x, 2) for x in a], [round(x, 2) for x in b], name)
    for f in o.data.polygons:
        q = [P[i] for i in f.vertices]; no = (q[1] - q[0]).cross(q[2] - q[0]); ax = max(range(3), key=lambda i: abs(no[i])); g.quad(q, [((p.y, p.z), (p.x, p.z), (p.x, p.y))[ax] for p in q], name, f.use_smooth)
K = Kit('PianoGrand', 'Wood', sharp=36); K.m = g; K.col((0, .10, .66), (1.45, 2.0, .62)); K.col((0, -1.0, .66), (1.45, .45, .34)); K.save()
