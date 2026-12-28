# the person's wolf (wolf-with-animations.zip) -> game mesh, own clips + bite/howl/death borrowed from the CC0 fox rig
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *; from fbx6 import Fbx
from raider import arrays_id
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
OUT=S+'out/char/'; W0=S+'src/userwolf/'; f=Fbx(W0+'source/2557eaffc6624bbe92ac201f9ba4953d.fbx.fbx'); SC=1.62; c1=f.clus['Wolf1']; GY=None
order=[]
def add(n):
    if n in order or n not in c1: return
    p=f.par.get(n); add(p); order.append(n)
for n in c1: add(n)
names=['Root']+order; par=[-1]+[names.index(f.par[n]) if f.par.get(n) in names else 0 for n in order]; feet=min(c1[b][3][1,3] for b in order)
raw=np.concatenate([(lambda P: np.stack([P[:,0],P[:,2]+.0019,-P[:,1]],1))(f.mesh(n)[0]) for n in('Wolf1','Wolf3')]); GY=raw[:,1].min(); J=np.array([[0,0,0]]+[c1[n][3][:3,3] for n in order]); J[1:,1]-=GY; J*=SC
def obj(mesh,lay,uvf=None):
    P,F,uv,ui,mi=f.mesh(mesh); G=f.pose('01_Run',0)[mesh] if False else np.eye(4); t=np.array(f.models[mesh]['T']); Q=np.stack([P[:,0],P[:,2]+t[2],-P[:,1]],1); Q[:,1]-=GY; Q*=SC; me=bpy.data.meshes.new(mesh); me.from_pydata([(p[0],-p[2],p[1]) for p in Q],[],F); u=me.uv_layers.new(name='uv'); k=0; UV=uv[ui]
    for a,fc in enumerate(F):
        for v in fc: q=UV[k]; u.data[k].uv=q if uvf is None else uvf(Q[v],q,mi[a]); k+=1
    o=bpy.data.objects.new(mesh,me); bpy.context.scene.collection.objects.link(o)
    for b,(ix,w,_,_) in f.clus[mesh].items():
        if b in names:
            g=o.vertex_groups.new(name=b)
            for i,x in zip(ix,w): g.add([int(i)],float(x),'REPLACE')
    for l in range(3): me.materials.append(bpy.data.materials.get(f'L{l}') or bpy.data.materials.new(f'L{l}'))
    me.polygons.foreach_set('material_index',np.full(len(F),lay,np.int32)); me.update(); return o
def mesh():
    reset(); P,F,uv,ui,mi=f.mesh('Wolf3'); t=f.models['Wolf3']['T']; Q=np.stack([P[:,0],P[:,2]+t[2]-GY,-P[:,1]],1)*SC; ev=np.unique([v for a,fc in enumerate(F) if mi[a]==1 for v in fc]); ce={s:Q[[i for i in ev if Q[i,0]*s>0]].mean(0) for s in(1,-1)}; R=max(np.linalg.norm(Q[i]-ce[1 if Q[i,0]>0 else -1]) for i in ev); print('eyes',ce[1].round(3),'r',round(R,4))
    def misc(p,q,m):   # layer 2 atlas: claws left bottom, teeth right bottom, eye top left
        if m==1: s=1 if p[0]>0 else -1; ax=nrm(np.array([.72*s,.10,.68])); d=nrm(p-ce[s]); r=np.arccos(np.clip(d@ax,-1,1))/np.pi; e1=nrm(np.cross([0,1,0],ax)); e2=np.cross(ax,e1); a=np.arctan2(d@e2,d@e1); return .25+.24*r*np.cos(a),.75+.24*r*np.sin(a)
        if m==0: return .02+.46*(q[0]%1),.02+.46*(q[1]%1)
        return .52+.46*(q[0]%1),.02+.46*(q[1]%1)
    body=obj('Wolf1',0); fur=obj('Wolf2',1); mis=obj('Wolf3',2,misc); r={}; nb=len(names)
    def col(P,N,lay,W):
        L=lambda *a: sum(W[:,names.index(n)] for n in a if n in names); fl=np.full(len(P),.030); hd=L('Kopf','Kopf_002','Unterkiefer','Mauloben','Maulunten','MundW_L','MundW_R','Braun_O_L','Braun_O_R','aug_lied_O_L','aug_lied_O_R','aug_lied_U_L','aug_lied_U_R'); z=P[:,2]; fl=fl*(1-hd)+.010*hd; ear=L('Ohr_L','Ohr_R'); fl=np.where(ear>.4,.006,fl); y=P[:,1]; leg=np.clip((.40-y)/.12,0,1); fl=fl*(1-leg)+.007*leg; tl=L('Schwanz_001','Schwanz_002','Schwanz_003'); fl=fl*(1-tl)+.040*tl; nk=L('Hals','Hals_fett'); fl+=nk*.012; muz=(z>z.max()-.13); fl=np.where(muz,.002,fl); fl=np.where(lay>0,0,fl); return np.concatenate([np.ones((len(P),3)),(fl/.06)[:,None]],1)
    lod=[]
    sb=body.copy(); sb.data=body.data.copy(); bpy.context.scene.collection.objects.link(sb); m=sb.modifiers.new('s','SUBSURF'); m.levels=1; m.uv_smooth='PRESERVE_BOUNDARIES'; apply_mod(sb,m); lod.append([sb,fur,mis]); lb=body.copy(); lb.data=body.data.copy(); bpy.context.scene.collection.objects.link(lb); decimate(lb,560); lod+= [[body,fur,mis],[lb]]
    for k,L in enumerate(lod):
        parts=[]
        for o in L:
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth(); W=np.zeros((len(o.data.vertices),nb),np.float32); gi=[names.index(g.name) for g in o.vertex_groups]
            for v in o.data.vertices:
                for g in v.groups: W[v.index,gi[g.group]]+=g.weight
            d=arrays_id(o); w=W[d['vid']]; w[w.sum(1)<1e-4,names.index('Brust')]=1; w/=w.sum(1,keepdims=True); lay=np.zeros(len(d['pos']),np.uint8); lay[d['idx'].reshape(-1,3).ravel()]=np.repeat(d['mat'],3); top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=ww.sum(1,keepdims=True); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); parts.append(dict(pos=d['pos'],nrm=d['nrm'],uv=d['uv'],lay=lay,col=col(d['pos'],d['nrm'],lay,w).astype(np.float32),ji=top.astype(np.uint8),jw=q.astype(np.uint8),idx=d['idx'].astype(np.int64)))
        off=0; I=[]
        for p in parts: I.append(p.pop('idx')+off); off+=len(p['pos'])
        r.update({q+str(k):np.concatenate([p[q] for p in parts]) for q in parts[0]}); r[f'idx{k}']=np.concatenate(I).astype(np.uint32); print('lod',k,len(r[f'idx{k}'])//3)
    return r
def clips():
    out={}; ti=names.index; RL=[np.eye(3)]+[c1[n][3][:3,:3] for n in order]
    def bake(T,L,TR,c,fps,loop=0):
        L=nrm(np.array(L)); TR=np.array(TR)
        if loop:
            n=loop; w=np.linspace(0,1,n)[:,None,None]; w=w*w*(3-2*w); L[-n:]=np.where((L[-n:]*L[0]).sum(-1,keepdims=True)<0,-L[-n:],L[-n:]); L[-n:]=nrm(L[-n:]*(1-w)+L[0]*w); TR[-n:]=TR[-n:]*(1-w)+TR[0]*w
        L=quatfix(L); out['q_'+c]=np.round(L*32767).astype(np.int16); out['h_'+c]=TR[:,1].astype(np.float32); mv=[b for b in range(2,len(names)) if np.ptp(TR[:,b],axis=0).max()>.0015 or np.abs(TR[:,b].mean(0)-(J[b]-J[par[b]])).max()>.002]; out['tb_'+c]=np.array(mv,np.int32); out['tv_'+c]=TR[:,mv].astype(np.float32); out['f_'+c]=np.float32(fps); print(c,len(L),'free bones',len(mv))
    for tk,c,fps,rng,loop in(('01_Run','run',24,None,0),('02_walk','walk',24,None,0),('03_creep','sneak',24,None,0),('04_Idle','idle',8,(0,41.6),10),('05_site','sit',10,None,0)):
        T0=max(max(q['RX'][0]) for q in f.takes[tk].values() if 'RX' in q); a=min(min(q['RX'][0]) for q in f.takes[tk].values() if 'RX' in q); a,b=(a,T0) if rng is None else rng; n=max(3,int(round((b-a)*fps))+1); Ls=[];Ts=[]
        for t in np.linspace(a,b,n):
            G=f.pose(tk,t); R=[np.eye(3)];p=[np.zeros(3)]
            for i,nm in enumerate(order): R.append(G[nm][:3,:3]@np.linalg.inv(RL[i+1])); q=G[nm][:3,3].copy(); q[1]-=GY; p.append(q*SC)
            Q=[m2q(x) for x in R]; Ls.append([Q[i] if par[i]<0 else qmul(qinv(Q[par[i]]),Q[i]) for i in range(len(Q))]); Ts.append([p[i] if par[i]<=0 else R[par[i]].T@(p[i]-p[par[i]]) for i in range(len(Q))])
        bake(None,Ls,Ts,c,(n-1)/(b-a),loop)
    M={'Becken':'hips','Bauch':'spine_1','Bauch_001':'spine_2','Brust':'spine_3','Hals':'spine_5','Kopf_002':'head','Kopf':'head','Unterkiefer':'mouth','Schwanz':'tail_1','Schwanz_001':'tail_2','Schwanz_002':'tail_3','Schwanz_003':'tail_4'}
    for s_,q in(('L','l'),('R','r')): M.update({f'Schalterplatte_{s_}':f'front_leg_shoulder_{q}',f'Oberarm_{s_}':f'front_leg_upper_{q}',f'Unterarm_{s_}':f'front_leg_lower_{q}',f'Vorderpfote_{s_}':f'front_leg_ankle_{q}',f'Oberschenkel_{s_}':f'back_leg_upper_{q}',f'Unterschenkel_{s_}':f'back_leg_lower_{q}',f'Pfote1_{s_}':f'back_leg_ankle_{q}',f'Pfote2_{s_}':f'back_leg_foot_{q}'})
    for c in('bite','death','howl','trot','sleep','idle-alert'):
        s=Src(C+f'fox__animations__{c}.glb'); si={x:i for i,x in enumerate(s.names)}; R0,P0=s.rest(); tt,TT,RR=s.clip(24); GR,GP=s.glob(TT,RR); F=len(tt); G=np.zeros((F,len(names),4)); G[:,0]=[0,0,0,1]
        for i,nm in enumerate(names):
            if i==0: continue
            G[:,i]=qmul(GR[:,si[M[nm]]],np.repeat(qinv(R0[si[M[nm]]])[None],F,0)) if nm in M else G[:,par[i]]
        L=np.stack([G[:,i] if par[i]<0 else qmul(qinv(G[:,par[i]]),G[:,i]) for i in range(len(names))],1); ks=J[1][1]/P0[si['hips']][1]; hip=J[1]+(GP[:,si['hips']]-P0[si['hips']])*ks; TR=np.repeat((J-J[[max(p,0) for p in par]])[None],F,0); TR[:,1]=hip; st=2 if c in('sleep','idle-alert','howl') else 1; bake(None,L[::st],TR[::st],c,24/st)
    return out
def tex():
    a=np.asarray(Image.open(W0+'textures/wolf_col_5.jpg').convert('RGB').resize((2048,2048),Image.LANCZOS)).astype(np.float32)/255; bg=a.sum(2)<.06; bg=gaussian_filter(bg.astype(np.float32),2)>.4; ix=distance_transform_edt(bg,return_distances=False,return_indices=True); a=a[ix[0],ix[1]]; l=a.mean(2); h=l-gaussian_filter(l,6); gx=np.gradient(gaussian_filter(h,.7),axis=1); gy=np.gradient(gaussian_filter(h,.7),axis=0); sv=lambda x,n,s=None: (Image.fromarray((np.clip(x,0,1)*255+.5).astype(np.uint8),'RGBA') if s is None else Image.fromarray((np.clip(x,0,1)*255+.5).astype(np.uint8),'RGBA').resize((s,s),Image.LANCZOS)).save(OUT+n)
    one=np.ones((2048,2048),np.float32); sv(np.dstack([a,one]),'wolf0_a.png'); sv(np.dstack([.5-gx*4,.5+gy*4,np.full_like(l,.82),one]),'wolf0_n.png',1024)
    c=np.asarray(Image.open(W0+'textures/Fur_Col_20.png').convert('RGB').resize((2048,2048),Image.LANCZOS)).astype(np.float32)/255; al=np.asarray(Image.open(W0+'textures/Fur_Alpha_3.png').convert('L').resize((2048,2048),Image.LANCZOS)).astype(np.float32)/255; ix=distance_transform_edt(al<.55,return_distances=False,return_indices=True); c=c[ix[0],ix[1]]; sv(np.dstack([c*1.15,al]),'wolf1_a.png'); l=c.mean(2); gx=np.gradient(gaussian_filter(l,1),axis=1); sv(np.dstack([.5-gx*4,np.full_like(l,.5),np.full_like(l,.85),one]),'wolf1_n.png',1024)
    N=1024; m=np.zeros((N,N,3),np.float32)+np.array([.05,.045,.04]); y,x=np.mgrid[0:N,0:N]/N; r=np.hypot(x-.25,y-.25)/.24; th=np.arctan2(y-.25,x-.25); iris=np.array([.62,.40,.10])*(.65+.35*np.sin(th*46+np.sin(th*17)*2)[...,None]*.5+.2*(1-np.clip(r/.30,0,1))[...,None]); e=np.where((r<.105)[...,None],.01,np.where((r<.30)[...,None],iris,np.where((r<.335)[...,None],.03,np.array([.32,.26,.20])))); q=(x<.5)&(y<.5); m[q]=e[q]; t=(x>.5)&(y>.5); m[t]=[.66,.60,.48]; ro=np.where(q,.08,np.where(t,.35,.45)); m=gaussian_filter(m,(1.2,1.2,0)); sv(np.dstack([m,np.ones((N,N))]),'wolf2_a.png'); sv(np.dstack([np.full((N,N),.5),np.full((N,N),.5),ro,np.ones((N,N))]),'wolf2_n.png')
if __name__=='__main__':
    if 'tex' in sys.argv: tex()
    if 'mesh' in sys.argv: r=mesh(); o=clips(); np.savez_compressed(OUT+'wolf.npz',**r,**o,names=np.array(names),par=np.array(par),J=J); print('wolf bones',len(names),'size',r['pos0'].min(0).round(2),r['pos0'].max(0).round(2))
