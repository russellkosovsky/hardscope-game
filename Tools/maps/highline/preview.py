"""Blender: a quick picture of models made by structures.py, before Unity sees them.
   Blender -b --factory-startup --disable-autoexec -P Tools/maps/highline/preview.py -- out.png <turn degrees> <height degrees> Name [Name ...]"""
import os
import bpy,sys,math,random
from mathutils import Vector
A=sys.argv[sys.argv.index('--')+1:]; out=A[0]; az=float(A[1]); el=float(A[2]); names=A[3:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; x=0; COL=dict(HiVisOrange=(.85,.18,.02),HiVisYellow=(.55,.75,.04),HiVisTape=(.7,.72,.72),WeldCurtain=(.75,.22,.03),Paint_Blue=(.05,.14,.34),BoardGrey=(.62,.61,.57),Floor=(.45,.33,.2),Dark=(.02,.02,.02),PaintYellow=(.8,.45,.05),PaintYellowBeam=(.85,.55,.10),PaintYellowWorn=(.7,.42,.06),PaintRed=(.45,.05,.03),PaintBlueGrey=(.10,.14,.18),Galvanised=(.45,.47,.48),SteelBare=(.12,.11,.10),PlanksGrey=(.25,.20,.15),ConcreteCast=(.4,.4,.38),BlockPlain=(.42,.42,.40),BagWhite=(.75,.75,.72),BagBlue=(.05,.12,.4),TarpBlue=(.03,.12,.38),Rubber=(.02,.02,.02),LampRed=(1,.02,.01),RebarRust=(.2,.08,.04),PaintGreen=(.08,.25,.14),PaintOrangeRack=(.6,.2,.03),Hazard=(.8,.5,.02))
lo=Vector((1e9,)*3); hi=-lo
for n in names:
    bpy.ops.import_scene.fbx(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','..','Assets/Game/Maps/Highline/Models',f'SM_{n}.fbx')); obs=[o for o in bpy.context.selected_objects if o.type=='MESH']
    for o in obs:
        if o.name.endswith('LOD1') or 'LOD1' in o.name: bpy.data.objects.remove(o); continue
        bpy.context.view_layer.update(); bb=[o.matrix_world@Vector(c) for c in o.bound_box]; w=max(b.x for b in bb)-min(b.x for b in bb); o.location.x+=x-min(b.x for b in bb); x+=w+.6; bpy.context.view_layer.update()
        for b in [o.matrix_world@Vector(c) for c in o.bound_box]: lo=Vector(map(min,lo,b)); hi=Vector(map(max,hi,b))
for m in bpy.data.materials:
    m.use_nodes=True; b=m.node_tree.nodes.get('Principled BSDF'); c=COL.get(m.name.split('.')[0],(.5,.5,.5)); 
    if b: b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.6; b.inputs['Metallic'].default_value=0
for m in bpy.data.materials:
    if m.name.startswith('Papers'): n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','..','Assets/Game/Maps/Highline/Textures/T_Papers_BC.jpg'))); m.node_tree.links.new(n.outputs[0],m.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,lo.z-.001)); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.5,.6,.8,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
bpy.ops.object.light_add(type='SUN',rotation=(math.radians(50),0,math.radians(35))); bpy.context.object.data.energy=3
c=(lo+hi)/2; r=(hi-lo).length/2; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; d=Vector((math.sin(math.radians(az))*math.cos(math.radians(el)),-math.cos(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)))); cam.location=c+d*r*3.0; cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.lens=60; cam.data.clip_end=2000
sc.render.engine='CYCLES'; sc.cycles.samples=16; sc.cycles.use_denoising=True; sc.render.resolution_x=1600; sc.render.resolution_y=800; sc.render.filepath=out; sc.view_settings.view_transform='Standard'
try:
    p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='METAL'; p.get_devices(); [setattr(q,'use',True) for q in p.devices]; sc.cycles.device='GPU'
except Exception as e: print('@@ cpu',e)
bpy.ops.render.render(write_still=True); print('@@ done',out)
