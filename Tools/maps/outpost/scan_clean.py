"""Tidies a photoscan before prop.py: turns it upright, cuts off the ground it was scanned on, drops loose crumbs.
  Blender -b --factory-startup --disable-autoexec -P scan_clean.py -- in.glb out.glb cut(0-1 of height) [tris] [yaw]"""
import bpy, bmesh, math, sys
from mathutils import Matrix
a = sys.argv[sys.argv.index('--') + 1:]; src, dst, cut = a[0], a[1], float(a[2]); tris = int(a[3]) if len(a) > 3 else 60000; yaw = float(a[4]) if len(a) > 4 else 0
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); bpy.context.view_layer.update()
ms = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')]
for o in ms: o.data = o.data.copy(); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix()
bpy.ops.object.select_all(action='DESELECT')
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active = ms[0]
if len(ms) > 1: bpy.ops.object.join()
o = bpy.context.view_layer.objects.active; o.data.transform(Matrix.Rotation(math.radians(yaw), 4, 'Z'))
bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5 * max(o.dimensions)); zs = [v.co.z for v in bm.verts]; lo, hi = min(zs), max(zs)
if cut > 0: bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < lo + (hi - lo) * cut], context='VERTS')
seen = set(); kill = []  # crumbs: islands with few faces
for f in bm.faces:
    if f in seen: continue
    q = [f]; seen.add(f); isl = []
    while q:
        g = q.pop(); isl.append(g)
        for e in g.edges:
            for n in e.link_faces:
                if n not in seen: seen.add(n); q.append(n)
    if len(isl) < len(bm.faces) * .0006: kill += isl
bmesh.ops.delete(bm, geom=kill, context='FACES'); bm.to_mesh(o.data); bm.free()
n = len(o.data.polygons); print('@@ faces', n, 'dropped', len(kill))
if n > tris: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = tris / n; bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.export_scene.gltf(filepath=dst, use_selection=True, export_apply=True); print('@@ done', [round(x, 2) for x in o.dimensions], len(o.data.polygons))
