"""People who never lived, sitting for their portraits: heads of the Rocketbox avatars (MIT), clothes of 1800 to 1880 made here, one lamp from the side. Gives plain renders; paintings.py makes oil paint of them.
  Blender -b --factory-startup --disable-autoexec -P Tools/maps/whitehouse/sitters.py -- <outdir> [name ...]"""
import glob, math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *; from joinery import feather, seal
sys.path.insert(0, ROOT + '/Tools/assets'); from common import RAW
AV = RAW + '/rocketbox/Assets/Avatars'
# head: avatar; coat, vest: colours; turn: head to the shoulders, body: shoulders to the painter, look: where he looks; grey: how white the hair
P = dict(
 senator=dict(head='Business_Male_05', coat=(.018, .017, .020), vest=(.42, .36, .24), turn=16, body=-24, bg='brown', grey=.75, scarf='white'),
 captain=dict(head='Male_Adult_05', coat=(.020, .032, .085), vest=(.62, .58, .48), turn=-14, body=26, bg='sea', gold=True, grey=0, scarf='black'),
 widow=dict(head='Medical_Female_01', f=True, coat=(.012, .011, .013), turn=10, body=-22, bg='brown', cap=True, grey=.6),
 merchant=dict(head='Business_Male_04', coat=(.10, .045, .022), vest=(.35, .30, .10), turn=-18, body=20, bg='green', beard=.5, grey=.3, scarf='white'),
 bride=dict(head='Female_Adult_17', f=True, coat=(.60, .57, .50), turn=-12, body=24, bg='sky', shawl=(.33, .05, .05), grey=0),
 judge=dict(head='Gardener_Male_01', coat=(.05, .010, .012), vest=(.03, .03, .03), turn=8, body=-14, bg='curtain', grey=.9, scarf='white'),
 general=dict(head='Business_Male_06', coat=(.016, .022, .050), vest=(.55, .47, .28), turn=-20, body=28, bg='fire', gold=True, sash=True, beard=.5, grey=.5, scarf='black'),
 poet=dict(head='Business_Male_01', coat=(.028, .040, .030), vest=(.20, .06, .05), turn=22, body=-20, bg='sky', grey=0, scarf='loose'),
 governess=dict(head='Business_Female_04', f=True, coat=(.055, .062, .080), turn=14, body=-26, bg='green', grey=.1),
 doctor=dict(head='Medical_Male_01', coat=(.030, .026, .024), vest=(.09, .10, .12), turn=-10, body=16, bg='brown', beard=.7, grey=0, scarf='black'),
 envoy=dict(head='Business_Male_03', coat=(.09, .10, .06), vest=(.55, .52, .44), turn=18, body=-28, bg='curtain', gold=True, grey=.95, scarf='white'),
 singer=dict(head='Female_Adult_03', f=True, coat=(.030, .080, .058), turn=-16, body=20, bg='curtain', shawl=(.50, .38, .16), grey=0),
 host=dict(big=True, head='Male_Adult_03', coat=(.013, .013, .015), vest=(.50, .48, .43), turn=0, body=0, bg='curtain', grey=.4, scarf='white', uncanny=True),
 # faces larger than life for the eyes that follow (whquest puts the eyes in): painted without them
 eye1=dict(close=True, head='Business_Male_05', coat=(.03, .012, .010), vest=(.30, .27, .20), turn=6, body=-20, bg='brown', grey=.8, scarf='white', uncanny=True),
 eye2=dict(close=True, head='Female_Adult_15', f=True, coat=(.05, .012, .016), turn=-5, body=16, bg='green', grey=.2, uncanny=True),
 eye3=dict(close=True, head='Medical_Male_01', coat=(.016, .020, .030), vest=(.10, .09, .07), turn=-7, body=18, bg='curtain', beard=.6, grey=.7, scarf='black', uncanny=True),
 eye4=dict(close=True, head='Female_Adult_17', f=True, coat=(.012, .011, .013), turn=5, body=-14, bg='brown', cap=True, grey=.5, uncanny=True),
 eye5=dict(close=True, head='Business_Male_06', coat=(.020, .030, .060), vest=(.45, .42, .34), turn=8, body=-22, bg='sea', gold=True, grey=.6, scarf='white', uncanny=True),
 eye6=dict(close=True, head='Business_Female_04', f=True, coat=(.030, .035, .028), turn=-4, body=14, bg='curtain', grey=.9, uncanny=True))
def mat(name, col, rough=.75, metal=0, bump=0, scale=60, sheen=0, trans=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Sheen Weight'].default_value = sheen
    n = t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = 5; r = t.nodes.new('ShaderNodeMix'); r.data_type = 'RGBA'; r.inputs[6].default_value = (*[c * .72 for c in col], 1); r.inputs[7].default_value = (*[min(1, c * 1.25) for c in col], 1); t.links.new(n.outputs[0], r.inputs[0]); t.links.new(r.outputs[2], b.inputs['Base Color'])
    if bump: u = t.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = .004; t.links.new(n.outputs[0], u.inputs['Height']); t.links.new(u.outputs[0], b.inputs['Normal'])
    return m
TORSO = [(.98, .165, .120, .0), (1.10, .172, .122, .0), (1.22, .185, .128, -.003), (1.32, .196, .130, -.004), (1.39, .196, .122, .002), (1.435, .168, .106, .008), (1.47, .118, .090, .014), (1.50, .080, .076, .016), (1.53, .066, .068, .012)]
WAIST = [(.98, .150, .115, 0), (1.10, .118, .092, 0), (1.18, .132, .108, -.006), (1.27, .158, .134, -.018), (1.33, .162, .130, -.014), (1.38, .160, .108, .0), (1.42, .130, .090, .010), (1.455, .085, .072, .018), (1.49, .060, .060, .018)]
def tor(z, L=TORSO):
    for a, b in zip(L, L[1:]):
        if a[0] <= z <= b[0]: t = (z - a[0]) / (b[0] - a[0]); t = t * t * (3 - 2 * t) * .35 + t * .65; return [a[i] + (b[i] - a[i]) * t for i in (1, 2, 3)]
    return L[-1][1:] if z > L[-1][0] else L[0][1:]
def skin(z, a, out=0., L=TORSO): rx, ry, y = tor(z, L); return Vector(((rx + out) * math.sin(a), y - (ry + out) * math.cos(a), z))   # a = 0 in front, positive to +X
def arm(g, s, m, puff=0, r0=.066):
    p = [Vector((s * .120, .012, 1.408)), Vector((s * .160, .013, 1.400)), Vector((s * .200, .016, 1.372)), Vector((s * .226, .019, 1.325)), Vector((s * .242, .024, 1.25)), Vector((s * .258, .030, 1.15)), Vector((s * .262, .010, 1.05)), Vector((s * .235, -.07, 1.00)), Vector((s * .16, -.16, .985))]; g.tube(p, [r0 * .70, r0 * .84, r0 * .93, r0 * .98, r0 * .94, r0 * .86, r0 * .82, r0 * .72, r0 * .62], m, 20)
def dress_man(q, r):
    g = Mesh(); C, V, W = 'coat', 'vest', 'linen'; g.lathe([(1, 0)], C) if 0 else None
    g.cloth(lambda u, v: skin(.98 + v * .50, (u - .5) * TAU * .7, .006), 30, 16, V, (1, 1)); opening = lambda z: math.radians(9 + 40 * smooth(1.10, 1.46, z))
    def coat(u, v): z = .98 + v * .49; o = opening(z); a = o + u * (TAU - 2 * o); return skin(z, a, .017 + .004 * math.sin(a * 3 + z * 20))
    g.cloth(coat, 56, 20, C, (1.2, .5), True, .004)
    for s in (-1, 1):
        def lapel(u, v, s=s): z = 1.12 + v * .335; o = opening(z); w = math.radians(30) * math.sin(math.pi * min(1, v * .93 + .05)) ** .8 * (1 if v < .72 else 1.0 - .55 * (abs(v - .76) < .035)); a = o + (u if s > 0 else 1 - u) * w; return skin(z, s * a, .024 + .010 * math.sin(math.pi * (u if s > 0 else 1 - u)))
        g.cloth(lapel, 8, 22, C, (.2, .4), True, .004); arm(g, s, C)
        for i in range(4): p = skin(1.30 - .075 * i, s * (opening(1.30 - .075 * i) + math.radians(20)), .030); g.ball(p, .0105, 'gold', 10, 6, (1, .6, 1))
    def collar(u, v): a = (u - .5) * TAU * .80 + math.pi; h = v * .090; back = math.cos((u - .5) * TAU * .8 * .5); z = 1.445 + h * (1 if v < .7 else 1.0) - .018 * (1 - back); r_ = .092 + .020 * abs(v - .55) + (.030 * max(0, v - .72) / .28); return Vector((r_ * math.sin(a) * 1.02, .010 - r_ * math.cos(a), z - (.05 * max(0, v - .8) / .2)))
    g.cloth(collar, 34, 9, C, (.6, .1), True, .005)
    k = q.get('scarf', 'white'); S_ = 'black' if k == 'black' else W
    for i in range(5): z = 1.468 + i * .0165; g.tube([(.0745 * math.sin(a) * (1 - .015 * i), .006 - (.078 - .001 * i) * math.cos(a), z + .006 * math.sin(a + i) + .010 * (1 + math.cos(a)) * (-.5)) for a in [TAU * j / 30 for j in range(30)]], .0125, S_, 8, closed=True)
    if k in ('white', 'loose'):
        for s in (-1, 1): g.cushion((s * .034, -.090, 1.468), (.062, .024, .036), W, .5, 6, R(s * 14, 'Y'))
        g.ball((0, -.096, 1.468), .015, W, 10, 7)
        for j in range(2 if k == 'white' else 3): g.cloth(lambda u, v, j=j: (-.030 + .06 * u + (j - .5) * .018 * (1 - v), -.100 - .016 * math.sin(u * TAU * 2.2 + j) * (1.1 - v) - .062 * (1 - v), 1.465 - .15 * (1 - v) - .012 * math.sin(u * 9)), 14, 8, W, (.1, .15), True, .002)
    else:
        for s in (-1, 1): g.cushion((s * .030, -.092, 1.462), (.055, .020, .028), S_, .5, 6, R(s * 10, 'Y')); g.cloth(lambda u, v, s=s: (s * (.014 + .02 * (1 - v)) + (u - .5) * .026, -.098 - .02 * (1 - v), 1.46 - .10 * (1 - v)), 3, 4, S_, (.1, .1), True, .002)
        for s in (-1, 1): g.cloth(lambda u, v, s=s: Vector((s * (.012 + .055 * (u if s > 0 else 1 - u)), -.076 + .040 * (u if s > 0 else 1 - u), 1.512 + .040 * v - .012 * (u if s > 0 else 1 - u))), 4, 3, W, (.1, .1), True, .002)
    for i in range(6): g.ball(skin(1.13 + .052 * i, 0, .008), .0065, 'gold', 8, 5)
    if q.get('gold'):
        for s in (-1, 1):
            c = Vector((s * .180, .012, 1.462)); g.cushion(c, (.135, .115, .030), 'gold', .5, 6, R(s * 20, 'Y'))
            for i in range(15): a = math.radians(-100 + i * 200 / 14); p = c + Vector((s * (.052 + .012 * math.cos(a)), .055 * math.sin(a), -.030)); g.tube([p, p + Vector((s * .010, 0, -.055))], .0052, 'gold', 6)
            for i in range(9): z = 1.15 + i * .034; p = skin(z, s * (opening(z) + .05), .036); g.tube([p + Vector((0, 0, 0)), skin(z + .004, s * (opening(z) + .40), .036)], .0035, 'gold', 6)
        g.tube([skin(1.05 + .40 * i / 20, opening(1.05 + .40 * i / 20) * 1, .030) for i in range(21)], .004, 'gold', 6)
    if q.get('sash'): g.cloth(lambda u, v: skin(1.40 - .40 * v + .055 * (u - .5), math.radians(-62 + 124 * v), .034 + .003 * math.sin(u * 14)), 6, 30, 'sash', (.1, .6), True, .003)
    if q.get('gold') or q.get('sash'):
        for x, z in ((.55, 1.30), (.72, 1.285)): p = skin(z, x, .034); g.ball(p, .018, 'gold', 10, 6, (1, .4, 1)); g.box(p + Vector((0, 0, .034)), (.022, .006, .040), 'sash', .001)
    return g
def dress_woman(q, r):
    g = Mesh(); C, W = 'coat', 'linen'; L = WAIST; g.cloth(lambda u, v: skin(.98 + v * .49, u * TAU, .006 + .0025 * math.sin(u * TAU * 22) * (1 - v), L), 80, 26, C, (1, .5)); low = q.get('shawl')
    for s in (-1, 1): 
        p = [Vector((s * .085, .008, 1.395)), Vector((s * .125, .010, 1.385)), Vector((s * .165, .012, 1.352)), Vector((s * .192, .014, 1.30)), Vector((s * .205, .016, 1.24)), Vector((s * .215, .02, 1.17)), Vector((s * .212, .0, 1.07)), Vector((s * .17, -.09, 1.01)), Vector((s * .09, -.17, 1.0))]; g.tube(p, [.036, .052, .066, .072, .070, .056, .046, .038, .032], C, 22)
    def lace(u, v): a = u * TAU; ru = .010 * math.sin(a * 17) * v; return Vector(((.064 + .050 * v + ru) * math.sin(a), .016 - (.062 + .052 * v + ru) * math.cos(a), 1.492 - .058 * v - .016 * v * math.cos(a)))
    g.cloth(lace, 120, 5, W, (.6, .06), True, .0015); g.tube([(.062 * math.sin(a), .016 - .061 * math.cos(a), 1.500 + .004 * math.cos(a)) for a in [TAU * j / 28 for j in range(28)]], .0075, W, 8, closed=True); g.ball((0, -.074, 1.470), .016, 'gold', 14, 8, (1, .45, 1.25)); g.ball((0, -.0815, 1.470), .010, 'jewel', 12, 7, (1, .4, 1.25))
    for i in range(9): g.ball(skin(1.10 + .038 * i, 0, .010, L), .0052, 'black', 8, 5)
    if low: 
        def shawl(u, v): a = math.radians(-152 + 304 * u) + math.pi; f = abs(2 * u - 1); z = 1.425 - .30 * f ** 1.7 - .13 * v; return skin(max(1.0, z), a, .030 + .012 * math.sin(v * 13 + u * 8) + .035 * f * v, L) + Vector((0, 0, 0))
        g.cloth(shawl, 60, 14, 'shawl', (1.2, .3), True, .003)
    if q.get('cap'):
        c = Vector((0, .040, 1.612))
        def cap(u, v): a = (u - .5) * TAU * .74 + math.pi; e = v * 1.45; ru = .008 * math.sin(a * 24) * max(0, v - .78) / .22; r_ = .112 + ru; return c + Vector((r_ * math.sin(a) * math.sin(e), -r_ * 1.10 * math.cos(a) * math.sin(e), r_ * 1.0 * math.cos(e)))
        g.cloth(cap, 90, 14, W, (.7, .3), True, .002)
    return g
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
def head(q, body):
    """Imports the avatar, keeps head and hair, turns the head, ages the hair, returns the meshes."""
    f = glob.glob(f"{AV}/*/{q['head']}/Export/{q['head']}.fbx")[0]; tx = os.path.dirname(os.path.dirname(f)) + '/Textures/'; bpy.ops.import_scene.fbx(filepath=f); ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); ms = [o for o in bpy.data.objects if o.type == 'MESH' and o.name[:2] != 'c_']
    for b in ar.pose.bones:
        if b.name.endswith(('Head', 'Neck')): m = b.matrix.copy(); t = m.to_translation(); b.matrix = Matrix.Translation(t) @ Matrix.Rotation(math.radians(-q['turn'] / 2), 4, ar.matrix_world.to_3x3().inverted() @ Vector((0, 0, 1))) @ Matrix.Translation(-t) @ m; bpy.context.view_layer.update()
    q['eyes'] = [ar.matrix_world @ b.head for b in ar.pose.bones if b.name.endswith(('LEye', 'REye'))]; out = []; white = q.get('grey', 0); dg = bpy.context.evaluated_depsgraph_get()
    for o in ms:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); n = bpy.data.objects.new('head', me); bpy.context.scene.collection.objects.link(n); out.append(n)
    for o in list(bpy.data.objects):
        if o not in out and o.type in ('MESH', 'ARMATURE', 'EMPTY') and o is not body: bpy.data.objects.remove(o, do_unlink=True)
    import bmesh
    for o in out:
        keep = [i for i, m in enumerate(o.data.materials) if m.name.split('.')[0].endswith(('_head', '_opacity'))]; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[p for p in bm.faces if p.material_index not in keep], context='FACES'); bm.to_mesh(o.data); bm.free()
        for i, m in enumerate(o.data.materials):
            if i not in keep: continue
            b0 = m.name.split('.')[0]; part = b0.split('_')[-1]; pre = tx + b0; m.use_nodes = True; t = m.node_tree; t.nodes.clear(); outn = t.nodes.new('ShaderNodeOutputMaterial'); b = t.nodes.new('ShaderNodeBsdfPrincipled'); t.links.new(b.outputs[0], outn.inputs[0]); c = t.nodes.new('ShaderNodeTexImage'); c.image = bpy.data.images.load(pre + '_color.tga'); hs = t.nodes.new('ShaderNodeHueSaturation'); t.links.new(c.outputs[0], hs.inputs['Color']); b.inputs['Roughness'].default_value = .48
            if part == 'opacity': hs.inputs['Saturation'].default_value = 1 - white * .9; hs.inputs['Value'].default_value = 1 + 2.6 * white; t.links.new(c.outputs[1], b.inputs['Alpha']); m.surface_render_method = 'DITHERED'
            else:
                hs.inputs['Saturation'].default_value = .80 if not q.get('uncanny') else .45; hs.inputs['Value'].default_value = 1.06; b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Scale'].default_value = .01
                if white:  # hair painted on the scalp: where the picture is dark and high on the head
                    g = t.nodes.new('ShaderNodeNewGeometry'); sp = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(g.outputs['Position'], sp.inputs[0]); ob = t.nodes.new('ShaderNodeTexCoord'); t.links.new(ob.outputs['Object'], sp.inputs[0]); z0 = 1.665 if q.get('f') else 1.735; hz = t.nodes.new('ShaderNodeMapRange'); hz.inputs[1].default_value = z0; hz.inputs[2].default_value = z0 + .03; t.links.new(sp.outputs[2], hz.inputs[0]); hy = t.nodes.new('ShaderNodeMapRange'); hy.inputs[1].default_value = -.055; hy.inputs[2].default_value = -.025; t.links.new(sp.outputs[1], hy.inputs[0]); hi = t.nodes.new('ShaderNodeMath'); hi.operation = 'MAXIMUM'; t.links.new(hz.outputs[0], hi.inputs[0]); t.links.new(hy.outputs[0], hi.inputs[1]); bw = t.nodes.new('ShaderNodeRGBToBW'); t.links.new(c.outputs[0], bw.inputs[0]); dk = t.nodes.new('ShaderNodeMapRange'); dk.inputs[1].default_value = .16; dk.inputs[2].default_value = .06; t.links.new(bw.outputs[0], dk.inputs[0]); mu = t.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; t.links.new(hi.outputs[0], mu.inputs[0]); t.links.new(dk.outputs[0], mu.inputs[1]); mx = t.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; t.links.new(mu.outputs[0], mx.inputs[0]); t.links.new(hs.outputs[0], mx.inputs[6]); v = .10 + .42 * white; mx.inputs[7].default_value = (v, v * .97, v * .90, 1); t.links.new(mx.outputs[2], b.inputs['Base Color'])
            if not (part != 'opacity' and white): t.links.new(hs.outputs[0], b.inputs['Base Color'])
            if os.path.exists(pre + '_normal.tga'): im = bpy.data.images.load(pre + '_normal.tga'); im.colorspace_settings.name = 'Non-Color'; n = t.nodes.new('ShaderNodeTexImage'); n.image = im; nm = t.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = 1.3; t.links.new(n.outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], b.inputs['Normal'])
    return out
def whiskers(q, heads, r):
    """Side whiskers or a full beard: tufts set on the skin of cheek and jaw."""
    amount = max(q.get('whiskers', 0), q.get('beard', 0)); full = 'beard' in q
    if not amount: return
    from mathutils.bvhtree import BVHTree
    o = max(heads, key=lambda h: len(h.data.polygons)); tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons]); t = Matrix.Rotation(math.radians(-q['turn']), 3, 'Z'); g = Mesh(); axis = Vector((0, .02, 1.63)); n = 0
    for i in range(60000):
        a = r.uniform(-2.2, 2.2); z = r.uniform(1.525, 1.70); aa = abs(a); side = 1.18 < aa < 1.50 and 1.585 < z < 1.69 and abs(aa - 1.34) < .16 - .9 * max(0, z - 1.65); chin = full and aa < 1.35 and z < 1.600 - .012 * (aa > .55) and not (aa < .38 and 1.583 < z < 1.612); lip = full and aa < .42 and 1.606 < z < 1.622
        if not (chin or lip or side and not full): continue
        d = t @ Vector((math.sin(a), -math.cos(a), 0)); c = t @ Vector((0, -.012, 0)) + Vector((0, .0, z)); hit, no, _, _ = tree.ray_cast(c + d * .30, -d, .4)
        if hit is None or no.dot(d) < .05: continue
        L = (.009 + .011 * r.random()) * (.6 + .5 * amount) * (1.7 if chin and z < 1.57 else .7 if lip else 1); dn = (Vector((0, 0, -1)) + no * .30 + Vector((r.uniform(-.35, .35), r.uniform(-.35, .35), 0))).normalized(); s_ = dn.cross(no).normalized() * .0011; e = hit + dn * L; m = hit + dn * L * .5 + no * .004; g.quad([hit - s_, hit + s_, m + s_, m - s_], [(0, 0)] * 4, 'hair'); g.quad([m - s_, m + s_, e], [(0, 0)] * 3, 'hair'); n += 1
        if n > 9000: break
    if g.f: g.object('whiskers', .00001)
def paint_world(q, W=.5):
    b = q['bg']; s = bpy.context.scene; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .055, .07, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    col = dict(brown=((.075, .045, .024), (.012, .008, .006)), green=((.045, .055, .030), (.008, .010, .007)), sea=((.16, .19, .20), (.020, .024, .030)), sky=((.30, .27, .20), (.045, .055, .060)), curtain=((.050, .030, .020), (.010, .007, .006)), fire=((.26, .085, .020), (.020, .009, .007)), black=((.016, .013, .012), (.004, .003, .003)))[b]
    me = bpy.data.meshes.new('bg'); me.from_pydata([(-2, 1.0, 0), (2, 1.0, 0), (2, 1.0, 3), (-2, 1.0, 3)], [], [(0, 1, 2, 3)]); o = bpy.data.objects.new('bg', me); s.collection.objects.link(o); m = bpy.data.materials.new('bg'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); out = t.nodes.new('ShaderNodeOutputMaterial'); e = t.nodes.new('ShaderNodeEmission'); t.links.new(e.outputs[0], out.inputs[0]); g = t.nodes.new('ShaderNodeNewGeometry'); vd = t.nodes.new('ShaderNodeVectorMath'); vd.operation = 'DISTANCE'; vd.inputs[1].default_value = (.25, 1, 1.45); t.links.new(g.outputs['Position'], vd.inputs[0]); mr = t.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value = .05; mr.inputs[2].default_value = .95; t.links.new(vd.outputs['Value'], mr.inputs[0]); nz = t.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 3.2 if b in ('sky', 'sea', 'fire') else 2; nz.inputs['Detail'].default_value = 7; t.links.new(g.outputs['Position'], nz.inputs['Vector']); ad = t.nodes.new('ShaderNodeMath'); ad.operation = 'MULTIPLY_ADD'; ad.inputs[1].default_value = 1.1 if b in ('sky', 'sea', 'fire') else .45; t.links.new(nz.outputs[0], ad.inputs[0]); su = t.nodes.new('ShaderNodeMath'); su.operation = 'SUBTRACT'; su.inputs[1].default_value = .55 if b in ('sky', 'sea', 'fire') else .22; t.links.new(mr.outputs[0], su.inputs[0]); t.links.new(su.outputs[0], ad.inputs[2]); mx = t.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs[6].default_value = (*col[0], 1); mx.inputs[7].default_value = (*col[1], 1); t.links.new(ad.outputs[0], mx.inputs[0]); t.links.new(mx.outputs[2], e.inputs[0]); me.materials.append(m)
    if b == 'curtain': g = Mesh(); g.cloth(lambda u, v: (-.62 + .62 * u + .10 * (1 - v) * (1 - u), .62 + .05 * math.sin(u * 30 + v * 2) + .02 * math.sin(u * 71), .7 + 1.4 * v), 90, 10, 'drape', (1, 2)); g.object('drape', .0001, 80)
def sit(name, out):
    q = P[name]; bpy.ops.wm.read_factory_settings(use_empty=True); r = random.Random(name); s = bpy.context.scene
    mat('coat', q['coat'], .62, bump=.25, scale=240, sheen=.25); mat('vest', q.get('vest', (.3, .3, .3)), .5, bump=.3, scale=120); mat('linen', (.80, .775, .70), .8, bump=.3, scale=200); mat('black', (.012, .012, .014), .45); mat('gold', (.85, .58, .22), .30, 1, .3, 300); mat('sash', (.36, .03, .035) if name == 'general' else (.05, .09, .26), .35); mat('shawl', q.get('shawl') or (.4, .1, .1), .55, bump=.4, scale=80); mat('jewel', (.10, .004, .006), .08); mat('drape', (.17, .018, .018), .6, sheen=.6); k = .055 + .38 * q.get('grey', 0); mat('hair', (k * 1.05, k * .92, k * .80), .7, scale=600)
    g = (dress_woman if q.get('f') else dress_man)(q, r); body = g.object('dress', .0001, 70); hd = head(q, body); 
    for o in hd:
        bpy.context.view_layer.objects.active = o; md = o.modifiers.new('s', 'SUBSURF'); md.levels = md.render_levels = 1
    whiskers(q, hd, r); paint_world(q); piv = bpy.data.objects.new('p', None); s.collection.objects.link(piv)
    for o in list(s.collection.objects):
        if o.name[:2] != 'bg' and o.name[:5] != 'drape' and o is not piv: o.parent = piv
    if q.get('uncanny'): piv.scale = (.96, 1, 1.05); piv.location.z = -.075
    piv.rotation_euler.z = math.radians(q['body'] * .75 + q['turn'] * .0); side = -1 if q['body'] < 0 else 1
    def area(loc, to, e, size, col): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'AREA')); l.data.energy = e; l.data.size = size; l.data.color = col; l.location = loc; l.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); s.collection.objects.link(l)
    area((-.95 * 1, -1.05, 2.25), (0, 0, 1.55), 26, .42, (1, .87, .68)); area((1.3, -.9, 1.5), (0, 0, 1.5), 2.2, .9, (.62, .74, 1)); area((.9, .75, 2.1), (0, 0, 1.6), 9, .3, (1, .80, .55))
    if q['bg'] == 'fire': area((1.1, .5, 1.3), (0, 0, 1.5), 22, .4, (1, .36, .08))
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 92; t = Vector((0, 0, 1.515 if not q.get('f') else 1.465)); t = t - Vector((0, 0, .055)) if q.get('big') else t; cam.location = t + Vector((0, -2.45 if q.get('big') else -2.0, .02)); cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    if q.get('close'): bpy.context.view_layer.update(); e = [piv.matrix_world @ v for v in q['eyes']]; t = (e[0] + e[1]) / 2 - Vector((0, 0, .045)); cam.data.lens = 150; cam.location = t + Vector((0, -2.1, .02)); cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 48; s.eevee.use_raytracing = True; s.render.resolution_x, s.render.resolution_y = (1200, 1600) if q.get('big') else (900, 1125); s.render.image_settings.file_format = 'PNG'; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.render.filepath = f'{out}/{name}.png'; bpy.ops.render.render(write_still=True); print('@@', name, flush=True)
    if q.get('close'):
        import json; from bpy_extras.object_utils import world_to_camera_view as see; bpy.context.view_layer.update(); json.dump([[round(c, 5) for c in see(s, cam, piv.matrix_world @ v + Vector((0, -.012, 0)))[:2]] for v in q['eyes']], open(f'{out}/{name}.json', 'w'))
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(a[0], exist_ok=True)
    for n in a[1:] or P: sit(n, a[0])
