# the castaway's hair: a chin-long bob with a parting on her left, grown strand by strand over the head (own work)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin import *
ZC=-.030  # axis of the head
def hull(s):  # what the hair lies on: the head as one round body (no ears, no nose, no eye sockets) and the neck
    from scipy.spatial import ConvexHull
    b=weld(s.skinpart()); hw=b.W[:,s.names.index('head')]; P=b.P; ear=(np.abs(P[:,0])>.062)&(P[:,1]>1.62)&(P[:,1]<1.75)&(P[:,2]>-.105)&(P[:,2]<.030); nose=(np.abs(P[:,0])<.024)&(P[:,1]<1.700)&(P[:,2]>.052); q=P[(hw>.5)&(P[:,1]>1.60)&~ear&~nose]; a=np.linspace(0,2*np.pi,24,endpoint=False); side=np.array([[sg*.0785,1.70+.045*np.sin(t),-.030+.055*np.cos(t)] for t in a for sg in(1,-1)]); q=np.r_[q,side]; h=ConvexHull(q); F=h.simplices.copy(); c=q.mean(0)
    for i,f in enumerate(F):
        if np.cross(q[f[1]]-q[f[0]],q[f[2]]-q[f[0]])@(q[f].mean(0)-c)<0: F[i]=f[::-1]
    k=Part(q,F.tolist(),[np.zeros((3,2))]*len(F),np.zeros((len(q),len(s.names)))); n=b.copy().keep([1.44<P[f][:,1].mean()<1.615 for f in b.F]); return Surf(k,n),k
class Field:
    def __init__(s,sf): s.sf=sf
    def d(s,p):  # signed distance and normal
        l,n,f,di=s.sf.near(p); v=p-l; sg=1 if v@n>=0 else -1; return sg*di,(v/di*sg if di>1e-6 else n)
MUFF=np.array([.0,1.688,-.030])  # the ear cups press the hair flat
def muffw(p): return float(np.exp(-(((p[1]-MUFF[1])/.048)**2+((p[2]-MUFF[2])/.042)**2)**2))*float(ss(.045,.065,abs(p[0])))
def comb(p,sd,f=1.):  # where the hair wants to go; sd: from -1 (her right of the parting) over 0 (back of the head) to +1 (her left); f: how far it is brought to the front
    x,y,z=p; m=abs(sd); fr=float(ss(-.045,.022,z))*f; d=np.array([0,-1.,0])
    if sd<0: k=float(ss(-.066,-.010,x)); d+=np.array([-1.,0,0])*m*(fr*(.12+1.75*k)+.22*(1-fr))+np.array([0,0,1.])*m*(.22*fr*float(ss(-.04,.02,x))-.05*(1-fr))+np.array([0,.12,0])*fr*k
    else: k=float(ss(.078,.034,x)); d+=np.array([1.,0,0])*m*(fr*(.10+.95*k)+.18*(1-fr))+np.array([0,0,1.])*m*(-.62*fr*float(ss(1.70,1.76,y))-.05*(1-fr))+np.array([0,.10,0])*fr*k
    return d
def grow(F,p0,v0,sd,off,yend,ds=.006,lift=.030,curl=1.,wob=(0,0),stiff=.30,f=1.):
    p=np.array(p0,float); v=nrm(np.array(v0,float)); out=[p.copy()]; L=0
    for k in range(80):
        T=comb(p,sd,f); low=float(ss(1.690,1.600,p[1])); r=np.array([p[0],0,p[2]-ZC]); rn=nrm(r); mw=muffw(p); T=T-rn*(low*1.0*curl+mw*.55); T+=np.cross([0,1.,0],rn)*wob[0]*math.sin(L*38+wob[1]); xl=float(np.interp(p[1],[1.58,1.62,1.66,1.70,1.74,1.77],[.064,.068,.073,.0775,.084,.110])); side=float(ss(-.016,.004,p[2])*ss(-.004,.008,abs(p[0])-xl)); T[0]-=np.sign(p[0])*1.5*side; T=nrm(T); d,n=F.d(p); top=float(ss(1.745,1.800,p[1])); qf=float(ss(-.012,.010,p[2])*ss(.052,.030,p[2])*ss(1.762,1.792,p[1])); bk=float(ss(-.062,-.122,p[2])*ss(1.775,1.700,p[1])*ss(1.572,1.625,p[1])); bw=float(np.exp(-((p[2]+.029)/.017)**2)*ss(1.705,1.73,p[1])); o=(off*(1-.42*top)*(1-.72*mw)*(1-.60*bw)*(1-.62*float(ss(-.022,.004,p[2])*ss(1.765,1.735,p[1])))+.026*bk+.0095*qf+.0125*float(ss(1.745,1.800,p[1])*ss(-.032,-.062,p[2])))*float(ss(0,lift,L))+.0012
        if d<o+.012: T=nrm(T-n*min(0,T@n)*float(ss(o+.012,o,d)))
        v=nrm(v*(1-stiff)+T*stiff); q=p+v*ds; d,n=F.d(q)
        if d<o: q=q+n*(o-d); v=nrm(q-p)
        p=q; L+=ds; out.append(p.copy())
        if p[1]<yend and v[1]<0: break
    return np.array(out)
def rootline(sf,n):  # parting from the forehead to the crown, round the crown and back on the other side
    A=np.array([[.0270,1.770,.050],[.0285,1.784,.034],[.0275,1.797,.012],[.0230,1.806,-.012],[.0155,1.811,-.036],[.0085,1.810,-.056]]); A=resample(A,40); R=[]
    for q in A: h=sf.cast([0,1.715,ZC],q-np.array([0,1.715,ZC]),.3); R.append(h)
    R=np.array(R); c=R[-1]; w=.0006; r_=R-np.array([w,0,0]); l_=R+np.array([w,0,0]); ring=[]; ra=np.linspace(-90,-270,42)[1:-1]
    for a in ra: q=np.radians(a); g=c+np.array([math.sin(q)*.007,0,math.cos(q)*.007]); h=sf.cast([0,1.715,ZC],g-np.array([0,1.715,ZC]),.3); ring.append(h)
    ring=np.array(ring); P=np.concatenate([r_,ring,l_[::-1]]); sd=np.r_[-np.ones(len(r_)),np.sin(np.radians(ra)),np.ones(len(l_))]; fw=np.linspace(0,1,len(r_)); V=np.concatenate([np.stack([-np.ones(len(r_)),np.full(len(r_),.30),.75*(1-fw)**1.5],1),nrm((ring-c)*[1,0,1])+[0,.10,0],np.stack([np.ones(len(l_)),np.full(len(l_),.30),.45*fw**1.5],1)]); u=np.r_[np.linspace(0,.33,len(r_)),np.linspace(.33,.69,len(ring)+2)[1:-1],np.linspace(.69,1,len(l_))]; return u,P,V,sd
EW=1.45  # more points near the root, where the hair rises and turns over
def along(p,n,e=EW,f=1.,t=None):  # a strand on n points, closer together at its start; f: how much of it is left
    l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; t=np.linspace(0,1,n)**e*f if t is None else t; return np.stack([np.interp(t*l[-1],l,p[:,k]) for k in range(3)],1)
YE=[(0,1.618),(.10,1.602),(.22,1.584),(.36,1.572),(.51,1.565),(.66,1.572),(.80,1.584),(.92,1.602),(1,1.616)]  # where the ends hang
# drawn by hand: how the hair falls in front of the headband. -1 is the long side, that is swept over the forehead; places 0 (hairline), 1/2, 1 (up at the band)
GL={-1:[[(.0300,1.768,.049),(.0190,1.779,.061),(.0010,1.774,.0705),(-.0205,1.753,.0745),(-.0395,1.725,.0700),(-.0545,1.698,.0575),(-.0625,1.671,.0430),(-.0665,1.647,.0320),(-.0650,1.625,.0260)],
        [(.0310,1.784,.034),(.0185,1.798,.046),(-.0040,1.804,.0590),(-.0300,1.793,.0655),(-.0540,1.768,.0615),(-.0710,1.736,.0490),(-.0805,1.703,.0340),(-.0800,1.669,.0230),(-.0740,1.638,.0170)],
        [(.0300,1.796,.012),(.0170,1.808,.021),(-.0080,1.815,.031),(-.0370,1.806,.0385),(-.0630,1.782,.0385),(-.0815,1.751,.0315),(-.0900,1.717,.0220),(-.0880,1.680,.0170),(-.0800,1.645,.0150)]],
    1:[[(.0275,1.768,.049),(.0375,1.774,.0570),(.0485,1.766,.0600),(.0575,1.746,.0555),(.0645,1.722,.0475),(.0690,1.697,.0385),(.0700,1.670,.0310),(.0670,1.643,.0270)],
       [(.0280,1.784,.034),(.0405,1.788,.0415),(.0555,1.781,.0465),(.0690,1.763,.0440),(.0785,1.737,.0365),(.0825,1.708,.0280),(.0800,1.677,.0210),(.0740,1.646,.0170)],
       [(.0275,1.796,.012),(.0415,1.801,.0180),(.0590,1.794,.0245),(.0755,1.774,.0260),(.0860,1.747,.0235),(.0890,1.716,.0200),(.0860,1.682,.0160),(.0790,1.648,.0140)]]}
def spline(Q,n=44):
    from scipy.interpolate import CubicSpline
    Q=np.asarray(Q,float); l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]; return CubicSpline(l,Q)(np.linspace(0,l[-1],n))
def norms(p,F):  # outward of the head along a strand
    r=[]
    for q in p: c=np.array([0,min(q[1],1.715)+.0,ZC]); d,n=F.d(q); o=nrm(q-c); r.append(nrm(o*.55+n*.45))
    return np.array(r)
class Sac:
    FR,BL=.135,.205  # places on the parting: up to here the drawn falls, from there on the hair that grows by itself
    def __init__(s,man,seed=4): s.man=man; s.sf,s.hp=hull(man); s.F=Field(s.sf); s.u,s.P,s.V,s.sd=rootline(s.sf,60); s.rs=np.random.default_rng(seed)
    def root(s,u): u=min(max(u,0),1); p=np.array([np.interp(u,s.u,s.P[:,k]) for k in range(3)]); v=nrm(np.array([np.interp(u,s.u,s.V[:,k]) for k in range(3)])); return p,v,float(np.interp(u,s.u,s.sd))
    def yend(s,u): return float(np.interp(u,[a for a,_ in YE],[b for _,b in YE]))
    def grown(s,u,off,dy=0,**k): p,v,sd=s.root(u); return grow(s.F,p,v,sd,off,s.yend(u)+dy,**k)
    def drawn(s,sd,k,off):
        k=min(max(k,0),1)*2; i=min(int(k),1); w=k-i; Q=np.array(GL[sd][i])*(1-w)+np.array(GL[sd][i+1])*w; p=spline(Q); N=norms(p,s.F); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; return p+N*((off-.0115)*ss(0,.03,L))[:,None]
    def line(s,u,off,dy=0,f=1.,wave=(0,0),n=44,**k):  # one strand from the place u of the parting: 0 front of the long side .. 1 front of the short side
        q=min(u,1-u); sd=-1 if u<.5 else 1; w=float(ss(s.BL,s.FR,q)); a=along(s.drawn(sd,q/s.FR,off),n,1) if w>0 else None; b=along(s.grown(u,off,dy,**k),n,1) if w<1 else None; p=a if b is None else b if a is None else a*w+b*(1-w)
        L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
        if wave[0]: t=nrm(np.gradient(p,axis=0)); N=norms(p,s.F); la=nrm(np.cross(t,N)); p=p+la*(wave[0]*np.sin(L/.078*2*np.pi+wave[1])*ss(.02,.10,L))[:,None]+N*(wave[0]*.55*np.sin(L/.066*2*np.pi+wave[1]*1.7)*ss(.03,.10,L))[:,None]
        for i in range(1,n):
            d,nn=s.F.d(p[i])
            if d<.0035: p[i]+=nn*(.0035-d)
        q=((p[:,1]-1.688)/.058)**2+((p[:,2]+.030)/.050)**2; m=.0735+.06*ss(.80,1.35,q); p[:,0]=np.where(q<1.35,np.clip(p[:,0],-m,m),p[:,0])  # below the ear cups, never through them
        return along(p,n,1,f)
def card(p,N,w,tw=0,cols=1,bow=.12,tv=None,rnd=.62):  # a ribbon of hair: p centre line, N outward, w width along it, tw twist; its light is that of a round lock (rnd)
    t=nrm(np.gradient(p,axis=0)); sd=nrm(np.cross(t,N)); m=len(p); w=np.broadcast_to(w,(m,)); tw=np.broadcast_to(tw,(m,)); sd=sd*np.cos(tw)[:,None]+np.cross(t,sd)*np.sin(tw)[:,None]; nn=nrm(np.cross(sd,t)); nn=np.where((nn*N).sum(1,keepdims=True)<0,-nn,nn); P=[];M=[]
    for i in range(m):
        for c in range(cols+1): a=c/cols-.5; P.append(p[i]+sd[i]*a*w[i]-nn[i]*bow*w[i]*(4*a*a)*.5); M.append(nrm(N[i]*.6+nn[i]*.4+sd[i]*2*a*rnd+np.array([0,.11,0])))
    F=[];U=[]; tv=np.linspace(0,1,m) if tv is None else tv
    for i in range(m-1):
        for c in range(cols): a=i*(cols+1)+c; F.append([a,a+cols+1,a+cols+2,a+1]); U.append([(c/cols,1-tv[i]),(c/cols,1-tv[i+1]),((c+1)/cols,1-tv[i+1]),((c+1)/cols,1-tv[i])])
    P=np.array(P); M=np.array(M)
    for i,f in enumerate(F):
        if np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])@M[f].sum(0)<0: F[i]=f[::-1]; U[i]=U[i][::-1]
    return P,F,[np.array(q) for q in U],M
NS=8  # strips of the picture: 0 the dark coat below, 1..3 full locks, 4..5 looser, 6..7 single hairs
def strip(U,k,v0=0,v1=1,mir=False,pad=.006): return [np.stack([(k+pad*NS+(1-2*pad*NS)*(1-u[:,0] if mir else u[:,0]))/NS,1-(v0+(v1-v0)*(1-u[:,1]))],1) for u in U]
def build(s,lv=0):  # -> P,F,U,N,occlusion
    r=s.rs=np.random.default_rng(23); A=[]
    def put(P,F,U,N,o): A.append((np.asarray(P),F,U,np.asarray(N),np.broadcast_to(np.asarray(o,float),(len(P),)).copy()))
    # the coat below: closed, dark
    nu,nv={0:(48,11),1:(26,8),2:(16,6)}[lv]; off=.0062 if lv<2 else .0100; us=np.linspace(0,1,nu); G=np.array([along(s.line(u,off,.012,f=.70+.24*float(ss(0,.16,min(u,1-u)))),nv) for u in us])
    for _ in range(2): G[1:-1,1:]=G[1:-1,1:]*.5+(G[:-2,1:]+G[2:,1:])*.25
    P=G.reshape(-1,3); F=[];U=[]; N=np.array([norms(g,s.F) for g in G]).reshape(-1,3); L0=0 if lv<2 else 1
    for i in range(nu-1):
        for j in range(nv-1):
            a=i*nv+j; F.append([a,a+1,a+nv+1,a+nv]); w=(i%2)/2; k=L0+((i//2)%3 if lv==2 else 0); u0,u1=(k+.05+.9*w)/NS,(k+.05+.9*(w+.5))/NS; v0,v1=1-(j/(nv-1))**EW*.98,1-((j+1)/(nv-1))**EW*.98; U.append(np.array([(u0,v0),(u0,v1),(u1,v1),(u1,v0)]))
    f=F[len(F)//2]; g=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])
    if g@N[f[0]]<0: F=[q[::-1] for q in F]; U=[q[::-1] for q in U]
    put(P,F,U,nrm(N+np.array([0,.11,0])),np.tile(np.linspace(.40,.28,nv),nu))
    def locks(nl,k,off,wid,strips,seg,cols,occ,u0=0.,u1=1.,du=.020,wv=.0024,tw=.14,fr=(.90,1.),dy=.008,start=(0,0),gather=.42,rnd=.50,drop=0.):
        for i in range(nl):
            uc=float(np.clip(u0+(u1-u0)*(i+.5)/nl+r.normal(0,.22/nl*(u1-u0)),u0+.002,u1-.002)); sg=seg+(6 if min(uc,1-uc)<.17 and lv==0 else 0); co=r.normal(0,.0013); ph=r.uniform(0,6.283); wa=wv*r.uniform(.5,1.5); dyc=r.normal(0,dy); fc=r.uniform(*fr); cu=.80+r.normal(0,.38); K=dict(wob=(r.normal(0,.10),ph),curl=cu); cen=None
            for j in range(k):
                q=(j-(k-1)/2); u=float(np.clip(uc+du*q+r.normal(0,du*.18),.0,1.)); u=min(u,.4999) if uc<.3 else max(u,.5001) if uc>.7 else u; o=max(.004,off+co+r.normal(0,.0009)+.0010*(j%2)); p=s.line(u,o,dyc+r.normal(0,.004),f=fc*r.uniform(.94,1.),wave=(wa,ph+r.normal(0,.25)),**K)
                if cen is None: cen=s.line(uc,o,dyc,f=fc,wave=(wa,ph),**K)
                t=np.linspace(0,1,len(p)); p=p+np.array([0,-1.,0])*(drop*r.random()*np.sin(np.pi*np.clip(t*1.25,0,1))**1.2)[:,None]; g=(gather if k>1 else 0.)*ss(.40,1.,t); p=p*(1-g)[:,None]+(cen+(p-cen).mean(0)*.0)*g[:,None]; st=r.uniform(*start); p=p[int(st*(len(p)-1)):]; t=np.linspace(0,1,sg+1); t[1:-1]+=np.clip(r.normal(0,.22/sg,sg-1),-.4/sg,.4/sg); t=t**(1.25 if st<=.02 else 1.); p=along(p,sg+1,t=t); N=norms(p,s.F)
                if st<=.02: p=p.copy(); p[0]-=N[0]*.0045; p[1]-=N[1]*.0010
                else: p=p-N*(off*.75*np.exp(-np.linspace(0,1,sg+1)/.10)*.6)[:,None]
                w=wid*r.uniform(.82,1.22)*(.52+.48*ss(0,.20,t))*(1-.55*ss(.58,1,t)); P,F,U,Nn=card(p,N,w,q*.10+r.normal(0,tw)*ss(.05,.3,t)+t*r.normal(0,tw*1.6),cols,tv=t,rnd=rnd); put(P,F,strip(U,int(r.choice(strips)),0 if st<=.02 else .10,1,r.random()<.5),Nn,np.repeat(occ*(1-.55*t),cols+1))
    if lv==0:
        locks(32,3,.0092,.0210,(1,2,3),11,1,.16,fr=(.86,1.),dy=.011); locks(32,3,.0126,.0200,(1,2,3,4),12,1,.10,fr=(.76,1.),dy=.011); locks(32,2,.0160,.0180,(2,3,4,5),11,1,.05,fr=(.62,.98),wv=.0032,tw=.2)
        locks(10,2,.0165,.0175,(3,4,5),14,2,.05,u0=.0,u1=.15,du=.011,wv=.0036,fr=(.72,1.),tw=.18); locks(20,1,.0140,.0120,(6,7,5),13,1,.03,u0=.0,u1=.030,wv=.0050,fr=(.66,1.04),tw=.35,drop=.024); locks(12,1,.0125,.0110,(6,7,5),11,1,.03,u0=.970,u1=1.,wv=.0045,fr=(.66,1.03),tw=.35,drop=.016); locks(26,1,.0185,.0120,(4,5,6),7,1,.05,fr=(.55,.96),wv=.0042,tw=.32,start=(0,.35)); locks(34,1,.0215,.0085,(6,7),7,1,0,fr=(.45,1.),wv=.0060,tw=.6,start=(0,.45),rnd=.3)
    elif lv==1: locks(24,2,.0110,.0300,(1,2,3),6,1,.24); locks(18,1,.0155,.0290,(1,2,3,4),6,1,.12,fr=(.72,1.),wv=.003); locks(14,1,.0195,.0170,(4,5,6),5,1,.02,fr=(.6,1.),wv=.0045,tw=.3)
    else: locks(22,1,.0135,.0440,(1,2,3),4,1,.10,tw=.05)
    P=[];F=[];U=[];N=[];O=[];n=0
    for p,f,u,nn,o in A: P.append(p); F+=[[i+n for i in q] for q in f]; U+=u; N.append(nn); O.append(o); n+=len(p)
    return np.concatenate(P),F,U,np.concatenate(N),np.concatenate(O)
def doku(H=2048,seed=5):  # own picture of hair: rgb + coverage, and height for the normals. every strip is a lock of finer locks, dark between them
    r=np.random.default_rng(seed); W=H//NS; C=np.zeros((H,H,3),np.float32); A=np.zeros((H,H),np.float32); Z=np.zeros((H,H),np.float32); y=np.arange(H)/H; lo=np.array([.100,.0415,.0115]); hi=np.array([.210,.0960,.0300])
    for k in range(NS):
        dens=(420,330,310,300,210,170,64,42)[k]; ncl=(22,24,22,21,16,13,14,11)[k]; cx=np.linspace(.04,.96,ncl)+r.normal(0,.016,ncl); hw=np.full(ncl,.0165)*r.uniform(.60,1.55,ncl); cb=np.exp(r.normal(0,.15,ncl)); cph=r.uniform(0,6.28,ncl); cfr=r.uniform(3.6,8.4,ncl); cam=r.uniform(.008,.030,ncl); cl=r.uniform(.80,1.0,ncl); q=k*W; under=.40 if k==0 else .05
        a=np.zeros((H,W),np.float32); c=np.zeros((H,W,3),np.float32); z=np.zeros((H,W),np.float32)
        for i in range(dens):
            dep=i/dens; g=int(r.integers(ncl)) if i>dens*under else -1
            if g<0: x0=r.uniform(.015,.985); b=.42*np.exp(r.normal(0,.20)); ln=r.uniform(.70,.97) if k<4 else r.uniform(.5,.95); x=x0+.01*np.sin(y*r.uniform(3,7)+r.uniform(0,6))+(.5-x0)*.05*y; e_=1.
            else:
                o=np.clip(r.normal(0,.55),-1.25,1.25); x0=cx[g]+hw[g]*o*(1. if k<6 else 1.6); e_=1-.36*min(1,abs(o))**2; b=cb[g]*np.exp(r.normal(0,.15))*(.74+.42*dep); ln=min(1.02,cl[g]*r.uniform(.86,1.04)); x=x0+cam[g]*np.sin(y*cfr[g]+cph[g])+(cx[g]-x0)*(.62*ss(.40,1,y)-.45*np.sin(np.pi*y*1.4+cph[g])**2)+r.normal(0,.012)*y*y+.004*np.sin(y*r.uniform(8,16)+r.uniform(0,6))
            x=np.clip(x,.012,.988); wd=r.uniform(.80,1.45)*(1.12 if k<4 else 1.)*(W/256)*(1-.55*ss(.72,1,y/ln)); rows=np.nonzero(y<ln)[0]; X=x[rows]*W; j0=np.floor(X-3).astype(int); tone=b*e_*(.86+.14*np.sin(y[rows]*r.uniform(5,15)+r.uniform(0,6)))*(.66+.44*ss(0,.30,y[rows]))*(1+.10*ss(.6,1,y[rows])); m0=float(np.clip(.30+.55*dep*e_+r.normal(0,.12),0,1)); base=lo*(1-m0)+hi*m0; hue=np.array([1+r.normal(0,.03),1.,1-abs(r.normal(0,.08))])
            for d in range(7):
                j=j0+d; ok=(j>=0)&(j<W); e=np.exp(-((j+.5-X)/wd[rows])**2); m=ok&(e>.12); rr=rows[m]; jj=j[m]; ee=e[m]; cov=np.clip(ee*1.7,0,1); lit=(tone[m]*(.52+.55*ee))[:,None]*base*hue; c[rr,jj]=c[rr,jj]*(1-cov[:,None])+lit*cov[:,None]; a[rr,jj]=1-(1-a[rr,jj])*(1-cov); z[rr,jj]=np.maximum(z[rr,jj]*(1-cov),0)+cov*(dep*.7+.3*ee)*(.45+.55*e_)
        C[:,q:q+W]=c; A[:,q:q+W]=a; Z[:,q:q+W]=z
    ix=nd.distance_transform_edt(A<.35,return_distances=False,return_indices=True); C=C[ix[0],ix[1]]; lu=(C*np.array([.30,.55,.15])).sum(2); m=(A>.4); m[:,:W]=False; C*=.0520/lu[m].mean(); C[:,:W]*=.50; print('light',(lu*.0520/lu[m].mean())[m].mean().round(4),'spread',np.percentile((lu*.0520/lu[m].mean())[m],[2,10,50,90,98]).round(4),'full',[(A[:,k*W:(k+1)*W]>.4).mean().round(2) for k in range(NS)]); return C,A,Z
def srgb(c): c=np.clip(c,0,1); return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def lin(c): c=np.asarray(c,float); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def objN(name,P,F,U,N,mat):  # mesh with given normals
    me=bpy.data.meshes.new(name); me.from_pydata([(a[0],-a[2],a[1]) for a in P],[],F); l=me.uv_layers.new(name='uv'); l.data.foreach_set('uv',np.concatenate(U).astype(np.float32).ravel()); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update(); me.normals_split_custom_set_from_vertices([(n[0],-n[2],n[1]) for n in N]); return o
