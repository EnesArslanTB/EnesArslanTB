# fur animals: smooth-union SDF bodies sculpted round re-proportioned rigs, vertex colour coats
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from skimage.measure import marching_cubes
from opensimplex import OpenSimplex
OUT=S+'out/char/'
def V(*a): return np.array(a,float)
class B:
    def __init__(s): s.p=[]
    def cone(s,bone,a,b,ra,rb,sc=(1,1,1),tag='',k=None): s.p.append(('c',bone,V(*a),V(*b),ra,rb,V(*sc),tag,k))
    def ell(s,bone,c,r,rx=0,tag='',k=None): s.p.append(('e',bone,V(*c),V(*r),rx,0,None,tag,k))
def sd(p,q):
    if q[0]=='c':
        a,b,ra,rb,sc=q[2:7]; m=(a+b)/2; P=(p-m)/sc; A=(a-m)/sc; D=(b-a)/sc; t=np.clip(((P-A)@D)/max(D@D,1e-9),0,1); return (np.linalg.norm(P-A-t[:,None]*D,axis=1)-(ra+(rb-ra)*t))*min(sc)**.5
    c,r,rx=q[2],q[3],q[4]; d=p-c; cs,sn=np.cos(np.radians(rx)),np.sin(np.radians(rx)); d=np.stack([d[:,0],d[:,1]*cs+d[:,2]*sn,-d[:,1]*sn+d[:,2]*cs],1); k0=np.linalg.norm(d/r,axis=1); k1=np.linalg.norm(d/(r*r),axis=1); return k0*(k0-1)/np.maximum(k1,1e-9)
def smin(a,b,k): h=np.clip(k-np.abs(a-b),0,None)/k; return np.minimum(a,b)-h*h*k*.25
def field(p,prims,k):
    q=p.copy(); q[:,0]=np.abs(q[:,0]); d=np.full(len(p),1e3); parts=[]
    for pr in prims: e=sd(q,pr); parts.append(e); d=smin(d,e,pr[8] or k)
    return d,np.array(parts)
def build(name,J,par,b,k,h,tris,coat,extra=None,fps=24,kind='fox',clips=()):
    names=list(J); pos=np.array([J[n] for n in names]); lo=np.full(3,9.);hi=-lo
    for p in b.p:
        for c,r in ([(p[2],p[4]),(p[3],p[5])] if p[0]=='c' else [(p[2],max(p[3]))]): lo=np.minimum(lo,c-r-.04); hi=np.maximum(hi,c+r+.04)
    hi[0]=max(hi[0],-lo[0]); lo[0]=-hi[0]; n=np.ceil((hi-lo)/h).astype(int)+1; ax=[lo[i]+np.arange(n[i])*h for i in range(3)]; g=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3); d=np.concatenate([field(c,b.p,k)[0] for c in np.array_split(g,16)]).reshape(n); v,f,_,_=marching_cubes(d,0,spacing=(h,h,h)); v+=lo
    reset(); me=bpy.data.meshes.new('a'); me.from_pydata([(p[0],-p[2],p[1]) for p in v],[],f[:,::-1].tolist() if True else f.tolist()); o=bpy.data.objects.new('a',me); bpy.context.scene.collection.objects.link(o); r={}; nb=len(names)
    for l,t in enumerate(tris):
        decimate(o,t); m=o.data; q=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',q); q=q.reshape(-1,3); P=np.stack([q[:,0],q[:,2],-q[:,1]],1).astype(float); T=np.array([x.vertices[:] for x in m.polygons]); d0,pt=field(P,b.p,k); e=.003; N=np.stack([field(P+np.eye(3)[i]*e,b.p,k)[0]-field(P-np.eye(3)[i]*e,b.p,k)[0] for i in range(3)],1); N=nrm(N)
        c=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); fl=(c*N[T[:,0]]).sum(1)<0; T[fl]=T[fl][:,::-1]
        sw=np.exp(-np.clip(pt-pt.min(0),0,None)/(.018*(k/.035))).T; W=np.zeros((len(P),nb))
        for i,pr in enumerate(b.p):
            bn=pr[1]
            if bn.endswith('_l'): L=names.index(bn); Rr=names.index(bn[:-2]+'_r'); s=np.clip(P[:,0]/.03*.5+.5,0,1); W[:,L]+=sw[:,i]*s; W[:,Rr]+=sw[:,i]*(1-s)
            else: W[:,names.index(bn)]+=sw[:,i]
        tag=np.array([pr[7] for pr in b.p])[pt.argmin(0)]; C=coat(P,N,tag); C[:,:3]=np.clip(C[:,:3],0,1)
        if extra:
            EP,EN,ET,EC,EB=extra(l); off=len(P); P=np.concatenate([P,EP]); N=np.concatenate([N,EN]); T=np.concatenate([T,ET+off]); C=np.concatenate([C,EC]); w=np.zeros((len(EP),nb)); 
            for i,bn in enumerate(EB): w[i,names.index(bn)]=1
            W=np.concatenate([W,w])
        top=np.argsort(-W,1)[:,:4]; ww=np.take_along_axis(W,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-9); qw=np.round(ww*255).astype(int); qw[:,0]+=255-qw.sum(1)
        # first-use vertex order
        _,fi=np.unique(T.ravel(),return_index=True); od=T.ravel()[np.sort(fi)]; mp=np.full(len(P),-1); mp[od]=np.arange(len(od)); T=mp[T]
        r.update({f'pos{l}':P[od].astype(np.float32),f'nrm{l}':N[od].astype(np.float32),f'col{l}':C[od].astype(np.float32),f'idx{l}':T.ravel().astype(np.uint32),f'ji{l}':top[od].astype(np.uint8),f'jw{l}':qw[od].astype(np.uint8)})
    # clips: rotation relative to rest is copied, hip travel scaled
    out={}
    for c in clips:
        p=C_+f'{kind}__animations__{c}.glb'
        if not os.path.exists(p): print('no clip',c); continue
        s=Src(p); si={x:i for i,x in enumerate(s.names)}; R0,P0=s.rest(); tt,TT,RR=s.clip(fps); GR,GP=s.glob(TT,RR); F=len(tt); G=np.zeros((F,nb,4)); L=np.zeros((F,nb,4))
        for i,nme in enumerate(names):
            m=si[nme]; G[:,i]=qmul(GR[:,m],np.repeat(qinv(R0[m])[None],F,0)); q_=par[i]; L[:,i]=G[:,i] if q_<0 else qmul(qinv(G[:,q_]),G[:,i])
        ks=J['hips'][1]/P0[si['hips']][1]; hip=J['hips']+(GP[:,si['hips']]-P0[si['hips']])*ks; L=quatfix(nrm(L)); st=max(1,len(L)//70+1) if c.startswith(('idle','sleep','sit','eating')) else 1
        L=L[::st]; hip=hip[::st]; out['q_'+c]=np.round(L*32767).astype(np.int16); out['h_'+c]=hip.astype(np.float32); out['f_'+c]=np.float32((len(L)-1)/tt[-1] if st==1 else fps/st)
    np.savez_compressed(OUT+name+'.npz',**r,**out,names=np.array(names),par=np.array(par),J=pos); print(name,[len(r[f'idx{l}'])//3 for l in range(len(tris))],'bones',nb,'clips',{k_[2:]:len(v_) for k_,v_ in out.items() if k_[0]=='q'})
C_=C
def rig(d,kind):
    f=glob.glob(C_+kind+'__animations__idle.glb')[0]; s=Src(f); J={}; par=[]
    for i in s.order:
        n=s.names[i]
        if n in d or (n.endswith('_r') and n[:-2]+'_l' in d):
            c=np.array(d[n] if n in d else d[n[:-2]+'_l'],float).copy()
            if n not in d: c[0]*=-1
            J[n]=c; q=s.par[i]
            while q>=0 and s.names[q] not in J: q=s.par[q]
            par.append(list(J).index(s.names[q]) if q>=0 else -1)
    return J,par
_ns=OpenSimplex(7)
def noise(P,f): return np.array([_ns.noise3(*(p*f)) for p in P])
def mix(a,b,t): t=np.clip(t,0,1)[:,None]; return np.asarray(a)*(1-t)+np.asarray(b)*t
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def ball(c,r,col,bone,n=7):
    u=np.linspace(0,np.pi,n); w=np.linspace(0,2*np.pi,n+3); P=[];T=[]
    for i in u:
        for j in w: P.append([np.sin(i)*np.cos(j),np.cos(i),np.sin(i)*np.sin(j)])
    P=np.array(P); m=n+3
    for i in range(n-1):
        for j in range(m-1): a=i*m+j; T+=[[a,a+m+1,a+m],[a,a+1,a+m+1]]
    return P*r+np.array(c),P,np.array(T),np.tile(np.array([*col,0.]),(len(P),1)),[bone]*len(P)
def tube(pts,rad,col,bone,seg=7,col2=None):
    pts=np.array(pts,float); P=[];N=[];T=[];Cc=[]
    for i,p in enumerate(pts):
        d=nrm(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]); a=nrm(np.cross(d,[0.3,.2,1.])); b=np.cross(d,a)
        for j in range(seg+1): t=j/seg*2*np.pi; q=a*np.cos(t)+b*np.sin(t); P.append(p+q*rad[i]); N.append(q); f=i/(len(pts)-1); Cc.append([*(np.array(col)*(1-f)+np.array(col2 if col2 is not None else col)*f),0.])
    m=seg+1
    for i in range(len(pts)-1):
        for j in range(seg): a=i*m+j; T+=[[a,a+1,a+m+1],[a,a+m+1,a+m]]
    return np.array(P),np.array(N),np.array(T),np.array(Cc),[bone]*len(P)
def merge(L):
    P=[];N=[];T=[];Cc=[];Bn=[];o=0
    for p,n,t,c,b in L: P.append(p);N.append(n);T.append(t+o);Cc.append(c);Bn+=b;o+=len(p)
    return np.concatenate(P),np.concatenate(N),np.concatenate(T),np.concatenate(Cc),Bn
def mir(t): p,n,f,c,b=t; q=p.copy();q[:,0]*=-1; m=n.copy();m[:,0]*=-1; return q,m,f[:,::-1],c,[x[:-2]+'_r' if x.endswith('_l') else x for x in b]
