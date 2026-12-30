# how much of the body shows through the felt cloak in the poses of the game (pozlar.txt): pelerin.py <garment.npz> [more.npz ...]
import sys; import numpy as np, json; import bpy; from mathutils.bvhtree import BVHTree; from mathutils import Vector
S='/tmp/claude-0/s/501060920150/scratchpad/'; s=open(S+'yk/pozlar.txt').read(); D=json.loads(s[:s.rindex('}')+1]); J=np.array(D['J']).reshape(-1,3); NB=len(J)
d=np.load(S+'out/char/hero.npz'); NM=[str(x) for x in d['names']]; assert NM==D['bones'][:NB],'bones'; print('J same',np.abs(J-d['J']).max())
def W(ji,jw,n):
    w=np.zeros((n,NB))
    for k in range(4): np.add.at(w,(np.arange(n),ji[:,k]),jw[:,k]/255.)
    return w/w.sum(1,keepdims=True)
def mt(row):
    q=np.array(row[0]).reshape(-1,4)[:NB]; p=np.array(row[1]).reshape(-1,3)[:NB]; q=q/np.linalg.norm(q,axis=1,keepdims=True); x,y,z,w=q.T
    m=np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],1).reshape(-1,3,3); return m,p-np.einsum('bij,bj->bi',m,J)
def skin(P,w,m,t): return np.einsum('vb,bij,vj->vi',w,m,P,optimize=True)+w@t
nrm=lambda a: a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-12)
rg=d['rg0']; P0=d['pos0'].astype(float); N0=d['nrm0'].astype(float); W0=W(d['ji0'],d['jw0'],len(P0)); y=P0[:,1]
pick=np.nonzero(((rg&(4|8|32))!=0)&((rg&128)==0)&(y>.55)&(y<1.45)&(np.abs(P0[:,0])<.62))[0]; ky=np.unique(np.round(P0[pick]/.012),axis=0,return_index=True)[1]; pick=pick[ky]
BP,BN,BW,BR=P0[pick],N0[pick],W0[pick],rg[pick]
class Cape:
    def __init__(s,f):
        g=f if isinstance(f,dict) else dict(np.load(f)); s.g=g; s.P=g['pos0'].astype(float); s.W=W(g['ji0'],g['jw0'],len(s.P)); s.F=g['idx0'].reshape(-1,3).astype(int)
        key={}; wd=np.array([key.setdefault(tuple(p),len(key)) for p in np.round(s.P,4)]); par=list(range(len(key)))
        def fd(x):
            while par[x]!=x: par[x]=par[par[x]]; x=par[x]
            return x
        for a,b,c in wd[s.F]: par[fd(b)]=fd(a); par[fd(c)]=fd(a)
        co=np.array([fd(x) for x in range(len(key))])[wd]; u,n=np.unique(co,return_counts=True); s.cape=co==u[np.argmax(n)]; s.FC=s.F[s.cape[s.F].all(1)]
    def tree(s,m,t): X=skin(s.P,s.W,m,t); return X,BVHTree.FromPolygons([tuple(p) for p in X],[tuple(x) for x in s.FC])
def cover(C,row):  # points of the body that the cloak hides while she stands
    m,t=mt(row); X,b=C.tree(m,t); a=skin(BP,BW,m,t); an=nrm(np.einsum('vb,bij,vj->vi',BW,m,BN,optimize=True)); return np.array([b.ray_cast(Vector(p)+Vector(q)*.001,Vector(q),.45)[0] is not None for p,q in zip(a,an)])
def poke(C,row,cov):  # how deep each of them is outside of the cloak in this pose (0: covered, or the cloak is simply not there)
    m,t=mt(row); X,b=C.tree(m,t); a=skin(BP,BW,m,t); an=nrm(np.einsum('vb,bij,vj->vi',BW,m,BN,optimize=True)); out=np.zeros(len(BP))
    for i in np.nonzero(cov)[0]:
        p,q=Vector(a[i]),Vector(an[i])
        if b.ray_cast(p+q*.001,q,.5)[0] is not None: continue
        h=b.ray_cast(p,-q,.22)
        if h[0] is not None: out[i]=h[3]
    return out
if __name__=='__main__':
    CS=[Cape(f) for f in sys.argv[1:]]; cov=[cover(C,D['out']['idle bos'][0]) for C in CS]; print('body points',len(BP),'covered while standing',[int(c.sum()) for c in cov],'cloak',[int(C.cape.sum()) for C in CS]); tot=[0]*len(CS)
    for name,rows in D['out'].items():
        r=[]
        for k,C in enumerate(CS):
            o=np.array([poke(C,row,cov[k]) for row in rows]); n=(o>.004).sum(1); back=((o>.004)&(BP[:,2]<0)&((BR&8)==0)).sum(1); arm=((o>.004)&((BR&8)!=0)).sum(1); r.append((int(n.max()),int(back.max()),int(arm.max()),round(float(o.max())*100,1))); tot[k]+=n.sum()
        print(f'{name:26s}',*[f'all {a:4d} back {b:4d} arm {c:4d} deep {e:5.1f} cm |' for a,b,c,e in r])
    print('sum',tot)
