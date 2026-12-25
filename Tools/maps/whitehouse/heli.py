"""Breaks a whole civil helicopter (free model, no markings) for the South Lawn: rolled over, tail torn, one blade gone. Writes two .glb to the raw folder; props.sh makes the props HeliCrash and HeliBlade.   Blender -b ... -P heli.py"""
import bpy, math, os, sys
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) + '/../../assets'); from common import RAW
OUT = RAW + '/whitehouse'; os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=RAW + '/objaverse/91366449ce6842f784748a914e29d641/model.glb')
ms = [o for o in bpy.data.objects if o.type == 'MESH']
for o in ms: m = o.matrix_world.copy(); o.parent = None; o.data.transform(Matrix.Scale(.01, 4) @ m); o.matrix_world = Matrix.Identity(4)
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in ms]; bpy.context.view_layer.objects.active = ms[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active
for x in list(bpy.data.objects):
    if x is not o: bpy.data.objects.remove(x, do_unlink=True)
import bmesh
bm = bmesh.new(); bm.from_mesh(o.data); hub = Vector((-.02, 0, 3.55)); isblade = lambda c: c.z > 2.75 and c.x < 6 and math.hypot(c.x - hub.x, c.y - hub.y) > .75
print('@@ blade faces', sum(isblade(f.calc_center_median()) for f in bm.faces)); b2 = bm.copy(); far = lambda c: isblade(c) and c.y < -2.2
bmesh.ops.delete(b2, geom=[f for f in b2.faces if not far(f.calc_center_median())], context='FACES'); bmesh.ops.delete(bm, geom=[f for f in bm.faces if far(f.calc_center_median())], context='FACES')
blade = {v for f in bm.faces if isblade(f.calc_center_median()) for v in f.verts}
for v in bm.verts:
    p = v.co
    if v in blade:
        d = math.hypot(p.x - hub.x, p.y - hub.y); p.z -= .070 * max(0, d - .8) ** 1.75 if p.y > 0 else .16 * max(0, d - .8) ** 1.5; p.x += .05 * d * d * .3
    elif p.x > 3.6:  # the tail droops, and past 5.6 m it hangs on by its skin
        t = p.x - 3.6; p.z -= .055 * t * t * .5; p.y += .05 * t * t
        if p.x > 5.7: q = Matrix.Rotation(math.radians(24), 3, 'Z') @ Matrix.Rotation(math.radians(13), 3, 'Y'); a = Vector((5.7, .22, 1.2)); v.co = a + q @ (p - a) + Vector((.16, .10, -.12))
    if v.co.z < -.05 and v.co.x < 4: v.co.z = -.05 + (v.co.z + .05) * .35; v.co.y *= 1.12
    if v.co.x < -1.6: k = (-1.6 - v.co.x); v.co.x += k * .22; v.co.z += .10 * k * math.sin(v.co.y * 5); v.co.y += .05 * k * math.sin(v.co.z * 7)
bm.to_mesh(o.data); o.data.transform(Matrix.Rotation(math.radians(17), 4, 'X') @ Matrix.Rotation(math.radians(-7), 4, 'Y')); lo = sorted(v.co.z for v in o.data.vertices); sink = lo[len(lo) // 60] + .22; o.data.transform(Matrix.Translation((0, 0, -sink)))
for v in o.data.vertices: v.co.z = max(v.co.z, -.30)
def out(ob, n): bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob; bpy.ops.export_scene.gltf(filepath=f'{OUT}/{n}.glb', use_selection=True, export_format='GLB', export_yup=True); print('@@', n, [round(x, 2) for x in ob.dimensions])
out(o, 'heli_crash'); me = bpy.data.meshes.new('b'); b2.to_mesh(me); [me.materials.append(m) for m in o.data.materials]; n = bpy.data.objects.new('blade', me); bpy.context.scene.collection.objects.link(n); d = Vector((5.88, 0)); me.transform(Matrix.Rotation(math.radians(35), 4, 'Z'))
for v in me.vertices: v.co.z += .06 * (v.co.y + 3.8) ** 2
out(n, 'heli_blade')
