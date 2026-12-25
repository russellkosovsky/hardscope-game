"""Step 2 of the bodies: what ruin_pose.py laid down becomes a kit with three levels.   Blender ... -P Tools/maps/whitehouse/ruin_bodies.py [-- Name ...]"""
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
import numpy as np
sys.path.insert(0, ROOT + '/Tools'); from where import RAW
def body(name, tris=5200, extra=None, mat=None):
    mat = mat or name
    d = np.load(f'{RAW}/whitehouse/bodies/{name}.npz'); p, uv, idx = d['p'], d['uv'], d['idx']; k = Kit(name, 'Fabric', collider='none', sharp=62); q = np.stack([-p[:, 0], -p[:, 2], p[:, 1]], 1); g = Mesh()
    for t in idx: g.quad([q[i] for i in t[::-1]], [uv[i] for i in t[::-1]], mat, True)      # mirrored axes: the other way round
    o = g.object('tmp', .0002, 62, False); md = o.modifiers.new('d', 'DECIMATE'); md.ratio = min(1, tris / tri(o.data)); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='d'); me = o.data; ul = me.uv_layers.active.data
    for f in me.polygons: k.m.quad([tuple(me.vertices[i].co) for i in f.vertices], [tuple(ul[i].uv) for i in f.loop_indices], mat, True)
    i = 0
    while f'ep{i}' in d:      # blankets, snow
        e, u, t_, m_ = d[f'ep{i}'], d[f'eu{i}'], d[f'ei{i}'], str(d[f'em{i}']); q = np.stack([-e[:, 0], -e[:, 2], e[:, 1]], 1); i += 1; [k.m.quad([q[j] for j in t[::-1]], [u[j] for j in t[::-1]], m_, True) for t in t_]
    if extra: extra(k)
    k.save()
for n in ('BodyGuestMan', 'BodyGuestWoman', 'BodyGuard', 'BodySeated', 'BodyChairA', 'BodyChairB', 'BodySeatedB', 'BodySeatedC', 'BodyGuardB', 'BodyGuestManB', 'BodyGuestWomanB'): ALL[n] = (lambda n: lambda: body(n, 6000 if 'Woman' in n else 5200))(n)
def suitcase(k):
    """Stands at his right side, in snow; his arm lies round it."""
    m = k.m; g = Mesh(); L = 'LeatherOxblood'; g.box((0, 0, .19), (.52, .17, .36), L, .022); [g.box((x, 0, .19), (.030, .178, .368), 'LeatherBlack', .004) for x in (-.15, .15)]; g.tube([(-.07, 0, .365), (-.06, 0, .40), (.06, 0, .40), (.07, 0, .365)], .010, 'LeatherBlack', 6); [g.box((s * .245, y, z), (.045, .012, .045), 'Brass', .003) for s in (-1, 1) for y in (-.082, .082) for z in (.03, .35)]
    f = lambda u, v: ((u - .5) * .56, (v - .5) * .21, .372 + .030 * (math.sin(math.pi * u) * math.sin(math.pi * v)) ** .35 * (1 + .3 * math.sin(u * 17) * math.sin(v * 9)) - .012); g.cloth(f, 14, 5, 'Snow', (.56, .21)); m.add(g, T((-.34, -.22, 0)) @ R(74) @ R(-5, 'X'))
for n, n_ in (('BodySeatA', 4600), ('BodySeatB', 4600), ('BodySeatC', 5000), ('BodySeatD', 4800)): ALL[n] = (lambda n, t: lambda: body(n, t))(n, n_)
ALL['BodyKneelingFrozen'] = lambda: body('BodyKneelingFrozen', 4800, suitcase)
ALL['ArmUnder'] = lambda: body('ArmUnder', 1400, None, 'BodyGuestMan')
if __name__ == '__main__': main()
