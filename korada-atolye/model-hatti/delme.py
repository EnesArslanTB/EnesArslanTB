# how far the body comes through a piece of clothing, over all clips. delme.py <hero.npz> <hero_clips.npz> <garment.npz> <hidden bits> [step] [list]
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); import numpy as np; from anim import nrm,fk
import bpy; from mathutils.bvhtree import BVHTree; from mathutils import Vector
from scipy.spatial.transform import Rotation as R
hero,clips,garm,hide=sys.argv[1],sys.argv[2],sys.argv[3],int(sys.argv[4]); step=int(sys.argv[5]) if len(sys.argv)>5 else 4; full=len(sys.argv)>6
d=np.load(hero); NM=[str(x) for x in d['names']]; J=np.array(d['J']); PAR=[int(x) for x in d['par']]; hc=np.load(clips); g=np.load(garm)
def W(ji,jw,n):
    w=np.zeros((n,len(NM)))
    for k in range(4): np.add.at(w,(np.arange(n),ji[:,k]),jw[:,k]/255.)
    return w/w.sum(1,keepdims=True)
rg=d['rg0'] if 'rg0' in d.files else np.load(hero.replace('out/char/eski/hero.npz','out/wear/eski/region.npz'))['r0']
vis=((rg&hide)==0)&((rg&1)==0)&(d['lay0']<2); ix=np.nonzero(vis)[0]; P=d['pos0'][ix].astype(float); N=d['nrm0'][ix].astype(float); Wb=W(d['ji0'],d['jw0'],len(rg))[ix]; reg=rg[ix]; lay=d['lay0'][ix]
key=np.unique(np.round(P,4),axis=0,return_index=True)[1]; P,N,Wb,reg,lay=P[key],N[key],Wb[key],reg[key],lay[key]
GP=g['pos0'].astype(float); GW=W(g['ji0'],g['jw0'],len(GP)); F=g['idx0'].reshape(-1,3).astype(int); GN=g['nrm0'].astype(float)
def pose(c,f):
    q=hc['q_'+c]; L=nrm(q[f].astype(float)/32767); a,b=fk(PAR,J,L,hc['h_'+c][f].astype(float),1); m=R.from_quat(a).as_matrix(); return m,b-np.einsum('bij,bj->bi',m,J)
def put(P,N,W,m,t):
    A=np.einsum('vb,bij->vij',W,m); return np.einsum('vij,vj->vi',A,P)+W@t,nrm(np.einsum('vij,vj->vi',A,N))
names=sorted(k[2:] for k in hc.files if k.startswith('q_')); tot={}; worst=np.zeros(len(P))
near=None
for c in names:
    best=0; cnt=0; where=None; n=len(hc['q_'+c])
    for f in range(0,n,step):
        m,t=pose(c,f); a,an=put(P,N,Wb,m,t); b,bn=put(GP,GN,GW,m,t); bv=BVHTree.FromPolygons([tuple(p) for p in b],[tuple(x) for x in F])
        lo,hi=b.min(0)-.03,b.max(0)+.03; cand=np.nonzero(((a>lo)&(a<hi)).all(1))[0]; k=0
        for i in cand:
            p=Vector(a[i]); n_=Vector(an[i]); h=bv.ray_cast(p,n_,.08)
            if h[0] is not None: continue
            h=bv.ray_cast(p,-n_,.05)
            if h[0] is None: continue
            fn=(bn[F[h[2]]].mean(0)@an[i])
            if fn<.2: continue
            k+=1; worst[i]=max(worst[i],h[3])
            if h[3]>best: best=h[3]; where=(f,reg[i],lay[i],P[i].round(3))
        cnt=max(cnt,k)
    tot[c]=(best,cnt,where)
for c,(b,k,w) in sorted(tot.items(),key=lambda x:-x[1][0])[:None if full else 14]: print(f'{c:18s} {b*1000:5.1f} mm  {k:4d} points  {w}')
print('points ever outside >4 mm:',int((worst>.004).sum()),'>10 mm:',int((worst>.01).sum()),{int(r):int(((worst>.004)&(reg==r)).sum()) for r in np.unique(reg)})
np.save('/tmp/claude-0/s/501060920150/scratchpad/yk/delme.npy',np.c_[P,worst,reg])
