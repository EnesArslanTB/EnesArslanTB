# paints the castaway's pictures: layer 0 skin, eyes, headset, elbow pads; layer 1 cloth, leather, metal. Own work and CC0 (MakeHuman skin, brows, lashes)
import sys,time; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_beden import *
from kadin_sac import srgb,lin
H=2048; OUTP=YK+'out/'
def vol(seed,n=96,s=1.1): r=np.random.default_rng(seed); v=nd.gaussian_filter(r.normal(size=(n,)*3),s,mode='wrap'); return ((v-v.mean())/v.std()).astype(np.float32)
V3=[vol(i) for i in range(3)]
def n3(P,f,seed=0): return nd.map_coordinates(V3[int(seed)%3],((np.asarray(P)*np.asarray(f)+seed*7.13+31.7)%96).T,order=1,mode='grid-wrap')
def fbm(P,f,o=4,g=.55,seed=0):
    a=0; k=0
    for i in range(o): a=a+n3(P,np.asarray(f)*2.03**i,seed+i)*g**i; k+=g**(2*i)
    return a/np.sqrt(k)
def tr_(x,a,b): return ss(a,b,x)
class Sheet:  # one layer of the picture: colour (screen values), height in mm, roughness, metal
    def __init__(s): s.C=np.zeros((H,H,3),np.float32)+.35; s.h=np.zeros((H,H),np.float32); s.R=np.full((H,H),.7,np.float32); s.M=np.zeros((H,H),np.float32); s.t=np.ones((H,H),np.float32); s.cov=np.zeros((H,H),bool)
    def put(s,m,c,h=None,r=None,me=None,t=None):
        s.C[m]=c; s.cov[m]=True
        if h is not None: s.h[m]=h
        if r is not None: s.R[m]=r
        if me is not None: s.M[m]=me
        if t is not None: s.t[m]=t
    def rect(s,rc,size,fn):  # fn(u 0..1 right, v 0..1 up, X mm, Y mm, P points for noise) -> colour, height mm, roughness, metal
        x0,y0,x1,y1=[int(v*H/1024) for v in rc]; w,h=x1-x0,y1-y0; yy,xx=np.mgrid[0:h,0:w]; u=(xx+.5)/w; v=1-(yy+.5)/h; X=u*size[0]; Y=v*size[1]; P=np.stack([X/1000,Y/1000,np.full(X.shape,x0*.01+y0*.003)],-1).reshape(-1,3); c,hh,r,m=fn(u,v,X,Y,lambda f,o=4,seed=0,g=.55: fbm(P,f,o,g,seed).reshape(h,w)); q=np.zeros((H,H),bool); q[y0:y1,x0:x1]=True; f=lambda a: np.broadcast_to(np.asarray(a,np.float32),(h,w)).ravel(); s.put(q,np.broadcast_to(np.asarray(c,np.float32),(h,w,3)).reshape(-1,3),f(hh),f(r),f(m),size[0]/w)
def mx(a,b,t): t=np.asarray(t,np.float32); return a*(1-t[...,None])+np.asarray(b,np.float32)*t[...,None]
def hexc(h): return np.array([int(h[i:i+2],16) for i in(0,2,4)],np.float32)/255
def bake(parts,L,chan):  # chan(p) -> values per corner (list like p.U) ; returns pid, values
    pid=np.full((H,H),-1,np.int16); val=None
    for i,p in enumerate(parts):
        if p.L!=L: continue
        Vv=chan(p); n=Vv[0].shape[1]
        if val is None: val=np.zeros((H,H,n),np.float32); cov=np.zeros((H,H),np.uint8)
        uv=[];va=[]
        for f,u,v in zip(p.F,p.U,Vv):
            for k in range(1,len(f)-1): uv.append(np.stack([u[0],u[k],u[k+1]])); va.append(np.stack([v[0],v[k],v[k+1]]))
        uv=np.array(uv); uv=np.stack([uv[...,0]*H,(1-uv[...,1])*H],-1); c=np.zeros((H,H),np.uint8); raster((H,H),uv,np.array(va),val,c); pid[c>0]=i
    return pid,val
def cavity(p,it=(1,4,12)):  # how deep a point lies in a fold (mm, + deep), at three widths
    A=adj(p.F,len(p.P)); D=np.maximum(np.asarray(A.sum(1)).ravel(),1)[:,None]; N=p.N if hasattr(p,'N') else vnorm(p.P,p.F); Q=p.P.copy(); o=[]; k=0
    for i in range(1,max(it)+1):
        Q=Q*.4+.6*(A@Q)/D
        if i in it: o.append(((Q-p.P)*N).sum(1)*1000)
    return np.stack(o,1)
def tw(s,name):  # how strongly a shape target moves every vertex 0..1
    w=np.zeros(len(s.v))
    for l in gzip.open(D+'targets/'+name+'.target.gz','rt'):
        a=l.split()
        if len(a)==4 and a[0][0]!='#': w[int(a[0])]=np.linalg.norm([float(x) for x in a[1:]])
    return w/w.max()
def dist2(P,L):  # distance to a point set
    return cKDTree(L).query(P)[0]
# ---------------------------------------------------------------- skin
SKIN=np.array([.640,.352,.258])  # mean of the skin, linear
def paint_skin(sh,s,sk,only=None,seed=0):
    img=rgb(MH+'skins/young_caucasian_female2/young_lightskinned_female_diffuse2.png'); K=cKDTree(s.P); lip=np.maximum(tw(s,'mouth/mouth-lowerlip-volume-incr'),tw(s,'mouth/mouth-upperlip-volume-incr')); parts=[p for p in sk if only is None or p.name in only]; seen=set(); use=[]
    for p in parts:
        if p.name in seen: continue
        seen.add(p.name); use.append(p)
    for p in use:
        if not hasattr(p,'N'): p.N=vnorm(p.P,p.F)
    lp=[lip[K.query(p.P)[1]] for p in use]; ch={id(p):[np.c_[p.P[f],p.N[f],o,l[f][:,None]] for f,o in zip(p.F,p.O)] for p,l in zip(use,lp)}; pid,val=bake(use,0,lambda p: ch[id(p)]); face=next((i for i,p in enumerate(use) if p.name=='yüz'),-1)
    # brows and lashes, seen from the front
    q=s.fit('eyebrows','eyebrow001'); bi=rgba(MH+'eyebrows/eyebrow001/eyebrow001.png'); sc=9000; ox,oy=-.075,1.755; W_=int(.15*sc); Hh=int(.075*sc); bm=np.zeros((Hh,W_,2),np.float32); bc=np.zeros((Hh,W_),np.uint8); T=[];Vv=[]
    for f,u in zip(q.F,q.U):
        for k in range(1,len(f)-1): ix=[f[0],f[k],f[k+1]]; T.append(np.stack([(q.P[ix][:,0]-ox)*sc,(oy-q.P[ix][:,1])*sc],1)); Vv.append(u[[0,k,k+1]])
    raster((Hh,W_),np.array(T),np.array(Vv),bm,bc); br=sample(bi,bm.reshape(-1,2)).reshape(Hh,W_,4)*(bc>0)[...,None]
    lash=s.fit('eyelashes','eyelashes01'); y=next(p for p in use if p.name=='yüz') if face>=0 else None
    if y is not None:
        rims=[np.array(l[:-1]) for l in loops(y.F) if len(l)>12]; rims=[r for r in rims if np.abs(y.P[r][:,0]).mean()>.015 and np.ptp(y.P[r][:,0])<.05 and 1.66<y.P[r][:,1].mean()<1.72]; print('  eye rims',[(len(r),y.P[r].mean(0).round(4),np.ptp(y.P[r],axis=0).round(4)) for r in rims])
    for i,p in enumerate(use):
        m=pid==i; v=val[m]; P=v[:,:3]; N=v[:,3:6]; c=sample(img,v[:,6:8]); lpm=np.clip(v[:,8],0,1); f1=fbm(P,130,3,seed=1+seed); f2=fbm(P,900,3,seed=5+seed); pore=n3(P,2600,2); blot=fbm(P,45,3,seed=4+seed)
        g=c.mean(1,keepdims=True); c=c*np.array([1.0,.985,.985]); c=mx(c,g*np.array([1.22,.98,.86]),np.full(len(c),.12)); r=.50+.05*f1-.03*pore; h=pore*.012+f2*.010
        if p.name=='yüz':
            x,yy,z=P.T; ax=np.abs(x); base=c.copy()
            for rr in rims: pass
            # blush on the cheeks and the tip of the nose, a few freckles
            bl_=np.exp(-(((ax-.044)/.026)**2+((yy-1.6640)/.0165)**2))+.42*np.exp(-((x/.011)**2+((yy-1.6565)/.010)**2))*(z>.06); bl_=bl_+.55*np.exp(-((x/.017)**2+((yy-1.6570)/.013)**2))*(z>.058)+.30*np.exp(-((x/.030)**2+((yy-1.6720)/.009)**2)); lid_=np.exp(-((((ax-.0315)/.0215)**2+((yy-1.6905)/.0135)**2)-.75)**2/.30)*(z>.02); c=mx(c,c*np.array([1.05,.72,.68]),np.clip(bl_*.50*(1+.25*f1),0,.8)); c=mx(c,c*np.array([1.0,.70,.66]),np.clip(lid_*.34*(1+.2*f1),0,.6)); rs=np.random.default_rng(8); fr=np.zeros(len(P))
            n=230; fx=np.r_[rs.normal(0,.030,n)]; fy=1.6680+rs.normal(0,.0085,n)-.10*np.abs(fx); fz=np.full(n,.0); front=np.stack([x,yy],1); D_,I_=cKDTree(np.stack([fx,fy],1)).query(front); sz=rs.uniform(.00035,.0010,n)[I_]; am=rs.uniform(.05,.24,n)[I_]; fr=(1-ss(.55,1.25,D_/sz))*am*(z>.012)*(ax<.066); c=mx(c,c*np.array([.76,.56,.44]),fr)
            # lips
            lm=ss(.16,.52,lpm)*(z>.045)*(np.abs(yy-1.6215)<.022); c=mx(c,np.array([.770,.355,.315])*(1+.05*f2[:,None])+(c-c.mean(1,keepdims=True))*.0+(base.mean(1,keepdims=True)-.62)*.55,lm*.74); r=r*(1-lm)+lm*.34; h+=lm*np.sin(x*2*np.pi/.0017+f1*.8)*.018
            # brows
            u_=np.stack([(x-ox)*sc/W_,1-(oy-yy)*sc/Hh],1); inb=(u_>0).all(1)&(u_<1).all(1)&(z>.02); b=np.zeros((len(P),4),np.float32); b[inb]=sample(br,u_[inb]); al_=np.clip(b[:,3]*1.0,0,1)*(z>.02); c=mx(c,np.array([.355,.215,.145])*(1+.22*f2[:,None]),al_*.70); r=r+al_*.12
            # rim of the lids: dark above, moist and rosy below; soft shadow in the crease
            for rr in rims:
                E=y.P[rr]; E=resample(E,160,True); cx=E[:,0].mean(); cy_=E[:,1].mean(); d,I=cKDTree(E).query(P); up=(E[I][:,1]>cy_-.0002).astype(float); k=np.exp(-(d/.00115)**2); k2=np.exp(-(d/.0034)**2)*up; c=mx(c,np.array([.105,.070,.055]),np.clip(k*up*.96,0,1)); c=mx(c,np.array([.60,.36,.33]),np.clip(np.exp(-(d/.0009)**2)*(1-up)*.8,0,1)); c=mx(c,c*np.array([.62,.50,.47]),np.clip(k2*.50,0,1)); r=r*(1-k*.4)+.25*k*.4
            # hairline: scalp in the colour of the hair, thin fuzz at its edge
            a=np.degrees(np.arctan2(ax,z+.030)); yl=ip(a,(0,1.7780),(25,1.7760),(45,1.7640),(58,1.7380),(66,1.7220),(74,1.7100),(82,1.690)); t=(yy-yl)/.010+.35*f1+.4*n3(P*[1,.25,1],1500,1); k=ss(-.55,1.1,t); c=mx(c,np.array([.250,.172,.125])*(1+.10*f2[:,None]),k*.94); r=r+k*.1
        elif p.name=='saç dibi': c=np.array([.250,.172,.125])*(1+.10*f2[:,None]+.05*f1[:,None]); c=mx(c,sample(img,v[:,6:8]),ss(1.672,1.640,P[:,1])*.9); r=np.full(len(P),.65)
        elif p.name=='boyun': k=ss(-.060,-.085,P[:,2]+.02*f1)*ss(1.598,1.640,P[:,1]+.006*f1+.007*n3(P*[1,.22,1],1500,1)); c=mx(c,c*np.array([.80,.70,.62]),k*.55); c=c*(1-.10*ss(1.585,1.560,P[:,1]))[:,None]
        elif p.name=='kol':
            c=mx(c,c*np.array([.99,.90,.88]),np.clip(.30+.28*blot,0,1)); rs=np.random.default_rng(5); q=np.nonzero(P[:,0]>.10)[0]; pt=P[rs.choice(q,150)]; d,I=cKDTree(pt).query(P); c=mx(c,c*np.array([.80,.62,.52]),(1-ss(.6,1.2,d/rs.uniform(.0004,.0011,150)[I]))*rs.uniform(.12,.45,150)[I]); hair=n3(P*[1,1,1],[380,2400,2400],1); h+=hair*.006; c=c*(1+.018*f1+.012*f2)[:,None]
            c=mx(c,c*np.array([.86,.77,.70]),np.clip(ss(.8,2.8,fbm(P,42,4,g=.6,seed=9))*.30,0,1))
        elif p.name=='el': c=mx(c,c*np.array([1.0,.88,.85]),np.clip(.35+.3*blot,0,1)); c=mx(c,c*np.array([.82,.72,.64]),np.clip(ss(.7,2.8,fbm(P,70,4,g=.62,seed=9))*.36,0,1)); c=c*(1+.02*f2)[:,None]
        elif p.name=='baldır': c=mx(c,c*np.array([.98,.88,.85]),np.clip(.25+.3*blot,0,1)); c=mx(c,c*np.array([.80,.69,.60]),np.clip(ss(.4,2.8,fbm(P,42,4,g=.6,seed=9)+ss(.32,.23,P[:,1])*1.1)*.42,0,1))
        else: print('  no paint for',p.name)
        # one tone all over: every piece is brought to the same mean, the marks stay
        l=lin(np.clip(c,0,1)); good=l[:,0]>.30; mean=l[good].mean(0) if good.any() else l.mean(0); goal=SKIN; k_=(goal/mean)**(.85 if p.name!='yüz' else .9); wsk=ss(.10,.32,l[:,0])[:,None]; l=l*(1-wsk)+l*k_*wsk; c=srgb(np.clip(l,0,1)); sh.put(m,np.clip(c,0,1),h,r,0,1000/(2*getattr(p,'k',800)))
    return use
def tone(sh,s):  # the skin as it came = the first colour of the looks page
    x0,y0,x1,y1=[v*2 for v in ARM]; m=np.zeros((H,H),bool); m[y0:y1,x0:x1]=True; m&=sh.cov; q=lin(np.clip(sh.C,0,1)); a=q[m].mean(0); x0,y0,x1,y1=[v*2 for v in FACE]; f=np.zeros((H,H),bool); f[y0:y1,x0:x1]=True; f&=sh.cov; print('  skin mean linear: arm',a.round(3),'face',q[f].mean(0).round(3),'wanted',lin(hexc('e2ae98')).round(3)); return a
def eye(sh):
    def fn(u,v,X,Y,fb):
        x,y=u*2-1,v*2-1; r=np.hypot(x,y)*84; t=np.arctan2(y,x)  # degrees from the axis of the eye
        n=fb(400,4,1); c=np.zeros(u.shape+(3,),np.float32)+np.array([.855,.835,.815]); c=mx(c,np.array([.80,.58,.53]),np.clip(ss(48,82,r)*(.42+.25*n),0,1)); ve=np.exp(-(np.sin(t*9+1.7*np.sin(r*.09)+n*1.3)/.10)**2)*ss(34,60,r); c=mx(c,np.array([.74,.36,.32]),ve*.16)
        ir=r/28.2; fib=np.sin(t*61+2.2*np.sin(ir*5)+n*2.)*.5+np.sin(t*37+n*3+ir*4)*.5; col=np.zeros_like(c)+np.array([.205,.330,.375]); col=mx(col,np.array([.36,.49,.51]),np.clip(ss(.9,.42,ir)*.75+fib*.22,0,1)); col=mx(col,np.array([.45,.42,.30]),np.clip(np.exp(-((ir-.44)/.085)**2)*(.55+.4*fib),0,1)); col=mx(col,np.array([.045,.085,.105]),ss(.80,1.0,ir)*.88); col*= (1-.30*ss(.15,.9,y*1.7+.25))[...,None]
        c=mx(c,col,ss(1.03,.965,ir)); c=mx(c,np.array([.012,.012,.014]),ss(.385,.345,ir)); g=np.exp(-(((x-.075)/.030)**2+((y-.115)/.034)**2)); c=mx(c,np.array([.95,.97,1.]),np.clip(g*1.1,0,1)*.0)
        c=c*(1-.45*ss(.22,.62,y))[...,None]; return c,0,.10+.12*ss(40,60,r),0
    sh.rect(EYE,(24,24),fn)
def tmat(l):  # the finished pictures on the parts, for a look
    m=bpy.data.materials.new(f'T{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; tx=lambda f,raw: (lambda t: (setattr(t,'image',bpy.data.images.load(YK+f)),setattr(t.image.colorspace_settings,'name','Non-Color') if raw else None,t)[-1])(nt.nodes.new('ShaderNodeTexImage')); a=tx(f'boya{l}.png',False); nt.links.new(a.outputs[0],b.inputs['Base Color'])
    if os.path.exists(YK+f'boya{l}_n.png'):
        n=tx(f'boya{l}_n.png',True); q=tx(f'boya{l}_r.png',True); nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal']); sp=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0],sp.inputs[0]); nt.links.new(sp.outputs[0],b.inputs['Roughness']); nt.links.new(sp.outputs[1],b.inputs['Metallic'])
    else: b.inputs['Roughness'].default_value=.6
    if l==2: nt.links.new(a.outputs[1],b.inputs['Alpha'])
    if l==0: b.inputs['Subsurface Weight'].default_value=.10; b.inputs['Subsurface Radius'].default_value=(.012,.004,.002); b.inputs['Subsurface Scale'].default_value=.6
    return m
def lookt(parts,name,views,w=480,h=640,samples=16):
    M=[tmat(0),tmat(1),imgmat('lash',YK+'boya2.png',.6,True)]
    for p in parts: o=bl(p,M[p.L]); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50))
    show(name,None,views,w,h,samples)
def lashes():  # small place in the hair picture
    a=np.asarray(Image.open(OUTP+'sac_a.png').convert('RGBA')); h=a.shape[0]; im=Image.new('RGBA',(h,h),(60,40,28,0)); k=int(h*HAIRV); im.paste(Image.fromarray(a).resize((h,k),Image.LANCZOS),(0,0)); q=Image.open(MH+'eyelashes/eyelashes01/eyelashes01.png').convert('RGBA'); x0,y0,x1,y1=[v*h//1024 for v in LASH]; q=q.resize((x1-x0,y1-y0),Image.LANCZOS); e=np.asarray(q).astype(float); e[...,:3]=np.array([26,17,13]); e[...,3]=np.clip(e[...,3]*1.5,0,255); im.paste((26,17,13,0),(x0-8,y0-8,x1+8,min(h,y1+8))); im.paste(Image.fromarray(e.astype(np.uint8)),(x0,y0)); im.save(YK+'boya2.png'); return im
if __name__=='__main__':
    t=time.time(); s=kadin(); G=pickle.load(open(OUTP+'parca.pkl','rb')); sh=Sheet(); use=paint_skin(sh,s,G['deri']); eye(sh); tone(sh,s); Image.fromarray((np.clip(sh.C,0,1)*255).astype(np.uint8)).save(YK+'boya0.png'); Image.fromarray((np.clip(sh.C,0,1)*255).astype(np.uint8)).resize((1024,1024),Image.LANCZOS).save(YK+'boya0.jpg',quality=90); lashes(); print('time',round(time.time()-t,1))
