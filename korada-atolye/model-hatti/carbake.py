# turns one vehicle into a game mesh with one surface sheet: carbake.py name  ->  out/cars/name.npz, name_a.png, name_n.png
import bpy,sys,os,math,mathutils,numpy as np,time
S='/tmp/claude-0/s/501060920150/scratchpad/'; sys.path.insert(0,S+'pipe'); import ucars
from ucars import verts,box
n=sys.argv[sys.argv.index('--')+1]; T0=time.time(); say=lambda *a: print('CAR',n,round(time.time()-T0),*a,flush=True)
P=dict(burnt=(9500,0),rusty=(7600,0),old=(13000,0),wreck=(0,1),kamyon=(9000,0),pikap=(7600,0),ambulans=(0,1),asker=(8000,0))[n]; TRI,DIRECT=P; SZ=2048; NZ=1024
ucars.CAR['ambulans']['rot']=90
ms=ucars.load(n); s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=1; s.cycles.use_denoising=False; s.render.threads_mode='FIXED'; s.render.threads=2; s.cycles.device='CPU'
def only(o,also=()):
    bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in also]; o.select_set(True); bpy.context.view_layer.objects.active=o
import bmesh
for o in ms:   # panes one can see through go: these windows are long broken
    bad=[i for i,m in enumerate(o.data.materials) if m and m.name.split('.')[0] in('Glass','blinn15SG')]
    if bad or n=='burnt':
        b=bmesh.new(); b.from_mesh(o.data); f=[x for x in b.faces if x.material_index in bad]
        if n=='burnt': f+=[x for x in b.faces if max(v.co.z for v in x.verts)<.115 or (max(v.co.z for v in x.verts)<.2 and (abs(x.calc_center_median().x)>.80 or abs(x.calc_center_median().y)>2.12))]
        bmesh.ops.delete(b,geom=list(set(f)),context='FACES'); b.to_mesh(o.data); b.free()
only(ms[0],ms); bpy.ops.object.join() if len(ms)>1 else None; hi=bpy.context.view_layer.objects.active; hi.name='hi'
if n=='burnt':   # crumbs of the scanned ground
    b=bmesh.new(); b.from_mesh(hi.data); seen=set(); kill=[]
    for f in b.faces:
        if f in seen: continue
        st=[f]; seen.add(f); g=[]
        while st:
            x=st.pop(); g.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y not in seen: seen.add(y); st.append(y)
        if len(g)<260: kill+=g
    bmesh.ops.delete(b,geom=kill,context='FACES'); b.to_mesh(hi.data); b.free()
lo_,hi_=box([hi]); hi.data.transform(mathutils.Matrix.Translation((0,0,-lo_[2]))); say('hi',len(hi.data.polygons),[round(hi_[i]-lo_[i],2) for i in range(3)])
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
def cut(o,t):
    k=tris(o)
    if k<=t: return
    only(o); m=o.modifiers.new('d','DECIMATE'); m.ratio=t/k; m.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d')
lo=hi.copy(); lo.data=hi.data.copy(); s.collection.objects.link(lo); lo.name='lo'; only(lo)
if not DIRECT:
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0012); bpy.ops.object.mode_set(mode='OBJECT'); lo.data.free_normals_split() if hasattr(lo.data,'free_normals_split') else None
    try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except Exception: pass
    cut(lo,TRI); say('lo',tris(lo))
    while lo.data.uv_layers: lo.data.uv_layers.remove(lo.data.uv_layers[0])
    lo.data.uv_layers.new(name='u'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.0016,area_weight=.2,scale_to_bounds=False); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True,margin=.0016); bpy.ops.object.mode_set(mode='OBJECT')
only(lo); bpy.ops.object.shade_smooth()
try: lo.data.set_sharp_from_angle(angle=math.radians(38))
except Exception as e: say('sharp',e)
def new(name,sz,fl=False): i=bpy.data.images.new(name,sz,sz,alpha=False,float_buffer=fl); i.colorspace_settings.name='Non-Color'; return i
bm=bpy.data.materials.new('bake'); bm.use_nodes=True; tn=bm.node_tree.nodes.new('ShaderNodeTexImage'); bm.node_tree.nodes.active=tn
def lomat(): lo.data.materials.clear(); lo.data.materials.append(bm); [setattr(p,'material_index',0) for p in lo.data.polygons]
def arr(i): a=np.empty(i.size[0]*i.size[1]*4,np.float32); i.pixels.foreach_get(a); return a.reshape(i.size[1],i.size[0],4)[::-1]
def emit(sock):   # each surface shows one of its inputs as plain light
    back=[]
    for m in hi.data.materials:
        if not m or not m.use_nodes: continue
        t=m.node_tree; b=next((x for x in t.nodes if x.type=='BSDF_PRINCIPLED'),None); o=next(x for x in t.nodes if x.type=='OUTPUT_MATERIAL'); e=t.nodes.new('ShaderNodeEmission'); old=o.inputs[0].links[0].from_socket if o.inputs[0].links else None
        if b:
            q=b.inputs[sock]
            if q.links: t.links.new(q.links[0].from_socket,e.inputs[0])
            else: v=q.default_value; e.inputs[0].default_value=tuple(v)[:3]+(1,) if hasattr(v,'__len__') else (v,v,v,1)
        t.links.new(e.outputs[0],o.inputs[0]); back.append((t,e,o,old))
    return back
def undo(b):
    for t,e,o,old in b:
        if old: t.links.new(old,o.inputs[0])
        t.nodes.remove(e)
def bake(kind,name,sz,sock=None,ext=.012,smp=1,fl=False,self_=False):
    i=new(name,sz,fl); tn.image=i; bm.node_tree.nodes.active=tn; b=emit(sock) if sock else []; s.cycles.samples=smp; only(lo,() if self_ else (hi,)); hi.hide_render=self_
    kw=dict(type=kind,margin=10,use_clear=True)
    if not self_: kw.update(use_selected_to_active=True,cage_extrusion=ext,max_ray_distance=ext*3.2)
    bpy.ops.object.bake(**kw); hi.hide_render=False; undo(b); say(name); return arr(i)
if DIRECT:
    m=hi.data.materials[0]; t=m.node_tree; b=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED')
    def src(sock):
        q=b.inputs[sock]
        while q.links:
            x=q.links[0].from_node
            if x.type=='TEX_IMAGE': return x.image,q.links[0].from_socket.name
            if x.type in('SEPARATE_COLOR','SEPRGB'): ch=q.links[0].from_socket.name; return x.inputs[0].links[0].from_node.image,ch
            q=next((z for z in x.inputs if z.links),None)
            if q is None: break
        return None,b.inputs[sock].default_value
    import json; from PIL import Image
    def tex(i,sz): a=arr(i); f=lambda c: np.asarray(Image.fromarray(np.clip(c,0,1).astype(np.float32),'F').resize((sz,sz),Image.LANCZOS)); return np.stack([f(a[...,k]) for k in range(3)],-1)
    ci,_=src('Base Color'); say('maps',ci.name if ci else None,ci.size[:] if ci else None); col=tex(ci,SZ)
    def one(sock,sz):
        i,ch=src(sock); 
        if i is None: return np.full((sz,sz),float(ch) if not hasattr(ch,'__len__') else .5,np.float32)
        a=tex(i,sz); k={'Red':0,'Green':1,'Blue':2}.get(ch,0); return a[...,k]
    ro=one('Roughness',NZ); me=one('Metallic',NZ); nq=next((x for x in t.nodes if x.type=='NORMAL_MAP'),None); q=nq.inputs[1].links[0].from_node if nq and nq.inputs[1].links else None
    while q is not None and q.type!='TEX_IMAGE': q=next((z.links[0].from_node for z in q.inputs if z.links),None)
    nm=tex(q.image,NZ) if q else np.dstack([np.full((NZ,NZ),.5)]*2+[np.ones((NZ,NZ))]); 
    if n=='wreck': nm[...,1]=1-nm[...,1]
    ao=None; lomat()
    if n=='wreck': ao=np.asarray(Image.open(S+'src/ucar/wreck/textures/Object001Ambient_Occlusion__MR_.png').convert('L').resize((SZ,SZ),Image.LANCZOS)).astype(np.float32)/255
else:
    lomat(); srgb=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055); ext=.02 if n in('burnt',) else .010
    col=srgb(bake('EMIT','col',SZ,'Base Color',ext,2,True)[...,:3]); ro=bake('EMIT','rough',NZ,'Roughness',ext,1,True)[...,0]; me=bake('EMIT','metal',NZ,'Metallic',ext,1,True)[...,0]; nm=bake('NORMAL','nrm',NZ,None,ext,4)[...,:3]; ao=None
if ao is None: w=bpy.data.worlds.new('w'); s.world=w; w.light_settings.distance=.9; ao=bake('AO','ao',SZ//2,None,.01,20,False,True)[...,0]
# where every texel lies on the car, for rust and dirt
def geo(what):
    t=bm.node_tree; g=t.nodes.new('ShaderNodeNewGeometry'); e=t.nodes.new('ShaderNodeEmission'); o=next(x for x in t.nodes if x.type=='OUTPUT_MATERIAL'); m=t.nodes.new('ShaderNodeVectorMath'); m.operation='MULTIPLY_ADD'; k=(.125,.125,.125) if what=='Position' else (.5,.5,.5); m.inputs[1].default_value=k; m.inputs[2].default_value=(.5,.5,.5); t.links.new(g.outputs[what],m.inputs[0]); t.links.new(m.outputs[0],e.inputs[0]); old=o.inputs[0].links[0].from_socket; t.links.new(e.outputs[0],o.inputs[0]); a=bake('EMIT',what,NZ,None,.01,1,True,True); t.links.new(old,o.inputs[0]); [t.nodes.remove(x) for x in(g,e,m)]; return (a[...,:3]-.5)/k[0]
pos=geo('Position'); wn=geo('Normal')
# levels of detail share the sheet
out={}; lods=[lo]
for t in(2300,520): o=lo.copy(); o.data=lo.data.copy(); s.collection.objects.link(o); cut(o,t); lods.append(o); say('lod',tris(o))
for l,o in enumerate(lods):
    me_=o.data; me_.calc_loop_triangles(); L=len(me_.loops); co=verts(o); vi=np.empty(L,np.int32); me_.loops.foreach_get('vertex_index',vi); no=np.empty(L*3,np.float32); me_.corner_normals.foreach_get('vector',no); uv=np.empty(L*2,np.float32); me_.uv_layers[0].data.foreach_get('uv',uv); lt=np.empty(len(me_.loop_triangles)*3,np.int32); me_.loop_triangles.foreach_get('loops',lt)
    g=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1); p=g(co[vi]); no=g(no.reshape(-1,3)); uv=uv.reshape(-1,2).copy(); uv[:,1]=1-uv[:,1]; key=np.concatenate([np.round(p*2000),np.round(no*24),np.round(uv*8192)],1).astype(np.int64); _,f,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); out[f'pos{l}']=p[f]; out[f'nrm{l}']=no[f]; out[f'uv{l}']=uv[f]; out[f'idx{l}']=inv.reshape(-1)[lt]
np.savez_compressed(S+f'out/cars/{n}.npz',**out); np.savez_compressed(S+f'out/cars/{n}_maps.npz',col=np.clip(col,0,1).astype(np.float32),ro=ro,me=me,nm=nm,ao=ao,pos=pos,wn=wn); say('done',[len(out[f'idx{l}'])//3 for l in range(3)],[len(out[f'pos{l}']) for l in range(3)])
