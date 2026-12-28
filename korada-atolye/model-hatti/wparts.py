# shapes for the hard parts of the clothes; every part keeps its own uv, texture layer and bone weights
from wbase import *
class Parts:
    def __init__(s): s.P=[];s.F=[];s.U=[];s.L=[];s.W=[];s.n=0
    def add(s,P,F,U,lay,W,flip=False):
        P=np.asarray(P,float); W=np.asarray(W,float); W=np.repeat(W[None],len(P),0) if W.ndim==1 else W; s.P.append(P); s.F+= [[int(i)+s.n for i in (f[::-1] if flip else f)] for f in F]; s.U.append(np.asarray(U,float)); s.L+=[lay]*len(F); s.W.append(W); s.n+=len(P); return s
    def get(s): return np.concatenate(s.P),s.F,np.concatenate(s.U),np.array(s.L),np.concatenate(s.W)
def bw(**k): w=np.zeros(NB); [w.__setitem__(bi(n),v) for n,v in k.items()]; return w/w.sum()
def grid(nu,nv,fn,rect=(0,0,1,1),closed=False):  # rect: x0,y0,x1,y1 in the picture (y down)
    P=[];U=[];F=[]
    for j in range(nv+1):
        for i in range(nu+1): P.append(fn(i/nu,j/nv)); U.append((rect[0]+(rect[2]-rect[0])*i/nu,1-(rect[1]+(rect[3]-rect[1])*j/nv)))
    for j in range(nv):
        for i in range(nu): a=j*(nu+1)+i; F.append([a,a+nu+1,a+nu+2,a+1])
    return np.array(P,float),F,np.array(U)
def frame(z,up=(0,1,0)): z=nrm(np.asarray(z,float)); x=np.cross(up,z); x=nrm(x if np.linalg.norm(x)>1e-6 else np.cross((1,0,0),z)); return np.stack([x,np.cross(z,x),z],1)
def lathe(prof,seg,rect,o=(0,0,0),ax=(0,1,0),up=(0,0,1),sx=1.,sz=1.,a0=0.,a1=2*np.pi):  # prof: (radius, height) outside to the right when going up
    pr=np.array(prof,float); R=frame(ax,up); l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pr,axis=0),axis=1))]; l/=l[-1]; P=[];U=[];F=[]
    for j,(r,h) in enumerate(pr):
        for i in range(seg+1): a=a0+(a1-a0)*i/seg; P.append(np.asarray(o)+R@np.array([r*np.sin(a)*sx,r*np.cos(a)*sz,h])); U.append((rect[0]+(rect[2]-rect[0])*i/seg,1-(rect[3]+(rect[1]-rect[3])*l[j])))
    for j in range(len(pr)-1):
        for i in range(seg): a=j*(seg+1)+i; F.append([a,a+seg+1,a+seg+2,a+1])
    P=np.array(P); n=np.zeros(3); f=F[len(F)//2]; c=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]); m=P[f].mean(0)-np.asarray(o); m=m-(m@R[:,2])*R[:,2]
    if len(pr)>1 and c@m<0 and np.linalg.norm(m)>1e-5: F=[q[::-1] for q in F]
    return P,F,np.array(U)
def tube(pts,r,seg,rect,rep=1.,cap=True):  # smooth tube through points
    p=np.array(pts,float); n=len(p); r=np.broadcast_to(np.asarray(r,float),(n,)); t=nrm(np.gradient(p,axis=0)); x=nrm(np.cross(t[0],(0,1,.2))); P=[];U=[];F=[]; l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; l/=l[-1]
    for i in range(n):
        x=nrm(x-t[i]*(x@t[i])); y=np.cross(t[i],x)
        for k in range(seg+1): a=2*np.pi*k/seg; P.append(p[i]+(x*np.cos(a)+y*np.sin(a))*r[i]); U.append((rect[0]+(rect[2]-rect[0])*k/seg,1-(rect[1]+(rect[3]-rect[1])*l[i])))
    for i in range(n-1):
        for k in range(seg): a=i*(seg+1)+k; F.append([a,a+1,a+seg+2,a+seg+1])
    return np.array(P),F,np.array(U)
def spline(c,n=24):  # catmull rom through control points
    c=np.array(c,float); c=np.concatenate([[2*c[0]-c[1]],c,[2*c[-1]-c[-2]]]); out=[]
    for i in range(1,len(c)-2):
        for k in range(n): t=k/n; a,b,q,e=c[i-1:i+3]; out.append(.5*((2*b)+(-a+q)*t+(2*a-5*b+4*q-e)*t*t+(-a+3*b-3*q+e)*t**3))
    return np.array(out+[c[-2]])
def box(o,R,s,rect,bev=.006):  # rounded box: three slabs of rings
    w,h,z=np.array(s)/2; b=bev; ring=[(-w+b,-h),(w-b,-h),(w,-h+b),(w,h-b),(w-b,h),(-w+b,h),(-w,h-b),(-w,-h+b)]; lv=[(-z,b),(-z+b,0),(z-b,0),(z,b)]; P=[];U=[];F=[]; m=len(ring); per=2*(s[0]+s[1])
    for q,(zz,sh) in enumerate(lv):
        for i in range(m+1): x,y=ring[i%m]; P.append((x*(1-sh/w),y*(1-sh/h),zz)); U.append((rect[0]+(rect[2]-rect[0])*i/m,1-(rect[1]+(rect[3]-rect[1])*(zz+z)/(2*z))))
    for q in range(3):
        for i in range(m): a=q*(m+1)+i; F.append([a,a+1,a+m+2,a+m+1])
    for q,fl in((0,True),(3,False)):
        k=len(P); 
        for i in range(m): x,y=ring[i]; P.append((x*(1-b/w),y*(1-b/h),lv[q][0])); U.append((rect[0]+(rect[2]-rect[0])*(x/(2*w)+.5),1-(rect[1]+(rect[3]-rect[1])*(.5-y/(2*h)))))
        f=list(range(k,k+m)); F.append(f[::-1] if fl else f)
    return np.array(P)@np.asarray(R).T+np.asarray(o),F,np.array(U)
def ribbon(p,n,w,h,rect,rep=1):  # flat strap lying on a surface: points and normals along it
    p=np.array(p,float); n=nrm(np.array(n,float)); t=nrm(np.gradient(p,axis=0)); s=nrm(np.cross(t,n)); P=[];U=[];F=[]; l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; l/=l[-1]
    for i in range(len(p)):
        for (a,b,u) in((-.5,-.35,0),(-.5,.75,.06),(-.43,1,.12),(.43,1,.88),(.5,.75,.94),(.5,-.35,1)): P.append(p[i]+s[i]*a*w+n[i]*b*h); U.append((rect[0]+(rect[2]-rect[0])*l[i],1-(rect[1]+(rect[3]-rect[1])*u)))
    for i in range(len(p)-1):
        for k in range(5): a=i*6+k; F.append([a,a+1,a+7,a+6])
    P=np.array(P); f=F[2]; c=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])
    if c@n[0]<0: F=[q[::-1] for q in F]
    return P,F,np.array(U)
class Surf:  # projects paths on a mesh
    def __init__(s,P,F): s.P=np.asarray(P); s.F=F; s.bv=BVHTree.FromPolygons([tuple(p) for p in s.P],[tuple(map(int,f)) for f in F])
    def cast(s,o,di,far=1.): 
        o=np.asarray(o,float); di=nrm(np.asarray(di,float)); h=s.bv.ray_cast(Vector(o+di*far),Vector(-di),far*1.4); 
        return (np.array(h[0]),(np.array(h[1]) if np.array(h[1])@di>0 else -np.array(h[1]))) if h[0] is not None else (None,None)
    def near(s,p): h=s.bv.find_nearest(Vector(p)); return np.array(h[0]),np.array(h[1])
def relax(p,it=2):
    p=np.array(p,float)
    for _ in range(it): p[1:-1]=p[1:-1]*.5+(p[:-2]+p[2:])*.25
    return p
def occl(P,N,bvs,rays=40,far=.32,seed=2):  # share of the hemisphere that is covered
    r=np.random.default_rng(seed); D=nrm(r.normal(size=(rays*3,3))); O=np.zeros(len(P))
    for i in range(len(P)):
        k=D[(D@N[i])>.12][:rays]; w=k@N[i]; h=0
        for q,ww in zip(k,w):
            for b in bvs:
                t=b.ray_cast(Vector(P[i]+N[i]*.004),Vector(q),far)
                if t[0] is not None: h+=ww*(1-(t[3]/far)**.7*.6); break
        O[i]=h/w.sum()
    return np.clip(O,0,1)
def finish(name,Pk,tris,extra=(),ao=True,hide=0,split=50):  # Parts -> three levels of detail with weights, uv, layer, occlusion
    P,F,U,L,W=Pk.get(); r={}
    base=mesh(name,P,F,U); base.data.materials.clear(); [base.data.materials.append(bpy.data.materials.get(f'W{l}') or bpy.data.materials.new(f'W{l}')) for l in range(8)]; base.data.polygons.foreach_set('material_index',L.astype(np.int32))
    for b in range(NB):
        nz=np.nonzero(W[:,b]>.004)[0]; g=base.vertex_groups.new(name=NM[b]); [g.add([int(i)],float(W[i,b]),'REPLACE') for i in nz]
    m=base.modifiers.new('w','WELD'); m.merge_threshold=2e-5; apply_mod(base,m); base.data.update(); from raider import arrays_id
    for k,t in enumerate(tris):
        o=base
        if t: decimate(o,t)
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(split)); me=o.data; w=np.zeros((len(me.vertices),NB),np.float32)
        for v in me.vertices:
            for g in v.groups: w[v.index,g.group]+=g.weight
        a=arrays_id(o); w=w[a['vid']]; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-6); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); lay=np.zeros(len(a['pos']),np.uint8); lay[a['idx'].reshape(-1,3).ravel()]=np.repeat(a['mat'],3); col=np.zeros((len(lay),4),np.uint8)
        if ao: I=a['idx'].reshape(-1,3); bv=BVHTree.FromPolygons([tuple(p) for p in a['pos'].astype(float)],[tuple(map(int,f)) for f in I]); col[:,0]=np.round(np.clip(occl(a['pos'].astype(float),a['nrm'].astype(float),[bv,*extra],rays=26 if k else 34)*1.02-.05,0,.86)*255)
        r.update({f'pos{k}':a['pos'],f'nrm{k}':a['nrm'],f'uv{k}':a['uv'],f'idx{k}':a['idx'],f'lay{k}':lay,f'ji{k}':top.astype(np.uint8),f'jw{k}':q.astype(np.uint8),f'col{k}':col})
    np.savez_compressed(OUT+name+'.npz',**r); print(name,[len(r[f'idx{k}'])//3 for k in range(len(tris))],len(r['pos0']))

ARMB=['clavicle_r','upperarm_r','lowerarm_r','hand_r']+[f'{f}_0{k}_r' for f in('index','middle','ring','pinky','thumb') for k in(1,2,3)]
def sleeve(name,K,tris,tmin=.12):  # right arm for the first person view, weights only on the arm chain
    P,F,U,L,W=K.get(); ix=[bi(n) for n in ARMB]; a=W[:,ix].sum(1); sh=JB[ix[1]]; e=JB[ix[2]]; ax=nrm(e-sh); t=((P-sh)@ax)/np.linalg.norm(e-sh); ok=(a>.6)&(P[:,0]<-.15)&((t>tmin)|(W[:,ix[2:]].sum(1)>.4)); R_=Parts(); k=0; keep=[]; uc=[]; ly=[]
    for f,l in zip(F,L):
        if ok[f].all(): keep.append(f); uc.append(U[k:k+len(f)]); ly.append(l)
        k+=len(f)
    u=np.unique(np.concatenate(keep)); m=np.full(len(P),-1); m[u]=np.arange(len(u)); w=np.zeros((len(u),NB)); w[:,ix]=W[u][:,ix]; w/=w.sum(1,keepdims=True); R_.P=[P[u]]; R_.F=[[int(m[i]) for i in f] for f in keep]; R_.U=[np.concatenate(uc)]; R_.L=ly; R_.W=[w]; R_.n=len(u); finish(name,R_,(tris,))
