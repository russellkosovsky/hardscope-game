"""Turns the intact helicopter (sketchfab bb65bdfd..., CC BY) into the crash: broken behind the cabin, door openings you can slide through, crumpled, burnt and dusty.
  Blender ... -P wreck.py -- model.glb out_dir      -> Wreck.fbx (objects Wreck_Front, Wreck_Tail, Wreck_Wing, Wreck_Blade*, Wreck_Panel*) + T_Wreck_BC/_N/_MAS
Model space afterwards: metres, nose towards -Y (Unity +Z), belly at z = 0."""
import bpy, bmesh, math, os, random, sys, numpy as np
from mathutils import Matrix, Vector, noise
src, out = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=src); bpy.context.view_layer.update(); S = bpy.context.scene; R = random.Random(11)
ms = {o.name: o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')}
for o in ms.values(): o.data = o.data.copy(); o.data.transform(Matrix.Scale(.01, 4) @ o.matrix_world); o.parent = None; o.matrix_world = Matrix()
def N(p, f, k=0): return noise.noise(Vector((p[0] * f + k * 13.7, p[1] * f + k * 5.1, p[2] * f + k)))
def pick(*keys): return [o for n, o in ms.items() if any(n.lower().startswith(k) for k in keys)]
def join(name, obs):
    bpy.ops.object.select_all(action='DESELECT'); 
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; return o
def dup(o, name): c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c); c.name = name; return c
def edit(o, fn): bm = bmesh.new(); bm.from_mesh(o.data); fn(bm); bm.to_mesh(o.data); bm.free(); o.data.update()
for o in pick('missile', 'misslestarter', 'frontgear', 'reargear', 'geardoors', 'skid', 'windwipers', 'tailprobe', 'tinytailfin', 'frontprobe', 'frontprob', 'cannonbarrel', 'tailwires', 'flarewires', 'bellywires', 'cockpitstep', 'sensorpodvane'): bpy.data.objects.remove(o); 
ms = {o.name: o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')}
body = next(iter(pick('helicopterbody'))); BREAK = 3.35
# ---- cut helper: split finely near a ragged surface, then drop one side
def ragged(bm, side, amp=.5, keep_below=True, axis=1, at=BREAK, k=1):
    for _ in range(3):
        es = [e for e in bm.edges if min(abs(v.co[axis] - at) for v in e.verts) < .75 or (e.verts[0].co[axis] - at) * (e.verts[1].co[axis] - at) < 0]; es = [e for e in es if e.calc_length() > .13]
        if es: bmesh.ops.subdivide_edges(bm, edges=es, cuts=1, use_grid_fill=False)
    lim = lambda p: at + amp * N(p, 1.7, k) + .22 * N(p, 6.0, k + 1) + .08 * N(p, 15, k + 2)
    dead = [f for f in bm.faces if (f.calc_center_median()[axis] > lim(f.calc_center_median())) == keep_below]; bmesh.ops.delete(bm, geom=dead, context='FACES')
    for v in bm.verts:  # skin curls where it tore
        if any(e.is_boundary for e in v.link_edges) and abs(v.co[axis] - at) < 1: c = Vector((0, v.co.y, 1.3)); v.co += (v.co - c).normalized() * R.uniform(-.16, .10) + Vector((0, R.uniform(-.05, .05), 0))
front, tail = body, dup(body, 'tail'); edit(front, lambda bm: ragged(bm, 0)); edit(tail, lambda bm: ragged(bm, 1, keep_below=False, at=BREAK + .55, k=4))
# ---- doors through the cabin
def doors(bm):
    y0, y1, z0, z1 = -2.75, -1.35, .30, 1.74
    for ax, v in ((1, y0), (1, y1), (2, z0), (2, z1)):
        g = [e for e in bm.verts[:] + bm.edges[:] + bm.faces[:]]; n = Vector((0, 1, 0)) if ax == 1 else Vector((0, 0, 1)); fs = [f for f in bm.faces if -3.6 < f.calc_center_median().y < -.3]; geom = list({e for f in fs for e in f.edges} | {w for f in fs for w in f.verts}) + fs
        bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=n * v, plane_no=n)
    dead = [f for f in bm.faces if y0 < f.calc_center_median().y < y1 and z0 < f.calc_center_median().z < z1 and abs(f.calc_center_median().x) > .25]; bmesh.ops.delete(bm, geom=dead, context='FACES')
edit(front, doors)
# wing stubs: the left stays, the right tears off
wing = dup(front, 'wing')
def keepwing(bm): bmesh.ops.delete(bm, geom=[f for f in bm.faces if not (f.calc_center_median().x > 1.25 and -.4 < f.calc_center_median().y < 1.9)], context='FACES'); ragged(bm, 0, .25, False, 0, 1.55, 7)
edit(wing, keepwing)
def dropwing(bm):
    fs = [f for f in bm.faces if f.calc_center_median().x > 1.05 and -.4 < f.calc_center_median().y < 1.9]
    for _ in range(2): es = [e for e in {e for f in fs for e in f.edges} if e.calc_length() > .15]; bmesh.ops.subdivide_edges(bm, edges=es, cuts=1); fs = [f for f in bm.faces if f.calc_center_median().x > 1.05 and -.4 < f.calc_center_median().y < 1.9]
    bmesh.ops.delete(bm, geom=[f for f in fs if f.calc_center_median().x > 1.42 + .3 * N(f.calc_center_median(), 4, 9)], context='FACES')
edit(front, dropwing)
def halves(obs, sign):
    r = []
    for o in obs:
        c = dup(o, o.name + '_h'); edit(c, lambda bm: bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().x * sign < 0], context='FACES')); r.append(c)
    return r
pods = pick('rocketpod', 'rockettubes', 'wingpylons'); left = halves(pods, -1); right = halves(pods, 1)
for o in pods: bpy.data.objects.remove(o)
ms = {o.name: o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')}
# ---- rotor: hub stays with two blades, the rest lie around
blades = next(iter(pick('rotorblades'))); hub = [o for n, o in ms.items() if n.startswith('rotor') and 'rotorblades' not in n]
bpy.ops.object.select_all(action='DESELECT'); blades.select_set(True); bpy.context.view_layer.objects.active = blades; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-4); bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT')
parts = list(bpy.context.selected_objects); c0 = Vector((-.035, -.44, 3.9)); groups = {}
for o in parts: m = sum((v.co for v in o.data.vertices), Vector()) / len(o.data.vertices); a = round(((math.atan2(m.y - c0.y, m.x - c0.x)) % (2 * math.pi)) / (2 * math.pi / 5) - .25) % 5; groups.setdefault(a, []).append(o)
bl = {a: join(f'blade{a}', g) for a, g in groups.items()}; print('@@ blades', {a: [round(x, 1) for x in (sum((Vector(c) for c in o.bound_box), Vector()) / 8)] for a, o in bl.items()})
def bend(o, start, curl, twist=0, cut=None):
    """Bends a blade down beyond 'start' metres from the hub."""
    d = sum((Vector(c) for c in o.bound_box), Vector()) / 8 - c0; d.z = 0; d.normalize()
    def f(bm):
        for _ in range(4): bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .5], cuts=1)
        if cut: bmesh.ops.delete(bm, geom=[q for q in bm.faces if (q.calc_center_median() - c0).dot(d) > cut + .15 * N(q.calc_center_median(), 8)], context='FACES')
        for v in bm.verts:
            r = (v.co - c0).dot(d)
            if r > start: a = (r - start) * curl; h = (math.sin(a) / curl if curl else r - start); v.co += d * (start + h - r) - Vector((0, 0, (1 - math.cos(a)) / curl if curl else 0)); v.co += Vector((0, 0, twist * (r - start) * (v.co - c0).dot(Vector((-d.y, d.x, 0)))))
    edit(o, f)
keys = sorted(bl); bend(bl[keys[0]], 2.2, .19, .03); bend(bl[keys[1]], 1.5, .10, 0, 3.1); bend(bl[keys[2]], 1.4, .35, 0, 2.0)
loose = [bl[keys[3]], bl[keys[4]]]
for i, o in enumerate(loose):
    d = sum((Vector(c) for c in o.bound_box), Vector()) / 8 - c0; o.data.transform(Matrix.Rotation(-math.atan2(d.y, d.x) + math.pi / 2, 4, 'Z') @ Matrix.Translation(-c0)); v = [x.co for x in o.data.vertices]; z = sum(p.z for p in v) / len(v); m = sum(p.y for p in v) / len(v)
    o.data.transform(Matrix.Translation((0, -m, -z)))
    def f(bm, i=i):
        for _ in range(4): bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .5], cuts=1)
        for v in bm.verts: v.co.z += .10 * math.sin(v.co.y * (1.0 + i * .5) + i) + (.035 * v.co.y * v.co.y * (1 if i else -.6)); v.co.x += .12 * math.sin(v.co.y * .8 + i * 2)
    edit(o, f); o.name = o.data.name = f'Wreck_Blade{i + 1}'
bpy.ops.object.select_all(action='DESELECT')
hubset = hub + [bl[k] for k in keys[:3]]; H = Matrix.Translation(c0 - Vector((0, 0, .95))) @ Matrix.Rotation(.20, 4, 'X') @ Matrix.Rotation(-.13, 4, 'Y') @ Matrix.Translation(-(c0 - Vector((0, 0, .95))))
for o in hubset: o.data.transform(H)
# ---- assemble
ms = {o.name: o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')}
def y_of(o): return sum(Vector(c).y for c in o.bound_box) / 8
rest = [o for n, o in ms.items() if n not in ('tail', 'wing', front.name) and not n.startswith('Wreck_') and o not in hubset and o not in left + right]
fore = [o for o in rest if y_of(o) < BREAK]; aft = [o for o in rest if o not in fore]; Front = join('Wreck_Front', [front] + hubset + left + fore); Tail = join('Wreck_Tail', [tail] + aft); Wing = join('Wreck_Wing', [wing] + right)
# ---- crumple
def crumple(o, fn):
    def f(bm):
        for _ in range(2): bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .55], cuts=1)
        for v in bm.verts: fn(v)
    edit(o, f)
def cf(v):
    p = v.co.copy(); j = Vector((N(p, 1.1, 1), N(p, 1.1, 2), N(p, 1.1, 3))) * .05 + Vector((N(p, 3.3, 4), N(p, 3.3, 5), N(p, 3.3, 6))) * .022
    if p.z < 3.05: v.co += j
    b = max(0, .42 - p.z);  # the belly has gone flat, bulging at the sides
    if p.y < 3.6 and p.z < .42: v.co.z += b * .55; v.co.x += math.copysign(.10 * b, p.x)
    k = max(0, -4.9 - p.y) / 1.7  # nose stove in
    if k > 0: v.co.y += k * .55 + .12 * N(p, 2.2, 8) * k; v.co.z += k * k * .28; v.co.x += k * .16 + .1 * N(p, 2.4, 9) * k
crumple(Front, cf)
def ct(v):
    p = v.co.copy(); v.co += Vector((N(p, 1.0, 11), 0, N(p, 1.0, 12))) * .06
    q = max(0, p.y - 6.2); v.co.x += .035 * q * q; v.co.z -= .02 * q * q  # boom kinked by the impact
    if p.z > 2.1 and p.y > 9.5: v.co.x += (p.z - 2.1) * .35
crumple(Tail, ct); crumple(Wing, lambda v: setattr(v, 'co', v.co + Vector((0, N(v.co, 1.5, 21), N(v.co, 1.5, 22))) * .06 - Vector((0, 0, .06 * (v.co.x - 1.5) ** 2))))
# ---- inner structure: ribs, bulkheads, a cabin you pass through
def inner(o, y0, y1, step, inset=.05, floor=None):
    """Frames follow the hull, found by casting rays from the axis."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get(); t = BVHTree.FromObject(o, dg); vs, fs = [], []; y = y0
    while y <= y1:
        c = Vector((0, y, 1.35)); ring = []
        for i in range(28):
            a = i / 28 * 2 * math.pi; d = Vector((math.cos(a), 0, math.sin(a))); h = t.ray_cast(c, d, 2.2); ring.append(h[3] if h[0] else None)
        good = [r for r in ring if r]; m = sum(good) / len(good) if good else 1
        for i in range(28):
            r0, r1 = ring[i], ring[(i + 1) % 28]
            if not r0 or not r1 or max(r0, r1) > 1.9: continue
            a0, a1 = i / 28 * 2 * math.pi, (i + 1) / 28 * 2 * math.pi; b = len(vs)
            for (r, a) in ((r0 - inset, a0), (r1 - inset, a1), (r1 - inset - .09, a1), (r0 - inset - .09, a0)):
                for dy in (-.02, .02): vs.append((c.x + r * math.cos(a), y + dy, c.z + r * math.sin(a)))
            q = lambda *k: fs.append([b + z for z in k]); q(0, 2, 4, 6); q(7, 5, 3, 1); q(6, 4, 5, 7); q(0, 1, 3, 2)
        y += step
    me = bpy.data.meshes.new('ribs'); me.from_pydata(vs, [], fs); r = bpy.data.objects.new('ribs', me); S.collection.objects.link(r); return r
def boxes(name, bs):
    vs, fs = [], []
    for (c, s) in bs:
        b = len(vs); vs += [(c[0] + x * s[0] / 2, c[1] + y * s[1] / 2, c[2] + z * s[2] / 2) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]; fs += [[b + i for i in f] for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3))]
    me = bpy.data.meshes.new(name); me.from_pydata(vs, [], fs); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o
ri = inner(Front, 1.6, 3.2, .4); rt = inner(Tail, 3.9, 6.5, .52)
cab = boxes('cab', [((0, -1.45, .36), (1.44, 2.9, .05)), ((0, -2.86, 1.08), (1.44, .05, 1.42)), ((0, 0, 1.08), (1.44, .05, 1.42)), ((0, -1.45, 1.8), (1.4, 2.9, .05))] + [((s * .69, y, 1.08), (.06, .07, 1.4)) for s in (-1, 1) for y in (-2.8, -1.32, -.6)] + [((s * .5, -.65, .7), (.42, 1.25, .06)) for s in (-1, 1)] + [((s * .68, -.65, 1.0), (.05, 1.25, .5)) for s in (-1, 1)] + [((0, 1.7, 1.2), (1.2, .06, 1.2)), ((.3, 2.2, 1.1), (.45, .8, .5)), ((-.35, 2.0, 1.6), (.35, 1.0, .3)), ((0, 2.2, .82), (1.0, 1.1, .05))])
def cables(n, y0, y1, seed):
    q = random.Random(seed); cu = bpy.data.curves.new('cab', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = .012; cu.bevel_resolution = 1; cu.resolution_u = 4
    for _ in range(n):
        s = cu.splines.new('BEZIER'); a = q.uniform(.2, 2.9); p = Vector((math.cos(a) * .7, y0, 1.35 + math.sin(a) * .75)); s.bezier_points.add(2); e = p + Vector((q.uniform(-.3, .3), (y1 - y0) * q.uniform(.5, 1), -q.uniform(.2, .9)))
        for k, w in enumerate((p, (p + e) / 2 + Vector((0, 0, -.12)), e)): bp = s.bezier_points[k]; bp.co = w; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    o = bpy.data.objects.new('cables', cu); S.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target='MESH'); return bpy.context.view_layer.objects.active
dark = bpy.data.materials.new('M_MetalGreen'); rub = bpy.data.materials.new('M_Rubber'); skin = bpy.data.materials.new('M_Wreck')
def cubeuv(o, scale=1.0):
    uv = o.data.uv_layers.new(name='UVMap') if not o.data.uv_layers else o.data.uv_layers[0]; uv.name = 'UVMap'
    for p in o.data.polygons:
        a = max(range(3), key=lambda i: abs(p.normal[i]))
        for li in p.loop_indices: c = o.data.vertices[o.data.loops[li].vertex_index].co; uv.data[li].uv = [(c.y, c.z), (c.x, c.z), (c.x, c.y)][a]
def give(o, m): o.data.materials.clear(); o.data.materials.append(m)
for o in (ri, rt, cab): give(o, dark); cubeuv(o)
c1 = cables(9, 2.9, 4.1, 1); c2 = cables(7, 4.2, 3.2, 2)
for o in (c1, c2): give(o, rub); cubeuv(o)
for o in [Front, Tail, Wing] + [bpy.data.objects[f'Wreck_Blade{i}'] for i in (1, 2)]: orig = o.data.materials[0]; o.data.uv_layers[0].name = 'UVMap'
# ---- torn panels: bits of the hull skin, flattened and curled
hull = dup(Tail, 'src')
def panel(i, y0, y1, a0, a1):
    p = dup(bpy.data.objects['src'], f'p{i}')
    def f(bm):
        dead = [q for q in bm.faces if not (y0 < q.calc_center_median().y < y1 and a0 < math.atan2(q.calc_center_median().z - 1.5, q.calc_center_median().x) < a1)]; bmesh.ops.delete(bm, geom=dead, context='FACES')
        for _ in range(3): bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > .16], cuts=1)
        bmesh.ops.delete(bm, geom=[q for q in bm.faces if any(e.is_boundary for e in q.edges) and R.random() < .45], context='FACES')
    edit(p, f)
    if len(p.data.vertices) < 12: bpy.data.objects.remove(p); print('@@ panel', i, 'empty'); return None
    n = sum((q.normal * q.area for q in p.data.polygons), Vector()).normalized(); m = sum((v.co for v in p.data.vertices), Vector()) / len(p.data.vertices); p.data.transform(n.rotation_difference(Vector((0, 0, 1))).to_matrix().to_4x4() @ Matrix.Translation(-m))
    for v in p.data.vertices: q = v.co; v.co = Vector((q.x, q.y, q.z * .6 + .16 * (q.x * .8 + q.y * .5) ** 2 + .04 * N(q, 2.5, i)))
    lo = min(v.co.z for v in p.data.vertices); p.data.transform(Matrix.Translation((0, 0, -lo))); p.name = p.data.name = f'Wreck_Panel{i}'; return p
panels = [panel(1, 4.4, 5.8, .1, 1.5), panel(2, 5.8, 7.2, 1.6, 3.1), panel(3, 4.2, 5.4, 1.7, 3.0), panel(4, 7.0, 8.6, .1, 1.5)]; bpy.data.objects.remove(bpy.data.objects['src'])
# ---- repaint: soot, dust, scraped metal, no markings. Baked through the original UVs at 4K.
size = 4096; img = {n: bpy.data.images.new('T_Wreck_' + n, size, size) for n in ('BC', 'N', 'RG')}
for n in ('N', 'RG'): img[n].colorspace_settings.name = 'Non-Color'
t = orig.node_tree; nd = t.nodes; ln = t.links; b = next(n for n in nd if n.type == 'BSDF_PRINCIPLED')
def new(kind, **kw): n = nd.new(kind); [setattr(n, k, v) for k, v in kw.items()]; return n
def math_(op, x, y): n = new('ShaderNodeMath', operation=op); [ln.new(v, n.inputs[i]) if hasattr(v, 'links') else setattr(n.inputs[i], 'default_value', v) for i, v in enumerate((x, y))]; return n.outputs[0]
def mix(f, x, y): n = new('ShaderNodeMix', data_type='RGBA'); [ln.new(v, n.inputs[i]) if hasattr(v, 'links') else setattr(n.inputs[i], 'default_value', v) for i, v in ((0, f), (6, x), (7, y))]; return n.outputs[2]
def fbm(scale, lo, hi, detail=8, vec=None): n = new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; ln.new(vec or geo, n.inputs['Vector']); r = new('ShaderNodeMapRange', clamp=True); r.inputs[1].default_value = lo; r.inputs[2].default_value = hi; ln.new(n.outputs[0], r.inputs[0]); return r.outputs[0]
geo = new('ShaderNodeNewGeometry').outputs['Position']; sep = new('ShaderNodeSeparateXYZ'); ln.new(geo, sep.inputs[0]); X, Y, Z = sep.outputs
def ball(x, y, z, r, soft, ns=.35):
    d = new('ShaderNodeVectorMath', operation='DISTANCE'); ln.new(geo, d.inputs[0]); d.inputs[1].default_value = (x, y, z); n = new('ShaderNodeMapRange', clamp=True); n.inputs[1].default_value = r + soft; n.inputs[2].default_value = r - soft; ln.new(math_('ADD', d.outputs['Value'], math_('MULTIPLY', math_('SUBTRACT', fbm(2.2, 0, 1), .5), ns * 4)), n.inputs[0]); return n.outputs[0]
base = b.inputs['Base Color'].links[0].from_socket; rough = b.inputs['Roughness'].links[0].from_socket; metal = b.inputs['Metallic'].links[0].from_socket
hs = new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = .55; hs.inputs['Value'].default_value = .62; ln.new(base, hs.inputs['Color']); col = hs.outputs[0]
sx = new('ShaderNodeSeparateColor'); ln.new(base, sx.inputs[0]); blue = new('ShaderNodeMapRange', clamp=True); blue.inputs[1].default_value = .03; blue.inputs[2].default_value = .10; ln.new(math_('SUBTRACT', sx.outputs[2], sx.outputs[0]), blue.inputs[0]); col = mix(blue.outputs[0], col, (.27, .27, .24, 1))  # sky-blue belly becomes plain grey
red = new('ShaderNodeMapRange', clamp=True); red.inputs[1].default_value = .05; red.inputs[2].default_value = .12; ln.new(math_('SUBTRACT', sx.outputs[0], sx.outputs[2]), red.inputs[0])
camo = mix(fbm(1.1, .47, .53, 2), (.115, .115, .095, 1), (.045, .052, .035, 1)); mark = None
for q in ((-.9, -3.55, 1.45, .62), (.9, -3.55, 1.45, .62), (-1, 2.2, 1.55, .85), (1, 2.2, 1.55, .85), (-.7, 4.35, 1.75, .8), (.7, 4.35, 1.75, .8), (-.5, 9.0, 1.75, 1.35), (.5, 9.0, 1.75, 1.35)): f = ball(*q, .05, 0); mark = f if mark is None else math_('MAXIMUM', mark, f)
col = mix(mark, col, camo); col = mix(math_('MULTIPLY', red.outputs[0], fbm(3, .3, .5)), col, camo)
chips = math_('MULTIPLY', fbm(9, .66, .69, 12), fbm(1.6, .46, .6)); col = mix(chips, col, (.30, .30, .29, 1)); scr = new('ShaderNodeMapping'); scr.inputs['Scale'].default_value = (14, .7, 14); ln.new(geo, scr.inputs[0]); lines = math_('MULTIPLY', fbm(3, .62, .66, 6, scr.outputs[0]), fbm(1.2, .45, .6)); col = mix(lines, col, (.25, .24, .22, 1))
rust = math_('MULTIPLY', fbm(5, .55, .72, 10), fbm(1.3, .42, .62)); col = mix(math_('MULTIPLY', rust, .75), col, (.17, .075, .03, 1))
soot = None
for q in ((0, 3.4, 1.8, 1.7), (0, .4, 2.75, 1.5), (0, 4.4, 1.9, 1.3), (-1.1, 1.4, 2.0, 1.0), (0, -5.9, 1.2, .8)): f = ball(*q, .75); soot = f if soot is None else math_('MAXIMUM', soot, f)
sootc = mix(fbm(4, .35, .7), (.012, .011, .010, 1), (.055, .048, .042, 1)); col = mix(math_('MULTIPLY', soot, .93), col, sootc)
nz = new('ShaderNodeSeparateXYZ'); ln.new(new('ShaderNodeNewGeometry').outputs['Normal'], nz.inputs[0]); up = new('ShaderNodeMapRange', clamp=True); up.inputs[1].default_value = .35; up.inputs[2].default_value = .95; ln.new(nz.outputs[2], up.inputs[0]); lowz = new('ShaderNodeMapRange', clamp=True); lowz.inputs[1].default_value = 1.15; lowz.inputs[2].default_value = .15; ln.new(math_('ADD', Z, math_('MULTIPLY', math_('SUBTRACT', fbm(2.4, 0, 1), .5), 1.0)), lowz.inputs[0])
hi_ = new('ShaderNodeMapRange', clamp=True); hi_.inputs[1].default_value = 3.3; hi_.inputs[2].default_value = 2.6; hi_.inputs[3].default_value = .3; ln.new(Z, hi_.inputs[0]); clean = math_('MULTIPLY', hi_.outputs[0], math_('SUBTRACT', 1, math_('MULTIPLY', soot, .75)))
dust = math_('MINIMUM', math_('ADD', math_('MULTIPLY', math_('MULTIPLY', up.outputs[0], fbm(2.6, .36, .7)), clean), math_('MULTIPLY', lowz.outputs[0], fbm(5, .25, .55))), .88); col = mix(dust, col, (.40, .30, .195, 1))
ro = mix(chips, rough, (.42, .42, .42, 1)); ro = mix(soot, ro, (.93, .93, .93, 1)); ro = mix(dust, ro, (.96, .96, .96, 1)); me_ = math_('MULTIPLY', math_('MAXIMUM', math_('MULTIPLY', metal, .2), chips), math_('SUBTRACT', 1, math_('MAXIMUM', dust, soot)))
old = b.inputs['Normal'].links[0].from_socket; bp = new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .5; bp.inputs['Distance'].default_value = .006; ln.new(old, bp.inputs['Normal']); ln.new(math_('ADD', math_('MULTIPLY', fbm(9, .3, .8, 12), .8), math_('MULTIPLY', chips, -.7)), bp.inputs['Height']); ln.new(bp.outputs[0], b.inputs['Normal'])
em = new('ShaderNodeEmission'); mo = next(n for n in nd if n.type == 'OUTPUT_MATERIAL'); tgt = new('ShaderNodeTexImage'); nd.active = tgt
S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.cycles.samples = 1; S.render.bake.margin = 8; S.render.bake.use_clear = False
paint = [Front, Tail, Wing]  # the loose blades share the UVs of the ones on the hub
def bake(n, typ, sock):
    tgt.image = img[n]
    if sock is not None: ln.new(sock, em.inputs[0]); ln.new(em.outputs[0], mo.inputs[0])
    else: ln.new(b.outputs[0], mo.inputs[0])
    for i, o in enumerate(paint):
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type=typ)
rg = new('ShaderNodeCombineColor'); r1 = new('ShaderNodeSeparateColor'); ln.new(ro, r1.inputs[0]); ln.new(me_, rg.inputs[0]); ln.new(r1.outputs[0], rg.inputs[1])
for o in paint: o.data.calc_loop_triangles()
bake('BC', 'EMIT', col); bake('RG', 'EMIT', rg.outputs[0]); bake('N', 'NORMAL', None)
for n, i in img.items(): i.filepath_raw = f'{out}/T_Wreck_{n}.png'; i.file_format = 'PNG'; i.save()
a = np.empty(size * size * 4, np.float32); img['RG'].pixels.foreach_get(a); a = a.reshape(-1, 4); m = np.ones_like(a); m[:, 0] = a[:, 0]; m[:, 2] = 0; m[:, 3] = 1 - a[:, 1]; mi = bpy.data.images.new('T_Wreck_MAS', size, size, alpha=True); mi.colorspace_settings.name = 'Non-Color'; mi.alpha_mode = 'CHANNEL_PACKED'; mi.pixels.foreach_set(m.ravel()); mi.filepath_raw = f'{out}/T_Wreck_MAS.png'; mi.file_format = 'PNG'; mi.save(); os.remove(f'{out}/T_Wreck_RG.png')
# ---- finish
Front = join('Wreck_Front', [Front, ri, cab, c1]); Tail = join('Wreck_Tail', [Tail, rt, c2])
for o in bpy.data.objects:
    if o.type == 'MESH':
        for i, m in enumerate(o.data.materials):
            if m == orig: o.data.materials[i] = skin
Tail.data.transform(Matrix.Translation((0, -7.4, 0))); Wing.data.transform(Matrix.Translation((-2.5, -.7, -.9)))
obs = [o for o in bpy.data.objects if o.name.startswith('Wreck_')]; bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True); print('@@', o.name, [round(x, 2) for x in o.dimensions], sum(len(p.vertices) - 2 for p in o.data.polygons), [m.name for m in o.data.materials])
bpy.context.view_layer.objects.active = Front; bpy.ops.wm.save_as_mainfile(filepath=out + '/wreck.blend'); bpy.ops.export_scene.fbx(filepath=f'{out}/Wreck.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False)
