# first person arm cut from the person's own character: bare arm + elbow pad, with the finger pose library
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
OUT=S+'out/char/'; d=np.load(OUT+'hero.npz'); NM=[str(x) for x in d['names']]
BN=['clavicle_r','upperarm_r','lowerarm_r','hand_r']+[f'{f}_0{k}_r' for f in('index','middle','ring','pinky','thumb') for k in(1,2,3)]; ix=[NM.index(n) for n in BN]; JB=d['J'][ix]; TB=d['T'][ix]; PAR=[-1,0,1,2]+sum([[3,4+3*i,5+3*i] for i in range(5)],[])
HJ=JB[3]; f_=nrm(JB[BN.index('middle_01_r')]-HJ); s_=JB[4]-JB[BN.index('pinky_01_r')]; s_=nrm(s_-f_*(s_@f_)); p_=np.cross(s_,f_)
def cut():
    P,N,UV,LY,JI,JW=[d[k+'0'] for k in('pos','nrm','uv','lay','ji','jw')]; T=d['idx0'].reshape(-1,3); W=np.zeros((len(P),len(NM)),np.float32)
    for k in range(4): np.add.at(W,(np.arange(len(P)),JI[:,k]),JW[:,k]/255.)
    a=W[:,ix].sum(1); shoulder=JB[1]; ax=nrm(JB[2]-JB[1]); t=((P-shoulder)@ax)/np.linalg.norm(JB[2]-JB[1]); arm=(a>.6)&((t>.12)|(W[:,ix[2:]].sum(1)>.4))&(LY<2)&(P[:,0]<-.15); F=T[arm[T].all(1)]; w=W[:,ix]
    # pack the skin and pad charts of the arm into one 1024 tile each
    src=[np.asarray(Image.open(OUT+f'hero{l}_a.png').convert('RGB')).astype(np.float32)/255 for l in(0,1)]; nsrc=[np.asarray(Image.open(OUT+f'hero{l}_n.png')).astype(np.float32)/255 for l in(0,1)]
    res={}; uvn=UV.copy(); rng=np.random.default_rng(4)
    for l in(0,1):
        G=F[LY[F[:,0]]==l]; par={}
        def fd(x):
            while par.setdefault(x,x)!=x: par[x]=par[par[x]]; x=par[x]
            return x
        key={}; 
        for f in G:
            k=[key.setdefault((round(float(UV[i,0]),5),round(float(UV[i,1]),5)),i) for i in f]
            for q in k[1:]: par[fd(q)]=fd(k[0])
            for i,q in zip(f,k): par[fd(i)]=fd(q)
        g={}
        for f in G: g.setdefault(fd(f[0]),[]).append(f)
        isl=[np.unique(np.array(q)) for q in g.values()]; bb=[(UV[q].min(0),UV[q].max(0)) for q in isl]; od=sorted(range(len(isl)),key=lambda i:-(bb[i][1]-bb[i][0])[1])
        def place(k):
            x=y=6; rh=0; pos={}
            for i in od:
                sz=(bb[i][1]-bb[i][0])*2048*k+10
                if x+sz[0]>1018: x=6; y+=rh; rh=0
                if sz[0]>1012 or y+sz[1]>1018: return None
                pos[i]=(int(x),int(y)); x+=np.ceil(sz[0]); rh=max(rh,np.ceil(sz[1]))
            return pos
        lo,hi=.05,3.
        for _ in range(18):
            m=(lo+hi)/2
            if place(m): lo=m
            else: hi=m
        k=lo; pos=place(k); A=np.zeros((1024,1024,3),np.float32)+src[l].reshape(-1,3)[::997].mean(0); Nn=np.zeros((1024,1024,4),np.float32)+np.array([.5,.5,.6,1]); im=Image.fromarray((src[l]*255).astype(np.uint8)); nm=Image.fromarray((nsrc[l]*255).astype(np.uint8)); print('layer',l,'charts',len(isl),'scale',round(k,2))
        for i,q in enumerate(isl):
            a0,b0=bb[i]; X,Y=pos[i]; pad=4/k; box=(a0[0]*2048-pad,(1-b0[1])*2048-pad,b0[0]*2048+pad,(1-a0[1])*2048+pad); w_=max(2,int((box[2]-box[0])*k)); h_=max(2,int((box[3]-box[1])*k)); w_=min(w_,1024-X); h_=min(h_,1024-Y)
            A[Y:Y+h_,X:X+w_]=np.asarray(im.transform((w_,h_),Image.EXTENT,box,Image.BICUBIC)).astype(np.float32)/255; Nn[Y:Y+h_,X:X+w_]=np.asarray(nm.transform((w_,h_),Image.EXTENT,tuple(c/2 for c in box),Image.BICUBIC)).astype(np.float32)/255
            u=UV[q]; uvn[q,0]=(X+(u[:,0]*2048-box[0])*w_/(box[2]-box[0]))/1024; uvn[q,1]=1-(Y+((1-u[:,1])*2048-box[1])*h_/(box[3]-box[1]))/1024
        if l==0:  # skin micro detail: pores, faint mottling and weathering that the 2k body map cannot hold up close
            f1=gaussian_filter(rng.normal(size=(1024,1024)),1.0,mode='wrap'); f1/=f1.std(); f2=gaussian_filter(rng.normal(size=(1024,1024)),(1.2,3.6),mode='wrap'); f2/=f2.std(); f3=gaussian_filter(rng.normal(size=(1024,1024)),16,mode='wrap'); f3/=f3.std()
            A*=(1+.018*f1+.020*f2)[...,None]; A*=1-np.clip(f3,0,2)[...,None]*np.array([.02,.045,.05]); h=f1*.35+f2*.55; Nn[...,0]-=np.gradient(h,axis=1)*.055; Nn[...,1]+=np.gradient(h,axis=0)*.055; Nn[...,2]=np.clip(Nn[...,2]*.9+.03*f1-.02*f3,.38,.8)
        Image.fromarray((np.clip(np.dstack([A,np.ones((1024,1024))]),0,1)*255+.5).astype(np.uint8),'RGBA').save(OUT+f'arm{l}_a.png'); Image.fromarray((np.clip(Nn,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUT+f'arm{l}_n.png')
    od=[]; seen={}
    for i in F.ravel():
        if i not in seen: seen[i]=len(od); od.append(i)
    od=np.array(od); I=np.array([seen[i] for i in F.ravel()],np.uint32); w=w[od]; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=ww.sum(1,keepdims=True); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1)
    np.savez_compressed(OUT+'arm.npz',pos0=P[od],nrm0=N[od],uv0=uvn[od].astype(np.float32),lay0=LY[od],idx0=I,ji0=top.astype(np.uint8),jw0=q.astype(np.uint8),names=np.array(BN),par=np.array(PAR),J=JB,T=TB,grip_p=GP,grip_q=grip(),**{'pose_'+k:v for k,v in POSES.items()}); print('arm tris',len(I)//3,'verts',len(od))
def pose(cur,spread=(0,0,0,0),thumb=((0,0,0),(0,0,0),(0,0,0))):
    L=np.tile([0,0,0,1.],(len(BN),1)); q=lambda ax,deg: np.array([*(nrm(ax)*np.sin(np.radians(deg)/2)),np.cos(np.radians(deg)/2)])
    for i,(c,sp) in enumerate(zip(cur,spread)):
        b=4+3*i; e=nrm(JB[b+1]-JB[b]); ax=nrm(s_-e*(s_@e))
        for k in range(3): L[b+k]=q(ax,c[k])
        L[b]=qmul(q(p_,sp),L[b])
    for k in range(3):
        a,b,c=thumb[k]; L[16+k]=qmul(qmul(q(f_,a),q(s_,b)),q(p_,c))
    return L
POSES={
 'fist':   pose([(52,62,40),(54,64,42),(56,64,42),(58,62,40)],(3,0,-3,-6),((-40,18,4),(0,16,22),(0,14,30))),
 'trigger':pose([(14,30,18),(54,64,42),(56,64,42),(58,62,40)],(3,0,-3,-6),((-42,14,4),(0,14,20),(0,10,22))),
 'cradle': pose([(30,40,24),(32,42,24),(34,42,24),(38,40,24)],(3,0,-2,-5),((-34,0,-6),(0,8,8),(0,6,10))),
 'pinch':  pose([(42,50,26),(46,54,28),(56,62,38),(60,62,38)],(2,0,-2,-4),((-52,24,2),(0,14,12),(0,10,12))),
 'open':   pose([(-4,2,2),(-2,4,3),(0,6,4),(3,8,5)],(6,0,-5,-10),((-6,2,-8),(0,0,0),(0,0,0))),
 'relax':  pose([(16,24,14),(20,28,15),(24,30,15),(28,30,15)],(3,0,-3,-6),((-18,6,-2),(0,8,8),(0,6,8)))}
HL=np.linalg.norm(JB[BN.index('middle_01_r')]-HJ); GP=HJ+f_*(HL*.92)+p_*.030; GAX=nrm(s_+f_*.30)
def grip():
    y=GAX; z=nrm(f_-y*(f_@y)); x=np.cross(y,z); return m2q(np.stack([x,y,z],1))
def preview():
    e=np.load(OUT+'arm.npz'); ims=[]
    for n in POSES:
        L=POSES[n]; G,P=fk(PAR,JB,L,None,-9); V=skin(e['pos0'],e['ji0'],e['jw0'],JB,G,P)
        for vw in (0,1):
            reset(); me=bpy.data.meshes.new('m'); T=e['idx0'].reshape(-1,3); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); u=me.uv_layers.new(name='uv'); u.data.foreach_set('uv',e['uv0'][T.ravel()].ravel()); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
            for l in range(2):
                m=bpy.data.materials.new(f'{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+f'arm{l}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6; me.materials.append(m)
            me.polygons.foreach_set('material_index',e['lay0'][T[:,0]].astype(np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(T),bool)); me.update()
            if n!='open':
                rad={'cradle':.022}.get(n,.0145); bpy.ops.mesh.primitive_cylinder_add(radius=rad,depth=.32); cy=bpy.context.object; ax=Vector((GAX[0],-GAX[2],GAX[1])); cy.rotation_euler=ax.to_track_quat('Z','Y').to_euler(); g=GP+(p_*.008 if n=='cradle' else 0); cy.location=(g[0],-g[2],g[1])
            c=HJ+f_*.05; side=nrm((p_*.8-f_*.1+s_*.55) if vw==0 else (-p_*.6+s_*.7+f_*.15)); loc=c+side*.56; cam_look((loc[0],-loc[2],loc[1]),(c[0],-c[2],c[1]),lens=52); q=f'{S}prev/_h{n}{vw}.png'; render(q,330,330,samples=8,sunrot=(.4,.5,.3)); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),n,fill=(255,255,0)); ims.append(im); os.remove(q)
    sh=Image.new('RGB',(330*6,330*2)); [sh.paste(im,((i//2)*330,(i%2)*330)) for i,im in enumerate(ims)]; sh.save(S+'prev/hands.jpg',quality=88)
if __name__=='__main__': cut(); preview()
