"""Outpost's own hardware: T-walls, wire, towers, carport, container, revetments, bunker fittings, furniture.  Blender -b --factory-startup -P parts.py -- out_dir [name-regex]
One .fbx per piece. Materials are named after the game's surfaces (M_PlanksOld, M_MetalGreen...) and UVs are metres. Blender -Y = Unity +Z."""
import bpy, bmesh, math, os, random, re, sys
from mathutils import Matrix, Vector, Quaternion, noise
A = sys.argv[sys.argv.index('--') + 1:]; out = A[0]; only = A[1] if len(A) > 1 else '.'; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; R = random.Random(1)
def mat(n): return bpy.data.materials.get('M_' + n) or bpy.data.materials.new('M_' + n)
class Mesh:
    """Collects faces with metre UVs; one material slot per name."""
    def __init__(s): s.v, s.f, s.uv, s.m, s.names, s.smooth = [], [], [], [], [], []
    def face(s, pts, m, uv=None, smooth=False):
        if m not in s.names: s.names.append(m)
        b = len(s.v); s.v += [tuple(p) for p in pts]; s.f.append(tuple(range(b, b + len(pts)))); s.m.append(s.names.index(m)); s.smooth.append(smooth)
        if uv is None:
            n = (Vector(pts[1]) - Vector(pts[0])).cross(Vector(pts[2]) - Vector(pts[0])); a = max(range(3), key=lambda i: abs(n[i])); o = s.off; uv = [((p[1], p[2]), (p[0], p[2]), (p[0], p[1]))[a] for p in pts]; uv = [(u + o[0], w + o[1]) for u, w in uv]
        s.uv += uv
    off = (0, 0)
    def box(s, c, size, m, rot=None, ch=.008, along=None):
        """Chamfered box. along = axis the wood grain follows (0,1,2): UV v runs along it, u gets a random slice, so no two boards match."""
        h = [x / 2 for x in size]; ch = min(ch, min(h) * .5); q = rot or Matrix(); c = Vector(c); q = q.to_3x3() if hasattr(q, 'to_3x3') else q; ou, ov = R.uniform(0, 7), R.uniform(0, 7)
        P = lambda l: c + q @ Vector(l)
        def put(ls, ax):
            if along is None: uv = [((l[1], l[2]), (l[0], l[2]), (l[0], l[1]))[ax] for l in ls]
            else: k = along if along != ax else (ax + 1) % 3; o2 = 3 - ax - k; uv = [(l[o2], l[k]) for l in ls]
            pts = [P(l) for l in ls]; n = (pts[1] - pts[0]).cross(pts[2] - pts[0]); mid = sum(pts, Vector()) / len(pts) - c; uv = [(u + ou, w + ov) for u, w in uv]
            if n.dot(mid) < 0: pts.reverse(); uv.reverse()
            s.face(pts, m, uv)
        for a in range(3):
            b, d = (a + 1) % 3, (a + 2) % 3
            for sg in (-1, 1):
                l = []
                for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)): t = [0, 0, 0]; t[a] = sg * h[a]; t[b] = x * (h[b] - ch); t[d] = y * (h[d] - ch); l.append(t)
                put(l, a)
                if ch > 0:
                    for s2 in (-1, 1):  # edges between faces a and b
                        t = []
                        for (ka, kb, kd) in ((1, 0, -1), (1, 0, 1), (0, 1, 1), (0, 1, -1)): e = [0, 0, 0]; e[a] = sg * (h[a] - ch * (1 - ka)); e[b] = s2 * (h[b] - ch * (1 - kb)); e[d] = kd * (h[d] - ch); t.append(e)
                        put(t, a)
        return s
    def tube(s, pts, r, m, sides=8, cap=True):
        pts = [Vector(p) for p in pts]; rings = []; up = None; L = 0
        for i, p in enumerate(pts):
            t = ((pts[i] - pts[i - 1]).normalized() if i else Vector()) + ((pts[i + 1] - pts[i]).normalized() if i < len(pts) - 1 else Vector()); t.normalize()
            if up is None: up = Vector((0, 1, 0)) if abs(t.z) > .9 else Vector((0, 0, 1))
            x = up.cross(t).normalized(); up = t.cross(x).normalized(); L += (pts[i] - pts[i - 1]).length if i else 0; rr = r[i] if isinstance(r, (list, tuple)) else r
            rings.append(([p + (x * math.cos(a) + up * math.sin(a)) * rr for a in [k * 2 * math.pi / sides for k in range(sides + 1)]], L, rr))
        for (a, la, ra), (b, lb, rb) in zip(rings, rings[1:]):
            for k in range(sides): u0, u1 = k * 2 * math.pi * ra / sides, (k + 1) * 2 * math.pi * ra / sides; s.face([a[k], a[k + 1], b[k + 1], b[k]], m, [(u0, la), (u1, la), (u1, lb), (u0, lb)], True)
        if cap:
            for ring, sg in ((rings[0][0], -1), (rings[-1][0], 1)): s.face(ring[:-1] if sg > 0 else ring[:-1][::-1], m)
        return s
    def sheet(s, o, u, v, w, l, m='CorrugatedIron', bow=.0, amp=.009, seg=2, rows=3):
        """Corrugated sheet: o corner, u across the ribs, v along them."""
        u, v = Vector(u).normalized(), Vector(v).normalized(); n = u.cross(v); o = Vector(o); waves = max(2, round(w * 18)); cols = waves * seg; ou = R.randrange(18) / 18; ov = R.uniform(0, 3); jag = [R.uniform(-.004, .004) for _ in range(cols + 1)]
        def P(i, j): x = i / cols * w; y = j / rows * l; return o + u * x + v * (y + (jag[i] if j in (0, rows) else 0)) + n * (amp * (1 if i % 2 else -1) + bow * math.sin(math.pi * j / rows) + bow * .6 * math.sin(math.pi * i / cols))
        for j in range(rows):
            for i in range(cols): s.face([P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)], m, [((i + a) / cols * waves / 18 + ou, (j + b) / rows * l + ov) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))], True)
        return s
    def ibeam(s, a, b, h, w, m, up=(0, 0, 1)):
        a, b = Vector(a), Vector(b); d = b - a; L = d.length; z = d.normalized(); y = Vector(up); x = y.cross(z).normalized(); y = z.cross(x); q = Matrix((x, y, z)).transposed(); c = (a + b) / 2; t = .012
        s.box(c + y * (h / 2 - t / 2), (w, t, L), m, q, .002, 2); s.box(c - y * (h / 2 - t / 2), (w, t, L), m, q, .002, 2); s.box(c, (t, h - 2 * t, L), m, q, 0, 2); return s
    def emit(s, name):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); l = me.uv_layers.new(name='UVMap'); [setattr(l.data[i], 'uv', t) for i, t in enumerate(s.uv)]
        for n in s.names: me.materials.append(mat(n))
        me.polygons.foreach_set('material_index', s.m); me.polygons.foreach_set('use_smooth', s.smooth); o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bm.to_mesh(me); bm.free(); return o
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def export(name, *obs, mirror=False):
    for o in list(bpy.context.selected_objects): o.select_set(False)
    if mirror:
        for o in obs: o.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); o.data.flip_normals()
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
    print('@@', name, [(o.name, tris(o), [round(x, 2) for x in o.dimensions]) for o in obs])
rx = lambda a: Matrix.Rotation(math.radians(a), 3, 'X'); ry = lambda a: Matrix.Rotation(math.radians(a), 3, 'Y'); rz = lambda a: Matrix.Rotation(math.radians(a), 3, 'Z')
piece = {}
def P(f): piece[f.__name__] = f; return f

@P
def TWall():
    for k in 'ABC':
        prof = [(-.60, 0), (-.60, .16), (-.54, .22), (-.19, .36), (-.15, .52), (-.105, 3.52), (-.075, 3.56), (.075, 3.56), (.105, 3.52), (.15, .52), (.19, .36), (.54, .22), (.60, .16), (.60, 0)]; bm = bmesh.new(); xs = [-.745, -.725, -.5, -.25, 0, .25, .5, .725, .745]; rings = []
        for x in xs: k2 = 1 - (.02 if abs(x) > .74 else 0); rings.append([bm.verts.new((x, y * k2, z * (1 if z < 1 else k2 + .0) if z else 0)) for y, z in prof])
        for a, b in zip(rings, rings[1:]):
            for i in range(len(prof) - 1): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
        bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .8], cuts=9); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); rr = random.Random(k)
        for v in bm.verts:
            p = v.co; edge = (abs(p.x) > .73) + (p.z > 3.5); h = noise.noise(Vector((p.x * 3 + ord(k), p.y * 3, p.z * 2.2)))
            if edge and h > .22: p.x *= 1 - (h - .2) * .16; p.z -= (h - .2) * (.25 if p.z > 3.5 else 0)
        bm.normal_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('TWall_' + k); uv = bm.loops.layers.uv.new('UVMap'); o1 = rr.uniform(0, 5)
        for f in bm.faces:
            f.smooth = True; a = max(range(3), key=lambda i: abs(f.normal[i]))
            for l in f.loops: c = l.vert.co; l[uv].uv = [(c.y, c.z + o1), (c.x, c.z + o1), (c.x, c.y)][a]
        bm.to_mesh(me); bm.free(); me.materials.append(mat('ConcreteCast')); me.set_sharp_from_angle(angle=math.radians(35)); o = bpy.data.objects.new('TWall_' + k, me); S.collection.objects.link(o)
        m = Mesh()
        for x in (-.42, .42): m.tube([(x, 0, 3.52), (x - .05, 0, 3.62), (x, 0, 3.68), (x + .05, 0, 3.62), (x, 0, 3.52)], .011, 'MetalRusty', 6)
        for x in (-.42, .42): m.box((x, -.151, .62), (.16, .012, .16), 'MetalRusty')
        h = m.emit('hook'); export('TWall_' + k, o, h)

@P
def RazorWire():
    L = 4.24
    for nm, rad, sag, sd in (('RazorWire_A', .43, .05, 1), ('RazorWire_B', .40, .12, 2)):
        def coil(seg, sides, barbs):
          m = Mesh(); q = random.Random(sd)
          for h in (0, 1):
            n = 15; pts = []
            for i in range(n * seg + 1):
                t = i / (n * seg); a = i / seg * 2 * math.pi * (1 if h else -1) + h * math.pi; w = .03 * noise.noise(Vector((t * 9, h, sd))); r = rad + w; pts.append(Vector((-L / 2 + t * L + .02 * math.sin(a * 3), r * math.cos(a), rad + .02 + r * math.sin(a) - sag * math.sin(math.pi * (t * 2 % 1)))))
            m.tube(pts, .0045, 'RazorSteel', sides, False)
            for i in range(0, len(pts) - 1 if barbs else 0):
                p = pts[i]; d = (pts[i + 1] - p).normalized(); c = Vector((p.x, 0, rad)); r = (p - c).normalized(); s = d.cross(r); k = q.uniform(.8, 1.2); m.face([p - d * .026 * k, p + s * .017 * k, p + d * .026 * k, p - s * .017 * k], 'RazorSteel')
          for z in (.05, 2 * rad): m.tube([(-L / 2, 0, z), (0, 0, z - .03), (L / 2, 0, z)], .003, 'RazorSteel', 3, False)
          return m
        export(nm, coil(20, 3, True).emit(nm + '_LOD0'), coil(9, 2, False).emit(nm + '_LOD1'))

@P
def Revetment():
    for k in 'ABC':
        m = Mesh(); W = 2.0; H = 1.75; R.seed(k)
        for i in range(2): m.sheet((-W / 2 + i * .98, .02 + i * .012, -.12), (1, 0, 0), (0, R.uniform(-.02, .02), 1), 1.04, H + R.uniform(-.12, .06), 'CorrugatedIron', R.uniform(-.03, .03), rows=4)
        for x in (-.9, R.uniform(-.1, .15), .92): m.box((x, -.07, .78 + R.uniform(0, .1)), (.09, .09, 1.95), 'PlanksOld', rx(R.uniform(-3, 1)) @ ry(R.uniform(-2.5, 2.5)), .01, 2)
        m.box((0, -.125, 1.32 + R.uniform(-.06, .06)), (2.04, .035, .16), 'PlanksOld', ry(R.uniform(-1.5, 1.5)), .006, 0)
        if k != 'B': m.box((R.uniform(-.2, .2), -.125, .55), (1.9, .035, .15), 'PlanksOld', ry(R.uniform(-3, 3)), .006, 0)
        export('Revetment_' + k, m.emit('Revetment_' + k))

@P
def Duckboard():
    m = Mesh()
    for y in (-.32, 0, .32): m.box((0, y, .04), (2.3, .05, .07), 'PlanksOld', None, .005, 0)
    for i in range(16): m.box((-1.08 + i * .144 + R.uniform(-.01, .01), R.uniform(-.02, .02), .09), (.1, .86, .024), 'PlanksOld', rz(R.uniform(-2, 2)), .004, 1)
    export('Duckboard', m.emit('Duckboard'))

def tower(m):
    D = 5.0; x0, x1, z = -1.5, 2.7, 1.8  # local frame of BuildOutpost.Towers: here y is minus its z
    Y = lambda v: -v; W = 'PlanksOld'; ST = 'MetalGreen'; cols = [(x, y) for x in (x0 + .1, x1 - .1) for y in (-z + .1, z - .1)]
    for x, y in cols: m.box((x, Y(y), (D + 2.45) / 2 - .1), (.16, .16, D + 2.75), W, None, .012, 2)
    def brace(a, b, w=.10): a, b = Vector(a), Vector(b); d = b - a; q = d.to_track_quat('Z', 'Y').to_matrix(); m.box((a + b) / 2, (.045, w, d.length), W, q, .005, 2)
    e = .11
    for lo, hi in ((1.45, 3.1), (3.1, 4.72)):
        for y in (-z + .1, z - .1): o = e * (1 if y < 0 else -1); brace((x0 + .1, Y(y) + o, lo), (x1 - .1, Y(y) + o, hi)); brace((x1 - .1, Y(y) + o * 1.45, lo), (x0 + .1, Y(y) + o * 1.45, hi))
        for x in (x0 + .1, x1 - .1): o = e * (-1 if x < 0 else 1); brace((x + o, -z + .1, lo), (x + o, z - .1, hi)); brace((x + o * 1.45, z - .1, lo), (x + o * 1.45, -z + .1, hi))
    for h in (3.1, D - .22):
        for y in (-z + .1, z - .1): m.box(((x0 + x1) / 2, Y(y) + .10 * (-1 if y > 0 else 1), h), (x1 - x0, .05, .2), W, None, .006, 0)
        for x in (x0 + .1, x1 - .1): m.box((x + .10 * (1 if x > 0 else -1), 0, h), (.05, 2 * z, .2), W, None, .006, 1)
    for i in range(9): m.box((x0 + .25 + i * .47, 0, D - .10), (.06, 2 * z - .1, .12), W, None, .004, 1)
    n = 24
    for i in range(n): m.box(((x0 + x1) / 2 + R.uniform(-.015, .015), -z + (i + .5) * 2 * z / n, D - .02 + R.uniform(-.004, .004)), (x1 - x0 + R.uniform(0, .05), 2 * z / n - .012, .036), W, None, .004, 0)
    # landings and stairs
    for i in range(9): m.box((x1 - .7, 1.84 + (i + .5) * .155, D - .02), (1.42, .143, .036), W, None, .004, 0)
    for i in range(19): m.box((-2.6, 1.86 + (i + .5) * .153, 2.48), (1.4, .143, .036), W, None, .004, 0)
    for x in (-3.22, -1.98): m.box((x, 3.3, 2.38), (.06, 2.9, .16), W, None, .005, 1)
    for x, y in ((-3.22, 1.95), (-3.22, 4.68), (-1.98, 4.68), (2.62, 3.2)): h = 2.4 if x < 0 else D; m.box((x, y, h / 2 - .1), (.12, .12, h + .1), W, None, .008, 2)
    def flight(xa, za, xb, zb, y):
        L = math.hypot(xb - xa, zb - za); a = math.degrees(math.atan2(zb - za, xb - xa)); st = 12
        for yy in (y - .66, y + .66): m.box(((xa + xb) / 2, yy, (za + zb) / 2 - .13), (L + .15, .05, .24), W, ry(-a), .006, 0)
        for i in range(st): t = (i + 1) / st; m.box((xa + (xb - xa) * (t - .5 / st), y, za + (zb - za) * t - .02), (.27, 1.28, .036), W, None, .004, 1)
        for yy in (y - .66, y + .66):
            q = lambda t, h: (xa + (xb - xa) * t, yy, za + (zb - za) * t + h)
            for t in (.06, .5, .94): brace(q(t, -.1), q(t, .95), .07)
            brace(q(-.02, .95), q(1.02, .95), .09); brace(q(.0, .5), q(1.0, .5), .07)
    flight(1.3, 0, -1.9, 2.5, 4.05); flight(-1.9, 2.5, 1.3, 5.0, 2.55)
    def rail(a, b, h):
        a, b = Vector(a), Vector(b); n = max(1, round((b - a).length / 1.3))
        for i in range(n + 1): p = a.lerp(b, i / n); m.box(p + Vector((0, 0, h / 2)), (.07, .07, h), W, None, .005, 2)
        for q in (h, h * .55): brace(a + Vector((0, 0, q)), b + Vector((0, 0, q)), .09)
    rail((-3.25, 1.9, 2.5), (-3.25, 4.72, 2.5), .95); rail((-3.2, 4.74, 2.5), (-2.0, 4.74, 2.5), .95); rail((2.66, 1.9, D), (2.66, 3.24, D), .95); rail((x0 + .05, -z + .3, D), (x0 + .05, z - .3, D), .95); rail((x0 + .2, z - .05, D), (1.2, z - .05, D), .95)
    # parapet facing out: corrugated sheets behind the sandbags
    for i in range(5): m.sheet((x0 + .02 + i * .83, -z - .03 - (i % 2) * .012, D - .25), (1, 0, 0), (0, 0, 1), .9, 1.12 + R.uniform(-.03, .03), rows=2)
    for i in range(4): m.sheet((x1 + .03 + (i % 2) * .012, -z + i * .88, D - .25), (0, 1, 0), (0, 0, 1), .93, 1.12 + R.uniform(-.03, .03), rows=2)
    # roof
    for x in (x0 + .1, x1 - .1): m.box((x, 0, D + 2.52), (.07, 4.5, .15), W, rx(-3), .006, 1)
    for y in (-1.9, -.65, .65, 1.9): m.box((.6, y, D + 2.62 - y * -.052), (4.9, .05, .08), W, None, .005, 0)
    for i in range(6): m.sheet((x0 - .42 + i * .84, -2.3, D + 2.56 + (i % 2) * .012), (1, 0, 0), (0, 1, .052), .93, 4.6, bow=R.uniform(-.01, .015), rows=4)
    return m
@P
def Tower():
    R.seed(4); a = tower(Mesh()).emit('Tower'); export('Tower', a); R.seed(9); b = tower(Mesh()).emit('TowerMirror'); export('TowerMirror', b, mirror=True)

@P
def Carport():
    m = Mesh(); X0, X1, Y0, Y1 = -7.0, 7.0, -4.0, 4.0; G = 'MetalGreen'; H = 3.55; R.seed(3)  # centre of the bay; Unity z = -y
    top = lambda y: H - .025 * (y + 4)  # falls to the back
    for i in range(4):
        x = X0 + i * 14 / 3
        for y in (Y0, Y1): m.ibeam((x, y, -.05), (x, y, top(y) - .30), .18, .14, G, (1, 0, 0)); m.box((x, y, .02), (.34, .34, .03), 'MetalRusty', None, .004); [m.tube([(x + a, y + b, .03), (x + a, y + b, .075)], .012, 'MetalRusty', 6) for a in (-.12, .12) for b in (-.12, .12)]
        a, b = Vector((x, Y0 - .3, top(Y0) - .08)), Vector((x, Y1 + .3, top(Y1) - .08)); c, d = a - Vector((0, 0, .42)), b - Vector((0, 0, .42)); m.box((a + b) / 2, (.09, (b - a).length, .07), G, rx(-1.43), .004, 1); m.box((c + d) / 2, (.09, (b - a).length, .07), G, rx(-1.43), .004, 1); n = 9
        for k in range(n): p, q = a.lerp(b, k / n), c.lerp(d, (k + .5) / n); r = a.lerp(b, (k + 1) / n); m.tube([p, q], .018, G, 6, False); m.tube([q, r], .018, G, 6, False)
    for k in range(7): y = Y0 - .25 + k * 8.5 / 6; m.box((0, y, top(y) - .01), (14.7, .06, .10), G, None, .004, 0)
    for r in range(4):
        for i in range(17):
            if (r, i) in ((1, 12), (3, 4)): continue  # two sheets are gone
            y = Y0 - .4 + r * 2.14; m.sheet((-7.4 + i * .875, y, top(y) + .055 + (i % 2) * .012 + (3 - r) * .010), (1, 0, 0), (R.uniform(-.004, .004), 1, -.025 + R.uniform(-.003, .003)), .95, 2.32, bow=R.uniform(-.008, .012), rows=3)
    for i in range(3): x = X0 + i * 14 / 3; m.tube([(x + .1, Y1 + .02, .3), (x + 14 / 3 - .1, Y1 + .02, top(Y1) - .8)], .02, G, 6, False); m.tube([(x + 14 / 3 - .1, Y1 + .05, .3), (x + .1, Y1 + .05, top(Y1) - .8)], .02, G, 6, False)
    m.tube([(-7.3, Y1 + .46, top(Y1) - .02), (7.3, Y1 + .46, top(Y1) - .06)], .06, G, 8); m.tube([(7.05, Y1 + .46, top(Y1) - .08), (7.05, Y1 + .30, top(Y1) - .35), (7.05, Y1 + .14, 2.2), (7.05, Y1 + .14, .15)], .045, G, 8)
    export('Carport', m.emit('Carport'))

@P
def ContainerOpen():
    for nm, col in (('ContainerOpen_Tan', 'PaintTan'), ('ContainerOpen_Green', 'MetalGreen')):
        m = Mesh(); L, W, H = 6.06, 2.44, 2.59; R.seed(nm)
        def wall(o, u, v, w, h, n):
            """Trapezoid ribs, 28 cm pitch"""
            u, v, n, o = Vector(u), Vector(v), Vector(n), Vector(o); k = round(w / .28); p = w / k; xs = []
            for i in range(k): xs += [(i * p, 0), (i * p + p * .22, 0), (i * p + p * .36, 1), (i * p + p * .72, 1), (i * p + p * .86, 0)]
            xs.append((w, 0)); xs = [(x, d * .036) for x, d in xs]
            for (a, da), (b, db) in zip(xs, xs[1:]): m.face([o + u * a + n * da, o + u * b + n * db, o + u * b + n * db + v * h, o + u * a + n * da + v * h], col, [(a, 0), (b, 0), (b, h), (a, h)])
            for (a, da), (b, db) in zip(xs, xs[1:]): m.face([o + u * a + n * (da - .003) + v * h, o + u * b + n * (db - .003) + v * h, o + u * b + n * (db - .003), o + u * a + n * (da - .003)], col, [(a, h), (b, h), (b, 0), (a, 0)])
        wall((-L / 2 + .1, -W / 2 + .045, .16), (1, 0, 0), (0, 0, 1), L - .2, H - .28, (0, -1, 0)); wall((L / 2 - .1, W / 2 - .045, .16), (-1, 0, 0), (0, 0, 1), L - .2, H - .28, (0, 1, 0)); wall((-L / 2 + .05, -W / 2 + .06, H - .045), (1, 0, 0), (0, 1, 0), L - .1, W - .12, (0, 0, 1))
        for x in (-1, 1):
            for y in (-1, 1): m.box((x * (L / 2 - .08), y * (W / 2 - .08), H / 2), (.154, .154, H - .006), col, None, .012); [m.box((x * (L / 2 - .09), y * (W / 2 - .085), z), (.18, .17, .12), 'MetalRusty', None, .012) for z in (.06, H - .06)]
            m.box((x * (L / 2 - .06), 0, H - .07), (.12, W - .3, .14), col, None, .01); m.box((x * (L / 2 - .06), 0, .08), (.12, W - .3, .15), col, None, .01)
        for y in (-1, 1): m.box((0, y * (W / 2 - .04), H - .05), (L - .3, .07, .09), col, None, .008); m.box((0, y * (W / 2 - .04), .08), (L - .3, .06, .16), col, None, .008)
        for i in range(8): m.box((0, -W / 2 + .2 + i * .292, .135), (L - .1, .286, .035), 'Plywood', None, .003, 0)
        def door(x, y, ang):  # hinged at the corner post, swung back along the side
            hinge = Vector((x * (L / 2), y * (W / 2 - .02), 0)); q = rz(ang); w = W / 2 - .07; d = q @ Vector((0, -y, 0)); n = q @ Vector((x, 0, 0)); o = hinge + n * .035
            for z0, z1 in ((.16, .86), (.86, 1.6), (1.6, 2.44)): c = o + d * (w / 2) + Vector((0, 0, (z0 + z1) / 2)); qq = Matrix((d, n, Vector((0, 0, 1)))).transposed(); m.box(c, (w, .045, z1 - z0 - .015), col, qq, .012)
            for t in (.28, .74): p = o + d * (w * t) + n * .05; m.tube([p + Vector((0, 0, .1)), p + Vector((0, 0, 2.5))], .016, 'MetalRusty', 6); [m.box(p + Vector((0, 0, z)), (.09, .03, .06), 'MetalRusty', qq, .004) for z in (.3, 1.3, 2.3)]
            h = o + d * (w * .5) + n * .075 + Vector((0, 0, 1.15)); m.box(h, (.36, .02, .035), 'MetalRusty', qq, .004)
        door(-1, -1, 178); door(-1, 1, -172); door(1, 1, 176); door(1, -1, -150 if 'Tan' in nm else -175)
        export(nm, m.emit(nm))

@P
def Bunker():
    m = Mesh(); W, H = 3.2, .62; G = 'MetalGreen'; Ru = 'MetalRusty'  # firing slit: frame flush with the outside face (Unity +Z), shutter propped open above
    for z in (0, H): m.box((0, -.02, z), (W + .1, .56, .05), G, None, .006)
    for x in (-W / 2, W / 2): m.box((x, -.02, H / 2), (.05, .56, H), G, None, .006)
    for x in (-W / 6, W / 6): m.tube([(x, .1, 0), (x, .1, H)], .016, Ru, 8)
    m.box((0, -.60, H + .26), (W - .05, .02, H + .02), G, rx(62), .004); [m.tube([(x, -.32, H + .02), (x, -.82, H + .10)], .011, Ru, 6) for x in (-1.2, 1.2)]
    for x in (-1.3, 0, 1.3): m.tube([(x - .09, -.31, H + .03), (x + .09, -.31, H + .03)], .02, Ru, 8)
    export('SlitFrame', m.emit('SlitFrame'))
    m = Mesh(); w, h = 1.5, 2.2  # door frame + leaf standing open against the wall
    for x in (-1, 1): m.box((x * (w / 2 + .03), 0, h / 2), (.07, .58, h), G, None, .008)
    m.box((0, 0, h + .03), (w + .13, .58, .07), G, None, .008); a = rz(-84); o = Vector((-w / 2 - .02, -.31, 0)); d = a @ Vector((1, 0, 0)); n = a @ Vector((0, -1, 0)); c = o + d * (w / 2 - .02); m.box(c + Vector((0, 0, h / 2 + .02)), (w - .05, .07, h - .06), G, a, .012)
    for z in (.35, 1.1, 1.85): m.box(c + n * .045 + Vector((0, 0, z)), (w - .15, .03, .09), G, a, .006); m.tube([o + Vector((0, 0, z - .08)), o + Vector((0, 0, z + .08))], .028, Ru, 8)
    for z in (.7, 1.5): m.tube([c + n * .10 + d * .45 + Vector((0, 0, z - .09)), c + n * .13 + d * .30 + Vector((0, 0, z + .02))], .016, Ru, 6)
    export('DoorSteel', m.emit('DoorSteel'))
    m = Mesh(); [m.tube([(0, 0, 0), (0, 0, .7), (0, -.10, .9), (0, -.30, .92), (0, -.36, .80)], .09, G, 12)]; m.box((0, 0, .02), (.34, .34, .04), Ru); export('VentPipe', m.emit('VentPipe'))

@P
def Hatch():
    m = Mesh(); G = 'MetalGreen'; w, l = 1.2, 1.8  # steel kerb round a hole of w x l (pivot = centre of the hole on the roof), lid thrown back on its hinges
    for s in (-1, 1): m.box((s * (w / 2 + .055), 0, .10), (.12, l + .23, .34), G, None, .008, 1); m.box((0, s * (l / 2 + .055), .10), (w, .12, .34), G, None, .008, 0)
    a = ry(112); h = Vector((w / 2 + .07, 0, .29)); d = a @ Vector((-1, 0, 0)); n = a @ Vector((0, 0, 1)); c = h + d * (w / 2 + .05); q = Matrix((d, Vector((0, 1, 0)), n)).transposed(); m.box(c, (w + .14, l + .14, .035), G, q, .008)
    for y in (-.66, -.22, .22, .66): m.box(c - n * .035 + Vector((0, y, 0)), (w, .05, .04), G, q, .004)
    for y in (-.68, .68): m.tube([h + Vector((0, y - .09, 0)), h + Vector((0, y + .09, 0))], .022, 'MetalRusty', 8)
    m.tube([c - n * .06 + d * .45 + Vector((0, -.1, 0)), c - n * .10 + d * .45, c - n * .06 + d * .45 + Vector((0, .1, 0))], .010, 'MetalRusty', 6)
    y, x = l / 2 + .02, w / 2 + .055; m.tube([(-x, y, .26), (-x, y, 1.0), (-x + .03, y, 1.07), (-x + .1, y, 1.1), (x - .1, y, 1.1), (x - .03, y, 1.07), (x, y, 1.0), (x, y, .26)], .021, G, 10); m.tube([(-x, y, .68), (x, y, .68)], .017, G, 8)  # guard rail across the south end
    for s in (-1, 1): m.box((s * x, y + .03, .278), (.10, .09, .016), G, None, .003); m.tube([(s * x, y, .655), (s * x, y, .705)], .026, 'MetalRusty', 10)
    export('Hatch', m.emit('Hatch'))

@P
def Furniture():
    m = Mesh()  # map table: ply on trestles
    m.box((0, 0, .86), (2.4, 1.22, .025), 'Plywood', None, .003, 0)
    for x in (-.85, .85):
        for s in (-1, 1): m.box((x + .0, s * .33, .42), (.045, .07, .88), 'PlanksOld', rx(s * 14), .004, 2)
        m.box((x, 0, .82), (.06, 1.0, .07), 'PlanksOld', None, .004, 1); m.box((x, 0, .35), (.04, .62, .06), 'PlanksOld', None, .004, 1)
    m.box((0, 0, .36), (1.7, .04, .07), 'PlanksOld', None, .004, 0); export('MapTable', m.emit('MapTable'))
    m = Mesh()  # field cot
    for y in (-.33, .33): m.tube([(-.95, y, .43), (.95, y, .43)], .016, 'MetalGreen', 8)
    for x in (-.75, 0, .75): m.tube([(x - .16, -.33, .02), (x + .1, .33, .43)], .012, 'MetalGreen', 6); m.tube([(x - .16, .33, .02), (x + .1, -.33, .43)], .012, 'MetalGreen', 6)
    n = 14
    for i in range(n):
        for j in range(6): f = lambda a, b: (-.95 + 1.9 * a / n, -.33 + .66 * b / 6, .435 - .05 * math.sin(math.pi * b / 6) * (1 - .35 * abs(2 * a / n - 1))); m.face([f(i, j), f(i + 1, j), f(i + 1, j + 1), f(i, j + 1)], 'TentTan', [(f(*k)[0], f(*k)[1]) for k in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))], True)
    export('Cot', m.emit('Cot'))
    m = Mesh()  # folding field table
    m.box((0, 0, .74), (1.8, .75, .03), 'PaintTan', None, .006)
    for x in (-.75, .75): m.tube([(x, -.32, 0), (x, -.32, .72)], .014, 'MetalGreen', 6); m.tube([(x, .32, 0), (x, .32, .72)], .014, 'MetalGreen', 6); m.tube([(x, -.32, .12), (x, .32, .12)], .010, 'MetalGreen', 6)
    export('FieldTable', m.emit('FieldTable'))
    m = Mesh()  # bench
    m.box((0, 0, .45), (2.0, .28, .035), 'PlanksOld', None, .005, 0); [m.box((x, 0, .22), (.05, .24, .43), 'PlanksOld', None, .005, 2) for x in (-.8, .8)]; export('BenchPlank', m.emit('BenchPlank'))
    for nm, s in (('Pallet_A', 1), ('Pallet_B', 2)):
        m = Mesh(); R.seed(s)
        for y in (-.36, 0, .36): [m.box((x, y, .065), (.14, .09, .09), 'PlanksOld', None, .005, 0) for x in (-.5, 0, .5)]; m.box((0, y, .012), (1.2, .1, .022), 'PlanksOld', None, .003, 0)
        for i in range(9):
            if s == 2 and i == 6: continue
            m.box((-.55 + i * .1375, 0, .131), (.1, .8, .02), 'PlanksOld', rz(R.uniform(-1.2, 1.2)), .003, 1)
        export(nm, m.emit(nm))
    m = Mesh()  # workbench
    m.box((0, 0, .9), (2.2, .75, .05), 'PlanksOld', None, .006, 0); [m.box((x, y, .44), (.09, .09, .88), 'PlanksOld', None, .006, 2) for x in (-1, 1) for y in (-.3, .3)]; m.box((0, 0, .25), (2.0, .6, .03), 'Plywood', None, .004, 0); m.box((0, .36, 1.35), (2.2, .03, .85), 'Plywood', None, .004, 0); export('Workbench', m.emit('Workbench'))

@P
def Crates():
    for nm, sz, sd in (('CrateBig_A', (1.2, 1.2, 1.2), 1), ('CrateBig_B', (1.2, 1.2, 1.2), 2), ('CrateLong', (1.7, .95, 1.05), 3), ('CrateSmall', (.9, .9, .9), 4)):
        m = Mesh(); R.seed(sd); w, d, h = sz; m.box((0, 0, h / 2), (w - .05, d - .05, h - .05), 'Plywood', None, .004, 0)
        for x in (-1, 1):
            for y in (-1, 1): m.box((x * (w / 2 - .02), y * (d / 2 - .04), h / 2), (.04, .10, h), 'PlanksOld', None, .005, 2); m.box((x * (w / 2 - .055), y * (d / 2 - .01), h / 2), (.10, .02, h - .01), 'PlanksOld', None, .004, 2)
        for z in (.05, h - .05):
            for y in (-1, 1): m.box((0, y * (d / 2 - .002), z), (w - .18, .03, .10), 'PlanksOld', None, .005, 0)
            for x in (-1, 1): m.box((x * (w / 2 - .002), 0, z), (.03, d - .18, .10), 'PlanksOld', None, .005, 1)
        if sd != 3:
            L = math.hypot(w - .2, h - .2); a = math.degrees(math.atan2(h - .2, w - .2))
            for y in (-1, 1): m.box((0, y * (d / 2 - .004), h / 2), (L - .08, .022, .09), 'PlanksOld', ry(-a * y), .004, 0)
            for x in (-1, 1): m.box((x * (w / 2 - .004), 0, h / 2), (.022, L - .08, .09), 'PlanksOld', rx(a * x), .004, 1)
        else: [m.box((0, y * (d / 2 - .002), h / 2), (w - .18, .024, .09), 'PlanksOld', None, .004, 0) for y in (-1, 1)]
        for x in (-w * .3, 0, w * .3): m.box((x, 0, h - .012), (.11, d, .026), 'PlanksOld', None, .004, 1)
        export(nm, m.emit(nm))

@P
def Yard():
    m = Mesh(); m.tube([(0, 0, -.3), (0, 0, 7.4)], [.13, .09], 'PlanksOld', 10); m.box((0, -.13, 6.9), (1.7, .09, .11), 'PlanksOld', None, .008, 0); [m.tube([(x, -.13, 6.95), (x, -.13, 7.08), (x, -.13, 7.12)], [.012, .035, .02], 'MetalGreen', 8) for x in (-.75, -.35, .35, .75)]; [m.tube([(s * .6, -.12, 6.86), (0, -.1, 6.35)], .012, 'MetalRusty', 6) for s in (-1, 1)]; export('PoleWood', m.emit('PoleWood'))
    m = Mesh(); W = 6.4  # sliding gate
    for x in (-W / 2, -W / 6, W / 6, W / 2): m.box((x, 0, 1.55), (.1, .08, 2.9), 'MetalGreen', None, .006)
    for z in (.14, 1.55, 2.98): m.box((0, 0, z), (W, .08, .1), 'MetalGreen', None, .006)
    for i in range(8): m.sheet((-W / 2 + i * .8, -.06 - (i % 2) * .01, .12), (1, 0, 0), (0, 0, 1), .88, 2.3, 'CorrugatedIron', R.uniform(-.01, .01), rows=3)
    for i in range(15): x = -W / 2 + .2 + i * .43; m.tube([(x, 0, 2.95), (x, -.18, 3.3)], .008, 'MetalRusty', 5)
    export('GateSteel', m.emit('GateSteel'))
    m = Mesh(); m.box((0, 0, .5), (.35, .35, 1.0), 'PaintTan', None, .02); m.tube([(0, -.24, .95), (4.6, -.24, 2.6)], .05, 'PaintBarrier', 8); m.box((-.55, -.24, .75), (.5, .22, .35), 'MetalRusty', ry(-20), .02); export('BarrierArm', m.emit('BarrierArm'))
    m = Mesh(); [m.box((s * .82, 0, 1.0), (.08, .08, 2.2), 'PlanksOld', None, .006, 2) for s in (-1, 1)]; m.box((0, -.05, 1.62), (2.0, .02, .9), 'Plywood', None, .003, 0); export('SignPost', m.emit('SignPost'))
    m = Mesh(); H = 1.4; W = 'PlanksOld'  # guard shack frame; the ply walls and colliders come from MapKit
    for x in (-H, H): [m.box((x, y, 1.4), (.1, .1, 2.8), W, None, .006, 2) for y in (-H, H)]
    for i in range(4): m.sheet((-1.75 + i * .85, -1.8, 2.78 + (i % 2) * .012), (1, 0, 0), (0, 1, .05), .93, 3.7, bow=.01, rows=3)
    for y in (-1.3, 0, 1.3): m.box((0, y, 2.74 + y * .05), (3.3, .06, .1), W, None, .005, 0)
    export('ShackFrame', m.emit('ShackFrame'))
    m = Mesh(); Q = random.Random(8)  # mortar on its base plate
    m.tube([(0, 0, .02), (0, 0, .05)], .26, 'MetalGreen', 16); q = Vector((0, -.52, .86)); m.tube([(0, 0, .07), q * 1.35], .052, 'MetalGreen', 14); m.tube([q * 1.35, q * 1.36], .046, 'Rubber', 14); [m.tube([q * .95, (s * .34, -.98, .02)], .014, 'MetalGreen', 6) for s in (-1, 1)]; m.box(q * .98 + Vector((.10, 0, .02)), (.09, .09, .12), 'MetalGreen'); export('Mortar', m.emit('Mortar'))
for n, f in piece.items():
    if re.search(only, n): f()
