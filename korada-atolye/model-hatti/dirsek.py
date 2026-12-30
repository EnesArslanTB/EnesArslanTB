# the elbows under the felt cloak: how far they come through it, clip by clip; with 'duzelt' the cloak gets the room it needs. dirsek.py <hero.npz> <clips> <garment.npz> [duzelt <out.npz>]
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); import numpy as np; from anim import nrm,fk
import bpy; from mathutils.bvhtree import BVHTree; from mathutils import Vector
from scipy.spatial.transform import Rotation as R; from scipy.spatial import cKDTree
hero,clips,garm=sys.argv[1:4]; fix=len(sys.argv)>4 and sys.argv[4]=='duzelt'
d=np.load(hero); NM=[str(x) for x in d['names']]; J=np.array(d['J']); PAR=[int(x) for x in d['par']]; hc=np.load(clips); g=dict(np.load(garm))
def W(ji,jw,n):
    w=np.zeros((n,len(NM)))
    for k in range(4): np.add.at(w,(np.arange(n),ji[:,k]),jw[:,k]/255.)
    return w/w.sum(1,keepdims=True)
rg=d['rg0'] if 'rg0' in d.files else np.load(hero.replace('out/char/eski/hero.npz','out/wear/eski/region.npz'))['r0']
P0=d['pos0'].astype(float); T=d['idx0'].reshape(-1,3).astype(int); arm=((rg&8)!=0)&(np.abs(P0[:,0])>.20)&(np.abs(P0[:,0])<.60); T=T[arm[T].all(1)]; ix=np.unique(T); mp=np.full(len(P0),-1); mp[ix]=np.arange(len(ix)); T=mp[T]; P=P0[ix]; Wb=W(d['ji0'],d['jw0'],len(P0))[ix]; N=d['nrm0'][ix].astype(float); el=(np.abs(P[:,0])>.32)&(np.abs(P[:,0])<.50)
GP=g['pos0'].astype(float); GW=W(g['ji0'],g['jw0'],len(GP)); F=g['idx0'].reshape(-1,3).astype(int); GN=g['nrm0'].astype(float)
PAD='yastik' in sys.argv  # with the elbow pads (they are hidden under the cloak)
def pose(c,f):
    q=hc['q_'+c]; L=nrm(q[f].astype(float)/32767); a,b=fk(PAR,J,L,hc['h_'+c][f].astype(float),1); m=R.from_quat(a).as_matrix(); return m,b-np.einsum('bij,bj->bi',m,J)
def put(P,N,W,m,t): A=np.einsum('vb,bij->vij',W,m); return np.einsum('vij,vj->vi',A,P)+W@t,nrm(np.einsum('vij,vj->vi',A,N)),A
CL=['sprint','jog','walk','idle','rifle-idle','rifle-walk','rifle-run','pistol-idle','pistol-walk','walk-backwards','strafe-left','strafe-right','crouch-idle','crouch-walk','mining','chop-tree','one-hand-slash-combo','interact']; CL=[c for c in CL if 'q_'+c in hc.files]
key={}; wd=np.array([key.setdefault(tuple(p),len(key)) for p in np.round(GP,4)]); nw=len(key); FW=wd[F]; first=np.full(nw,-1); [first.__setitem__(w,i) for i,w in list(enumerate(wd))[::-1]]
par=list(range(nw))
def fd(x):
    while par[x]!=x: par[x]=par[par[x]]; x=par[x]
    return x
for a,b,c in FW: par[fd(b)]=fd(a); par[fd(c)]=fd(a)
co=np.array([fd(x) for x in range(nw)]); u,n=np.unique(co,return_counts=True); cape=co==u[np.argmax(n)]; print('parts',len(u),'cloak points',int(cape.sum()),'of',nw)
FC=FW[cape[FW].all(1)]; QP=GP[first]; QW=GW[first]
def vn(X): n=np.zeros_like(X); a=np.cross(X[FC[:,1]]-X[FC[:,0]],X[FC[:,2]]-X[FC[:,0]]); [np.add.at(n,FC[:,k],a) for k in range(3)]; return nrm(n+1e-12)
E=np.unique(np.sort(np.concatenate([FC[:,[0,1]],FC[:,[1,2]],FC[:,[2,0]]]),1),axis=0)
def sm(v): s=np.zeros_like(v); c=np.zeros(len(v)); np.add.at(s,E[:,0],v[E[:,1]]); np.add.at(s,E[:,1],v[E[:,0]]); np.add.at(c,E[:,0],1); np.add.at(c,E[:,1],1); return s/np.maximum(c,1)[:,None]
def poses():
    for c in CL:
        n=len(hc['q_'+c]); k=6 if c in('sprint','jog','walk','rifle-run','rifle-walk') else 3
        for f in sorted({int(x) for x in np.linspace(0,n-1,k)}): yield c,f
ELB=el
def need(X,c,f,margin):  # for every point of the cloak: how far the elbow is over it, along the cloak's own normal
    m,t=pose(c,f); a,an,_=put(P,N,Wb,m,t); A=np.einsum('vb,bij->vij',QW,m); b=np.einsum('vij,vj->vi',A,X)+QW@t; bn=vn(b); out=np.zeros(nw); poke=0; bd=0
    for s in(1,-1):
        k=ELB&(P[:,0]*s>0); fT=T[k[T].all(1)]; bv=BVHTree.FromPolygons([tuple(p) for p in a],[tuple(x) for x in fT]); lo,hi=a[k].min(0)-.05,a[k].max(0)+.05; I=np.nonzero(cape&((b>lo)&(b<hi)).all(1))[0]
        for i in I:
            p=Vector(b[i]); q=Vector(bn[i]); h=bv.ray_cast(p+q*.05,-q,.05+margin)
            if h[0] is None: continue
            fn=np.array(h[1])@bn[i]
            if fn<.35: continue
            e=.05-h[3]+margin
            if e>margin+.034: continue  # that deep is an arm that has left the cloak through its front
            out[i]=max(out[i],e)
            if e>margin: poke+=1; bd=max(bd,e-margin)
    return out,poke,bd,A,bn
def report(X,txt):
    r={}
    for c,f in poses(): _,k,b,_,_=need(X,c,f,.004); r[c]=max(r.get(c,(0,0)),(k,round(b*1000,1)))
    print(txt,{c:v for c,v in r.items() if v[0]})
report(QP,'before')
if not fix: sys.exit()
K,SIG,LIM,MAR=.9,.24,.016,.003
for a in sys.argv:
    if a.startswith('k='): K=float(a[2:])
    if a.startswith('s='): SIG=float(a[2:])
    if a.startswith('l='): LIM=float(a[2:])
ss=lambda a,b,x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def follow(P_,N_,ji,jw):  # the cloak follows the elbow it lies on; how it hangs while she stands stays as it was -> new rest points, normals, bones, weights
    n=len(P_); w=W(ji,jw,n); m,t=pose('idle',0); A=np.einsum('vb,bij->vij',w,m); X=np.einsum('vij,vj->vi',A,P_)+w@t; Y=np.einsum('vij,vj->vi',A,N_); grp={}; at=X.copy()
    for i,kk in enumerate(zip(map(tuple,ji),map(tuple,jw))): grp.setdefault(kk,[]).append(i)
    for v in grp.values():
        if len(v)>=(20 if n>8000 else 10 if n>3000 else 6): at[v]=(X[v].min(0)+X[v].max(0))/2  # bag, toggles: in one piece
    low=w[:,[i for i,x in enumerate(NM) if x.startswith(('lowerarm','hand'))]].sum(1)>.5
    for q,s_ in(('l',1),('r',-1)):
        i=NM.index('upperarm_'+q); e=J[NM.index('lowerarm_'+q)]; c=m[i]@e+t[i]; a=K*np.exp(-(np.linalg.norm(at-c,axis=1)/SIG)**2)*ss(.03,.16,at[:,0]*s_)*(~low); o=np.zeros(len(NM)); o[i]=1; w=w*(1-a[:,None])+o*a[:,None]
    ix=np.argsort(-w,axis=1)[:,:4]; v=np.take_along_axis(w,ix,1); v/=v.sum(1,keepdims=True); b=np.floor(v*255).astype(int); r=255-b.sum(1); fr=np.argsort(-(v*255-b),axis=1)
    for k in range(4): b[np.arange(n),fr[:,k]]+=(r>k)
    w=W(ix,b,n); A=np.einsum('vb,bij->vij',w,m); return np.linalg.solve(A,(X-w@t)[...,None])[...,0],nrm(np.linalg.solve(A,Y[...,None])[...,0]),ix.astype(np.uint8),b.astype(np.uint8)
for l in range(3): p,n_,ji,jw=follow(g[f'pos{l}'].astype(float),g[f'nrm{l}'].astype(float),g[f'ji{l}'],g[f'jw{l}']); g[f'pos{l}'],g[f'nrm{l}'],g[f'ji{l}'],g[f'jw{l}']=p.astype(np.float32),n_.astype(np.float32),ji,jw
GP=g['pos0'].astype(float); GW=W(g['ji0'],g['jw0'],len(GP)); QP=GP[first]; QW=GW[first]; report(QP,'follows')
X=QP.copy()
for it in range(5):
    best=np.zeros((nw,3)); bl=np.zeros(nw)
    for c,f in poses():
        e,k,b,A,bn=need(X,c,f,MAR); I=np.nonzero(e>0)[0]
        if not len(I): continue
        D=np.linalg.solve(A[I],(bn[I]*np.minimum(e[I],.03)[:,None])[...,None])[...,0]; l=np.linalg.norm(D,axis=1); j=l>bl[I]; best[I[j]]=D[j]; bl[I[j]]=l[j]
    v=best.copy()
    for _ in range(16):
        s_=sm(v); a=np.linalg.norm(v,axis=1); b=np.linalg.norm(s_,axis=1); v=np.where((bl>0)[:,None]&(a>b)[:,None],v,s_)
    X=X+v*(.8 if it else 1); D=X-QP; l=np.linalg.norm(D,axis=1,keepdims=True); X=QP+D*np.minimum(1,LIM/np.maximum(l,1e-9)); print('round',it,'moved',int((bl>0).sum()),'most',round(float(bl.max())*1000,1),'mm')
    if (bl>.001).sum()<8: break
for _ in range(2): d_=X-QP; X=QP+np.where(cape[:,None],d_*.5+sm(d_)*.5,d_)
report(X,'after ')
D=X-QP; t=cKDTree(QP[cape]); DC=D[cape]
def field(p): dd,ii=t.query(p,k=6); w=1/(dd+.004)**2; return (DC[ii]*w[...,None]).sum(1)/w.sum(1,keepdims=True)
for l in range(3):
    p=g[f'pos{l}'].astype(float); T_=g[f'idx{l}'].reshape(-1,3).astype(int); q=p+field(p); ky={}; w_=np.array([ky.setdefault(tuple(z),len(ky)) for z in np.round(p,4)])
    def nn(y): n=np.zeros((len(ky),3)); a=np.cross(y[T_[:,1]]-y[T_[:,0]],y[T_[:,2]]-y[T_[:,0]]); [np.add.at(n,w_[T_[:,k]],a) for k in range(3)]; return nrm(n+1e-15)[w_]
    n0,n1=nn(p),nn(q); ax=np.cross(n0,n1); si=np.linalg.norm(ax,axis=1); an=np.arctan2(si,(n0*n1).sum(1)); r=R.from_rotvec(ax/np.maximum(si,1e-9)[:,None]*np.minimum(an,1.2)[:,None]); g[f'pos{l}']=q.astype(np.float32); g[f'nrm{l}']=nrm(r.apply(g[f'nrm{l}'].astype(float))).astype(np.float32); print('level',l,'moved most',round(float(np.abs(q-p).max())*1000,1),'mm, points moved',int((np.linalg.norm(q-p,axis=1)>.001).sum()),'of',len(p))
np.savez(sys.argv[5],**g)
