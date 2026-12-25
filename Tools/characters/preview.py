"""Blender: pose sheets. Skins a body with clip frames and renders them in a row, one row per clip.
  Blender -b --factory-startup --disable-autoexec -P preview.py -- <spec.json>
spec: {out, body: raw npz, view: side|front|q, cols, cell: px, rows: [{clip: npz, frames: [..] | n: count, label}], floor: true}"""
import bpy, sys, os, json, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig import *
from mathutils import Matrix, Vector
spec = json.load(open(sys.argv[sys.argv.index('--') + 1]))
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE'
U2B = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)
body = np.load(spec['body'], allow_pickle=True); sk = Skeleton(body['j']); V, W, T = body['v'], body['w'], body['tri']; ti = np.argsort(-W, 1)[:, :4]; tw = np.take_along_axis(W, ti, 1); tw /= tw.sum(1, keepdims=True)
tex = spec.get('tex', {})
mats = []
for n in body['mats']:
    m = bpy.data.materials.new(str(n)); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.75; b.inputs['Base Color'].default_value = (0.32, 0.34, 0.33, 1)
    p = tex.get(str(n))
    if p: t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(p); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    mats.append(m)
def skin(P, R):
    out = np.zeros_like(V)
    for k in range(4): i = ti[:, k]; out += tw[:, k:k+1] * (P[i] + qrot(R[i], V - sk.p[i]))
    return out
def add(v, name):
    me = bpy.data.meshes.new(name); me.from_pydata((v @ U2B.T).tolist(), [], T.tolist()); me.polygons.foreach_set('use_smooth', [True] * len(T)); me.polygons.foreach_set('material_index', body['mat'].astype(np.int32))
    for m in mats: me.materials.append(m)
    uv = me.uv_layers.new(); uv.data.foreach_set('uv', body['luv'].reshape(-1)); me.update(); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); return o
rows, cols, cell = spec['rows'], spec.get('cols', 8), spec.get('cell', 220); gap, high = spec.get('gap', 1.25), spec.get('high', 2.15); view = spec.get('view', 'side'); aspect = high / gap
yaw = {'side': 90, 'front': 0, 'q': 40, 'back': 180, 'left': -90}[view]
grey = bpy.data.materials.new('floor'); grey.use_nodes = True; grey.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.12, 0.12, 0.12, 1)
stick = bpy.data.materials.new('gun'); stick.use_nodes = True; stick.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.5, 0.05, 0.03, 1)
for r, row in enumerate(rows):
    c = np.load(row['clip']); rot, hips = c['rot'], c['hips']; F = len(rot); n = row.get('n', cols); fr = row.get('frames') or [int(round(i * (F if row.get('loop', True) else F - 1) / n)) for i in range(n)]
    for k, f in enumerate(fr[:cols]):
        P, R = sk.fk(rot[f % F], hips[f % F]); y = qy(yaw + row.get('yaw', 0)); v = qrot(y, skin(P, R)) + [k * gap, -r * high, 0]; add(v, f'{r}_{k}')
    me = bpy.data.meshes.new('fl'); w = cols * gap; me.from_pydata([(U2B @ np.array(q)).tolist() for q in [(-gap/2, -r*high, -1), (w-gap/2, -r*high, -1), (w-gap/2, -r*high, 1), (-gap/2, -r*high, 1)]], [], [(0, 1, 2, 3)]); me.materials.append(grey); o = bpy.data.objects.new('fl', me); sc.collection.objects.link(o)
W_ = cols * gap; H_ = len(rows) * high
cd = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cd); sc.collection.objects.link(co); sc.camera = co; cd.type = 'ORTHO'; cd.ortho_scale = max(W_, H_); cd.clip_end = 200
ctr = np.array([W_/2 - gap/2, -(len(rows)-1)*high/2 + high*0.44, 0]); eye = ctr + np.array([0, 20*math.sin(math.radians(4)), 20*math.cos(math.radians(4))])
cb, eb = Vector(U2B @ ctr), Vector(U2B @ eye); co.location = eb; co.rotation_euler = (cb - eb).to_track_quat('-Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.35, 0.37, 0.4, 1)
for e, rz in ((3.0, 150), (1.2, -60)):
    l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.use_shadow = False; o = bpy.data.objects.new('s', l); sc.collection.objects.link(o); o.rotation_euler = (math.radians(48), 0, math.radians(rz))
sc.render.resolution_x = int(cols * cell); sc.render.resolution_y = int(len(rows) * cell * aspect); sc.render.filepath = spec['out']; sc.view_settings.view_transform = 'Standard'; bpy.ops.render.render(write_still=True); print('PREVIEW', spec['out'])
