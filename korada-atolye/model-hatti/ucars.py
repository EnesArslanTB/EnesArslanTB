# opens one vehicle with its own surfaces set up: load(name) -> list of mesh objects, scaled to metres, wheels on the ground, nose towards -Y (blender)
import bpy,sys,os,math,mathutils
S='/tmp/claude-0/s/501060920150/scratchpad/'; U=S+'src/ucar/'
def img(p,data=False):
    i=bpy.data.images.load(p,check_existing=True); i.colorspace_settings.name='Non-Color' if data else 'sRGB'; return i
def mat(name,a=None,r=None,m=None,n=None,ao=None,op=None,dx=False,rv=.7,mv=0.,av=(.5,.5,.5,1)):
    M=bpy.data.materials.new(name); M.use_nodes=True; t=M.node_tree; t.nodes.clear(); o=t.nodes.new('ShaderNodeOutputMaterial'); b=t.nodes.new('ShaderNodeBsdfPrincipled'); t.links.new(b.outputs[0],o.inputs[0]); L=t.links
    def tx(p,d): q=t.nodes.new('ShaderNodeTexImage'); q.image=img(p,d); return q
    if a: L.new(tx(a,False).outputs[0],b.inputs['Base Color'])
    else: b.inputs['Base Color'].default_value=av
    if r: L.new(tx(r,True).outputs[0],b.inputs['Roughness'])
    else: b.inputs['Roughness'].default_value=rv
    if m: L.new(tx(m,True).outputs[0],b.inputs['Metallic'])
    else: b.inputs['Metallic'].default_value=mv
    if n:
        nm=t.nodes.new('ShaderNodeNormalMap'); q=tx(n,True)
        if dx: s=t.nodes.new('ShaderNodeSeparateColor'); c=t.nodes.new('ShaderNodeCombineColor'); i=t.nodes.new('ShaderNodeInvert'); L.new(q.outputs[0],s.inputs[0]); L.new(s.outputs[0],c.inputs[0]); L.new(s.outputs[1],i.inputs[1]); L.new(i.outputs[0],c.inputs[1]); L.new(s.outputs[2],c.inputs[2]); L.new(c.outputs[0],nm.inputs[1])
        else: L.new(q.outputs[0],nm.inputs[1])
        L.new(nm.outputs[0],b.inputs['Normal'])
    if op: b.inputs['Alpha'].default_value=op
    M['maps']=dict(a=a or '',r=r or '',m=m or '',n=n or '',ao=ao or '',dx=dx,rv=rv,mv=mv,av=list(av)); return M
CAR={ # file, length in metres, turn so that the nose looks to -Y
 'burnt':dict(f=U+'burnt/source/Burnt-Car.fbx',L=4.75,rot=0), 'rusty':dict(f=U+'rusty/source/alfa.fbx',L=4.45,rot=90), 'old':dict(f=U+'old_model/model/model.dae',L=4.6,rot=0), 'wreck':dict(f=U+'wreck_model/d1ff357bd2354facb28e6cfbc7f3ee23.rar/oldcarwreck.FBX',L=4.55,rot=0),
 'kamyon':dict(f=S+'src/cars/d72/m.glb',L=5.6,rot=0), 'pikap':dict(f=S+'src/cars/d35/m.glb',L=4.5,rot=0), 'ambulans':dict(f=S+'src/cars/d47/m.glb',L=5.2,rot=0), 'asker':dict(f=S+'src/cars/d54/m.glb',L=6.2,rot=0) }
def setmats(n,ms):
    T=U+n+'/textures/'
    if n=='burnt': M=mat('b',T+'0.jpeg',n=T+'2.jpeg',rv=.82,mv=.15); [o.data.materials.__setitem__(0,M) for o in ms]
    elif n=='wreck': M=mat('w',T+'Material__35_Base_Color.png',T+'Material__35_Roughness.png',T+'Material__35_Metallic.png',T+'Material__35_Normal_DirectX.png',T+'Object001Ambient_Occlusion__MR_.png',dx=True); [o.data.materials.__setitem__(0,M) for o in ms]
    elif n=='old':
        D={k:mat(k,T+k+'_albedo.jpeg',T+k+'_roughness.jpeg',T+k+'_metallic.jpeg',T+k+'_normal.png',T+k+'_AO.jpeg') for k in('inox_vidro','acessorio','couro_motor','lataria')}
        for o in ms:
            for i,m in enumerate(o.data.materials): o.data.materials[i]=D[m.name.split('.')[0]]
    elif n=='rusty':
        D={'alfa1':mat('alfa1',T+'alfa.png',T+'alfa_rou.png',None,T+'alfa-normal.png'),'alfa2':mat('alfa2',T+'alfa2.png',None,T+'alfa2_metallic.png',T+'alfa2-normal.png'),'alfa3':mat('alfa3',T+'alfa3.png',T+'alfa3_rou.png',T+'alfa3-metallic.png',T+'alfa3_normal.png'),'windows':mat('windows',T+'windows.png',rv=.25)}
        for o in ms:
            for i,m in enumerate(o.data.materials): o.data.materials[i]=D[m.name.split('.')[0]]
def verts(o):
    import numpy as np
    a=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',a); return a.reshape(-1,3)
def box(ms):
    import numpy as np
    v=np.concatenate([verts(o) for o in ms]); return v.min(0).tolist(),v.max(0).tolist()
def load(n):
    bpy.ops.wm.read_factory_settings(use_empty=True); c=CAR[n]; e=c['f'].lower().rsplit('.',1)[1]
    if e=='fbx': bpy.ops.import_scene.fbx(filepath=c['f'])
    elif e=='dae': bpy.ops.wm.collada_import(filepath=c['f'])
    else: bpy.ops.import_scene.gltf(filepath=c['f'])
    s=bpy.context.scene; ms=[o for o in s.objects if o.type=='MESH']
    for o in ms: M=o.matrix_world.copy(); o.parent=None; o.data=o.data.copy(); o.data.transform(M); o.matrix_world=mathutils.Matrix(); o.data.flip_normals() if M.determinant()<0 else None
    for o in [o for o in s.objects if o.type!='MESH']: bpy.data.objects.remove(o)
    if n in('burnt','wreck','old','rusty'): setmats(n,ms)
    R=mathutils.Matrix.Rotation(math.radians(c['rot']),4,'Z')
    for o in ms: o.data.transform(R)
    lo,hi=box(ms); k=c['L']/(hi[1]-lo[1]); X=mathutils.Matrix.Scale(k,4)@mathutils.Matrix.Translation((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))
    for o in ms: o.data.transform(X); o.data.update()
    print('car',n,'size',[round((hi[i]-lo[i])*k,2) for i in range(3)]); return ms
def light(s):
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.75,.82,.9,1); w.node_tree.nodes['Background'].inputs[1].default_value=.9
    l=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); l.data.energy=3.5; l.rotation_euler=(.7,.3,.5); s.collection.objects.link(l); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=60; cam.data.clip_end=200
    s.render.engine='CYCLES'; s.cycles.samples=10; s.cycles.use_denoising=True; s.cycles.max_bounces=3; s.view_settings.view_transform='Standard'; s.render.threads_mode='FIXED'; s.render.threads=2; return cam
def shots(out,row,H=300,W=420,views=((-55,18),(125,18),(0,8),(-90,8),(-60,55))):
    from PIL import Image
    s=bpy.context.scene; cam=light(s); s.render.resolution_x=W; s.render.resolution_y=H; r=Image.new('RGB',(W*len(views),H))
    for i,(az,el) in enumerate(views):
        d=mathutils.Vector((math.cos(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)))); cam.location=mathutils.Vector((0,0,.8))+d*9.2; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); s.render.filepath=out+'_t.png'; s.render.image_settings.file_format='PNG'; bpy.ops.render.render(write_still=True); r.paste(Image.open(out+'_t.png').convert('RGB'),(i*W,0))
    r.save(out)
if __name__=='__main__':
    for n in sys.argv[sys.argv.index('--')+1:]: load(n); shots(S+f'prev/car_{n}.png',0)
