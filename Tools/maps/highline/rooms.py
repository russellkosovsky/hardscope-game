"""Blender: what people left lying about on HIGHLINE's site: the roof over the office and the stores, the plan table, hats and vests, a half-laid wall, the welder's things.
   Same conventions as structures.py (x east, y north, z up, metres; the back of wall pieces is y = 0 and they stand towards +y). 'Papers' takes its picture from Textures/papers.txt.
   Blender -b --factory-startup --disable-autoexec -P Tools/maps/highline/rooms.py -- Assets/Game/Maps/Highline/Models [Name ...]"""
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..')
sys.path.insert(0, os.path.join(HERE, '..', 'drydock'))
from lib_mesh import *
A = sys.argv[sys.argv.index('--') + 1:]; OUT, ONLY = A[0], A[1:]; V = Vector; Z = V((0, 0, 1)); R = lambda a, ax='Z': Matrix.Rotation(math.radians(a), 4, ax); At = lambda x, y, z: Matrix.Translation((x, y, z))
CELLS = {c[0]: [int(v) / 2048 for v in c[1:5]] for c in (l.split() for l in open(ROOT + '/Assets/Game/Maps/Highline/Textures/papers.txt'))}
def lathe(m, c, prof, mat, n=16, sx=1, sy=1):
    c = V(c); P = lambda r, z, i: c + V((r * sx * math.cos(i * math.tau / n), r * sy * math.sin(i * math.tau / n), z))
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for i in range(n): m.quad([P(r0, z0, i), P(r0, z0, i + 1), P(r1, z1, i + 1), P(r1, z1, i)], [(i / n, z0), ((i + 1) / n, z0), ((i + 1) / n, z1), (i / n, z1)], mat, True)
def paper(m, n, c, w, h, yaw=0, curl=.0, tilt=0, up=False, seed=1):
    """A printed sheet lying flat (or standing against a wall with up=True), corners lifting by curl."""
    x, y, a, b = CELLS[n]; M = At(*c) @ R(yaw) @ (R(90, 'X') if up else R(tilt, 'X')); r = random.Random(seed); lift = [r.uniform(.2, 1) for _ in range(4)]; k = 8 if curl else 1
    def P(u, v): e = max(0, abs(u - .5) * 2 - .55) * max(0, abs(v - .5) * 2 - .45) * 4; return M @ V(((u - .5) * w, (v - .5) * h, .002 + curl * e * lift[(u > .5) + 2 * (v > .5)]))
    for i in range(k):
        for j in range(k): q = [((i + s) / k, (j + t) / k) for s, t in ((0, 0), (1, 0), (1, 1), (0, 1))]; m.quad([P(u, v) for u, v in q], [(x + u * a, 1 - y - b + v * b) for u, v in q], 'Papers', True)
def cloth(inside, w, h, cell, M, pins, solids, frames, mat, tape, thick=.007):
    """Lets a flat cut of cloth fall over solids, or hang from its pinned points, and returns both its sides. Rectangle w x h, inside(x, y) cuts the shape, tape(x, y) says where the reflecting bands run."""
    nx, ny = round(w / cell), round(h / cell); vs, idx, fs, uv = [], {}, [], []
    def at(i, j):
        if (i, j) not in idx: x, y = -w / 2 + i * cell, -h / 2 + j * cell; idx[i, j] = len(vs); vs.append(M @ V((x, y, .012 * math.sin(19 * x + 3) * math.sin(13 * y)))); uv.append((x, y))
        return idx[i, j]
    for i in range(nx):
        for j in range(ny):
            if inside(-w / 2 + (i + .5) * cell, -h / 2 + (j + .5) * cell): fs.append([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)])
    me = bpy.data.meshes.new('cloth'); me.from_pydata(vs, [], fs); o = bpy.data.objects.new('cloth', me); bpy.context.collection.objects.link(o); g = o.vertex_groups.new(name='pin'); g.add([i for i, (x, y) in enumerate(uv) if pins(x, y)], 1, 'REPLACE')
    for s in solids: c = s.modifiers.new('c', 'COLLISION'); s.collision.thickness_outer = .012; s.collision.cloth_friction = 40
    c = o.modifiers.new('cloth', 'CLOTH'); q = c.settings; q.quality = 10; q.mass = .5; q.tension_stiffness = q.compression_stiffness = 25; q.shear_stiffness = 8; q.bending_stiffness = .7; q.air_damping = 2; q.vertex_group_mass = 'pin'; c.collision_settings.distance_min = .012; c.collision_settings.use_self_collision = True; c.collision_settings.self_distance_min = .01; c.point_cache.frame_end = frames
    for f in range(1, frames + 1): bpy.context.scene.frame_set(f)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); p = [v.co.copy() for v in e.vertices]; n = [v.normal.copy() for v in e.vertices]; m = Mesh()
    for f in fs:
        x, y = (sum(uv[i][a] for i in f) / 4 for a in (0, 1)); mm = 'HiVisTape' if tape(x, y) else mat; m.quad([p[i] + n[i] * thick for i in f], [uv[i] for i in f], mm, True); b = f[::-1]; m.quad([p[i] - n[i] * thick for i in b], [uv[i] for i in b], mm, True)
    count = {}
    for f in fs:
        for a, b in zip(f, f[1:] + f[:1]): count[tuple(sorted((a, b)))] = (a, b) if tuple(sorted((a, b))) not in count else None
    for ab in count.values():
        if ab: a, b = ab; m.quad([p[a] - n[a] * thick, p[b] - n[b] * thick, p[b] + n[b] * thick, p[a] + n[a] * thick], [(0, 0)] * 4, mat, True)
    bpy.data.objects.remove(o); return m

# ---------------------------------------------------------------- small things
def hat(col):
    m = Mesh(); a, b, h, n, k = .112, .140, .125, 18, 6; P = lambda i, j: V((a * math.cos(i * math.tau / n) * math.cos(j * math.pi / 2 / k) ** .8, b * math.sin(i * math.tau / n) * math.cos(j * math.pi / 2 / k) ** .8, .012 + h * math.sin(j * math.pi / 2 / k)))
    def B(i): c, s = math.cos(i * math.tau / n), math.sin(i * math.tau / n); e = .014 + .045 * max(0, s) ** 2; return V(((a + e) * c, (b + e) * s, .004 - .012 * max(0, s)))
    for i in range(n): [m.quad([P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)], [(0, 0)] * 4, col, True) for j in range(k)]; m.quad([B(i), B(i + 1), P(i + 1, 0), P(i, 0)], [(0, 0)] * 4, col, True); m.quad([P(i, 0) - Z * .004, P(i + 1, 0) - Z * .004, B(i + 1) - Z * .004, B(i) - Z * .004], [(0, 0)] * 4, col, True)
    for x in (-.03, 0, .03): m.tube([(x, b * .93 * math.cos(t), .012 + (h + .004 - abs(x) * .25) * math.sin(t)) for t in [math.pi * i / 10 for i in range(1, 10)]], .008, col, 6)
    return m
def hammer(): m = Mesh(); m.cyl((0, 0, .016), (0, .29, .016), .014, 'Wood', 8, .011); m.box((0, .30, .018), (.075, .03, .03), 'SteelBare', .004); m.cyl((.035, .30, .018), (.066, .30, .018), .016, 'SteelBare', 10); m.beam((-.03, .30, .018), (-.075, .30, .004), .026, .012, 'SteelBare', .002); return m
def trowel(): m = Mesh(); b = [V((-.055, 0, .004)), V((.055, 0, .004)), V((.03, .13, .004)), V((0, .18, .004)), V((-.03, .13, .004))]; [m.quad([b[i] + Z * .003 * s for i in q][::s], [(0, 0)] * 4, 'SteelBare') for q in ((0, 1, 2, 4), (4, 2, 3, 3)) for s in (1, -1)]; m.tube([(0, .03, .007), (0, -.02, .012), (0, -.035, .045), (0, -.06, .05)], .006, 'SteelBare', 6); m.cyl((0, -.055, .05), (0, -.17, .052), .014, 'Wood', 8, .017); return m
def flask(): m = Mesh(); lathe(m, (0, 0, 0), [(0, 0), (.042, 0), (.044, .01), (.044, .20), (.036, .225), (.030, .235)], 'SteelBare', 16); lathe(m, (0, 0, 0), [(.036, .228), (.037, .275), (.033, .285), (0, .287)], 'Rubber', 14); lathe(m, (.115, .03, 0), [(0, .006), (.030, .006), (.034, .06), (.037, .06), (.033, 0), (0, 0)], 'PaintRed', 14); return m
def radio():
    m = Mesh(); m.box((0, 0, .115), (.34, .15, .20), 'PaintYellow', .02); m.box((0, -.078, .115), (.30, .012, .165), 'Rubber', .006); [m.cyl((x, -.075, .10), (x, -.092, .10), .055, 'SteelBare', 16, .050) for x in (-.085, .085)]; [m.cyl((x, -.09, .10), (x, -.094, .10), .047, 'Dark', 16) for x in (-.085, .085)]; m.box((0, -.088, .175), (.12, .008, .028), 'LampWarm', 0)
    m.tube([(-.15, 0, .20), (-.15, 0, .27), (.15, 0, .27), (.15, 0, .20)], .010, 'Rubber', 6); [m.box((x, y, .02), (.03, .03, .04), 'Rubber', .005) for x in (-.15, .15) for y in (-.05, .05)]; m.tube([(.14, .05, .21), (.20, .06, .62)], .003, 'SteelBare', 5); return m
def bucket(col='Rubber', fill=None): m = Mesh(); lathe(m, (0, 0, 0), [(0, 0), (.115, 0), (.15, .27), (.157, .27), (.157, .28), (.145, .28), (.112, .02), (0, .02)], col, 16); m.tube([(-.15, 0, .26), (-.10, .10, .13), (0, .155, .09), (.10, .10, .13), (.15, 0, .26)], .004, 'SteelBare', 4); fill and lathe(m, (0, 0, 0), [(.142, .21), (0, .215)], fill, 16); return m
def chair():
    reset(); bpy.ops.import_scene.fbx(filepath=ROOT + '/Assets/Game/Environment/Props/PlasticChair/SM_PlasticChair.fbx'); os_ = [o for o in bpy.context.scene.objects if o.type == 'MESH']; keep = next((o for o in os_ if 'LOD0' in o.name), os_[0]); bpy.context.view_layer.update(); keep.data.transform(keep.matrix_world); keep.parent = None; keep.matrix_world = Matrix.Identity(4); [bpy.data.objects.remove(o) for o in list(bpy.context.scene.objects) if o != keep]; return keep

# ---------------------------------------------------------------- the pieces
def canopy(lod, tarp):
    """A lean-to of scaffold tube, 11 m along the wall, 2.5 m deep, 2.55 m clear. The tarpaulin rises towards the front, so its colour shows from the hall; the sheets fall, with a yellow board along the edge."""
    r = random.Random(31); m = Mesh(); W, D = 11.0, 2.45; ZB, ZF = (2.56, 3.02) if tarp else (2.98, 2.60); T = 'Galvanised'; X = [-5.4, -2.7, 0, 2.7, 5.4]; H = lambda y: ZB + (ZF - ZB) * y / D; n = 8 if lod == 0 else 4; J = lambda x, y, z: lod == 0 and m.box((x, y, z), (.075, .075, .085), 'SteelBare', .008)
    for x in X:
        m.cyl((x, D, .012), (x, D, ZF + .10), .024, T, n); m.box((x, D, .006), (.15, .15, .012), 'SteelBare', 0); m.box((x, D + .02, .02), (.24, .42, .035), 'PlanksGrey', 0); m.cyl((x, .02, H(.02) - .05), (x, D + .28, H(D + .28) - .05), .024, T, n); J(x, D, H(D) - .05); tarp or (m.cyl((x, .02, 2.35), (x, .95, H(.95) - .06), .020, T, n), m.box((x, .012, 2.35), (.12, .024, .16), 'SteelBare', 0))
    for y in (.12, .85, 1.65, D): m.cyl((-W / 2 - .1, y, H(y)), (W / 2 + .1, y, H(y)), .024, T, n); [J(x, y, H(y) - .02) for x in X]
    for s in (-1, 1): m.cyl((s * 5.4, D, H(D) - .6), (s * 4.5, D, H(D)), .020, T, n)
    N = 110 if lod == 0 else 11; xs = [-W / 2 + W * i / N for i in range(N + 1)]; wave = lambda i: (.022 if i % 4 in (1, 2) else -.012) if lod == 0 else 0
    if tarp:  # a sheet laced over the tubes: slack between them, a hem that hangs over the front
        ny = 12 if lod == 0 else 4; N = 56 if lod == 0 else 12; ph = [r.uniform(0, 6) for _ in range(4)]
        def P(i, j):
            x = -W / 2 - .12 + (W + .24) * i / N; t = j / ny; bay = abs(math.sin((x + 5.4) / 2.7 * math.pi))
            if t < .82: y = t / .82 * (D + .06); sag = .05 * abs(math.sin(y / .8 * math.pi)) * (.4 + bay) ; return V((x, y, H(y) + .03 - sag))
            d = (t - .82) / .18; return V((x, D + .06 + .03 * math.sin(7 * x + ph[0]) * d, H(D) + .03 - d * (.26 + .05 * math.sin(3.1 * x + ph[1]) + .07 * bay)))
        for i in range(N):
            for j in range(ny): q = [P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)]; uv = [(p.x, p.y + (H(D) - p.z)) for p in q]; m.quad(q, uv, 'TarpBlue', True); m.quad([p - Z * .008 for p in q[::-1]], uv[::-1], 'TarpBlue', True)
        lod == 0 and [m.tube([(x, D + .07, H(D) - .22), (x, D + .03, H(D) - .30), (x, D, H(D) - .06)], .004, 'RopeHemp', 4) for x in [-5.2 + i * .9 for i in range(12)]]
    else:     # corrugated sheets, a few of them of another batch
        for i in range(N):
            c = 'Galvanised' if (i * 10 // N) % 4 != 2 else 'PaintWhite'
            i or m.box((0, D + .16, H(D) - .07), (W + .2, .03, .22), 'PaintYellowWorn', 0)
            for a, b in ((0, 1.35), (1.25, D + .24)): q = [V((xs[i], a, H(a) + .05 + wave(i) + (a > 0) * -.006)), V((xs[i + 1], a, H(a) + .05 + wave(i + 1) + (a > 0) * -.006)), V((xs[i + 1], b, H(b) + .05 + wave(i + 1))), V((xs[i], b, H(b) + .05 + wave(i)))]; uv = [(p.x, p.y) for p in q]; m.quad(q, uv, c); m.quad([p - Z * .004 for p in q[::-1]], uv[::-1], c)
    return m
def plantable(lod):
    m = Mesh(); W = 2.2; top = .90
    for x in (-.75, .75):
        m.box((x, .5, top - .06), (.07, .92, .09), 'PlanksGrey', .004)
        for y in (.12, .88): [m.beam((x + s * .28, y + (y - .5) * .12, 0), (x + s * .02, y, top - .06), .045, .07, 'PlanksGrey', .003) for s in (-1, 1)]; m.beam((x - .17, y + .02, .34), (x + .17, y + .02, .34), .025, .07, 'PlanksGrey', 0)
    m.box((0, .5, top - .003), (W, 1.0, .022), 'Floor', .002); t = top + .008; paper(m, 'PlanB', (-.32, .48, t), 1.02, .72, 178, .03, seed=3); paper(m, 'PlanA', (.02, .50, t + .004), 1.10, .776, 186, .05, seed=5); paper(m, 'Note1', (.86, .34, t), .21, .297, 170, .02); paper(m, 'Note2', (.93, .62, t + .002), .21, .297, 205, .02)
    if lod: m.box((-.85, .3, t + .11), (.3, .15, .2), 'PaintYellow', 0); m.box((.45, .8, t + .05), (.39, .1, .1), 'BlockPlain', 0); return m
    m.add(hammer(), At(-.47, .16, t + .004) @ R(-62)); m.box((.50, .80, t + .055), (.29, .14, .10), 'BlockPlain', .006, M=None); m.add(flask(), At(.62, .24, t)); m.add(radio(), At(-.90, .74, t) @ R(160)); m.add(hat('PaintWhite'), At(.92, .84, t) @ R(140))
    for i, (x, y, l) in enumerate(((-.62, .93, .9), (-.60, .865, .8), (-.62, .895, .84))): m.cyl((x, y, t + .032 + .05 * (i == 2)), (x + l, y - .02, t + .032 + .05 * (i == 2)), .030, 'PaintWhite', 12); m.cyl((x + l + .001, y - .02, t + .032 + .05 * (i == 2)), (x + l + .002, y - .02, t + .032 + .05 * (i == 2)), .022, 'Dark', 10)
    for i, (a, b) in enumerate((((.10, .20), (.31, .27)), ((.31, .27), (.27, .06)))): m.beam((*a, t + .012 + .003 * i), (*b, t + .012 + .003 * i), .016, .004, 'PaintYellow', 0)
    m.cyl((.22, .60, t + .012), (.36, .66, t + .012), .004, 'PaintRed', 6); return m
def gear(lod):
    """A board with pegs: three hats, two vests, a harness line. Hangs on a wall, bottom of the board at 1.72 m."""
    m = Mesh(); m.box((0, .014, 1.80), (1.9, .028, .16), 'PlanksGrey', .004); X = [-.78, -.40, 0, .40, .78]
    for x in X: m.cyl((x, .02, 1.79), (x, .15, 1.815), .010, 'SteelBare', 8)
    for x, c, a in ((-.40, 'PaintWhite', 8), (.0, 'PaintYellow', -14), (.78, 'PaintRed', 5)): m.add(hat(c), At(x, .035, 1.80) @ R(a) @ R(-78, 'X'))
    if lod: [m.box((x, .08, 1.40), (.30, .09, .72), c, 0) for x, c in ((-.78, 'HiVisOrange'), (.40, 'HiVisYellow'))]; return m
    for x, c, sd in ((-.78, 'HiVisOrange', 0), (.40, 'HiVisYellow', 1)):
        reset(); bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, 0), rotation=(math.radians(-90), 0, 0)); w = bpy.context.object
        cut = lambda u, v: abs(u) < .29 - .06 * max(0, v - .1) and not ((u / .07) ** 2 + ((v - .37) / .13) ** 2 < 1 and False)
        g = cloth(cut, .60, .74, .031, At(x, .10, 1.44) @ R(90, 'X') @ R(180 * sd, 'Y'), lambda u, v: v > .345 and abs(u) < .06, [w], 70, c, lambda u, v: -.20 < v < -.145 or -.05 < v < .005 or (.13 < abs(u) < .175 and v > .0)); m.add(g)
    m.tube([(.0, .11, 1.80), (-.10, .10, 1.50), (-.03, .09, 1.22), (.07, .10, 1.48), (.0, .13, 1.80)], .012, 'HiVisOrange', 6); m.box((-.03, .09, 1.20), (.035, .02, .10), 'SteelBare', .006); return m
def jacket(lod):
    c = chair(); top = max(v.co.z for v in c.data.vertices); back = [v.co for v in c.data.vertices if v.co.z > top - .06]; by = sum(p.y for p in back) / len(back); print('@@ chair top', round(top, 3), 'back y', round(by, 3), 'width', round(max(p.x for p in back) - min(p.x for p in back), 2))
    cut = lambda x, y: abs(x) < .245 and abs(y) < .56 or abs(x) < .56 and -.085 < y < .085
    return cloth(cut, 1.14, 1.14, .038, At(0, by, top + .05), lambda x, y: False, [c], 85, 'HiVisOrange', lambda x, y: .22 < abs(y) < .275 and abs(x) < .3 or .30 < abs(x) < .35, .008)
def blockrow(lod):
    """A wall somebody was laying: four courses and a bit, 1.06 m, the trowel in the mortar where they stopped."""
    r = random.Random(41); m = Mesh(); L, H, B = .44, .20, .19; b = .006 if lod == 0 else 0; x0 = -1.32
    for c, n in enumerate((6, 5.5, 5, 4.5, 2)):
        x = x0; half = c % 2; l = n * L
        while x < x0 + l - .01: w = L / 2 if half and x == x0 else min(L, x0 + l - x); m.box((x + w / 2, r.uniform(-.003, .003), .006 + c * .212 + H / 2), (w - .012, B, H), 'BlockPlain', b); x += w
        m.box((x0 + l / 2 - .01, 0, .006 + c * .212 + H / 2 + .004), (l - .05, B - .022, H + .014), 'BoardGrey', 0)
    if lod: return m
    for i in range(9): x = x0 + 2 * L + .06 + i * .105; m.box((x, r.uniform(-.01, .01), .868), (.13, B - .05 - r.uniform(0, .04), .022 + r.uniform(0, .02)), 'BoardGrey', .008, M=R(r.uniform(-12, 12)) if False else None)
    m.add(trowel(), At(x0 + 2 * L + .62, .0, .885) @ R(-70)); m.box((x0 + 2 * L + 1.25, .30, .10), (L, B, H), 'BlockPlain', b, M=None); m.add(hat('PaintYellow'), At(x0 + .35, 0, 1.06) @ R(70))
    for y in (.11,): m.tube([(x0 - .02, y, 1.045), (x0 + 2.7, y, 1.045)], .0025, 'HiVisOrange', 4); m.beam((x0 + 2.70, y, 0), (x0 + 2.70, y, 1.10), .03, .03, 'PlanksGrey', 0)
    m.beam((-.2, -.105 - .16, .0), (-.12, -.108, .84), .024, .055, 'PaintYellow', .003); [m.box((x, .62, .05), (.30, .19, .10), 'BlockPlain', b) for x in (-.2, .2)]; m.box((0, .62, .112), (.72, .62, .018), 'Floor', .002); lathe(m, (.04, .60, .12), [(.25, 0), (.20, .05), (.12, .11), (.03, .145), (0, .15)], 'BoardGrey', 11, 1.05, .85); m.add(bucket('Rubber', 'BoardGrey'), At(.78, .60, 0))
    for x, y, a in ((-.95, .55, 20), (-.90, .72, 32), (1.45, -.02, 84)): m.add(boxed(L, B, H, b), At(x, y, 0) @ R(a))
    m.add(boxed(L, B, H, b), At(-.93, .64, .20) @ R(-15)); return m
def boxed(l, w, h, b): m = Mesh(); m.box((0, 0, h / 2), (l - .012, w, h), 'BlockPlain', b); return m
def gascart(lod):
    """Oxygen and acetylene on a hand cart, 1.08 m."""
    m = Mesh(); n = 14 if lod == 0 else 8
    for x, c in ((-.13, 'PaintRed'), (.13, 'Paint_Blue')): lathe(m, (x, .0, .07), [(0, 0), (.105, 0), (.112, .02), (.112, .70), (.095, .77), (.045, .815), (.035, .83)], c, n); lathe(m, (x, 0, .07), [(.035, .83), (.035, .90), (.02, .91), (0, .91)], 'SteelBare', 10); lod == 0 and (m.cyl((x, 0, .93), (x, -.10, .95), .016, 'SteelBare', 8), m.cyl((x, -.10, .955), (x, -.125, .955), .032, 'PaintWhite', 12))
    [m.tube([(s * .28, .16, .10), (s * .28, .15, .85), (s * .22, .26, 1.07)], .015, 'PaintBlueGrey', 8) for s in (-1, 1)]; m.tube([(-.22, .26, 1.07), (.22, .26, 1.07)], .015, 'PaintBlueGrey', 8); m.box((0, 0, .05), (.56, .30, .03), 'PaintBlueGrey', .004); [m.box((0, .145, z), (.56, .02, .05), 'PaintBlueGrey', 0) for z in (.35, .72)]; [m.cyl((s * .30, .16, .11), (s * .35, .16, .11), .11, 'Rubber', 14) for s in (-1, 1)]
    for s, c, y in ((-.13, 'PaintRed', -.13), (.13, 'Paint_Blue', -.12)): m.tube([V((s, y, .93))] + [V((-.30 - .03 * math.cos(t) + .02 * s, -.02 + .16 * math.cos(t), .72 + .20 * math.sin(t) + .0012 * i)) for i in range(26 if lod == 0 else 10) for t in [i * (.75 if lod == 0 else 1.2) + s]], .007, c, 5)
    return m
def weldbench(lod):
    """Steel bench, 0.92 m, with a bracket half welded, mask, grinder, gloves, rods; the welding set underneath."""
    m = Mesh(); W, D, h = 1.7, .72, .90; b = .004 if lod == 0 else 0; m.box((0, D / 2, h - .006), (W, D, .012), 'SteelBare', b); [m.beam((-W / 2 + .03, y, h - .045), (W / 2 - .03, y, h - .045), .05, .06, 'PaintBlueGrey', 0) for y in (.04, D - .04)]
    for x in (-W / 2 + .05, W / 2 - .05): [m.box((x, y, h / 2 - .02), (.05, .05, h - .04), 'PaintBlueGrey', b) for y in (.05, D - .05)]; m.beam((x, .05, .22), (x, D - .05, .22), .04, .04, 'PaintBlueGrey', 0)
    m.box((0, D / 2, .24), (W - .1, D - .12, .02), 'Grating', 0); m.box((.35, .36, .44), (.26, .52, .36), 'PaintRed', .02 if lod == 0 else 0); m.box((.35, .626, .47), (.22, .012, .26), 'Rubber', .004)
    if lod: return m
    m.tube([(.35, .16, .63), (.35, .16, .70), (.35, .56, .70), (.35, .56, .63)], .012, 'Rubber', 6); [m.cyl((x, .63, .40), (x, .67, .40), .02, 'SteelBare', 10) for x in (.28, .42)]; m.cyl((.35, .63, .53), (.35, .65, .53), .03, 'PaintYellow', 12)
    t = h; m.box((-.30, .40, t + .008), (.36, .26, .016), 'Steel', .002); m.box((-.30, .50, t + .13), (.36, .014, .24), 'Steel', .002); [m.quad([V((x + e, .493, t + .016)), V((x + e, .30, t + .016)), V((x + e, .493, t + .22)), V((x + e, .493, t + .22))][::k], [(0, 0)] * 4, 'Steel') for x in (-.42, -.18) for e, k in ((.006, 1), (-.006, -1))]; [m.tube([(-.47, .492, t + .02), (-.13, .492, t + .02)], .008, 'RebarRust', 5)]
    g = Mesh(); n = 12; P = lambda i, j: V((.13 * math.cos(math.pi * i / n) * (1 - .12 * j), -.11 * math.sin(math.pi * i / n) * (1 - .2 * abs(j - .4)), .30 * j)); [g.quad([P(i, j / 4), P(i, (j + 1) / 4), P(i + 1, (j + 1) / 4), P(i + 1, j / 4)][::k], [(0, 0)] * 4, 'Rubber', True) for i in range(n) for j in range(4) for k in (1, -1)]; g.box((0, -.112, .20), (.11, .016, .085), 'PaintBlueGrey', .004); g.box((0, -.121, .20), (.09, .004, .045), 'WindowDark', 0); g.tube([(-.13, 0, .22), (-.12, .09, .24), (0, .13, .25), (.12, .09, .24), (.13, 0, .22)], .009, 'Rubber', 5); m.add(g, At(.10, .34, t + .115) @ R(200) @ R(-78, 'X'))
    m.cyl((.46, .30, t + .05), (.72, .22, t + .05), .032, 'PaintYellow', 12, .026); m.cyl((.455, .302, t + .035), (.415, .314, t + .035), .035, 'SteelBare', 12); m.cyl((.434, .308, t + .0), (.434, .308, t + .006), .062, 'RebarRust', 18); m.tube([(.72, .22, t + .05), (.80, .12, t + .02), (.86, .0, t - .1), (.84, -.05, .30), (.9, -.12, .02)], .007, 'Rubber', 5)
    lathe(m, (.62, .56, t), [(0, 0), (.045, 0), (.045, .13), (.04, .13), (.04, .01)], 'PaintRed', 12); [m.cyl((.62 + .015 * math.cos(i), .56 + .015 * math.sin(i), t + .01), (.62 + .05 * math.cos(i * 2.4), .56 + .05 * math.sin(i * 2.4), t + .33), .003, 'Steel', 4) for i in range(9)]
    for x, a in ((-.70, 20), (-.62, -25)): m.box((x, .22, t + .018), (.10, .20, .03), 'Wood', .012, M=None); m.box((x + .055, .20, t + .016), (.03, .09, .024), 'Wood', .010)
    m.tube([(.28, .66, .40), (.10, .78, .12), (-.3, .82, .015), (-.8, .70, .015), (-.92, .5, .3), (-.86, .5, .70), (-.72, .44, t + .02), (-.52, .40, t + .03)], .010, 'Rubber', 6); return m
def weldscreen(lod):
    """Welding curtain on a frame, 2.4 x 2.0 m: amber strips you can see a lamp through."""
    r = random.Random(43); m = Mesh(); W, H = 2.4, 2.02; m.tube([(-W / 2, 0, .03), (-W / 2, 0, H), (W / 2, 0, H), (W / 2, 0, .03)], .017, 'PaintBlueGrey', 8); [m.beam((s * W / 2, -.28, .018), (s * W / 2, .28, .018), .035, .03, 'PaintBlueGrey', 0) for s in (-1, 1)]; n = 40 if lod == 0 else 10; ph = r.uniform(0, 6)
    P = lambda i, j: V((-W / 2 + .05 + (W - .1) * i / n, .035 * math.sin(i / n * 44 + ph) * (.5 + .5 * j / 4) + .02 * math.sin(i / n * 9), H - .05 - j / 4 * (H - .28)))
    for i in range(n): [m.quad([P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j)], [(P(a, b).x, P(a, b).z) for a, b in ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))], 'WeldCurtain', True) for j in range(4)]
    [m.tube([(-W / 2 + .1 + i * .2, 0, H + .02), (-W / 2 + .1 + i * .2, .0, H - .06)], .006, 'SteelBare', 4) for i in range(12)] if lod == 0 else None; return m
def longgoods(lod):
    """Tubes, conduit and angle on a low cantilever rack along a wall: 5.4 x 0.55 m, 1.04 m high."""
    r = random.Random(44); m = Mesh(); b = .004 if lod == 0 else 0; X = (-2.1, 0, 2.1)
    for x in X: m.box((x, .06, .52), (.09, .09, 1.04), 'PaintOrangeRack', b); m.box((x, .28, .03), (.09, .54, .06), 'PaintOrangeRack', b); [m.box((x, .31, z), (.06, .46, .05), 'PaintOrangeRack', b) for z in (.36, .68)]; [m.box((x, .53, z + .05), (.05, .02, .07), 'PaintOrangeRack', 0) for z in (.03, .36, .68)]
    for z0, kinds in ((.06, ((.055, 'Galvanised', 4),)), (.385, ((.030, 'Galvanised', 5), (.021, 'PaintRed', 5))), (.705, ((.016, 'PaintWhite', 9), (.024, 'Galvanised', 5)))):
        y = .14
        for rad, mat, n in kinds:
            for i in range(n):
                for k in range(3 if rad < .05 else 2): l = r.uniform(2.35, 2.7); o = r.uniform(-.12, .12); yy = y + rad * (2 * i + 1) + rad * (k % 2); (lod == 0 or k == 0) and yy < .52 and m.cyl((o - l, yy, z0 + rad * (1 + 1.75 * k)), (o + l, yy, z0 + rad * (1 + 1.75 * k)), rad, mat, 8 if lod == 0 else 4)
            y += 2 * rad * n + .015
    return m
def lunch(lod):
    """A plank on two stacks of blocks: flask, lunch box, newspaper, a hat."""
    m = Mesh(); b = .006 if lod == 0 else 0; [m.add(boxed(.44, .19, .20, b), At(x, .19, .20 * k) @ R(90 + 4 * k)) for x in (-.85, .85) for k in (0, 1)]; m.box((0, .19, .42), (2.3, .23, .04), 'PlanksGrey', .004)
    if lod: return m
    m.add(flask(), At(-.32, .20, .44)); m.box((-.02, .19, .495), (.26, .16, .11), 'Paint_Blue', .02); m.box((-.02, .19, .555), (.265, .165, .012), 'PaintWhite', .004); m.tube([(-.08, .19, .56), (-.08, .19, .60), (.04, .19, .60), (.04, .19, .56)], .007, 'SteelBare', 5); paper(m, 'Note3', (.38, .19, .442), .21, .30, 15, .02); m.add(hat('PaintYellow'), At(.78, .19, .44) @ R(35)); return m

MODELS = dict(CanopyTarp=(lambda l: canopy(l, True), 2), CanopySheet=(lambda l: canopy(l, False), 2), PlanTable=(plantable, 2), GearHooks=(gear, 2), Jacket=(jacket, 1), BlockRow=(blockrow, 2), GasCart=(gascart, 2), WeldBench=(weldbench, 2), WeldScreen=(weldscreen, 1), LongGoods=(longgoods, 2), LunchBench=(lunch, 2))
for n, (fn, lods) in MODELS.items():
    if ONLY and n not in ONLY: continue
    meshes = [fn(l) for l in range(lods)]; reset(); export([g.object(f'{n}_LOD{l}' if lods > 1 else n) for l, g in enumerate(meshes)], f'{OUT}/SM_{n}.fbx')
if not ONLY:
    for n in ('SteelShelves', 'MetalRack'):  # where their boards are, for whoever loads them
        reset(); d = f'{ROOT}/Assets/Game/Environment/Props/{n}'; bpy.ops.import_scene.fbx(filepath=f'{d}/SM_{n}.fbx'); bpy.context.view_layer.update(); lv = {}
        for o in [o for o in bpy.context.scene.objects if o.type == 'MESH'][:1]:
            for f in o.data.polygons:
                if (o.matrix_world.to_3x3() @ f.normal).normalized().z > .95: z = round((o.matrix_world @ f.center).z / .02) * .02; lv[z] = lv.get(z, 0) + f.area
        print('@@ boards of', n, [(round(z, 2), round(a, 2)) for z, a in sorted(lv.items()) if a > .12 * max(lv.values())])
