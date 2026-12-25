import bpy, json, math, os, re, sys
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from part_sheets import part
J = json.load(open(sys.argv[sys.argv.index('--') + 1])); name = J['name']
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=J['src'], import_shading='NORMALS')
src = json.loads(open(J['src'], 'rb').read()[20:20 + int.from_bytes(open(J['src'], 'rb').read()[12:16], 'little')]) if J['src'].endswith('.glb') else json.load(open(J['src']))
order = [m.get('name', '') for m in src.get('materials', [])]
def mat_index(m):
    if m is None: return None
    n = m.name
    if n in order: return order.index(n)
    b = re.sub(r'\.\d{3}$', '', n); return order.index(b) if b in order else None
meshes = [o for o in bpy.data.objects if o.type == 'MESH' and not (o.name.startswith('Icosphere') and not o.data.materials)]
if J.get('list'):
    for o in meshes: d = o.dimensions; print('@@', o.name, '| tris', sum(len(p.vertices) - 2 for p in o.data.polygons), '| size', [round(x, 2) for x in d], '| mats', [m.name for m in o.data.materials if m])
    sys.exit()
key = lambda o: ' '.join([o.name] + [m.name for m in o.data.materials if m] + ([o.parent.name] if o.parent else []))
if J.get('only'): meshes = [o for o in meshes if re.search(J['only'], key(o), re.I)]
if J.get('drop'): meshes = [o for o in meshes if not re.search(J['drop'], key(o), re.I)]
if not meshes: print('@@ no meshes match'); sys.exit()
dg = bpy.context.evaluated_depsgraph_get(); parts = []
for o in meshes:  # bake transforms, armatures and shape keys
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); me.transform(o.matrix_world)
    if o.matrix_world.determinant() < 0: me.flip_normals()
    n = bpy.data.objects.new('part', me); bpy.context.scene.collection.objects.link(n); parts.append(n)
for o in list(bpy.data.objects):
    if o not in parts: bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:
    uv = o.data.uv_layers
    if uv: uv[0].name = 'UVMap'
    while len(uv) > 1: uv.remove(uv[1])
    o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
if len(parts) > 1: bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active; me = ob.data
rot = Matrix.Rotation(math.radians(-float(J.get('yaw', 0))), 4, 'Z') @ Matrix.Rotation(math.radians(float(J.get('pitch', 0))), 4, 'X') @ Matrix.Rotation(math.radians(float(J.get('roll', 0))), 4, 'Y'); me.transform(rot)
def box(): v = [x.co for x in me.vertices]; lo = Vector(map(min, zip(*v))); hi = Vector(map(max, zip(*v))); return lo, hi
lo, hi = box(); s = hi - lo
k = float(J['height']) / s.z if 'height' in J else float(J['length']) / max(s.x, s.y) if 'length' in J else float(J.get('scale', 1)); me.transform(Matrix.Scale(k, 4))
if 'size' in J: w, h, d = (float(x) for x in J['size'].split(',')); me.transform(Matrix.Diagonal((w / s.x, d / s.y, h / s.z, 1)))
lo, hi = box(); s = hi - lo
me.transform(Matrix.Translation(-Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, (lo.z + hi.z) / 2 if J.get('center') else lo.z))))
# merge duplicate material slots
used = []; remap = {}
for i, m in enumerate(me.materials):
    ix = mat_index(m)
    if ix not in used: used.append(ix)
    remap[i] = used.index(ix)
if not me.materials: used = [None]
idx = [remap.get(p.material_index, 0) for p in me.polygons]; me.materials.clear()
for i in range(len(used)): me.materials.append(bpy.data.materials.new(f'M_{name}' + (f'_{i}' if len(used) > 1 else '')))
me.polygons.foreach_set('material_index', idx)
tri = lambda m: sum(len(p.vertices) - 2 for p in m.polygons)
total = tri(me); budget = int(J['tris']); lods = int(J['lods']) if min(total, budget) > 1200 else 1; ob.name = f'{name}_LOD0' if lods > 1 else name; ob.data.name = ob.name
base = ob
if total > budget: md = base.modifiers.new('d', 'DECIMATE'); md.ratio = budget / total; bpy.ops.object.select_all(action='DESELECT'); base.select_set(True); bpy.context.view_layer.objects.active = base; bpy.ops.object.modifier_apply(modifier='d')
objs = [base]; counts = [tri(base.data)]
for l in range(1, lods):
    c = base.copy(); c.data = base.data.copy(); c.name = f'{name}_LOD{l}'; c.data.name = c.name; bpy.context.scene.collection.objects.link(c); md = c.modifiers.new('d', 'DECIMATE'); md.ratio = (0.45, 0.15, 0.06)[l - 1]
    bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); part(c); objs.append(c); counts.append(tri(c.data))
bpy.ops.object.select_all(action='DESELECT')
for o in objs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f"{J['out']}/SM_{name}.fbx", use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
json.dump(dict(materials=used, size=[s.x, s.z, s.y], tris=counts), open(J['out'] + '/.result.json', 'w'))
