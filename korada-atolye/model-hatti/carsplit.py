# finds the wheels and the steering wheel of the truck in its game mesh
import numpy as np,sys
S='/tmp/claude-0/s/501060920150/scratchpad/'
def comps(p,i):
    k=np.unique(np.round(p,3),axis=0,return_inverse=True)[1].ravel(); n=k.max()+1; par=np.arange(n)
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    T=k[i.reshape(-1,3)]
    for a,b,c in T:
        a,b,c=f(a),f(b),f(c); par[b]=a; par[f(c)]=a
    r=np.array([f(a) for a in range(n)]); return r[T[:,0]]
if __name__=='__main__':
    d=np.load(S+'out/cars/kamyon.npz')
    for l in (0,):
        p=d[f'pos{l}']; i=d[f'idx{l}']; c=comps(p,i); T=i.reshape(-1,3); u,n=np.unique(c,return_counts=True); print('lod',l,'components',len(u),'tris',len(T))
        for a in u[np.argsort(-n)][:60]:
            v=p[T[c==a].ravel()]; lo,hi=v.min(0),v.max(0); print(a,(c==a).sum(),'lo',np.round(lo,2),'hi',np.round(hi,2),'size',np.round(hi-lo,2))
