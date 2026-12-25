"""Sandbags for Outpost: simulates four filled burlap bags, bakes them to a small atlas, then stacks them into walls.
  Blender -b --factory-startup -P bags.py -- <burlap BC.jpg> <burlap N.png> <out dir>
Writes one .glb per piece. Turn each into a prop with:  prop.py <out>/Bags_X.glb Bags_X --surface Sand --collider box --tris 14000 --tex 2048"""
import bpy, math, os, random, sys
from mathutils import Matrix, Vector, noise
bc, nm, out = sys.argv[sys.argv.index('--') + 1:]; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
def link(o): S.collection.objects.link(o); return o
def active(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
L, W, N, M = 0.74, 0.42, 74, 42
def sim(k):
    """A flat sewn bag blown up with pressure, then pressed flat by the ones above and below."""
    rnd = random.Random(k); v, f = [], []
    for s in (1, -1):
        for j in range(M + 1):
            for i in range(N + 1):
                x, y = (i / N - .5) * L, (j / M - .5) * W; e = min(i, j, N - i, M - j) / 4; v.append((x, y, s * .008 * min(1, e) + rnd.uniform(-.0006, .0006)))
    o = (N + 1) * (M + 1)
    for s in (0, 1):
        for j in range(M):
            for i in range(N): a = s * o + j * (N + 1) + i; q = (a, a + 1, a + N + 2, a + N + 1); f.append(q if s == 0 else q[::-1])
    me = bpy.data.meshes.new('b'); me.from_pydata(v, [], f); ob = link(bpy.data.objects.new('b', me)); active(ob)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0012); bpy.ops.object.mode_set(mode='OBJECT')
    c = ob.modifiers.new('c', 'CLOTH').settings; c.quality = 8; c.mass = .25; c.tension_stiffness = c.compression_stiffness = 25; c.shear_stiffness = 12; c.bending_stiffness = .25; c.use_pressure = True; c.uniform_pressure_force = 9 + rnd.uniform(-1.5, 2); c.shrink_min = -.02; c.effector_weights.gravity = 0; ob.modifiers['c'].collision_settings.use_collision = False
    for fr in range(1, 46): S.frame_set(fr)
    active(ob); bpy.ops.object.modifier_apply(modifier='c')
    co = [x.co.copy() for x in ob.data.vertices]; T = .076 + rnd.uniform(-.004, .006)
    for x, p in zip(ob.data.vertices, co):  # settle: flat top and bottom, bulging sides, lumps of sand
        z = p.z; lump = noise.noise(Vector((p.x * 5 + k * 9, p.y * 5, k))) * .014; sgn = 1 if z >= 0 else -1; a = abs(z) / T; z2 = T * math.tanh(a) if a > 0 else 0; spread = 1 + .10 * max(0, a - .8)
        x.co = (p.x * spread + noise.noise(Vector((p.y * 4, k, 3))) * .02, p.y * spread + noise.noise(Vector((p.x * 3.3, k, 7))) * .028, sgn * z2 + lump * (1 if a > .4 else a * 2.5))
    for x in ob.data.vertices:  # sewn corners tuck in instead of pulling to points
        p = x.co; e = min(1, abs(2 * p.x / L)) ** 5 * min(1, abs(2 * p.y / W)) ** 2; p.x *= 1 - .16 * e; p.y *= 1 - .22 * e; p.z *= 1 + .5 * e
    ob.data.polygons.foreach_set('use_smooth', [True] * len(ob.data.polygons)); return ob
def low(hi, k):
    lo = hi.copy(); lo.data = hi.data.copy(); link(lo); active(lo); d = lo.modifiers.new('d', 'DECIMATE'); d.ratio = 330 / (len(lo.data.polygons) * 2); bpy.ops.object.modifier_apply(modifier='d')
    uv = lo.data.uv_layers.new(name='UVMap'); cx, cy = (k % 2) * .5, (k // 2) * .5  # each bag owns a quarter of the atlas: top above, bottom below
    for p in lo.data.polygons:
        up = p.normal.z >= 0
        for li in p.loop_indices: c = lo.data.vertices[lo.data.loops[li].vertex_index].co; uv.data[li].uv = (cx + .25 + c.x / .86 * .48, cy + (.375 if up else .125) + c.y / .52 * .235)
    lo.data.polygons.foreach_set('use_smooth', [True] * len(lo.data.polygons)); return lo
bags = []; size = 2048; img = {n: bpy.data.images.new(n, size, size, float_buffer=False) for n in ('bc', 'n', 'ao')}; img['n'].colorspace_settings.name = img['ao'].colorspace_settings.name = 'Non-Color'
S.render.engine = 'CYCLES'; S.cycles.device = 'CPU'; S.cycles.samples = 24; S.render.bake.margin = 6; S.render.bake.use_selected_to_active = True; S.render.bake.cage_extrusion = .02; S.render.bake.use_clear = False
def shader(k):
    m = bpy.data.materials.new(f'hi{k}'); m.use_nodes = True; t = m.node_tree; n = t.nodes; l = t.links; b = n['Principled BSDF']; co = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (3.2, 3.2, 3.2); mp.inputs['Rotation'].default_value = (0, 0, .06 * k); l.new(co.outputs['Object'], mp.inputs[0])
    a = n.new('ShaderNodeTexImage'); a.image = bpy.data.images.load(bc); a.projection = 'BOX'; a.projection_blend = .35; l.new(mp.outputs[0], a.inputs[0])
    hsv = n.new('ShaderNodeHueSaturation'); hsv.inputs['Saturation'].default_value = [.72, .6, .8, .66][k]; hsv.inputs['Value'].default_value = [.98, 1.16, .84, 1.06][k]; l.new(a.outputs[0], hsv.inputs['Color'])
    ns = n.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value = 7; ns.inputs['Detail'].default_value = 8; l.new(co.outputs['Object'], ns.inputs['Vector']); r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .42; r.color_ramp.elements[1].position = .68; l.new(ns.outputs[0], r.inputs[0])
    dust = n.new('ShaderNodeMix'); dust.data_type = 'RGBA'; dust.inputs[7].default_value = (.44, .33, .215, 1); l.new(hsv.outputs[0], dust.inputs[6]); g = n.new('ShaderNodeMath'); g.operation = 'MULTIPLY'; g.inputs[1].default_value = .65; l.new(r.outputs[0], g.inputs[0]); l.new(g.outputs[0], dust.inputs[0]); l.new(dust.outputs[2], b.inputs['Base Color'])
    bw = n.new('ShaderNodeBump'); bw.inputs['Strength'].default_value = .55; bw.inputs['Distance'].default_value = .0025; l.new(a.outputs[0], bw.inputs['Height']); l.new(bw.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = .95
    return m
lm = bpy.data.materials.new('M_Bags'); lm.use_nodes = True; tn = lm.node_tree.nodes.new('ShaderNodeTexImage')
for k in range(4):
    hi = sim(k); lo = low(hi, k); hi.data.materials.append(shader(k)); lo.data.materials.append(lm); bpy.ops.object.select_all(action='DESELECT'); hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
    for name, typ in (('bc', 'DIFFUSE'), ('n', 'NORMAL'), ('ao', 'AO')):
        tn.image = img[name]; lm.node_tree.nodes.active = tn
        if typ == 'DIFFUSE': bpy.ops.object.bake(type=typ, pass_filter={'COLOR'})
        else: bpy.ops.object.bake(type=typ)
    bags.append(lo); hi.hide_render = lo.hide_render = True; print('@@ bag', k, [round(x, 3) for x in lo.dimensions], len(lo.data.polygons))
import numpy as np
px = {n: np.array(img[n].pixels[:], np.float32).reshape(-1, 4) for n in ('bc', 'ao')}; px['bc'][:, :3] *= (.42 + .58 * px['ao'][:, :1]); img['bc'].pixels[:] = px['bc'].ravel(); img['bc'].update()
for n, i in img.items(): i.filepath_raw = f'{out}/T_{n}.png'; i.file_format = 'PNG'; i.save(); i.pack()
t = lm.node_tree; b = t.nodes['Principled BSDF']; t.nodes.remove(tn)
a = t.nodes.new('ShaderNodeTexImage'); a.image = img['bc']; t.links.new(a.outputs[0], b.inputs['Base Color']); x = t.nodes.new('ShaderNodeTexImage'); x.image = img['n']; q = t.nodes.new('ShaderNodeNormalMap'); t.links.new(x.outputs[0], q.inputs['Color']); t.links.new(q.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = .96
BL, BW, BH = .61, .34, .134
def stack(name, place):
    parts = []
    for (x, y, z, yaw, tilt, roll) in place:
        k = R.randrange(4); o = bags[k].copy(); o.data = bags[k].data.copy(); s = R.uniform(.93, 1.05); flip = R.random() < .5
        o.data.transform(Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Rotation(tilt, 4, 'Y') @ Matrix.Rotation(roll + (math.pi if flip else 0), 4, 'X') @ Matrix.Rotation(math.pi if R.random() < .5 else 0, 4, 'Z') @ Matrix.Diagonal((s, s, R.uniform(.95, 1.12), 1))); link(o); parts.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; d = o.dimensions
    bpy.ops.export_scene.gltf(filepath=f'{out}/{name}.glb', use_selection=True, export_apply=True, export_yup=True); print('@@', name, [round(v, 2) for v in d], len(o.data.polygons)); bpy.data.objects.remove(o, do_unlink=True)
def wall(length, courses, deep=2, ragged=.0, path=None):
    """Brick bond, two bags deep, leaning in as it rises; the top course is broken here and there."""
    p = []
    for c in range(courses):
        z = BH * (c + .5); d = deep if c < courses - 1 or deep == 1 else 1; inset = .012 * c
        head = c % 3 == 1 and deep == 2  # every third course lies across, tying the wall together
        step = BW * .97 if head else BL * .95; n = max(1, round(length / step)); off = 0 if c % 2 else step / 2
        for i in range(n + (1 if off else 0)):
            s = (i + .5) * step - off - length / 2 + (length - n * step) / 2; s = max(-length / 2 + step * .3, min(length / 2 - step * .3, s))
            if c == courses - 1 and R.random() < ragged: continue
            for y in ([0] if head or d == 1 else [-.165 + inset, .165 - inset]):
                j = lambda a: R.gauss(0, a); pos = (s + j(.012), y + j(.012)); yaw = j(.06) + (math.pi / 2 if head else 0)
                if path: (px, py, pa) = path(pos[0]); pos = (px - math.sin(pa) * pos[1], py + math.cos(pa) * pos[1]); yaw += pa
                p.append((*pos, z + .004 + j(.004), yaw, j(.045), j(.05)))
    return p
R = random.Random(5)
stack('Bags_Wall2', wall(2.0, 8, ragged=.15)); stack('Bags_Wall2B', wall(2.0, 8, ragged=.3)); stack('Bags_Wall35', wall(3.5, 8, ragged=.2)); stack('Bags_Low2', wall(2.0, 5, ragged=.25)); stack('Bags_Row2', wall(2.0, 2, 1, ragged=.1))
rad = 2.4; stack('Bags_Arc', wall(2.5, 8, ragged=.2, path=lambda s: (rad * math.sin(s / rad), rad * math.cos(s / rad) - rad, -s / rad)))
stack('Bags_Pile', [(R.gauss(0, .33), R.gauss(0, .26), .06 + .11 * (i // 5), R.uniform(0, 6.3), R.gauss(0, .12), R.gauss(0, .12)) for i in range(12)])
stack('Bags_One', [(0, 0, .062, 0, 0, 0)]); stack('Bags_Three', [(0, 0, .06, .2, 0, 0), (.1, .4, .06, -.3, .05, 0), (.08, .16, .17, .9, .1, .06)])
stack('Bags_Thin2', wall(2.0, 7, 1, ragged=.2)); stack('Bags_ThinLow2', wall(2.0, 3, 1, ragged=.2))
