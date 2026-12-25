"""Small Blender mesh builder: quads with explicit UVs, boxes, pipes and beams with metre UVs, LOD export. Z is up here; exported Y up for Unity."""
import bpy, math
from mathutils import Matrix, Vector

class Mesh:
    def __init__(s): s.v, s.f, s.uv, s.m, s.sm, s.mats, s.g = [], [], [], [], [], [], []; s.light = None  # light: a second UV per corner, for the lightmap
    def mat(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def quad(s, pts, uvs, m, smooth=False, g=1.0):
        s.g += [g] * len(pts); i = len(s.v); s.v += [tuple(p) for p in pts]; s.f.append(tuple(range(i, i + len(pts)))); s.uv += [tuple(u) for u in uvs]; s.m.append(s.mat(m)); s.sm.append(smooth)
    def add(s, o, M=Matrix.Identity(4)):
        s.g += o.g; i = len(s.v); flip = M.determinant() < 0; s.v += [tuple(M @ Vector(p)) for p in o.v]; k = 0
        for f, m, sm in zip(o.f, o.m, o.sm):
            n = len(f); uv = o.uv[k:k + n]; k += n; g = tuple(a + i for a in f)
            if flip: g = g[::-1]; uv = uv[::-1]
            s.f.append(g); s.uv += uv; s.m.append(s.mat(o.mats[m])); s.sm.append(sm)
    # ---- metre-mapped solids
    def box(s, c, size, m, bevel=0.008, M=None, segs=1, skip=()):
        """Box by centre and size with bevelled edges; UV = metres, along the longest axis so grain and streaks follow the beam. skip: faces to leave out, as (axis, side)."""
        c = Vector(c); h = Vector(size) / 2; b = min(bevel, min(h) * 0.5); R = M or Matrix.Identity(4); ax = [Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))]
        def P(l): return R @ (c + l)
        def U(l, a, off=0):
            q = c + l; u, v = [(q.y, q.z), (q.x, q.z), (q.x, q.y)][a]; return (u + off, v)
        for a in range(3):
            for sg in (-1, 1):
                if (a, sg) in skip: continue
                n = ax[a] * sg; u, v = ax[(a + 1) % 3], ax[(a + 2) % 3]; hu, hv = h[(a + 1) % 3] - b, h[(a + 2) % 3] - b; o = n * h[a]
                q = [o - u * hu - v * hv, o + u * hu - v * hv, o + u * hu + v * hv, o - u * hu + v * hv]
                if sg < 0: q = q[::-1]
                s.quad([P(x) for x in q], [U(x, a) for x in q], m)
        if b <= 0.0005: return
        for a in range(3):
            for s1 in (-1, 1):
                for s2 in (-1, 1):
                    i, j = (a + 1) % 3, (a + 2) % 3; n1, n2 = ax[i] * s1, ax[j] * s2; l = ax[a] * (h[a] - b); e1 = n1 * h[i] + n2 * (h[j] - b); e2 = n1 * (h[i] - b) + n2 * h[j]; q = [e1 - l, e1 + l, e2 + l, e2 - l]
                    if (q[1] - q[0]).cross(q[2] - q[0]).dot(n1 + n2) < 0: q = q[::-1]
                    s.quad([P(x) for x in q], [U(x, i) for x in q], m, True, 0.12)
        for x in (-1, 1):
            for y in (-1, 1):
                for z in (-1, 1):
                    q = [Vector((x * h.x, y * (h.y - b), z * (h.z - b))), Vector((x * (h.x - b), y * h.y, z * (h.z - b))), Vector((x * (h.x - b), y * (h.y - b), z * h.z))]
                    if (q[1] - q[0]).cross(q[2] - q[0]).dot(Vector((x, y, z))) < 0: q = q[::-1]
                    s.quad([P(t) for t in q], [U(t, 0) for t in q], m, True, 0.0)
    def beam(s, a, b, w, h, m, bevel=0.008, up=(0, 0, 1), kind='box', t=0.012):
        """Beam from a to b. w across, h along 'up'. kind: box, I, C, L."""
        a, b = Vector(a), Vector(b); d = b - a; L = d.length; x = d.normalized(); u = Vector(up)
        if abs(x.dot(u)) > 0.98: u = Vector((0, 1, 0)) if abs(x.y) < 0.9 else Vector((1, 0, 0))
        y = u.cross(x).normalized(); z = x.cross(y); M = Matrix.Translation((a + b) / 2) @ Matrix((x, y, z)).transposed().to_4x4(); g = Mesh()
        if kind == 'box': g.box((0, 0, 0), (L, w, h), m, bevel)
        elif kind == 'I': g.box((0, 0, h / 2 - t / 2), (L, w, t), m, bevel * .4); g.box((0, 0, -h / 2 + t / 2), (L, w, t), m, bevel * .4); g.box((0, 0, 0), (L, t, h - 2 * t), m, 0)
        elif kind == 'C': g.box((0, 0, h / 2 - t / 2), (L, w, t), m, bevel * .4); g.box((0, 0, -h / 2 + t / 2), (L, w, t), m, bevel * .4); g.box((0, w / 2 - t / 2, 0), (L, t, h - 2 * t), m, 0)
        elif kind == 'L': g.box((0, 0, -h / 2 + t / 2), (L, w, t), m, 0); g.box((0, w / 2 - t / 2, t / 2), (L, t, h - t), m, 0)
        s.add(g, M)
    def tube(s, pts, r, m, sides=8, caps=True, uvscale=1.0, closed=False):
        pts = [Vector(p) for p in pts]; n = len(pts); up = None; rings = []; al = 0
        for i, p in enumerate(pts):
            t = Vector((0, 0, 0))
            if i > 0 or closed: t += (p - pts[i - 1]).normalized()
            if i < n - 1 or closed: t += (pts[(i + 1) % n] - p).normalized()
            t.normalize()
            if up is None: up = Vector((0, 1, 0)) if abs(t.z) > 0.9 else Vector((0, 0, 1))
            x = up.cross(t).normalized(); up = t.cross(x).normalized(); al += (p - pts[i - 1]).length if i else 0
            rr = r[i] if isinstance(r, (list, tuple)) else r; rings.append(([p + (x * math.cos(2 * math.pi * k / sides) + up * math.sin(2 * math.pi * k / sides)) * rr for k in range(sides)], al, rr))
        for i in range(n - (0 if closed else 1)):
            A, la, ra = rings[i]; B, lb, rb = rings[(i + 1) % n]
            if closed and i == n - 1: lb = la + (pts[0] - pts[-1]).length
            for k in range(sides):
                j = (k + 1) % sides; w = 2 * math.pi * max(ra, rb) / sides; s.quad([A[k], A[j], B[j], B[k]], [(k * w * uvscale, la * uvscale), ((k + 1) * w * uvscale, la * uvscale), ((k + 1) * w * uvscale, lb * uvscale), (k * w * uvscale, lb * uvscale)], m, True)
        if caps and not closed:
            for (R, _, rr), rev in ((rings[0], True), (rings[-1], False)):
                q = R[::-1] if rev else R; s.quad(q, [(math.cos(2 * math.pi * k / sides) * rr, math.sin(2 * math.pi * k / sides) * rr) for k in range(sides)], m)
    def cyl(s, a, b, r, m, sides=16, r2=None): s.tube([a, b], [r, r2 or r], m, sides)
    def tris(s): return sum(len(f) - 2 for f in s.f)
    def object(s, name, weld=0.0004, sharp=40, weighted=True):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); uv = me.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', [c for u in s.uv for c in u])
        if s.light is not None: me.uv_layers.new(name='Light').data.foreach_set('uv', [float(c) for u in s.light for c in u])
        ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); ca.data.foreach_set('color', [c for g in s.g for c in (1.0, g, 1.0, 1.0)])
        for n in s.mats: me.materials.append(bpy.data.materials.get(n) or bpy.data.materials.new(n))
        me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', [True] * len(s.f)); me.validate(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld); bm.to_mesh(me); bm.free()
        me.set_sharp_from_angle(angle=math.radians(sharp))
        if weighted: md = o.modifiers.new('wn', 'WEIGHTED_NORMAL'); md.keep_sharp = True
        return o

def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def export(objs, path):
    import os; os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False, colors_type='LINEAR')
    print('@@ wrote', path, [(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons)) for o in objs])
