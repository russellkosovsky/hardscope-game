"""Blender: samples every bone of animated FBX/GLB files into .npz (Unity model space), one per action.
  Blender -b --factory-startup --disable-autoexec -P sample_fbx.py -- <outdir> <file> [...]"""
import bpy, sys, os, numpy as np
M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)      # Blender (z up, facing -y) -> Unity (y up, facing +z)
out, files = sys.argv[sys.argv.index('--') + 1], sys.argv[sys.argv.index('--') + 2:]
os.makedirs(out, exist_ok=True)
def mats(objs, arms):
    r = [np.array(o.matrix_world) for o in objs]
    for a in arms: r += [np.array(a.matrix_world @ b.matrix) for b in a.pose.bones]
    return np.array(r)
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if f.lower().endswith('.fbx'): bpy.ops.import_scene.fbx(filepath=f)
    else: bpy.ops.import_scene.gltf(filepath=f)
    sc = bpy.context.scene; fps = sc.render.fps / sc.render.fps_base
    objs = [o for o in bpy.data.objects if o.type == 'EMPTY']; arms = [o for o in bpy.data.objects if o.type == 'ARMATURE']
    names = [o.name for o in objs] + [b.name for a in arms for b in a.pose.bones]
    parents = [o.parent.name if o.parent else '' for o in objs] + [b.parent.name if b.parent else '' for a in arms for b in a.pose.bones]
    rest = np.array([np.array(o.matrix_world) for o in objs] + [np.array(a.matrix_world @ b.matrix_local) for a in arms for b in a.data.bones])
    base = os.path.basename(f).replace('.anim.fbx', '').replace('.max.fbx', '').replace('.fbx', '')
    if base == 'model.glb': base = os.path.basename(os.path.dirname(f))[:8]
    glb = not f.lower().endswith('.fbx')
    takes = [(a.name, a) for a in bpy.data.actions] if glb and arms else [('', None)]
    for tn, act in takes:
        if act is not None:
            a = arms[0]; a.animation_data_create(); a.animation_data.action = act
            if hasattr(act, 'slots') and act.slots: a.animation_data.action_slot = act.slots[0]
            lo, hi = act.frame_range
        else: lo = min(a.frame_range[0] for a in bpy.data.actions); hi = max(a.frame_range[1] for a in bpy.data.actions)
        fr = []
        for i in range(int(round(lo)), int(round(hi)) + 1): sc.frame_set(i); fr.append(mats(objs, arms))
        m = np.array(fr); s = np.linalg.norm(m[..., :3, :3], axis=-2, keepdims=True); rot = M @ (m[..., :3, :3] / s) @ M.T; pos = m[..., :3, 3] @ M.T
        rs = np.linalg.norm(rest[..., :3, :3], axis=-2, keepdims=True)
        n = base + ('@' + tn.replace('/', '_').replace('|', '_') if tn else '')
        np.savez_compressed(f'{out}/{n}.npz', names=names, parents=parents, pos=pos, rot=rot, fps=fps, rest_pos=rest[:, :3, 3] @ M.T, rest_rot=M @ (rest[:, :3, :3] / rs) @ M.T)
        print('SAMPLED', n, m.shape, 'fps', fps)
