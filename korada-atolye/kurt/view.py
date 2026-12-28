# pictures of a mesh file (npz with P,F and perhaps C vertex colours): view.py in.npz out.jpg "az,el,zoom[,x,y,z]" ... ; az 0 = from the left side of the animal (+X), 90 = from the front
import sys, numpy as np, math; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from PIL import Image; import os
z=np.load(sys.argv[1]); reset(); sc=bpy.context.scene; W,H=700,520
def add(P,F,C=None,n='m'):
    me=bpy.data.meshes.new(n); me.from_pydata([(p[0],-p[2],p[1]) for p in P],[],[tuple(map(int,f)) for f in F]); o=bpy.data.objects.new(n,me); sc.collection.objects.link(o); me.polygons.foreach_set('use_smooth',np.ones(len(F),bool)); m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.65; b.inputs['Base Color'].default_value=(.23,.22,.21,1)
    if C is not None:
        a=me.color_attributes.new('c','FLOAT_COLOR','POINT'); q=np.ones((len(P),4),np.float32); q[:,:3]=C; a.data.foreach_set('color',q.ravel()); t=m.node_tree.nodes.new('ShaderNodeVertexColor'); t.layer_name='c'; m.node_tree.links.new(t.outputs[0],b.inputs['Base Color'])
    me.materials.append(m); return o
P=z['P']; flat='flat' in sys.argv; o=add(P,z['F'],z['C'] if 'C' in z.files else None)
if flat: o.data.polygons.foreach_set('use_smooth',np.zeros(len(z['F']),bool))
lo,hi=P.min(0),P.max(0); R=np.linalg.norm(hi-lo)/2; V=[v for v in sys.argv[3:] if v!='flat']; n=min(3,len(V)); sh=Image.new('RGB',(W*n,H*((len(V)+n-1)//n)))
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.8,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
l=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); l.data.energy=3; l.rotation_euler=(.75,.35,.5); sc.collection.objects.link(l); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=60; sc.render.engine='CYCLES'; sc.cycles.samples=10; sc.cycles.use_denoising=True; sc.cycles.max_bounces=2; sc.render.resolution_x=W; sc.render.resolution_y=H; sc.view_settings.view_transform='Standard'; sc.render.threads_mode='FIXED'; sc.render.threads=2; cam.data.clip_start=.01
for i,v in enumerate(V):
    q=[float(x) for x in v.split(',')]; a,e,zm=q[:3]; c=np.array(q[3:6]) if len(q)>3 else (lo+hi)/2; c=Vector((c[0],-c[2],c[1])); d=Vector((math.cos(math.radians(a))*math.cos(math.radians(e)),-math.sin(math.radians(a))*math.cos(math.radians(e)),math.sin(math.radians(e)))); cam.location=c+d*R*4.3/zm; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); t=sys.argv[2]+'_.png'; sc.render.filepath=t; bpy.ops.render.render(write_still=True); sh.paste(Image.open(t).convert('RGB'),((i%n)*W,(i//n)*H)); os.remove(t)
sh.save(sys.argv[2],quality=88)
