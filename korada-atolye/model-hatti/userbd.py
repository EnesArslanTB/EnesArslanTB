# the person's bear and deer -> game meshes, clips, textures (same npz layout as the wolf)
from ufbx import *; from rawfbx import clusters
from raider import arrays_id
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
OUT=S+'out/char/'
CFG={'bear':dict(path=S+'src/userbear/inner/04_Bear.fbx',mesh='bear',len=2.35,lods=(1,0,650),sub=0),
     'deer':dict(path=S+'src/userdeer/source/deer.fbx',mesh='deer',height=2.12,lods=(1,0,420),sub=1)}
def inr(uv,rs): u,v=uv[:,0]%1,1-(uv[:,1]%1); k=np.zeros(len(uv),bool); [k.__ior__((u>a)&(u<c)&(v>b)&(v<d)) for a,b,c,d in rs]; return k
def furlen(kind,P,uv,W,names):
    L=lambda *a: sum(W[:,names.index(n)] for n in a if n in names); y,z=P[:,1],P[:,2]
    if kind=='bear':
        p='Bip01 '; f=np.full(len(P),.042); hd=L(p+'Head',p+'Ponytail1',p+'Ponytail2'); f=f*(1-hd)+.016*hd; f+=.014*L(p+'Neck',p+'Spine1'); lg=np.clip((.42-y)/.3,0,1); f=f*(1-lg)+.012*lg; f=np.where(z>z.max()-.17,.003,f); bad=inr(uv,[(.67,0,.86,.215),(.86,.11,1,.35),(0,.22,.055,.40),(0,.53,.13,.71),(.27,.695,.425,.83),(.26,.83,.52,1),(.52,.90,.80,.965)]); return np.where(bad,0,f)
    p='Bip001 '; f=np.full(len(P),.016); hd=L(p+'Head'); f=f*(1-hd)+.006*hd; f+=.026*L(p+'Neck',p+'Neck1')*np.clip((1.62-y)/.5,0,1); lg=np.clip((.75-y)/.35,0,1); f=f*(1-lg)+.004*lg; bad=inr(uv,[(.49,.03,.9,.26),(.0,.10,.05,.17),(.05,.75,.20,.89),(.85,.90,1,1)]); return np.where(bad,0,f)
def truebind(u,path):   # vertices placed by the file's own cluster matrices, moved into blender's rest space
    C=clusters(path); n=[k for k in C if k in u.names]; A=np.array([C[k][1][:3,3] for k in n]); B=np.array([u.rest[u.names.index(k)][:3,3] for k in n]); a0,b0=A.mean(0),B.mean(0); Uu,s_,Vt=np.linalg.svd((B-b0).T@(A-a0)); D=np.diag([1,1,np.sign(np.linalg.det(Uu@Vt))]); R=Uu@D@Vt; sc=(s_*np.diag(D)).sum()/((A-a0)**2).sum(); e=np.abs((A-a0)@R.T*sc+b0-B).max(); print('bind fit: scale',round(float(sc),5),'worst error',f'{e/np.ptp(B,axis=0).max():.1e}')
    T,L=C[n[0]][:2]; M=L@T; co=np.empty(len(u.ob.data.vertices)*3,np.float32); u.ob.data.vertices.foreach_get('co',co); co=co.reshape(-1,3)@M[:3,:3].T+M[:3,3]; return (co-a0)@R.T*sc+b0
def build(kind):
    c=CFG[kind]; u=U(c['path'],c['mesh']); V=truebind(u,c['path'])@AX.T; W0=weights(u,V); names=['Root']+u.names; par=[-1]+[p+1 for p in u.par]; R0=[np.eye(3)]; J=[np.zeros(3)]
    ext=V.max(0)-V.min(0); sc=c['len']/ext[2] if 'len' in c else c['height']/ext[1]; off=np.array([-(V[:,0].max()+V[:,0].min())/2,-V[:,1].min(),0.]); pel=next(i for i,n in enumerate(names) if n.endswith('Pelvis')); 
    for m in u.rest: Q,_=np.linalg.qr(np.eye(3)); r=AX@m[:3,:3]; r=r/np.linalg.norm(r,axis=0,keepdims=True); R0.append(r); J.append(AX@m[:3,3])
    J=np.array(J); mid=(J[pel]+J[[i for i,n in enumerate(names) if n.endswith('Neck')][0]])/2; off[2]=-mid[2]; J[1:]=(J[1:]+off)*sc; Vs=(V+off)*sc; print(kind,'scale',round(sc,4),'box',Vs.min(0).round(2),Vs.max(0).round(2))
    # mesh lods in our space through blender (z up there)
    me=u.ob.data.copy(); me.vertices.foreach_set('co',np.stack([Vs[:,0],-Vs[:,2],Vs[:,1]],1).astype(np.float32).ravel()); me.materials.clear(); me.materials.append(bpy.data.materials.new('L0')); me.polygons.foreach_set('material_index',np.zeros(len(me.polygons),np.int32)); me.update(); base=bpy.data.objects.new('base',me); bpy.context.scene.collection.objects.link(base)
    for g in u.ob.vertex_groups: base.vertex_groups.new(name=g.name)
    if not any(v.groups for v in me.vertices):
        for i,n in enumerate(u.names):
            g=base.vertex_groups.get(n) or base.vertex_groups.new(name=n)
            for v in np.nonzero(W0[:,i]>0)[0]: g.add([int(v)],float(W0[v,i]),'REPLACE')
    if len(me.uv_layers)>1: pass
    me.uv_layers[0].name='uv'; r={}
    def cp(): o=base.copy(); o.data=base.data.copy(); bpy.context.scene.collection.objects.link(o); return o
    def sub(o): m=o.modifiers.new('s','SUBSURF'); m.levels=1; m.uv_smooth='PRESERVE_BOUNDARIES'; apply_mod(o,m)
    L=[cp(),cp(),cp()]
    if kind=='deer': sub(L[0])
    else: decimate(L[1],1700)
    decimate(L[2],c['lods'][2])
    for k,o in enumerate(L):
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth(); nb=len(names); W=np.zeros((len(o.data.vertices),nb),np.float32); gi=[names.index(g.name) if g.name in names else 1 for g in o.vertex_groups]
        for v in o.data.vertices:
            for g in v.groups: W[v.index,gi[g.group]]+=g.weight
        d=arrays_id(o); w=W[d['vid']]; w[w.sum(1)<1e-4,pel]=1; w/=w.sum(1,keepdims=True); top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=ww.sum(1,keepdims=True); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); fl=furlen(kind,d['pos'],d['uv'],w,names)
        r.update({f'pos{k}':d['pos'],f'nrm{k}':d['nrm'],f'uv{k}':d['uv'],f'lay{k}':np.full(len(d['pos']),3 if kind=='bear' else 4,np.uint8),f'col{k}':np.concatenate([np.ones((len(d['pos']),3)),(fl/.06)[:,None]],1).astype(np.float32),f'ji{k}':top.astype(np.uint8),f'jw{k}':q.astype(np.uint8),f'idx{k}':d['idx'].astype(np.uint32)}); print('  lod',k,len(d['idx'])//3)
    out={}
    def tracks(G):  # blender global matrices [F,B,4,4] -> local quats + local offsets
        F=len(G); R=np.zeros((F,len(names),4)); R[:,0]=[0,0,0,1]; P=np.zeros((F,len(names),3))
        for f in range(F):
            for b in range(1,len(names)): m=G[f][b-1]; q=AX@m[:3,:3]; q=q/np.linalg.norm(q,axis=0,keepdims=True); R[f,b]=m2q(q@R0[b].T); P[f,b]=((AX@m[:3,3])+off)*sc
        return R,P
    def put(cn,R,P,fps,loop=0,inplace=True):
        R=R.copy(); P=P.copy(); F=len(R)
        if inplace: d=P[:,pel]-J[pel]; d[:,1]=0; k=min(9,F//2*2-1); d=np.stack([np.convolve(np.pad(d[:,i],k//2,mode='edge'),np.ones(k)/k,'valid') for i in range(3)],1); P[:,1:]-=(d if np.ptp(d,axis=0).max()>.35 else d.mean(0,keepdims=True))[:,None]
        L=np.zeros_like(R); T=np.zeros_like(P)
        for b in range(len(names)):
            p=par[b]
            if p<0: L[:,b]=R[:,b]; T[:,b]=J[b]
            else: L[:,b]=qmul(qinv(R[:,p]),R[:,b]); T[:,b]=qrot(qinv(R[:,p]),P[:,b]-P[:,p]) if p>0 else P[:,b]
        if loop:
            n=loop; w=np.linspace(0,1,n)[:,None,None]; w=w*w*(3-2*w); L[-n:]=np.where((L[-n:]*L[0]).sum(-1,keepdims=True)<0,-L[-n:],L[-n:]); L[-n:]=nrm(L[-n:]*(1-w)+L[0]*w); T[-n:]=T[-n:]*(1-w)+T[0]*w
        L=quatfix(L); mv=[b for b in range(2,len(names)) if np.ptp(T[:,b],axis=0).max()>.004 or np.abs(T[:,b].mean(0)-(J[b]-J[par[b]])).max()>.004]; out['q_'+cn]=np.round(L*32767).astype(np.int16); out['h_'+cn]=T[:,1].astype(np.float32); out['tb_'+cn]=np.array(mv,np.int32); out['tv_'+cn]=T[:,mv].astype(np.float32); out['f_'+cn]=np.float32(fps); print('  ',cn,F,'free',len(mv),'pelvis y',P[:,pel,1].min().round(2),P[:,pel,1].max().round(2))
    if kind=='bear':
        for a,cn,step,loop in(('walk','walk',1,0),('run_fast','run',1,0),('idle_01','idle',3,6),('idle_03','idle-alert',3,8),('idle_eat','eating',3,6),('attack_01','bite',1,0),('attack_02','slash',1.5,0),('roar','roar',1.5,0),('hit','hit',1,0),('death','death',2,0),('sleep','sleep',3,5),('butting_heads','rear',2,0)):
            x0,x1=u.acts[a].frame_range; fr=np.arange(x0,x1+.01,step); R,P=tracks(u.frames(a,fr)); put(cn,R,P,25/step*1.0,loop)
    else:
        fr=np.arange(1,528); R,P=tracks(u.frames('Take 001',fr)); D=lambda a,b: float((1-np.abs((R[a-1]*R[b-1]).sum(-1)))[1:].sum()+np.abs((P[a-1]-P[a-1][pel])-(P[b-1]-P[b-1][pel])).sum()*.3)
        def loopf(a0,a1,n0,n1): return min(((D(a,a+n),a,a+n) for a in range(a0,a1) for n in range(n0,n1)),key=lambda q:q[0])
        e,a,b=loopf(1,8,14,30); print('   run loop',a,b,round(e,3)); put('run',R[a-1:b],P[a-1:b],30,0); e,a,b=loopf(304,318,18,40); print('   walk loop',a,b,round(e,3)); put('walk',R[a-1:b],P[a-1:b],30,0)
        s=lambda a,b,st: slice(a-1,b,st); put('eating',R[s(39,80,2)],P[s(39,80,2)],15,4); put('idle',R[s(84,300,4)],P[s(84,300,4)],7.5,6); put('idle-alert',R[s(196,250,3)],P[s(196,250,3)],10,3)
        # headbutt and death are composed from the standing pose: rotations are given in world axes per chain
        S0=R[150].copy(); P0=P[150].copy(); ix=lambda n: names.index('Bip001 '+n); ch=[[j for j,p in enumerate(par) if p==b] for b in range(len(names))]
        def sub_(b): r_=[b]; [r_.extend(sub_(q)) for q in ch[b]]; return r_
        def turn(Rf,Pf,b,ax,deg):
            q=nrm(np.array([*(np.array(ax)*math.sin(math.radians(deg)/2)),math.cos(math.radians(deg)/2)])); o=Pf[b].copy()
            for j in sub_(b): Rf[j]=qmul(q,Rf[j]); Pf[j]=o+qrot(q,Pf[j]-o)
        def comp(n,fn): RR=[];PP=[]; [(lambda r_,p_: (fn(t,r_,p_),RR.append(r_),PP.append(p_)))(S0.copy(),P0.copy()) for t in np.linspace(0,1,n)]; return np.array(RR),np.array(PP)
        ss=lambda a,b,x: (lambda t: t*t*(3-2*t))(min(max((x-a)/(b-a),0),1))
        def butt(t,r_,p_): k=ss(0,.4,t)-ss(.62,1,t); h=ss(.38,.52,t)-ss(.6,.9,t); turn(r_,p_,ix('Neck'),(1,0,0),46*k-26*h); turn(r_,p_,ix('Head'),(1,0,0),34*k-16*h); p_[1:,2]+=.24*h-.08*k; p_[1:,1]-=.03*k
        def die(t,r_,p_):
            f=ss(.05,.62,t); g=ss(.0,.35,t); 
            for sd,a_ in(('L',1),('R',.7)): turn(r_,p_,ix(sd+' UpperArm'),(1,0,0),-38*g*a_); turn(r_,p_,ix(sd+' Forearm'),(1,0,0),74*g*a_*(1-.35*f)); turn(r_,p_,ix(sd+' Thigh'),(1,0,0),30*g*a_); turn(r_,p_,ix(sd+' Calf'),(1,0,0),-34*g*a_)
            turn(r_,p_,ix('Neck'),(1,0,0),30*g-24*f); turn(r_,p_,ix('Neck'),(0,0,1),-20*f); o=np.array([.30,0,0]); q=nrm(np.array([0,0,math.sin(math.radians(-86*f)/2),math.cos(math.radians(-86*f)/2)])); hh=p_[pel].copy(); r_[1:]=qmul(np.repeat(q[None],len(names)-1,0),r_[1:]); p_[1:]=hh+qrot(np.repeat(q[None],len(names)-1,0),p_[1:]-hh); p_[1:,1]-=(hh[1]-.30)*f; [turn(r_,p_,ix(n_),(0,0,1),d_*f) for n_,d_ in(('Neck',20),('Neck1',26),('Head',30))]; turn(r_,p_,ix('Neck'),(1,0,0),-10*f); bounce=math.sin(min(max((t-.62)/.2,0),1)*math.pi)*.03; p_[1:,1]+=bounce
        a,b=comp(26,butt); put('headbutt',a,b,26,0,False); a,b=comp(34,die); put('death',a,b,26,0,False); h_=lambda t,r_,p_: (lambda k: (turn(r_,p_,ix('Neck'),(1,0,0),-18*k),turn(r_,p_,ix('Neck'),(0,1,0),16*k),p_[1:].__setitem__((slice(None),1),p_[1:,1]-.05*k)))(math.sin(t*math.pi)); a,b=comp(10,h_); put('hit',a,b,25,0,False)
    np.savez_compressed(OUT+kind+'.npz',**r,**out,names=np.array(names),par=np.array(par),J=J)
def tex():
    sv=lambda x,n: Image.fromarray((np.clip(x,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUT+n); rg=np.random.default_rng(5)
    for kind,f in(('bear',S+'src/userbear/textures/bear.png'),('deer',S+'src/userdeer/textures/deer.png')):
        a=np.asarray(Image.open(f).convert('RGB').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255
        if kind=='deer':
            bg=gaussian_filter((a.sum(2)<.10).astype(np.float32),2)>.35; ix_=distance_transform_edt(bg,return_distances=False,return_indices=True); a=a[ix_[0],ix_[1]]; g=a.mean(2,keepdims=True); a=np.clip(g+(a-g)*.82,0,1)*np.array([.98,1.0,1.03])   # the painted coat is very orange: a little calmer
        else: a=np.clip(a+(a-gaussian_filter(a,(1.6,1.6,0)))*.7,0,1)
        n=rg.normal(size=(1024,1024)); st=gaussian_filter(n,(1.1,5))/gaussian_filter(n,(1.1,5)).std(); st2=gaussian_filter(rg.normal(size=(1024,1024)),(9,9)); st2/=st2.std(); a=a*(1+.05*st+.03*st2)[...,None]; l=a.mean(2)+.02*st; h=gaussian_filter(l-gaussian_filter(l,7),.7); gx=np.gradient(h,axis=1); gy=np.gradient(h,axis=0); o=np.ones_like(l); sv(np.dstack([a,o]),kind+'0_a.png'); sv(np.dstack([.5-gx*4.5,.5+gy*4.5,np.full_like(l,.80),o]),kind+'0_n.png')
if __name__=='__main__':
    for a in sys.argv[1:]: tex() if a=='tex' else build(a)
