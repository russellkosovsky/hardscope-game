"""Earth-filled wall units, whole props with their detail levels.  Blender -b --factory-startup -P hesco.py -- props_dir [preview.png]
A cell is 1.06 m wide and deep and 1.37 m high: four felt panels pressed out by the fill, coiled hinges at the posts, a sagging rim, sand and stones to the top. Skin: hesco_tex.py.
UV = place on one panel (0..1); which panel of the sheet, mirrored or not, and its tint are chosen by the shader for every cell.
Vertex colour: R = cell / 8, G = kind (0 panel, 0.5 torn panel, 1 fill), A = how open to the sky."""
import bpy, json, math, os, random, sys
from mathutils import Vector, noise
out, *shot = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); C = 1.06; TALL = 1.37; FOOT = .08  # every unit reaches a little below its base, so stacked tiers never show a gap
class Mesh:
    def __init__(s): s.v, s.uv, s.col, s.f = [], [], [], []
    def grid(s, nu, nv, at, uv, col, flip=False, both=False):
        for back in ((0, 1) if both else (0,)):
            b = len(s.v); s.v += [at(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]; s.uv += [uv(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]; s.col += [col(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)]
            for j in range(nv):
                for i in range(nu): q = [b + j * (nu + 1) + i, b + j * (nu + 1) + i + 1, b + (j + 1) * (nu + 1) + i + 1, b + (j + 1) * (nu + 1) + i]; s.f.append(q[::-1] if flip != bool(back) else q)
def unit(n, h, seed, lod, torn=None):
    R = random.Random(seed); m = Mesh(); low = h < 1.3; v0 = 1 - h / TALL
    post = [[(R.gauss(0, .013) if 0 < k < n else 0, R.gauss(0, .013), R.uniform(-.022, .012)) for k in range(n + 1)] for _ in (0, 1)]  # how far each post's top is off: along, across, up
    bulge = [[R.uniform(.050, .092) for _ in range(n)] for _ in (0, 1)]; sag = [[R.uniform(.012, .042) for _ in range(n)] for _ in (0, 1)]; heap = [R.uniform(.015, .060) for _ in range(n)]; tongue = [[(R.random() < .45, R.uniform(.05, .5), R.uniform(.28, .5), R.uniform(.05, .13)) for _ in range(n)] for _ in (0, 1)]
    if torn is not None: bulge[0][torn] *= .55; sag[0][torn] = .055; tongue[0][torn] = (False, 0, 0, 0)
    x = lambda k: (k - n / 2) * C
    def rim(side, k, u): a, b = post[side][k], post[side][k + 1]; return h + a[2] * (1 - u) + b[2] * u - sag[side][k] * (1 - (2 * u - 1) ** 2)
    def lean(side, k, u, i): return post[side][k][i] * (1 - u) + post[side][k + 1][i] * u
    def face(side, k, u, v):  # side 0 looks to -Y, side 1 to +Y
        s = -1 if side == 0 else 1; b = bulge[side][k] * (1 - abs(2 * u - 1) ** 2.4) * max(0, math.sin(math.pi * v ** .72)) ** .8; p = Vector((x(k) + u * C, 0, v * h)); b += .022 * noise.noise(p * 2.3 + Vector((seed * 5.1, side * 9, 0))) * (1 - abs(2 * u - 1) ** 6) * min(1, 6 * v * (1 - v))
        return (x(k) + u * C + lean(side, k, u, 0) * v, s * (C / 2 + b) + lean(side, k, u, 1) * v, v * (rim(side, k, u) + FOOT) - FOOT)
    def fill(u, w):  # over the whole row; w across
        t = min(u * n, n - 1e-6); k = int(t); a = t - k; y = (w - .5) * (C - .04); r = rim(0, k, a) * (1 - w) + rim(1, k, a) * w
        edge = (1 - (2 * w - 1) ** 4) * (1 - .55 * abs(2 * a - 1) ** 3); p = Vector((x(k) + a * C, y, seed)); return (p.x, y, r - .040 + heap[k] * edge + .030 * noise.noise(p * 3.1) * edge + .014 * noise.noise(p * 8.3) * edge)
    nu, nv, nt = ((8, 9, 5), (4, 4, 2), (2, 2, 1))[lod]; open_ = lambda u, v: .62 + .38 * min(1, 7 * min(u, 1 - u) + .15) * min(1, .45 + 3.2 * v)
    for side in (0, 1):
        for k in range(n):
            kind = .5 if side == 0 and torn == k else 0; flat = lambda u, v, side=side: (u if side == 0 else 1 - u, v0 + (1 - v0) * v)
            m.grid(nu, nv, lambda u, v: face(side, k, u, v), flat, lambda u, v: (k / 8, kind, 0, open_(u, v)), flip=side == 1)
            if lod == 2: continue
            s = -1 if side == 0 else 1; lip = lambda u, v: (lambda p: (p[0], p[1] - s * .014 * min(1, v * 2), p[2] - .062 * max(0, v * 2 - 1)))(face(side, k, u, 1)); m.grid(nu, 2 if lod == 0 else 1, lip, lambda u, v: (u, .985 - .03 * v), lambda u, v: (k / 8, 0, 0, .95 - .35 * v), flip=side == 1)
            if lod: continue
            has, a, width, drop = tongue[side][k]
            if has:  # spare felt folded out over the rim
                ragged = [R.uniform(.5, 1.15) for _ in range(8)]; prof = ((0, 0), (.012, .020), (.030, .010), (.026, -.4), (.018, -1))
                def fold(u, v): q = prof[round(v * 4)]; b = a + u * width * (1 - .08 * v); p = face(side, k, min(b, 1), 1); d = q[1] if q[1] > -.1 else q[1] * drop * ragged[round(u * 6)]; f = face(side, k, min(b, 1), max(0, 1 + min(0, d) / h)); return (p[0], f[1] + s * (q[0] + .006), p[2] + d)
                m.grid(6, 4, fold, lambda u, v: (.55 + .4 * u, .995 - .045 * v), lambda u, v: (k / 8, 0, 0, .92), flip=side == 1, both=True)
        if lod == 0:
            for k in range(n + 1):  # coiled hinges
                kk = min(k, n - 1); foot, top = face(side, kk, k - kk, 0), face(side, kk, k - kk, 1); s = -1 if side == 0 else 1
                m.grid(5, 1, lambda u, v: (foot[0] * (1 - v) + top[0] * v + .015 * math.cos(u * math.tau), foot[1] * (1 - v) + top[1] * v + .004 * s + .015 * math.sin(u * math.tau), (top[2] + .018 + FOOT) * v - FOOT), lambda u, v: (.024 * u, v0 + (1 - v0) * v), lambda u, v: (kk / 8, 0, 0, .8))
    for end in (0, 1):
        s = 2 * end - 1; k = end * (n - 1); b = R.uniform(.018, .034); m.grid((6, 3, 1)[lod], (6, 3, 1)[lod], lambda u, v: (s * (n * C / 2 + b * (1 - abs(2 * u - 1) ** 2.4) * math.sin(math.pi * v ** .72)), (u - .5) * C + (post[0][end * n][1] * (1 - u) + post[1][end * n][1] * u) * v, -FOOT + v * (FOOT + h + post[0][end * n][2] * (1 - u) + post[1][end * n][2] * u - .02 * (1 - (2 * u - 1) ** 2))), lambda u, v: (u if end else 1 - u, v0 + (1 - v0) * v), lambda u, v: ((5 + end) / 8, 0, 0, open_(u, v)), flip=end == 0)
    m.grid(n * nt, max(2, nt), fill, lambda u, w: (1 - abs(1 - (u * n) % 2), w), lambda u, w: (0, 1, 0, .72 + .28 * min(1, 8 * min(w, 1 - w))))
    if lod == 0:
        for k in range(1, n):  # the felt walls between cells just show
            m.grid(6, 1, lambda u, v: (x(k) + post[0][k][0] * (1 - u) + post[1][k][0] * u + .012 * math.sin(u * 9 + seed), (u - .5) * (C - .03), fill(k / n, .02 + .96 * u)[2] - .02 + v * (.030 + .022 * noise.noise(Vector((u * 4, k, seed))))), lambda u, v: (.1 + .8 * u, .965 + .03 * v), lambda u, v: (k / 8, 0, 0, .8), both=True)
    return m
def prop(name, n, low=False, seed=0, torn=None):
    h = TALL * .75 if low else TALL; mat = bpy.data.materials.new('M_' + name); objs = []; tris = []; d = f'{out}/{name}'; os.makedirs(d, exist_ok=True)
    for lod in range(3):
        g = unit(n, h, seed, lod, torn); me = bpy.data.meshes.new(f'{name}_LOD{lod}'); me.from_pydata(g.v, [], g.f); me.materials.append(mat); u = me.uv_layers.new(name='UVMap'); c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); ix = [l.vertex_index for l in me.loops]
        u.data.foreach_set('uv', [x for i in ix for x in g.uv[i]]); c.data.foreach_set('color', [x for i in ix for x in g.col[i]]); me.shade_smooth(); me.update(); o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); objs.append(o); tris.append(sum(len(f) - 2 for f in g.f))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=f'{d}/SM_{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, path_mode='STRIP', bake_anim=False, colors_type='LINEAR')
    s = objs[0].dimensions; json.dump(dict(name=name, surface='Sand', collider='none', size=[round(s.x, 3), round(s.z, 3), round(s.y, 3)], tris=tris, source='own', share='Hesco', materials=[dict(name='M_' + name)]), open(f'{d}/prop.json', 'w'), indent=1); print('@@', name, tris, [round(v, 2) for v in s]); return objs
all_ = [prop('Hesco4', 4, seed=1), prop('Hesco4B', 4, seed=2), prop('Hesco4C', 4, seed=3), prop('Hesco4T', 4, seed=4, torn=2), prop('Hesco3', 3, seed=5), prop('Hesco2', 2, seed=6), prop('Hesco1', 1, seed=7), prop('HescoLow4', 4, True, 8), prop('HescoLow4B', 4, True, 9), prop('HescoLow2', 2, True, 10), prop('HescoLow1', 1, True, 11)]
if shot:
    tex = os.path.abspath(shot[1]); nt = bpy.data.materials.new('skin'); nt.use_nodes = True; T = nt.node_tree; N, L = T.nodes, T.links; bsdf = N['Principled BSDF']; uv = N.new('ShaderNodeUVMap'); col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; sep = N.new('ShaderNodeSeparateColor'); L.new(col.outputs[0], sep.inputs[0]); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.5, .5, 1); L.new(uv.outputs[0], mp.inputs[0]); half = N.new('ShaderNodeCombineXYZ'); wh = N.new('ShaderNodeTexWhiteNoise'); wh.noise_dimensions = '1D'; L.new(sep.outputs[0], wh.inputs['W'])
    def math_(op, a, b): q = N.new('ShaderNodeMath'); q.operation = op; [L.new(v, q.inputs[i]) if not isinstance(v, (int, float)) else setattr(q.inputs[i], 'default_value', v) for i, v in enumerate((a, b))]; return q.outputs[0]
    k = math_('GREATER_THAN', sep.outputs[1], .75); t = math_('GREATER_THAN', sep.outputs[1], .25); L.new(math_('MULTIPLY', math_('MAXIMUM', k, math_('MULTIPLY', math_('GREATER_THAN', wh.outputs[0], .5), math_('SUBTRACT', 1, t))), .5), half.inputs[0]); L.new(math_('MULTIPLY', math_('SUBTRACT', 1, t), .5), half.inputs[1]); add = N.new('ShaderNodeVectorMath'); L.new(mp.outputs[0], add.inputs[0]); L.new(half.outputs[0], add.inputs[1])
    im = [N.new('ShaderNodeTexImage') for _ in range(2)]; im[0].image = bpy.data.images.load(tex + '/T_Hesco_BC.jpg'); im[1].image = bpy.data.images.load(tex + '/T_Hesco_N.png'); im[1].image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); [L.new(add.outputs[0], i.inputs[0]) for i in im]; L.new(im[0].outputs[0], bsdf.inputs['Base Color']); L.new(im[1].outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], bsdf.inputs['Normal']); bsdf.inputs['Roughness'].default_value = .85
    def show(objs, lod, at, yaw=0): o = objs[lod]; c = o.copy(); bpy.context.scene.collection.objects.link(c); c.location = at; c.rotation_euler[2] = yaw; c.data = o.data.copy(); c.data.materials[0] = nt
    [show(all_[i], 0, ((i - 1) * 4.24, 0, 0)) for i in (0, 1, 3)]; [show(all_[7 + i], 0, ((i - .5) * 4.24, .3, 1.36)) for i in (0, 1)]; show(all_[1], 1, (-4.24, 7, 0)); show(all_[2], 2, (0, 7, 0)); show(all_[4], 0, (-1.4, -2.6, 0), .5)
    for os_ in all_: [bpy.data.objects.remove(o) for o in os_]
    bpy.ops.mesh.primitive_plane_add(size=60); g = bpy.data.materials.new('g'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.42, .31, .2, 1); bpy.context.object.data.materials.append(g)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3.6; sun.data.angle = .01; sun.rotation_euler = (math.radians(42), 0, math.radians(-40)); w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.42, .55, .8, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.lens = 26; cam.location = (3.4, -5.6, 2.6); cam.rotation_euler = (Vector((-.4, 0, 1.0)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc = bpy.context.scene; [sc.collection.objects.link(o) for o in (sun, cam)]; sc.camera = cam; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1100, 620; sc.view_settings.view_transform = 'AgX'; sc.render.filepath = os.path.abspath(shot[0]); bpy.ops.render.render(write_still=True)
