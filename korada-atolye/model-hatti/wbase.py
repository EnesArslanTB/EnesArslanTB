# shared base for the clothes: the hero body in rest and posed, regions, weights, cloth simulation, previews
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import qmul,qinv,qrot,nrm,m2q,fk,skin
from mathutils.bvhtree import BVHTree
from PIL import Image
OUT=S+'out/wear/'; d=np.load(S+'out/char/hero.npz'); NM=[str(x) for x in d['names']]; bi=NM.index; NB=len(NM); JB=np.array(d['J']); PAR=[int(x) for x in d['par']]
P0=d['pos0'].astype(float); N0=d['nrm0']; T0=d['idx0'].reshape(-1,3).astype(int); L0=d['lay0']; W0=np.zeros((len(P0),NB))
for k in range(4): np.add.at(W0,(np.arange(len(P0)),d['ji0'][:,k]),d['jw0'][:,k]/255.)
toB=lambda a: np.stack([a[:,0],-a[:,2],a[:,1]],1); toG=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1)
def comps():
    key={}; w=np.array([key.setdefault(tuple(p),len(key)) for p in np.round(P0,5)]); par=list(range(len(key)))
    def f(x):
        while par[x]!=x: par[x]=par[par[x]]; x=par[x]
        return x
    for a,b,c in w[T0]: par[f(b)]=f(a); par[f(c)]=f(a)
    return np.array([f(x) for x in range(len(key))])[w]
HAIR,FACE,TORSO,ARMS,HANDS,LEGS,FEET,BAGS=1,2,4,8,16,32,64,128
def regions():
    c=comps(); R=np.zeros(len(P0),np.uint8); u,n=np.unique(c,return_counts=True); body=c==u[np.argmax(n)]; g=lambda *q: sum(W0[:,[i for i,x in enumerate(NM) if x.startswith(a)]].sum(1) for a in q)
    hd,ar,ha,le,fe,to=g('head','neck'),g('upperarm','lowerarm'),g('hand','index','middle','ring','pinky','thumb'),g('thigh','calf'),g('foot','ball'),g('spine','clavicle','pelvis','Root'); top=np.argmax(np.stack([hd,ar,ha,le,fe,to],1),1); R[body]=np.array([FACE,ARMS,HANDS,LEGS,FEET,TORSO],np.uint8)[top[body]]
    R[body&(P0[:,1]<1.02)&(R==TORSO)]=LEGS
    for q in u:
        m=c==q
        if body[m][0]: continue
        lo,hi=P0[m].min(0),P0[m].max(0)
        if (L0[m]==2).all() or (m.sum()>2000 and lo[1]>1.5): R[m]=HAIR
        elif lo[1]>1.6: R[m]=FACE
        elif hi[1]<.4: R[m]=FEET
        elif lo[1]>1.35: R[m]=TORSO
        else: R[m]=BAGS
    return R
RG=d['rg0'].astype(np.uint8) if 'rg0' in d.files else regions()  # the castaway made here brings the region of every point
_m=np.load(S+'out/char/govde.npz'); PM,TM,WM,RM=_m['P'].astype(float),_m['T'].astype(int),_m['W'].astype(float),_m['R']  # the closed body under her clothes
hc=np.load(S+'out/char/hero_clips.npz')
def pose(clip='idle',f=0):
    q=hc['q_'+clip]; f=f%len(q); L=nrm(q[f].astype(float)/32767); return fk(PAR,JB,L,hc['h_'+clip][f].astype(float),1)
def mats(G,GP):  # rest -> posed as 3x4 per bone
    from scipy.spatial.transform import Rotation as R
    m=R.from_quat(G).as_matrix(); t=GP-np.einsum('bij,bj->bi',m,JB); return np.concatenate([m,t[...,None]],2)
def lbs(P,W,M): A=np.einsum('vb,bij->vij',W,M); return np.einsum('vij,vj->vi',A[:,:,:3],P)+A[:,:,3]
def unlbs(P,W,M): A=np.einsum('vb,bij->vij',W,M); return np.linalg.solve(A[:,:,:3],(P-A[:,:,3])[...,None])[...,0]
def mesh(name,P,F,uv=None,mat=None):  # game space
    me=bpy.data.meshes.new(name); me.from_pydata(toB(np.asarray(P)).tolist(),[],[list(map(int,f)) for f in F]); 
    if uv is not None: l=me.uv_layers.new(name='uv'); l.data.foreach_set('uv',np.asarray(uv,np.float32)[[i for f in F for i in f]].ravel() if len(uv)==len(P) else np.asarray(uv,np.float32).ravel())
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update()
    if mat: me.materials.append(mat)
    return o
def verts(o): v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); return toG(v.reshape(-1,3).astype(float))
def simple(name,c,r=.8,m=0.):
    x=bpy.data.materials.new(name); x.use_nodes=True; b=x.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m; return x
def body_obj(P,keep=None,weld=True):
    ok=np.ones(len(P0),bool) if keep is None else (RG&keep)>0; F=T0[ok[T0].all(1)]; used=np.unique(F); mp=np.full(len(P0),-1); mp[used]=np.arange(len(used)); o=mesh('body',P[used],mp[F]); 
    if weld: 
        m=o.modifiers.new('w','WELD'); m.merge_threshold=1e-4; apply_mod(o,m)
    return o,used
def hero_mats():
    r=[]
    for l in range(3):
        m=bpy.data.materials.new(f'H{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(S+f'out/char/hero{l}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.7
        if l==2: nt.links.new(t.outputs[1],b.inputs['Alpha'])
        r.append(m)
    return r
def hero_view(P,hide=0,mats_=None):  # textured hero without the hidden regions
    F=T0[((RG&hide)==0)[T0].all(1)]; used=np.unique(F); mp=np.full(len(P0),-1); mp[used]=np.arange(len(used)); o=mesh('hero',P[used],mp[F],d['uv0'][used]); [o.data.materials.append(m) for m in (mats_ or hero_mats())]; o.data.polygons.foreach_set('material_index',L0[F[:,0]].astype(np.int32)); o.data.update(); return o
def bary(bv,P,F,W,Q):  # weights of the closest surface point
    R=np.zeros((len(Q),W.shape[1])); D=np.zeros(len(Q))
    for i,q in enumerate(Q):
        l,n,f,dist=bv.find_nearest(Vector(q))
        if len(F[f])>3: w=np.array([1/(np.linalg.norm(P[j]-np.array(l))+1e-5) for j in F[f]]); R[i]=(w/w.sum())@W[list(F[f])]; D[i]=dist; continue
        a,b,c=[P[j] for j in F[f]]; v0,v1,v2=b-a,c-a,np.array(l)-a; d00,d01,d11,d20,d21=v0@v0,v0@v1,v1@v1,v2@v0,v2@v1; den=d00*d11-d01*d01
        if abs(den)<1e-14: w=np.array([1,0,0.])
        else: v=(d11*d20-d01*d21)/den; u=(d00*d21-d01*d20)/den; w=np.clip([1-v-u,v,u],0,1); w/=w.sum()
        R[i]=w@W[list(F[f])]; D[i]=dist
    return R,D
def smooth_w(W,F,n,it,k=.5):
    from scipy.sparse import coo_matrix
    if len(F)==0: return W
    e=np.concatenate([np.stack([f,np.roll(f,-1)],1) for f in map(np.asarray,F)]); A=coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(n,n)).tocsr(); A.data[:]=1; D=np.asarray(A.sum(1)).ravel(); D[D==0]=1
    for _ in range(it): W=W*(1-k)+k*(A@W)/D[:,None]
    return W/np.maximum(W.sum(1,keepdims=True),1e-9)
def cloth(o,collider,frames,pin=None,**kw):
    sc=bpy.context.scene; sc.frame_start=1; sc.frame_end=frames; c=collider.modifiers.new('c','COLLISION'); collider.collision.thickness_outer=kw.pop('outer',.012); collider.collision.cloth_friction=kw.pop('friction',12); m=o.modifiers.new('cloth','CLOTH'); s=m.settings; cs=m.collision_settings; m.point_cache.frame_start=1; m.point_cache.frame_end=frames
    cs.distance_min=kw.pop('dist',.004); cs.use_self_collision=kw.pop('selfc',False); cs.self_distance_min=.006; cs.collision_quality=kw.pop('cq',3)
    if pin is not None: g=o.vertex_groups.new(name='pin'); [g.add([int(i)],float(w),'REPLACE') for i,w in enumerate(pin) if w>0]; s.vertex_group_mass='pin'; s.pin_stiffness=kw.pop('pins',1)
    for k,v in kw.items(): setattr(s,k,v)
    for f in range(1,frames+1): sc.frame_set(f)
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); r=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',r); o.modifiers.remove(m); return toG(r.reshape(-1,3).astype(float))
def sheet(name,views,w=420,h=640,samples=10,**kw):  # views: (yawdeg, target y, dist[, x])
    ims=[]
    for i,(yaw,cy,dist,*r) in enumerate(views):
        y=math.radians(yaw); c0=np.array([r[0] if r else 0,cy,r[1] if len(r)>1 else 0]); e=c0+np.array([math.sin(y),kw.get('up',.12),math.cos(y)])*dist; cam_look(toB(e[None])[0],toB(c0[None])[0],lens=50); q=f'{S}prev/_w{os.getpid()}_{i}.png'; render(q,w,h,samples=samples,sunrot=(.75,.15,.5+y*0),sky=(.6,.68,.8) if i==0 else None,sun=3. if i==0 else 0); ims.append(Image.open(q).convert('RGB')); os.remove(q)
    sh=Image.new('RGB',(w*len(ims),h)); [sh.paste(im,(i*w,0)) for i,im in enumerate(ims)]; sh.save(S+'prev/'+name,quality=88)
