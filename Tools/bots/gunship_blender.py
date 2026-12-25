import bpy, re, sys
from mathutils import Matrix, Vector
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src, import_shading='NORMALS')
PARTS = [('Rotor', r'^rotor(?!shaft)', (-3.6, -44.7, 390)), ('TailRotor', r'^tailrotor(?!stub|shaft)', (47, 1009, 337)), ('Turret', r'^cannon(?!turretball)', (-3.7, -622, 55)), ('Body', r'.', (-3.6, -44.7, 200))]
S = 0.0092  # source units to metres: 17.3 m nose to tail
groups = {p[0]: [] for p in PARTS}; dg = bpy.context.evaluated_depsgraph_get()
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    part = next(p for p in PARTS if re.search(p[1], o.name)); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); me.transform(Matrix.Translation(-Vector(part[2]))); me.transform(Matrix.Scale(S, 4))
    n = bpy.data.objects.new(o.name + '_p', me); bpy.context.scene.collection.objects.link(n); groups[part[0]].append(n)
for o in list(bpy.data.objects):
    if not o.name.endswith('_p') and o not in sum(groups.values(), []): bpy.data.objects.remove(o, do_unlink=True)
body = Vector(PARTS[3][2]); made = []; mat = bpy.data.materials.new('M_Gunship')
for name, _, pivot in PARTS:
    bpy.ops.object.select_all(action='DESELECT')
    for o in groups[name]: o.select_set(True)
    bpy.context.view_layer.objects.active = groups[name][0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.data.materials.clear(); o.data.materials.append(mat); o.name = o.data.name = name
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[1])
    o.location = (Vector(pivot) - body) * S; made.append(o); print('@@', name, len(o.data.polygons), [round(x, 2) for x in o.dimensions])
    if name == 'Body':
        c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = 'Body_LOD1'; bpy.context.scene.collection.objects.link(c); m = c.modifiers.new('d', 'DECIMATE'); m.ratio = 0.3; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); made.append(c)
bpy.ops.object.select_all(action='DESELECT')
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
