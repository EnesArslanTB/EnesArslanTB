# strips of views of downloaded models: turn.py id ...  -> free/prev/t_<id>.jpg (side, front quarter, back quarter, head)
import bpy, sys, os, math, mathutils
from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/free/'; W,H=440,330
REST='rest' in sys.argv
for k in [a for a in sys.argv[1:] if a!='rest']:
    f=S+f'src/w/{k}/m.glb'
    if not os.path.exists(f): continue
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f); s=bpy.context.scene
    for o in [o for o in s.objects if o.name.startswith('Icosphere')]: bpy.data.objects.remove(o)
    if REST:
        for a in bpy.data.armatures: a.pose_position='REST'
    gm=bpy.data.materials.new('gm'); gm.use_nodes=True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.23,.22,.21,1); gm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.7
    if not any(i.size[0]>1 for i in bpy.data.images):
        for o in s.objects:
            if o.type=='MESH':
                for i in range(len(o.material_slots)): o.material_slots[i].material=gm
                if not o.material_slots: o.data.materials.append(gm)
    s.frame_set(1); dg=bpy.context.evaluated_depsgraph_get(); ms=[o for o in s.objects if o.type=='MESH' and len(o.data.vertices)>8]; pts=[]
    for o in ms:
        e=o.evaluated_get(dg); me=e.to_mesh(); n=max(1,len(me.vertices)//3000); pts+=[o.matrix_world@v.co for v in list(me.vertices)[::n]]; e.to_mesh_clear()
    lo=[min(p[i] for p in pts) for i in range(3)]; hi=[max(p[i] for p in pts) for i in range(3)]; c=mathutils.Vector([(lo[i]+hi[i])/2 for i in range(3)]); R=max(hi[i]-lo[i] for i in range(3)); arm=[o for o in s.objects if o.type=='ARMATURE']; print('##',k,'size',[round(hi[i]-lo[i],3) for i in range(3)],'meshes',len(ms),'bones',[len(a.data.bones) for a in arm],'acts',[(a.name[:24],int(a.frame_range[1]-a.frame_range[0])) for a in bpy.data.actions][:12])
    for o in ms[:12]: o.data.calc_loop_triangles(); print('    ',o.name[:30],'v',len(o.data.vertices),'t',len(o.data.loop_triangles),'groups',len(o.vertex_groups),'mats',[m.name[:22] for m in o.data.materials if m])
    print('     images',[(i.name[:26],i.size[0]) for i in bpy.data.images][:14])
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.8,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
    l=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); l.data.energy=3.2; l.rotation_euler=(.7,.3,.5); s.collection.objects.link(l); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=60; s.render.engine='CYCLES'; s.cycles.samples=8; s.cycles.use_denoising=True; s.cycles.max_bounces=2; s.cycles.transparent_max_bounces=6; s.render.resolution_x=W; s.render.resolution_y=H; s.view_settings.view_transform='Standard'; s.render.threads_mode='FIXED'; s.render.threads=2; cam.data.clip_end=R*30; cam.data.clip_start=R*.01; sh=Image.new('RGB',(W*4,H)); lng=0 if hi[0]-lo[0]>hi[1]-lo[1] else 1
    for i,(az,el,z) in enumerate(((0,6,1.55),(50,14,1.5),(130,18,1.5),(230,14,1.5))):
        az+=0 if lng==1 else 90; d=mathutils.Vector((math.cos(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)))); cam.location=c+d*R*z; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); s.render.filepath=S+f'prev/_{k}.png'; s.render.image_settings.file_format='PNG'; bpy.ops.render.render(write_still=True); sh.paste(Image.open(S+f'prev/_{k}.png').convert('RGB'),(i*W,0))
    os.remove(S+f'prev/_{k}.png'); sh.save(S+f'prev/t_{k}.jpg',quality=88)
