"""Grenades. Frag comes from the raw model; flash, smoke and sticky are modelled here and share one sheet (Tools/weapons/textures.py grenades).
  Blender -b --factory-startup --disable-autoexec -P Tools/weapons/grenades.py      -> Models/grenades/SM_<id>.fbx, origin in the middle, +Y up"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
import build, rig, scene

OUT = f'{build.OUT}/grenades'; os.makedirs(OUT, exist_ok=True)
# Sheet regions as x0, y0, x1, y1 in 0..1, y from the bottom. Keep in step with textures.py.
R = dict(smoke=(0, .67, .5, 1), flash=(.5, .67, 1, 1), sticky=(0, .45, .5, .67), steel=(.5, .45, 1, .67), lever=(0, .25, .5, .45), cap=(.5, .25, 1, .45), dark=(0, 0, .5, .25), led=(.5, 0, .75, .25), pad=(.75, 0, 1, .25))

class Kit:
    def __init__(s): s.bm = bmesh.new(); s.uv = s.bm.loops.layers.uv.new('UVMap')
    def face(s, vs, uvs, region, smooth):
        x0, y0, x1, y1 = R[region]; m = .008
        try: f = s.bm.faces.new(vs)
        except ValueError: return
        f.smooth = smooth
        for l, (u, v) in zip(f.loops, uvs): l[s.uv].uv = (x0 + m + (x1 - x0 - 2 * m) * u, y0 + m + (y1 - y0 - 2 * m) * v)
    def lathe(s, profile, region, n=32, at=(0, 0, 0), axis='z', turns=1.0):
        """profile: (radius, height) from bottom to top. Sharp corners come from repeating a point."""
        rot = {'z': lambda x, y, z: (x, y, z), 'x': lambda x, y, z: (z, x, y), 'y': lambda x, y, z: (y, z, x)}[axis]; hs = np.cumsum([0] + [math.dist(a, b) for a, b in zip(profile, profile[1:])]); hs = hs / hs[-1]
        for (r0, z0), (r1, z1), v0, v1 in zip(profile, profile[1:], hs, hs[1:]):
            if (r0, z0) == (r1, z1): continue
            ring = lambda r, z: [s.bm.verts.new(np.add(at, rot(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z))) for i in range(n)]
            a, b = ring(max(r0, 1e-5), z0), ring(max(r1, 1e-5), z1)
            for i in range(n): j = (i + 1) % n; s.face([a[i], a[j], b[j], b[i]], [(i / n * turns, v0), ((i + 1) / n * turns, v0), ((i + 1) / n * turns, v1), (i / n * turns, v1)], region, True)
    def strip(s, path, width, thick, region):
        """A bent metal strip through points in the YZ plane."""
        p = [np.array((0, y, z)) for y, z in path]; rows = []
        for i, q in enumerate(p):
            d = p[min(i + 1, len(p) - 1)] - p[max(i - 1, 0)]; d /= np.linalg.norm(d); nrm = np.cross(d, (1, 0, 0)); w = width / 2
            rows.append([q + np.array((-w, 0, 0)) - nrm * thick / 2, q + np.array((w, 0, 0)) - nrm * thick / 2, q + np.array((w, 0, 0)) + nrm * thick / 2, q + np.array((-w, 0, 0)) + nrm * thick / 2])
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            v0, v1 = i / (len(p) - 1), (i + 1) / (len(p) - 1)
            for k in range(4): m = (k + 1) % 4; s.face([s.bm.verts.new(x) for x in (a[k], b[k], b[m], a[m])], [(k / 4, v0), (k / 4, v1), ((k + 1) / 4, v1), ((k + 1) / 4, v0)], region, False)
        for r in (rows[0], rows[-1]): s.face([s.bm.verts.new(x) for x in r], [(0, 0), (1, 0), (1, .1), (0, .1)], region, False)
    def torus(s, at, R0, r, region, n=24, m=8):
        P = lambda i, j: np.add(at, (r * math.sin(2 * math.pi * j / m), (R0 + r * math.cos(2 * math.pi * j / m)) * math.cos(2 * math.pi * i / n), (R0 + r * math.cos(2 * math.pi * j / m)) * math.sin(2 * math.pi * i / n)))
        g = [[s.bm.verts.new(P(i, j)) for j in range(m)] for i in range(n)]
        for i in range(n):
            for j in range(m): a, b = (i + 1) % n, (j + 1) % m; s.face([g[i][j], g[a][j], g[a][b], g[i][b]], [(i / n, j / m), ((i + 1) / n, j / m), ((i + 1) / n, (j + 1) / m), (i / n, (j + 1) / m)], region, True)
    def fuze(s, z, r=.011):
        """Threaded neck, head, safety lever and pull ring, as on any hand grenade."""
        s.lathe([(r * 1.25, z), (r * 1.25, z + .004), (r * 1.25, z + .004), (r * .9, z + .004), (r * .9, z + .012), (r * .9, z + .012), (r * 1.1, z + .012), (r * 1.1, z + .026), (r * .9, z + .029), (r * .9, z + .029), (0, z + .029)], 'steel', 20)
        s.lathe([(.0022, -.013), (.0022, .013), (.0022, .013), (0, .013)], 'steel', 10, (0, -.004, z + .021), 'x'); s.torus((.0165, -.004, z + .009), .0115, .0011, 'steel')
    def done(s, name):
        bmesh.ops.remove_doubles(s.bm, verts=s.bm.verts, dist=1e-6); bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces); lo = min(v.co.z for v in s.bm.verts); hi = max(v.co.z for v in s.bm.verts)
        for v in s.bm.verts: v.co.z -= (lo + hi) / 2
        bmesh.ops.triangulate(s.bm, faces=s.bm.faces); me = bpy.data.meshes.new(name); s.bm.to_mesh(me); me.materials.append(bpy.data.materials.new('Grenade')); me.set_sharp_from_angle(angle=.7); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
        scene.fbx(f'{OUT}/SM_{name}.fbx', [o], False); print(f'[HS] {name}: {len(me.polygons)} tris, {hi - lo:.3f} m tall')

def smoke():
    scene.reset(); k = Kit(); r, h = .0295, .112
    k.lathe([(0, 0), (r - .004, 0), (r - .004, 0), (r, .003), (r, .003), (r, .006)], 'cap', 36); k.lathe([(r, .006), (r - .0008, .0075), (r - .0008, h - .0075), (r, h - .006)], 'smoke', 36)
    k.lathe([(r, h - .006), (r, h - .003), (r, h - .003), (r - .004, h), (r - .004, h), (.012, h + .001)], 'cap', 36); k.fuze(h)
    k.strip([(.004, h + .031), (.018, h + .031), (.027, h + .024), (.0325, h + .008), (.0335, h - .02), (.0335, h - .07)], .015, .0012, 'lever'); k.done('smoke')

def flash():
    scene.reset(); k = Kit(); r, h = .0195, .118
    for z0, z1 in ((0, .014), (h - .014, h)): k.lathe([(0, z0), (.0225, z0), (.0225, z0), (.0245, z0 + .002), (.0245, z0 + .002), (.0245, z1 - .002), (.0245, z1 - .002), (.0225, z1), (.0225, z1), (0, z1)], 'steel', 6)
    k.lathe([(r, .014), (r, h - .014)], 'flash', 36)
    for row in range(5):
        for i in range(8):
            a = 2 * math.pi * (i + row % 2 * .5) / 8; n = 12; z = .029 + row * .015; c = np.array((r * math.cos(a), r * math.sin(a), z)); t, u = np.array((-math.sin(a), math.cos(a), 0)), np.array((0, 0, 1)); out = np.array((math.cos(a), math.sin(a), 0)); ring = []
            for j in range(n): q = c + (t * math.cos(2 * math.pi * j / n) + u * math.sin(2 * math.pi * j / n)) * .0042; q[:2] *= (r + .0004) / np.linalg.norm(q[:2]); ring.append(k.bm.verts.new(q))
            k.face(ring, [(.5 + .4 * math.cos(2 * math.pi * j / n), .5 + .4 * math.sin(2 * math.pi * j / n)) for j in range(n)], 'dark', False)
    k.fuze(h, .010); k.strip([(.004, h + .031), (.016, h + .031), (.024, h + .024), (.0285, h + .006), (.029, h - .02), (.029, h - .078)], .014, .0012, 'lever'); k.done('flash')

def sticky():
    scene.reset(); k = Kit(); r, h = .036, .046
    k.lathe([(0, 0), (r - .002, 0), (r + .001, .003), (r + .001, .008), (r - .002, .010)], 'pad', 36); k.lathe([(r - .003, .010), (r - .003, h - .006), (r - .006, h - .002), (r - .010, h)], 'sticky', 36, turns=1)
    k.lathe([(r - .010, h), (.017, h + .001), (.017, h + .001), (.017, h + .010), (.015, h + .012), (.015, h + .012), (0, h + .012)], 'steel', 28); k.lathe([(.0034, 0), (.0034, .0024), (.0016, .0042), (0, .0044)], 'led', 14, (.0, .0085, h + .012))
    for a in (0, math.pi): k.lathe([(.0028, -.003), (.0028, .003), (.0028, .003), (0, .003)], 'steel', 10, (.022 * math.cos(a), .022 * math.sin(a), h + .002))
    k.torus((0, -.006, h + .020), .0095, .0011, 'steel'); k.done('sticky')

def frag():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=rig.RAW + '0d3ae94a74b747c7b725479acdd4fea2/model.glb'); ms = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')]
    data = [rig._mesh(o, o.matrix_world, 1.0, None) for o in ms]; allv = np.concatenate([d[0] for d in data]); lo, hi = allv.min(0), allv.max(0); print('[HS] frag raw size', (hi - lo).round(3)); k = .102 / (hi - lo)[2]; c = (lo + hi) / 2
    scene.reset(); meshes = [rig.Mesh('frag', 'Grenade', (d[0] - c) * k, d[1], d[2], d[3], []) for d in data]; o = scene.mesh('frag', 'Grenade', *build.join(meshes)); scene.fbx(f'{OUT}/SM_frag.fbx', [o], False); print('[HS] frag:', len(o.data.polygons), 'tris')

for f in (frag, smoke, flash, sticky): f()
