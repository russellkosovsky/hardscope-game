"""The big canvas tents: 6 x 12 m, ridge 3.25 m. Cloth is simulated over the frame so it sags between the poles, then thinned out.
  Blender -b --factory-startup -P tent.py -- out_dir     -> Tent.fbx (Tent_Roof, Tent_Walls, Tent_Frame, Tent_Ropes), Tent_Torn.fbx, CamoNet_A/B.fbx
UVs are metres along the cloth. Vertex colour R = clean (0 = dirty), A = occlusion. Blender Y = the ridge = Unity Z."""
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector, noise
out = sys.argv[sys.argv.index('--') + 1]; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene
W, L, EAVE, RIDGE = 3.0, 6.0, 1.95, 3.25; FR = [-6, -3.6, -1.2, 1.2, 3.6, 6]
def mat(n): return bpy.data.materials.get(n) or bpy.data.materials.new(n)
def obj(name, me): o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o
def sheet(name, nu, nv, fn, m):
    """fn(u, v) -> (position, uv in metres)"""
    v, uv, f = [], [], []
    for j in range(nv + 1):
        for i in range(nu + 1): p, t = fn(i / nu, j / nv); v.append(p); uv.append(t)
    for j in range(nv):
        for i in range(nu): a = j * (nu + 1) + i; f.append((a, a + 1, a + nu + 2, a + nu + 1))
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); l = me.uv_layers.new(name='UVMap')
    for lp in me.loops: l.data[lp.index].uv = uv[lp.vertex_index]
    me.materials.append(m); return obj(name, me)
def cloth(o, pin, frames, slack=.02, bend=.6, wind=0, stiff=18):
    g = o.vertex_groups.new(name='pin'); [g.add([v.index], pin(v.co), 'REPLACE') for v in o.data.vertices if pin(v.co) > 0]
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; md = o.modifiers.new('c', 'CLOTH'); c = md.settings; c.quality = 6; c.mass = .45; c.tension_stiffness = c.compression_stiffness = stiff; c.shear_stiffness = 8; c.bending_stiffness = bend; c.vertex_group_mass = 'pin'; c.shrink_min = -slack; md.collision_settings.use_collision = False
    if wind: bpy.ops.object.effector_add(type='WIND', location=(0, 0, -3)); w = bpy.context.object; w.field.strength = wind; w.field.noise = 2; bpy.context.view_layer.objects.active = o
    for fr in range(1, frames + 1): S.frame_set(fr)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='c')
    for e in [x for x in bpy.data.objects if x.field and x.field.type == 'WIND']: bpy.data.objects.remove(e)
    S.frame_set(1)
def finish(o, target, dirt):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > target: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = target / n; bpy.ops.object.modifier_apply(modifier='d')
    o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); c = o.data.color_attributes.new('Col', 'BYTE_COLOR', 'POINT')
    for v in o.data.vertices: r, a = dirt(v.co); c.data[v.index].color = (r, 1, 1, a)
near = lambda y: min(abs(y - f) for f in FR)
canvas = mat('M_TentTan')
# roof: one piece over the ridge, down to a 25 cm valance past the eaves
half = math.hypot(W, RIDGE - EAVE); slope = Vector((W, 0, EAVE - RIDGE)).normalized(); tot = half + .30
def roof(u, v):
    s = (u * 2 - 1) * tot; a = abs(s); y = (v * 2 - 1) * (L + .22); x = math.copysign(1, s) * (min(a, half) * slope.x + max(0, a - half) * .25); z = RIDGE + min(a, half) * slope.z - max(0, a - half) * .97; return ((x, y, z + .035), (s, y))
o = sheet('Tent_Roof', 88, 150, roof, canvas); onframe = lambda p: 1 if abs(p.x) < .05 or (near(p.y) < .05 and abs(p.x) < W + .05) else .55 if abs(abs(p.x) - W) < .06 else 0
cloth(o, onframe, 26, .018); finish(o, 9000, lambda p: (min(1, .55 + .3 * abs(p.x) / W + .4 * noise.noise(Vector((p.x, p.y * .6, 0)))), 1)); roof_o = o
# walls: side curtains, some rolled up, and the two ends with their door flaps tied back
walls = []
for s in (-1, 1):
    o = sheet('w', 150, 24, lambda u, v: ((s * (W - .02 + .10 * (1 - v)), (u * 2 - 1) * L, v * (EAVE + .02)), (u * 2 * L, v * EAVE)), canvas); cloth(o, lambda p: 1 if p.z > EAVE - .03 or near(p.y) < .05 and p.z > .9 else .5 if p.z < .05 else 0, 26, .03, .4, 14); walls.append(o)
DW, DH = 1.25, 2.2  # half width and height of the door
for e in (-1, 1):
    for s in (-1, 1):
        def end(u, v): x = DW + u * (W - DW); top = RIDGE + (EAVE - RIDGE) * x / W; return ((s * x, e * (L - .02), v * top), (x + 7 * e, v * top))
        o = sheet('w', 26, 40, end, canvas); cloth(o, lambda p: 1 if p.z > RIDGE + (EAVE - RIDGE) * abs(p.x) / W - .05 or abs(p.x) > W - .05 or abs(p.x) < DW + .04 else .4 if p.z < .05 else 0, 22, .025, .4, 10 * s); walls.append(o)
        # flap gathered against the jamb
        def flap(u, v): a = u * 9.5; k = .5 + .5 * abs(v - .5) * 2; r = .13 * k; return ((s * (DW + .02 + (u - .5) * .30 * k), e * (L + .05 + r * math.sin(a * 2.2)), v * DH), (u * 1.2, v * DH))
        walls.append(sheet('w', 34, 14, flap, canvas))
    o = sheet('w', 30, 12, lambda u, v: (((u * 2 - 1) * DW, e * (L - .02), DH + v * (RIDGE + (EAVE - RIDGE) * abs(u * 2 - 1) * DW / W - DH)), (u * 2.5, v * .9)), canvas); cloth(o, lambda p: 1 if p.z > DH + .02 else 0, 14, .02, .4, 4); walls.append(o)
    r = sheet('w', 24, 12, lambda u, v: (((u * 2 - 1) * DW, e * (L + .10 + .09 * math.cos(v * 2 * math.pi)), DH + .02 + .09 * math.sin(v * 2 * math.pi) + .02 * math.sin(u * 20)), (u * 2.5, v * .55)), canvas); walls.append(r)
bpy.ops.object.select_all(action='DESELECT')
for o in walls: o.select_set(True)
bpy.context.view_layer.objects.active = walls[0]; bpy.ops.object.join(); wl = bpy.context.view_layer.objects.active; wl.name = 'Tent_Walls'; finish(wl, 11000, lambda p: (min(1, max(0, .15 + p.z * .6 + .5 * noise.noise(Vector((p.x, p.y, p.z * 2))))), .6 + .4 * min(1, p.z / .5)))
# frame, ridge, eave rails
def tubes(name, runs, r, m, sides=7):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = r; cu.bevel_resolution = 1
    for pts in runs:
        sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
        for k, p in enumerate(pts): sp.points[k].co = (*p, 1)
    o = obj(name, cu); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target='MESH'); o = bpy.context.view_layer.objects.active; uv = o.data.uv_layers[0] if o.data.uv_layers else o.data.uv_layers.new(); uv.name = 'UVMap'
    for lp in o.data.loops: c = o.data.vertices[lp.vertex_index].co; uv.data[lp.index].uv = (c.x + c.y, c.z)
    o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); return o
runs = []
for y in FR: runs += [[(-W + .04, y, 0), (-W + .04, y, EAVE - .02), (0, y, RIDGE - .03), (W - .04, y, EAVE - .02), (W - .04, y, 0)], [(-.9, y, RIDGE - .42), (.9, y, RIDGE - .42)]]
runs += [[(x, -L, z), (x, L, z)] for x, z in ((0, RIDGE - .03), (-W + .04, EAVE - .02), (W - .04, EAVE - .02))]
runs += [[(s * DW, e * (L - .06), 0), (s * DW, e * (L - .06), RIDGE + (EAVE - RIDGE) * DW / W)] for s in (-1, 1) for e in (-1, 1)]; fr = tubes('Tent_Frame', runs, .024, mat('M_MetalGreen'))
ropes, pegs = [], []
for s in (1,):  # Unity -X; the other side always faces a lane, where ropes would hang in people's way
    for y in FR: a = Vector((s * (W + .05), y, EAVE - .02)); b = Vector((s * (W + 1.15), y * 1.03, .02)); ropes.append([a, (a + b) / 2 - Vector((0, 0, .05)), b]); pegs.append([b + Vector((s * .05, 0, .12)), b + Vector((-s * .06, 0, -.22))])
r1 = tubes('ropes', ropes, .007, mat('M_Rope')); r2 = tubes('pegs', pegs, .014, mat('M_MetalRusty')); bpy.ops.object.select_all(action='DESELECT'); r1.select_set(True); r2.select_set(True); bpy.context.view_layer.objects.active = r1; bpy.ops.object.join(); r1.name = 'Tent_Ropes'
def export(name, obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True); print('@@', name, o.name, sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 2) for x in o.dimensions])
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', bake_anim=False, colors_type='LINEAR')
export('Tent', [roof_o, wl, fr, r1])
# camouflage nets: garnished mesh hung between poles
for name, (a, b, h, seed) in {'CamoNet_A': (6.5, 5.0, 2.75, 1), 'CamoNet_B': (4.6, 3.6, 2.6, 2)}.items():
    R = random.Random(seed); poles = [(-a / 2, -b / 2, h), (a / 2, -b / 2, h - .25), (a / 2, b / 2, h), (-a / 2, b / 2, h - .15), (0, 0, h + .45)]
    n = sheet(name, 60, 48, lambda u, v: (((u - .5) * (a + 1.2), (v - .5) * (b + 1.2), h - .05 + .45 * max(0, 1 - max(abs(u - .5), abs(v - .5)) * 2)), ((u - .5) * (a + 1.2), (v - .5) * (b + 1.2))), mat('M_CamoNet'))
    cloth(n, lambda p: 1 if any((p.x - q[0]) ** 2 + (p.y - q[1]) ** 2 < .02 for q in poles) else 0, 30, .06, .05, 0, 12); finish(n, 2600, lambda p: (1, 1)); n.name = name
    q = tubes(name + '_Poles', [[(x + (.12 if x > 0 else -.12 if x < 0 else 0), y, 0), (x, y, z + .02)] for x, y, z in poles], .03, mat('M_MetalGreen')); g = tubes('g', [[(x, y, z), (x * 1.45, y * 1.5, 0)] for x, y, z in poles[:4]], .006, mat('M_Rope'))
    bpy.ops.object.select_all(action='DESELECT'); g.select_set(True); q.select_set(True); bpy.context.view_layer.objects.active = q; bpy.ops.object.join(); export(name, [n, q])
bpy.ops.wm.save_as_mainfile(filepath=out + '/tent.blend')
