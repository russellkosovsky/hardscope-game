"""Blender: how open every spot of a finished body is, baked into its atlas (cloth under straps, armpits, inside of the legs): <out>/<name>_ao.png, half the size of the colour map. kit.py reads it.
  Blender -b --factory-startup --disable-autoexec -P shade.py -- <folder with .hsb> <out> name:width:height ..."""
import bpy, sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hsb
src, out, *names = sys.argv[sys.argv.index('--') + 1:]
for item in names:
    name, w, h = item.split(':'); w, h = int(w), int(h); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 96; sc.cycles.device = 'CPU'
    a = hsb.read(f'{src}/{name}.hsb')[1]; P, U, N, t = a['lod0.pos'], a['lod0.uv'], a['lod0.nrm'], a['lod0.idx'].reshape(-1, 3)[:, ::-1]; me = bpy.data.meshes.new(name); me.from_pydata([(-x, -z, y) for x, y, z in P], [], t.tolist()); uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', U[t.reshape(-1)].reshape(-1)); me.polygons.foreach_set('use_smooth', [True] * len(t)); me.normals_split_custom_set_from_vertices([(-x, -z, y) for x, y, z in N]); me.update()
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); im = bpy.data.images.new('ao', w, h, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; mat = bpy.data.materials.new('m'); mat.use_nodes = True; nt = mat.node_tree; n = nt.nodes.new('ShaderNodeTexImage'); n.image = im; nt.nodes.active = n; me.materials.append(mat)
    sc.world = bpy.data.worlds.new('w'); sc.world.light_settings.distance = 0.22; bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.bake(type='AO', margin=6)
    p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(p); p = p.reshape(h, w, 4)[::-1, :, 0]; os.makedirs(out, exist_ok=True); np.save(f'{out}/{name}_ao.npy', (np.clip(p, 0, 1) * 255 + .5).astype(np.uint8)); print('AO', name, p.min(), p.mean(), p.max())
