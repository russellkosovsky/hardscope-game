"""Blender: builds game bodies from the raw models onto the shared skeleton.
  Blender -b --factory-startup --disable-autoexec -P bodies.py -- <RAW dir> <out dir> [name ...]
For each body: <out>/<name>.hsb (3 LODs, joints, severed limbs) and <out>/<name>_paint.npz (what textures.py needs to paint in 3D)."""
import bpy, sys, os, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig import *; import meshwork as mw, hsb
from body_list import BODIES
from mathutils.bvhtree import BVHTree
from mathutils import Vector
M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)

def mesh_soup(o, bmap, mats_keep=None):
    """Corner data of a Blender mesh in Unity space, wound for Unity. Returns soup, material index per triangle, unmapped groups."""
    me = o.data; me.calc_loop_triangles(); T = len(me.loop_triangles); vi = np.zeros(T * 3, int); li = np.zeros(T * 3, int); mt = np.zeros(T, int)
    me.loop_triangles.foreach_get('vertices', vi); me.loop_triangles.foreach_get('loops', li); me.loop_triangles.foreach_get('material_index', mt)
    co = np.zeros(len(me.vertices) * 3); me.vertices.foreach_get('co', co); cn = np.zeros(len(me.loops) * 3); me.corner_normals.foreach_get('vector', cn); uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv)
    m = np.array(o.matrix_world); co = (co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]) @ M.T; nm = np.linalg.inv(m[:3, :3]).T; cn = norm(cn.reshape(-1, 3) @ nm.T) @ M.T; uv = uv.reshape(-1, 2)
    W = np.zeros((len(co), NB)); gi, miss = {}, set()
    for g in o.vertex_groups:
        t = bmap(g.name)
        if t: gi[g.index] = I[t]
        else: miss.add(g.name)
    for i, v in enumerate(me.vertices):
        for g in v.groups:
            if g.group in gi: W[i, gi[g.group]] += g.weight
    if o.parent_type == 'BONE' and bmap(o.parent_bone): W[:, I[bmap(o.parent_bone)]] = 1
    s = W.sum(1, keepdims=True); W = np.where(s > 0, W / np.maximum(s, 1e-9), 0); f = lambda a: a.reshape(T, 3, *a.shape[1:])[:, ::-1]
    return mw.Soup(f(co[vi]), f(cn[li]), f(uv[li]), f(W[vi])), mt, miss

def lods(soup, targets, mend=False):
    """Decimated copies (corner soups) with normals, uvs and weights carried over from the full mesh. mend: the source has different normals on the two halves of the body, seen as a line down the middle of the face."""
    P = soup.p.reshape(-1, 3); key, first, inv = np.unique((P * 1e5).round().astype(np.int64), axis=0, return_index=True, return_inverse=True); inv = inv.ravel().reshape(-1, 3); n0, w0 = settle(inv.ravel(), norm(soup.n), soup.w) if mend else (soup.n, soup.w); soup = mw.Soup(soup.p, n0, soup.uv, w0, soup.part); ok = (inv[:, 0] != inv[:, 1]) & (inv[:, 1] != inv[:, 2]) & (inv[:, 0] != inv[:, 2]); F = inv[ok]; src = np.where(ok)[0]
    tree = BVHTree.FromPolygons([tuple(x) for x in P[first]], [tuple(int(y) for y in x) for x in F]); used = np.unique(soup.w.reshape(-1, NB).argmax(1)); res = []
    for tgt in targets:
        if tgt >= len(soup): res.append(soup); continue
        me = bpy.data.meshes.new('d'); me.from_pydata([tuple(x) for x in P[first]], [], [tuple(int(y) for y in x) for x in F]); uvl = me.uv_layers.new(); uvl.data.foreach_set('uv', soup.uv[src][:len(me.polygons)].reshape(-1)) if len(me.polygons) == len(src) else None
        o = bpy.data.objects.new('d', me); bpy.context.scene.collection.objects.link(o); mod = o.modifiers.new('d', 'DECIMATE'); mod.ratio = tgt / len(F); mod.use_collapse_triangulate = True
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh(); m.calc_loop_triangles(); T = len(m.loop_triangles); vi = np.zeros(T * 3, int); m.loop_triangles.foreach_get('vertices', vi); li = np.zeros(T * 3, int); m.loop_triangles.foreach_get('loops', li); co = np.zeros(len(m.vertices) * 3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3); uv = np.zeros(len(m.loops) * 2); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
        p = co[vi].reshape(T, 3, 3); cen = p.mean(1, keepdims=True); q = p + (cen - p) * 0.12; n = np.zeros((T, 3, 3)); w = np.zeros((T, 3, NB)); fn = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
        for t in range(T):
            for c in range(3):
                loc, nn, k, d = tree.find_nearest(Vector(q[t, c])); best = (loc, k)
                if np.dot(np.array(nn), fn[t]) < 0:             # wrong side of a thin layer: look for one that faces our way
                    bd = 1e9
                    for l2, n2, k2, d2 in tree.find_nearest_range(Vector(q[t, c]), 0.012):
                        if d2 < bd and np.dot(np.array(n2), fn[t]) > 0: bd, best = d2, (l2, k2)
                k = src[best[1]]; a, b, c_ = soup.p[k]; x = np.array(best[0]); v0, v1, v2 = b - a, c_ - a, x - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01 or 1e-12; g = (d11 * d20 - d01 * d21) / den; h = (d00 * d21 - d01 * d20) / den; bc = np.clip([1 - g - h, g, h], 0, 1); bc /= bc.sum(); n[t, c] = bc @ soup.n[k]; w[t, c] = bc @ soup.w[k]
        n, w = settle(vi, norm(n), w); res.append(mw.Soup(p, n, uv[li].reshape(T, 3, 2), w)); e.to_mesh_clear(); bpy.data.objects.remove(o)
    return res

def settle(vi, n, w, crease=0.70):
    """Corners that meet at one point must move as one, or the skin tears open when the pose bends: they get the same bone weights. Those that face roughly the same way also share a normal, which keeps the surface smooth and the vertex count down."""
    W = np.zeros((vi.max() + 1, NB)); np.add.at(W, vi, w.reshape(-1, NB)); W /= np.maximum(W.sum(1, keepdims=True), 1e-9); f = n.reshape(-1, 3).copy(); order = np.argsort(vi, kind='stable'); cuts = np.flatnonzero(np.diff(vi[order])) + 1
    for g in np.split(order, cuts):
        fans = []
        for c in g:
            for fan in fans:
                if f[c] @ norm(fan[0]) > crease: fan[0] = fan[0] + f[c]; fan[1].append(c); break
            else: fans.append([f[c].copy(), [c]])
        for total, members in fans: f[members] = norm(total)
    return f.reshape(n.shape), W[vi].reshape(w.shape)

def lods_by_part(soup, mats, dense, targets):
    """For bodies built from separate pieces: cloth keeps its triangles, over-modelled hardware (helmet, boots, pouches) pays for it."""
    d = np.isin(mats, list(dense)); A, B = soup.take(d), soup.take(~d); share = [min(len(A), int(t * (1.0 if k == 0 else 0.5))) for k, t in enumerate(targets)]
    return [mw.Soup.join(p) for p in zip(lods(A, share), lods(B, [t - a for t, a in zip(targets, share)]))]

def eye_spots(soup, places, forward=(0, 0, 1)):
    """Where a line from in front (or, for a hound, from the side) meets the face at each eye, and the texture coordinate there. places: [(point on the line, direction to look)]."""
    n = len(soup); tree = BVHTree.FromPolygons([tuple(x) for x in soup.p.reshape(-1, 3)], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(n)]); out = []
    for at, look in places:
        look = norm(look); loc, nn, k, d = tree.ray_cast(Vector(np.asarray(at) - look * 0.5), Vector(look), 1.0)
        if loc is None: print('  no eye found at', at); continue
        a, b, c = soup.p[k]; x = np.array(loc); v0, v1, v2 = b - a, c - a, x - a; d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1; den = d00 * d11 - d01 * d01 or 1e-12; g, h = (d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den; out.append((x - look * 0.004, np.array([1 - g - h, g, h]) @ soup.uv[k]))
    return out

def load(spec, raw):
    bpy.ops.wm.read_factory_settings(use_empty=True); f = os.path.join(raw, spec['file']); (bpy.ops.import_scene.gltf if f.endswith('.glb') else bpy.ops.import_scene.fbx)(filepath=f)
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE']; bmap = spec['bones']; arms = arm[0] if arm else None
    if arms: arms.data.pose_position = 'REST'; bpy.context.view_layer.update()
    skip = spec.get('skip', ()); soups, mats = [], []
    for o in list(bpy.data.objects):
        if o.type != 'MESH' or o.name.startswith('Icosphere') or any(k in o.name for k in spec.get('drop_objects', ())): continue
        if arms and not len(o.vertex_groups): continue                       # weapons and patches laid on top
        s, mt, miss = mesh_soup(o, bmap); names = [m.name if m else '?' for m in o.data.materials]
        for k, n in enumerate(names):
            if n in skip or n not in spec['atlas']: 
                if (mt == k).any() and n not in skip: print('  dropped material', n, int((mt == k).sum()), 'tris')
                continue
            t = s.take(mt == k)
            if len(t): soups.append(t); mats += [n] * len(t)
    s = mw.Soup.join(soups); j = np.zeros((NB, 3)); have = set(); rest = {}
    if arms:
        amw = np.array(arms.matrix_world)
        for b in arms.data.bones:
            t = bmap(b.name)
            if t and t not in have: j[I[t]] = (amw @ np.array(b.matrix_local))[:3, 3] @ M.T; have.add(t)
    return s, np.array(mats), j, have

def atlas_uv(s, mats, spec):
    W, H = spec['size']
    for n, (x, y, w, h) in spec['atlas'].items():
        k = mats == n
        if not k.any(): continue
        uv = s.uv[k]; uv = uv - np.floor(uv.mean(1, keepdims=True)) if spec.get('wrap') else np.clip(uv, 0, 1); s.uv[k] = np.stack([(x + uv[..., 0] * w) / W, 1 - (y + (1 - uv[..., 1]) * h) / H], -1)

def main():
    a = sys.argv[sys.argv.index('--') + 1:]; raw, out, names = a[0], a[1], a[2:] or list(BODIES); os.makedirs(out, exist_ok=True); male = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'male_joints.npy'))
    for name in names:
        spec = BODIES[name]; s, mats, j, have = load(spec, raw)
        if 'edit' in spec: s, mats, j = spec['edit'](s, mats, j)
        if spec.get('fit'): s, j = spec['fit'](s, j, have, male)
        ground = s.p[..., 1].min(); s.p[..., 1] -= ground; j[:, 1] -= ground
        k = male[I['Hips'], 1] / j[I['Hips'], 1]; s.p *= k; j = j * k; size = spec['height'] / (s.p[..., 1].max()) if 'height' in spec else 1.0 / k
        if 'post' in spec: s, j = spec['post'](s, j)
        lost = s.w.sum(-1) < 0.5
        if lost.any(): s.w[lost] = 0; s.w[lost, I[spec.get('orphans', 'Hips')]] = 1; print('  corners without weights', int(lost.sum()))
        atlas_uv(s, mats, spec); k = ~mw.clear(s.uv, spec); s, mats = s.take(k), mats[k]; full = len(s); tg = spec.get('lods', (min(full, 20000), 8000, 3000)); L = lods_by_part(s, mats, spec['dense'], tg) if 'dense' in spec else lods(s, tg, spec.get('mend', False)); arrays = dict(joints=j.astype('f4')); W, H = spec['size']; gibs = {}
        if spec.get('limbs'):
            x, y, z = spec['flesh']; sc = np.array([z / W, z / H]); off = np.array([x / W, 1 - (y + z) / H])
        info = []
        for k, l in enumerate(L):
            near = None
            if spec.get('limbs'):
                l, g = mw.split_limbs(l, j, (0, 0, 1.0), seed=k + 1); cap = l.part >= 8; l.uv[cap] = l.uv[cap] * sc + off; near = mw.near_cut(l.p, None, j) * ~cap[:, None, None]
                if k == 1: gibs = g
            if k == 0 and spec.get('undead'): u = spec['undead']; h = j[I['Head']]; eyes = eye_spots(L[0], [((h[0] + x, h[1] + u.get('eye_y', 0.099), h[2] + 0.1), (0, 0, -1)) for x in u.get('eye_x', (-0.032, 0.032))])
            b = mw.build(l, near); b = mw.add_eyes(b, eyes, I['Head']) if spec.get('undead') else b; info.append(len(b['idx']) // 3)
            for q, v in b.items(): arrays[f'lod{k}.{q}'] = v
            if 'swell' in spec: f = np.zeros(NB); [f.__setitem__(I[n], v) for n, v in spec['swell'].items()]; arrays[f'lod{k}.swell'] = (b['nrm'] * (b['bw'] * f[b['bi']]).sum(1)[:, None]).astype('f4')      # how far each point goes out when it is about to burst
        for p, (gs, o) in gibs.items():
            cap = np.arange(len(gs)) >= len(gs) - gs.cap; gs.uv[cap] = gs.uv[cap] * sc + off; gs.p = gs.p - o; gs.part[:] = 0; b = mw.build(gs, np.stack([np.clip(1 - np.abs(gs.p @ mw.plane(p, j)[1]) / 0.14, 0, 1) * ~cap[:, None], np.zeros(gs.p.shape[:2])], -1))
            for q in ('pos', 'nrm', 'tan', 'uv', 'col', 'idx'): arrays[f'gib{p}.{q}'] = b[q]
            arrays[f'gib{p}.at'] = o.astype('f4')
        hsb.write(f'{out}/{name}.hsb', arrays, name=name, bones=BONES, parents=PARENTS, lods=len(L), limbs=bool(spec.get('limbs')), scale=float(size))
        np.savez_compressed(f'{out}/{name}_paint.npz', p=L[0].p, n=L[0].n, uv=L[0].uv, w=L[0].w.argmax(-1), j=j, mats=mats if len(L[0]) == len(mats) else np.array([]))
        # plain mesh for the pose previews
        k = L[0]; flat = np.arange(len(k) * 3).reshape(-1, 3)[:, ::-1]; np.savez_compressed(f'{out}/{name}_prev.npz', v=k.p.reshape(-1, 3), tri=flat, luv=k.uv[:, ::-1], mat=np.zeros(len(k), int), mats=['atlas'], w=k.w.reshape(-1, NB), j=j)
        print('BODY', name, 'source tris', full, 'lods', info, 'height', round(float(s.p[..., 1].max()), 3), 'gibs', {mw.PARTS[p]: len(g[0]) for p, g in gibs.items()})
main()
