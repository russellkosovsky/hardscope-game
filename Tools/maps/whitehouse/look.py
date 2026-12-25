"""Blender: pictures of kits as they are on disk, with the map's surfaces, without Unity.  blender -b ... -P look.py -- <outdir> Name ... (one jpg each; camera at three quarters)"""
import bpy, json, math, os, sys, glob
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); HOME = os.path.abspath(HERE + '/../../../Assets/Game/Maps/WhiteHouse') + '/'; a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]; os.makedirs(out, exist_ok=True)
PAL = {m['name']: m for f in ('palette.json', 'pictures.json') if os.path.exists(HERE + '/' + f) for m in json.load(open(HERE + '/' + f))['materials']}
lin = lambda c: c / 12.92 if c < .04045 else ((c + .055) / 1.055) ** 2.4
def image(p, data): i = bpy.data.images.load(p, check_existing=True); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i
def material(m, name):
    m.use_nodes = True; m.use_backface_culling = not PAL.get(name, {}).get('twoSided'); t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); d = f'{HOME}Surfaces/{name}/'; d = d if os.path.isdir(d) else f'{HOME}../../Environment/Surfaces/{name}/'
    def tex(p, data, scale=1):
        n = t.nodes.new('ShaderNodeTexImage'); n.image = image(p, data); u = t.nodes.new('ShaderNodeUVMap'); u.uv_map = 'UVMap'; k = t.nodes.new('ShaderNodeMapping'); k.inputs['Scale'].default_value = (scale, scale, scale); t.links.new(u.outputs[0], k.inputs[0]); t.links.new(k.outputs[0], n.inputs[0]); return n
    if not os.path.isdir(d) and name not in PAL:                                                              # a material of another prop (kits cut from whole furniture)
        for q in glob.glob(f'{HOME}Props/{name.split("_")[0].split(".")[0]}/prop.json'):
            i = next((x for x in json.load(open(q))['materials'] if x['name'] == 'M_' + name.replace('.', '_')), None)
            if i: b.inputs['Roughness'].default_value = .5; i.get('bc') and t.links.new(tex(os.path.dirname(q) + '/' + i['bc'], False).outputs[0], b.inputs['Base Color']); return
    if os.path.isdir(d):
        s = 1 / json.load(open(d + 'surface.json'))['metres']; t.links.new(tex(f'{d}T_{name}_BC.jpg', False, s).outputs[0], b.inputs['Base Color']); mas = tex(f'{d}T_{name}_MAS.png', True, s); sp = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(mas.outputs[0], sp.inputs[0]); t.links.new(sp.outputs[0], b.inputs['Metallic']); inv = t.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; t.links.new(mas.outputs[1], inv.inputs[1]); t.links.new(inv.outputs[0], b.inputs['Roughness']); nm = t.nodes.new('ShaderNodeNormalMap'); t.links.new(tex(f'{d}T_{name}_N.png', True, s).outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], b.inputs['Normal'])
    elif name in PAL:
        p = PAL[name]; c = p.get('color', [1, 1, 1, 1]); b.inputs['Base Color'].default_value = [*map(lin, c[:3]), 1]; b.inputs['Roughness'].default_value = 1 - p.get('smooth', .4); b.inputs['Metallic'].default_value = p.get('metal', 0); al = p.get('alpha', 'OPAQUE')
        if al == 'BLEND': b.inputs['Alpha'].default_value = c[3]; m.surface_render_method = 'BLENDED'
        if p.get('tex'): i = tex(HOME + 'Textures/' + p['tex'], False, p.get('scale', 1)); t.links.new(i.outputs[0], b.inputs['Base Color']); (al != 'OPAQUE') and t.links.new(i.outputs[1], b.inputs['Alpha'])
        if p.get('emission'): e = p['emission']; k = max(e); b.inputs['Emission Color'].default_value = [x / k for x in e] + [1]; b.inputs['Emission Strength'].default_value = min(k, 6)
        if p.get('mask'): t.links.new(tex(HOME + 'Textures/' + p['mask'], False).outputs[0], b.inputs['Emission Color'])
    else: b.inputs['Base Color'].default_value = (1, 0, 1, 1)
for spec in a[1:]:
    n, _, view = spec.partition('@'); d = f'{HOME}Props/{n}'; J = json.load(open(d + '/kit.json')); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{d}/SM_{n}.fbx'); pos = {}
    for p in J['parts']:
        e = p.get('euler', (0, 0, 0)); rot = lambda i, x: Matrix.Rotation(math.radians(e[i]), 4, x); A = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1))); M = pos.get(p['parent'], Matrix.Identity(4)) @ Matrix.Translation((-p['pos'][0], -p['pos'][2], p['pos'][1])) @ A.inverted() @ rot(1, 'Y') @ rot(0, 'X') @ rot(2, 'Z') @ A; pos[p['name']] = M
        if p['mesh']: o = bpy.data.objects[p['mesh']]; o.matrix_world = M @ o.matrix_world
    ms = [o for o in bpy.data.objects if o.type == 'MESH']; [bpy.data.objects.remove(o) for o in ms if o.name[-5:] in ('_LOD1', '_LOD2')]; ms = [o for o in bpy.data.objects if o.type == 'MESH']; names = {'M_' + m.replace('.', '_'): m for m in J['mats']}
    for m in bpy.data.materials: material(m, names.get(m.name.split('.0')[0], m.name))
    bpy.context.view_layer.update(); P = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]; lo = Vector(map(min, zip(*P))); hi = Vector(map(max, zip(*P))); c = (lo + hi) / 2; r = (hi - lo).length / 2; s = bpy.context.scene; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam
    dv = Vector(dict(front=(0, -1, .05), back=(.5, 1, .3), top=(.2, -.6, 1), near=(.35, -1, .25)).get(view, (.5, -1, .38))).normalized(); cam.data.lens = 70; cam.location = c + dv * r * (2.6 if view == 'near' else 4.1); cam.rotation_euler = (-dv).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_start = r * .01; cam.data.clip_end = 1000
    for e, dd, col in ((3.4, (-.6, -.7, 1), (1, .93, .84)), (1.3, (1, -.5, .3), (.75, .85, 1)), (1.0, (.2, 1, .5), (1, 1, 1))): l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.data.color = col; l.data.angle = .1; l.rotation_euler = Vector(dd).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(l)
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; g = w.node_tree.nodes.new('ShaderNodeTexGradient'); tc = w.node_tree.nodes.new('ShaderNodeTexCoord'); mp = w.node_tree.nodes.new('ShaderNodeMapping'); mp.inputs['Rotation'].default_value = (0, math.radians(90), 0); cr = w.node_tree.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].color = (.75, .78, .85, 1); cr.color_ramp.elements[1].color = (.10, .09, .08, 1); e = cr.color_ramp.elements.new(.5); e.color = (.28, .28, .29, 1)
    L = w.node_tree.links; L.new(tc.outputs['Generated'], mp.inputs[0]); L.new(mp.outputs[0], g.inputs[0]); L.new(g.outputs[0], cr.inputs[0]); L.new(cr.outputs[0], b.inputs[0]); b.inputs[1].default_value = .8
    s.render.engine = 'BLENDER_EEVEE'; s.eevee.taa_render_samples = 24; s.render.resolution_x = s.render.resolution_y = 520; s.render.image_settings.file_format = 'JPEG'; s.render.filepath = f'{out}/{n}{"_" + view if view else ""}.jpg'; s.view_settings.view_transform = 'AgX'; bpy.ops.render.render(write_still=True)
