# first person arms: skin hands + wool sleeves, skinned to the arm bones; finger pose library
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from hbase import *; from anim import *
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter
OUT=S+'out/char/'; KS=.935
h=Human(MALE); bi=h.names.index
BN=['clavicle_r','upperarm_r','lowerarm_r','hand_r']+[f'{f}_0{k}_r' for f in('index','middle','ring','pinky','thumb') for k in(1,2,3)]
JB=np.array([h.J[bi(n)] for n in BN])*KS; TB=np.array([h.T[bi(n)] for n in BN])*KS; PAR=[-1,0,1,2]+sum([[3,4+3*i,5+3*i] for i in range(5)],[])
HJ=JB[3]; f_=nrm(JB[BN.index('middle_01_r')]-HJ); s_=JB[4]-JB[BN.index('pinky_01_r')]; s_=nrm(s_-f_*(s_@f_)); p_=np.cross(s_,f_)   # forward, thumb side, palm normal
def uvislands(F):
    par={}
    def fd(a):
        while par.setdefault(a,a)!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for f in F:
        for _,t in f[1:]: par[fd(t)]=fd(f[0][1])
    g={}
    for f in F: g.setdefault(fd(f[0][1]),[]).append(f)
    return list(g.values())
def mesh():
    idx=[bi(n) for n in BN]; w=h.W[:,idx].copy(); t=((h.P*KS-JB[2])@nrm(HJ-JB[2]))/np.linalg.norm(HJ-JB[2]); sel=(w[:,2:].sum(1)>.5)&((t>.52)|(w[:,3:].sum(1)>.3)); F=[f for f,g in zip(h.f,h.fg) if g=='body' and all(sel[i] for i,_ in f)]
    im=Image.open(MH+'skins/young_caucasian_male/young_lightskinned_male_diffuse.png').convert('RGB'); N=im.size[0]; src=np.asarray(im).astype(np.float32)/255; isl=uvislands(F); A=np.zeros((1024,1024,3),np.float32); A[:]=src.reshape(-1,3)[::97].mean(0); bb=[]
    for q in isl: u=np.array([h.vt[t] for f in q for _,t in f]); bb.append((u.min(0),u.max(0)))
    print('skin',N,'islands',[(len(q),(b[0]*N).round().tolist(),(b[1]*N).round().tolist()) for q,b in zip(isl,bb)])
    order=sorted(range(len(isl)),key=lambda i:-(bb[i][1]-bb[i][0])[1]); k=None; lo,hi=.1,4.
    def place(k):
        x=y=8; rh=0; pos={}
        for i in order:
            sz=(bb[i][1]-bb[i][0])*N*k+12
            if x+sz[0]>1016: x=8; y+=rh; rh=0
            if sz[0]>1008 or y+sz[1]>1016: return None
            pos[i]=(x,y); x+=sz[0]; rh=max(rh,sz[1])
        return pos
    for _ in range(18):
        m=(lo+hi)/2
        if place(m): lo=m
        else: hi=m
    k=lo; pos=place(k); print('atlas scale',round(k,2)); uvn={}
    for i,q in enumerate(isl):
        a,b=bb[i]; x0,y0=pos[i]; w_,h_=(b-a)*N; pad=5/k; box=(a[0]*N-pad,(1-b[1])*N-pad,b[0]*N+pad,(1-a[1])*N+pad); W_=int(round((box[2]-box[0])*k)); H_=int(round((box[3]-box[1])*k)); c=im.transform((W_,H_),Image.EXTENT,box,Image.BICUBIC); X,Y=int(round(x0)),int(round(y0)); A[Y:Y+H_,X:X+W_]=np.asarray(c).astype(np.float32)/255
        for f in q:
            for _,t in f: u=h.vt[t]; uvn[t]=((X+(u[0]*N-box[0])*W_/(box[2]-box[0]))/1024,1-(Y+((1-u[1])*N-box[1])*H_/(box[3]-box[1]))/1024)
    # weathered castaway skin: a little redder, dirt in the creases
    l=A@np.array([.3,.59,.11],np.float32); hp=l-gaussian_filter(l,9); lo_=gaussian_filter(np.random.default_rng(1).normal(size=(1024,1024)),14); lo_/=lo_.std(); fine=gaussian_filter(np.random.default_rng(2).normal(size=(1024,1024)),1.1); fine/=fine.std()
    alb=A*np.array([.98,.86,.80])*(1+1.6*np.clip(hp,-.12,.05))[...,None]*(1-.10*np.clip(lo_,0,2)*.6)[...,None]
    hgt=l*2.2+fine*.012-gaussian_filter(l,20)*2.2; gx=np.gradient(gaussian_filter(hgt,.8),axis=1); gy=np.gradient(gaussian_filter(hgt,.8),axis=0); n=np.dstack([-gx*3.5,gy*3.5,np.ones_like(gx)]); n/=np.linalg.norm(n,axis=2,keepdims=True); ro=np.clip(.50+.10*lo_*.3-hp*1.2,.36,.75)
    Image.fromarray((np.clip(np.dstack([alb,np.ones_like(l)*(1.)]),0,1)*255).astype(np.uint8),'RGBA').save(OUT+'arm0_a.png'); Image.fromarray((np.clip(np.dstack([n[...,0]*.5+.5,n[...,1]*.5+.5,ro,np.ones_like(l)]),0,1)*255).astype(np.uint8),'RGBA').save(OUT+'arm0_n.png')
    # smooth the hand once: the base mesh is quads
    used=sorted({i for f in F for i,_ in f}); mp={a:b for b,a in enumerate(used)}; me=bpy.data.meshes.new('hand'); Q=h.P[used]*KS; me.from_pydata([(p[0],-p[2],p[1]) for p in Q],[],[[mp[i] for i,_ in f] for f in F]); uv=me.uv_layers.new(name='uv'); c=0
    for f in F:
        for _,t in f: uv.data[c].uv=uvn[t]; c+=1
    o=bpy.data.objects.new('hand',me); bpy.context.scene.collection.objects.link(o)
    for j,b in enumerate(idx):
        g=o.vertex_groups.new(name=BN[j])
        for vi,i in enumerate(used):
            if h.W[i,b]>.004: g.add([vi],float(h.W[i,b]),'REPLACE')
    me.materials.append(bpy.data.materials.new('a')); me.materials.append(bpy.data.materials.new('b')); return o
def sleeve():
    # knitted jumper sleeve: wrinkled tube with a folded cuff, uv in metres*6
    a,b=JB[2],HJ; u0=JB[1]; d=nrm(b-a); Lf=np.linalg.norm(b-a); up=nrm(np.cross(d,s_)); sd=np.cross(up,d); rows=[]; rng=np.random.default_rng(5); ph=rng.uniform(0,6.28,12); prof=[]
    for t in np.linspace(-.62,.80,46): prof.append((t,None))
    cuff=.80; pts=[(t,0) for t in np.linspace(-.62,cuff,44)]+[(cuff+.012,.004),(cuff+.016,.010),(cuff+.008,.0135),(cuff-.03,.0145),(cuff-.09,.0145),(cuff-.17,.0145),(cuff-.185,.012),(cuff-.187,.004)]
    P=[];U=[];W=[];nu=36; acc_=0; last=None
    for t,ex in pts:
        if t>=0: c=a+(b-a)*t; dd=d
        else: e=nrm(u0-a); c=a+e*(-t)*Lf; dd=-e
        fat=.052+(.0385-.052)*np.clip(t,0,1)**.8 if t>=0 else .052+.012*min(1,-t*1.4); bend=np.exp(-(t/.12)**2)
        upp=nrm(np.cross(dd,s_)); sdd=np.cross(upp,dd)
        if last is not None: acc_+=np.linalg.norm(c-last)+abs(ex-lex)
        last=c; lex=ex
        for i in range(nu+1):
            th=i/nu*2*np.pi; wr=(.0035*np.sin(t*46+2*np.sin(th+ph[0])+ph[1])*(1-.6*(t>cuff-.2))+.0028*np.sin(t*21+3*np.sin(th*1+ph[2]))+.0015*np.sin(th*3+t*30)); r=(fat+.006+ex+wr*(0.35 if ex>0 else 1))*(1+.05*np.cos(th*2)); P.append(c+(upp*np.cos(th)+sdd*np.sin(th)*.94)*r); U.append((i/nu*.30*4,acc_*4)); w=np.zeros(len(BN)); k=np.clip(.5+t*4.5,0,1); w[2]=k; w[1]=1-k; W.append(w)
    F=[]; n=nu+1
    for j in range(len(pts)-1):
        for i in range(nu): q=j*n+i; F.append([q,q+1,q+n+1,q+n])
    me=bpy.data.meshes.new('sl'); me.from_pydata([(p[0],-p[2],p[1]) for p in P],[],F); uv=me.uv_layers.new(name='uv'); c=0
    for f in F:
        for i in f: uv.data[c].uv=U[i]; c+=1
    o=bpy.data.objects.new('sl',me); bpy.context.scene.collection.objects.link(o); W=np.array(W)
    for j,b_ in enumerate(BN):
        g=o.vertex_groups.new(name=b_)
        for i in np.nonzero(W[:,j]>.004)[0]: g.add([int(i)],float(W[i,j]),'REPLACE')
    me.materials.append(bpy.data.materials.new('a')); me.materials.append(bpy.data.materials.new('b')); me.polygons.foreach_set('material_index',np.ones(len(F),np.int32)); return o
def sleevetex():
    t=TX+'knitted_fleece/'; rd=lambda n: np.asarray(Image.open(t+n).convert('RGB').resize((512,512),Image.LANCZOS)).astype(np.float32)/255; a=rd('Diffuse.jpg'); l=a@np.array([.3,.59,.11],np.float32); l=l/l.mean(); ao=rd('AO.jpg')[...,0]; alb=np.clip(l[...,None]*np.array([.46,.41,.325])*(.55+.45*ao[...,None]),0,1); n=rd('nor_gl.jpg'); ro=rd('Rough.jpg')[...,0]
    Image.fromarray((np.dstack([alb,.5+.5*ao]).clip(0,1)*255).astype(np.uint8),'RGBA').save(OUT+'arm1_a.png'); Image.fromarray((np.dstack([n[...,0],n[...,1],np.maximum(ro,.8),np.ones_like(l)]).clip(0,1)*255).astype(np.uint8),'RGBA').save(OUT+'arm1_n.png')
# --- poses: degrees of flexion (mcp,pip,dip), spread, thumb rotations in the hand frame (about f, s, p)
def pose(cur,spread=(0,0,0,0),thumb=((0,0,0),(0,0,0),(0,0,0))):
    L=np.tile([0,0,0,1.],(len(BN),1)); q=lambda ax,deg: np.array([*(nrm(ax)*np.sin(np.radians(deg)/2)),np.cos(np.radians(deg)/2)])
    for i,(c,sp) in enumerate(zip(cur,spread)):
        b=4+3*i; d=nrm(JB[b+1]-JB[b]); ax=nrm(s_-d*(s_@d)); ax2=nrm(np.cross(d,ax))
        for k in range(3): L[b+k]=q(ax,c[k])
        L[b]=qmul(q(p_,sp),L[b])
    for k in range(3):
        a,b,c=thumb[k]; L[16+k]=qmul(qmul(q(f_,a),q(s_,b)),q(p_,c))
    return L
POSES={
 'fist':   pose([(62,72,45),(66,74,46),(70,74,46),(74,72,44)],(2,0,-3,-6),((-34,26,8),(0,16,26),(0,14,34))),
 'trigger':pose([(24,38,22),(64,76,46),(69,76,46),(73,74,44)],(3,0,-3,-6),((-36,22,6),(0,14,24),(0,10,24))),
 'cradle': pose([(36,46,28),(38,48,28),(42,48,28),(46,46,28)],(3,0,-2,-5),((-30,4,-6),(0,8,10),(0,6,12))),
 'pinch':  pose([(48,58,30),(52,62,32),(64,70,42),(70,70,42)],(2,0,-2,-4),((-46,30,4),(0,14,14),(0,10,14))),
 'open':   pose([(4,8,4),(6,10,5),(9,13,6),(12,14,7)],(5,0,-4,-9),((-6,4,-6),(0,2,2),(0,0,0))),
 'relax':  pose([(22,30,16),(27,34,18),(32,36,18),(36,36,18)],(3,0,-3,-6),((-16,10,0),(0,8,10),(0,6,10)))}
GP=HJ+f_*.080+p_*.034; GAX=nrm(s_+f_*.30)     # centre of a held handle and its axis (towards the thumb side)
def grip():
    y=GAX; z=nrm(f_-y*(f_@y)); x=np.cross(y,z); return m2q(np.stack([x,y,z],1))   # local +Y handle axis, +Z knuckles forward
def export(o):
    from raider import arrays_id
    r={}; NB=len(BN); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth(); me=o.data; W=np.zeros((len(me.vertices),NB),np.float32); gi=[BN.index(g.name) for g in o.vertex_groups]
    for v in me.vertices:
        for g in v.groups: W[v.index,gi[g.group]]+=g.weight
    d=arrays_id(o); w=W[d['vid']]; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-6); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); lay=np.zeros(len(d['pos']),np.uint8); lay[d['idx'].reshape(-1,3).ravel()]=np.repeat(d['mat'],3)
    r.update(pos0=d['pos'],nrm0=d['nrm'],uv0=d['uv'],idx0=d['idx'],lay0=lay,ji0=top.astype(np.uint8),jw0=q.astype(np.uint8)); np.savez_compressed(OUT+'arm.npz',**r,names=np.array(BN),par=np.array(PAR),J=JB,T=TB,grip_p=GP,grip_q=grip(),**{'pose_'+k:v for k,v in POSES.items()}); print('arm tris',len(d['idx'])//3,'verts',len(d['pos']))
def preview():
    d=np.load(OUT+'arm.npz'); ims=[]
    for n in POSES:
        L=d['pose_'+n]; G,P=fk(PAR,JB,L,None,-9); V=skin(d['pos0'],d['ji0'],d['jw0'],JB,G,P)
        for vw in (0,1):
            reset(); me=bpy.data.meshes.new('m'); T=d['idx0'].reshape(-1,3); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); u=me.uv_layers.new(name='uv'); u.data.foreach_set('uv',d['uv0'][T.ravel()].ravel()); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
            for l in range(2):
                m=bpy.data.materials.new(f'{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+f'arm{l}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6; me.materials.append(m)
            me.polygons.foreach_set('material_index',d['lay0'][T[:,0]].astype(np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(T),bool)); me.update()
            if n!='open':
                rad={'cradle':.024}.get(n,.0155); bpy.ops.mesh.primitive_cylinder_add(radius=rad,depth=.34); cy=bpy.context.object; ax=Vector((GAX[0],-GAX[2],GAX[1])); cy.rotation_euler=ax.to_track_quat('Z','Y').to_euler(); g=GP+(p_*.010 if n=='cradle' else 0); cy.location=(g[0],-g[2],g[1])
            c=HJ+f_*.07; side=(p_*.8-f_*.1+s_*.55) if vw==0 else (-p_*.6+s_*.7+f_*.15); side=nrm(side); loc=c+side*.62; cam_look((loc[0],-loc[2],loc[1]),(c[0],-c[2],c[1]),lens=52); q=f'{S}prev/_h{n}{vw}.png'; render(q,330,330,samples=10,sunrot=(.4,.5,.3)); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),n,fill=(255,255,0)); ims.append(im); os.remove(q)
    sh=Image.new('RGB',(330*6,330*2))
    for i,im in enumerate(ims): sh.paste(im,((i//2)*330,(i%2)*330))
    sh.save(S+'prev/hands.jpg',quality=88)
if __name__=='__main__':
    a=sys.argv[1:]
    if 'mesh' in a: reset(); sleevetex(); o=join([mesh(),sleeve()]); export(o)
    if 'poses' in a: d=dict(np.load(OUT+'arm.npz')); d.update({'pose_'+k:v for k,v in POSES.items()},grip_p=GP,grip_q=grip()); np.savez_compressed(OUT+'arm.npz',**d)
    if 'prev' in a: preview()
