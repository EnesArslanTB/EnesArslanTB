# builds the masked raider ("Kulcu") variants as skinned meshes
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from hbase import *
from PIL import Image
OUT=S+'out/char/'
h=Human(MALE); NB=len(h.names); bi=h.names.index
def part(name,P,vt,F,W,layer,uvx=(1,1,0,0),target=None):
    """numpy mesh (y up) -> blender object with vertex groups. uvx: scale u,v then offset u,v"""
    used=sorted({i for f in F for i,_ in f}); mp={a:b for b,a in enumerate(used)}; Q=P[used]; me=bpy.data.meshes.new(name)
    me.from_pydata([(p[0],-p[2],p[1]) for p in Q],[],[[mp[i] for i,_ in f] for f in F]); uv=me.uv_layers.new(name='uv'); k=0
    for f in F:
        for _,t in f: u=vt[t] if t>=0 else (0,0); uv.data[k].uv=(u[0]*uvx[0]+uvx[2],u[1]*uvx[1]+uvx[3]); k+=1
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); w=W[used]
    for b in range(NB):
        nz=np.nonzero(w[:,b]>.004)[0]
        g=o.vertex_groups.new(name=h.names[b])
        for i in nz: g.add([int(i)],float(w[i,b]),'REPLACE')
    for l in range(3): me.materials.append(bpy.data.materials.get(f'L{l}') or bpy.data.materials.new(f'L{l}'))
    me.polygons.foreach_set('material_index',np.full(len(me.polygons),layer,np.int32)); me.update()
    return o
def onehot(n,b): w=np.zeros((n,NB)); w[:,bi(b)]=1; return w
Q0=(.5,.5,0,.5); Q1=(.5,.5,.5,.5); Q2=(.5,.5,0,0); Q3=(.5,.5,.5,0)   # quadrants of the shared layer 2: mask, shoes, leather, cloth
def grid(nu,nv,fn,closed=False):
    P=[];T=[];F=[]
    for j in range(nv+1):
        for i in range(nu+1): P.append(fn(i/nu,j/nv)); T.append((i/nu,1-j/nv))
    for j in range(nv):
        for i in range(nu): a=j*(nu+1)+i; F.append([[x,x] for x in (a,a+1,a+nu+2,a+nu+1)])
    return np.array(P),np.array(T),F
HC=h.J[bi('head')]+np.array([0,.085,.035])
def hood():
    rng=np.random.default_rng(3); ph=rng.uniform(0,6.28,8)
    def fn(u,v):
        # u: around (from left rim over the back to right rim), v: crown -> shoulders
        a=(u-.5)*2*np.radians(140); op=np.radians(1); 
        if v<.62:
            t=v/.62; el=np.radians(88)*(1-t)-np.radians(28)*t; r=np.array([.137,.158,.158])*(1+.03*np.sin(a*5+ph[0])*t); y=HC[1]+.012+r[1]*np.sin(el); rr=np.cos(el); x=HC[0]+r[0]*rr*np.sin(a); z=HC[2]-r[2]*rr*np.cos(a)
            # peak over the brow
            z+=.05*max(0,-np.cos(a))*(1-t)
        else:
            t=(v-.62)/.38; el=-np.radians(28); r0=np.array([.137*np.cos(el),.158*np.cos(el)]); r1=np.array([.235,.185]); s=t**1.5; rx=r0[0]*(1-s)+r1[0]*s; rz=r0[1]*(1-s)+r1[1]*s; f=1+.05*np.sin(a*7+ph[1])*t+.03*np.sin(a*13+ph[2])*t; y=HC[1]+.012+.158*np.sin(el)-.145*t-.05*t*t*abs(np.sin(a)); x=HC[0]+rx*np.sin(a)*f; z=HC[2]-.02*t-rz*np.cos(a)*f
        return x,y,z
    P,T,F=grid(22,13,fn); W=np.zeros((len(P),NB)); v=np.repeat(np.arange(14)/13,23); k=np.clip((v-.55)/.45,0,1); W[:,bi('head')]=1-k; W[:,bi('neck_01')]=k*.35; W[:,bi('spine_03')]=k*.65
    return P,T,F,W
def scarf():  # ember coloured cloth wound round the neck: the mark of the raiders
    n=h.J[bi('neck_01')]
    def fn(u,v):
        a=u*2*np.pi; w=v*2*np.pi; R=.094+.014*np.sin(a*2+1); fold=.007*np.sin(w*3+a*4)+.004*np.sin(a*13+w*2); r=.030+fold; return (n[0]+(R+r*np.cos(w))*np.sin(a), n[1]+.030+r*1.35*np.sin(w)+.020*np.cos(a), n[2]+.012+(R*1.04+r*np.cos(w))*np.cos(a))
    P,T,F=grid(30,12,fn); W=np.zeros((len(P),NB)); W[:,bi('neck_01')]=.55; W[:,bi('spine_03')]=.45
    def tail(u,v): x=(u-.5)*(.10+.05*v); y=n[1]+.02-.34*v; z=n[2]+.125+.045*np.sin(min(v*2.2,1.57))+.010*np.sin(u*9+v*5); return n[0]+.075+x+.02*np.sin(v*4),y,z
    P2,T2,F2=grid(6,9,tail); W2=np.zeros((len(P2),NB)); W2[:,bi('spine_03')]=1; k=len(P)
    f2=[[[i+k,j+k] for i,j in f] for f in F2]; return np.concatenate([P,P2]),np.concatenate([T*[1,.3],T2]),F+f2+[f[::-1] for f in f2],np.concatenate([W,W2])
def skirt(y0=1.10,y1=.60):
    def fn(u,v):
        a=(u-.5)*2*np.radians(168); y=y0+(y1-y0)*v; rx=.178+.100*v; rz=.158+.100*v; f=1+.045*np.sin(a*6+.5)*v+.03*np.sin(a*11)*v; return rx*np.sin(a)*f,y+.01*np.sin(a*4)*v,.016-rz*np.cos(a)*f
    P,T,F=grid(26,7,fn); W=np.zeros((len(P),NB)); v=np.repeat(np.arange(8)/7,27); sd=np.clip(P[:,0]/.12,-1,1); k=np.clip(v*1.15,0,.82); W[:,bi('pelvis')]=1-k; W[:,bi('thigh_l')]=k*(.5+.5*sd); W[:,bi('thigh_r')]=k*(.5-.5*sd); return P,T,F,W
def gasmask():
    import_gltf(PH+'old_gas_mask/old_gas_mask.gltf'); o=[x for x in bpy.data.objects if 'gas_mask' in x.name and x.type=='MESH'][0]; bake_xf(o); decimate(o,2300); me=o.data
    v=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',v); v=v.reshape(-1,3); P=np.stack([v[:,0],v[:,2],-v[:,1]],1); top=P[:,1].max(); hd=P[:,1]>top-.27; c=(P[hd].min(0)+P[hd].max(0))/2
    print('mask head box',P[hd].min(0).round(3),P[hd].max(0).round(3),'all',P.min(0).round(3),P.max(0).round(3))
    P=P-c; P[:,[0,2]]*=1.10; P[:,1]*=1.04; P+=HC+np.array([0,.012,.012]); u=me.uv_layers.active; T=np.array([d.uv[:] for d in u.data]); F=[[[me.loops[i].vertex_index,i] for i in p.loop_indices] for p in me.polygons]; bpy.data.objects.remove(o)
    # shorten the hose so the canister rides on the chest
    y0=HC[1]-.165; y1=y0-.60; y=P[:,1]; t=np.clip((y0-y)/(y0-y1),0,1); ny=np.where(y>y0,y,np.where(y>y1,y0-(y0-y)*.34,y-y1+y0-(y0-y1)*.34)); P[:,1]=ny
    can=(y<y1+.03); P[:,0]=np.where(can,P[:,0]*1.0,P[:,0]); P[:,2]+=t*(.040+.02*np.sin(t*np.pi))
    W=np.zeros((len(P),NB)); W[:,bi('head')]=(1-t)**1.5; r=1-W[:,bi('head')]; W[:,bi('spine_03')]=r*.7; W[:,bi('spine_02')]=r*.3; return P,T,F,W
def gloves(long=False):
    H=[bi(n) for n in h.names if n.startswith(('hand','index','middle','ring','pinky','thumb'))]; w=h.W[:,H].sum(1)+h.W[:,[bi('lowerarm_l'),bi('lowerarm_r')]].sum(1)*.0; near=np.minimum(np.linalg.norm(h.P-h.J[bi('hand_l')],axis=1),np.linalg.norm(h.P-h.J[bi('hand_r')],axis=1)); la=h.W[:,[bi('lowerarm_l'),bi('lowerarm_r')]].sum(1); pr=(w>.35)|(near<.075)|((la+w+h.W[:,[bi('upperarm_l'),bi('upperarm_r')]].sum(1)>.5) if long else False)
    P,vt,F,W=h.body(pr); me=P.copy(); vt=vt.copy()
    # leather glove: planar uv from the hand itself so the grain keeps its scale
    T=np.stack([me[:,1]*2.2+me[:,2]*1.1,np.abs(me[:,0])*2.2],1)%1.0
    return P,vt,F,W
def normals_out(P,F,k):
    n=np.zeros_like(P)
    for f in F:
        a=[i for i,_ in f]; q=np.cross(P[a[1]]-P[a[0]],P[a[2]]-P[a[0]]); 
        for i in a: n[i]+=q
    n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; return P+n*k
def build(name,suit,opts,tg):
    reset(); parts=[]
    P,vt,F,W,_=h.cloth(suit); parts.append((part('suit',P,vt,F,W,opts['layer']),tg[0]))
    P,vt,F,W,_=h.cloth('shoes04'); parts.append((part('shoes',normals_out(P,F,.006),vt,F,W,2,Q1),700))
    P,vt,F,W=gloves(opts.get('long')); P=normals_out(P,F,.0028); uv=np.stack([vt[:,0],vt[:,1]],1); lo=np.array([vt[t] for f in F for _,t in f]).min(0); hi=np.array([vt[t] for f in F for _,t in f]).max(0); parts.append((part('gloves',P,(vt-lo)/(hi-lo),F,W,2,Q2),1300))
    P,vt,F,W=gasmask(); parts.append((part('mask',P,vt,F,W,2,Q0),2300))
    if opts.get('hood'): P,vt,F,W=hood(); a=part('hood',P,vt,F,W,2,Q3); a2=part('hood_in',normals_out(P,F,-.006),vt,[f[::-1] for f in F],W,2,Q3); parts+=[(a,9999),(a2,9999)]
    if opts.get('skirt'): P,vt,F,W=skirt(); a=part('skirt',P,vt,F,W,2,Q3); a2=part('skirt_in',normals_out(P,F,.005),vt,[f[::-1] for f in F],W,2,Q3); parts+=[(a,9999),(a2,9999)]
    if opts.get('hat'):
        import_gltf(PH+'fishermans_hat/fishermans_hat.gltf'); o=[x for x in bpy.data.objects if 'hat' in x.name and x.type=='MESH' and x.name not in('hat',)][0]; bake_xf(o); decimate(o,900); me=o.data; v=np.array([q.co for q in me.vertices]); lo,hi=v.min(0),v.max(0); v-=(lo+hi)/2; v*=1.06; Pp=np.stack([v[:,0],v[:,2],-v[:,1]],1)+HC+np.array([0,.118,-.004]); T=np.array([d.uv[:] for d in me.uv_layers.active.data]); F=[[[me.loops[i].vertex_index,i] for i in p.loop_indices] for p in me.polygons]; bpy.data.objects.remove(o); parts.append((part('hatp',Pp,T,F,onehot(len(Pp),'head'),2,Q3),900))
    P,vt,F,W=scarf(); parts.append((part('scarf',P,vt*np.array([1,1]),F,W,0,(.0,.0,2.5,.5)),9999))  # uv.x>2 marks the ember cloth, coloured in the shader
    for o,t in parts: decimate(o,t)
    o=join([p for p,_ in parts]); r={}
    for k,t in enumerate((99999,tg[1],tg[2])):
        decimate(o,t); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(60)); me=o.data
        W=np.zeros((len(me.vertices),NB),np.float32); gi=[bi(g.name) for g in o.vertex_groups]
        for v in me.vertices:
            for g in v.groups: W[v.index,gi[g.group]]+=g.weight
        d=arrays_id(o)
        w=W[d['vid']]; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-6); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1)
        lay=np.zeros(len(d['pos']),np.uint8); lay[d['idx'].reshape(-1,3).ravel()]=np.repeat(d['mat'],3)
        r.update({f'pos{k}':d['pos'],f'nrm{k}':d['nrm'],f'uv{k}':d['uv'],f'idx{k}':d['idx'],f'lay{k}':lay,f'ji{k}':top.astype(np.uint8),f'jw{k}':q.astype(np.uint8)})
    KS=.935
    for k in range(3): r[f'pos{k}']*=KS
    np.savez_compressed(OUT+name+'.npz',**r,names=np.array(h.names),par=np.array(h.par),J=h.J*KS,T=h.T*KS); print(name,[len(r[f'idx{k}'])//3 for k in range(3)],len(r['pos0']))
def arrays_id(o):
    me=o.data; me.calc_loop_triangles(); nl=len(me.loops); nt=len(me.loop_triangles); co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); lv=np.empty(nl,np.int32); me.loops.foreach_get('vertex_index',lv); nr=np.empty(nl*3,np.float32); me.corner_normals.foreach_get('vector',nr); nr=nr.reshape(-1,3); u=np.empty(nl*2,np.float32); me.uv_layers.active.data.foreach_get('uv',u); u=u.reshape(-1,2); tl=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('loops',tl); mi=np.empty(nt,np.int32); me.loop_triangles.foreach_get('material_index',mi)
    vid=lv[tl]; m3=np.repeat(mi,3); key=np.concatenate([vid[:,None],np.round(nr[tl]*100),np.round(u[tl]*8192),m3[:,None]],1).astype(np.int64); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1); rank=np.argsort(first); nid=np.empty(len(first),np.int64); nid[rank]=np.arange(len(first)); src=first[rank]; toY=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1)
    return dict(pos=toY(co[vid[src]]).astype(np.float32),nrm=toY(nr[tl][src]).astype(np.float32),uv=u[tl][src].astype(np.float32),idx=nid[inv].astype(np.uint32),mat=mi,vid=vid[src])
def recolor(p,fn,size):
    a=np.asarray(Image.open(p).convert('RGB').resize((size,size),Image.LANCZOS)).astype(np.float32)/255; l=(a@np.array([.3,.59,.11],np.float32))[...,None]; return np.clip(fn(a,l),0,1)
def tex():
    N=1024; A=np.zeros((3,N,N,3),np.float32); NM=np.full((3,N,N,3),.5,np.float32); RG=np.full((3,N,N),.85,np.float32); AO=np.ones((3,N,N),np.float32); ME=np.zeros((3,N,N),np.float32); rd=lambda p,s: np.asarray(Image.open(p).convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)/255
    def suit(l,n,fn):
        p=MH+f'clothes/{n}/{n}_'; A[l]=recolor(p+'diffuse.png',fn,N); NM[l]=rd(p+'normal.png',N)
        if os.path.exists(p+'ao.png'): AO[l]=rd(p+'ao.png',N)[...,0]
    blue=lambda a: np.clip((a[...,2:]-a[...,:1])*4,0,1)
    suit(0,'male_casualsuit05',lambda a,l: (l*np.array([.62,.585,.53])*1.25+.02)*(1-blue(a))+(l*np.array([.42,.36,.31])*1.05+.01)*blue(a))
    suit(1,'male_worksuit01',lambda a,l: (l*np.array([.50,.40,.29])*1.0)*blue(a)+(l*np.array([.52,.50,.46])*.72)*(1-blue(a)))
    def quad(qx,qy,al,nm,rg,ao=None,me=None): y,x=qy*512,qx*512; A[2,y:y+512,x:x+512]=al; NM[2,y:y+512,x:x+512]=nm; RG[2,y:y+512,x:x+512]=rg; AO[2,y:y+512,x:x+512]=1 if ao is None else ao; ME[2,y:y+512,x:x+512]=0 if me is None else me
    m=PH+'old_gas_mask/textures/old_gas_mask_'; ar=rd(m+'arm_1k.jpg',512); quad(0,0,rd(m+'diff_1k.jpg',512)*1.1,rd(m+'nor_gl_1k.jpg',512),ar[...,1],ar[...,0],ar[...,2])
    p=MH+'clothes/shoes04/shoes04_'; quad(1,0,recolor(p+'diffuse.png',lambda a,l:l*np.array([.36,.27,.20])*1.1,512),rd(p+'normal.png',512) if os.path.exists(p+'normal.png') else np.array([.5,.5,1.]),.62)
    t=TX+'brown_leather/'; quad(0,1,rd(t+'Diffuse.jpg',512)*np.array([.62,.55,.5]),rd(t+'nor_gl.jpg',512),rd(t+'Rough.jpg',512)[...,0])
    t=TX+'caban/'; q=rd(t+'Diffuse.jpg',512); l=(q@np.array([.3,.59,.11],np.float32))[...,None]; quad(1,1,np.clip(l/l.mean()*np.array([.125,.118,.108]),0,1),rd(t+'nor_gl.jpg',512),.95)
    for k in range(3):
        a=np.dstack([A[k],.5+.5*AO[k]]); n=np.dstack([NM[k][...,0],NM[k][...,1],RG[k],1-.5*ME[k]]); Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8),'RGBA').save(OUT+f'raider{k}_a.png'); Image.fromarray((np.clip(n,0,1)*255).astype(np.uint8),'RGBA').save(OUT+f'raider{k}_n.png')
if __name__=='__main__':
    for a in sys.argv[1:]:
        if a=='tex': tex()
        if a=='a': build('raider_a','male_casualsuit05',{'layer':0,'hood':1,'skirt':1},(4600,2600,750))
        if a=='b': build('raider_b','male_worksuit01',{'layer':1,'hat':1,'long':1},(4600,2600,750))
        if a=='c': build('raider_c','male_casualsuit05',{'layer':0,'hat':1,'skirt':1},(4600,2600,750))
