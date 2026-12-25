"""Blender: a small joiner's bench for the furniture of the White House map. Everything is built from lathes, sweeps, bevelled boxes and cushions with UVs in metres, so it wears the map's own surfaces (Surfaces/*, palette.json).
Z is up, the front looks to -Y, seen from the front +X is right. In Unity: up Y, front +Z, (x, y, z) -> (-x, z, -y).
  k = Kit('ChairDining'); k.m.lathe(...); k.box_col(...); k.part('Door', mesh, pivot=(x, y, z)); k.save()"""
import bpy, json, math, os, sys
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../..'); sys.path.insert(0, ROOT + '/Tools/maps/drydock'); sys.path.insert(0, ROOT + '/Tools/assets')
from lib_mesh import Mesh as Base
from part_sheets import part as unsheet
HOME = ROOT + '/Assets/Game/Maps/WhiteHouse/'; T = Matrix.Translation; TAU = math.tau
def R(a, axis='Z'): return Matrix.Rotation(math.radians(a), 4, axis)
def S(x, y=None, z=None): return Matrix.Diagonal((x, x if y is None else y, x if z is None else z, 1))
def arc(c, r, a, b, n=8): return [(c[0] + r * math.cos(math.radians(a + (b - a) * i / n)), c[1] + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]
def bez(p, n=12):
    """Points on a Bezier curve of any degree, any dimension."""
    out = []
    for i in range(n + 1):
        q = [Vector(a) for a in p]; t = i / n
        while len(q) > 1: q = [a.lerp(b, t) for a, b in zip(q, q[1:])]
        out.append(q[0])
    return out
class Mesh(Base):
    def lathe(s, prof, m, sides=20, at=(0, 0, 0), a0=0, a1=360, M=None, smooth=True, squash=1.0, twist=0, flute=0, flutes=0):
        """prof = [(radius, z)...] from bottom to top. flute: depth of grooves, flutes: how many."""
        M = T(at) @ (M or Matrix.Identity(4)); full = abs(a1 - a0) >= 359.9; g = Mesh(); al = 0; n = sides
        for i in range(len(prof) - 1):
            (r0, z0), (r1, z1) = prof[i], prof[i + 1]; dl = math.hypot(r1 - r0, z1 - z0)
            if dl < 1e-6: continue
            rm = max(r0, r1)
            def P(r, z, k):
                a = math.radians(a0 + (a1 - a0) * k / n) + twist * z; f = r - flute * (0.5 + 0.5 * math.cos(a * flutes)) * (1 if r > .3 * rm else 0) if flutes else r; return Vector((f * math.cos(a), f * math.sin(a) * squash, z))
            for k in range(n):
                q = [P(r0, z0, k), P(r0, z0, k + 1), P(r1, z1, k + 1), P(r1, z1, k)]; w = math.radians(a1 - a0) * rm / n; uv = [(k * w, al), ((k + 1) * w, al), ((k + 1) * w, al + dl), (k * w, al + dl)]
                if r0 < 1e-6: q, uv = q[1:], uv[1:]
                elif r1 < 1e-6: q, uv = q[:3], uv[:3]
                g.quad(q, uv, m, smooth)
            al += dl
        s.add(g, M); return s
    def sweep(s, path, prof, m, closed=False, up=(0, 0, 1), caps=True, scale=None, smooth=False):
        """A moulding: prof = closed outline [(across, up)...] counter-clockwise, carried along the points of path with mitred corners."""
        P = [Vector(p) for p in path]; n = len(P); U = Vector(up); rings = []; al = [0]
        for i in range(1, n + 1): al.append(al[-1] + (P[i % n] - P[i - 1]).length)
        for i, p in enumerate(P):
            a = (p - P[i - 1]).normalized() if i or closed else None; b = (P[(i + 1) % n] - p).normalized() if i < n - 1 or closed else None; a = a or b; b = b or a
            na, nb = U.cross(a).normalized(), U.cross(b).normalized(); nn = (na + nb); nn = nn.normalized() if nn.length > 1e-4 else na; k = 1 / max(.35, nn.dot(na)); z = scale[i] if scale else 1; vv = a.cross(na).normalized(); rings.append([p + nn * (x * k * z) + vv * (y * z) for x, y in prof])
        L = [0]; q = len(prof)
        for i in range(q): L.append(L[-1] + math.hypot(prof[(i + 1) % q][0] - prof[i][0], prof[(i + 1) % q][1] - prof[i][1]))
        for i in range(n if closed else n - 1):
            A, B = rings[i], rings[(i + 1) % n]
            for k in range(q): j = (k + 1) % q; s.quad([A[k], A[j], B[j], B[k]], [(al[i], L[k]), (al[i], L[k + 1]), (al[i + 1], L[k + 1]), (al[i + 1], L[k])], m, smooth)
        if caps and not closed: s.quad(rings[0][::-1], prof[::-1], m); s.quad(rings[-1], prof, m)
        return s
    def plate(s, outline, z0, z1, m, M=None, bevel=0.0, top=None):
        """A flat board of any (convex or star-shaped) outline [(x, y)...] counter-clockwise, z0 to z1, with a small bevel."""
        g = Mesh(); n = len(outline); c = Vector((sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n)); V2 = [Vector(p) for p in outline]; ins = []
        for i in range(n): a = (V2[i] - V2[i - 1]).normalized(); b = (V2[(i + 1) % n] - V2[i]).normalized(); d = Vector((-(a + b).y, (a + b).x)); d = d.normalized() if d.length > 1e-6 else Vector((-a.y, a.x)); ins.append(V2[i] + d * bevel / max(.4, d.dot(Vector((-a.y, a.x)))))
        L = [0]
        for i in range(n): L.append(L[-1] + (V2[(i + 1) % n] - V2[i]).length)
        rows = [(ins, z0), (V2, z0 + bevel), (V2, z1 - bevel), (ins, z1)] if bevel else [(V2, z0), (V2, z1)]
        for (a, za), (b, zb) in zip(rows, rows[1:]):
            for i in range(n): j = (i + 1) % n; g.quad([(*a[i], za), (*a[j], za), (*b[j], zb), (*b[i], zb)], [(L[i], za), (L[i + 1], za), (L[i + 1], zb), (L[i], zb)], m, bool(bevel) and za != rows[1][1])
        q = ins if bevel else V2
        for i in range(n): j = (i + 1) % n; g.quad([(*c, z1), (*q[i], z1), (*q[j], z1)], [tuple(c), tuple(q[i]), tuple(q[j])], top or m); g.quad([(*c, z0), (*q[j], z0), (*q[i], z0)], [tuple(c), tuple(q[j]), tuple(q[i])], m)
        s.add(g, M or Matrix.Identity(4)); return s
    def cushion(s, c, size, m, puff=.35, n=6, M=None, flat=False, buttons=None):
        """A stuffed cushion: rounded box whose faces bulge. buttons = (nx, ny) deep buttoning on top."""
        g = Mesh(); h = Vector(size) / 2; e = 1.0
        def P(u, v, f):
            x, y = u * 2 - 1, v * 2 - 1; r = (1 - abs(x) ** 4) * (1 - abs(y) ** 4); edge = (max(0, 1 - x * x) ** .22, max(0, 1 - y * y) ** .22); z = h.z * ((1 - puff) * min(edge) + puff * r)
            if buttons and f > 0:
                bx, by = buttons; d = min(math.hypot((u - (i + .5 + (j % 2) * .5 - .25) / bx) * bx, (v - (j + .5) / by) * by) for i in range(bx) for j in range(by)); z -= h.z * .5 * math.exp(-(d / .22) ** 2)
            return Vector((x * h.x * (1 - .03 * y * y), y * h.y * (1 - .03 * x * x), (z if f > 0 else (-h.z if flat else -z))))
        for f in (1, -1):
            for i in range(n):
                for j in range(n):
                    q = [(i / n, j / n), ((i + 1) / n, j / n), ((i + 1) / n, (j + 1) / n), (i / n, (j + 1) / n)]; q = q if f > 0 else q[::-1]; pts = [P(u, v, f) for u, v in q]; g.quad(pts, [(u * size[0], v * size[1]) for u, v in q], m, True)
        if flat:
            for i in range(n):
                for a, b in (((i / n, 0), ((i + 1) / n, 0)), (((i + 1) / n, 1), (i / n, 1)), ((1, i / n), (1, (i + 1) / n)), ((0, (i + 1) / n), (0, i / n))): p = [P(*a, -1), P(*b, -1), P(*b, 1), P(*a, 1)]; g.quad(p, [(0, 0), (.1, 0), (.1, .1), (0, .1)], m, True)
        s.add(g, T(c) @ (M or Matrix.Identity(4))); return s
    def ball(s, c, r, m, seg=10, rings=6, sq=(1, 1, 1)): s.lathe([(r * math.sin(math.pi * i / rings), -r * math.cos(math.pi * i / rings)) for i in range(rings + 1)], m, seg, M=T(c) @ S(*sq)); return s
    def leg(s, at, h, m, r=.022, kind='turned', sides=12):
        P = dict(turned=[(0, 0), (.55, 0), (.7, .03), (.5, .06), (.55, .10), (.95, .62), (1.05, .72), (.6, .75), (1.1, .78), (.7, .81), (1.1, .84), (1.1, 1)], taper=[(0, 0), (.5, 0), (1, .9), (1, 1)], reeded=[(0, 0), (.45, 0), (.6, .02), (.45, .05), (.6, .08), (1, .80), (.7, .82), (1.2, .85), (.7, .88), (1.15, .9), (1.15, 1)])[kind]
        s.lathe([(a * r, z * h) for a, z in P], m, sides, at, flutes=8 if kind == 'reeded' else 0, flute=r * .12 if kind == 'reeded' else 0); return s
    def candle(s, at, h=.2, r=.011, lit=True, wax='Wax'):
        s.lathe([(r * .9, 0), (r, .006), (r, h - .004), (r * .75, h), (0, h - .003)], wax, 8, at); s.tube([(at[0], at[1], at[2] + h - .003), (at[0] + .001, at[1], at[2] + h + .008)], .0011, 'Charcoal', 4)
        if lit: s.flame((at[0], at[1], at[2] + h + .004))
        return s
    def flame(s, at, h=.034, m='GlowFlame'): s.lathe([(0, 0), (.20 * h, .16 * h), (.23 * h, .32 * h), (.13 * h, .66 * h), (0, h)], m, 6, at); return s
    def text_quad(s, c, w, h, m, M=None, uv=(0, 0, 1, 1)):
        """An upright picture facing the front (-Y); uv = left, bottom, right, top."""
        a, b, u, v = uv; g = Mesh(); g.quad([(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2)], [(a, b), (u, b), (u, v), (a, v)], m); s.add(g, T(c) @ (M or Matrix.Identity(4))); return s
    def cloth(s, f, nu, nv, m, scale=(1, 1), two=False, thick=.004):
        """A sheet given by f(u, v) -> point, u and v from 0 to 1; scale = its size in metres for the UVs; two: a back as well."""
        g = [[Vector(f(i / nu, j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]; uv = lambda i, j: (i / nu * scale[0], j / nv * scale[1])
        nor = lambda i, j: ((g[min(nu, i + 1)][j] - g[max(0, i - 1)][j]).cross(g[i][min(nv, j + 1)] - g[i][max(0, j - 1)])).normalized()
        for i in range(nu):
            for j in range(nv):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]; s.quad([g[a][b] for a, b in q], [uv(a, b) for a, b in q], m, True)
                if two: s.quad([g[a][b] - nor(a, b) * thick for a, b in q[::-1]], [uv(a, b) for a, b in q[::-1]], m, True)
        return s
def tri(me): return sum(len(p.vertices) - 2 for p in me.polygons)
def U(p): return [round(-p[0], 5) + 0., round(p[2], 5) + 0., round(-p[1], 5) + 0.]
def turn(e):
    """Unity's euler angles as a matrix of this file's axes."""
    A = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); return A.inverted() @ (R(e[1], 'Y') @ R(e[0], 'X') @ R(e[2], 'Z')) @ A
class Kit:
    def __init__(s, name, surface='Wood', prefab=None, still=True, collider='boxes', lods=3, sharp=38): s.name, s.surface, s.prefab, s.still, s.collider, s.lods, s.sharp = name, surface, prefab, still, collider, lods, sharp; s.m = Mesh(); s.parts = []; s.boxes = []; reset()
    def part(s, name, mesh=None, pivot=(0, 0, 0), parent=None, sharp=None, euler=(0, 0, 0)):
        """A child that moves. mesh is drawn around its own pivot; pivot counts from the parent (or the origin). euler = turned like this in Unity."""
        s.parts.append((name, mesh, Vector(pivot), parent, sharp, euler)); return mesh
    def col(s, c, size, part=None): s.boxes.append((c, size, part))
    def save(s):
        bpy.ops.wm.read_factory_settings(use_empty=True); d = HOME + 'Props/' + s.name; os.makedirs(d, exist_ok=True); objs = []; mats = []; counts = []
        def use(mesh):
            for n in mesh.mats:
                if n not in mats: mats.append(n)
        def obj(mesh, name, sharp=None):
            use(mesh); keep = mesh.mats; mesh.mats = ['M_' + n.replace('.', '_') for n in keep]; o = mesh.object(name, .0002, sharp or s.sharp); mesh.mats = keep; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='wn'); return o
        lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
        if s.m.f:
            o = obj(s.m, s.name); t = tri(o.data); n = s.lods if t > 1500 else 1; o.name = o.data.name = s.name + ('_LOD0' if n > 1 else ''); objs.append(o); counts.append(t)
            for v in o.data.vertices: lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
            for l in range(1, n):
                c = o.copy(); c.data = o.data.copy(); c.name = c.data.name = f'{s.name}_LOD{l}'; bpy.context.scene.collection.objects.link(c); md = c.modifiers.new('d', 'DECIMATE'); md.ratio = (.45, .15)[l - 1]; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier='d'); unsheet(c); objs.append(c); counts.append(tri(c.data))
        P = []; world = {}
        for name, mesh, piv, parent, sharp, eul in s.parts:
            M = (world[parent] if parent else Matrix.Identity(4)) @ T(piv) @ turn(eul); world[name] = M; e = dict(name=name, pos=U(piv), euler=list(eul), parent=parent or '', mesh='')
            if mesh:
                o = obj(mesh, 'Part_' + name, sharp); e['mesh'] = o.name; objs.append(o); counts.append(tri(o.data))
                for v in o.data.vertices: q = M @ v.co; lo = Vector(map(min, lo, q)); hi = Vector(map(max, hi, q))
            P.append(e)
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.export_scene.fbx(filepath=f'{d}/SM_{s.name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False, colors_type='NONE')
        z = hi - lo; J = dict(name=s.name, surface=s.surface, collider=s.collider, still=s.still, mats=[m for m in mats], size=[round(z.x, 3), round(z.z, 3), round(z.y, 3)], tris=counts, parts=P, boxes=[dict(c=U(c), s=[size[0], size[2], size[1]], part=p or '') for c, size, p in s.boxes])
        if s.prefab: J['prefab'] = s.prefab
        if getattr(s, 'lamp', None): J['lamp'] = s.lamp
        for e in P:
            if e['name'] in getattr(s, 'scales', {}): e['scale'] = s.scales[e['name']]
        json.dump(J, open(d + '/kit.json', 'w'), indent=1); print(f"@@ {s.name}: {z.x:.2f} wide, {z.z:.2f} high, {z.y:.2f} deep, from {lo.z:.2f}; tris {counts[:3]}, parts {[p['name'] for p in P][:9]}, {len(mats)} materials", flush=True)
def reset(): pass
ALL = {}
def prop(f): ALL[f.__name__] = f; return f
def main():
    a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for k, f in ALL.items():
        if not a or any(k == x or (x.endswith('*') and k.startswith(x[:-1])) for x in a): f()
