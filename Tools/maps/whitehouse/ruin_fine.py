"""Fine things, broken: gilt chair, sofa, gala table, slashed paintings, bust, grand piano, china cabinet.   Blender ... -P Tools/maps/whitehouse/ruin_fine.py [-- Name ...]
Sofa, bust, piano and cabinet are cut from the whole ones as they lie in Props/ (make those first)."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from joinery import *
import random, bmesh
from mathutils import noise
from mathutils.bvhtree import BVHTree
from ruin import stick, lump, shard, jagged
from rooms import ballchair, setting, candelabra
from art import STY
ALL.clear()
G, SP, GS, GE = 'GoldLeaf', 'Splinter', 'GlassShard', 'GlassEdge'; UPZ = Vector((0, 0, 1))
def whole(name, keep=lambda c, m, n: True, mats=lambda m: m):
    """The largest level of a prop on disk as a Mesh; keep(middle of a face, material, normal)."""
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{HOME}Props/{name}/SM_{name}.fbx'); o = next(o for o in bpy.data.objects if o.type == 'MESH' and o.name in (name, name + '_LOD0')); g = Mesh(); me = o.data; M = o.matrix_world; uv = me.uv_layers[0].data; N = M.to_3x3().inverted().transposed()
    for f in me.polygons:
        m = me.materials[f.material_index].name[2:].split('.0')[0]; P = [M @ me.vertices[i].co for i in f.vertices]
        if keep(sum(P, Vector()) / len(P), m, (N @ f.normal).normalized()): g.quad(P, [tuple(uv[i].uv) for i in f.loop_indices], mats(m), True)
    return g
def tuft(m, at, s, mat, r):
    """A flock of stuffing: a soft uneven ball."""
    o = r.uniform(0, 99); g = Mesh(); g.ball((0, 0, 0), s * .5, mat, 8, 5, (1.3, .9, .46)); g.v = [tuple(Vector(v) * (1 + 1.3 * noise.noise(Vector(v) / s * 2.6 + Vector((o, 0, 0))))) for v in g.v]; m.add(g, T(at) @ R(r.uniform(0, 360)) @ R(r.uniform(-30, 30), 'X'))
def thin(g, ratio, sharp=50):
    """The same with fewer triangles."""
    o = g.object('thin', .0002, sharp, False); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = ratio; bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); me = o.data; ul = me.uv_layers[0].data; m = Mesh()
    for f in me.polygons: m.quad([me.vertices[i].co.copy() for i in f.vertices], [tuple(ul[i].uv) for i in f.loop_indices], me.materials[f.material_index].name.split('.0')[0], True)
    bpy.data.objects.remove(o); return m
def tree(g): return BVHTree.FromPolygons([Vector(v) for v in g.v], g.f)
def splinters(m, at, n, r, mat, spread=.4, l=(.05, .2), z=.012): [stick(m, *(lambda c, a, h: ((c[0] - math.cos(a) * h, c[1] - math.sin(a) * h, z), (c[0] + math.cos(a) * h, c[1] + math.sin(a) * h, z + r.uniform(0, .02))))((at[0] + r.gauss(0, spread), at[1] + r.gauss(0, spread)), r.uniform(0, 3.1), r.uniform(*l) / 2), r.uniform(.010, .026), .009, r.choice(mat), r, .05) for _ in range(n)]
def snapped(m, a, b, rad, wood, r, inner=SP):
    """A thin round post from a that ends in splinters at b."""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); m.tube([a, b], rad, wood, 7, caps=False); s = d.orthogonal().normalized(); t = d.cross(s)
    for i in range(5): an = TAU * i / 5 + r.uniform(-.3, .3); o = (s * math.cos(an) + t * math.sin(an)) * rad * .62; p = b + o - d * .01; q = b + o * r.uniform(.3, 1.4) + d * r.uniform(.02, .07); w = (s * -math.sin(an) + t * math.cos(an)) * rad * .5; n = o.normalized() * rad * .35; [m.quad(x, [(0, 0), (.02, 0), (.01, .05)], inner) for x in ((p - w + n, p + w + n, q), (p + w - n, p - w - n, q), (p + w + n, p + w - n, q), (p - w - n, p - w + n, q))]
# ---------------------------------------------------------------- chair
@prop
def ChairGalaBroken():
    """Smashed over somebody: seat with three legs on its side, the back torn off beside it, a leg by itself. Light collider."""
    k = Kit('ChairGalaBroken', sharp=34); m = k.m; r = random.Random(4); g = Mesh()
    g.leg((-.185, -.19, 0), .43, G, .017, 'turned', 8); snapped(g, (.185, -.19, .43), (.187, -.19, .30), .015, G, r); g.box((0, 0, .435), (.41, .41, .035), G, .008); g.cushion((0, -.004, .472), (.39, .385, .07), 'VelvetRed', .4, 6, flat=True)
    for s in (-1, 1): g.tube([(s * .17, .20, 0), (s * .175, .185, .22), (s * .175, .18, .44)], [.013, .015, .017], G, 8); snapped(g, (s * .175, .18, .44), (s * .173, .19, .53 + .05 * s), .015, G, r)
    for a, b in (((-.185, -.19), (-.173, .19)),): g.tube([(*a, .17), (*b, .17)], .008, G, 6)
    snapped(g, (.173, .19, .17), (.176, .02, .17), .008, G, r); snapped(g, (-.185, -.19, .17), (-.05, -.185, .165), .008, G, r)
    gash(g, tree(g), [(-.12, -.14, 1), (-.03, -.02, 1), (.05, .02, 1), (.13, .10, 1)], (0, 0, -1), .045, 'VelvetRed', 'Wadding', r, .02)
    M = R(-28) @ R(78, 'Y') @ R(8, 'X'); g.v = [tuple(M @ Vector(v)) for v in g.v]; lo = min(v[2] for v in g.v); m.add(g, T((-.16, -.02, -lo + .001)))
    b = Mesh(); [b.tube([(s * .173, 0, .10 if s > 0 else 0), (s * .17, .02, .22), (s * .165, .05, .42)], [.015, .014, .012], G, 8) for s in (-1, 1)]; [b.lathe([(.012, 0), (.018, .01), (0, .035)], G, 8, (s * .165, .051, .415)) for s in (-1, 1)]; [b.tube([(-.168, y, z), (0, y + .018, z + .012), (.168, y, z)], .010, G, 7) for z, y in ((.40, .047), (.20, .015))]
    [b.tube([(x, .025 + (.012 if i == 2 else 0), .205), (x + (.05 if i == 2 else 0), .058, .405 if i != 2 else .33)], .006, G, 6) for i, x in enumerate((-.10, -.05, 0, .05, .10)) if i != 3]; snapped(b, (-.173, 0, .02), (-.175, -.004, -.04), .014, G, r); M = R(148) @ R(-86, 'X'); b.v = [tuple(M @ Vector(v)) for v in b.v]; lo = min(v[2] for v in b.v); m.add(b, T((.30, .20, -lo + .001)))
    l = Mesh(); l.leg((0, 0, 0), .30, G, .017, 'turned', 8); snapped(l, (0, 0, .29), (0, 0, .31), .013, G, r); m.add(l, T((.10, -.36, .020)) @ R(-64) @ R(90, 'Y')); splinters(m, (.1, 0), 14, r, (G, SP, SP), .22, (.03, .12)); k.col((-.16, -.02, .16), (.46, .44, .32)); k.save()
# ---------------------------------------------------------------- cuts in cloth
def gash(m, bvh, pts, look, w, cloth, fill, r, flap=.03, n=None, bulge=.012, uv=None):
    """A long cut in something stuffed: pts are thrown onto the surface along look; the middle swells out, the edges curl."""
    L = Vector(look).normalized(); Q = []; n = n or 9; pts = [Vector(p) for p in bez(pts, n)]
    for i, p in enumerate(pts):
        h = bvh.ray_cast(p - L * .5, L, 3); 
        if h[0] is None: continue
        no = h[1] if h[1].dot(L) < 0 else -h[1]; Q.append((h[0], no, i / n))
    for i, (p, no, t) in enumerate(Q): a = Q[max(0, i - 1)][0]; b = Q[min(len(Q) - 1, i + 1)][0]; d = (b - a).normalized(); s = no.cross(d).normalized(); ww = w * math.sin(math.pi * min(1, max(0, t))) ** .7 * r.uniform(.75, 1.15) * .5 + .002; Q[i] = (p, no, s, ww, d)
    row = lambda q: [q[0] + q[2] * (q[3] * x) + q[1] * (z * min(1, q[3] / (w * .3))) for x, z in ((-1, .002), (-.5, bulge * r.uniform(.6, 1.2)), (0, bulge * r.uniform(.8, 1.5)), (.5, bulge * r.uniform(.6, 1.2)), (1, .002))]; R_ = [row(q) for q in Q]
    for i in range(len(Q) - 1):
        for j in range(4): q = [R_[i][j], R_[i + 1][j], R_[i + 1][j + 1], R_[i][j + 1]]; q = q if (q[1] - q[0]).cross(q[2] - q[0]).dot(Q[i][1]) > 0 else q[::-1]; m.quad(q, [(a.x + a.y, a.z + a.y) for a in q], fill, True)
        for s in (-1, 1):
            if r.random() < .22: continue
            a, b = Q[i], Q[i + 1]; e = [q[0] + q[2] * s * q[3] + q[1] * .001 for q in (a, b)]; o = [q[0] + q[2] * s * (q[3] + flap * r.uniform(.3, .9)) + q[1] * flap * r.uniform(.25, .8) for q in (a, b)]; q = [e[0], e[1], o[1], o[0]]; u = uv(e[0]) if uv else None; U = [(u[0] + .01 * c[0], u[1] + .01 * c[1]) for c in ((0, 0), (1, 0), (1, 1), (0, 1))] if u else [(c.x + c.y, c.z) for c in q]; m.quad(q, U, cloth, True); m.quad([x - Q[i][1] * .003 for x in q[::-1]], U[::-1], cloth, True)
@prop
def SofaTorn():
    """The red sofa: one front leg gone, the seat burst open to its springs, three claws through the back. Dirt is in its picture."""
    k = Kit('SofaTorn', 'Fabric', sharp=50); r = random.Random(11); n0 = noise.noise
    src = whole('SofaRed', mats=lambda m: 'SofaTorn'); bv = tree(src); kd = []; al = 0
    for f in src.f: kd.append((sum((Vector(src.v[i]) for i in f), Vector()) / len(f), src.uv[al])); al += len(f)
    uvat = lambda p: min(kd, key=lambda q: (q[0] - p).length_squared)[1]; C = Vector((.42, -.10)); rad = lambda a: 1 + .28 * math.sin(a * 3 + 1) + .15 * math.sin(a * 7)
    inside = lambda c, e=1: ((c.x - C.x) / .27) ** 2 + ((c.y - C.y) / .17) ** 2 < (e * rad(math.atan2((c.y - C.y) / .17, (c.x - C.x) / .27))) ** 2
    cut = lambda c, m, n: not (inside(c) and .36 < c.z < .56 and n.z > .3) and not (c.x < -.86 and c.y < -.28 and c.z < .205); g = whole('SofaRed', cut, lambda m: 'SofaTorn')
    N = 26; ring = [Vector((C.x + .27 * rad(a) * math.cos(a), C.y + .17 * rad(a) * math.sin(a), 0)) for a in [TAU * i / N for i in range(N)]]; top = []
    for p in ring: h = bv.ray_cast(Vector((p.x, p.y, .62)), Vector((0, 0, -1)), .5); top.append(h[0] if h[0] else Vector((p.x, p.y, .47)))
    c3 = Vector((C.x, C.y, .335))
    for i in range(N):
        j = (i + 1) % N; a, b = top[i], top[j]; ai, bi = a.lerp(c3, .22), b.lerp(c3, .22); ai.z = bi.z = .36; g.quad([a + UPZ * .004, b + UPZ * .004, bi, ai], [(i * .06, 0), (i * .06 + .06, 0), (i * .06 + .06, .1), (i * .06, .1)][::1], 'Wadding', True); g.quad([ai, bi, c3], [(ai.x, ai.y), (bi.x, bi.y), (c3.x, c3.y)], 'LinenGrey', True)
        o = lambda p: p + (p - C.to_3d()).normalized().to_2d().to_3d() * r.uniform(-.05, .03) + UPZ * r.uniform(.02, .075)
        if r.random() < .8: u = uvat(a); q = [a, b, o(b), o(a)]; U = [(u[0], u[1]), (u[0] + .01, u[1]), (u[0] + .01, u[1] + .01), (u[0], u[1] + .01)]; g.quad(q, U, 'SofaTorn', True); g.quad([x + UPZ * .004 for x in q[::-1]], U[::-1], 'SofaTorn', True)
    for i in range(7):
        x, y = C.x + (-.17 + .115 * (i % 4)) + r.uniform(-.02, .02), C.y - .055 + .11 * (i // 4) + r.uniform(-.02, .02); h = r.uniform(.12, .27); tl = (r.uniform(-.09, .09), r.uniform(-.09, .06)); q = 26; g.tube([(x + tl[0] * t * t + .034 * (1 - .2 * math.sin(t * 3)) * math.cos(t * TAU * 5), y + tl[1] * t * t + .034 * math.sin(t * TAU * 5), .335 + h * t) for t in [j / q for j in range(q + 1)]], .0032, 'Bronze', 4)
    for i in range(24): a = r.uniform(0, TAU); q = r.uniform(.78, 1.22); s = r.uniform(.04, .11); p = Vector((C.x + .27 * q * math.cos(a), C.y + .17 * q * math.sin(a), .375 if q < 1 else .475)); tuft(g, p, s, 'Wadding', r)
    for d, z in ((0, 0), (.13, .02), (.25, -.015)): gash(g, bv, [(-.62 + d, 0, .92 + z), (-.52 + d, 0, .80), (-.40 + d, 0, .70), (-.33 + d, 0, .56)], (0, 1, 0), .046, 'SofaTorn', 'Wadding', r, .028, 9, .014, uvat)
    P = Vector((.9, -.35, 0)); M = T((0, 0, 0)) @ T(P) @ R(-5.2, 'Y') @ R(3.4, 'X') @ T(-P); g.v = [tuple(M @ Vector(v)) for v in g.v]; lo = min(v[2] for v in g.v); k.m.add(g, T((0, 0, -lo - .004)))
    l = Mesh(); l.leg((0, 0, 0), .19, 'Mahogany', .030, 'turned', 10); snapped(l, (0, 0, .18), (0, 0, .20), .022, 'Mahogany', r); k.m.add(l, T((-1.02, -.52, .030)) @ R(40) @ R(90, 'Y'))
    for i in range(22): a, q = r.uniform(-2.6, -.5), r.uniform(.45, .85) + r.uniform(0, .3); s = r.uniform(.03, .11); tuft(k.m, (.25 + q * math.cos(a), .05 + q * math.sin(a), s * .14), s, 'Wadding', r)
    k.col((0, 0, .22), (1.92, .74, .44)); k.col((0, .27, .66), (1.90, .24, .54)); [k.col((s * .88, -.04, .5), (.16, .66, .34)) for s in (-1, 1)]; k.save()
# ---------------------------------------------------------------- table
@prop
def GalaTableHalf():
    """Half a gala table: stands on its legs at one end (+X in Unity), snapped across the middle, the broken edge on the floor. The cloth is dragged down with everything on it."""
    k = Kit('GalaTableHalf', sharp=40); m = k.m; r = random.Random(8); L, W, H = 1.30, 1.46, .745; ang = math.asin((H - .03) / (L + .02)); X0 = -.62; E = Vector((X0, 0, H)); dx, dz = math.cos(ang), -math.sin(ang); at = lambda u, y, up=0.: Vector((X0 + u * dx + up * math.sin(ang), y, H + u * dz + up * math.cos(ang)))
    B = T((X0, 0, H)) @ R(math.degrees(ang), 'Y')
    for i in range(9): y = -W / 2 + W * (i + .5) / 9; g = Mesh(); e = L + r.uniform(-.13, .10); stick(g, (0, y, -.016), (e, y, -.016), W / 9 - .002, .028, 'Mahogany', r, .13); m.add(g, B)
    m.add(_box((L * .8, .03, .10), 'Mahogany'), B @ T((L * .42, -W / 2 + .10, -.08))); m.add(_box((L * .8, .03, .10), 'Mahogany'), B @ T((L * .42, W / 2 - .10, -.08)))
    for s in (-1, 1): m.leg((X0 + .07, s * (W / 2 - .10), 0), H - .06, 'Mahogany', .034, 'turned', 10)
    drop = .52; nu, nv = 30, 36
    def f(u, v):
        a = -drop + u * (drop + L - .20 + .16 * noise.noise(Vector((v * 6, 3, 1))) + .06 * noise.noise(Vector((v * 23, 7, 1)))); b = (v - .5) * (W + 2 * drop); y = max(-W / 2, min(W / 2, b)); over = max(0, abs(b) - W / 2); sy = 1 if b > 0 else -1; p = at(max(0, a), y, .012); w = .018 * math.sin(b * 9 + 1) + .022 * noise.noise(Vector((a * 3, b * 3, 2)))
        p.z += abs(w) * .9 * min(1, over * 9 + max(0, a) * .8)
        o2 = max(0, -a); fold = .030 * math.sin((b if o2 > over else a) * 21) + .014 * math.sin((b + a) * 37)
        if o2 > 0: h = min(o2, p.z - .02); p = p + Vector((-.012 - fold * min(1, o2 * 4) * (h / o2) - (o2 - h) * .8 - .02, 0, -h))
        if over > 0: h = min(over, p.z - .014); p = p + Vector((0, sy * (.012 + (fold + .03) * min(1, over * 4) * (h / over) ** 2 + (over - h) * .8), -h))
        p.z = max(p.z, .008 + .022 * max(0, noise.noise(Vector((a * 7, b * 7, 5))))); return tuple(p)
    m.cloth(f, nu, nv, 'ClothStained', (1, 1)); q = random.Random(3)      # one layer, the material shows both sides: a second one behind it came through in squares
    for u, y in ((1.01, -.47),): st = Mesh(); setting(st, Matrix.Identity(4), q); m.add(st, B @ T((u, y, .020)) @ R(q.uniform(0, 360)))      # what did not break slid down to the edge; one place only: two plates over the broken edge were a face with teeth
    for x, y, a in ((.34, -.52, 14), (.48, .30, -9), (.22, .66, 24)): g = Mesh(); g.lathe([(.07, .000), (.118, .013), (.118, .016), (.07, .004), (0, .004)], 'Porcelain', 14); m.add(g, T((X0 + L * dx + x, y, .034)) @ R(a * 9) @ R(a, 'X'))
    g = Mesh(); candelabra(g, .46, 5, .16, False); m.add(g, T((X0 + L * dx + .20, .16, .17)) @ R(-24) @ R(86, 'Y') @ T((0, 0, -.05)))
    for i in range(16):
        c = Vector((X0 + L * dx + r.uniform(-.12, .52), r.uniform(-.75, .75), .014)); a = r.uniform(0, 360); s = r.uniform(.05, .12); g = Mesh(); g.lathe([(.02, .008), (.118, .021), (.118, .024), (.02, .012)], 'Porcelain', 5, a0=0, a1=r.uniform(60, 170)); m.add(g, T(c) @ R(a) @ R(r.uniform(-14, 14), 'X'))
    for i in range(20): shard(m, T((X0 + L * dx + r.uniform(-.1, .5), r.uniform(-.7, .7), .012)) @ R(r.uniform(0, 360)) @ R(88, 'X'), r.uniform(.02, .07), r.uniform(.03, .10), r)
    splinters(m, (X0 + L * dx + .18, 0), 14, r, ('Mahogany', SP), .22, (.05, .22), .016); cx = sum(v[0] for v in m.v) / len(m.v); k.col((X0 + .25, 0, .30), (.62, 1.46, .60)); k.col((X0 + .82, 0, .13), (.56, 1.46, .26)); k.save()
def _box(size, m, b=.003): g = Mesh(); g.box((0, 0, 0), size, m, b); return g
# ---------------------------------------------------------------- paintings
def canvas(w, h, pic, slits, r, nx=15, sag=(), hole=None):
    """The picture as a cloth with cuts: slits = [((x, z), (x, z), opening, curl)], in metres from the middle. hole = a torn-off part: f(x, z) -> True where nothing is left. Back of the cloth in raw canvas."""
    bm = bmesh.new(); ny = max(4, round(nx * h / w)); bmesh.ops.create_grid(bm, x_segments=nx, y_segments=ny, size=.5); [setattr(v, 'co', Vector((v.co.x * w, v.co.y * h, 0))) for v in bm.verts]; S_ = []
    for a, b, o, c in slits:
        a, b = Vector((*a, 0)), Vector((*b, 0)); d = (b - a).normalized(); n = Vector((-d.y, d.x, 0)); res = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=a, plane_no=n, dist=1e-5); [bmesh.ops.bisect_plane(bm, geom=list({g for f in bm.faces if (f.calc_center_median() - p).length < .25 for g in (f, *f.edges, *f.verts)}), plane_co=p, plane_no=d, dist=1e-5) for p in (a, b)]; S_.append((a, b, d, n, (b - a).length, o, c))
    cutv = {}; bm.verts.ensure_lookup_table()
    for k, (a, b, d, n, L, o, c) in enumerate(S_):
        es = [e for e in bm.edges if all(abs((v.co - a).dot(n)) < 2e-4 for v in e.verts) and all(-1e-3 < (v.co - a).dot(d) < L + 1e-3 for v in e.verts)]; bmesh.ops.split_edges(bm, edges=es)
    at = {f: f.calc_center_median() for f in bm.faces}; new = {}
    for v in bm.verts:
        p = v.co.copy(); off = Vector((0, 0, 0)); mid = sum((at[f] for f in v.link_faces), Vector()) / max(1, len(v.link_faces))
        for a, b, d, n, L, o, c in S_:
            t = (p - a).dot(d) / L; s = (p - a).dot(n); side = 1 if (mid - a).dot(n) > 0 else -1
            if -.02 < t < 1.02: q = math.sin(math.pi * max(0, min(1, t))) ** .8; fall = math.exp(-(abs(s) / (o * 1.5 + .02)) ** 1.3); off += n * side * o * .5 * q * fall; off.z += c * q * fall * (1.25 if side < 0 else .55) * (1 + .4 * noise.noise(p * 14))
        off.z += .006 * noise.noise(p * 6) * 2; e = min(1, 14 * min(w / 2 - abs(p.x), h / 2 - abs(p.y))); new[v] = p + off * max(0, e)
        for (x0, z0, rr, dz, fz) in sag: q = math.exp(-((p.x - x0) ** 2 + (p.y - z0) ** 2) / rr ** 2); new[v] += Vector((0, -dz * q, fz * q))
    m = Mesh()
    def lip(a, b, out, wd):
        """A strip that rolls off the cut and shows its raw back. a, b on the edge, out = away from the opening."""
        A, B = [Vector((p.x, -p.z - .011, p.y)) for p in (a, b)]; o = Vector((out.x, 0, out.y)); rows = [(0, 0), (.55, -.014), (1.0, -.004)]; W_ = [wd * (1 + 1.1 * noise.noise(X * 21)) for X in (A, B)]; P = [[X + o * u * q + Vector((0, y * u / .03, 0)) for X, u in zip((A, B), W_)] for q, y in rows]
        for i in (0, 1): q = [P[i][0], P[i][1], P[i + 1][1], P[i + 1][0]]; q = q if (q[1] - q[0]).cross(q[2] - q[0]).y < 0 else q[::-1]; m.quad(q, [(p.x, p.z) for p in q], 'CanvasBack', True)
    for e in bm.edges:
        if not e.is_boundary: continue
        p = (e.verts[0].co + e.verts[1].co) / 2; f = e.link_faces[0]; q = at[f]
        for a, b, d, n, L, o, c in S_:
            t = (p - a).dot(d) / L
            if abs((p - a).dot(n)) < 3e-4 and .02 < t < .98: side = 1 if (q - a).dot(n) > 0 else -1; lip(new[e.verts[0]], new[e.verts[1]], n * side, c * .80); break
    if hole:
        for v in bm.verts:
            z = hole(v.co.x, v.co.y)
            if abs(z - 1) < .42:      # the nearest points of the cloth move onto the edge of the hole
                lo, hi = .4, 1.8; c = Vector((*hole.c, 0)); q = v.co - c
                for _ in range(16): t = (lo + hi) / 2; w_ = c + q * t; lo, hi = (t, hi) if hole(w_.x, w_.y) < 1 else (lo, t)
                new[v] = new[v] + (c + q * lo - v.co); v.co = c + q * lo
        for f in bm.faces: at[f] = f.calc_center_median()
        for e in bm.edges:
            s_ = [hole(at[f].x, at[f].y) < .985 for f in e.link_faces]
            if len(s_) == 2 and s_[0] != s_[1]: p = (e.verts[0].co + e.verts[1].co) / 2 - Vector((*hole.c, 0)); lip(new[e.verts[0]], new[e.verts[1]], p.normalized(), .034)
    for f in bm.faces:
        c = at[f]
        if hole and hole(c.x, c.y) < .985: continue
        P = [new[v] for v in f.verts]; U = [(v.co.x / w + .5, v.co.y / h + .5) for v in f.verts]; Q = [(p.x, -p.z - .010, p.y) for p in P]; m.quad(Q, U, pic, True); m.quad([(x, y + .003, z) for x, y, z in Q[::-1]], [(a * w, b * h) for a, b in U[::-1]], 'CanvasBack', True)
    return m
def frame_sides(w, h, style, broken=(), r=None):
    """The four sides of a frame by themselves (0 below, 1 right, 2 above, 3 left), each a Mesh in place, so that they can come loose."""
    pr = [(-x, y) for x, y in STY[style]][::-1]; F = 'GoldLeaf' if style != 'dark' else 'WalnutDark'; W, H = w - .012, h - .012; whole_ = Mesh(); whole_.sweep([(W / 2, -H / 2, 0), (W / 2, H / 2, 0), (-W / 2, H / 2, 0), (-W / 2, -H / 2, 0)], pr, F, closed=True); n = len(pr); f = Mesh(); f.add(whole_, R(90, 'X')); out = []; al = 0
    for i in range(4):
        g = Mesh(); fs = f.f[i * n:(i + 1) * n]
        for t in fs: g.quad([f.v[a] for a in t], f.uv[al:al + 4], F); al += 4
        for q in (0, 1):      # the bare mitre
            cap = [Vector(f.v[t[(1, 2)[q]]]) if False else Vector(f.v[t[0 if q == 0 else 3]]) for t in fs]; cc = sum(cap, Vector()) / n; [g.quad(x, [(0, 0), (.02, 0), (.01, .02)], SP) for a in range(n) for x in ((cc, cap[a], cap[(a + 1) % n]), (cc, cap[(a + 1) % n], cap[a]))]
        out.append(g)
    return out          # right, above, left, below
def slashed(name, pic, w, h, style, slits, turn=0., loose={}, **c):
    k = Kit(name, 'Wood', collider='none', sharp=40); g = Mesh(); r = random.Random(name); g.add(canvas(w, h, 'Slashed_' + pic, slits, r, **c)); b = .004; g.quad([(-w / 2, -b * .2, -h / 2), (w / 2, -b * .2, -h / 2), (w / 2, -b * .2, h / 2), (-w / 2, -b * .2, h / 2)], [(0, 0), (w, 0), (w, h), (0, h)], 'Void')
    for i, s in enumerate(frame_sides(w, h, style)): g.add(s, loose.get(i, Matrix.Identity(4)))
    k.m.add(g, R(turn, 'Y')); k.save()
@prop
def PaintingSlashed1():
    """The general, four claws from the left shoulder down."""
    slashed('PaintingSlashed1', 'General', .96, 1.20, 'plain', [((-.33 + .115 * i, .40 - .02 * i), (.02 + .115 * i, -.36 - .05 * (i % 2)), .034 + .010 * (i % 2), .030) for i in range(4)], -2.5)
@prop
def PaintingSlashed2():
    """The bride: her face is cut out, a flap of cloth hangs."""
    face = lambda x, z: math.sqrt((x / .125) ** 2 + ((z - .215) / .155) ** 2) / (1 + .13 * math.sin(math.atan2(z - .215, x) * 5) + .07 * math.sin(math.atan2(z - .215, x) * 11)); face.c = (0, .215)
    slashed('PaintingSlashed2', 'Bride', .82, 1.02, 'plain', [((-.20, .12), (.17, -.34), .045, .040), ((.02, .02), (.30, .30), .030, .035)], 3.5, hole=face, nx=22)
@prop
def PaintingSlashed3():
    """A river, cut from side to side; the lower half sags out of a frame that has come apart at one corner, and hangs askew."""
    M = T((-.73, -.02, -.50)) @ R(-7, 'Y') @ T((.73, 0, .50)); slashed('PaintingSlashed3', 'River', 1.50, 1.03, 'plain', [((-.62, .16), (.60, -.06), .10, .075), ((-.30, .10), (-.12, -.40), .030, .035)], -7, {3: M}, sag=[(.05, .02, .40, .05, .05)], nx=22)
@prop
def PaintingFallen():
    """Came down from the wall and burst: lies face up, one side of the frame off, the cloth trodden through. Origin: middle, on the floor; the head of the picture towards the wall (-Z in Unity)."""
    k = Kit('PaintingFallen', 'Wood', collider='none', sharp=40); r = random.Random(5); g = canvas(.82, 1.02, 'Slashed_Merchant', [((-.24, .20), (.18, -.20), .07, .050), ((.10, .16), (-.12, -.26), .05, .040)], r, sag=[(-.02, -.03, .20, 0, -.012)], nx=16); S4 = frame_sides(.82, 1.02, 'plain'); off = {0: T((.12, .0, .05)) @ R(9, 'Y'), 3: T((0, 0, -.015)) @ R(-3, 'Y')}
    [g.add(s, off.get(i, Matrix.Identity(4))) for i, s in enumerate(S4)]; f = Mesh(); f.add(g, R(17) @ R(-90, 'X')); lo = min(v[2] for v in f.v); k.m.add(f, T((0, 0, -lo + .002))); [lump(k.m, (r.gauss(.05, .35), r.gauss(-.2, .4), .008), r.uniform(.015, .05), 'Splinter' if i % 3 else 'GoldLeaf', r, .5) for i in range(16)]; splinters(k.m, (.4, -.2), 9, r, (G, SP), .20, (.05, .16)); k.save()
# ---------------------------------------------------------------- bust
def neck(c): return -1 if abs(c.x) > .115 and c.z < .40 else c.z - (.318 + .25 * c.y + .030 * noise.noise(c * 14) + .012 * noise.noise(c * 45))
def cut_bust(keep_low):
    """Cuts the bust at the neck with an uneven surface and closes the wound with rough stone."""
    g = whole('BustMarble'); bm = bmesh.new(); vs = [bm.verts.new(v) for v in g.v]; ul = bm.loops.layers.uv.new('u'); al = 0
    for f in g.f:
        try:
            q = bm.faces.new([vs[i] for i in f])
            for l, u in zip(q.loops, g.uv[al:al + len(f)]): l[ul].uv = u
        except ValueError: pass
        al += len(f)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.triangulate(bm, faces=bm.faces); [setattr(v, 'co', v.co - UPZ * neck(v.co)) for v in bm.verts if abs(neck(v.co)) < .016]; dead = [f for f in bm.faces if (neck(f.calc_center_median()) > 0) == keep_low]; bmesh.ops.delete(bm, geom=dead, context='FACES'); [setattr(v, 'co', v.co - UPZ * neck(v.co)) for v in bm.verts if v.is_boundary and abs(neck(v.co)) < (.06 if keep_low else .02)]; m = Mesh()
    for f in bm.faces: m.quad([v.co.copy() for v in f.verts], [tuple(l[ul].uv) for l in f.loops], 'BustMarble', True)
    E = [e for e in bm.edges if e.is_boundary and abs(neck((e.verts[0].co + e.verts[1].co) / 2)) < .03]; c = sum(((e.verts[0].co + e.verts[1].co) / 2 for e in E), Vector()) / max(1, len(E)); c.z -= neck(c) if keep_low else 0; s = 1 if keep_low else -1
    for e in E:
        f = e.link_faces[0]; a, b = [v.co.copy() for v in e.verts]; h = lambda p, t: p.lerp(c, t) + UPZ * s * (.006 * math.sin(t * 3) + .012 * noise.noise(p.lerp(c, t) * 38))
        for t0, t1 in ((0, .35), (.35, .7), (.7, 1)):
            q = [a if t0 == 0 else h(a, t0), b if t0 == 0 else h(b, t0), h(b, t1), h(a, t1)]; q = q[:3] if t1 == 1 else q; n = (q[1] - q[0]).cross(q[2] - q[0]); q = q if n.z * s > 0 else q[::-1]; m.quad(q, [(p.x * 2, p.y * 2) for p in q], 'MarbleWhite')
    return m
@prop
def BustHeadless():
    """The marble bust, its head struck off. On Pedestal or lying about; the head is BustHead."""
    k = Kit('BustHeadless', 'Tile', collider='convex', sharp=60); k.m = cut_bust(True); k.save()
@prop
def BustHead():
    """The head that belongs to it, on its cheek, with chips of marble."""
    k = Kit('BustHead', 'Tile', collider='none', sharp=60); r = random.Random(2); g = thin(cut_bust(False), .55, 60); c = sum((Vector(v) for v in g.v), Vector()) / len(g.v); M = R(-25) @ R(100, 'Y') @ R(-12, 'X') @ T(-c); g.v = [tuple(M @ Vector(v)) for v in g.v]; lo = min(v[2] for v in g.v); k.m.add(g, T((0, 0, -lo))); [lump(k.m, (r.gauss(.03, .14), r.gauss(0, .14), .006), r.uniform(.01, .045), 'MarbleWhite', r, .6) for _ in range(26)]; k.save()
# ---------------------------------------------------------------- piano
@prop
def PianoWreck():
    """The grand piano with its right front leg gone: down on one corner, the lid slid off to the floor, strings burst out, keys lost. Keys to +Z like PianoGrand."""
    k = Kit('PianoWreck', 'Wood', sharp=36); r = random.Random(6); dirty = lambda m: 'LacquerDusty' if m == 'LacquerBlack' else m; plane = lambda c: .77 + .70 * (c.x + .77); lid_ = lambda c, m: 'Lacquer' in m and c.z > .80 and abs(c.z - plane(c)) < .11 and c.y > -.75 and c.x > -.75
    leg = lambda c: c.x > .58 and c.y < -.90 and c.z < .485; body = whole('PianoGrand', lambda c, m, n: not lid_(c, m) and not (c.z > .785) and not leg(c) and not (m == 'Ivory' and c.z > .5 and r.random() < .22), dirty); lid = whole('PianoGrand', lambda c, m, n: lid_(c, m), dirty); one = whole('PianoGrand', lambda c, m, n: leg(c), dirty); body = thin(body, .62)
    for i in range(26):
        x = -.60 + 1.0 * r.random(); y = r.uniform(-.75, .5); z = .73; h = r.uniform(.12, .46); d = r.uniform(-.25, .3); a = r.uniform(0, 6); q = r.uniform(.02, .07); n = 9; body.tube([(x + d * t * t + q * t * math.cos(a + t * 9), y + .3 * d * t + q * t * math.sin(a + t * 9), z + h * math.sin(t * 2.2)) for t in [j / n for j in range(n + 1)]], .0022, 'Brass' if i % 3 else 'SteelDark', 3, caps=False)
    splinters(body, (.1, .1), 12, r, ('Splinter', 'WalnutDark'), .25, (.08, .3), .75)
    P1, P2 = Vector((-.655, -1.065, 0)), Vector((-.31, 1.07, 0)); ax = (P2 - P1).normalized(); q = max((Matrix.Rotation(math.radians(s * 17.6), 4, ax) for s in (-1, 1)), key=lambda M: -((T(P1) @ M @ T(-P1)) @ Vector((.78, -1.32, .5))).z); M = T(P1) @ q @ T(-P1); body.v = [tuple(M @ Vector(v)) for v in body.v]; body.v = [(x, y, max(z, .002)) for x, y, z in body.v]; k.m.add(body)
    L = T((-.77, 0, .77)); f = L @ R(math.degrees(math.atan(.70)), 'Y') @ L.inverted(); lid.v = [tuple(f @ Vector(v)) for v in lid.v]; c = [sum(v[i] for v in lid.v) / len(lid.v) for i in range(3)]; e = Mesh(); e.add(lid, R(7) @ R(36, 'Y') @ T((-c[0], -c[1], -c[2]))); lo = min(v[2] for v in e.v); k.m.add(e, T((.98, .16, -lo + .004)))
    g = Mesh(); c = [sum(v[i] for v in one.v) / len(one.v) for i in range(3)]; g.add(one, R(52) @ R(88, 'Y') @ T((-c[0], -c[1], -c[2]))); lo = min(v[2] for v in g.v); k.m.add(g, T((.10, -1.62, -lo + .002))); splinters(k.m, (.45, -1.45), 14, r, ('Splinter', 'LacquerDusty'), .20, (.05, .22))
    for i in range(15): g = Mesh(); g.box((0, 0, 0), (.0215, .145, .014), 'Ivory' if i % 3 else 'LacquerBlack', .001); k.m.add(g, T((r.uniform(-.5, .9), -1.42 - abs(r.gauss(0, .16)), .009 + .004 * (i % 3))) @ R(r.uniform(0, 360)) @ R(r.uniform(-4, 4), 'X'))
    k.col((-.30, .10, .55), (.85, 2.3, .62)); k.col((.42, -.20, .36), (.75, 2.0, .62)); k.col((1.15, .16, .20), (.85, 1.8, .40)); k.save()
# ---------------------------------------------------------------- cabinet
@prop
def CabinetSmashed():
    """The china cabinet: panes broken to teeth, one door below hanging open and black behind, the china in pieces on the floor in front."""
    k = Kit('CabinetSmashed', 'Wood', sharp=40); r = random.Random(9); door = lambda c: .485 < c.x < .905 and c.y < -.272 and .125 < c.z < .855; fix = lambda m: m.replace('_', '.')
    g = whole('CabinetGlass', lambda c, m, n: not m.endswith('_2') and not door(c), fix); d = whole('CabinetGlass', lambda c, m, n: not m.endswith('_2') and door(c), fix); w = [(.49, -.274, .13), (.90, -.274, .13), (.90, -.274, .85), (.49, -.274, .85)]; g.quad(w, [(0, 0), (1, 0), (1, 1), (0, 1)], 'Void'); H = Vector((.90, -.285, 0)); k.m.add(d, T(H) @ R(82) @ R(5, 'Y') @ T(-H + Vector((0, 0, -.02))))
    for x0, x1 in ((-.90, -.335), (-.29, .29), (.335, .90)):
        for z0, z1 in ((1.47, 1.96),):
            if True: j = Mesh(); jagged(j, 0, x1 - x0, 0, z1 - z0, r, r.uniform(.45, 1.15)); g.add(j, T((x0, -.040, z0)))
    for z in (.93, 1.42, 1.70):
        g.box((0, .14, z), (1.88, .32, .018), 'WalnutDark', .002)
        for i in range(7):
            if r.random() < .55: c = Vector((r.uniform(-.85, .85), r.uniform(.05, .24), z + .010)); [g.lathe([(.05, .004), (.110, .018), (.110, .021), (.05, .008), (0, .008)], 'Porcelain', 10, (c.x, c.y, c.z + .008 * q)) for q in range(r.randint(1, 3))] if r.random() < .6 else g.add(broken_plate(r), T(c + UPZ * .01) @ R(r.uniform(0, 360)) @ R(r.uniform(0, 30), 'X'))
    k.m.add(g)
    for i in range(24): k.m.add(broken_plate(r), T((max(-.95, min(.95, r.gauss(-.1, .5))), -.50 - abs(r.gauss(0, .22)), .006)) @ R(r.uniform(0, 360)) @ R(r.uniform(-12, 12), 'X'))
    for i in range(30): shard(k.m, T((max(-.95, min(.95, r.gauss(0, .5))), -.42 - abs(r.gauss(0, .22)), .004 + .001 * (i % 5))) @ R(r.uniform(0, 360)) @ R(r.uniform(84, 90), 'X'), r.uniform(.03, .13), r.uniform(.04, .18), r)
    splinters(k.m, (0, -.55), 10, r, ('WalnutDark', 'Splinter'), .30, (.05, .2)); k.col((0, 0, .45), (2.02, .64, .90)); k.col((0, .13, 1.55), (2.0, .40, 1.40)); k.save()
def broken_plate(r): g = Mesh(); g.lathe([(0, .004), (.06, .005), (.118, .021), (.118, .024), (.05, .010), (0, .010)], 'Porcelain', r.randint(3, 5), a0=0, a1=r.uniform(60, 200)); return g
# ---------------------------------------------------------------- what the dressers missed
def hang(m, x0, x1, y, z, drop, r, mat, out=.034, floor=.006, back=.16):
    """Linen over an edge that runs along X at (y, z): from inside, over the edge, down in folds; what is too long lies on the floor in front."""
    o = r.uniform(0, 9); w = x1 - x0; tot = back + drop
    def f(u, v):
        d = v * tot * (1 + .16 * noise.noise(Vector((u * 3, o, 0)))); x = x0 + w * u; fold = .016 * math.sin(u * w * 46 + o) + .010 * math.sin(u * w * 91 + o * 2); t = d - back
        if t < 0: return (x, y + (-t) * .9, z + .012 + fold * .6 - (-t) * .25)
        h = min(t, z - floor); lie = t - h; return (x + .06 * noise.noise(Vector((u * 2, t * 4, o))) * t * 4, y - out - fold * min(1, t * 9) - .02 * t - lie * .85, max(floor + .010 * abs(fold) * 60 * min(1, lie * 5) * .4, z + .012 * (1 - min(1, t * 12)) - h))
    m.cloth(f, max(8, int(w * 34)), 11, mat, (w, tot), True, .004)
@prop
def DresserLooted():
    """A lady's dresser, its drawers torn out: two hang, one lies before it, linen over the edges. Back at the wall."""
    k = Kit('DresserLooted', 'Wood', sharp=36); m = k.m; r = random.Random(12); W, D, H = 1.10, .48, 1.30; MA, FL, BR = 'Mahogany', 'MahoganyFlame', 'Brass'; y0 = -.005
    for s in (-1, 1): m.box((s * (W / 2 - .02), y0 - D / 2, H / 2 + .02), (.04, D, H - .12), MA, .004); [m.leg((s * (W / 2 - .04), y, 0), .09, MA, .030, 'turned', 10) for y in (y0 - .05, y0 - D + .05)]
    m.box((0, y0 - .008, H / 2 + .03), (W - .06, .014, H - .14), 'WalnutDark', 0); m.box((0, y0 - D / 2, .11), (W - .02, D, .05), MA, .006); m.box((0, y0 - D / 2 - .008, H - .018), (W + .05, D + .04, .036), FL, .012); around(m, W, D, H - .092, CORNICE, MA, y0); around(m, W, D, .085, BEAD, MA, y0)
    rows = [(.150, .27), (.435, .27), (.720, .24), (.975, .21)]; F = y0 - D; fr = 'WalnutDark'
    for z, h in rows: m.box((0, y0 - D / 2, z - .010), (W - .08, D - .03, .016), fr, .002)
    m.box((0, y0 - D / 2, .975 + .105), (.026, D - .03, .215), fr, .002)
    def drawer(w, h, d=.42, broken=False):
        g = Mesh(); g.box((0, -.011, h / 2), (w, .022, h), FL, .005); panel(g, (0, -.022, h / 2), w - .05, h - .05, FL, None, .014, .004, MA); [g.lathe([(.020, 0), (.020, .004), (.009, .008), (.008, .020), (.018, .028), (.012, .038), (0, .040)], BR, 10, M=T((x, -.024, h / 2)) @ R(90, 'X')) for x in ((-w * .28, w * .28) if w > .6 else (0,))]
        for s in (-1, 1): g.box((s * (w / 2 - .016), d / 2, h / 2 - .01), (.012, d, h - .05), 'Splinter', .001)
        g.box((0, d / 2, .012), (w - .03, d, .008), 'Splinter', 0)
        if not broken: g.box((0, d - .006, h / 2 - .01), (w - .03, .012, h - .05), 'Splinter', .001)
        return g
    w1 = W - .09; w2 = (W - .09) / 2 - .015
    m.add(drawer(w1, .255), T((0, F + .40 - .42 - .20, .150)) @ R(5, 'X'))                                  # lowest: pulled far out, sagging
    m.add(drawer(w1, .195), T((.03, F - .19, .975 - .245)) @ R(3) @ R(9, 'X'))
    m.add(drawer(w2, .195), T((-W / 4 - .002, F - .012, .978)))                                              # the only one still shut
    g = drawer(w1, .255, broken=True); m.add(g, T((-.30, F - .86, .275)) @ R(24) @ R(180, 'Y') @ R(-7, 'X'))
    hang(m, -.42, -.02, F - .245, .405, .30, r, 'ClothStained'); hang(m, .10, .36, F - .245, .400, .44, r, 'LinenGrey'); hang(m, -.10, .40, F - .235, .930, .56, r, 'ClothStained'); hang(m, .10, .34, F - .01, .98, .34, r, 'VelvetGreen'); hang(m, -.48, -.22, F - .235, .930, .24, r, 'VelvetRed')
    def heap_(cx, cy, rad, hh, mat, o): m.cloth(lambda u, v: (cx + rad * (1 - v) * (1 + .25 * math.sin(u * TAU * 3 + o)) * math.cos(u * TAU), cy + rad * .7 * (1 - v) * (1 + .2 * math.sin(u * TAU * 2 + o)) * math.sin(u * TAU), .004 + hh * .8 * (v ** .6) * (1 + 1.1 * noise.noise(Vector((math.cos(u * TAU) * 2 * (1 - v), math.sin(u * TAU) * 2 * (1 - v), o)))) + .016 * math.sin(u * TAU * 7 + v * 6) * v * (1 - v) * 3), 22, 6, mat, (1.2, .4))
    heap_(.36, F - .62, .26, .09, 'ClothStained', 1); heap_(.05, F - .55, .17, .06, 'ClothStained', 4); heap_(-.55, F - .45, .15, .07, 'LinenGrey', 7)
    splinters(m, (0, F - .6), 7, r, ('Splinter', MA), .25, (.05, .16)); k.col((0, y0 - D / 2, H / 2), (W, D, H)); k.col((0, F - .12, .28), (W - .1, .24, .50)); k.save()
@prop
def CurtainFallen():
    """A gold curtain torn from its rail: over the sill (0.8 m) down to the floor and into the room; the gilt pelmet hangs by one end. Origin: wall at the floor, middle of the window."""
    k = Kit('CurtainFallen', 'Fabric', collider='none', sharp=60); m = k.m; r = random.Random(3); SI = .80; back, over, down, run = .10, .16, SI, 1.15; tot = back + over + down + run
    def f(u, v):
        d = v * tot * (1 - .10 * math.sin(u * 3.1) + .10 * noise.noise(Vector((u * 2.5, 1, 0)))); g = 1 - .24 * math.exp(-((d - back - over - .35) / .34) ** 2); x = (u - .5) * 1.70 * g + .10 * max(0, d - 1.0) * (u - .3); q = min(1, d * 6); fo = (.055 * math.sin(u * TAU * 7 + 1 + 1.5 * noise.noise(Vector((u * 3, 4, 0)))) + .022 * math.sin(u * TAU * 17 + d)) * q
        if d < back: return (x, -.03 - .02 * d, SI + .035 + .04 * noise.noise(Vector((u * 7, 0, 2))) + (back - d) * .5)
        d -= back
        if d < over: t = d / over; return (x, -.05 - d, SI + .030 + .022 * abs(math.sin(u * TAU * 8)) + .03 * math.sin(math.pi * t) * noise.noise(Vector((u * 6, t, 3))))
        d -= over
        if d < down - .02: return (x, -.05 - over - .070 - fo - .05 * (d / down) ** 2 - .05 * math.sin(d * 4) * .3, SI + .02 - d)
        d -= down - .02; lay = Vector((u * 6, d * 5, 5)); return (x + .10 * noise.noise(Vector((u * 2, d * 2, 7))), -.33 - fo * math.exp(-d * 5) - d * (1 + .30 * noise.noise(Vector((u * 3, 9, 0)))), max(.006, .014 + .13 * max(0, noise.noise(lay)) + .16 * abs(math.sin(u * TAU * 2.3 + d * 6)) ** 1.5 * math.exp(-((d - .12) / .22) ** 2) + .060 * abs(math.sin(u * TAU * 4.5 + d * 4 + 3 * noise.noise(lay * .4))) ** 1.6 * max(0, 1 - d / 1.25)))
    m.cloth(f, 46, 34, 'CurtainFilthy', (1, 1), True, .005); hem = [Vector(f(i / 46, 1)) + UPZ * .008 for i in range(47)]; m.tube(hem, .013, 'VelvetRed', 5)
    P = Mesh(); P.sweep([(1.92, 0, 0), (0, 0, 0)], [(0, 0), (.020, .0), (.034, .018), (.026, .050), (.048, .072), (.044, .100), (.066, .128), (.066, .150), (0, .150)], G); P.box((.96, -.006, .075), (1.90, .012, .13), 'Splinter', 0); [P.ball((.08 + .11 * i, -.052, .062), .017, G, 8, 5) for i in range(17)]; [feather(P, T((.96, -.066, .07)) @ R(90 * s + s * (i - 1) * 22, 'Y'), .15, .05, G, .15, False, 3) for s in (-1, 1) for i in range(3)]
    q = P; A = Vector((-.93, -.035, 3.28)); M = T(A) @ R(61, 'Y') @ R(4, 'Z') @ T((-.05, 0, -.07)); m.add(q, M)
    for i, (t, l, w) in enumerate(((.25, .50, .16), (.52, .85, .22), (.80, .34, .12))):            # rags still nailed to it
        c = M @ Vector((t * 1.92, -.04, .02)); o = i * 2.7; m.cloth(lambda u, v, c=c, l=l, w=w, o=o: (c.x + (u - .5) * w * (1 - .65 * v * (1 + .4 * math.sin(o))) + .04 * math.sin(v * 3 + o), c.y - .02 - .018 * math.sin(u * TAU * 1.5 + v * 3 + o), c.z - v * l * (1 - .5 * abs(u - .4 - .1 * i))), 6, 7, 'CurtainFilthy', (w / 1.9, l / tot), True, .004)
    [m.tube(bez([M @ Vector((x, 0, .03)), M @ Vector((x, 0, .03)) + Vector((.05, -.05, -.25)), M @ Vector((x, 0, .03)) + Vector((-.02, -.02, -.45))], 6), .006, 'VelvetRed', 5) for x in (.35, 1.75)]; m.box((-.93, -.02, 3.28), (.05, .04, .06), 'Iron', .004); k.save()
if __name__ == '__main__': main()
