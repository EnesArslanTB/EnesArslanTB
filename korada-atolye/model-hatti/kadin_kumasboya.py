# second half of the pictures: headset, elbow pads (layer 0); camouflage, cotton, webbing, canvas, steel, leather (layer 1)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_boya import *
A3=lambda *c: np.array(c,np.float32)
def dash(s,p=3.2,f=.62): return ss(0,.12,(s/p)%1)*(1-ss(f,f+.12,(s/p)%1))  # stitches along s (mm)
def stitch(c,h,d,s,at,col,w=.45,p=3.2,dent=.10):  # row of stitches at distance `at` (mm) of an edge
    k=np.exp(-((d-at)/w)**2); g=np.exp(-((d-at)/(w*2.2))**2); c=mx(c,c*.62,g*.55); q=k*dash(s,p); return mx(c,col,np.clip(q*.9,0,1)),h-g*dent+q*.22
def edge(X,Y,w,h): return np.minimum(np.minimum(X,w-X),np.minimum(Y,h-Y))
def scratches(fb,X,Y,seed,n=2):  # thin marks in two directions
    o=0
    for i in range(n): a=.4+i*1.7+seed; u=X*np.cos(a)+Y*np.sin(a); v=-X*np.sin(a)+Y*np.cos(a); q=np.stack([u/1000*.12,v/1000,np.full(u.shape,seed+i*.37)],-1).reshape(-1,3); o=np.maximum(o,ss(1.55,2.3,n3(q,2600,i).reshape(u.shape))*ss(-.2,.9,fb(60,2,seed+i)))
    return o
def paint_head(sh):  # headset and elbow pads
    BL=A3(.310,.380,.514)
    def cup(u,v,X,Y,fb):
        x,y=u*2-1,v*2-1; r=np.hypot(x,y); a=np.arctan2(y,x); f=fb(60,4,1); g=fb(400,3,2); c=np.zeros(u.shape+(3,),np.float32)+BL; c=c*(1+.05*f+.03*g)[...,None]; rim=ss(.80,.95,r); c=mx(c,c*.72,rim*.6); gr=np.exp(-((r-.655)/.022)**2); c=mx(c,c*.42,gr*.85); h=-gr*.9+.02*g
        st=np.exp(-((r-.30)/.030)**2)*(ss(.95,1.05,a)*(1-ss(2.09,2.19,a))); c=mx(c,A3(.80,.79,.74),st*.85*ss(-1.2,.1,g+f)); dt=np.hypot(x-.0,y+.27); k=1-ss(.050,.062,dt); c=mx(c,A3(.80,.58,.16),k*.92); h+=k*.12; k=1-ss(.020,.030,np.hypot(np.abs(x)-.42,np.abs(y)-.42)); c=mx(c,A3(.10,.11,.13),k); h-=k*.35
        sc=scratches(fb,X,Y,.3); c=mx(c,A3(.58,.63,.70),sc*.42); w=ss(.5,1.6,g+.8*f)*np.exp(-((r-.60)/.10)**2)+ss(.8,1.8,g+.6*f)*ss(.86,.96,r); c=mx(c,A3(.66,.69,.72),np.clip(w*.45,0,1)); d=ss(.4,2.0,fb(35,4,3)); c=mx(c,A3(.16,.145,.12),d*.22+.25*gr); return c,h-sc*.05,.36+.12*d+.10*sc,0
    sh.rect(CUP,(100,100),cup)
    def cush(u,v,X,Y,fb): g=fb(300,4,1); w=np.sin(X*.55+2*fb(60,2,4))*.5+.5; c=A3(.115,.110,.112)*(1+.12*g[...,None]); return mx(c,A3(.24,.23,.22),np.clip(g*.14,0,1)),.25*w+.06*g,.52+.06*g,0
    sh.rect(CUSH,(262,34),cush)
    def band(u,v,X,Y,fb): d=np.minimum(Y,26-Y); g=fb(500,3,1); f=fb(40,3,2); c=np.zeros(u.shape+(3,),np.float32)+A3(.190,.226,.325); c=c*(1+.07*g+.06*f)[...,None]; h=.05*np.sin(X*2*np.pi/1.9)*np.sin(Y*2*np.pi/1.9)+.02*g; c,h=stitch(c,h,d,X,3.6,A3(.40,.45,.55)); c=mx(c,c*.6,np.exp(-(d/1.2)**2)*.7); return c,h,.80,0
    sh.rect(BAND,(165,26),band)
    sh.rect(BLACK,(30,10),lambda u,v,X,Y,fb: (A3(.105,.105,.110)*(1+.10*fb(200,4,1)[...,None]),.02*fb(500,3,2),.48,0)); sh.rect(WIRE,(30,10),lambda u,v,X,Y,fb: (A3(.60,.60,.60)*(1+.08*fb(200,4,1)[...,None]),.01*fb(500,3,2),.34+.06*fb(100,3,3),.92)); sh.rect(FOAM,(24,8),lambda u,v,X,Y,fb: (A3(.10,.10,.105)*(1+.35*fb(1200,2,1)[...,None]),.25*fb(1200,2,1),.93,0))
    def elb(u,v,X,Y,fb):
        W_,L_=270,138; g=fb(500,3,1); f=fb(35,4,2); c=np.zeros(u.shape+(3,),np.float32)+A3(.292,.306,.238); c=c*(1+.06*g+.07*f)[...,None]; h=.035*np.sin(X*2*np.pi/2.6+np.sin(Y))*np.sin(Y*2*np.pi/2.6); d=np.minimum(Y,L_-Y); c=mx(c,A3(.205,.215,.170),1-ss(11,12.5,d)); h+=(1-ss(10.5,12.5,d))*.55; c,h=stitch(c,h,d,X,9.6,A3(.47,.47,.37)); c,h=stitch(c,h,d,X,3.0,A3(.47,.47,.37))
        x=(X/W_-.235)*W_; y=Y-L_/2; r=np.hypot(x/46,y/43); q=(r-1)*44; k=1-ss(-1.5,1.,q); c=mx(c,A3(.235,.245,.195)*(1+.06*g[...,None]),k*.85); h+=k*1.1; c,h=stitch(c,h,-q,np.arctan2(y,x)*45,4.2,A3(.50,.50,.40)); w=k*ss(.1,1.6,g*.6+f+.7*(1-r)); c=mx(c,A3(.44,.44,.37),np.clip(w*.40,0,1)); dr=ss(.5,2.,fb(28,4,5)); c=mx(c,A3(.30,.285,.225),dr*.35); return c,h,.84,0
    sh.rect(ELB,(270,138),elb)
CAMO=[A3(.385,.390,.275),A3(.505,.480,.355),A3(.275,.292,.198),A3(.345,.285,.188)]
def camo(X,Y,seed,cell=3.5):  # own pixel pattern: noise on a grid of small squares
    i=np.floor(X/cell); j=np.floor(Y/cell); q=lambda k,sx=.95,sy=1.75: np.stack([i*cell/1000*sx,j*cell/1000*sy,np.full(i.shape,seed*1.37+k*3.1)],-1).reshape(-1,3); f=lambda k,fr,o: fbm(q(k),fr,o,.62,k).reshape(i.shape); r=np.stack([i*7.31+seed,j*5.77,np.full(i.shape,seed*2.9)],-1).reshape(-1,3); n=n3(r,1.,1).reshape(i.shape); a=f(0,58,3)+.30*n; b=f(1,72,3)-.28*n; d=f(2,90,3)+.35*n; c=np.zeros(i.shape+(3,),np.float32)+CAMO[0]; m=a>.42; c[m]=CAMO[1]; m=b>.50; c[m]=CAMO[2]; m=(d>1.45)&(a<.6); c[m]=CAMO[3]; return c
def ripstop(X,Y): return np.maximum(np.exp(-(((X+2.8)%5.6-2.8)/.42)**2),np.exp(-(((Y+2.8)%5.6-2.8)/.42)**2))
def gauss(a,s): return nd.gaussian_filter(a,s)
def worldmaps(sh,parts,L,extra):  # raster of position, normal and extra values
    ch={}
    for p in parts:
        N=p.N if hasattr(p,'N') else vnorm(p.P,p.F); e=extra(p); ch[id(p)]=[np.c_[p.P[f],N[f],e[f]] for f in p.F]
    return bake(parts,L,lambda p: ch[id(p)])
def borders(m,k):  # distance to the edge of a pattern piece in mm and a length along that edge
    d,ix=nd.distance_transform_edt(m,return_indices=True); mm=1000/(2*k); yy,xx=np.mgrid[0:H,0:H]; dx=np.abs(xx-ix[1]); dy=np.abs(yy-ix[0]); s=np.where(dx>dy,ix[0],ix[1])*mm; return d*mm,s
def paint_cloth(sh,cl):
    for p in cl:
        if not hasattr(p,'N'): p.N=vnorm(p.P,p.F)
    pid,val=worldmaps(sh,cl,1,cavity); yy,xx=np.mgrid[0:H,0:H]
    for i,p in enumerate(cl):
        m=pid==i; x0,x1=np.nonzero(m.any(0))[0][[0,-1]]; y0,y1=np.nonzero(m.any(1))[0][[0,-1]]; sl=(slice(max(0,y0-2),y1+3),slice(max(0,x0-2),x1+3)); mk=np.pad(m[sl],1); d,ix=nd.distance_transform_edt(mk,return_indices=True); d=d[1:-1,1:-1]; ix=ix[:,1:-1,1:-1]-1; mm=1000/(2*p.k); q=m[sl]; gy_,gx_=np.mgrid[0:q.shape[0],0:q.shape[1]]; s_=np.where(np.abs(gx_-ix[1])>np.abs(gy_-ix[0]),ix[0],ix[1])*mm; D_=(d*mm)[q]; S_=s_[q]; X=gx_[q]*mm; Y=(q.shape[0]-gy_[q])*mm; v=val[m]; P=v[:,:3]; c0,c1,c2=v[:,6],v[:,7],v[:,8]
        f1=fbm(P,38,4,seed=2); f2=fbm(P,240,3,seed=6); deep=np.clip(c1/1.7,-1.1,1.5)+.30*np.clip(c0/.6,-1,1.2)+.45*np.clip(c2/4,-1,1)
        if p.name.startswith('pantolon'):
            c=camo(X[None],Y[None],i+1)[0]; r_=ripstop(X,Y); c=c*(1+.035*f2+.05*f1)[:,None]; c=mx(c,c*1.10,r_*.45); h=.030*r_+.012*n3(P,1900,1); c=mx(c,c*np.array([.50,.50,.47]),np.clip(deep*.34,0,.62)); c=mx(c,np.array([.56,.535,.43]),np.clip(-deep*.20*(1+.5*f2),0,.34)); wear=ss(.2,1.6,f1+.5*f2)*np.exp(-((P[:,1]-.60)/.10)**2)*ss(-.02,.05,P[:,2]); c=mx(c,np.array([.565,.545,.450]),wear*.26); dirt=ss(.0,1.8,f1+.6*f2+1.6*ss(.55,.39,P[:,1])); c=mx(c,np.array([.315,.270,.190]),dirt*.30)
            se=np.exp(-(D_/1.3)**2); c=mx(c,c*.45,se*.8); h=h-se*.5; c,h=stitch(c,h,D_,S_,3.2,np.array([.50,.485,.36])); c,h=stitch(c,h,D_,S_,8.4,np.array([.50,.485,.36]))
            if i in(0,2): fl=np.exp(-((np.abs(P[:,0])-.030-.012*ss(1.02,.95,P[:,1]))/.0011)**2)*ss(.945,.955,P[:,1])*(P[:,2]>0)*(i==0); c=mx(c,np.array([.50,.485,.36]),fl*dash(P[:,1]*1000)*.8); h=h-fl*.06
            r=.88-.06*wear+.04*f2
        else:
            c=np.zeros((len(P),3),np.float32)+np.array([.665,.655,.605]); rib=np.sin(X*2*np.pi/2.55); c=c*(1+.018*f2+.020*rib+.02*f1)[:,None]; h=.030*rib+.010*n3(P,1500,2); c=mx(c,c*np.array([.60,.585,.55]),np.clip(deep*.40,0,.72)); c=mx(c,np.array([.80,.79,.745]),np.clip(-deep*.22,0,.30)); st=ss(.35,2.1,fbm(P,30,5,g=.72,seed=4)+.35*f2); st2=ss(.7,2.3,fbm(P,75,4,g=.7,seed=8)); low=ss(1.27,1.145,P[:,1]); c=mx(c,np.array([.415,.385,.315]),np.clip(st*.40+st2*.20+low*(.16+.16*st),0,.75)); und=np.exp(-((np.abs(P[:,0])-ip(P[:,1],(1.163,.070),(1.24,.083),(1.33,.096),(1.50,.0965)))/.026)**2); c=mx(c,np.array([.43,.405,.335]),und*(.16+.12*ss(-1,1,f2))); arm=np.exp(-((np.abs(P[:,0])-.155)/.03)**2)*ss(1.42,1.33,P[:,1])*ss(1.20,1.30,P[:,1]); c=mx(c,np.array([.50,.465,.37]),arm*.26)
            se=np.exp(-(D_/1.2)**2); c=mx(c,c*.55,se*.7); h=h-se*.35; c,h=stitch(c,h,D_,S_,4.2,np.array([.72,.71,.66]),p=2.6); r=.90+.03*f2
        sh.put(m,np.clip(c,0,1),h,r,0,mm)
OL=A3(.330,.322,.198)  # olive webbing and canvas
def web(col,wd,edge_=.6):
    def fn(u,v,X,Y,fb):
        Yc=(v-.5)/.76*wd+wd/2; g=fb(600,3,1); f=fb(40,4,2); c=np.zeros(u.shape+(3,),np.float32)+col; c=c*(1+.08*g+.08*f)[...,None]; w=np.sin(Yc*2*np.pi/2.4)*.5+np.sin((X+Yc*.5)*2*np.pi/1.75)*.5; h=.07*w; c=mx(c,c*.72,np.clip(-w*.35,0,1)); d=np.minimum(Yc,wd-Yc); c=mx(c,c*.55,np.exp(-(np.clip(d,0,9)/edge_)**2)*.75); c,h=stitch(c,h,d,X,2.9,col*1.45,p=3.4); w=ss(.5,1.9,g*.6+f)*np.exp(-(np.clip(d,0,99)/3.2)**2); c=mx(c,col*1.55,w*.35); c=mx(c,A3(.23,.205,.15),ss(.4,2.,fb(30,4,5))*.35); return c,h,.86,0
    return fn
def canvas_(w,h_,col=OL,fl=False,snap=None,box=0.):
    def fn(u,v,X,Y,fb):
        g=fb(500,3,1); f=fb(28,4,2); k=fb(110,3,7); c=np.zeros(u.shape+(3,),np.float32)+col; c=c*(1+.05*g+.10*f+.05*k)[...,None]; h=.05*np.sin(X*2*np.pi/1.5)*np.sin(Y*2*np.pi/1.5)+.35*k*.5; d=edge(X,Y,w,h_); c=mx(c,col*.52,np.exp(-(d/2.2)**2)*.72); s=np.where(np.minimum(X,w-X)<np.minimum(Y,h_-Y),Y,X); c,h=stitch(c,h,d,s,5.0,col*1.62); 
        if fl: c,h=stitch(c,h,d,s,9.5,col*1.62)
        if box: b=np.abs(np.abs(X-w/2)-box); c=mx(c,col*.50,np.exp(-(b/1.1)**2)*.65); h=h-np.exp(-(b/1.1)**2)*.4
        w_=ss(.3,1.9,k+f*.7)*np.exp(-(d/7)**2); c=mx(c,col*1.60,w_*.42); c=mx(c,A3(.225,.195,.135),ss(.3,2.,fb(22,4,5))*.40); 
        if snap: q=np.hypot(X-snap[0]*w,Y-snap[1]*h_); m=1-ss(4.6,5.2,q); c=mx(c,A3(.44,.43,.38)*(1-.25*ss(2.4,1.6,q))[...,None],m); h=h+m*.9; return c,h,.84-.45*m,m*.8
        return c,h,.86,0
    return fn
def steel(u,v,X,Y,fb):
    g=fb(300,4,1); f=fb(60,4,2); sc=scratches(fb,X,Y,.9); d=np.minimum(np.minimum(u,1-u),np.minimum(v,1-v)); c=np.zeros(u.shape+(3,),np.float32)+A3(.430,.430,.425); c=c*(1+.07*g+.06*f)[...,None]; c=mx(c,A3(.66,.66,.65),np.clip(sc*.5+np.exp(-(d/.07)**2)*(.35+.25*g),0,1)); ru=ss(.7,2.1,f+.6*g); c=mx(c,A3(.30,.215,.150),ru*.40); return c,.03*g-sc*.03,.42+.16*ru+.05*g,.85-.4*ru
def paint_gear(sh):
    sh.rect(WEB,(270,34.2),web(OL,26)); sh.rect(WEBY,(150,28.6),web(A3(.470,.375,.155),21.7)); sh.rect(BELT,(500,50),web(OL*.92,38)); sh.rect(STEEL,(30,30),steel)
    def buck(u,v,X,Y,fb):
        c,h,r,m=steel(u,v,X,Y,fb); d=edge(X,Y,56,44); q=np.exp(-((d-7)/.9)**2); c=mx(c,c*.40,q*.8); h=h-q*.5; k=1-ss(5.5,6.5,np.maximum(np.abs(X-28)-9,np.abs(Y-22)*1.0)); 
        for x in(9,47): w=1-ss(1.7,2.2,np.hypot(X-x,Y-22)); c=mx(c,c*.55,w*.6); h=h+w*.5
        b=np.exp(-((np.maximum(np.abs(X-28)-8,np.abs(Y-22)-0)-4.6)/.7)**2); c=mx(c,c*.45,b*.7); return c,h-b*.35,r,m
    sh.rect(BUCKLE,(56,44),buck); sh.rect(PLAINO,(30,32),canvas_(30,32,OL*.9))
    sh.rect(PF,(150,108),canvas_(150,108)); sh.rect(PFL,(156,96),canvas_(156,96,OL*1.03,True)); sh.rect(PS,(56,108),canvas_(56,108,OL*.93)); sh.rect(HOL,(66,200),canvas_(66,200,OL*.95,True)); sh.rect(HOLS,(40,200),canvas_(40,200,OL*.88)); sh.rect(LEATH,(73,80),canvas_(73,80,OL*.98,True)); sh.rect(NET,(60,50),canvas_(60,50))
    def camor(w,h_,seed,fl=0,box=0.,snap=None):
        def fn(u,v,X,Y,fb):
            g=fb(500,3,1); f=fb(32,4,2); c=camo(X,Y,seed); r_=ripstop(X,Y); c=mx(c*(1+.04*g+.07*f)[...,None],c*1.1,r_*.45); h=.03*r_; d=edge(X,Y,w,h_); c=mx(c,c*.48,np.exp(-(d/1.8)**2)*.7); s=np.where(np.minimum(X,w-X)<np.minimum(Y,h_-Y),Y,X); th=A3(.50,.485,.36); c,h=stitch(c,h,d,s,3.8,th); 
            if fl: c,h=stitch(c,h,d,s,8.6,th)
            if box: b=np.abs(np.abs(X-w/2)-box); c=mx(c,c*.48,np.exp(-(b/1.2)**2)*.75); h=h-np.exp(-(b/1.2)**2)*.5
            w_=ss(.3,1.9,f+.6*g)*np.exp(-(d/6)**2); c=mx(c,A3(.60,.575,.47),w_*.35); c=mx(c,A3(.315,.270,.190),ss(.2,2.,fb(25,4,5))*.30)
            if snap: q=np.hypot(X-snap[0]*w,Y-snap[1]*h_); m=1-ss(4.4,5.,q); c=mx(c,A3(.42,.41,.36)*(1-.25*ss(2.4,1.6,q))[...,None],m); h=h+m*.9; return c,h,.86-.4*m,m*.75
            return c,h,.88,0
        return fn
    sh.rect(POCK,(110,130),camor(110,130,11,1,16)); sh.rect(POCF,(116,46),camor(116,46,12,1,0,(.5,.30)))
    def cuff(u,v,X,Y,fb): c,h,r,m=camor(400,62,13)(u,v,X,Y,fb); c,h=stitch(c,h,Y,X,40.,A3(.50,.485,.36)); return c*(1-.35*ss(.30,.0,v))[...,None],h,r,m
    sh.rect(CUFF,(400,62),cuff)
    def plate(u,v,X,Y,fb):
        c,h,r,m=steel(u,v,X,Y,fb); c=c*np.array([.88,.90,.92]); d=edge(X,Y,118,131); q=np.exp(-((d-9)/1.3)**2); c=mx(c,c*.42,q*.75); h=h-q*.8+(1-ss(6,8.5,d))*.6
        for x in(5.,113.):
            for y in(16.,115.): w=1-ss(2.7,3.3,np.hypot(X-x-(4 if x<50 else -4)*0,Y-y)); c=mx(c,A3(.52,.50,.45),w*.7); h=h+w*1.1
        dn=0
        for x,y,s_ in((42,74,13),(76,48,9),(66,98,7)): dn=dn+np.exp(-(((X-x)**2+(Y-y)**2)/s_**2))
        sc=scratches(fb,X,Y,2.3,3); c=mx(c,A3(.70,.70,.69),sc*.45); return c,h-dn*1.1,r-.05*sc,m
    sh.rect(KPL,(118,131),plate)
    def knit(col,per,row,amp):
        def fn(u,v,X,Y,fb): g=fb(500,3,1); f=fb(40,4,2); a=np.sin(X*2*np.pi/per); b=np.abs(np.sin(Y*np.pi/row+np.sign(np.sin(X*4*np.pi/per))*.8)); c=np.zeros(u.shape+(3,),np.float32)+col; c=c*(1+.07*g+.07*f)[...,None]; c=mx(c,c*.62,np.clip(-a*.55,0,1)); c=mx(c,c*.80,(1-b)*.45); c=mx(c,A3(.33,.30,.24),ss(.5,2.,fb(28,4,5))*.24); return c,amp*a+.10*b,.95,0
        return fn
    sh.rect(KSL,(390,150),knit(A3(.200,.218,.192),6.6,3.0,.55)); sh.rect(SOCK,(140,92),knit(A3(.640,.632,.605),4.6,2.4,.40))
    def coll(u,v,X,Y,fb): c,h,r,m=knit(A3(.690,.680,.632),5.0,2.6,.42)(u,v,X,Y,fb); f=fb(40,4,9); c=mx(c,A3(.44,.41,.34),np.clip(ss(.2,2.,f)*.32+.20*ss(.52,.40,v),0,1)); return c,h,r,m
    sh.rect(COLLAR,(330,100),coll)
    def hem(u,v,X,Y,fb): g=fb(500,3,1); f=fb(40,4,2); Yc=(v-.5)/.76*12.5+6.2; c=np.zeros(u.shape+(3,),np.float32)+A3(.655,.645,.590); c=c*(1+.05*g+.08*f)[...,None]; d=np.minimum(Yc,12.5-Yc); c,h=stitch(c,.03*np.sin(X*2*np.pi/1.6),d,X,2.2,A3(.74,.73,.68),p=2.6); c=mx(c,A3(.42,.39,.32),ss(.0,1.8,f)*.42); return c,h,.9,0
    sh.rect(HEM,(150,16),hem)
    def sole(u,v,X,Y,fb): g=fb(300,4,1); f=fb(40,4,2); c=np.zeros(u.shape+(3,),np.float32)+A3(.200,.180,.150); c=c*(1+.10*g+.12*f)[...,None]; k=np.exp(-((v-.80)/.03)**2); c=mx(c,c*.45,k); ri=ss(.2,.6,np.sin(X*2*np.pi/9.))*(1-ss(.30,.36,v)); c=mx(c,c*.45,ri*.8); st=np.exp(-((v-.90)/.020)**2)*dash(X,4.2); c=mx(c,A3(.50,.42,.27),st*.75); c=mx(c,A3(.36,.31,.235),ss(-.4,1.6,f+.5*g)*.42); return c,-k*.7-ri*1.2+st*.3,.86,0
    sh.rect(SOLE,(660,46),sole); sh.rect(RUBBER,(100,260),lambda u,v,X,Y,fb: (A3(.165,.150,.130)*(1+.12*fb(200,4,1)[...,None]),.8*ss(-.2,.2,np.sin(Y*2*np.pi/14.)),.9,0))
    def strapl(u,v,X,Y,fb): g=fb(400,4,1); f=fb(50,4,2); Yc=(v-.5)/.76*22+11; d=np.minimum(Yc,22-Yc); c=np.zeros(u.shape+(3,),np.float32)+A3(.268,.190,.128); c=c*(1+.10*g+.12*f)[...,None]; c=mx(c,c*.5,np.exp(-(np.clip(d,0,99)/1.1)**2)*.7); c,h=stitch(c,.10*g,d,X,3.,A3(.55,.44,.27)); c=mx(c,A3(.43,.335,.215),ss(.2,1.8,g+.4*f)*np.exp(-(np.clip(d,0,99)/3)**2)*.6); return c,h,.60,0
    sh.rect(STRAPL,(190,29),strapl)
def paint_boot(sh,bo):
    p=next(q for q in bo if q.name=='bot'); pid,val=worldmaps(sh,[p],1,lambda q: np.zeros((len(q.P),1))); m=pid==0; P=val[m][:,:3]; o=np.array([.125,0,-.042]); c_,q=np.cos(.10),np.sin(.10); x=(P-o)@np.array([c_,0,-q]); z=(P-o)@np.array([q,0,c_]); y=P[:,1]; f1=fbm(P,45,4,seed=3); f2=fbm(P,320,4,seed=5); gr=n3(P,1500,1)*.6+n3(P,3100,2)*.5
    c=np.zeros((len(P),3),np.float32)+np.array([.262,.206,.156]); c=c*(1+.10*f1+.06*f2+.03*gr)[:,None]; h=.05*gr; r=.56+.05*f2+.05*f1
    fold=np.exp(-((z-.082+.30*(y-.06))/.020)**2)*ss(.045,.065,y); w=np.sin((z-.35*y)*2*np.pi/.0085+2.2*f1+np.sin(x*60)); c=mx(c,c*.50,np.clip(-w,0,1)*fold*.8); c=mx(c,np.array([.46,.345,.225]),np.clip(w,0,1)*fold*.35); h+=w*fold*.55; an=np.exp(-((y-.140)/.028)**2); w=np.sin(y*2*np.pi/.013+1.8*f1+np.cos(x*50)); c=mx(c,c*.62,np.clip(-w,0,1)*an*.55); h+=w*an*.35
    for d,s_ in((z-(.112-.55*(y-.030)-9.*x*x),x*1000),(-(z-(-.012+.45*(y-.03)))+0*x,y*1000+x*300)):  # toe cap and heel piece, doubled leather
        k=ss(-.0004,.0006,d)*(ss(.092,.084,y) if s_ is not None and d is not None and d[0] is not None and (d>0).any() and np.mean(z[d>0])<0 else 1.); c=mx(c,c*.86,k*.7); h+=k*1.1; e=np.exp(-(d/.0009)**2)*(k>.0); c=mx(c,c*.40,np.exp(-((d+.0004)/.0010)**2)*.75*(ss(.092,.084,y) if np.mean(z[d>0])<0 else 1.)); lim=(ss(.092,.084,y) if np.mean(z[d>0])<0 else 1.)
        for at in(.0030,.0058): g=np.exp(-((d-at)/.00050)**2)*dash(s_,3.0)*lim; c=mx(c,np.array([.62,.49,.29]),g*.85); h+=g*.25
    toe=ss(.095,.150,z)*ss(.085,.035,y); wr=np.clip(toe*(.90+.45*f1+.35*f2)+ss(-.030,-.055,z)*ss(.075,.03,y)*(.35+.5*f1),0,1); c=mx(c,np.array([.585,.440,.165]),np.clip(wr*1.15,0,1)*.84); r=r+wr*.10; sc=ss(1.3,2.2,n3(P*[1,.25,1],1700,1))*ss(.10,.03,y); c=mx(c,np.array([.52,.40,.26]),sc*.45); dt=ss(.062,.022,y+.010*f1); c=mx(c,np.array([.275,.232,.170]),dt*.62); r=r+dt*.2; e=ss(.186,.196,y); c=mx(c,c*.55,e*.6); hh=np.clip(h,-3,3); sh.put(m,np.clip(c,0,1),hh,np.clip(r,.3,.95),0,1000*.25/496*1.)
def fill(sh):  # colours run on past the edges of the pieces
    if sh.cov.all(): return
    i=nd.distance_transform_edt(~sh.cov,return_distances=False,return_indices=True)
    for k in('C','h','R','M','t'): setattr(sh,k,getattr(sh,k)[i[0],i[1]])
def slopes(sh):  # detail normal from the height, per piece in true size
    h=sh.h; gx=np.zeros_like(h); gy=np.zeros_like(h); gx[:,1:-1]=(h[:,2:]-h[:,:-2])/2; gy[1:-1]=(h[2:]-h[:-2])/2; return np.stack([-gx/sh.t,gy/sh.t],-1)
def lumfit(sh,rects,goal,name,pick=None):  # brings a group of pieces to the brightness the dyes count on
    m=np.zeros((H,H),bool)
    for a in rects: x0,y0,x1,y1=[int(v*2) for v in a]; m[y0:y1,x0:x1]=True
    l=lin(np.clip(sh.C,0,1)); lu=l@np.array([.30,.55,.15]); q=m&sh.cov
    if pick is not None: q&=pick(l)
    k=goal/lu[q].mean(); l2=np.where(q[...,None],l*k,l); sh.C=np.where(q[...,None],srgb(np.clip(l2,0,1)),sh.C).astype(np.float32); print(f'  {name}: brightness {lu[q].mean():.3f} -> {goal}')
def out(sh,l):
    im=lambda a: Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)); im(sh.C).save(YK+f'boya{l}.png'); s=slopes(sh); n=np.dstack([s,np.ones(s.shape[:2])]); n/=np.linalg.norm(n,axis=2,keepdims=True); im(n*.5+.5).resize((1024,1024),Image.BOX).save(YK+f'boya{l}_n.png'); im(np.dstack([sh.R,sh.M,sh.R*0])).resize((1024,1024),Image.BOX).save(YK+f'boya{l}_r.png'); np.savez(OUTP+f'boya{l}.npz',s=s.astype(np.float16),R=sh.R.astype(np.float16),M=sh.M.astype(np.float16)); im(sh.C).resize((1024,1024),Image.LANCZOS).save(YK+f'boya{l}.jpg',quality=90)
if __name__=='__main__':
    t=time.time(); l=int(sys.argv[1]); s=kadin(); G=pickle.load(open(OUTP+'parca.pkl','rb')); sh=Sheet()
    if l==0: paint_skin(sh,s,G['deri']); eye(sh); paint_head(sh); tone(sh,s); lumfit(sh,[CUP],.123,'ear cups',lambda q: q[...,2]>q[...,0]*1.5); lashes()
    else: paint_cloth(sh,G['kumaş']); paint_gear(sh); paint_boot(sh,G['bot']); lumfit(sh,TR+[POCK,POCF,CUFF],.078,'trousers'); lumfit(sh,[TOPF,TOPB,COLLAR,HEM],.32,'top')
    fill(sh); out(sh,l); print('layer',l,'time',round(time.time()-t,1))
