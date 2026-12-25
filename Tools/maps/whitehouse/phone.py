"""Quest_Phone: the free model behind P_Telephone, taken apart, so that the handset can be lifted. Origin: back edge on the table.   Blender -b ... -P phone.py"""
import bpy, json, os, sys
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib import HOME, ROOT, U; sys.path.insert(0, ROOT + '/Tools/assets'); from common import RAW
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=RAW + '/objaverse/5b5d2f1ece3745279f2129fff13933d5/model.glb'); ms = [o for o in bpy.data.objects if o.type == 'MESH']; M = {o.name: o.matrix_world.copy() for o in ms}
for o in ms: o.data.transform(M[o.name]); o.parent = None; o.matrix_world = Matrix.Identity(4)
box = lambda os_: (Vector([min(v.co[i] for o in os_ for v in o.data.vertices) for i in range(3)]), Vector([max(v.co[i] for o in os_ for v in o.data.vertices) for i in range(3)]))
for o in ms: a, b = box([o]); print('@@', o.name, [round(x) for x in (a + b) / 2], [round(x) for x in b - a])
hs = [o for o in ms if o.name[:8] in ('Cube.013', 'Cube.016')]; rest = [o for o in ms if o not in hs]; body = [o for o in ms if o.name[:8] == 'Cube.014']
def join(os_, name):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os_]; bpy.context.view_layer.objects.active = os_[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; o.data.uv_layers[0].name = 'UVMap'; o.data.materials.clear(); o.data.materials.append(bpy.data.materials.get('M_Telephone') or bpy.data.materials.new('M_Telephone')); return o
a, b = box(body); k = .195 / (b - a).x; mv = Matrix.Scale(k, 4) @ Matrix.Translation(-Vector(((a.x + b.x) / 2, b.y, a.z))); 
for o in ms: o.data.transform(mv)
h, r = join(hs, 'Part_Handset'), join(rest, 'Quest_Phone'); a, b = box([h]); c = (a + b) / 2; h.data.transform(Matrix.Translation(-c)); lo, hi = box([r]); d = HOME + 'Props/Quest_Phone'; os.makedirs(d, exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); h.select_set(True); r.select_set(True); bpy.context.view_layer.objects.active = r
bpy.ops.export_scene.fbx(filepath=d + '/SM_Quest_Phone.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
z = hi - lo; json.dump(dict(name='Quest_Phone', surface='Wood', collider='none', still=False, prefab='Resources/Zm/Quest_Phone.prefab', mats=['Telephone'], size=[round(z.x, 3), round(z.z, 3), round(z.y, 3)], tris=[len(r.data.polygons), len(h.data.polygons)], parts=[dict(name='Handset', pos=U(c), euler=[0, 0, 0], parent='', mesh='Part_Handset')], boxes=[]), open(d + '/kit.json', 'w'), indent=1); print('@@ phone', z, 'handset at', c)
