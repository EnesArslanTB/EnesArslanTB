# generates foliage card atlases (fir, pine, birch, shrubs) from modelled twigs, needles and leaves
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
from PIL import Image
rng=np.random.default_rng(7)
class Soup:
    def __init__(s): s.v=[];s.f=[];s.c=[];s.n=0
    def add(s,v,f,c):
        v=np.asarray(v,np.float32); s.v.append(v); s.f.append(np.asarray(f,np.int64)+s.n); s.c.append(np.broadcast_to(np.asarray(c,np.float32),(len(v),3)).copy()); s.n+=len(v)
    def tube(s,p,r0,r1,c,k=6):
        p=np.asarray(p,float); m=len(p); V=[];F=[]
        for i in range(m):
            t=p[min(i+1,m-1)]-p[max(i-1,0)]; t/=np.linalg.norm(t)+1e-9; a=np.cross(t,[0.13,0.2,0.97]); a/=np.linalg.norm(a)+1e-9; b=np.cross(t,a); r=r0+(r1-r0)*i/(m-1)
            for j in range(k): w=2*np.pi*j/k; V.append(p[i]+r*(np.cos(w)*a+np.sin(w)*b))
        for i in range(m-1):
            for j in range(k): a0=i*k+j;a1=i*k+(j+1)%k; F+= [[a0,a1,a1+k],[a0,a1+k,a0+k]]
        s.add(V,F,c)
    def blades(s,base,dir,up,L,W,c,tipc=None):
        # thin tapered quads (n,3): used for needles
        n=len(base); side=np.cross(dir,up); side/=np.linalg.norm(side,axis=1,keepdims=True)+1e-9
        L=np.broadcast_to(L,n)[:,None]; W=np.broadcast_to(W,n)[:,None]
        a=base-side*W/2; b=base+side*W/2; m1=base+dir*L*.55-side*W*.5; m2=base+dir*L*.55+side*W*.5; t=base+dir*L
        V=np.stack([a,b,m2,m1,t],1).reshape(-1,3); i=np.arange(n)[:,None]*5
        F=np.concatenate([i+[0,1,2],i+[0,2,3],i+[3,2,4]],0)
        c=np.broadcast_to(c,(n,3)); tc=c if tipc is None else np.broadcast_to(tipc,(n,3))
        C=np.stack([c,c,(c+tc)/2,(c+tc)/2,tc],1).reshape(-1,3)
        s.v.append(V.astype(np.float32)); s.f.append(F+s.n); s.c.append(C.astype(np.float32)); s.n+=len(V)
    def leaf(s,p,d,up,L,W,c,fold=.25,shape=((0,.0),(.18,.62),(.42,1.),(.72,.62),(1,0))):
        d=d/np.linalg.norm(d); sd=np.cross(d,up); sd/=np.linalg.norm(sd)+1e-9; nn=np.cross(sd,d); V=[];F=[]
        for t,w in shape: q=p+d*L*t-nn*L*.18*t*t; V+= [q-sd*W*w/2+nn*W*w*fold,q,q+sd*W*w/2+nn*W*w*fold]
        for i in range(len(shape)-1):
            a=i*3; F+=[[a,a+1,a+4],[a,a+4,a+3],[a+1,a+2,a+5],[a+1,a+5,a+4]]
        s.add(V,F,c)
    def obj(s,name='card'):
        v=np.concatenate(s.v); f=np.concatenate(s.f); c=np.concatenate(s.c)
        me=bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co',v.ravel()); me.loops.add(len(f)*3); me.loops.foreach_set('vertex_index',f.ravel().astype(np.int32))
        me.polygons.add(len(f)); me.polygons.foreach_set('loop_start',np.arange(0,len(f)*3,3,dtype=np.int32)); me.update(calc_edges=True)
        ca=me.color_attributes.new('c','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.concatenate([c,np.ones((len(c),1),np.float32)],1).ravel())
        o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def V(*a): return np.array(a,float)
def rot2(d,a): c,s=np.cos(a),np.sin(a); return V(d[0]*c-d[1]*s,d[0]*s+d[1]*c,d[2])
# --- species. cards lie in the XY plane, stem base at (0,0), growing to +Y (length 1)
G0,G1=V(.030,.062,.028),V(.085,.150,.052)
def needles(S,p0,p1,sp,L,W,ang,c0,c1,z=.35,age=0.5):
    d=p1-p0; ln=np.linalg.norm(d); d=d/ln; n=max(2,int(ln/sp)); t=(np.arange(n)+rng.random(n))/n
    for side in (-1,1,0):
        a=(ang+rng.normal(0,.12,n))*(side if side else rng.choice([-1,1],n)*.55); c,s=np.cos(a),np.sin(a)
        dr=np.stack([d[0]*c-d[1]*s,d[0]*s+d[1]*c,np.full(n,d[2])+rng.normal(.12,.18,n)+(z if side==0 else 0)],1); dr/=np.linalg.norm(dr,axis=1,keepdims=True)
        m=np.clip(rng.normal(age,.22,n)+t*.25,0,1)[:,None]; col=c0*(1-m)+c1*m
        S.blades(p0+d*ln*t[:,None],dr,np.tile(V(0,0,1),(n,1)),L*(1-.25*t)*rng.uniform(.8,1.1,n),W,col*.9,col*1.15)
def fir(S,seed,dens=1.):
    global rng; rng=np.random.default_rng(seed); br=V(.075,.048,.03)
    bend=rng.uniform(-.05,.05); stem=lambda t: V(bend*np.sin(t*2.2)+.012*np.sin(t*9+seed),t,.03*t-.05*t*t)
    S.tube([stem(t) for t in np.linspace(0,1,14)],.011,.002,br)
    for i in range(16): needles(S,stem(.25+.75*i/16),stem(.25+.75*(i+1)/16),.0042,.026,.0026,.9,G0,G1,age=.35+.5*i/16)
    t=.05; side=1
    while t<.97:
        w=.47*(1-t)**.82*min(1,.45+t/.16)*rng.uniform(.82,1.08); a=(1.02-.42*t)*side+rng.normal(0,.05); p=stem(t); d=rot2(V(0,1,0),-a); drop=rng.uniform(.02,.16)
        q=lambda u,p=p,d=d,w=w,drop=drop,side=side: p+rot2(d,.28*u*side)*w*u-V(0,0,1)*drop*w*u*u
        n=max(3,int(w/.05)); S.tube([q(u) for u in np.linspace(0,1,n+1)],.0042,.0012,br,4)
        for k in range(n): needles(S,q(k/n),q((k+1)/n),.0044,.0255,.0027,.95,G0,G1,age=.2+.6*k/n)
        u=.16; s2=1
        while u<.93 and w>.1:
            l2=w*.44*(1-u)**.75*rng.uniform(.75,1.1); d2=rot2(rot2(d,.28*u*side),-s2*rng.uniform(.68,.95)); p2=q(u); e=p2+d2*l2-V(0,0,1)*rng.uniform(0,.12)*l2
            if l2>.022: S.tube([p2,(p2+e)/2,e],.0022,.001,br,3); needles(S,p2,e,.0044,.0235,.0027,1.,G0,G1,age=.35+.4*u)
            u+=rng.uniform(.05,.075)/max(w,.12)*.5/dens; s2=-s2
        t+=rng.uniform(.016,.027)/dens; side=-side
P0,P1=V(.045,.080,.040),V(.115,.165,.070)
def pine(S,seed):
    global rng; rng=np.random.default_rng(seed); br=V(.16,.095,.055)
    def tuft(p,d,l,n):
        S.tube([p,p+d*l*.5,p+d*l],.006,.003,br,5); t=rng.random(n)**.75; b=p+d*l*(.15+.85*t)[:,None]
        a=rng.uniform(-1,1,n)*(1.25-.75*t); c,s=np.cos(a),np.sin(a); z=rng.normal(.1,.5,n)*(1-.5*t)
        dr=np.stack([d[0]*c-d[1]*s,d[0]*s+d[1]*c,z],1); dr/=np.linalg.norm(dr,axis=1,keepdims=True); m=np.clip(rng.normal(.45,.25,n)+t*.2,0,1)[:,None]; col=P0*(1-m)+P1*m
        S.blades(b,dr,np.tile(V(0,0,1),(n,1)),rng.uniform(.14,.215,n),.0034,col*.85,col*1.2)
    stem=lambda t: V(.05*np.sin(t*3+seed),t*.8,0); S.tube([stem(t) for t in np.linspace(0,1,8)],.014,.006,br); tuft(stem(.86),V(.05,1,0)/1.0012,.15,420)
    for k,t in enumerate(np.linspace(.22,.86,8)):
        s=1 if (k+seed)%2 else -1; a=s*rng.uniform(.55,1.05); d=rot2(V(0,1,0),-a); p=stem(t); l=rng.uniform(.13,.27)*(1.15-.5*t); S.tube([p,p+d*l],.007,.005,br,5); tuft(p+d*l,rot2(d,s*.3),.12,360)
        if l>.18: tuft(p+d*l*.5,rot2(d,-s*.7),.09,240)
B0,B1=V(.42,.42,.42),V(.80,.80,.80) # birch leaves are neutral: tinted per tree in the shader
def birch(S,seed):
    global rng; rng=np.random.default_rng(seed); br=V(.10,.05,.035)
    def twig(p,d,l,lv):
        n=max(3,int(l/.045)); pts=[p]; q=p.copy(); dd=d.copy()
        for i in range(n):
            dd=dd+V(rng.normal(0,.10),rng.normal(0,.10)+.02,rng.normal(0,.06)); dd/=np.linalg.norm(dd); q=q+dd*l/n; pts.append(q)
            for s in (-1,1):
                if rng.random()<.92 and (lv>0 or i>n*.15):
                    a=s*rng.uniform(.5,1.2); ld=rot2(dd,-a)+V(0,0,rng.normal(.05,.35)); m=rng.random(); ps=q+rot2(dd,-a)*.010; L=rng.uniform(.050,.078)
                    S.leaf(ps,ld,V(rng.normal(0,.4),rng.normal(0,.4),1),L,L*rng.uniform(.62,.78),(B0*(1-m)+B1*m)*V(1,1,1),fold=rng.uniform(.05,.3))
            if lv<2 and i>0 and rng.random()<(.95 if lv==0 else .45): s=1 if (i+lv)%2 else -1; twig(q,rot2(dd,-s*rng.uniform(.5,.95)),l*rng.uniform(.34,.52)*(1-.45*i/n),lv+1)
        S.tube(pts,.0075/(1+lv*1.4),.002,br,4)
    twig(V(0,0,0),V(rng.normal(0,.1),1,0),.88,0)
def heather(S,seed):   # funda: low shrub with violet bloom
    global rng; rng=np.random.default_rng(seed)
    for k in range(46):
        a=rng.normal(0,.40); d=V(np.sin(a),np.cos(a),rng.normal(0,.2)); d/=np.linalg.norm(d); l=rng.uniform(.5,.93)*(1-.35*abs(a)); p=V(rng.normal(0,.05),0,rng.normal(0,.03)); pts=[p]; q=p.copy()
        for i in range(8): d=d+V(rng.normal(0,.05),.05,rng.normal(0,.04)); d/=np.linalg.norm(d); q=q+d*l/8; pts.append(q)
        S.tube(pts,.0045,.0016,V(.13,.08,.055),4)
        for i in range(1,8): needles(S,pts[i],pts[i+1],.0040,.017,.0034,.8,V(.05,.075,.035),V(.12,.15,.06))
        for i in range(4,9):
            n=int(rng.integers(8,18)); t=rng.random(n)[:,None]; b=pts[i-1]*(1-t)+pts[i]*t+rng.normal(0,.010,(n,3)); m=rng.random((n,1)); c=V(.30,.09,.27)*(1-m)+V(.62,.30,.56)*m
            for bb,cc in zip(b,c): S.leaf(bb,rng.normal(0,1,3)+V(0,.3,.6),V(.1,.2,1),.017,.013,cc,fold=.3)
def juniper(S,seed):
    global rng; rng=np.random.default_rng(seed)
    for k in range(26):
        a=rng.normal(0,.55); d=V(np.sin(a),np.cos(a),rng.normal(0,.2)); l=rng.uniform(.45,.92)*(1-.3*abs(a)); p=V(rng.normal(0,.06),0,0); q=p.copy(); d/=np.linalg.norm(d)
        for i in range(9):
            d=d+V(rng.normal(0,.09),.04,rng.normal(0,.05)); d/=np.linalg.norm(d); e=q+d*l/9; S.tube([q,e],.005,.004,V(.12,.075,.05),4); needles(S,q,e,.0035,.028,.0032,.7,V(.045,.085,.062),V(.13,.20,.13))
            if i>1:
                for s in (-1,1): f=e+rot2(d,s*rng.uniform(.5,.9))*rng.uniform(.05,.13); needles(S,e,f,.0036,.026,.0032,.7,V(.045,.085,.062),V(.14,.21,.14))
            q=e
def berry(S,seed):  # yaban mersini: leafy bush with dark-blue berries
    global rng; rng=np.random.default_rng(seed)
    for k in range(17):
        a=rng.normal(0,.55); d=V(np.sin(a),np.cos(a),rng.normal(0,.25)); d/=np.linalg.norm(d); l=rng.uniform(.5,.9)*(1-.25*abs(a)); q=V(rng.normal(0,.05),0,0); pts=[q]
        for i in range(12):
            d=d+V(rng.normal(0,.12),.02,rng.normal(0,.08)); d/=np.linalg.norm(d); q=q+d*l/12; pts.append(q)
            if i>1:
                for s in (-1,1): m=rng.random(); L=rng.uniform(.055,.085); S.leaf(q,rot2(d,s*rng.uniform(.5,1.2))+V(0,0,rng.normal(.1,.3)),V(rng.normal(0,.3),rng.normal(0,.3),1),L,L*.55,V(.055,.115,.045)*(1-m)+V(.16,.23,.075)*m)
                if rng.random()<.28:
                    c=q+V(rng.normal(0,.03),rng.normal(-.01,.02),.05); th=np.linspace(0,2*np.pi,9)[:-1]; r=.0165
                    S.add(np.concatenate([[c+V(0,0,r)],c+r*np.stack([np.cos(th),np.sin(th),0*th],1)]),[[0,1+i2,1+(i2+1)%8] for i2 in range(8)],V(.07,.08,.24))
        S.tube(pts,.006,.002,V(.12,.07,.04),4)
def fernc(S,seed):  # one frond
    global rng; rng=np.random.default_rng(seed); stem=lambda t: V(.10*np.sin(t*1.8)*(1 if seed%2 else -1),t,.1*t-.25*t*t); S.tube([stem(t) for t in np.linspace(0,1,16)],.008,.002,V(.12,.13,.05),5)
    for t in np.linspace(.10,.985,38):
        w=.30*np.sin(np.pi*min(1,(t+.10)))**.9*(1.08-t*.75)+.012
        for s in (-1,1):
            d=rot2(V(0,1,0),-s*(1.25-.45*t)); n=max(3,int(w/.014)); m0=V(.05,.12,.035); m1=V(.15,.26,.07)
            for k in range(n):
                u=(k+.5)/n; p=stem(t)+d*w*u-V(0,0,1)*.15*w*u*u; l2=.034*(1-u)**.7*(1.15-t*.5)+.006; m=rng.random()*.6+.4*u
                for s2 in (-1,1): S.leaf(p,rot2(d,s2*1.05),V(0,0,1),l2,l2*.5,m0*(1-m)+m1*m,fold=.1,shape=((0,.7),(.5,.9),(1,0)))
def tussock(S,seed,c0=V(.24,.21,.10),c1=V(.55,.48,.26),heads=True):  # tall dry grass
    global rng; rng=np.random.default_rng(seed)
    for k in range(150):
        a=rng.normal(0,.30); l=rng.uniform(.45,.98); b=V(rng.normal(0,.07),0,rng.normal(0,.03)); m=rng.random(); c=c0*(1-m)+c1*m; q=b.copy(); d=V(np.sin(a),np.cos(a),rng.normal(0,.1)); n=8; W=rng.uniform(.006,.0105); VV=[];F=[]
        for i in range(n+1):
            sd=V(d[1],-d[0],0); w=W*(1-(i/n)**2.2)+.0008; VV+=[q-sd*w/2,q+sd*w/2]; d=d+V(np.sign(a+.001)*.055*rng.uniform(.4,1.6),-.02,0); d/=np.linalg.norm(d); q=q+d*l/n
        for i in range(n): F+=[[2*i,2*i+1,2*i+3],[2*i,2*i+3,2*i+2]]
        S.add(VV,F,np.linspace(.65,1.12,2*(n+1))[:,None]*c)
        if heads and k%5==0:
            for i in range(26): u=rng.random(); S.leaf(q-d*u*.16,rot2(d,rng.normal(0,.5)),V(0,0,1),.022,.006,c1*rng.uniform(.8,1.2),shape=((0,.3),(.5,1),(1,0)))
def flowers(S,seed,pet=V(.85,.62,.10)):
    global rng; rng=np.random.default_rng(seed)
    for k in range(30): a=rng.normal(0,.7); m=rng.random(); S.leaf(V(rng.normal(0,.05),0,0),V(np.sin(a),np.cos(a),rng.normal(0,.3)),V(0,.2,1),rng.uniform(.2,.42),.055,V(.05,.11,.035)*(1-m)+V(.14,.23,.07)*m,fold=.15)
    for k in range(11):
        a=rng.normal(0,.32); l=rng.uniform(.5,.9); d=V(np.sin(a),np.cos(a),0); p=V(rng.normal(0,.04),0,0); e=p+d*l; S.tube([p,(p+e)/2+V(.02,0,0),e],.0045,.003,V(.10,.16,.05),4)
        for j in range(11): w=j*2*np.pi/11; S.leaf(e+V(0,0,.02),V(np.cos(w),np.sin(w)*.75,.25),V(0,0,1),.062,.024,pet*rng.uniform(.8,1.1),fold=.05)
        th=np.linspace(0,2*np.pi,9)[:-1]; S.add(np.concatenate([[e+V(0,0,.05)],e+V(0,0,.035)+.018*np.stack([np.cos(th),np.sin(th),0*th],1)]),[[0,1+i,1+(i+1)%8] for i in range(8)],V(.25,.13,.03))
SETS={'fir':[lambda s:fir(s,1),lambda s:fir(s,2),lambda s:fir(s,3),lambda s:fir(s,5,.8)],
 'pine':[lambda s:pine(s,1),lambda s:pine(s,2),lambda s:pine(s,3),lambda s:pine(s,4)],
 'birch':[lambda s:birch(s,1),lambda s:birch(s,2),lambda s:birch(s,3),lambda s:birch(s,6)],
 'shrub':[lambda s:heather(s,1),lambda s:juniper(s,2),lambda s:berry(s,3),lambda s:fernc(s,4)],
 'herb':[lambda s:tussock(s,1),lambda s:tussock(s,2,V(.10,.14,.05),V(.30,.36,.14),False),lambda s:flowers(s,3),lambda s:heather(s,9)]}
def mat(mode):
    m=bpy.data.materials.new(mode); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial')
    if mode=='light': b=nt.nodes.new('ShaderNodeBsdfDiffuse'); b.inputs[0].default_value=(.8,.8,.8,1); nt.links.new(b.outputs[0],out.inputs[0]); return m
    e=nt.nodes.new('ShaderNodeEmission'); nt.links.new(e.outputs[0],out.inputs[0])
    if mode=='albedo': a=nt.nodes.new('ShaderNodeAttribute'); a.attribute_name='c'; nt.links.new(a.outputs['Color'],e.inputs[0])
    else:
        g=nt.nodes.new('ShaderNodeNewGeometry'); a=nt.nodes.new('ShaderNodeVectorMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=(.5,.5,.5); a.inputs[2].default_value=(.5,.5,.5); nt.links.new(g.outputs['Normal'],a.inputs[0]); nt.links.new(a.outputs[0],e.inputs[0])
    return m
def dilate(rgb,a,it=24):
    c=rgb*a[...,None]; w=a.copy(); 
    for _ in range(it):
        c2=c.copy(); w2=w.copy()
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)): c2+=np.roll(c,(dx,dy),(0,1)); w2+=np.roll(w,(dx,dy),(0,1))
        m=w<1e-3; c[m]=c2[m]; w[m]=w2[m]
    return c/np.maximum(w,1e-4)[...,None]
def bake(name,N=1024):
    H=N//2; A=np.zeros((N,N,4),np.float32); D=np.zeros((N,N,4),np.float32)
    for k,fn in enumerate(SETS[name]):
        reset(); s=Soup(); fn(s); o=s.obj(); lo,hi=bbox(o); wmax=max(1e-3,max(-lo[0],hi[0])); fs=min(1.0,.97/hi[1],.485/wmax); o.data.transform(Matrix.Scale(fs,4)); print(name,k,'tris',len(o.data.polygons),'fit',round(fs,3))
        sc=bpy.context.scene; sc.cycles.pixel_filter_type='BOX'; cam_look((0,.5,5),(0,.5,0),ortho=1.0); cam=sc.camera; cam.rotation_euler=(0,0,0)
        res={}
        for mode in ('albedo','normal','light'):
            o.data.materials.clear(); o.data.materials.append(mat(mode)); f=S+f'out/fol/_{name}{k}{mode}.exr'
            sc.render.image_settings.file_format='OPEN_EXR'
            render_exr(f,H*2,mode); im=bpy.data.images.load(f); p=np.empty(H*2*H*2*4,np.float32); im.pixels.foreach_get(p); p=p.reshape(H*2,H*2,4)[::-1]; res[mode]=p.reshape(H,2,H,2,4).mean((1,3)); os.remove(f)
        al=res['albedo'][...,3]; un=lambda q: q[...,:3]/np.maximum(q[...,3:],1e-4)
        occ=np.clip(un(res['light']).mean(-1)/.8,0,1); col=dilate(un(res['albedo'])*(.45+.55*occ)[...,None],al); nr=un(res['normal']); nr=dilate(nr,al)
        y,x=(k//2)*H,(k%2)*H; A[y:y+H,x:x+H]=np.dstack([col,al]); D[y:y+H,x:x+H]=np.dstack([nr[...,0],nr[...,1],occ,al])
    srgb=lambda x: np.where(x<=.0031308,12.92*x,1.055*np.maximum(x,1e-6)**(1/2.4)-.055)
    a=np.clip(A,0,1); a[...,:3]=srgb(a[...,:3]); a[...,3]=.25+.75*np.clip(a[...,3]*1.25,0,1); Image.fromarray((a*255).astype(np.uint8),'RGBA').save(S+f'out/fol/{name}_a.png')
    d=np.clip(D,0,1); Image.fromarray((d[...,:3]*255).astype(np.uint8),'RGB').save(S+f'out/fol/{name}_n.png')
def render_exr(path,n,mode):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=16 if mode=='light' else 5; sc.cycles.use_denoising=False; sc.render.resolution_x=sc.render.resolution_y=n; sc.render.film_transparent=True; sc.view_settings.view_transform='Raw'; sc.render.filepath=path
    if mode=='light': w=bpy.data.worlds.new('w'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,1,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=1; sc.world=w; sc.cycles.max_bounces=2
    bpy.ops.render.render(write_still=True)
for n in sys.argv[1:]: bake(n)
