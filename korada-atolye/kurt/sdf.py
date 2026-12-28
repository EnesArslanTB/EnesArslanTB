# signed distance volumes: mesh -> grid, tools for modelling on it, grid -> mesh (all in game space, metres)
import numpy as np, numba as nb
from scipy import ndimage as ni
nb.set_num_threads(2)
def loops(F):   # boundary loops of an indexed mesh
    d={}; H=set()
    for a,b,c in F: H.update(((a,b),(b,c),(c,a)))
    nx={}
    for a,b in H:
        if (b,a) not in H: nx.setdefault(b,[]).append(a)   # reversed, so that the new faces fit
    r=[]
    while nx:
        s=next(iter(nx)); l=[s]
        while True:
            q=nx.get(l[-1])
            if not q: break
            n=q.pop(); 
            if not q: del nx[l[-1]]
            if n==s: break
            l.append(n)
        r.append(l)
    return r
def fill(P,F):
    P=list(map(tuple,P)); T=[tuple(t) for t in F]
    for l in loops(F):
        if len(l)<3: continue
        c=len(P); P.append(tuple(np.mean([P[i] for i in l],0))); T+=[(l[i],l[(i+1)%len(l)],c) for i in range(len(l))]
    return np.array(P,float),np.array(T,int)
@nb.njit(cache=True)
def _cross(P,F,o,h,ny,nz):   # signed crossings of the rays along x: cell (y,z) -> list of (x,sign)
    out=[]
    for t in range(len(F)):
        a=P[F[t,0]]; b=P[F[t,1]]; c=P[F[t,2]]
        y0=min(a[1],b[1],c[1]); y1=max(a[1],b[1],c[1]); z0=min(a[2],b[2],c[2]); z1=max(a[2],b[2],c[2])
        i0=max(0,int(np.ceil((y0-o[1])/h))); i1=min(ny-1,int(np.floor((y1-o[1])/h))); k0=max(0,int(np.ceil((z0-o[2])/h))); k1=min(nz-1,int(np.floor((z1-o[2])/h)))
        d=(b[1]-a[1])*(c[2]-a[2])-(c[1]-a[1])*(b[2]-a[2])
        if d==0: continue
        for i in range(i0,i1+1):
            for k in range(k0,k1+1):
                y=o[1]+i*h; z=o[2]+k*h; u=((y-a[1])*(c[2]-a[2])-(c[1]-a[1])*(z-a[2]))/d; v=((b[1]-a[1])*(z-a[2])-(y-a[1])*(b[2]-a[2]))/d
                if u>=0 and v>=0 and u+v<=1: out.append((i*nz+k,a[0]+u*(b[0]-a[0])+v*(c[0]-a[0]),1.0 if d>0 else -1.0))
    return out
@nb.njit(cache=True)
def _ptd(p,a,b,c):
    ab=b-a; ac=c-a; ap=p-a; d1=(ab*ap).sum(); d2=(ac*ap).sum()
    if d1<=0 and d2<=0: return (ap*ap).sum()
    bp=p-b; d3=(ab*bp).sum(); d4=(ac*bp).sum()
    if d3>=0 and d4<=d3: return (bp*bp).sum()
    vc=d1*d4-d3*d2
    if vc<=0 and d1>=0 and d3<=0: q=ap-ab*(d1/(d1-d3)); return (q*q).sum()
    cp=p-c; d5=(ab*cp).sum(); d6=(ac*cp).sum()
    if d6>=0 and d5<=d6: return (cp*cp).sum()
    vb=d5*d2-d1*d6
    if vb<=0 and d2>=0 and d6<=0: q=ap-ac*(d2/(d2-d6)); return (q*q).sum()
    va=d3*d6-d5*d4
    if va<=0 and (d4-d3)>=0 and (d5-d6)>=0: w=(d4-d3)/((d4-d3)+(d5-d6)); q=bp-(c-b)*w; return (q*q).sum()
    n=1/(va+vb+vc); q=ap-ab*(vb*n)-ac*(vc*n); return (q*q).sum()
@nb.njit(cache=True)
def _band(P,F,o,h,D,w):
    nx,ny,nz=D.shape
    for t in range(len(F)):
        a=P[F[t,0]]; b=P[F[t,1]]; c=P[F[t,2]]; i0=np.zeros(3,np.int64); i1=np.zeros(3,np.int64)
        for q in range(3):
            i0[q]=max(0,int((min(a[q],b[q],c[q])-o[q])/h)-w); i1[q]=min(D.shape[q]-1,int((max(a[q],b[q],c[q])-o[q])/h)+1+w)
        for i in range(i0[0],i1[0]+1):
            for j in range(i0[1],i1[1]+1):
                for k in range(i0[2],i1[2]+1):
                    p=np.array([o[0]+i*h,o[1]+j*h,o[2]+k*h]); d=_ptd(p,a,b,c)
                    if d<D[i,j,k]: D[i,j,k]=d
def mesh2sdf(P,F,o,h,n,band=3):
    o=np.array(o,float); P=P.astype(float); F=F.astype(np.int64); cr=_cross(P+np.array([0,1.37e-5,2.11e-5]),F,o,h,n[1],n[2]); W=np.zeros((n[1]*n[2],n[0]+1))
    c=np.array([q[0] for q in cr]); x=np.array([q[1] for q in cr]); s=np.array([q[2] for q in cr]); i=np.clip(np.ceil((x-o[0])/h).astype(int),0,n[0]); np.add.at(W,(c,i),s); W=np.cumsum(W,1)[:,:n[0]]; W=W.reshape(n[1],n[2],n[0]).transpose(2,0,1); ins=np.abs(np.round(W))>=1
    D=np.full(n,1e9); _band(P,F,o,h,D,band); m=D<1e8; far=~m; D=np.sqrt(D); e=ni.distance_transform_edt(far)*h+band*h*.9; D[far]=e[far]; return np.where(ins,-D,D)
def sdf2mesh(D,o,h,lev=0.):
    from skimage.measure import marching_cubes
    P,F,N,_=marching_cubes(D,lev,spacing=(h,h,h)); P=P+np.array(o); a=P[F[:,0]]; g=np.cross(P[F[:,1]]-a,P[F[:,2]]-a); q=((a-P.mean(0))*g).sum(); 
    return P,(F if q>0 else F[:,::-1])
def grid(o,h,n): return np.meshgrid(o[0]+np.arange(n[0])*h,o[1]+np.arange(n[1])*h,o[2]+np.arange(n[2])*h,indexing='ij')
smin=lambda a,b,k: (lambda q: b*(1-q)+a*q-k*q*(1-q))(np.clip(.5+.5*(b-a)/k,0,1))
smax=lambda a,b,k: -smin(-a,-b,k)
def ell(X,c,r,R=None):   # ellipsoid, R = matrix whose columns are the axes
    q=np.stack([X[i]-c[i] for i in range(3)],-1); q=q if R is None else q@np.asarray(R); r=np.asarray(r,float); k0=np.linalg.norm(q/r,axis=-1); k1=np.linalg.norm(q/r**2,axis=-1); return np.where(k0<1e-6,-r.min(),k0*(k0-1)/np.maximum(k1,1e-9))
def cap(X,a,b,ra,rb):   # capsule with changing radius (near enough for blending)
    a=np.asarray(a,float); b=np.asarray(b,float); v=b-a; q=[X[i]-a[i] for i in range(3)]; t=np.clip(sum(q[i]*v[i] for i in range(3))/(v@v),0,1); return np.sqrt(sum((q[i]-v[i]*t)**2 for i in range(3)))-(ra+(rb-ra)*t)
def samp(D,o,h,P,order=1): return ni.map_coordinates(D,((P-np.array(o))/h).T,order=order,mode='nearest')
