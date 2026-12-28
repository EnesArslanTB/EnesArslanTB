# rocks (from CC0 scans, recoloured to basalt) and modelled basalt column clusters
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
import props
from PIL import Image
OUT,TIL=props.OUT,props.TIL
R={'rk_a':('boulder_01','boulder',1100,300,70,1.9),'rk_b':('namaqualand_boulder_02','boulder',1300,320,80,1.6),'rk_c':('namaqualand_boulder_03','LOD0',900,240,60,1.4),
 'rk_d':('namaqualand_boulder_04','boulder',900,240,60,1.4),'rk_e':('namaqualand_boulder_05','boulder',700,200,50,1.2),'rk_f':('namaqualand_boulder_06','boulder',800,220,60,1.2),
 'rk_g':('rock_moss_set_01','rock01',700,200,50,1),'rk_h':('rock_moss_set_01','rock03',700,200,50,1),'rk_i':('rock_moss_set_01','rock05',700,200,50,1),
 'rk_j':('rock_moss_set_02','rock08',700,200,50,1),'rk_k':('rock_moss_set_02','rock10',700,200,50,1),'rk_l':('rock_moss_set_02','rock12',700,200,50,1),'rk_m':('rock_07','',300,100,40,1)}
def basalt(im):
    a=np.asarray(im.convert('RGB')).astype(np.float32)/255; l=a@np.array([.3,.59,.11],np.float32); lo,hi=np.percentile(l,3),np.percentile(l,97); t=np.clip((l-lo)/(hi-lo),0,1)**1.15
    k=np.array([[.13,.135,.145],[.33,.335,.34],[.58,.575,.555]],np.float32); u=t[...,None]; c=np.where(u<.5,k[0]+(k[1]-k[0])*u*2,k[1]+(k[2]-k[1])*(u*2-1)); ch=a-l[...,None]
    return Image.fromarray((np.clip(c+ch*.22,0,1)*255).astype(np.uint8))
def rock(pid):
    src,flt,t0,t1,t2,sc=R[pid]; reset(); obs=import_gltf(PH+f'{src}/{src}.gltf'); ms=[o for o in meshes(obs) if flt in o.name]
    for o in ms: bake_xf(o)
    o=join(ms); m=o.data.materials[0]; ims=props.images_of(m); t=os.path.basename(ims['a']).replace('_diff_1k.jpg','')+'_b'
    if not os.path.exists(TIL+t+'_a.png'):
        f=S+f'out/_{t}{os.getpid()}.png'; basalt(Image.open(ims['a'])).save(f); ims=dict(ims,a=f); props.tiles(t,ims,512,{}); os.remove(f)
    n0=ntris(o); lo,hi=bbox(o); c=(lo+hi)/2; h=(hi-lo)[2]; o.data.transform(Matrix.Translation((-c[0],-c[1],-lo[2]-h*.06))); o.data.transform(Matrix.Scale(sc,4)); r={}
    for k,q in enumerate((t0,t1,t2)):
        decimate(o,q); props.smooth(o,55); d=arrays(o)
        for z in ('pos','nrm','uv','idx','mat'): r[f'{z}{k}']=d[z]
    lo,hi=bbox(o); np.savez_compressed(OUT+pid+'.npz',**r,tex=np.array([t]),size=512); print(pid,n0,[len(r[f'idx{k}'])//3 for k in range(3)],np.round(hi-lo,2))
# ---- basalt columns: hexagonal prisms with chipped, slightly domed tops
def columns(pid,cells,tilt=0.0,seed=1,lod=0):
    rng=np.random.default_rng(seed); V=[];F=[];U=[]
    for (x,z,r,h,b) in cells:
        a0=rng.uniform(0,6.28); k=6 if lod<2 else 4; rad=r*rng.uniform(.93,1.04,k); an=a0+np.arange(k)*2*np.pi/k+rng.normal(0,.07,k); px=x+rad*np.cos(an); pz=z+rad*np.sin(an); bev=.07*r/.3; lean=tilt*h
        dx,dz=rng.normal(0,.012)*h+lean,rng.normal(0,.012)*h
        rings=[(b,0,0)]+([(b+(h-b)*q,0,rng.uniform(.0,.012)) for q in (.35,.68)] if lod==0 else [])+[(h-bev,0,0),(h,bev,0)] if lod<2 else [(b,0,0),(h,bev,0)]
        i0=len(V); u0=rng.uniform(0,4); v0=rng.uniform(0,4); tw=rng.uniform(-.05,.05,3)
        for (y,ins,jit) in rings:
            f=(y-b)/(h-b+1e-6)
            for j in range(k+1): q=j%k; s=1-ins/rad[q]+jit; V.append((x+(px[q]-x)*s+dx*f,-(z+(pz[q]-z)*s+dz*f),y)); U.append((u0+j*r*1.02/2.2,v0+y/2.2))
        n=len(rings)
        for i in range(n-1):
            for j in range(k): a=i0+i*(k+1)+j; F.append((a+1,a,a+k+1,a+k+2))
        c=len(V); V.append((x+dx,-(z+dz),h+rng.uniform(-.01,.03))); U.append((u0+.3,v0+.3)); t0=len(V)
        for j in range(k+1): q=j%k; s=1-bev/rad[q]; V.append((x+(px[q]-x)*s+dx,-(z+(pz[q]-z)*s+dz),h)); U.append((u0+.3+(px[q]-x)/2.2,v0+.3+(pz[q]-z)/2.2))
        for j in range(k): F.append((c,t0+j+1,t0+j))
    me=bpy.data.meshes.new(pid); me.from_pydata(V,[],F); me.update(); uv=me.uv_layers.new(name='uv'); vi=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',vi); uv.data.foreach_set('uv',np.array(U,np.float32)[vi].ravel())
    o=bpy.data.objects.new(pid,me); bpy.context.scene.collection.objects.link(o); return o
def hexcells(w,d,r,hf,seed,keep=1.):
    rng=np.random.default_rng(seed); out=[]; sx=r*np.sqrt(3)*.985; sz=r*1.5*.985; ny=int(d/sz)+1; nx=int(w/sx)+1
    for j in range(ny):
        for i in range(nx):
            x=(i-(nx-1)/2+(j%2)*.5)*sx; z=(j-(ny-1)/2)*sz; h=hf(x,z,rng)
            if h>0.05 and rng.random()<keep: out.append((x+rng.normal(0,.012),z+rng.normal(0,.012),r*1.0,h,-.8))
    return out
C={ # wall: tall organ-pipe cliff piece, steps: causeway floor, stack: free-standing crown, low: small cluster
 'bz_wall':lambda s:hexcells(8.4,2.6,.36,lambda x,z,r:9.2-1.1*abs(x)/4.2+1.3*np.sin(x*.9+s)-2.6*max(0,z)/1.3*r.uniform(.5,1.5)+r.normal(0,.35),s),
 'bz_wall2':lambda s:hexcells(6.6,2.4,.33,lambda x,z,r:6.0-.5*abs(x)+.8*np.sin(x*1.3+s)-2.2*max(0,z)/1.2*r.uniform(.4,1.6)+r.normal(0,.3),s),
 'bz_steps':lambda s:hexcells(7.,6.,.40,lambda x,z,r:max(0,1.7-.42*np.hypot(x,z*1.1)+r.normal(0,.16)),s,.96),
 'bz_stack':lambda s:hexcells(3.6,3.4,.33,lambda x,z,r:max(0,5.6-1.25*np.hypot(x,z)**1.3+r.normal(0,.35)),s),
 'bz_low':lambda s:hexcells(2.8,2.2,.30,lambda x,z,r:max(0,1.35-.62*np.hypot(x,z)+r.normal(0,.2)),s,.92)}
def bz(pid):
    s=sum(map(ord,pid)); r={}
    for k in range(3):
        reset(); o=columns(pid,C[pid](s%17+1),seed=s%17+3,lod=k)
        if k==2: decimate(o,max(60,ntris(o)//2))
        props.smooth(o,32); d=arrays(o)
        for z in ('pos','nrm','uv','idx','mat'): r[f'{z}{k}']=d[z]
    lo,hi=bbox(o); np.savez_compressed(OUT+pid+'.npz',**r,tex=np.array(['@dark_rock']),size=0); print(pid,[len(r[f'idx{k}'])//3 for k in range(3)],np.round(hi-lo,2))
for a in sys.argv[1:]:
    try: bz(a) if a.startswith('bz') else rock(a)
    except Exception as e: import traceback; print('FAIL',a); traceback.print_exc()
