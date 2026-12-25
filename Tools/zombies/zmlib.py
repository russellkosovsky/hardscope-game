"""A little machine shop for Blender: bevelled parts, worn-paint materials made of nodes, one baked texture set per model.
Build space: metres, Z up, the front faces -Y, the back edge is at y = 0. Exports so the front is Unity +Z."""
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); ART = ROOT + '/Assets/Game/Zombies/Art'; TMP = ROOT + '/.swarm/zmart'
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = False
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
    for d in p.devices: d.use = d.type == 'METAL'
    s.cycles.device = 'GPU'; MATS.clear(); PARTS.clear()
MATS = {}; PARTS = {}
# ---- shapes ----
def _add(me, mat, group, bevel=0.0, seg=2, smooth=True, xf=None, angle=35):
    o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o)
    if xf is not None: o.data.transform(xf)
    o.data.materials.clear(); o.data.materials.append(mat if isinstance(mat, bpy.types.Material) else MATS[mat])
    if bevel > 0: m = o.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(angle); m.use_clamp_overlap = True; m.miter_outer = 'MITER_ARC'
    bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    if any(len(p.vertices) > 4 for p in o.data.polygons):   # game engines split faces with holes badly, so do it here
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4], ngon_method='BEAUTY'); bm.to_mesh(o.data); bm.free()
    if smooth: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    PARTS.setdefault(group, []).append(o); return o
def _mesh(bm): me = bpy.data.meshes.new('m'); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); return me
def rot(x=0, y=0, z=0): return Matrix.Rotation(math.radians(z), 4, 'Z') @ Matrix.Rotation(math.radians(y), 4, 'Y') @ Matrix.Rotation(math.radians(x), 4, 'X')
def box(c, s, mat, bevel=.008, seg=2, g='Body', r=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts); return _add(_mesh(bm), mat, g, bevel, seg, xf=Matrix.Translation(c) @ (r or Matrix()))
AX = {'z': Matrix(), 'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(math.pi / 2, 4, 'X')}   # y: the lathe's +z becomes -y (toward the viewer)
def lathe(prof, c, mat, axis='z', n=24, g='Body', r=None, bevel=0):
    """prof: (radius, height) from bottom to top; radius 0 closes the end."""
    bm = bmesh.new(); rings = []
    for rad, h in prof: rings.append([bm.verts.new((0, 0, h))] if rad <= 1e-6 else [bm.verts.new((rad * math.cos(math.tau * i / n), rad * math.sin(math.tau * i / n), h)) for i in range(n)])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            q = [a[i % len(a)], a[(i + 1) % len(a)], b[(i + 1) % len(b)], b[i % len(b)]]; u = []; [u.append(v) for v in q if v not in u]
            if len(u) > 2: bm.faces.new(u)
    return _add(_mesh(bm), mat, g, bevel, xf=Matrix.Translation(c) @ (r or Matrix()) @ AX[axis])
def cyl(c, rad, h, mat, axis='z', n=24, bevel=.004, g='Body', r=None):
    b = min(bevel, rad * .45, h * .45); return lathe([(0, -h / 2), (rad - b, -h / 2), (rad, -h / 2 + b), (rad, h / 2 - b), (rad - b, h / 2), (0, h / 2)], c, mat, axis, n, g, r)
def prism(pts, y0, y1, mat, bevel=.006, seg=2, g='Body', holes=(), xf=None, angle=35):
    """An outline in x,z pushed from y0 to y1 (y1 is nearer the viewer when smaller). holes: other prisms' outlines cut right through or to depth (pts, depth)."""
    def solid(p, a, b):
        bm = bmesh.new(); f = [bm.verts.new((x, a, z)) for x, z in p]; k = [bm.verts.new((x, b, z)) for x, z in p]; bm.faces.new(f); bm.faces.new(k[::-1])
        for i in range(len(p)): j = (i + 1) % len(p); bm.faces.new((f[i], f[j], k[j], k[i]))
        return _mesh(bm)
    me = solid(pts, y0, y1); o = bpy.data.objects.new('s', me); bpy.context.scene.collection.objects.link(o)
    for p, depth in holes:
        front = min(y0, y1); c = bpy.data.objects.new('c', solid(p, front - .05, front + depth)); bpy.context.scene.collection.objects.link(c); m = o.modifiers.new('x', 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = c; m.solver = 'EXACT'
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier=m.name); bpy.data.objects.remove(c)
    me = o.data; bpy.data.objects.remove(o); return _add(me, mat, g, bevel, seg, xf=xf, angle=angle)
def rrect(cx, cz, w, h, r, n=6, top_only=False):
    p = []
    for i, (sx, sz, a) in enumerate(((1, -1, -90), (1, 1, 0), (-1, 1, 90), (-1, -1, 180))):
        if top_only and sz < 0: p.append((cx + sx * w / 2, cz - h / 2)); continue
        p += [(cx + sx * (w / 2 - r) + r * math.cos(math.radians(a + 90 * k / n)), cz + sz * (h / 2 - r) + r * math.sin(math.radians(a + 90 * k / n))) for k in range(n + 1)]
    return p
def frame(cx, cz, w, h, r, t, y0, y1, mat, bevel=.004, g='Body'): return prism(rrect(cx, cz, w + 2 * t, h + 2 * t, r + t), y0, y1, mat, bevel, g=g, holes=[(rrect(cx, cz, w, h, r), 1)])
def tube(pts, rad, mat, n=10, g='Body', closed=False):
    cu = bpy.data.curves.new('t', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = rad; cu.bevel_resolution = max(1, n // 4); cu.use_fill_caps = True; sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1); sp.use_cyclic_u = closed
    for q, p in zip(sp.points, pts): q.co = (*p, 1)
    o = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(o); me = bpy.data.meshes.new_from_object(o); bpy.data.objects.remove(o); return _add(me, mat, g)
def bend(pts, r=.06, n=5):
    """Rounds the corners of a pipe run."""
    P = [Vector(p) for p in pts]; out = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]):
        u = (a - b).normalized(); v = (c - b).normalized(); k = min(r, (a - b).length * .45, (c - b).length * .45); s, e = b + u * k, b + v * k; out += [(s * (1 - t) ** 2 + b * 2 * t * (1 - t) + e * t * t) for t in (i / n for i in range(n + 1))]
    return out + [P[-1]]
def rivets(pts, mat, r=.011, axis='y', g='Body'):
    for p in pts: lathe([(r, 0), (r * .95, r * .3), (r * .6, r * .62), (0, r * .75)], p, mat, axis, 8, g)
def bolt(p, mat, r=.018, axis='y', g='Body'): lathe([(r * 1.3, 0), (r * 1.3, r * .25), (r, r * .25), (r, r * .95), (r * .8, r * 1.1), (0, r * 1.1)], p, mat, axis, 6, g)
def quad(cx, cz, w, h, y, rect, mat, g, S=2048, pts=None, off=.0):
    """A printed face toward the viewer, mapped to a pixel box of the sign atlas."""
    p = [(-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)] if pts is None else [(x / 2, z) for x, z in pts]; bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); vs = [bm.verts.new((cx + x * w, y, cz + z * h)) for x, z in p]; f = bm.faces.new(vs); f.normal_update()
    if f.normal.y > 0: f.normal_flip()
    x0, y0, x1, y1 = rect; m = {v: q for v, q in zip(vs, p)}
    for l in f.loops: u, v = m[l.vert]; l[uv].uv = ((x0 + (u + .5) * (x1 - x0)) / S, 1 - (y1 - (v + .5) * (y1 - y0)) / S)
    if len(p) > 4: bmesh.ops.triangulate(bm, faces=[f])
    me = bpy.data.meshes.new('q'); bm.to_mesh(me); bm.free(); return _add(me, mat, g, smooth=False)
# ---- materials: every one gives base colour, metallic, roughness and height ----
class E:
    """Node sockets with arithmetic."""
    def __init__(s, t, k): s.t, s.k = t, k
    def _m(s, op, o=None, c=None):
        n = s.t.nodes.new('ShaderNodeMath'); n.operation = op; s.t.links.new(s.k, n.inputs[0])
        for i, v in ((1, o), (2, c)):
            if v is None: continue
            if isinstance(v, E): s.t.links.new(v.k, n.inputs[i])
            else: n.inputs[i].default_value = v
        return E(s.t, n.outputs[0])
    def __add__(s, o): return s._m('ADD', o)
    def __sub__(s, o): return s._m('SUBTRACT', o)
    def __mul__(s, o): return s._m('MULTIPLY', o)
    def __rsub__(s, o): return (s * -1) + o
    __radd__ = __add__; __rmul__ = __mul__
    def max(s, o): return s._m('MAXIMUM', o)
    def step(s, a, b): n = s.t.nodes.new('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; n.inputs[1].default_value = a; n.inputs[2].default_value = b; s.t.links.new(s.k, n.inputs[0]); return E(s.t, n.outputs[0])
class Sh:
    def __init__(s, name): s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.t.nodes.clear(); s.pos = s.t.nodes.new('ShaderNodeTexCoord').outputs['Object']
    def map(s, scale=(1, 1, 1), loc=(0, 0, 0)): n = s.t.nodes.new('ShaderNodeMapping'); n.inputs['Scale'].default_value = scale; n.inputs['Location'].default_value = loc; s.t.links.new(s.pos, n.inputs['Vector']); return n.outputs[0]
    def noise(s, scale, detail=4, rough=.55, stretch=(1, 1, 1), loc=(0, 0, 0), warp=0): n = s.t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough; n.inputs['Distortion'].default_value = warp; s.t.links.new(s.map(stretch, loc), n.inputs['Vector']); return E(s.t, n.outputs[0])
    def cells(s, scale): n = s.t.nodes.new('ShaderNodeTexVoronoi'); n.inputs['Scale'].default_value = scale; s.t.links.new(s.pos, n.inputs['Vector']); return E(s.t, n.outputs[0])
    def ao(s, dist, inside=False): n = s.t.nodes.new('ShaderNodeAmbientOcclusion'); n.samples = 8; n.inside = inside; n.only_local = False; n.inputs['Distance'].default_value = dist; return 1 - E(s.t, n.outputs['AO'])
    def xyz(s): n = s.t.nodes.new('ShaderNodeSeparateXYZ'); s.t.links.new(s.pos, n.inputs[0]); return [E(s.t, o) for o in n.outputs]
    def mix(s, a, b, f):
        n = s.t.nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'
        for i, v in ((6, a), (7, b)):
            if isinstance(v, E): s.t.links.new(v.k, n.inputs[i])
            else: n.inputs[i].default_value = (*v, 1)
        if isinstance(f, E): s.t.links.new(f.k, n.inputs[0])
        else: n.inputs[0].default_value = f
        return E(s.t, n.outputs[2])
    def val(s, v): n = s.t.nodes.new('ShaderNodeValue'); n.outputs[0].default_value = v; return E(s.t, n.outputs[0])
    def lerp(s, a, b, f): a = a if isinstance(a, E) else s.val(a); return a * (1 - f) + f * b
    def picture(s, path, x0, x1, z0, z1, axis='xz'):
        """Greyscale stencil laid over an object-space rectangle; 0 outside it. Faces that look away from the viewer carry it the right way round as well; 'front' prints the near outside only."""
        n = s.t.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(path, check_existing=True); n.image.colorspace_settings.name = 'Non-Color'; n.extension = 'CLIP'; x, y, z = s.xyz(); c = s.t.nodes.new('ShaderNodeCombineXYZ')
        side = s.t.nodes.new('ShaderNodeSeparateXYZ'); s.t.links.new(s.t.nodes.new('ShaderNodeTexCoord').outputs['Normal'], side.inputs[0]); away = E(s.t, side.outputs[1]).step(.2, .3); x = s.lerp(x, (x0 + x1) - x, away)
        s.t.links.new(((x - x0) * (1 / (x1 - x0))).k, c.inputs[0]); s.t.links.new(((z - z0) * (1 / (z1 - z0))).k, c.inputs[1]); s.t.links.new(c.outputs[0], n.inputs[0]); ink = E(s.t, n.outputs[0]); return ink if axis == 'xz' else ink * (1 - away) * (1 - y.step(-.01, .01))
    def done(s, key, bc, metal, rough, height):
        s.out = dict(bc=bc, metal=metal if isinstance(metal, E) else s.val(metal), rough=rough if isinstance(rough, E) else s.val(rough), height=height if isinstance(height, E) else s.val(height)); s.m['key'] = key; SH[s.m.name] = s; MATS[key] = s.m
        s.o = s.t.nodes.new('ShaderNodeOutputMaterial'); s.em = s.t.nodes.new('ShaderNodeEmission'); s.pb = s.t.nodes.new('ShaderNodeBsdfPrincipled'); b = s.t.nodes.new('ShaderNodeBump'); b.inputs['Distance'].default_value = .004; b.inputs['Strength'].default_value = 1; s.t.links.new(s.out['height'].k, b.inputs['Height']); bv = s.t.nodes.new('ShaderNodeBevel'); bv.samples = 8; bv.inputs['Radius'].default_value = .0025; s.t.links.new(bv.outputs[0], b.inputs['Normal']); s.t.links.new(b.outputs[0], s.pb.inputs['Normal']); return s.m
SH = {}
def srgb(*c): return tuple(((v / 255) / 12.92 if v / 255 <= .04045 else ((v / 255 + .055) / 1.055) ** 2.4) for v in c)
STEEL, PRIMER, RUST, DIRT = srgb(150, 146, 138), srgb(92, 48, 34), srgb(104, 54, 26), srgb(46, 38, 30)
def paint(key, col, wear=.5, rust=.5, gloss=.32, stencils=(), ink=None):
    """Enamel over primer over steel: chipped at the edges, rusty low down and in the seams, dirty in the corners."""
    s = Sh(key); x, y, z = s.xyz(); edge = s.ao(.014, True); cav = s.ao(.09); big = s.noise(3.1, 5); mid = s.noise(17, 6, .65); fine = s.noise(95, 3)
    chip = (edge * (.5 + wear) + mid * .55 + big * .22).step(.86 - wear * .16, .91 - wear * .16).max((mid * .75 + big * .55).step(.86 - wear * .12, .885 - wear * .12)).max(s.noise(6, 8, .75, loc=(3, 1, 7)).step(.70 - wear * .04, .715 - wear * .04) * (wear * 1.4))
    bare = (edge * .9 + fine * .3 + mid * .45).step(.56, .74) * chip
    low = (1 - z * 1.6).step(0, 1); r = ((cav * .55 + low * .3 + mid * .55 + s.noise(7, 5, .6, (1, 1, .22)) * .35 - (1 - rust) * .35)).step(.6, .86) * rust; r = r.max(chip * (1 - bare) * mid.step(.35, .6) * rust)
    grime = (cav * .9 + big * .35 + low * .25 + s.noise(11, 4, .6, (1, 1, .12)) * .3).step(.42, 1.25)
    c = s.mix(col, tuple(v * .72 for v in col), big.step(.35, .7)); c = s.mix(c, tuple(min(1, v * 1.18 + .02) for v in col), fine.step(.5, .75) * .5)
    for path, rect, axis in stencils: c = s.mix(c, ink, s.picture(path, *rect, axis) * .88)
    scr = s.noise(70, 2, .5, (.06, .06, 1), warp=.6).step(.68, .72) * big.step(.45, .6); c = s.mix(c, tuple(min(1, v * 1.7 + .05) for v in col), scr * .45); drip = s.noise(16, 3, .5, (1, 1, .05)).step(.56, .8) * (cav * 1.4 + big * .5).step(.35, .9) * rust; c = s.mix(c, srgb(96, 52, 28), drip * .55)
    c = s.mix(c, PRIMER, chip * .85); c = s.mix(c, STEEL, bare); c = s.mix(c, s.mix(RUST, srgb(62, 30, 18), fine.step(.4, .65)), r * .9); c = s.mix(c, DIRT, grime * .62)
    rough = s.lerp(gloss, .55, big.step(.4, .75) * .6); rough = s.lerp(rough, .5, chip); rough = s.lerp(rough, .3, bare); rough = s.lerp(rough, .92, r); rough = s.lerp(rough, .85, grime * .7)
    return s.done(key, c, bare * (1 - r) * .95, rough, s.val(1) - chip * .35 + r * fine * .5 - fine * .05 + s.noise(38, 2) * .04)
def metal(key, col=STEEL, rough=.3, rust=.3, scratch=.5, dirt=.5):
    s = Sh(key); x, y, z = s.xyz(); cav = s.ao(.07); edge = s.ao(.01, True); big = s.noise(4, 5); mid = s.noise(22, 6, .65); fine = s.noise(120, 3); brush = s.noise(60, 3, .6, (1, 1, .04)); low = (1 - z * 1.4).step(0, 1)
    r = (cav * .5 + mid * .6 + big * .3 + low * .15 - (1 - rust) * .4).step(.6, .86) * rust; g = (cav + big * .3).step(.3, 1.2) * dirt
    c = s.mix(col, tuple(v * .62 for v in col), big.step(.35, .7)); c = s.mix(c, tuple(min(1, v * 1.35) for v in col), edge.step(.3, .8) * .6); c = s.mix(c, s.mix(RUST, srgb(58, 28, 17), fine.step(.4, .65)), r); c = s.mix(c, DIRT, g * .7)
    ro = s.val(rough) + brush * (.22 * scratch) + mid.step(.5, .75) * .16; ro = s.lerp(ro, .9, r); ro = s.lerp(ro, .8, g * .6); return s.done(key, c, (1 - r) * (1 - g * .6), ro, brush * (.12 * scratch) + r * fine * .5)
def wood(key, a, b, grain=(1, 9, 9), stencils=(), ink=None, dirt=.6, paintcol=None, rough=.72):
    """grain: noise stretch; the small axis is the way the boards run."""
    s = Sh(key); cav = s.ao(.06); edge = s.ao(.012, True); big = s.noise(2.3, 4); rings = s.noise(5, 7, .62, grain, warp=1.4); fib = s.noise(26, 5, .7, tuple(g * 1.2 for g in grain)); crack = s.noise(9, 3, .5, tuple(g * 1.7 for g in grain)).step(.665, .7)
    c = s.mix(a, b, rings.step(.35, .66)); c = s.mix(c, tuple(v * .45 for v in b), fib.step(.52, .75) * .7); c = s.mix(c, srgb(120, 112, 100), big.step(.45, .8) * .35)
    if paintcol: keep = (big * .4 + fib * .45 + rings * .3 - edge * .35).step(.44, .56); c = s.mix(s.mix(c, tuple(v * .8 for v in paintcol), .25), s.mix(paintcol, tuple(v * .7 for v in paintcol), big.step(.35, .7)), keep)
    for path, rect, axis in stencils: c = s.mix(c, ink, s.picture(path, *rect, axis) * .85)
    c = s.mix(c, tuple(v * .12 for v in b), crack * .9); c = s.mix(c, tuple(min(1, v * 1.5) for v in a), edge.step(.45, .9) * .4); c = s.mix(c, DIRT, (cav + big * .3).step(.35, 1.2) * dirt)
    return s.done(key, c, 0.0, s.val(rough) + fib * .2 - rings * .08, rings * .22 + fib * .3 - crack * .9)
def plain(key, col, rough=.6, metallic=0.0, bump=.1, dirt=.5):
    s = Sh(key); cav = s.ao(.05); n = s.noise(30, 5); c = s.mix(col, tuple(v * .7 for v in col), n.step(.35, .7)); c = s.mix(c, DIRT, (cav + n * .2).step(.3, 1.1) * dirt); return s.done(key, c, metallic, s.val(rough) + n * .15, n * bump)
def flat(key): m = bpy.data.materials.new(key); MATS[key] = m; return m
# ---- finish ----
def join(group):
    os_ = PARTS.get(group, []); bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]
    if len(os_) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = group; PARTS[group] = [o]; return o
def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def bake(name, groups, px=2048, margin=6):
    px = int(px * float(os.environ.get('ZM_SCALE', 1)))
    """One atlas for all these groups."""
    obs = [join(g) for g in groups]; bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
        for l in list(o.data.uv_layers): o.data.uv_layers.remove(l)
        o.data.uv_layers.new(name='UVMap')
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.0022, area_weight=.2, correct_aspect=True, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
    mats = {m for o in obs for m in o.data.materials}; sc = bpy.context.scene; sc.render.bake.margin = margin; sc.render.bake.use_selected_to_active = False
    def run(tag, kind, samples, colour=False):
        im = bpy.data.images.new(f'{name}_{tag}', px, px, float_buffer=False, is_data=not colour); sc.cycles.samples = samples
        for m in mats:
            n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
        bpy.ops.object.bake(type=kind, use_clear=True, margin=margin); im.filepath_raw = f'{TMP}/{name}_{tag}.png'; im.file_format = 'PNG'; im.save()
    for tag in ('bc', 'metal', 'rough'):
        for m in mats: s = SH[m.name]; s.t.links.new(s.out[tag].k, s.em.inputs[0]); s.t.links.new(s.em.outputs[0], s.o.inputs[0])
        run(tag, 'EMIT', 20, tag == 'bc')
    for m in mats: s = SH[m.name]; s.t.links.new(s.pb.outputs[0], s.o.inputs[0])
    run('n', 'NORMAL', 20); run('ao', 'AO', 48)
def export(name, pivots=None):
    """pivots: group -> point its object turns about."""
    for g in list(PARTS): join(g)
    d = f'{ART}/{name}'; os.makedirs(d, exist_ok=True); bpy.ops.object.select_all(action='DESELECT')
    for g, (o,) in PARTS.items():
        p = (pivots or {}).get(g)
        if p: o.data.transform(Matrix.Translation(-Vector(p))); o.location = p
        for m in o.data.materials: pass
        # one slot per group: every baked part shares the atlas
        if any(m and m.name in SH for m in o.data.materials): b = bpy.data.materials.get('M_' + name) or bpy.data.materials.new('M_' + name); o.data.materials.clear(); o.data.materials.append(b); [setattr(q, 'material_index', 0) for q in o.data.polygons]
        o.select_set(True)
    for g in ('Body', 'Bottles'):
        if g in PARTS and tris(PARTS[g][0]) > 2500:
            o = PARTS[g][0]; c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = g + '_LOD1'; bpy.context.scene.collection.objects.link(c); m = c.modifiers.new('d', 'DECIMATE'); m.ratio = .3; keep = list(bpy.context.selected_objects); bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); [k.select_set(True) for k in keep]
    bpy.ops.export_scene.fbx(filepath=f'{d}/SM_{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
    print('@@', name, {g: tris(o[0]) for g, o in PARTS.items()})
