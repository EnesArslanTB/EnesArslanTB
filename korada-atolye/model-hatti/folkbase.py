# shared pieces for the travellers: people from the MakeHuman base (CC0), polygon cutting, surface casting, skin baking
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from hbase import *; from anim import qmul,qinv,qrot,nrm,fk,skin
from mathutils.bvhtree import BVHTree
from PIL import Image
from scipy import ndimage as nd
OUT=S+'out/char/'
def ss(a,b,x): t=np.clip((np.asarray(x,float)-a)/(b-a),0,1); return t*t*(3-2*t)
class Part:  # P points, F faces (vertex lists), U uv per corner, W bone weights, L texture layer
    def __init__(s,P,F,U,W,L=0,tri=None,name=''): s.P=np.asarray(P,float); s.F=[list(map(int,f)) for f in F]; s.U=[np.asarray(u,float) for u in U]; s.W=np.asarray(W,float); s.L=L; s.tri=tri; s.name=name
    def copy(s,**k): q=Part(s.P.copy(),s.F,[u.copy() for u in s.U],s.W.copy(),s.L,s.tri,s.name); [setattr(q,a,b) for a,b in k.items()]; return q
    def keep(s,ok): s.F,s.U=[f for f,o in zip(s.F,ok) if o],[u for u,o in zip(s.U,ok) if o]; return s.tidy()
    def tidy(s):
        if not s.F: return s
        u=np.unique(np.concatenate(s.F)); m=np.full(len(s.P),-1); m[u]=np.arange(len(u)); s.P=s.P[u]; s.W=s.W[u]; s.F=[[int(m[i]) for i in f] for f in s.F]; return s
    def flip(s): s.F=[f[::-1] for f in s.F]; s.U=[u[::-1] for u in s.U]; return s
    def nt(s): return sum(len(f)-2 for f in s.F)
def tris(F): return np.array([[f[0],f[k],f[k+1]] for f in F for k in range(1,len(f)-1)],int)
def vnorm(P,F):
    T=tris(F); n=np.zeros_like(P); c=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); [np.add.at(n,T[:,k],c) for k in range(3)]; return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
def adj(F,n):
    from scipy.sparse import coo_matrix
    e=np.concatenate([np.stack([f,np.roll(f,-1)],1) for f in map(np.asarray,F)]); A=coo_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(n,n)).tocsr(); A.data[:]=1; return A
def smooth(P,F,it,k=.5,mask=None,A=None):
    A=adj(F,len(P)) if A is None else A; D=np.maximum(np.asarray(A.sum(1)).ravel(),1)[:,None]; Q=P.copy(); m=1 if mask is None else np.asarray(mask,float)[:,None]
    for _ in range(it): Q=Q+((A@Q)/D-Q)*k*m
    return Q
def clip(p,d):  # keeps the side where d>=0 with a clean edge; uv and weights are carried over
    P=list(p.P); W=list(p.W); d=list(np.asarray(d,float)); new={}; F=[];U=[]
    for f,u in zip(p.F,p.U):
        s=[d[i]>=0 for i in f]; n=len(f)
        if all(s): F.append(f); U.append(u); continue
        if not any(s): continue
        g=[];v=[]
        for k in range(n):
            a,b=f[k],f[(k+1)%n]
            if s[k]: g.append(a); v.append(u[k])
            if s[k]!=s[(k+1)%n]:
                t=d[a]/(d[a]-d[b]); q=(a,b) if a<b else (b,a)
                if q not in new: new[q]=len(P); P.append(P[a]+(P[b]-P[a])*t); W.append(W[a]+(W[b]-W[a])*t); d.append(0)
                g.append(new[q]); v.append(u[k]+(u[(k+1)%n]-u[k])*t)
        if len(g)>2: F.append(g); U.append(np.array(v))
    r=p.copy(); r.P=np.array(P); r.W=np.array(W); r.F=F; r.U=U; return r.tidy()
def weld(p,e=2e-5):  # joins the points of a seam; the picture seam stays
    _,ix,inv=np.unique(np.round(p.P/e).astype(np.int64),axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1); F=[];U=[]
    for f,u in zip(p.F,p.U):
        g=[int(inv[i]) for i in f]; k=[j for j in range(len(g)) if g[j]!=g[j-1]]
        if len(k)>2: F.append([g[j] for j in k]); U.append(u[k])
    q=p.copy(); q.P=p.P[ix]; q.W=p.W[ix]; q.F=F; q.U=U; return q.tidy()
def loops(F):  # ordered boundary loops, in the direction of the faces
    c={}
    for f in F:
        for k in range(len(f)): c[(f[k],f[(k+1)%len(f)])]=1
    nx={a:b for a,b in c if (b,a) not in c}; out=[]
    while nx:
        a=next(iter(nx)); l=[a]
        while a in nx: a=nx.pop(a); l.append(a)
        out.append(l)
    return sorted(out,key=len,reverse=True)
class Surf:
    def __init__(s,*parts):
        P=[];F=[];n=0
        for p in parts: P.append(p.P); F+=[[i+n for i in f] for f in p.F]; n+=len(p.P)
        s.P=np.concatenate(P); s.F=[tuple(f) for f in tris(F)]; s.bv=BVHTree.FromPolygons([tuple(p) for p in s.P],[tuple(map(int,f)) for f in s.F])
    def cast(s,o,di,far=1.):  # from outside towards o: first surface point
        o=np.asarray(o,float); di=nrm(np.asarray(di,float)); h=s.bv.ray_cast(Vector(o+di*far),Vector(-di),far*1.2); return None if h[0] is None else np.array(h[0])
    def free(s,o,di,far=.6): h=s.bv.ray_cast(Vector(o),Vector(di),far); return h[0] is None
    def near(s,p): h=s.bv.find_nearest(Vector(p)); return np.array(h[0]),np.array(h[1]),h[2],h[3]
def carry(sf,W,Q):  # weights of the closest surface point
    R=np.zeros((len(Q),W.shape[1]))
    for i,q in enumerate(Q):
        l,n,f,_=sf.near(q); a,b,c=[sf.P[j] for j in sf.F[f]]; v0,v1,v2=b-a,c-a,l-a; d00,d01,d11,d20,d21=v0@v0,v0@v1,v1@v1,v2@v0,v2@v1; e=d00*d11-d01*d01; w=np.array([1,0,0.]) if abs(e)<1e-16 else np.array([0,(d11*d20-d01*d21)/e,(d00*d21-d01*d20)/e]); w[0]=1-w[1]-w[2] if abs(e)>=1e-16 else 1; w=np.clip(w,0,1); w/=w.sum(); R[i]=w@W[list(sf.F[f])]
    return R
def grid(nu,nv,fn,rect,rep=(1,1)):  # patch over a rectangle of the picture (pixels of 1024, y down); the picture may repeat a whole number of times
    P=[fn(i/nu,j/nv) for j in range(nv+1) for i in range(nu+1)]; F=[];U=[]; x0,y0,x1,y1=[v/1024 for v in rect]; ku,kv=nu/rep[0],nv/rep[1]
    for j in range(nv):
        for i in range(nu):
            a=j*(nu+1)+i; F.append([a,a+nu+1,a+nu+2,a+1]); i0=(i/ku)%1; j0=(j/kv)%1; i0=0 if i0>.9999 else i0; j0=0 if j0>.9999 else j0; u0,u1=x0+(x1-x0)*i0,x0+(x1-x0)*min(1,i0+1/ku); v0,v1=y0+(y1-y0)*j0,y0+(y1-y0)*min(1,j0+1/kv); U.append(np.array([(u0,1-v0),(u0,1-v1),(u1,1-v1),(u1,1-v0)]))
    return np.array(P,float),F,U
def outward(P,F,U,c):  # turns the faces away from c (point or function of the face centre)
    n=0
    for f in F[::max(1,len(F)//60)]: q=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]); m=P[f].mean(0); n+=np.sign(q@(m-(c(m) if callable(c) else np.asarray(c))))
    return (P,F,U) if n>=0 else (P,[f[::-1] for f in F],[u[::-1] for u in U])
def ribbon(p,n,w,h,rect,rep=1,closed=False,lift=.0):  # flat strap lying on a surface: points and normals along it
    p=np.array(p,float); n=nrm(np.array(n,float)); t=np.roll(p,-1,0)-np.roll(p,1,0) if closed else np.gradient(p,axis=0); t=nrm(t); s=nrm(np.cross(t,n)); m=len(p); l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(np.r_[p,p[:1]] if closed else p,axis=0),axis=1))]; l=l/l[-1]*rep; sec=((-.5,-.6,0),(-.5,.6,.05),(-.40,1,.12),(.40,1,.88),(.5,.6,.95),(.5,-.6,1)); P=[];F=[];U=[]; x0,y0,x1,y1=[v/1024 for v in rect]; w=np.broadcast_to(np.asarray(w,float),(m,))
    for i in range(m):
        for a,b,_ in sec: P.append(p[i]+s[i]*a*w[i]+n[i]*(b*h+lift))
    for i in range(m if closed else m-1):
        j=(i+1)%m; a0=l[i]; a1=l[i+1]; z=math.floor(a0+1e-6); u0=x0+(x1-x0)*np.clip(a0-z,0,1); u1=x0+(x1-x0)*np.clip(a1-z,0,1)
        for k in range(5): F.append([i*6+k,i*6+k+1,j*6+k+1,j*6+k]); v0,v1=[1-(y0+(y1-y0)*sec[q][2]) for q in (k,k+1)]; U.append(np.array([(u0,v0),(u0,v1),(u1,v1),(u1,v0)]))
    P=np.array(P); f=F[2]; c=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]); return (P,F,U) if c@n[0]>0 else (P,[f[::-1] for f in F],[u[::-1] for u in U])
def resample(p,n,closed=False):
    p=np.asarray(p,float); q=np.r_[p,p[:1]] if closed else p; l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; t=np.linspace(0,l[-1],n+1)[:-1] if closed else np.linspace(0,l[-1],n); return np.stack([np.interp(t,l,q[:,k]) for k in range(3)],1)
class Man(Human):
    def fit(s,kind,name):  # hair, eyes, brows and clothes follow the body
        p=MH+f'{kind}/{name}/{name}'; cv,cvt,cf,_=obj(p+'.obj'); sc={}; refs=[]; on=False
        for l in open(p+'.mhclo'):
            a=l.split()
            if not a or a[0][0]=='#': continue
            if a[0] in('x_scale','y_scale','z_scale'): sc[a[0][0]]=(int(a[1]),int(a[2]),float(a[3]))
            elif a[0]=='verts': on=True
            elif a[0]=='delete_verts': on=False
            elif on and a[0].lstrip('-').replace('.','').isdigit(): refs.append([float(x) for x in a])
        ax={'x':0,'y':1,'z':2}; S3=np.array([abs(s.v[sc[k][0]][ax[k]]-s.v[sc[k][1]][ax[k]])/sc[k][2] for k in 'xyz']) if len(sc)==3 else np.ones(3); P=np.zeros((len(refs),3)); W=np.zeros((len(refs),len(s.names)))
        for i,r in enumerate(refs):
            if len(r)<9: j=int(r[0]); P[i]=s.v[j]; W[i]=s.W[j]
            else: j=[int(x) for x in r[:3]]; b=np.array(r[3:6]); P[i]=b@s.v[j]+np.array(r[6:9])*S3; W[i]=np.clip(b,0,None)@s.W[j]
        W/=np.maximum(W.sum(1,keepdims=True),1e-9); return Part((P+s.off)*s.k,[[i for i,_ in f] for f in cf],[np.array([cvt[t] for _,t in f]) for f in cf],W,name=name)
    def skinpart(s,ok=None): F=[f for f,g in zip(s.f,s.fg) if g=='body' and (ok is None or all(ok[i] for i,_ in f))]; return Part(s.P,[[i for i,_ in f] for f in F],[np.array([s.vt[t] for _,t in f]) for f in F],s.W,name='skin').tidy()
    def j(s,n): return s.J[s.names.index(n)]
    def moved(s,name):  # vertices a shape target touches
        o=set()
        for l in gzip.open(D+'targets/'+name+'.target.gz','rt'):
            a=l.split()
            if len(a)==4 and a[0][0]!='#' and abs(float(a[1]))+abs(float(a[2]))+abs(float(a[3]))>.004: o.add(int(a[0]))
        m=np.zeros(len(s.v),bool); m[sorted(o)]=True; return m
def split(p):  # connected components, largest first
    par=list(range(len(p.P)))
    def f(x):
        while par[x]!=x: par[x]=par[par[x]]; x=par[x]
        return x
    for q in p.F:
        for i in q[1:]: par[f(i)]=f(q[0])
    r=np.array([f(q[0]) for q in p.F]); u,n=np.unique(r,return_counts=True); return [p.copy().keep(r==k) for k in u[np.argsort(-n)]]
def visible(p,sf,eye=None,rays=30,far=.5,seed=1):  # faces that can be seen from outside
    r=np.random.default_rng(seed); Dv=nrm(r.normal(size=(400,3))); ok=[]; VN=vnorm(p.P,p.F)
    for f in p.F:
        q=p.P[f]; c=q.mean(0); n=nrm(VN[f].mean(0)+1e-9); k=Dv[(Dv@n)>.15][:rays]; e=max(6e-4,.10*np.linalg.norm(q[2]-q[0])); ok.append(any(sf.free(c+n*e,d,far) for d in k))
    return ok
def closing(p,ok,n=16):  # small groups of dropped faces come back: no holes in the cloth
    ok=list(map(bool,ok)); ed={}
    for i,f in enumerate(p.F):
        for a,b in zip(f,f[1:]+f[:1]): ed.setdefault((min(a,b),max(a,b)),[]).append(i)
    nb={}
    for l in ed.values():
        for a in l:
            if not ok[a]: nb.setdefault(a,set()).update(b for b in l if b!=a and not ok[b])
    seen=set()
    for a in nb:
        if a in seen: continue
        st=[a]; g=[]; seen.add(a)
        while st: x=st.pop(); g.append(x); [(seen.add(y),st.append(y)) for y in nb.get(x,()) if y not in seen]
        if len(g)<=n:
            for x in g: ok[x]=True
    return ok
def raster(size,uvs,vals,out,cov,over=None):  # fills triangles of a picture; uvs in pixels (n,3,2), vals (n,3,c)
    H,W_=size
    for t,v in zip(uvs,vals):
        x0,y0=np.floor(t.min(0)-.5).astype(int); x1,y1=np.ceil(t.max(0)+.5).astype(int); x0=max(x0,0);y0=max(y0,0);x1=min(x1,W_-1);y1=min(y1,H-1)
        if x1<x0 or y1<y0: continue
        a,b,c=t; e=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(e)<1e-9: continue
        yy,xx=np.mgrid[y0:y1+1,x0:x1+1]; xx=xx+.5; yy=yy+.5; w0=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/e; w1=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/e; w2=1-w0-w1; m=(w0>=-.02)&(w1>=-.02)&(w2>=-.02)
        if not m.any(): continue
        q=w0[m][:,None]*v[0]+w1[m][:,None]*v[1]+w2[m][:,None]*v[2]; iy,ix=yy[m].astype(int),xx[m].astype(int); out[iy,ix]=q; cov[iy,ix]=1 if over is None else over
def sample(img,uv):  # bilinear, uv with v up
    h,w=img.shape[:2]; x=np.clip(uv[:,0]*w-.5,0,w-1.001); y=np.clip((1-uv[:,1])*h-.5,0,h-1.001); i,j=x.astype(int),y.astype(int); f,g=(x-i)[:,None],(y-j)[:,None]; return (img[j,i]*(1-f)+img[j,i+1]*f)*(1-g)+(img[j+1,i]*(1-f)+img[j+1,i+1]*f)*g
def spread(a,cov): i=nd.distance_transform_edt(cov==0,return_distances=False,return_indices=True); return a[i[0],i[1]]
def rgb(p,s=None): im=Image.open(p).convert('RGB'); im=im.resize((s,s),Image.LANCZOS) if s else im; return np.asarray(im).astype(np.float32)/255
def rgba(p,s=None): im=Image.open(p).convert('RGBA'); im=im.resize((s,s),Image.LANCZOS) if s else im; return np.asarray(im).astype(np.float32)/255
def arrays_id(o):
    me=o.data; me.calc_loop_triangles(); nl=len(me.loops); nt=len(me.loop_triangles); co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); lv=np.empty(nl,np.int32); me.loops.foreach_get('vertex_index',lv); nr=np.empty(nl*3,np.float32); me.corner_normals.foreach_get('vector',nr); nr=nr.reshape(-1,3); u=np.empty(nl*2,np.float32); me.uv_layers.active.data.foreach_get('uv',u); u=u.reshape(-1,2); tl=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('loops',tl); mi=np.empty(nt,np.int32); me.loop_triangles.foreach_get('material_index',mi)
    vid=lv[tl]; m3=np.repeat(mi,3); key=np.concatenate([vid[:,None],np.round(nr[tl]*100),np.round(u[tl]*8192),m3[:,None]],1).astype(np.int64); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1); rank=np.argsort(first); nid=np.empty(len(first),np.int64); nid[rank]=np.arange(len(first)); src=first[rank]; toY=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1)
    return dict(pos=toY(co[vid[src]]).astype(np.float32),nrm=toY(nr[tl][src]).astype(np.float32),uv=u[tl][src].astype(np.float32),idx=nid[inv].astype(np.uint32),mat=mi,vid=vid[src])
def toobj(p,names):  # blender object with uv, groups and material index
    me=bpy.data.meshes.new(p.name); me.from_pydata([(a[0],-a[2],a[1]) for a in p.P],[],p.F); uv=me.uv_layers.new(name='uv'); uv.data.foreach_set('uv',np.concatenate(p.U).astype(np.float32).ravel()); o=bpy.data.objects.new(p.name,me); bpy.context.scene.collection.objects.link(o)
    for b,n in enumerate(names):
        g=o.vertex_groups.new(name=n); [g.add([int(i)],float(p.W[i,b]),'REPLACE') for i in np.nonzero(p.W[:,b]>.004)[0]]
    for l in range(4): me.materials.append(bpy.data.materials.get(f'G{l}') or bpy.data.materials.new(f'G{l}'))
    me.polygons.foreach_set('material_index',np.full(len(me.polygons),p.L,np.int32)); me.update(); return o
def fromobj(o,p,names):
    me=o.data; P=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',P); P=P.reshape(-1,3); W=np.zeros((len(P),len(names))); gi=[names.index(g.name) if g.name in names else -1 for g in o.vertex_groups]
    for v in me.vertices:
        for g in v.groups:
            if gi[g.group]>=0: W[v.index,gi[g.group]]+=g.weight
    u=me.uv_layers.active.data; F=[list(q.vertices) for q in me.polygons]; U=[np.array([u[i].uv[:] for i in q.loop_indices]) for q in me.polygons]; W/=np.maximum(W.sum(1,keepdims=True),1e-9); return p.copy(P=np.stack([P[:,0],P[:,2],-P[:,1]],1).astype(float),F=F,U=U,W=W)
def thin(p,t,names,guard=None,sym=False,weld=1e-5):  # fewer triangles; guard: 0..1 per vertex, higher keeps more
    o=toobj(p,names); m=o.modifiers.new('w','WELD'); m.merge_threshold=weld; apply_mod(o,m); n=ntris(o)
    if n>t:
        m=o.modifiers.new('d','DECIMATE'); m.ratio=t/n; m.use_collapse_triangulate=True
        if sym: m.use_symmetry=True; m.symmetry_axis='X'
        if guard is not None:
            g=o.vertex_groups.new(name='guard'); me=o.data; co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); co=np.stack([co[:,0],co[:,2],-co[:,1]],1); k=guard(co); [g.add([i],float(np.clip(k[i],0,.98)),'REPLACE') for i in range(len(k))]; m.vertex_group='guard'; m.invert_vertex_group=True; m.vertex_group_factor=2e-4
        apply_mod(o,m)
    r=fromobj(o,p,names); bpy.data.objects.remove(o); return r
def occl(P,N,bvs,rays=30,far=.30,seed=2):
    r=np.random.default_rng(seed); Dv=nrm(r.normal(size=(rays*3,3))); O=np.zeros(len(P))
    for i in range(len(P)):
        k=Dv[(Dv@N[i])>.12][:rays]; w=k@N[i]; h=0
        for q,ww in zip(k,w):
            for b in bvs:
                t=b.ray_cast(Vector(P[i]+N[i]*.004),Vector(q),far)
                if t[0] is not None: h+=ww*(1-(t[3]/far)**.7*.6); break
        O[i]=h/w.sum()
    return np.clip(O,0,1)
