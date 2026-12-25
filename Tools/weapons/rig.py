"""Reads a raw first-person GLB into plain arrays: metres, gun pointing down -Y, one world matrix per bone or gun part per frame (30 fps)."""
import os, re
import bpy
import numpy as np
from mathutils import Matrix

import sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); import where; RAW = where.RAW + '/objaverse/'
UNIT = 0.0084091607          # the author's unit in metres: his 32.1 unit forearm is 27 cm

def clean(n): return re.sub(r'_\d+$', '', n)

class Mesh:
    """Triangles in world space at rest. weights: list of (vertex, bone name, weight)."""
    def __init__(s, name, mat, co, tris, uv, nor, weights): s.name, s.mat, s.co, s.tris, s.uv, s.nor, s.weights = name, mat, co, tris, uv, nor, weights

class Rig:
    def __init__(s): s.bones = []; s.parent = {}; s.rest = {}; s.world = {}; s.meshes = []; s.frames = 0; s.gun = []

def _np(m): return np.array(m, dtype=np.float64)
def _unscaled(m, k):
    m = _np(m); m[:3, :3] /= np.linalg.norm(m[:3, 0]); m[:3, 3] *= k; return m

def _mesh(o, world, k, weights):
    me = o.data; me.calc_loop_triangles(); n = len(me.vertices)
    co = np.empty(n * 3); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3); M = _np(world)
    co = (co @ M[:3, :3].T + M[:3, 3]) * k
    tl = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get('loops', tl)
    lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv)
    uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv)
    nor = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get('vector', nor); nor = nor.reshape(-1, 3) @ np.linalg.inv(M[:3, :3])
    nor /= np.linalg.norm(nor, axis=1, keepdims=True) + 1e-12
    return co, lv[tl].reshape(-1, 3), uv.reshape(-1, 2)[tl].reshape(-1, 3, 2), nor[tl].reshape(-1, 3, 3)

def load(uid, still=False):
    """still: only the first frame."""
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30
    bpy.ops.import_scene.gltf(filepath=RAW + uid + '/model.glb'); sc.frame_set(0)
    r = Rig(); arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')]
    skins = [o for o in meshes if o.find_armature()]; parts = [o for o in meshes if o not in skins]
    nodes = []                                   # gun parts: the animated empties above the rigid meshes, parents first
    for o in parts:
        chain = []; p = o.parent
        while p and p.type == 'EMPTY' and p.name not in ('RootNode', 'Null') and not re.match(r'Object_|Sketchfab|.*\.fbx', p.name): chain.append(p); p = p.parent
        nodes += [c for c in reversed(chain) if c not in nodes]
    k = UNIT / nodes[0].matrix_world.to_scale().x if nodes else UNIT / arm.matrix_world.to_scale().x
    r.k = k
    names = {}
    if arm:
        used = {g.name for o in skins for g in o.vertex_groups}
        for b in arm.data.bones:
            n = clean(b.name)
            if n in names.values(): n = b.name
            names[b.name] = n; r.bones.append(n); r.parent[n] = names[b.parent.name] if b.parent else None
            r.rest[n] = _unscaled(arm.matrix_world @ b.matrix_local, k)
    for e in nodes:
        n = 'gun_' + e.name.split('.')[0]; names[e.name] = n; r.gun.append(n); r.bones.append(n); r.parent[n] = names.get(e.parent.name) if e.parent in nodes else None
        r.rest[n] = _unscaled(e.matrix_world, k)
    act = bpy.data.actions[0] if bpy.data.actions else None; r.frames = int(round(act.frame_range[1])) if act and not still else 0
    for n in r.bones: r.world[n] = np.empty((r.frames + 1, 4, 4))
    for f in range(r.frames + 1):
        sc.frame_set(f)
        if arm:
            for pb in arm.pose.bones: r.world[names[pb.name]][f] = _unscaled(arm.matrix_world @ pb.matrix, k)
        for e in nodes: r.world[names[e.name]][f] = _unscaled(e.matrix_world, k)
    sc.frame_set(0)
    for o in skins:
        co, tris, uv, nor = _mesh(o, o.matrix_world, k, None); idx = {g.index: names[g.name] for g in o.vertex_groups if g.name in names}
        w = [(v.index, idx[g.group], g.weight) for v in o.data.vertices for g in v.groups if g.weight > 0.001 and g.group in idx]
        r.meshes.append(Mesh('arms', o.data.materials[0].name, co, tris, uv, nor, w))
    for o in parts:
        co, tris, uv, nor = _mesh(o, o.matrix_world, k, None); b = names[o.parent.name]
        r.meshes.append(Mesh(b, o.data.materials[0].name, co, tris, uv, nor, [(i, b, 1.0) for i in range(len(co))]))
    return r
