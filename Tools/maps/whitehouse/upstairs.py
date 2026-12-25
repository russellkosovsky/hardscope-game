"""Upstairs, and pieces of ruin for every room: dust sheets that could be somebody (real cloth, dropped over a form), book cases, tea for six, dress forms, a broken banister, a rucked runner, toys, icicles.   Blender ... -P Tools/maps/whitehouse/upstairs.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import random
WP, G, MA, WD = 'WhitePaint', 'GoldLeaf', 'Mahogany', 'WalnutDark'
def smooth(a, b, x): t = max(0, min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t)
# ---------------------------------------------------------------- cloth over a form
def form(balls, bones=(), boxes=()):
    """What stands under the sheet. balls = (centre, radii), bones = (a, b, radius a, radius b), boxes = (centre, size, turn about z)."""
    ob = []
    for c, r in balls: bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, location=c); o = bpy.context.object; o.scale = r if isinstance(r, tuple) else (r, r, r); ob.append(o)
    for a, b, ra, rb in bones:
        a, b = Vector(a), Vector(b); bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=ra, radius2=rb, depth=(b - a).length, location=(a + b) / 2); o = bpy.context.object; o.rotation_euler = (b - a).to_track_quat('Z', 'Y').to_euler(); ob.append(o); bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=rb, location=b); ob.append(bpy.context.object)
    for c, z, t in boxes: bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=(0, 0, math.radians(t))); o = bpy.context.object; o.scale = z; ob.append(o)
    bpy.ops.mesh.primitive_plane_add(size=12); ob.append(bpy.context.object); bpy.ops.object.select_all(action='DESELECT')
    for o in ob: o.select_set(True)
    bpy.context.view_layer.objects.active = ob[0]; bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    for o in ob: o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .012; o.collision.cloth_friction = 14
def drape(size, at, turn=0, frames=110, n=72, tris=3900, stiff=6, seed=1, disc=False, crumple=0, mat='LinenWhite', keep=0, head=None):
    """Lets a linen sheet of this size fall from 'at' and gives it back as a Mesh of ours with UVs in metres. disc: a round one, whose hem lies evenly on the floor. head: middle of a head under it; the cloth there is made finer and drawn round, a sheet of 5 cm squares makes a box of it. keep: above this height nothing is thinned out. crumple: pushed together before it falls."""
    X = n; Y = max(8, round(n * size[1] / size[0])); r = random.Random(seed); q = Matrix.Rotation(math.radians(turn), 4, 'Z'); flat = []
    for j in range(Y + 1):
        for i in range(X + 1):
            u, v = i / X * 2 - 1, j / Y * 2 - 1
            if disc: u, v = u * math.sqrt(1 - v * v / 2), v * math.sqrt(1 - u * u / 2)
            flat.append((size[0] * u / 2, size[1] * v / 2))
    ph = [r.uniform(0, 6) for _ in range(6)]; W = lambda x, y: crumple * .16 * (math.sin(x * 9 + ph[0] + 1.5 * math.sin(y * 3 + ph[1])) + .6 * math.sin(y * 11 + x * 4 + ph[2]) + .5 * math.sin((x + y) * 17 + ph[3])); k = 1 - .30 * crumple
    V = [q @ Vector((x * k, y * k, W(x, y) + .004 * r.random())) + Vector(at) for x, y in flat]; F = [(a := j * (X + 1) + i, a + 1, a + X + 2, a + X + 1) for j in range(Y) for i in range(X)]
    me = bpy.data.meshes.new('cloth'); me.from_pydata(V, [], F); uv = me.uv_layers.new(name='UVMap')
    for l in me.loops: uv.data[l.index].uv = (flat[l.vertex_index][0] + size[0] / 2, flat[l.vertex_index][1] + size[1] / 2)
    o = bpy.data.objects.new('cloth', me); s = bpy.context.scene; s.collection.objects.link(o); m = o.modifiers.new('cloth', 'CLOTH'); c = m.settings; c.quality = 7; c.mass = .3; c.air_damping = 1.0; c.tension_stiffness = c.compression_stiffness = 20; c.shear_stiffness = 8; c.bending_stiffness = stiff * .1; c.bending_damping = .6; m.collision_settings.distance_min = .010; m.collision_settings.collision_quality = 3; m.collision_settings.use_self_collision = True; m.collision_settings.self_distance_min = .009; m.point_cache.frame_end = frames; s.frame_end = frames
    for f in range(1, frames + 1): s.frame_set(f)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); done = bpy.data.meshes.new_from_object(e); w = bpy.data.objects.new('w', done); s.collection.objects.link(w); bpy.ops.object.select_all(action='DESELECT'); w.select_set(True); bpy.context.view_layer.objects.active = w
    if head:
        import bmesh; b = bmesh.new(); b.from_mesh(done); C = Vector(head); near = lambda v: v.co.z > C.z - .16 and math.hypot(v.co.x - C.x, v.co.y - C.y) < .24; bmesh.ops.subdivide_edges(b, edges=[e for e in b.edges if near(e.verts[0]) and near(e.verts[1])], cuts=2, use_grid_fill=True)
        for v in b.verts:
            q = v.co - C; e = math.sqrt((q.x / .108) ** 2 + (q.y / .128) ** 2 + (q.z / .150) ** 2)
            if near(v) and 1e-3 < e < 1.9: v.co = v.co.lerp(C + q / e, smooth(-.13, .0, q.z) * (1 - smooth(1.35, 1.9, e)))
        for _ in range(2): bmesh.ops.smooth_vert(b, verts=[v for v in b.verts if near(v) and v.co.z < C.z - .02], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        b.to_mesh(done); b.free()
    d = w.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, tris / (2 * X * Y)); fine = [i for i, v in enumerate(done.vertices) if keep and v.co.z > keep]
    if fine: h = w.vertex_groups.new(name='head'); h.add(fine, 1, 'REPLACE'); d.vertex_group = 'head'; d.invert_vertex_group = True; d.vertex_group_factor = 40
    bpy.ops.object.modifier_apply(modifier='d'); g = Mesh(); u = done.uv_layers[0].data
    for p in done.polygons: g.quad([done.vertices[i].co.copy() for i in p.vertices], [tuple(u[l].uv) for l in p.loop_indices], mat, True)
    return g
def fallen(*a, floor=True, extra=None, **k):
    bpy.ops.wm.read_factory_settings(use_empty=True); form(*a); g = drape(**k); g.v = [(x, y, max(z - .010, .003) if floor else z) for x, y, z in g.v]; extra and extra(g); return g
def sheeted(name, cols, *a, lods=3, **k): g = fallen(*a, **k); t = Kit(name, 'Fabric', sharp=80, lods=lods, collider='boxes' if cols else 'none'); t.m.add(g); [t.col(*c) for c in cols]; t.save()
def person(h=1.74, bow=.05, lean=0, arms=((-.27, -.02, .82), (.27, -.02, .82))):
    """Head, shoulders, arms, hips of nobody. The front looks to -Y."""
    z = h / 1.74; H = (lean, -bow, 1.60 * z); B = [(H, (.085, .105, .135)), ((lean * .6, 0, 1.34 * z), (.20, .115, .12)), ((lean * .4, .01, 1.16 * z), (.165, .12, .20)), ((0, .01, .93 * z), (.17, .125, .14))]
    return B, [((lean * .8, 0, 1.38 * z), H, .06, .055)] + [((s * .20 + lean * .6, 0, 1.385 * z), (a[0], a[1], (a[2] + .24) * z), .062, .045) for s, a in zip((-1, 1), arms)] + [((s * .20 + lean * .6, 0, 1.385 * z), (s * .20 + lean * .6, 0, 1.39 * z), .065, .068) for s in (-1, 1)] + [((s * .09, .01, .9 * z), (s * .11, 0, .05), .09, .07) for s in (-1, 1)]
@prop
def SheetedStanding():
    b, c = person(1.76, .04); sheeted('SheetedStanding', [((0, 0, .9), (.60, .46, 1.75))], b, c, size=(3.85, 3.85), disc=True, at=(0, 0, 1.80), turn=38, seed=2, keep=1.36, tris=4400, head=(0, -.04, 1.625))
@prop
def SheetedBowed():
    b, c = person(1.66, .19, lean=.05, arms=((-.14, -.30, .92), (.15, -.28, .88))); sheeted('SheetedBowed', [((0, -.05, .82), (.60, .56, 1.62))], b, c, size=(3.6, 3.6), disc=True, at=(.03, -.05, 1.73), turn=12, seed=5)
@prop
def SheetedSeated():
    """An arm chair, and something in it."""
    B = [((0, -.03, 1.13), (.085, .10, .13)), ((0, .05, .90), (.20, .11, .10)), ((0, .06, .72), (.17, .13, .20))]; N = [((0, .05, .94), (0, -.01, 1.10), .06, .055)] + [((s * .11, .02, .56), (s * .13, -.42, .56), .085, .065) for s in (-1, 1)] + [((s * .13, -.42, .54), (s * .13, -.40, .08), .06, .05) for s in (-1, 1)] + [((s * .20, .05, .90), (s * .30, -.18, .66), .055, .045) for s in (-1, 1)]
    X = [((0, .02, .27), (.62, .64, .42), 0), ((0, .30, .62), (.66, .12, .72), 0)] + [((s * .33, -.02, .40), (.10, .60, .50), 0) for s in (-1, 1)]
    sheeted('SheetedSeated', [((0, 0, .32), (.86, .86, .64)), ((0, .18, .85), (.66, .42, .7))], B, N, X, size=(3.3, 3.3), disc=True, at=(0, .02, 1.32), turn=4, seed=7)
@prop
def SheetedMirror():
    """A tall standing mirror under a sheet."""
    sheeted('SheetedMirror', [((0, 0, .92), (.86, .40, 1.84))], [((0, 0, 1.84), (.10, .04, .07))], [], [((0, 0, .95), (.78, .07, 1.72), 0), ((0, 0, .05), (.80, .44, .08), 0)], size=(4.1, 4.0), disc=True, at=(0, 0, 1.96), turn=8, seed=9)
@prop
def SheetThrown():
    """A sheet pushed back, and nobody in it."""
    sheeted('SheetThrown', [], [((.35, .5, .02), (.18, .10, .09)), ((-.3, -.2, .0), (.12, .2, .07))], (), (), size=(1.7, 2.1), at=(0, 0, .42), turn=9, frames=90, tris=3000, stiff=14, crumple=.5, seed=31)
# ---------------------------------------------------------------- joinery
def bookcase(name, torn=False):
    """Built in, white, two bays of books. 2.3 wide, 2.75 high. Origin on the wall at the floor. torn: one shelf has come down, a third of the books lie before it."""
    k = Kit(name, 'Wood'); m = k.m; W, H, D = 2.2, 2.62, .36; r = random.Random(4); m.box((0, -D / 2 - .02, .30), (W, D + .04, .60), WP, .006); m.box((0, -.012, (H + .6) / 2), (W - .02, .02, H - .6), WP, 0); m.box((0, -D / 2 - .02, .62), (W + .06, D + .10, .04), WP, .010)
    for s in (-1, 1): m.box((s * (W / 2 - .03), -D / 2, (H + .62) / 2), (.06, D, H - .62), WP, .005); [m.box((s * W * .25, -D - .046, .30), (w, .014, h), WP, .005) for w, h in ((.88, .42), (.72, .27))]; m.ball((s * .06, -D - .06, .34), .016, 'Brass', 8, 6)
    m.box((0, -D / 2, (H + .62) / 2), (.07, D, H - .62), WP, .005); m.box((0, -D / 2, H), (W + .02, D + .02, .10), WP, .006); m.sweep([(-W / 2, 0, H + .05), (-W / 2, -D, H + .05), (W / 2, -D, H + .05), (W / 2, 0, H + .05)], [(0, 0), (0, .10), (.09, .10), (.08, .06), (.03, .03), (.02, 0)][::-1], WP)
    m.box((0, -D / 2 - .02, H + .13), (W + .10, D + .06, .03), WP, .006); cl = ['LeatherOxblood', 'LeatherBlack', 'VelvetGreen', 'VelvetBlue', 'WalnutDark', 'LeatherOxblood', 'PaperOld']; Z = [.64, 1.02, 1.42, 1.81, 2.20]
    for b in (-1, 1):
        x0, x1 = (-W / 2 + .06, -.035) if b < 0 else (.035, W / 2 - .06)
        for i, z in enumerate(Z):
            if torn and b > 0 and i == 3: m.box((0, 0, 0), (x1 - x0, D - .03, .026), WP, .003, T(((x0 + x1) / 2 + .02, -D / 2 - .02, z - .19)) @ R(17, 'Y') @ R(5, 'X')); continue
            if i: m.box(((x0 + x1) / 2, -D / 2 + .01, z - .013), (x1 - x0, D - .03, .026), WP, .003)
            x = x0 + .006; hm = (Z + [H - .05])[i + 1] - z - .06; run = 0
            while x < x1 - .05:
                if run <= 0: c = r.choice(cl); run = r.randint(2, 7); bh = hm * r.uniform(.66, .95); bd = r.uniform(.17, .23); bw = r.uniform(.028, .055); gap = r.random() < .16 and x > x0 + .1
                run -= 1
                if torn and r.random() < (.20 if i < 4 else .10): x += r.uniform(.10, .34); a = r.uniform(12, 30); run = 0; continue
                if gap: gap = False; x += r.uniform(.08, .22); a = r.uniform(9, 17); m.box((0, 0, 0), (bw, bd, bh), c, 0, T((x - math.sin(math.radians(a)) * bh / 2 + .01, -.05 - bd / 2, z + bh / 2 * math.cos(math.radians(a)) + .004)) @ R(-a, 'Y'), skip=((2, -1), (1, 1))); x += .02; continue
                w = bw * r.uniform(.92, 1.08); h = bh * r.uniform(.985, 1.0); y = -.05 - bd - r.choice((0, 0, .004, .012, .03))
                if x + w > x1 - .01: break
                m.box((x + w / 2, y + bd / 2, z + h / 2), (w - .002, bd, h), c, 0, skip=((2, -1), (1, 1)))
                if c != 'PaperOld': [m.box((x + w / 2, y - .0006, z + h * f), (w - .003, .002, .007), G, 0, skip=((1, 1), (2, 1), (2, -1), (0, 1), (0, -1))) for f in (.18, .80)]
                x += w
    for _ in range(46 if torn else 0): # on the floor, some open, face down
        c = r.choice(cl); w, d, h = r.uniform(.03, .05), r.uniform(.16, .21), r.uniform(.22, .30); x = r.gauss(.35, .55); y = -D - .14 - abs(r.gauss(0, .34)); q = max(0, 1 - (x - .35) ** 2 * 1.4 - (y + D + .3) ** 2 * 6); z = r.random() * .16 * q; M = T((max(-1.2, min(1.15, x)), y, z + w / 2 + .003)) @ R(r.uniform(0, 360)) @ R(r.gauss(0, 14 * q + 1), 'X') @ R(r.gauss(0, 14 * q + 1), 'Y')
        if r.random() < .22: [m.add(_leaf(c, d, h), T((M.translation.x, M.translation.y, .004 + z)) @ R(M.to_euler().z * 57.3) @ R(s_ * 24, 'Y')) for s_ in (-1, 1)]
        else: m.box((0, 0, 0), (h, d, w), c, .001, M); m.box((.004, .004, 0), (h - .004, d, w - .008), 'PaperOld', 0, M)
    k.col((0, -D / 2 - .02, .31), (W, D + .06, .62)); k.col((0, -D / 2, 1.7), (W, D, 2.2)); k.save()
def _leaf(c, d, h): g = Mesh(); g.box((d / 2, 0, .004), (d, h, .004), c, 0); g.box((d / 2 - .004, 0, -.004 + .012), (d - .01, h - .01, .012), 'PaperOld', 0); return g
@prop
def BookcaseHall(): bookcase('BookcaseHall')
@prop
def BookcaseSpilled(): bookcase('BookcaseSpilled', True)
@prop
def RunnerRucked():
    """4 m of the red runner that feet have pushed together: two folds across it, and one end thrown back over the rest, torn. Lies where RunnerRed would, along Z, 2 m wide."""
    k = Kit('RunnerRucked', 'Fabric', collider='none', sharp=70, lods=3); m = k.m; nu, nv = 14, 64; X = [-1, -.94, -.88, -.6, -.3, 0, .3, .6, .88, .94, 1]; r = random.Random(9)
    prof = []; y = -2.0; L = 0
    def bump(y): return .13 * math.exp(-((y + .75) / .085) ** 2) + .085 * math.exp(-((y + .38) / .07) ** 2) + .03 * math.exp(-((y - .3) / .2) ** 2)
    while y < 1.05: prof.append((y, .010 + bump(y))); y += .035
    prof += [(1.05 + .07 * math.sin(math.radians(a)), .080 - .070 * math.cos(math.radians(a))) for a in range(20, 181, 20)]; y = 1.05
    while y > -.02: y -= .05; prof.append((y, .060 + .035 * math.sin(y * 4.0) ** 2 + .075 * max(0, y - .6)))
    run = [0]
    for a, b in zip(prof, prof[1:]): run.append(run[-1] + math.dist(a, b))
    n = len(prof) - 1; tear = [r.uniform(0, .22) for _ in X]; skew = lambda x, j: .16 * x * max(0, (j - n * .60) / (n * .40)) + .05 * math.sin(x * 2.2) * math.exp(-((prof[j][0] + .55) / .4) ** 2)
    G_ = [[Vector((x + (.03 * math.sin(prof[j][0] * 3)), prof[j][0] + skew(x, j) + (tear[i] if j == n else 0), prof[j][1] * (1 + .25 * math.sin(x * 3.1 + 1) * (prof[j][1] > .03)))) for j in range(n + 1)] for i, x in enumerate(X)]
    for i in range(len(X) - 1):
        c = 'VelvetGold' if i in (1, len(X) - 3) else 'CarpetRed'
        for j in range(n): q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; uv = [(X[a], run[b]) for a, b in q]; m.quad([G_[a][b] for a, b in q], uv, c, True); m.quad([G_[a][b] - Vector((0, 0, .004)) * (1 if b < n * .62 else -1) for a, b in q[::-1]], uv[::-1], 'LinenGrey', True)
    k.save()
@prop
def BanisterPiece():
    """1.7 m of the stairs' hand rail, torn off, some of its bars still on it. Origin: middle of the rail, lying along X, bars to -Y."""
    k = Kit('BanisterPiece', 'Wood', collider='none'); m = k.m; r = random.Random(3); m.box((-.06, 0, 0), (1.50, .10, .06), WP, .014); m.box((-.06, 0, -.036), (1.5, .062, .02), WP, .004)
    for s, x0 in ((1, .69), (-1, -.81)): [m.box((x0 + s * L / 2, y, z), (L, .018, .014), 'Bark', .002) for y, z, L in ((-.036, .012, .13), (-.016, -.012, .20), (.006, .014, .09), (.026, -.006, .16), (.040, .010, .06))]
    for i in range(8):
        x = -.72 + i * .198
        if i in (2, 6): continue
        L = r.choice((.84, .84, .5, .3)); m.box((0, 0, -L / 2), (.034, .034, L), WP, .004, T((x, 0, -.03)) @ R(r.uniform(-5, 5), 'Y') @ R(r.uniform(-3, 6), 'X')); 
    g = Mesh(); g.add(m, R(-90, 'X')); k.m = g; k.save()
# ---------------------------------------------------------------- tea for six
def _cup(m, at, turn=0, tea=True, tip=False):
    g = Mesh(); g.lathe([(0, 0), (.040, 0), (.072, .012), (.076, .016), (.040, .007), (0, .006)], 'Porcelain', 18); g.lathe([(.0735, .0145), (.0765, .0162)], G, 18); c = Mesh(); c.lathe([(0, 0), (.022, 0), (.021, .006), (.034, .026), (.041, .052), (.043, .060), (.041, .060), (.038, .050), (.030, .024), (0, .010)], 'Porcelain', 16); c.lathe([(.0410, .0600), (.0432, .0604)], G, 16); c.tube(bez([(.038, 0, .050), (.072, 0, .056), (.066, 0, .014), (.030, 0, .020)], 7), .0032, 'Porcelain', 5)
    if tea and not tip: c.lathe([(.0365, .046), (0, .046)][::1], WD, 14)
    g.add(c, T((.03, .02, .034)) @ R(50, 'Z') @ R(84, 'Y') @ T((0, 0, -.02)) if tip else T((0, 0, .006))); g.box((.0, -.052, .0175), (.085, .006, .0022), 'Silver', .0005); g.lathe([(0, 0), (.011, .001), (.012, .003), (0, .002)], 'Silver', 8, (.050, -.052, .0165), squash=.7); m.add(g, T(at) @ R(turn))
@prop
def TeaForSix():
    """Tray, pot, milk, sugar, a cake under dust, four cups left; an arm went across the table and took the other two (TeaFloor). For a round table of 1.2 m; origin: the table top."""
    k = Kit('TeaForSix', 'Tile', collider='none'); m = k.m; m.lathe([(0, .004), (.205, .004), (.222, .018), (.230, .019), (.226, .013), (.208, 0), (0, 0)], 'Silver', 36, at=(.0, .02, 0)); pot = Mesh(); pot.lathe([(0, 0), (.046, 0), (.050, .008), (.044, .014), (.078, .055), (.086, .090), (.072, .128), (.044, .142), (.046, .147), (.030, .160), (.010, .168), (.008, .176), (.014, .184), (.009, .194), (0, .196)], 'Porcelain', 24); pot.lathe([(.0862, .086), (.0872, .090), (.0862, .094)], G, 24)
    pot.tube(bez([(.075, 0, .060), (.135, 0, .060), (.120, 0, .120), (.158, 0, .150)], 9), [.021, .019, .017, .015, .013, .012, .011, .010, .010, .011], 'Porcelain', 9); pot.tube(bez([(-.070, 0, .122), (-.160, 0, .150), (-.150, 0, .030), (-.074, 0, .052)], 10), .0065, 'Porcelain', 7); m.add(pot, T((-.05, .04, .006)) @ R(-35))
    jug = Mesh(); jug.lathe([(0, 0), (.026, 0), (.036, .030), (.030, .062), (.034, .078), (.031, .078), (.027, .060), (0, .020)], 'Porcelain', 16); jug.tube(bez([(-.030, 0, .066), (-.070, 0, .072), (-.062, 0, .020), (-.034, 0, .026)], 7), .0036, 'Porcelain', 5); m.add(jug, T((.10, -.04, .006)) @ R(20)); bowl = Mesh(); bowl.lathe([(0, 0), (.024, 0), (.044, .034), (.046, .048), (.043, .048), (.036, .036), (0, .034)], 'Porcelain', 16); r = random.Random(1); [bowl.box((r.uniform(-.02, .02), r.uniform(-.02, .02), .040 + r.random() * .012), (.012, .012, .012), 'Enamel', .001, R(0)) for _ in range(7)]; m.add(bowl, T((.10, .10, .006)))
    for i, a in enumerate((8, 66, 128, 187, 246, 309)): t = math.radians(a); i in (4, 5) or _cup(m, (.44 * math.cos(t), .44 * math.sin(t), 0), a + 90 + (i * 37 % 25), i != 2, i == 4)
    st = Mesh(); st.lathe([(0, 0), (.055, 0), (.050, .010), (.014, .026), (.012, .090), (.030, .100), (.130, .108), (.136, .116), (.128, .114), (0, .110)], 'Silver', 26); st.lathe([(.095, .111), (.098, .150), (.090, .166), (.0, .170)], 'PaperOld', 22, a0=70, a1=360); st.quad([(0, 0, .111), (.095 * math.cos(math.radians(70)), .095 * math.sin(math.radians(70)), .111), (.090 * math.cos(math.radians(70)), .090 * math.sin(math.radians(70)), .164), (0, 0, .168)], [(0, 0), (.1, 0), (.1, .06), (0, .06)], WD); st.quad([(0, 0, .111), (0, 0, .168), (.090, 0, .164), (.095, 0, .111)], [(0, 0), (0, .06), (.1, .06), (.1, 0)], WD); m.add(st, T((-.24, -.17, 0)) @ R(-110)); k.save()
@prop
def TeaFloor():
    """What fell from the table: two cups in pieces, saucers, a spoon, the lid. 0.9 across."""
    k = Kit('TeaFloor', 'Tile', collider='none', lods=2); m = k.m; r = random.Random(33); _cup(m, (.16, .10, .002), 70, False, True); m.lathe([(0, .001), (.040, .001), (.072, .012), (.075, .016), (.040, .007), (0, .006)], 'Porcelain', 9, a0=20, a1=215, M=T((-.18, -.10, .001)) @ R(14, 'X'))
    for i in range(26): a, d = r.uniform(0, TAU), r.uniform(.03, .42); L = r.uniform(.012, .040); c = [(0, 0), (L, r.uniform(-.2, .3) * L), (L * r.uniform(.3, .8), L * r.uniform(.5, 1))]; h = r.uniform(.003, .014); M = T((d * math.cos(a), d * math.sin(a), .002)) @ R(r.uniform(0, 360)) @ R(r.uniform(-20, 20), 'X'); g = Mesh(); g.quad([(x, y, h) for x, y in c], c, 'Porcelain'); g.quad([(x, y, h - .003) for x, y in c[::-1]], c, 'Porcelain'); m.add(g, M)
    m.box((-.05, .22, .004), (.12, .010, .004), 'Silver', .001, R(24)); m.lathe([(0, .004), (.044, .004), (.030, .018), (.010, .026), (.014, .040), (0, .048)], 'Porcelain', 16, M=T((.30, -.14, .012)) @ R(38, 'Y')); m.plate([(.17 * math.cos(a * TAU / 18) * (1 + .22 * math.sin(a * 2.3)), .11 * math.sin(a * TAU / 18) * (1 + .3 * math.sin(a * 1.7 + 1))) for a in range(18)], .0008, .0016, 'WalnutDark', T((.02, .02, 0))); k.save()
# ---------------------------------------------------------------- dressing room, nursery
def _torso(m, cloth, z=0):
    g = Mesh(); P = [(0, .96), (.10, .97), (.158, 1.00), (.150, 1.06), (.120, 1.16), (.128, 1.24), (.158, 1.33), (.165, 1.38), (.140, 1.45), (.070, 1.50), (.052, 1.53), (.050, 1.59)]; g.lathe(P, cloth, 26, squash=.74); m.add(g, T((0, 0, z)))
def _stand(m): m.lathe([(0, 1.585), (.050, 1.585), (.052, 1.600), (.030, 1.615), (.022, 1.640), (.030, 1.665), (.016, 1.690), (0, 1.700)], MA, 16); m.lathe([(.022, .16), (.030, .20), (.018, .26), (.026, .40), (.018, .60), (.018, .97)], MA, 12); [m.add(_leg(), R(120 * i + 30)) for i in range(3)]
def _leg(): g = Mesh(); g.tube(bez([(0, 0, .22), (0, -.12, .24), (0, -.22, .08), (0, -.33, .025)], 8), [.022, .022, .020, .019, .018, .017, .016, .018, .020], MA, 8); return g
@prop
def DressForm(): k = Kit('DressForm', 'Fabric'); _torso(k.m, 'LinenGrey'); _stand(k.m); k.col((0, 0, .85), (.42, .36, 1.7)); k.save()
def gown(name, cloth, seed, sash):
    k = Kit(name, 'Fabric', sharp=75); m = k.m; _torso(m, cloth); _stand(m); r = random.Random(seed); ph = [r.uniform(0, 6) for _ in range(4)]
    def f(u, v):
        a = u * TAU; t = v; rad = .128 + (.50 - .128) * (t ** .72) * (1 + .22 * max(0, math.sin(a)) * t); w = .055 * t * (math.sin(a * 11 + ph[0]) + .5 * math.sin(a * 17 + ph[1] + t * 2) + .4 * math.sin(a * 5 + ph[2])); z = 1.17 - 1.155 * t; return ((rad + w) * math.cos(a), (rad + w) * math.sin(a) * (.80 + .16 * t) + .10 * t * t * max(0, math.sin(a)), z)
    m.cloth(lambda u, v: f(1 - u, v), 66, 12, cloth, (2.6, 1.2)); m.lathe([(.130, 1.140), (.138, 1.150), (.138, 1.190), (.130, 1.200)], sash, 26, squash=.76)
    for s in (-1, 1): m.tube(bez([(s * .13, 0, 1.44), (s * .23, 0, 1.44), (s * .25, -.02, 1.30), (s * .235, -.04, 1.20)], 8), [.050, .066, .074, .078, .078, .074, .068, .060, .064], cloth, 12); m.tube([(s * .235, -.04, 1.20), (s * .245, -.05, 1.00), (s * .235, -.09, .84)], [.045, .036, .050], cloth, 10)
    k.col((0, 0, .85), (.62, .56, 1.7)); k.save()
@prop
def DressFormGown(): gown('DressFormGown', 'VelvetRed', 2, G)
@prop
def DressFormWhite(): gown('DressFormWhite', 'LinenWhite', 6, 'VelvetBlue')
@prop
def ToyBlocks():
    k = Kit('ToyBlocks', 'Wood', collider='none'); m = k.m; r = random.Random(12); C = ['EnamelRed', 'PaintYellow', 'EnamelGreen', 'Ivory', 'VelvetBlue', 'Ivory']; s = .055
    def b(x, y, z, a): c = r.choice(C); m.box((0, 0, 0), (s, s, s), 'Ivory', .004, T((x, y, z + s / 2)) @ R(a)); [m.box(((s / 2) * d[0], (s / 2) * d[1], 0), (.002 if d[0] else s * .74, .002 if d[1] else s * .74, s * .74), c, 0, T((x, y, z + s / 2)) @ R(a)) for d in ((1, 0), (-1, 0), (0, 1), (0, -1))]; m.box((x, y, z + s), (s * .74, s * .74, .002), c, 0, None if not a else None) if not a else None
    for i in range(7): b(.004 * r.uniform(-1, 1), .004 * r.uniform(-1, 1), i * s, r.uniform(-9, 9))
    for x, y in ((.09, -.10), (.16, -.02), (-.12, -.09), (.07, .11), (-.20, .05), (.25, -.16)): b(x, y, 0, r.uniform(5, 80))
    b(.12, -.06, s, 31); m.ball((-.32, -.10, .085), .085, 'EnamelRed', 20, 12); m.lathe([(.0855, -.012), (.0862, 0), (.0855, .012)], 'Ivory', 20, M=T((-.32, -.10, .085)) @ R(40, 'X')); k.save()
# ---------------------------------------------------------------- the house itself coming apart
@prop
def Icicles():
    """1.5 m of them. Origin: the edge they hang from."""
    k = Kit('Icicles', 'Glass', collider='none', lods=1); m = k.m; r = random.Random(4); x = -.74
    while x < .74: L = r.choice((.06, .09, .14, .22, .33)) * r.uniform(.7, 1.2); w = .010 + L * .045; m.lathe([(0, -L), (w * .35, -L * .7), (w * .7, -L * .35), (w, -L * .08), (w * 1.3, 0)], 'Ice', 7, at=(x, r.uniform(-.01, .01), 0)); x += w * 2 + r.uniform(.0, .05)
    m.box((0, 0, .006), (1.5, .07, .02), 'Snow', .006); k.save()
# ---------------------------------------------------------------- ruin, for every room
def blob(W, H, seed, n=46, rough=.12):
    """A torn outline round the middle, W by H."""
    r = random.Random(seed); ph = [r.uniform(0, 6) for _ in range(5)]; o = []
    for i in range(n): a = TAU * i / n; k = 1 + rough * (math.sin(a * 2 + ph[0]) + .8 * math.sin(a * 3 + ph[1]) + .55 * math.sin(a * 5 + ph[2]) + .35 * math.sin(a * 9 + ph[3])) + r.uniform(-.045, .045); e = 3.2; c, s = math.cos(a), math.sin(a); q = (abs(c) ** e + abs(s) ** e) ** (-1 / e); o.append((W / 2 * c * q * k * .93, H / 2 * s * q * k * .93))
    return o
def lathpatch(name, W, H, seed):
    """Plaster gone from a wall: laths behind a thick broken edge, some of them snapped. Origin: the middle, on the wall. The hole is drawn in front of the wall, 2.4 cm deep."""
    k = Kit(name, 'Wood', collider='none', sharp=45, lods=2); m = k.m; r = random.Random(seed); o = blob(W, H, seed); n = len(o); c = lambda p, s: (p[0] * s, p[1] * s); m_ = [(p[0], -.0030, p[1]) for p in o]
    for i in range(n): j = (i + 1) % n; m.quad([(0, -.003, 0), m_[i], m_[j]], [(0, 0), o[i], o[j]], 'Charcoal')
    def inside(x, z):
        hit = False
        for i in range(n):
            (x0, z0), (x1, z1) = o[i], o[i - 1]
            if (z0 > z) != (z1 > z) and x < (x1 - x0) * (z - z0) / (z1 - z0) + x0: hit = not hit
        return hit
    z = -H * .56; 
    while z < H * .56:
        h = r.uniform(.026, .034); xs = [x for x in (-W * .62 + W * 1.24 * i / 80 for i in range(81)) if inside(x, z) and inside(x, z + h)]
        runs = []; st = W * 1.24 / 80
        for x in xs: (runs[-1].__setitem__(1, x) if runs and x - runs[-1][1] < st * 1.5 else runs.append([x, x]))
        for a, b in runs:
            a, b = a - .02, b + .02; cuts = [(a, b)]
            if b - a < .10: continue
            if r.random() < .28 and b - a > .4: t = r.uniform(a + .15, b - .15); w = r.uniform(.05, .22); cuts = [(a, t - w / 2), (t + w / 2, b)]
            for u, v in cuts:
                if v - u > .05: e = r.uniform(-.004, .004); loose = r.random() < .10; m.box(((u + v) / 2, -.0085 - (.018 if loose else 0), z + h / 2), (v - u, .008, h), 'Bark' if r.random() < .5 else 'WalnutDark', .001, T(((u + v) / 2, 0, z)) @ R(r.uniform(-6, 6) if loose else r.uniform(-.6, .6), 'Y') @ T((-(u + v) / 2, 0, -z)), skip=((1, 1),))
        z += h + r.uniform(.009, .015)
    for i in range(n): # the broken edge: down from the paint to the laths, crumbling
        j = (i + 1) % n; k0, k1 = 1.045 + .03 * math.sin(i * 2.3), 1.045 + .03 * math.sin(j * 2.3); a, b = o[i], o[j]; g = lambda p, s, y: (p[0] * s, y, p[1] * s); m.quad([g(a, k0 + .035, -.0015), g(a, k0, -.022), g(b, k1, -.022), g(b, k1 + .035, -.0015)][::-1], [(i * .06, .05), (i * .06, 0), (i * .06 + .06, 0), (i * .06 + .06, .05)][::-1], 'PlasterLath', True); m.quad([g(a, k0, -.022), g(a, .965, -.012), g(b, .965, -.012), g(b, k1, -.022)][::-1], [(i * .06, .05), (i * .06, 0), (i * .06 + .06, 0), (i * .06 + .06, .05)][::-1], 'PlasterLath', True)
    k.save()
@prop
def LathPatchA(): lathpatch('LathPatchA', 1.5, 1.15, 3)
@prop
def LathPatchB(): lathpatch('LathPatchB', .85, 1.7, 8)
@prop
def LathPatchC(): lathpatch('LathPatchC', .62, .5, 14)
@prop
def LeavesDrift():
    """Dead leaves blown together, 1.7 x 0.8 m, thickest at the back (against a wall)."""
    k = Kit('LeavesDrift', 'Dirt', collider='none', sharp=80, lods=2); m = k.m; r = random.Random(6); C = ['Bark', 'WalnutDark', 'Mahogany', 'PaperOld', 'LeatherOxblood', 'Bark', 'WalnutDark']
    for i in range(640):
        t = r.random() ** 1.9; x = max(-.95, min(.95, r.gauss(0, .30 + .12 * t))); y = .36 - t * .62 + r.gauss(0, .03); d = math.exp(-(x / .5) ** 2) * (1 - t); z = .006 + r.random() ** 1.6 * .10 * d; L = r.uniform(.045, .095); w = L * r.uniform(.45, .7); cu = r.uniform(.15, .5) * L; M = T((x, min(y, .40), z)) @ R(r.uniform(0, 360)) @ R(r.gauss(0, 20 + 30 * d), 'X') @ R(r.gauss(0, 14), 'Y'); P = [(-L / 2, 0, 0), (-L * .05, -w / 2, cu), (L / 2, 0, cu * .3), (-L * .05, w / 2, cu * .9)]; c = r.choice(C); g = Mesh(); g.quad([P[0], P[1], P[2]], [(0, 0), (.03, 0), (.06, .02)], c); g.quad([P[0], P[2], P[3]], [(0, 0), (.06, .02), (.03, .04)], c); m.add(g, M)
    m.v = [(x, y, max(z, .002)) for x, y, z in m.v]; k.save()
@prop
def FloorTorn():
    """Boards torn out of a floor, joists and dark below, 1.5 x 0.9, boards along X. Lies on the floor, nothing to fall into."""
    k = Kit('FloorTorn', 'Wood', collider='none', sharp=40, lods=2); m = k.m; r = random.Random(17); W, B = 1.3, .095; n = 8
    m.quad([(-W / 2 - .1, -.40, .003), (W / 2 + .1, -.40, .003), (W / 2 + .1, .40, .003), (-W / 2 - .1, .40, .003)], [(0, 0), (1, 0), (1, 1), (0, 1)], 'Charcoal'); [m.box((x, 0, .006), (.075, .78, .006), 'Bark', .001) for x in (-.36, .06, .47)]
    for i in range(n):
        y = -.40 + (i + .5) * .1; a, b = -W * .5 + r.uniform(-.10, .28), W * .5 - r.uniform(-.10, .28)
        for s, e in ((-1, a), (1, b)): # the ends that are left, splintered, lifted a little
            L = .62 - s * e + r.uniform(.12, .2); L = max(.10, (W / 2 + .25) - s * e); t = r.uniform(.5, 4.5); g = Mesh(); g.box((s * L / 2, 0, .009), (L, B, .018), 'WoodBurnt' if r.random() < .0 else 'Mahogany', .002); [g.box((-s * r.uniform(.0, .05), v, .009), (r.uniform(.05, .13), .012, .010), 'PaperOld', .001) for v in (-.03, -.005, .025)]; m.add(g, T((e, y, .002)) @ R(s * -t if s < 0 else -t * s, 'Y'))
    for x, y, a, L in ((.15, .52, 12, 1.1), (-.35, -.56, -8, .8), (.5, .15, 63, .9)): m.box((0, 0, 0), (L, B, .02), 'Mahogany', .002, T((x, y, .034)) @ R(a) @ R(3, 'X')); [m.lathe([(.002, 0), (.002, .035), (.005, .036), (0, .038)], 'Iron', 5, (x + v * math.cos(math.radians(a)), y + v * math.sin(math.radians(a)), .04)) for v in (-.3 * L, .3 * L)]
    k.save()
def _drift(name, W, D, H, mat, f, nu=30, nv=30, thick=.0):
    k = Kit(name, 'Dirt', collider='none', sharp=80); k.m.cloth(lambda u, v: f(u, v), nu, nv, mat, (W, D), False); return k
@prop
def BedSnow():
    """Snow on the great bed: over quilt and pillows, slipping off at the foot. Origin as BedFourPoster: head at the wall."""
    N = lambda x, y: math.sin(x * 3.1 + 1.3) * math.cos(y * 2.7) + .5 * math.sin(x * 7.3 + y * 5.1) + .25 * math.sin(x * 15 + y * 13)
    def f(u, v):
        x, y = (u - .5) * 2.06, -.16 - v * 2.10; e = max(0, abs(x) - .84); f_ = max(0, -y - 2.02); pil = .15 * sum(math.exp(-((x - s * .42) / .33) ** 4 - ((y + .36) / .22) ** 4) for s in (-1, 1)); z = .735 + pil + .075 + .028 * N(x, y) + .05 * math.exp(-((x + .3) ** 2 + (y + 1.3) ** 2) / .16); drop = e * (1.1 + .5 * math.sin(y * 6)) + f_ * 2.2; return (x * (1 - .25 * e), y + .3 * f_, z - drop - 1.5 * e * e)
    k = _drift('BedSnow', 2.1, 2.1, 0, 'Snow', lambda u, v: f(1 - u, 1 - v) if False else f(u, 1 - v), 34, 34); m = k.m
    for x in (-.93, .93): m.cushion((x, -1.14, 2.462), (.16, 2.2, .07), 'Snow', .4, 6, flat=True)
    m.cushion((0, -2.24, 2.462), (1.9, .16, .08), 'Snow', .4, 6, flat=True); [m.cushion((x, y, .012), (w, d, .10), 'Snow', .5, 7, R(a), flat=True) for x, y, w, d, a in ((1.12, -1.7, .5, 1.3, 6), (.2, -2.62, 1.5, .55, -4), (-1.1, -2.2, .45, .8, 12))]; k.save()
@prop
def CanopyTorn():
    """What the wind has left of the bed's canopy: long rags of white cloth from the tester, blown from the foot towards the head. Same origin as the bed."""
    k = Kit('CanopyTorn', 'Fabric', collider='none', sharp=80, lods=2); m = k.m; r = random.Random(23)
    for x, y, w, L, blow in ((-.66, -2.1, .42, 1.45, 1.05), (-.16, -2.2, .5, 1.75, 1.45), (.42, -2.1, .40, 1.2, .95), (.70, -1.3, .40, 1.5, 1.1), (-.70, -1.2, .44, 1.3, 1.2), (.15, -1.2, .34, 1.0, .9)):
        p = r.uniform(0, 6)
        def f(u, v, x=x, y=y, w=w, L=L, blow=blow, p=p): t = 1 - v; ww = w * (1 - .55 * t ** 1.6); return (x + (u - .5) * ww + .12 * t * math.sin(t * 5 + p), y + blow * t ** 1.2 + .05 * math.sin(t * 9 + u * 3 + p) * t, 2.30 - L * (t - .34 * t * t * blow) - .06 * abs(u - .5) * t * 2 + .035 * math.sin(u * 11 + p) * t)
        m.cloth(f, 7, 16, 'LinenWhite', (w, L), True, .003)
    k.save()
@prop
def SheetRope():
    """Sheets knotted to a rope: tied round a bed post, slack, over the sill of an open window and down outside. Origin: floor at the wall below the middle of the window (wall 0.4 thick, sill at 0.8); the post stands 0.36 to the left as seen from the room (+X in Unity), 1.35 from the wall."""
    k = Kit('SheetRope', 'Fabric', collider='none', sharp=80); m = k.m; P = [(-.36, -1.29, .60), (-.30, -1.12, .40), (-.20, -.75, .27), (-.11, -.38, .42), (-.05, -.07, .83), (-.03, .10, .862), (0, .30, .86), (-.01, .47, .74), (-.02, .50, .2), (.02, .51, -.8), (-.01, .50, -1.6), (.0, .51, -2.4)]; q = []
    for a, b, c, d in zip([P[0]] + P, P, P[1:], P[2:] + [P[-1]]): q += [tuple(Vector(b) * (2 * t ** 3 - 3 * t * t + 1) + Vector(c) * (3 * t * t - 2 * t ** 3) + (Vector(c) - Vector(a)) * .5 * (t ** 3 - 2 * t * t + t) + (Vector(d) - Vector(b)) * .5 * (t ** 3 - t * t)) for t in (0, .25, .5, .75)]
    n = len(q); knots = [i for i in (9, 26, 32, 38)]; rad = [.030 + .007 * math.sin(i * 1.7) + .030 * max(math.exp(-((i - j) / .8) ** 2) for j in knots) for i in range(n)]; m.tube(q, rad, 'LinenWhite', 9); m.tube([(p[0] + .014 * math.cos(i * 1.1), p[1], p[2] + .014 * math.sin(i * 1.1)) for i, p in enumerate(q)], [x * .85 for x in rad], 'LinenWhite', 7)
    m.tube([(-.36 + .060 * math.cos(a * TAU / 14), -1.35 + .060 * math.sin(a * TAU / 14), .60 + .030 * math.sin(a * TAU / 14 + 1)) for a in range(14)], .016, 'LinenWhite', 7, closed=True)
    m.cloth(lambda u, v: Vector((-.36 - .055 - .035 * u + .012 * math.sin(u * 7), -1.35 + .035 + .07 * (v - .5) * (1 + .5 * u), .60 - .50 * u + .015 * math.sin(v * 7))), 8, 3, 'LinenWhite', (.5, .1), True, .004); k.save()
def flare(m, M, lit):
    g = Mesh(); g.lathe([(0, 0), (.0135, 0), (.0135, .20), (.0125, .235), (0, .235)], 'EnamelRed', 12); g.lathe([(.0138, .02), (.0138, .07)], 'PaperOld', 12); g.lathe([(0, .234), (.011, .236), (.012, .25), (.004, .262), (0, .266)], 'GlowRed' if lit else 'Charcoal', 10); m.add(g, M)
@prop
def FlareLit(): k = Kit('FlareLit', 'Metal', collider='none'); flare(k.m, T((-.12, 0, .016)) @ R(88, 'Y'), True); [k.m.ball((.17 + .03 * i, .015 * (-1) ** i, .006), .009 - .002 * i, 'GlowRed', 7, 4) for i in range(3)]; k.save()
@prop
def FlaresSpent():
    """One for each night they waited: nineteen burnt out flares in a row, 1.7 m along X."""
    k = Kit('FlaresSpent', 'Metal', collider='none', lods=2); r = random.Random(19); [flare(k.m, T((-.84 + .093 * i, .11 + r.uniform(-.012, .012), .0145)) @ R(90 + r.uniform(-7, 7)) @ R(-90, 'Y') @ R(180, 'X'), False) for i in range(19)]; k.save()
@prop
def FieldGlasses():
    k = Kit('FieldGlasses', 'Metal', collider='none'); m = k.m
    for s in (-1, 1): m.lathe([(0, .004), (.026, .004), (.029, 0), (.029, .035), (.022, .060), (.021, .105), (.016, .112), (.019, .130), (.019, .145), (0, .143)], 'LacquerBlack', 16, M=T((s * .036, .07, .031)) @ R(90, 'X')); m.lathe([(0, .002), (.024, .002)], 'GlassBlack', 14, M=T((s * .036, .071, .031)) @ R(90, 'X'))
    m.box((0, 0, .034), (.03, .06, .012), 'LacquerBlack', .003); m.tube(bez([(.06, 0, .03), (.16, .02, .02), (.18, .16, .004), (.0, .18, .004), (-.14, .12, .004), (-.06, 0, .03)], 18), .0035, 'LeatherOxblood', 5); k.save()
if __name__ == '__main__': main()
