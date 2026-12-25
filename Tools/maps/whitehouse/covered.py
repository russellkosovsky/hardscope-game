"""The covered dead: a frozen bed sheet that really lies on somebody (cloth simulated over a body of the game), with feet that have fallen outwards and an arm that has slid out.
  S/venv/bin/python Tools/maps/whitehouse/ruin_pose.py CoveredA CoveredB CoveredC     lays the bodies down
  Blender ... -P Tools/maps/whitehouse/covered.py -- sheets [A B C]                   the cloth, a few minutes each, kept in raw/whitehouse/bodies/Sheet?.npz
  S/venv/bin/python Tools/maps/whitehouse/covered_paint.py                            dirt, damp and blood where they belong on it (T_SheetSoiled)
  Blender ... -P Tools/maps/whitehouse/covered.py [-- BodySheetA ...]                 the kits
Head to the back (+Y), feet to the front; two sheets share one picture, left half A (and C), right half B."""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import random, numpy as np
from mathutils.bvhtree import BVHTree
sys.path.insert(0, ROOT + '/Tools'); from where import RAW
DIR = f'{RAW}/whitehouse/bodies/'; WIDE, LONG_, NX, NY = 1.56, 2.06, 60, 76; SKIN = dict(A='BodyGuestMan', B='SkinDead', C='BodySeatedC')
def lying(n): d = np.load(f'{DIR}Covered{n}.npz'); p = d['p']; q = np.stack([-p[:, 0], -p[:, 2], p[:, 1]], 1); q = np.stack([q[:, 1], -q[:, 0], q[:, 2]], 1); return q, d['uv'], d['idx'][:, ::-1], d['X']
def sheet(n):
    """Drops the sheet; it reaches from behind the head to the shins."""
    p, uv, idx, X = lying(n); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; me = bpy.data.meshes.new('b'); me.from_pydata([tuple(v) for v in p], [], [tuple(int(i) for i in t) for t in idx]); body = bpy.data.objects.new('b', me); s.collection.objects.link(body)
    bpy.context.view_layer.objects.active = body; body.select_set(True)
    for kind, kw in (('REMESH', dict(mode='VOXEL', voxel_size=.013)), ('SMOOTH', dict(factor=.6, iterations=9)), ('DISPLACE', dict(strength=.006, mid_level=0)), ('DECIMATE', dict(ratio=.35))):      # one smooth skin: over jackets and hems of the real mesh the cloth gets caught
        md = body.modifiers.new('x', kind); [setattr(md, a, v) for a, v in kw.items()]; bpy.ops.object.modifier_apply(modifier='x')
    bpy.ops.mesh.primitive_plane_add(size=8); floor = bpy.context.object
    for o in (body, floor): o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = .007; o.collision.thickness_inner = .03; o.collision.cloth_friction = 60
    r = random.Random(ord(n)); top = p[:, 1].max() + .20; tilt = dict(A=3.5, B=-4, C=-3)[n]; q = R(tilt); ph = [r.uniform(0, 6) for _ in range(6)]; V = []
    for j in range(NY + 1):
        for i in range(NX + 1): x, y = (i / NX - .5) * WIDE, top - j / NY * LONG_; e = abs(2 * i / NX - 1) ** 3; f = abs(2 * j / NY - 1) ** 5; x *= 1 - .15 * e * (.5 + .5 * math.sin(y * 5.3 + ph[2] + (1.7 if x > 0 else 0))) - .05 * e; y -= (.10 * f * math.sin(x * 6.1 + ph[3]) + .03 * f) * (1 if j < NY / 2 else -1); V.append(q @ Vector((x, y, .05 * e * abs(math.sin(y * 8 + ph[4])) + p[:, 2].max() + .030 + .008 * math.sin(x * 7 + ph[0] + y * 2) + .006 * math.sin(y * 9 + ph[1]) + .001 * r.random())))
    F = [(a, a + NX + 1, a + NX + 2, a + 1) for j in range(NY) for i in range(NX) for a in (j * (NX + 1) + i,)]; me = bpy.data.meshes.new('cloth'); me.from_pydata(V, [], F); o = bpy.data.objects.new('cloth', me); s.collection.objects.link(o); m = o.modifiers.new('cloth', 'CLOTH'); c = m.settings
    c.quality = 9; c.mass = .3; c.shrink_min = .03; c.air_damping = 1.0; c.tension_stiffness = c.compression_stiffness = 28; c.shear_stiffness = 9; c.bending_stiffness = 7; c.bending_damping = 2; m.collision_settings.distance_min = .006; m.point_cache.frame_end = 95; s.frame_end = 95
    for f in range(1, 96): s.frame_set(f)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; G = np.array([tuple(v.co) for v in e.vertices]).reshape(NY + 1, NX + 1, 3); G[..., 2] = np.maximum(G[..., 2], .004); np.savez(f'{DIR}Sheet{n}.npz', G=G, X=X); print(f'@@ sheet {n}: highest {G[..., 2].max():.2f}, wide {np.ptp(G[..., 0]):.2f}', flush=True)
def covered(n, tris, mirror=False):
    """Sheet and what shows of the body, as a mesh of the kit."""
    G = np.load(f'{DIR}Sheet{n}.npz')['G']; p, uv, idx, X = lying(n); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; g = Mesh(); half = .5 if n == 'B' else 0
    F = [(a, a + NX + 1, a + NX + 2, a + 1) for j in range(NY) for i in range(NX) for a in (j * (NX + 1) + i,)]; V = [Vector(v) for v in G.reshape(-1, 3)]; T_ = BVHTree.FromPolygons(V, F)
    me = bpy.data.meshes.new('c'); me.from_pydata(V, [], F); ul = me.uv_layers.new(name='UVMap')
    for l in me.loops: j, i = divmod(l.vertex_index, NX + 1); ul.data[l.index].uv = (half + .5 * (.01 + .98 * i / NX), 1 - (.005 + .99 * j / NY))
    o = bpy.data.objects.new('c', me); s.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, tris / (2 * NX * NY)); d.use_symmetry = False; bpy.ops.object.modifier_apply(modifier='d'); u = me.uv_layers[0].data; N = [v.normal.copy() for v in me.vertices]
    for f in me.polygons: q = [me.vertices[i].co + N[i] * .003 for i in f.vertices]; w = [tuple(u[l].uv) for l in f.loop_indices]; g.quad(q, w, 'SheetSoiled', True); g.quad([a - N[i] * .008 for a, i in zip(q[::-1], list(f.vertices)[::-1])], w[::-1], 'SheetSoiled', True) if any(abs(a[k] - e) < .02 for a in w for k, e in ((0, half + .005), (0, half + .495), (1, .005), (1, .995))) else None
    hid = np.array([T_.ray_cast(Vector(v) + Vector((0, 0, .001)), Vector((0, 0, 1)))[0] is not None for v in p]); k = np.unique(np.round(p * 4000).astype(int), axis=0, return_inverse=True)[1].ravel(); see = np.zeros(k.max() + 1, bool); np.logical_or.at(see, k, ~hid)
    for _ in range(2): t = see[k[idx]].any(1); see[k[idx[t]].ravel()] = True      # a little more than one sees, so that nobody looks at an edge
    ank = X[I_('L_Foot')], X[I_('R_Foot')]; no = np.cross(p[idx[:, 1]] - p[idx[:, 0]], p[idx[:, 2]] - p[idx[:, 0]]); no /= np.maximum(1e-9, np.linalg.norm(no, axis=1))[:, None]
    for q, t in enumerate(idx):
        if not see[k[t]].all(): continue
        c = p[t].mean(0); foot = min(math.dist(c, tuple(_b(a))) for a in ank) < .30 and c[1] < _b(ank[0])[1] + .10; side = toe(X, c); sole = foot and n != 'B' and side is not None and no[q] @ side > .72; g.quad([tuple(p[i]) for i in t], [tuple(uv[i]) for i in t], 'ShoeSole' if sole else SKIN[n], True)
    if mirror: h = Mesh(); h.add(g, S(-1, 1, 1)); g = h
    return g
def _b(a): return np.array([-a[2], a[0], a[1]])      # joint in Unity's axes -> here
from importlib import util as _u
sys.path.insert(0, ROOT + '/Tools/characters'); import rig
def I_(b): return rig.I[b]
def toe(X, c):
    """The way a sole looks: from the instep down, for the nearer foot."""
    s = min('LR', key=lambda s: math.dist(c, tuple(_b(X[I_(s + '_Foot')])))); a, t, k = (_b(X[I_(f'{s}_{b}')]) for b in ('Foot', 'Toe', 'Calf')); d = t - a; d /= np.linalg.norm(d); u = k - a; u = u - d * (u @ d); L = np.linalg.norm(u); return -u / L if L > 1e-4 else None
def kit(name, *g):
    t = Kit(name, 'Fabric', sharp=75, collider='none'); [t.m.add(a, M) for a, M in g]; t.save()
@prop
def BodySheetA():
    """A man on his back under a frozen sheet, one arm outside, shoes fallen outwards. Head to the back."""
    kit('BodySheetA', (covered('A', 3400), Matrix.Identity(4)))
@prop
def BodySheetB():
    """Hands on the belly, one knee up, bare feet."""
    kit('BodySheetB', (covered('B', 3400), Matrix.Identity(4)))
@prop
def BodySheetRow():
    """Three of them side by side, laid out by somebody who still had time for it. 3.6 wide."""
    kit('BodySheetRow', (covered('C', 2300), T((-1.22, .04, 0)) @ R(3)), (covered('B', 2300), T((.02, -.07, 0)) @ R(-3)), (covered('A', 2300, True), T((1.20, .05, 0)) @ R(-2)))
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if a[:1] == ['sheets']: [sheet(n) for n in (a[1:] or 'ABC')]
    else: main()
