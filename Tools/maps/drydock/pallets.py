"""Blender: loaded pallets for racks and yards, assembled from CC0 scans already in the raw folder. Writes GLBs that Tools/assets/prop.py turns into props.
   Blender -b --factory-startup -P Tools/maps/drydock/pallets.py -- outdir"""
import bpy, sys, math, random, os
from mathutils import Matrix, Vector
OUT = sys.argv[sys.argv.index('--') + 1]; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); from where import RAW; R = RAW + '/'; os.makedirs(OUT, exist_ok=True)
def load(path, tris, only=None, size=None):
    old = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=R + path); new = [o for o in bpy.data.objects if o not in old]; ms = [o for o in new if o.type == 'MESH' and (not only or only in o.name)]; dg = bpy.context.evaluated_depsgraph_get(); parts = []
    for o in ms: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); p = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(p); parts.append(p)
    for o in new: bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > tris: md = o.modifiers.new('d', 'DECIMATE'); md.ratio = tris / n; bpy.ops.object.modifier_apply(modifier='d')
    v = [x.co for x in o.data.vertices]; lo, hi = Vector(map(min, zip(*v))), Vector(map(max, zip(*v))); o.data.transform(Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))))
    if size: s = hi - lo; o.data.transform(Matrix.Diagonal((size[0] / s.x, size[1] / s.y, size[2] / s.z, 1)))
    o.hide_set(True); return o
def put(src, x, y, z, yaw=0, tilt=0): o = src.copy(); o.data = src.data.copy(); o.name = 'part'; bpy.context.scene.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X'); return o
def out(name, parts, srcs):
    for s in srcs: bpy.data.objects.remove(s, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); bpy.context.object.name = name; bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb', use_selection=True, export_format='GLB', export_image_format='AUTO'); print('@@', name, sum(len(p.vertices) - 2 for p in bpy.context.object.data.polygons))
PAL = ('objaverse/d30bd5cc3eeb4052904fd85988402868/model.glb', 420, None, (1.2, 1.0, .15)); BOX = ('polyhaven/model/cardboard_box_01/cardboard_box_01.gltf', 170); BAG = ('polyhaven/model/cement_bag/cement_bag.gltf', 330, None, (.40, .62, .155)); DRUM = ('polyhaven/model/barrel_03/barrel_03.gltf', 900, None, (.56, .56, .88)); TUB = ('polyhaven/model/industrial_pastic_container/industrial_pastic_container.gltf', 420, None, (.38, .58, .34))
def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(4)
j = lambda a: random.uniform(-a, a)
for name, miss in (('PalletCartons', 0), ('PalletCartonsLow', 12)):
    fresh(); p, b = load(*PAL), load(*BOX); parts = [put(p, 0, 0, 0)]; n = 0; layers = 4 if not miss else 3
    for l in range(layers):
        for i in range(3):
            for k in range(2):
                n += 1
                if miss and (l == 2 and (i, k) != (0, 0) and (i, k) != (0, 1) or l == 1 and (i, k) == (2, 0)): continue
                parts.append(put(b, (i - 1) * .395 + j(.008), (k - .5) * .525 + j(.008), .15 + l * .342, j(2.0) + 180 * random.randint(0, 1)))
    out(name, parts, [p, b])
fresh(); p, b = load(*PAL), load(*BAG); parts = [put(p, 0, 0, 0)]
for l in range(6):
    f = 1 if l % 2 else -1; [parts.append(put(b, (i - 1) * .40 + j(.012), f * -.19 + j(.01), .15 + l * .142, j(3))) for i in range(3)]; [parts.append(put(b, (i - .5) * .61 + j(.012), f * .31 + j(.01), .15 + l * .142, 90 + j(3))) for i in range(2) if not (l == 5 and i)]
out('PalletSacks', parts, [p, b])
fresh(); p, b = load(*PAL), load(*DRUM); out('PalletDrums', [put(p, 0, 0, 0)] + [put(b, sx * .29, sy * .285, .15, random.uniform(0, 360)) for sx in (-1, 1) for sy in (-1, 1)], [p, b])
fresh(); p, b = load(*PAL), load(*TUB); out('PalletTubs', [put(p, 0, 0, 0)] + [put(b, (i - 1) * .39 + j(.006), 0 + (k - .5) * .59 * .84, .15 + l * .30, j(1.5)) for l in range(3) for i in range(3) for k in range(2) if not (l == 2 and i == 1)], [p, b])
fresh(); p = load(*PAL); out('PalletStack', [put(p, j(.03), j(.03), i * .15, j(4) + 180 * (i % 2)) for i in range(7)], [p])
