"""Blender: thin walls that are drawn from both sides fall together when a prop is reduced: inside and outside then lie in one plane and flicker (see FaceFight.cs). Where LOD1 and up have another face right behind a face, both grow by half a millimetre.
prop_blender.py does it for every new prop; for one that is already in the game (small ones only, a lightmapped one would need a new bake):
   Blender -b --factory-startup --disable-autoexec -P Tools/assets/part_sheets.py -- a.fbx b.fbx ..."""
import bpy, sys
from mathutils.bvhtree import BVHTree
GROW = 0.0005
def backed(me, k):
    """Corners of the faces that have a face looking the other way less than 0.9 mm behind them."""
    tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices[:] for p in me.polygons]); out = set()
    for p in me.polygons:
        if p.area * k * k < 5e-6: continue
        a = p.center + p.normal * 1e-4 / k; left = 1e-3 / k
        for _ in range(8):
            hit, n, i, d = tree.ray_cast(a, -p.normal, left)
            if hit is None: break
            if i != p.index and n.dot(p.normal) < -.7: out.update(p.vertices); break
            a = hit - p.normal * 1e-6 / k; left -= d + 1e-6 / k
            if left <= 0: break
    return out
def part(ob):
    me = ob.data; k = max(1e-6, ob.matrix_world.to_scale().x); n = [v.normal.copy() for v in me.vertices]; shade = [l.normal.copy() for l in me.loops]; todo = backed(me, k)
    for i in todo: me.vertices[i].co += n[i] * GROW / k
    if todo: me.normals_split_custom_set(shade)
    return len(todo)
def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
if __name__ == '__main__':
    for f in sys.argv[sys.argv.index('--') + 1:]:
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); objs = sorted((o for o in bpy.context.scene.objects if o.type == 'MESH'), key=lambda o: o.name)
        bpy.ops.object.select_all(action='SELECT'); bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); far = [o for o in objs if '_LOD' in o.name and not o.name.endswith('_LOD0')]
        done = {o.name: part(o) for o in far}; export(objs, f); print('@@', f, 'corners moved', done)
