"""Builds a clean Blender scene from plain arrays and exports it: one armature 'Rig', skinned meshes, one 60 fps action."""
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Quaternion

FPS = 60

def quat(m):
    """Rotation matrices (..., 3, 3) to unit quaternions w x y z."""
    m = np.asarray(m); q = np.empty(m.shape[:-2] + (4,)); t = m[..., 0, 0], m[..., 1, 1], m[..., 2, 2]
    q[..., 0] = 1 + t[0] + t[1] + t[2]; q[..., 1] = 1 + t[0] - t[1] - t[2]; q[..., 2] = 1 - t[0] + t[1] - t[2]; q[..., 3] = 1 - t[0] - t[1] + t[2]
    q = np.sqrt(np.maximum(q, 0)) / 2
    k = np.argmax(q, axis=-1); a, b, c = m[..., 2, 1] - m[..., 1, 2], m[..., 0, 2] - m[..., 2, 0], m[..., 1, 0] - m[..., 0, 1]
    d, e, f = m[..., 1, 0] + m[..., 0, 1], m[..., 0, 2] + m[..., 2, 0], m[..., 2, 1] + m[..., 1, 2]
    s = lambda x: np.where(x < 0, -1.0, 1.0)
    out = np.empty_like(q)
    alt = [np.stack([q[..., 0], q[..., 1] * s(a), q[..., 2] * s(b), q[..., 3] * s(c)], -1), np.stack([q[..., 0] * s(a), q[..., 1], q[..., 2] * s(d), q[..., 3] * s(e)], -1),
           np.stack([q[..., 0] * s(b), q[..., 1] * s(d), q[..., 2], q[..., 3] * s(f)], -1), np.stack([q[..., 0] * s(c), q[..., 1] * s(e), q[..., 2] * s(f), q[..., 3]], -1)]
    for i in range(4): out[k == i] = alt[i][k == i]
    return out / np.linalg.norm(out, axis=-1, keepdims=True)

def mat(q):
    w, x, y, z = np.moveaxis(np.asarray(q), -1, 0); m = np.empty(w.shape + (3, 3))
    m[..., 0, 0] = 1 - 2 * (y * y + z * z); m[..., 0, 1] = 2 * (x * y - z * w); m[..., 0, 2] = 2 * (x * z + y * w)
    m[..., 1, 0] = 2 * (x * y + z * w); m[..., 1, 1] = 1 - 2 * (x * x + z * z); m[..., 1, 2] = 2 * (y * z - x * w)
    m[..., 2, 0] = 2 * (x * z - y * w); m[..., 2, 1] = 2 * (y * z + x * w); m[..., 2, 2] = 1 - 2 * (x * x + y * y)
    return m

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = FPS; sc.unit_settings.system = 'METRIC'; return sc

def armature(bones, parent, rest):
    """rest: bone -> 4x4 world matrix. Returns the armature object; rest_local offsets come from the edit bones so the pose maths is exact."""
    a = bpy.data.armatures.new('Rig'); o = bpy.data.objects.new('Rig', a); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT')
    for b in bones:
        e = a.edit_bones.new(b); e.length = 0.02; e.matrix = Matrix(rest[b].tolist()); e.length = 0.02
        if parent[b]: e.parent = a.edit_bones[parent[b]]
    bpy.ops.object.mode_set(mode='OBJECT'); return o

def mesh(name, material, co, tris, uv, nor, weights, rig=None):
    me = bpy.data.meshes.new(name); me.from_pydata(co.tolist(), [], tris.tolist())
    l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', uv.reshape(-1))
    me.materials.append(bpy.data.materials.get(material) or bpy.data.materials.new(material))
    me.shade_smooth(); me.normals_split_custom_set(nor.reshape(-1, 3).tolist())
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    if rig:
        groups = {}
        for i, b, w in weights:
            g = groups.get(b) or groups.setdefault(b, o.vertex_groups.new(name=b)); g.add([i], w, 'REPLACE')
        o.parent = rig; m = o.modifiers.new('Rig', 'ARMATURE'); m.object = rig
    return o

def animate(rig, bones, parent, world):
    """world: bone -> (frames, 4, 4). One key per frame, linear: the arrays are already smooth at 60 fps."""
    n = len(next(iter(world.values()))); act = bpy.data.actions.new('Take'); ad = rig.animation_data_create(); ad.action = act
    slot = act.slots.new(id_type='OBJECT', name='Rig'); ad.action_slot = slot; strip = act.layers.new('L').strips.new(type='KEYFRAME'); bag = strip.channelbag(slot, ensure=True)
    times = np.arange(n, dtype=float)
    for b in bones:
        R = np.array(rig.data.bones[b].matrix_local); p = parent[b]
        local = np.linalg.inv(np.array(rig.data.bones[p].matrix_local)) @ R if p else R
        pw = world[p] if p else np.broadcast_to(np.eye(4), world[b].shape)
        basis = np.linalg.inv(local) @ np.linalg.inv(pw) @ world[b]
        q = quat(basis[:, :3, :3]); flip = np.cumprod(np.where((q[1:] * q[:-1]).sum(-1) < 0, -1.0, 1.0)); q[1:] *= flip[:, None]
        rig.pose.bones[b].rotation_mode = 'QUATERNION'
        for path, data in (('location', basis[:, :3, 3]), ('rotation_quaternion', q)):
            for i in range(data.shape[1]):
                fc = bag.fcurves.new(f'pose.bones["{b}"].{path}', index=i); fc.keyframe_points.add(n)
                fc.keyframe_points.foreach_set('co', np.stack([times, data[:, i]], 1).reshape(-1)); fc.keyframe_points.foreach_set('interpolation', np.ones(n, int)); fc.update()
    sc = bpy.context.scene; sc.frame_start = 0; sc.frame_end = n - 1; return n

def fbx(path, objects, anim):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=not anim,
        mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False,
        bake_anim=anim, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=0.0)

def reduce(o, ratio):
    """Fewer triangles, same UVs. Keeps the silhouette: borders of UV islands and hard edges are left alone where possible."""
    if ratio < 0.999:
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(o.data); bm.free(); bpy.context.view_layer.objects.active = o; bpy.ops.mesh.customdata_custom_splitnormals_clear()
        m = o.modifiers.new('D', 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = ratio; m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='D')
        # Big faces decide the shading, so flat sides stay flat.
        o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=0.6); w = o.modifiers.new('N', 'WEIGHTED_NORMAL'); w.keep_sharp = True; w.weight = 80; bpy.ops.object.modifier_apply(modifier='N')
    o.data.calc_loop_triangles()
