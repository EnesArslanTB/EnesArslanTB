# who wears what
from folk import *
T='macrodetails/'
def beardmask(P,E,M,C,ncz,low=.035):  # E eye height, M mouth (y,z), C chin height: 0..1 where the beard grows
    x=np.abs(P[:,0]); y=P[:,1]; z=P[:,2]-ncz; line=np.interp(z,[-.02,.012,.03,.062,.09],[E-.012,E-.020,M+.004,M-.004,M-.012]); m=ss(.0,.010,line-y)*ss(-.022,-.004,z)*ss(C-low,C-low+.016,y); lip=np.exp(-((x/.024)**4+((y-M)/.0095)**4)); return np.clip(m*(1-lip*(z>.03)),0,1)
def stachemask(P,M,ncz): x=np.abs(P[:,0]); y=P[:,1]; return ss(.0,.004,y-(M+.004-.35*np.clip(x-.018,0,.02)))*(1-ss(.0,.005,y-(M+.0165-.25*x)))*(1-ss(.028,.036,x))*((P[:,2]-ncz)>.04)
class P1(Folk):
    def marks(s):
        sf=Surf(s.raw); ys=np.arange(s.EY+.02,s.EY-.16,-.001); z=np.array([sf.cast([0,y,s.HC[2]],[0,0,1],.4)[2] for y in ys]); d=s.EY-ys; ch=z[(d>.070)&(d<.112)].max(); s.CY=ys[(z>ch-.010)&(d<.135)].min(); s.NY=ys[np.argmax(np.where((d>.02)&(d<.06),z,0))]; H=s.EY-s.CY; m=(d>.53*H)&(d<.68*H); s.MY=ys[m][np.argmin(z[m])]; s.NB=ys[(d>.02)&(d<.6*H)&(ys<s.NY)&(z<z.max()-.012)].max() if ((d>.02)&(d<.6*H)&(ys<s.NY)&(z<z.max()-.012)).any() else s.NY-.013; print('mouth',round(s.MY-s.EY,4),'chin',round(s.CY-s.EY,4),'nose',round(s.NY-s.EY,4),round(s.NB-s.EY,4),'eye',round(s.EY,3),round(s.EX,3),'neck',s.j('neck_01').round(3)); return s
    def side(s,P,v,lim=.82): W=np.zeros((len(P),len(s.names))); sd=np.clip(P[:,0]/.12,-1,1); k=np.clip(v*1.15,0,lim); W[:,s.b('pelvis')]=1-k; W[:,s.b('thigh_l')]=k*(.5+.5*sd); W[:,s.b('thigh_r')]=k*(.5-.5*sd); return W
    def legs(s,tr,calf=1.,top=None,knee=.80):  # weights for skirts and aprons: they lie on the thighs, also when sitting
        sf=Surf(tr); W0=tr.W.copy(); g=lambda n: s.b(n)
        for d in 'lr':
            for n in('foot_','ball_'): W0[:,g('calf_'+d)]+=W0[:,g(n+d)]; W0[:,g(n+d)]=0
            W0[:,g('thigh_'+d)]+=W0[:,g('calf_'+d)]*(1-calf); W0[:,g('calf_'+d)]*=calf
        for n in('spine_01','spine_02','spine_03'): W0[:,g('pelvis')]+=W0[:,g(n)]; W0[:,g(n)]=0
        def f(P,v):
            W=carry(sf,W0,P); L_=W[:,g('thigh_l')]+W[:,g('calf_l')]; R_=W[:,g('thigh_r')]+W[:,g('calf_r')]; C=(W[:,g('calf_l')]+W[:,g('calf_r')])/np.maximum(L_+R_,1e-6); C=np.maximum(C,knee*ss(.66,1.,v)); T=L_+R_; k=ss(.0,.30,v); T=T*k+(1-k)*np.minimum(T,.25); q=L_/np.maximum(L_+R_,1e-6); m=np.exp(-(P[:,0]/.075)**4); q=q*(1-m)+(.5+.5*np.clip(P[:,0]/.075,-1,1))*m; R=np.zeros_like(W)
            for d,h in(('l',q),('r',1-q)): R[:,g('thigh_'+d)]=T*h*(1-C); R[:,g('calf_'+d)]=T*h*C
            R[:,g('pelvis')]=1-T
            if top is not None: k0=ss(.02,.24,v)[:,None]; R=R*k0+carry(top,top.W,P)*(1-k0)
            return R
        return f
    def placket(s,y0,y1,w=.030):  # cloth behind the buttons
        sf=Surf(s.raw); qx,qy=Q[s.key]; fn=lambda u,v: (lambda x,y: np.array([x,y,sf.cast([x,y,s.ncz-.02],[0,0,1],.4)[2]+.0035]))((u-.5)*2*w,y1+(y0-y1)*v); G=outward(*grid(2,8,fn,(qx+165,qy+350,qx+240,qy+455)),lambda m: np.array([m[0],m[1],0])); return s.new(G,carry(sf,s.raw.W,G[0]),1,(32,14,0),'placket')
    def drape(s,sf,a0,a1,y0,y1,nu,nv,off,flare,fold,rect,rep,L,t,name,fall=.006,seed=0,upper=None,power=1.,zc=None):
        cz=s.ncz-.02 if zc is None else zc; R=np.zeros((nv+1,nu+1)); A=np.radians(np.linspace(a0,a1,nu+1)); ph=np.random.default_rng(seed).uniform(0,6.28,6); Y=np.zeros_like(R)
        for j in range(nv+1):
            v=j/nv
            for i,a in enumerate(A):
                y=(y0(a) if callable(y0) else y0)*(1-v)+(y1(a) if callable(y1) else y1)*v; h=sf.cast([0,y,cz],[np.sin(a),0,np.cos(a)],.6); r=np.hypot(h[0],h[2]-cz) if h is not None else 0; r=r+off; Y[j,i]=y; R[j,i]=r if j==0 else max(r,R[j-1,i]-fall)
        B=R.copy()
        for _ in range(3): B[:,1:-1]=B[:,1:-1]*.5+(B[:,:-2]+B[:,2:])*.25; 
        if abs(a1-a0)>359: B[:,0]=B[:,-1]=(B[:,1]+B[:,-2])/2
        R=np.maximum(B,R-.004); vv=np.linspace(0,1,nv+1)[:,None]; R=R+flare*vv**power+fold*vv*(np.sin(A*6+ph[0])+.6*np.sin(A*11+ph[1]+vv*1.5)+.35*np.sin(A*17+ph[2]))[...]
        if abs(a1-a0)>359: R[:,-1]=R[:,0]
        def fn(u,v): i=int(round(u*nu)); j=int(round(v*nv)); return np.array([np.sin(A[i])*R[j,i],Y[j,i],cz+np.cos(A[i])*R[j,i]])
        G=outward(*grid(nu,nv,fn,rect,rep),lambda m: np.array([0,m[1],cz])); v=np.repeat(np.linspace(0,1,nv+1),nu+1); W=s.side(G[0],v) if upper is None else upper(G[0],v); return s.new(G,W,L,t,name)
    def shell(s,sf,opening,yend,off,nu=36,n0=8,n1=10,fold=.003,seed=1,sm=3,rect=(512,0,1024,128),rep=(3,6),L=2,t=(520,250,90)):  # cloth over the head and down to the shoulders, with an opening for the face
        ax=s.ncz-.012; H=s.HC; A=np.linspace(0,2*np.pi,nu+1)[:-1]+np.pi; ph=np.random.default_rng(seed).uniform(0,6.28,8); C=[];Dn=[]; rows=n0+n1
        for j in range(1,rows+1):
            for a in A:
                if j<=n0: el=np.pi/2*(1-j/n0); c=H.copy(); d=np.array([np.sin(a)*np.cos(el),np.sin(el),np.cos(a)*np.cos(el)])
                else: v=(j-n0)/n1; ye=yend(a); y=H[1]*(1-v)+ye*v; c=np.array([0,y,H[2]*(1-v)**1.5+ax*(1-(1-v)**1.5)]); d=np.array([np.sin(a),0,np.cos(a)])
                C.append(c); Dn.append(d)
        C=np.array(C).reshape(rows,nu,3); Dn=np.array(Dn).reshape(rows,nu,3); R0=np.zeros((rows,nu))
        for j in range(rows):
            for i in range(nu): h=sf.cast(C[j,i],Dn[j,i],.5); R0[j,i]=np.linalg.norm(h-C[j,i]) if h is not None else np.nan
        R0=np.where(np.isnan(R0),np.nanmean(R0),R0)+off; R=R0.copy()
        for _ in range(sm): Z=np.r_[R[:1],R,R[-1:]]; R=np.maximum(R0-.0015,(R*2+np.roll(R,1,1)+np.roll(R,-1,1)+Z[:-2]+Z[2:])/6)
        R=np.minimum(R,R0+.013)
        a=A[None]; vv=np.arange(1,rows+1)[:,None]/rows; lo=ss(.42,.75,vv); R=R+fold*(np.sin(a*7+ph[0]+vv*9)*.6+np.sin(a*4+ph[1]-vv*14)*.7)*(.35+lo)+fold*1.6*lo*np.sin(a*9+ph[2])
        P=(C+Dn*R[...,None]); top=H+np.array([0,np.mean(R[0])*1.0+.002,0]); 
        def fn(u,v): j=int(round(v*rows)); i=int(round(u*nu))%nu; return top if j==0 else P[j-1,i]
        G=grid(nu,rows-1,lambda u,v: fn(u,v*(rows-1)/rows),rect,rep); G2=grid(nu,1,lambda u,v: fn(u,(rows-1+v)/rows),(512,196,1024,256),(rep[0],1)); G=(np.concatenate([G[0],G2[0]]),G[1]+[[i+len(G[0]) for i in f] for f in G2[1]],G[2]+G2[2]); G=outward(*G,H); pr=Part(*G,np.zeros((len(G[0]),len(s.names)))); k=ss(s.j('neck_01')[1]+.055,s.j('neck_01')[1]-.03,pr.P[:,1]); pr.W[:,s.b('head')]=1-k; pr.W[:,s.b('neck_01')]=k*(1-k*.7); pr.W[:,s.b('spine_03')]=k*k*.7
        pr=weld(pr); q=clip(pr,opening(pr.P)); q=split(q)[0]; q.N=vnorm(q.P,q.F); return s.add(q,L,t,None,'shell')
    def wrap(s,R,r,y,z,rect,rep,L,t,seed=0,nu=30,nv=9,tilt=.016,fold=.0065,sx=1.,sag=.012,name='scarf'):  # cloth wound round the neck
        n=s.j('neck_01'); ph=np.random.default_rng(seed).uniform(0,6.28,6)
        def fn(u,v): a=u*2*np.pi; w=v*2*np.pi; Rr=R+.012*np.sin(a*2+ph[0]); f=fold*np.sin(w*3+a*3+ph[1])+fold*.5*np.sin(a*13+w*2+ph[2]); q=r*(1+.18*np.sin(a+ph[3]))+f; return np.array([(Rr*sx+q*np.cos(w))*np.sin(a),n[1]+y+q*1.30*np.sin(w)+tilt*np.cos(a)*-1-sag*max(0,np.cos(a)),n[2]+z+(Rr*1.03+q*np.cos(w))*np.cos(a)])
        G=grid(nu,nv,fn,rect,rep); c=lambda m: np.array([np.sin(np.arctan2(m[0],m[2]-n[2]-z))*R*sx,n[1]+y,n[2]+z+np.cos(np.arctan2(m[0],m[2]-n[2]-z))*R]); return s.new(outward(*G,c),s.w1(neck_01=.5,spine_03=.5),L,t,name)
    def tail(s,sf,x0,y0,dx,ln,w0,w1,rect,L,t,off=.012,nu=4,nv=8,back=False,seed=0,wt=None,name='tail'):  # loose end of a scarf or sash lying on the clothes
        ph=np.random.default_rng(seed).uniform(0,6.28,4); zp=[None]*(nu+1)
        def fn(u,v):
            i=int(round(u*nu)); x=x0+dx*v+(u-.5)*(w0+(w1-w0)*v); y=y0-ln*v+.004*np.sin(u*7+ph[0]); h=sf.cast([x,y,s.ncz-.02],[0,0,-1 if back else 1],.5); z=h[2] if h is not None else s.ncz+(-.1 if back else .1); z+=(-1 if back else 1)*(off+.006*np.sin(u*8+ph[1]+v*2)); 
            if zp[i] is not None: z=(min(z,zp[i]+.004) if back else max(z,zp[i]-.004))
            zp[i]=z; return np.array([x,y,z])
        G=outward(*grid(nu,nv,fn,rect),lambda m: np.array([m[0],m[1],s.ncz-.02])); return s.new(G,wt if wt is not None else s.w1(spine_03=1),L,t,name)
    def baggy(s,tr,k,ytop,ybot,seed=0,down=0.):  # wide trousers gathered at the ankle
        P=tr.P.copy(); ph=np.random.default_rng(seed).uniform(0,6.28,4)
        for d,sg in(('l',1),('r',-1)):
            a=np.array([s.j(n+'_'+d) for n in('thigh','calf','foot')])[::-1]; m=P[:,0]*sg>=0; y=P[m,1]; c=np.stack([np.interp(y,a[:,1],a[:,0]),np.interp(y,a[:,1],a[:,2])],1); r=P[m][:,[0,2]]-c; an=np.arctan2(r[:,0],r[:,1]); b=ss(ybot,ybot+.11,y)*(1-ss(ytop-.12,ytop,y)); f=1+k*b*(1+.10*np.sin(an*5+ph[0]+y*9)+.07*np.sin(an*9+ph[1]-y*14)); q=c+r*f[:,None]; q[:,0]=np.where(q[:,0]*sg<.003,.003*sg,q[:,0]); P[m,0]=q[:,0]; P[m,2]=q[:,1]; 
        P[:,1]-=down*np.exp(-(P[:,0]/.05)**2)*ss(ytop-.02,ytop-.10,P[:,1])*ss(ybot+.2,ybot+.35,P[:,1]); tr.P=P; return tr
    def cuffs(s,sh,gap=.0045):  # sleeve ends close round the wrist
        sf=Surf(s.raw); P=sh.P.copy()
        for d,sg in(('l',1),('r',-1)):
            w=s.j('hand_'+d); ax=nrm(w-s.j('lowerarm_'+d)); t=(P-w)@ax; m=np.nonzero((P[:,0]*sg>0)&(s.arm(sh.W)>.9)&(t>-.085))[0]
            for i in m:
                c=w+ax*t[i]; r=P[i]-c; l=np.linalg.norm(r); h=sf.cast(c,r/l,.12); q=(np.linalg.norm(h-c) if h is not None else .03)+gap; k=ss(-.085,-.035,t[i]); P[i]=c+r/l*(l+(min(l,q)-l)*k)
        sh.P=P; return sh
    def over(s,sf,x0,x1,x2,yc,a0,a1,w,h,rect,rep,L,t,W,n=22,clr=.004,name='strap'):  # strap from the chest over the shoulder down the back
        P=[];N=[]
        for i in range(n+1):
            k=i/n; a=a0+(a1-a0)*k; x=np.interp(k,[0,.5,1],[x0,x1,x2]); d=np.array([0,np.sin(a),np.cos(a)]); q=sf.cast([x,yc,s.ncz-.03],d,.7)
            if q is not None: P.append(q+d*clr); N.append(d)
        P=np.array(P); N=np.array(N)
        for _ in range(3): P[1:-1]=P[1:-1]*.5+(P[:-2]+P[2:])*.25
        r=ribbon(P,N,w,h,rect,rep,False,.001); return s.new(r,W(r[0]),L,t,name)
    def hidden(s,p,*over,far=.25,rays=26):  # drops what is always covered, one ring of faces is kept as a margin
        al=np.array(visible(p,Surf(p),rays=rays,far=.045)); ok=al&np.array(visible(p,Surf(*over),rays=rays,far=far)); m=np.zeros(len(p.P),bool); [m.__setitem__(f,True) for f,o in zip(p.F,ok) if o]; return p.keep(closing(p,[o or (a and m[f].any()) for f,o,a in zip(p.F,ok,al)]))
    def band(s,C,e1,e2,sf,n,w,h,rect,rep,L,t,wt,lift=0.,name='strap',clr=0.,rng=(0,2*np.pi)):  # strap in a plane round the body
        cl=rng[1]-rng[0]>6.28; P=[];N=[]
        for i in range(n if cl else n+1):
            a=rng[0]+(rng[1]-rng[0])*i/n; d=nrm(np.asarray(e1)*np.cos(a)+np.asarray(e2)*np.sin(a)); q=sf.cast(C,d,.7)
            if q is None: continue
            P.append(q+d*clr); N.append(d)
        P=np.array(P); N=np.array(N)
        for _ in range(3): P=P*.5+(np.roll(P,1,0)+np.roll(P,-1,0))*.25 if cl else np.r_[P[:1],P[1:-1]*.5+(P[:-2]+P[2:])*.25,P[-1:]]
        r=ribbon(P,N,w,h,rect,rep,cl,lift); return s.new(r,wt(r[0]) if callable(wt) else wt,L,t,name)
def man_a():
    s=P1('a',[(T+'universal-female-old-averagemuscle-averageweight',.55),(T+'universal-female-old-averagemuscle-maxweight',.45),(T+'caucasian-female-old',1.),(T+'height/female-old-averagemuscle-averageweight-minheight',.3),(EX+'mouth-corner-puller',.85),('head/head-fat-incr',.45),('head/head-round',.45),('nose/nose-scale-horiz-decr',.25),('nose/nose-scale-depth-decr',.35),('chin/chin-prominent-decr',.35),('chin/chin-width-decr',.4),('chin/chin-bones-decr',.4),('cheek/l-cheek-volume-incr',.45),('cheek/r-cheek-volume-incr',.45),('forehead/forehead-trans-backward',.2),('eyebrows/eyebrows-angle-up',.35),('mouth/mouth-lowerlip-volume-incr',.3),('mouth/mouth-upperlip-volume-incr',.25)],1.57).marks(); yn=s.j('neck_01')[1]
    s.head(lambda P: P[:,1]-(yn-.005),tri=(1400,680,170)); s.hands(); sh,tr=s.suit(); s.cuffs(sh); body=s.torso(sh,tr); s.baggy(tr,.55,.62,.135,3,.04); lo=Surf(tr,sh.copy().keep([(s.arm(sh.W)[f]<.35).all() for f in sh.F])); wy=.865
    TS=withw(s.torso(sh),s_t(s,sh))
    sk=s.drape(lo,-180,180,wy+.030,.425,32,8,.007,.036,.0065,SKIRT,(4,1),2,(360,180,80),'skirt',seed=4,fall=.011,upper=s.legs(tr,.6,TS));
    ap=s.drape(Surf(sk),-46,46,wy+.034,lambda a: .475-.02*np.cos(a),10,8,.006,.006,.002,APRON,(1,1),2,(110,54,20),'apron',seed=5,upper=s.legs(tr,.6,TS)); s.placket(wy+.02,yn-.09)
    v=s.vest(sh,.013,lambda y: .030+.055*ss(.86,1.16,y),lambda P: P[:,1]-0*P[:,0]-0. if False else np.full(len(P),.752),lambda P: np.hypot(P[:,0],P[:,2]-s.ncz+.01)-.078+(P[:,1]<1.13)*1.,VESTA,it=10); push_out(v,Surf(sk,ap,sh),.007); v.N=vnorm(v.P,v.F); s.trim(v,.021,.0045,KBAND,2,(190,80,0),rep=.17,lift=.001); s.add(v,2,(380,180,70),None,'vest')
    so=s_t(s,sh); sash=s.belt(withw(Surf(v,so),v,so),[wy+.062,wy+.052,wy+.018,wy-.016,wy-.026],[-.002,.009,.012,.011,.000],SASHA,2,(160,80,20),3)
    s.hidden(sh,v,sash,sk); s.add(sh,1,(560,270,100),None,'shirt'); s.hidden(tr,sk,ap,far=.4); s.add(tr,1,(330,150,60),None,'salvar'); s.shoes(BOOTA)
    skin=s.raw.copy().keep([(s.raw.P[f,1]>yn-.16).all() and (s.arm(s.raw.W)[f]<.5).all() for f in s.raw.F]); sf=Surf(skin,v,sh_t(s,sh)); hy=s.EY+.050
    def op(P): x=np.abs(P[:,0]); y=P[:,1]; yc=(hy+s.CY-.016)/2; b=(hy-s.CY+.016)/2; w=np.interp(y,[s.CY-.02,s.CY+.02,s.MY+.01,s.EY,hy-.02,hy],[.030,.056,.066,.068,.064,.058]); e=(x/w)**2.6+(np.abs(y-yc)/b)**2.6; return np.maximum(e-1,(s.HC[2]+.030-P[:,2])/.05)
    ys=lambda a: yn-.045-.105*max(0,-np.cos(a))**1.5-.015*max(0,np.cos(a)); q=s.shell(sf,op,ys,.0065,nu=39,n0=7,n1=12); s.trim(q,.010,.004,KBAND,2,(60,24,0),step=.02,rep=.17,only=4,pick=lambda P: P[:,2].mean()>s.HC[2]+.02 and P[:,1].mean()>s.CY)
    push_out(q,Surf(v,*[p for p in s.parts if p.name=='trim' and p is not s.parts[-1]]),.007); q.N=vnorm(q.P,q.F)
    hd=s.parts[0]; ce=np.array([hd.P[f].mean(0) for f in hd.F]); hd.keep((ce[:,2]>s.HC[2]+.012)|((np.abs(ce[:,0])<.058)&(ce[:,1]<s.EY-.04))); s.parts[0]=hd
    fz=s.raw.P[(abs(s.raw.P[:,0])<.004)&(abs(s.raw.P[:,1]-hy-.012)<.006)][:,2].max(); qs=withw(Surf(q),q); s.band(s.HC,nrm(np.array([0,hy+.013,fz])-s.HC),[1,0,0],qs,30,.022,.004,COINS,3,1,(170,80,20),s.w1(head=1),.0015,'coins',.003)
    s.wrap(.066,.021,.012,.010,(512,0,1024,128),(3,1),2,(360,160,40),seed=7,sag=.006,fold=.0045); s.tail(Surf(v,sh_t(s,sh),*[p for p in s.parts if p.name=='trim']),.030,yn-.02,.018,.20,.05,.095,(512,0,768,256),2,(60,30,0),off=.016,seed=3); return s
def s_t(s,sh): return sh.copy().keep([(s.arm(sh.W)[f]<.35).all() for f in sh.F])
sh_t=s_t
def push_out(p,sf,d):
    N=vnorm(p.P,p.F)
    for i in range(len(p.P)):
        l,m,_,_=sf.near(p.P[i]); v=p.P[i]-l; m=m if m@N[i]>0 else -m; k=v@m
        if k<d and np.linalg.norm(v)<.08 and np.linalg.norm(v-m*k)<.004+.15*abs(k): p.P[i]+=m*(d-k)
    return p
def man_b():
    s=P1('b',[(T+'universal-male-old-averagemuscle-maxweight',.45),(T+'universal-male-young-maxmuscle-maxweight',.35),(T+'universal-male-young-averagemuscle-averageweight',.2),(T+'caucasian-male-old',.55),(T+'caucasian-male-young',.45),(T+'height/male-old-averagemuscle-averageweight-minheight',.15),('nose/nose-hump-incr',.35),('nose/nose-width2-incr',.3),('chin/chin-width-incr',.3),('eyebrows/eyebrows-angle-down',.25),(EX+'mouth-corner-puller',.5),(EX+'eyebrows-left-up',.2),(EX+'eyebrows-right-up',.2)],1.75).marks(); yn=s.j('neck_01')[1]
    bm=lambda P: beardmask(P,s.EY,s.MY,s.CY,s.ncz,.030)
    s.head(lambda P: P[:,1]-(yn-.010-.12*ss(.0,.05,P[:,2]-s.ncz+.02)*(1-ss(.05,.075,np.abs(P[:,0])))),lambda P,N: N*(.0085*bm(P)*(.7+.5*ss(s.MY+.01,s.CY,P[:,1])))[:,None]+np.array([0,-.006,.002])*(bm(P)*ss(s.CY+.03,s.CY,P[:,1]))[:,None]); fa=np.linalg.norm(s.j('hand_l')-s.j('lowerarm_l')); s.hands(fa+.012); sh,tr=s.suit()
    for d in 'lr': el=s.j('lowerarm_'+d); ax=nrm(s.j('hand_'+d)-el); sd=1 if d=='l' else -1; sh=clip(sh,np.where((sh.P[:,0]*sd>0)&(s.arm(sh.W)>.5),.035-(sh.P-el)@ax,1.))
    N=vnorm(sh.P,sh.F); sh.P=sh.P+N*.004; st=s_t(s,sh)
    for d in 'lr':  # rolled sleeves
        el=s.j('lowerarm_'+d); ax=nrm(s.j('hand_'+d)-el); c=el+ax*.022; e1=nrm(np.cross(ax,[0,1,0])); e2=np.cross(ax,e1); sf=Surf(sh); R=[]
        for i in range(12): a=i/12*2*np.pi; di=e1*np.cos(a)+e2*np.sin(a); h=sf.cast(c,di,.2); R.append(np.linalg.norm(h-c) if h is not None else .055)
        R=np.array(R); R=(R+np.roll(R,1)+np.roll(R,-1))/3
        def fn(u,v,R=R,c=c,ax=ax,e1=e1,e2=e2): i=int(round(u*12))%12; a=i/12*2*np.pi; w=v*2*np.pi; di=e1*np.cos(a)+e2*np.sin(a); return c+di*(R[i]+.004+.008*np.cos(w))+ax*(.022*np.sin(w)+.003*np.sin(a*3))
        G=grid(12,6,fn,CUFF,(1,1)); s.new(outward(*G,lambda m: c+e1*0+nrm((m-c)-ax*((m-c)@ax))*.055+0*ax),carry(sf,sh.W,G[0]),1,(110,48,0),'cuff')
    wy=s.j('spine_01')[1]+.045; tr.P=tr.P+vnorm(tr.P,tr.F)*.005; ty=.285; T0=Surf(st,tr);
    bx=lambda a: .0
    lo=s.drape(Surf(st,tr),-66,66,wy+.02,.545,14,8,.012,.016,.0015,(768,600,1024,768),(1,1),2,(190,90,40),'apron',fall=.013,seed=8,upper=s.legs(tr)); s.placket(wy+.10,yn-.12)
    # bib of the apron, from the belt to the chest
    yb=wy+.02; yt=s.j('spine_03')[1]+.165; F0=Surf(st); prev={}
    def bib(u,v): y=yb+(yt-yb)*(1-v); hw=.155*(1-ss(.25,1.,1-v))+.105*ss(.25,1.,1-v); x=(u-.5)*2*hw; h=F0.cast([x,y,s.ncz-.02],[0,0,1],.5); return np.array([x,y,(h[2] if h is not None else s.ncz+.1)+.017])
    G=grid(8,8,bib,(790,512,1002,602)); P=G[0].reshape(9,9,3)
    for _ in range(3): P[1:-1,:,2]=np.maximum(P[1:-1,:,2]-.002,(P[:-2,:,2]+P[2:,:,2])/2); P[:,1:-1,2]=np.maximum(P[:,1:-1,2]-.002,(P[:,:-2,2]+P[:,2:,2])/2)
    G=(P.reshape(-1,3),G[1],G[2]); G=outward(*G,lambda m: np.array([m[0],m[1],s.ncz-.05])); s.new(G,carry(F0_w(F0,st),F0.W,G[0]),2,(100,44,16),'bib'); br=P[0]; bibp=s.parts[-1]; sash=s.belt(withw(Surf(st,lo,bibp),st,lo.copy(W=carry(F0,st.W,lo.P)),bibp),[wy+.060,wy+.050,wy+.010,wy-.035,wy-.045],[.003,.012,.015,.013,.005],SASHB,2,(160,80,24),3)
    for sg in(1,-1):  # straps over the shoulders to the belt
        a=br[8 if sg>0 else 0]; yc=(yb+yt)/2+.02; s.over(F0,a[0]*.97,.105*sg,-.05*sg,yc,np.arctan2(a[1]-yc-.012,a[2]-s.ncz+.03),np.pi+np.arctan2(yc-wy,.13),.027,.004,STRAP,6,1,(110,46,0),lambda P: carry(F0,F0.W,P),clr=.008)
    tr=clip(tr,tr.P[:,1]-ty); s.hidden(tr,lo,sash,far=.35); s.add(tr,1,(330,150,60),None,'trousers'); s.hidden(sh,lo,sash,*[p for p in s.parts if p.name=='bib']); s.add(sh,1,(760,350,130),None,'shirt'); s.shoes(BOOTB,sock=False); bs=Surf(*split(tr.copy())[:2])
    full=Surf(s.raw)
    for d in 'lr': s.leg(full,d,.085,ty+.03,.014,(512,768,768,832),1,(100,44,16),12,5,1,0.,'shaft',False)
    # flat cap
    n=36; hb=lambda a: s.EY+.052+.012*np.cos(a)-.004*np.cos(2*a); sk=Surf(s.raw); A=np.linspace(0,2*np.pi,n+1)[:-1]+np.pi; cz=s.HC[2]; r0=np.array([np.linalg.norm((sk.cast([0,hb(a),cz],[np.sin(a),0,np.cos(a)],.4)-np.array([0,hb(a),cz]))) for a in A]); r0=(r0+np.roll(r0,1)+np.roll(r0,-1))/3; top=s.top
    prof=[(0,.004,0),(.013,.0055,0),(.019,.007,0),(.022,.017,.5),(.036,.024,1),(.053,.018,1),(.066,-.004,1)]; f8=lambda a: 1+.012*np.abs(np.cos(a*4))
    def cap(u,v):
        j=int(round(v*9)); i=int(round(u*n))%n; a=A[i]; k=9-j
        if k<7: dy,dr,pf=prof[k]; fr=max(0,np.cos(a))**1.6; r=(r0[i]+dr*(1+.75*fr*pf))*(f8(a) if pf else 1); y=hb(a)+dy-pf*(.030*fr-.006*max(0,-np.cos(a))); return np.array([np.sin(a)*r,y,cz+np.cos(a)*r+.004*pf])
        q=(9-k)/3.; r=(r0[i]+.004)*q*.98; return np.array([np.sin(a)*r,max(top+.008,hb(np.pi/2)+.074)+.004*(1-q)-(.016*max(0,np.cos(a))**1.3-.004*max(0,-np.cos(a)))*q,cz+np.cos(a)*r+.004])
    s.new(outward(*grid(n,9,cap,TWEED,(4,1)),np.array([0,s.EY+.07,cz])),s.w1(head=1),2,(380,180,70),'cap')
    def vis(u,v): a=np.radians(-64+128*u); i=np.interp(a,np.r_[A-2*np.pi,A,A+2*np.pi],np.r_[r0,r0,r0]); e=.056*np.cos(a*1.28)**.7*v if abs(a*1.28)<np.pi/2 else 0; r=i+.004+e; return np.array([np.sin(a)*r,hb(a)+.006-.020*v*np.cos(a*1.2)-.012*(v**2)*(1-abs(np.sin(a)))+.004,cz+np.cos(a)*r])
    G=outward(*grid(12,3,vis,TWEED,(1,1)),np.array([0,0,cz])); s.new(G,s.w1(head=1),2,(56,30,8),'visor'); 
    # moustache
    hs=Surf(s.parts[0])
    for sg in(1,-1):
        pts=[];rr=[]
        for t in np.linspace(0,1,9): x=(.001+.044*t)*sg; y=s.MY+.0125-.006*t-.016*t**2.2+.012*max(0,t-.72)*2.2; h=hs.cast([x,y,s.ncz],[0,0,1],.4); pts.append([x,y,(h[2] if h is not None else s.ncz+.09)+.0015-.001*t]); rr.append(.0068*(1-t**3)**.5*(.72+.45*np.sin(np.pi*min(1,t*1.3)))+.0008)
        s.tube(pts,rr,6,STRAND,s.w1(head=1),2,(84,40,0),1,'stache')
    return s
def F0_w(F0,*ps): F0.W=np.concatenate([p.W for p in ps]); return F0
def man_c():
    s=P1('c',[(T+'universal-male-young-averagemuscle-averageweight',.8),(T+'universal-male-young-maxmuscle-averageweight',.2),(T+'caucasian-male-young',1.),('nose/nose-hump-incr',.25),('chin/chin-width-incr',.2),(EX+'mouth-corner-puller',.22),('eyebrows/eyebrows-angle-down',.3),('eyebrows/eyebrows-trans-down',.15)],1.79).marks(); yn=s.j('neck_01')[1]
    bm=lambda P: beardmask(P,s.EY,s.MY,s.CY,s.ncz,.024)
    s.head(lambda P: P[:,1]-(yn-.010-.12*ss(.0,.05,P[:,2]-s.ncz+.02)*(1-ss(.05,.075,np.abs(P[:,0])))),lambda P,N: N*(.0030*bm(P))[:,None],(1400,680,170)); s.hands(); sh,tr=s.suit(); s.cuffs(sh); st=s_t(s,sh); wy=s.j('spine_01')[1]+.045
    sash=s.belt(withw(Surf(st),st),[wy+.050,wy+.042,wy+.008,wy-.028,wy-.036],[.003,.012,.014,.012,.004],SASHB,2,(130,64,0),3)
    v=s.vest(sh,.017,lambda y: .026+.062*ss(wy+.05,yn-.05,y),lambda P: np.full(len(P),wy-.105),lambda P: np.hypot(P[:,0],P[:,2]-s.ncz+.01)-.086+(P[:,1]<yn-.10)*1.,VESTC,it=12); push_out(v,Surf(sash,sh),.010); v.N=vnorm(v.P,v.F); s.trim(v,.040,.013,FLEECE,2,(230,100,30),step=.024,rep=.10,lift=-.003); s.add(v,2,(380,180,90),None,'vest')
    tr.P=tr.P+vnorm(tr.P,tr.F)*.004; ty=.36; full=Surf(s.raw); tr=clip(tr,tr.P[:,1]-ty); s.hidden(tr,v,sash,far=.35); s.add(tr,1,(330,150,60),None,'trousers')
    for d in 'lr': s.leg(full,d,.085,ty+.03,.012,SOCKC,2,(130,60,24),12,6,1,0.,'sock')
    s.hidden(sh,v,sash); s.placket(wy+.05,yn-.12); s.add(sh,1,(560,270,110),None,'shirt'); s.shoes(BOOTA,sock=False)
    s.wrap(.078,.029,.004,.012,SCARFC,(3,1),2,(360,170,60),seed=9,sag=.022,tilt=.010,fold=.008); push_out(s.parts[-1],Surf(v,*[p for p in s.parts if p.name=='trim']),.006); s.tail(Surf(v,st,*[p for p in s.parts if p.name=='trim']),-.055,yn-.03,-.035,.20,.06,.10,SCARFC,2,(64,30,0),off=.028,seed=6)
    C=np.array([-.03,(yn+wy)/2+.01,s.ncz-.02]); e2=nrm(np.array([.52,.86,0])); vs=withw(Surf(v,st),v,st); s.band(C,[0,0,1],e2,vs,34,.046,.008,CARTR,4,1,(200,90,24),lambda P: carry(vs,vs.W,P),.003,'belt',.012)
    # hair
    h=s.fit('hair','short02'); cx=np.array([h.P[f].mean(0)[0] for f in h.F]); U=h.U; print('hair',[(np.concatenate([u for u,c in zip(U,cx>0) if c==k]).min(0).round(3).tolist(),np.concatenate([u for u,c in zip(U,cx>0) if c==k]).max(0).round(3).tolist()) for k in(True,False)]); s.hairbox={}
    for k,r in((True,HAIR0),(False,HAIR1)):
        ix=[i for i in range(len(U)) if (cx[i]>0)==k]; a=np.concatenate([U[i] for i in ix]); lo,hi=a.min(0)-.004,a.max(0)+.004; s.hairbox[k]=(lo,hi,r)
        for i in ix: q=(U[i]-lo)/(hi-lo); U[i]=np.stack([(r[0]+q[:,0]*(r[2]-r[0]))/1024,1-(r[1]+(1-q[:,1])*(r[3]-r[1]))/1024],1)
    h.W=np.repeat(s.w1(head=1)[None],len(h.P),0); s.add(h,2,(560,270,90),None,'hair'); np.save(OUT+'folk_hairbox.npy',np.array([[*s.hairbox[k][0],*s.hairbox[k][1]] for k in(True,False)])); return s
