# closer looks: look.py out.jpg id action|rest|- frame az,el,zoom[,focusx,focusy,focusz as parts of the box] ...
import bpy, sys, os, math, mathutils
from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/free/'; W,H=700,520; out,k,act,fr=sys.argv[1:5]; f=k if k.endswith('.glb') else S+f'src/w/{k}/m.glb'
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f); s=bpy.context.scene
for o in [o for o in s.objects if o.name.startswith('Icosphere')]: bpy.data.objects.remove(o)
arm=[o for o in s.objects if o.type=='ARMATURE']
if act=='rest':
    for a in arm: a.data.pose_position='REST'
elif act!='-':
    for a in arm:
        A=next(x for x in bpy.data.actions if act in x.name); a.animation_data_create(); 
        for t in list(a.animation_data.nla_tracks): a.animation_data.nla_tracks.remove(t)
        a.animation_data.action=A
        try: a.animation_data.action_slot=A.slots[0]
        except Exception as e: print('slot',e)
gm=bpy.data.materials.new('gm'); gm.use_nodes=True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.23,.22,.21,1); gm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.7
if not any(i.size[0]>1 for i in bpy.data.images) or 'grey' in sys.argv:
    for o in s.objects:
        if o.type=='MESH':
            if not o.material_slots: o.data.materials.append(gm)
            for i in range(len(o.material_slots)): o.material_slots[i].material=gm
s.frame_set(int(fr)); dg=bpy.context.evaluated_depsgraph_get(); ms=[o for o in s.objects if o.type=='MESH' and len(o.data.vertices)>8]; pts=[]
for o in ms: e=o.evaluated_get(dg); me=e.to_mesh(); pts+=[o.matrix_world@v.co for v in list(me.vertices)[::max(1,len(me.vertices)//3000)]]; e.to_mesh_clear()
lo=[min(p[i] for p in pts) for i in range(3)]; hi=[max(p[i] for p in pts) for i in range(3)]; R=math.dist(lo,hi)/2; print('box',lo,hi)
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.8,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
l=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); l.data.energy=3.2; l.rotation_euler=(.7,.3,.5); s.collection.objects.link(l); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=60; s.render.engine='CYCLES'; s.cycles.samples=12; s.cycles.use_denoising=True; s.cycles.max_bounces=2; s.cycles.transparent_max_bounces=8; s.render.resolution_x=W; s.render.resolution_y=H; s.view_settings.view_transform='Standard'; s.render.threads_mode='FIXED'; s.render.threads=2; cam.data.clip_end=R*60; cam.data.clip_start=R*.005
V=[v for v in sys.argv[5:] if v!='grey']; n=min(len(V),3); sh=Image.new('RGB',(W*n,H*((len(V)+n-1)//n)))
for i,v in enumerate(V):
    q=[float(x) for x in v.split(',')]; az,el,z=q[:3]; c=mathutils.Vector([lo[j]+(hi[j]-lo[j])*(q[3+j] if len(q)>3 else .5) for j in range(3)]); d=mathutils.Vector((math.cos(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)))); cam.location=c+d*R*4.3/z; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); s.render.filepath=out+'_.png'; s.render.image_settings.file_format='PNG'; bpy.ops.render.render(write_still=True); sh.paste(Image.open(out+'_.png').convert('RGB'),((i%n)*W,(i//n)*H))
os.remove(out+'_.png'); sh.save(out,quality=88)
