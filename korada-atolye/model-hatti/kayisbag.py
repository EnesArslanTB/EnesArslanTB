# the strap of the bag lies on the cloak: every point of it is carried by the triangle of cloth it lies on. kayisbag.py <in.npz> <out.npz>
import sys; from pelerin import *
g=dict(np.load(sys.argv[1])); idle=mt(D['out']['idle bos'][0]); L=2.0
def comps(P,F):
    key={}; wd=np.array([key.setdefault(tuple(p),len(key)) for p in np.round(P,4)]); par=list(range(len(key)))
    def fd(x):
        while par[x]!=x: par[x]=par[par[x]]; x=par[x]
        return x
    for a,b,c in wd[F]: par[fd(b)]=fd(a); par[fd(c)]=fd(a)
    return np.array([fd(x) for x in range(len(key))])[wd]
def bary(p,a,b,c):
    v0,v1,v2=b-a,c-a,p-a; d00,d01,d11,d20,d21=v0@v0,v0@v1,v1@v1,v2@v0,v2@v1; q=d00*d11-d01*d01
    if abs(q)<1e-14: return np.array([1.,0,0])
    v=(d11*d20-d01*d21)/q; w=(d00*d21-d01*d20)/q; o=np.clip([1-v-w,v,w],0,1); return o/o.sum()
def under(l,g,nm):  # how many points of the strap are below the cloth in the poses of the game
    P=g[f'pos{l}'].astype(float); F=g[f'idx{l}'].reshape(-1,3).astype(int); w=W(g[f'ji{l}'],g[f'jw{l}'],len(P)); co=comps(P,F); u,n=np.unique(co,return_counts=True); cape=co==u[np.argmax(n)]; FC=F[cape[F].all(1)]; st=strap(l,g,co,w,cape); t=0; q=0; ds=[]
    for name,rows in D['out'].items():
        for row in rows[::3]:
            m,t_=mt(row); X=skin(P,w,m,t_); b=BVHTree.FromPolygons([tuple(p) for p in X],[tuple(x) for x in FC])
            for i in np.nonzero(st)[0][::3]:
                a,nn,_,_=b.find_nearest(Vector(X[i]),.08)
                if a is None: continue
                q+=1; s=(X[i]-np.array(a))@np.array(nn); t+=s<0; ds.append(s)
    print(nm,'level',l,'strap points',int(st.sum()),'below the cloth',round(100*t/max(q,1),1),'%, depth 5 %',round(float(np.percentile(ds,5))*1000,1),'mm')
def strap(l,g,co,w,cape):
    P=g[f'pos{l}']; o=np.zeros(len(P),bool); low=[i for i,x in enumerate(NM) if x.startswith(('lowerarm','hand'))]
    for k in np.unique(co):
        m=co==k
        if m[cape].any() or w[m][:,low].sum(1).mean()>.5: continue
        s=P[m].max(0)-P[m].min(0)
        if s[0]>.5 and s[1]>.4: o|=m
    return o
for l in range(3): under(l,g,'before')
for l in range(3):
    P=g[f'pos{l}'].astype(float); N=g[f'nrm{l}'].astype(float); F=g[f'idx{l}'].reshape(-1,3).astype(int); n=len(P); w=W(g[f'ji{l}'],g[f'jw{l}'],n); co=comps(P,F); u,c=np.unique(co,return_counts=True); cape=co==u[np.argmax(c)]; FC=F[cape[F].all(1)]; st=strap(l,g,co,w,cape); m,t=idle; A=np.einsum('vb,bij->vij',w,m); X=skin(P,w,m,t); Y=np.einsum('vij,vj->vi',A,N); b=BVHTree.FromPolygons([tuple(p) for p in X],[tuple(x) for x in FC]); w2=w.copy(); X2=X.copy()
    for i in np.nonzero(st)[0]:
        a,nn,f,_=b.find_nearest(Vector(X[i])); a=np.array(a); nn=np.array(nn); tr=FC[f]; ba=bary(a,*X[tr]); w2[i]=(w[tr]*ba[:,None]).sum(0); s=(X[i]-a)@nn; X2[i]=X[i]+nn*max(0,.005-s)
    ix=np.argsort(-w2,axis=1)[:,:4]; v=np.take_along_axis(w2,ix,1); v/=v.sum(1,keepdims=True); bb=np.floor(v*255).astype(int); r_=255-bb.sum(1); fr=np.argsort(-(v*255-bb),axis=1)
    for j in range(4): bb[np.arange(n),fr[:,j]]+=(r_>j)
    w3=W(ix,bb,n); A=np.einsum('vb,bij->vij',w3,m); q=np.linalg.solve(A,(X2-w3@t)[...,None])[...,0]; z=nrm(np.linalg.solve(A,Y[...,None])[...,0]); print('level',l,'moved out most',round(float(np.linalg.norm(X2-X,axis=1).max())*1000,1),'mm')
    for k,v in(('pos',q),('nrm',z)): a=g[f'{k}{l}'].copy(); a[st]=v[st]; g[f'{k}{l}']=a.astype(np.float32)
    for k,v in(('ji',ix),('jw',bb)): a=g[f'{k}{l}'].copy(); a[st]=v[st]; g[f'{k}{l}']=a.astype(np.uint8)
for l in range(3):  # the wrappings of the lower arms: marked 8 (arms), so that they stay under the cloak together with the arm
    P=g[f'pos{l}']; F=g[f'idx{l}'].reshape(-1,3).astype(int); w=W(g[f'ji{l}'],g[f'jw{l}'],len(P)); co=comps(P,F); u,c=np.unique(co,return_counts=True); low=[i for i,x in enumerate(NM) if x.startswith(('lowerarm','hand'))]; k=[q for q in u if q!=u[np.argmax(c)] and w[co==q][:,low].sum(1).mean()>.5]; m=np.isin(co,k); a=g[f'col{l}'].copy(); a[m,1]=8; g[f'col{l}']=a; print('level',l,'points of the wrappings',int(m.sum()),'of',len(P))
for l in range(3): under(l,g,'after')
np.savez(sys.argv[2],**g)
