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
        T=comb(p,sd,f); low=float(ss(1.690,1.600,p[1])); r=np.array([p[0],0,p[2]-ZC]); rn=nrm(r); mw=muffw(p); T=T-rn*(low*1.0*curl+mw*.55); T+=np.cross([0,1.,0],rn)*wob[0]*math.sin(L*38+wob[1]); xl=float(np.interp(p[1],[1.58,1.62,1.66,1.70,1.74,1.77],[.064,.068,.073,.0775,.084,.110])); side=float(ss(-.016,.004,p[2])*ss(-.004,.008,abs(p[0])-xl)); T[0]-=np.sign(p[0])*1.5*side; T=nrm(T); d,n=F.d(p); top=float(ss(1.745,1.800,p[1])); qf=float(ss(-.012,.010,p[2])*ss(.052,.030,p[2])*ss(1.762,1.792,p[1])); bk=float(ss(-.062,-.122,p[2])*ss(1.775,1.700,p[1])*ss(1.572,1.625,p[1])); bw=float(np.exp(-((p[2]+.029)/.017)**2)*ss(1.705,1.73,p[1])); o=(off*(1-.42*top)*(1-.72*mw)*(1-.60*bw)*(1-.62*float(ss(-.022,.004,p[2])*ss(1.765,1.735,p[1])))+.026*bk+.0095*qf)*float(ss(0,lift,L))+.0012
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
def along(p,n,e=EW):  # a strand on n points, closer together at its start
    l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; t=np.linspace(0,1,n)**e; return np.stack([np.interp(t*l[-1],l,p[:,k]) for k in range(3)],1)
YE=[(0,1.618),(.10,1.604),(.22,1.590),(.36,1.572),(.51,1.562),(.66,1.572),(.80,1.590),(.92,1.604),(1,1.616)]  # where the ends hang
class Sac:
    def __init__(s,man,seed=4): s.man=man; s.sf,s.hp=hull(man); s.F=Field(s.sf); s.u,s.P,s.V,s.sd=rootline(s.sf,60); s.rs=np.random.default_rng(seed); s.cache={}
    def root(s,u): u=min(max(u,0),1); p=np.array([np.interp(u,s.u,s.P[:,k]) for k in range(3)]); v=nrm(np.array([np.interp(u,s.u,s.V[:,k]) for k in range(3)])); return p,v,float(np.interp(u,s.u,s.sd))
    def yend(s,u): return float(np.interp(u,[a for a,_ in YE],[b for _,b in YE]))
    def strand(s,u,off,dy=0,n=12,**k):
        p,v,sd=s.root(u); return along(grow(s.F,p,v,sd,off,s.yend(u)+dy,**k),n)
    def sheet(s,off,dy,nu,nv,u0=0,u1=1,smo=2):  # one closed coat: neighbouring strands joined
        us=np.linspace(u0,u1,nu); G=np.array([s.strand(u,off,dy+.055*float(ss(.15,.02,min(u,1-u))),nv) for u in us])
        for _ in range(smo): G[1:-1,1:]=G[1:-1,1:]*.5+(G[:-2,1:]+G[2:,1:])*.25
        return us,G
def norms(p,F):  # outward of the head along a strand
    r=[]
    for q in p: c=np.array([0,min(q[1],1.715)+.0,ZC]); d,n=F.d(q); o=nrm(q-c); r.append(nrm(o*.55+n*.45))
    return np.array(r)
def card(p,N,w,tw=0,cols=1,bow=.12,tv=None):  # a ribbon of hair: p centre line, N outward, w width along it, tw twist
    t=nrm(np.gradient(p,axis=0)); sd=nrm(np.cross(t,N)); m=len(p); w=np.broadcast_to(w,(m,)); tw=np.broadcast_to(tw,(m,)); sd=sd*np.cos(tw)[:,None]+np.cross(t,sd)*np.sin(tw)[:,None]; nn=nrm(np.cross(sd,t)); nn=np.where((nn*N).sum(1,keepdims=True)<0,-nn,nn); P=[];
    for i in range(m):
        for c in range(cols+1): a=c/cols-.5; P.append(p[i]+sd[i]*a*w[i]-nn[i]*bow*w[i]*(4*a*a)*.5)
    F=[];U=[]; tv=np.linspace(0,1,m) if tv is None else tv
    for i in range(m-1):
        for c in range(cols): a=i*(cols+1)+c; F.append([a,a+cols+1,a+cols+2,a+1]); U.append([(c/cols,1-tv[i]),(c/cols,1-tv[i+1]),((c+1)/cols,1-tv[i+1]),((c+1)/cols,1-tv[i])])
    P=np.array(P); f=F[len(F)//2]; g=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])
    if g@N[m//2]<0: F=[q[::-1] for q in F]; U=[q[::-1] for q in U]
    return P,F,[np.array(q) for q in U],np.repeat(N,cols+1,0)
NS=8  # strips of the picture: 0..2 dense, 3..5 looser, 6..7 single hairs
def strip(U,k,v0=0,v1=1,mir=False,pad=.006): return [np.stack([(k+pad*NS+(1-2*pad*NS)*(1-u[:,0] if mir else u[:,0]))/NS,1-(v0+(v1-v0)*(1-u[:,1]))],1) for u in U]
def bang(s,u0,slope,off,xb,yend,n):  # fringe: from the front of the parting over the forehead to the other temple, then down
    p,v,_=s.root(u0); p=p.copy(); v=nrm(np.array([-.75,.22,.62])); out=[p.copy()]; L=0; ds=.005
    for k in range(60):
        g=float(ss(xb+.022,xb-.004,p[0])); T=np.array([-1.,-slope,.10])*(1-g)+np.array([-.20,-1.,-.20-.5*float(ss(1.70,1.66,p[1]))])*g; d,nn=s.F.d(p); o=off*float(ss(0,.022,L))+.0014; T=nrm(T); T=nrm(T-nn*(T@nn)) if d<o+.004 else T; v=nrm(v*.62+T*.38); q=p+v*ds; d,nn=s.F.d(q)
        if d<o: q=q+nn*(o-d)
        elif d>o+.003: q=q-nn*(d-o-.003)*.35
        v=nrm(q-p); p=q; L+=ds; out.append(p.copy())
        if p[1]<yend: break
    return along(np.array(out),n)
def build(s,lv=0):  # -> P,F,U,N,occlusion
    r=s.rs=np.random.default_rng(11); A=[]; 
    def put(P,F,U,N,o): A.append((np.asarray(P),F,U,np.asarray(N),np.broadcast_to(np.asarray(o,float),(len(P),)).copy()))
    nu,nv={0:(46,11),1:(26,8),2:(16,6)}[lv]
    us,G=s.sheet(.0065,.014 if lv<2 else .0,nu,nv); P=G.reshape(-1,3); F=[];U=[]; N=np.array([norms(g,s.F) for g in G]).reshape(-1,3); rep=nu//2 if lv<2 else 5
    for i in range(nu-1):
        for j in range(nv-1):
            a=i*nv+j; F.append([a,a+1,a+nv+1,a+nv]); w=(i%2)/2; k=(i//2)%3; u0,u1=(k+.05+.9*w)/NS,(k+.05+.9*(w+.5))/NS; v0,v1=1-(j/(nv-1))**EW*.98,1-((j+1)/(nv-1))**EW*.98; U.append(np.array([(u0,v0),(u0,v1),(u1,v1),(u1,v0)]))
    f=F[len(F)//2]; g=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])
    if g@N[f[0]]<0: F=[q[::-1] for q in F]; U=[q[::-1] for q in U]
    put(P,F,U,N,np.tile(np.linspace(.42,.30,nv),nu))
    def lay(nc,off,wid,strips,dy,seg,cols,occ,cl=3,start=(0,0),jit=.012,tw=.16,wv=.10,v0=0.):
        us=(np.arange(nc)+.5)/nc
        for i,u in enumerate(us):
            if i%cl==0: cu,co,cw,cp=r.normal(0,jit*.6),r.normal(0,.0016),r.normal(0,wv),r.uniform(0,6.3)
            u=np.clip(u+r.normal(0,jit*.5)+cu,0.004,.996); o=max(.004,off+co+r.normal(0,.0012)); p=s.strand(u,o,dy+r.normal(0,.009)-abs(r.normal(0,.006)),seg*4,wob=(cw+r.normal(0,wv*.4),cp),curl=.42+r.normal(0,.42)); st=r.uniform(*start)*(len(p)-1); p=along(p[int(st):],seg+1,EW if st<=1 else 1.); N=norms(p,s.F); p=p.copy(); p[0]-=N[0]*.0045; p[1]-=N[1]*.0010
            if st>1: sink=np.exp(-np.linspace(0,1,seg+1)/.10)*.6; p=p-N*(off*.75*sink)[:,None]
            t=np.linspace(0,1,seg+1)**(EW if st<=1 else 1.); w=wid*r.uniform(.8,1.25)*(.55+.45*ss(0,.22,t))*(1-.50*ss(.62,1,t)); P,F,U,Nn=card(p,N,w,r.normal(0,tw)*ss(.05,.3,t)+t*r.normal(0,tw*1.5),cols,tv=t); k=int(r.choice(strips)); put(P,F,strip(U,k,v0 if st<=1 else .10,1,r.random()<.5),Nn,np.repeat(occ*(1-.55*t),cols+1))
    if lv==0:
        lay(76,.0100,.021,(0,1,2),.004,10,2,.30); lay(72,.0140,.019,(1,2,3,4),.004,10,2,.20); lay(58,.0175,.016,(3,4,5),.008,8,1,.10,start=(.0,.45),wv=.16); lay(58,.0195,.012,(4,5,6,7),.010,8,1,.04,start=(.25,.55),tw=.3,wv=.26); lay(34,.0230,.0085,(6,7),.002,7,1,0,start=(.25,.62),tw=.6,wv=.55,cl=1)
    elif lv==1: lay(44,.0110,.030,(0,1,2),.0,6,1,.22); lay(40,.0160,.024,(2,3,4),-.002,6,1,.10,start=(0,.35)); lay(22,.020,.016,(4,5),-.004,5,1,.02,start=(.1,.5),tw=.3,wv=.2)
    else: lay(22,.0135,.044,(0,1,2),-.002,4,1,.10,start=(0,.1),tw=.05)
    nb,wd,sg,co=((26,.0125,10,2),(11,.0185,7,1),(5,.032,5,1))[lv]
    for i in range(nb):
        a=(i+.5)/nb; la=i%3; u0=float(np.clip(.012+.125*a+r.normal(0,.006),.003,.2)); sl=1.02-.62*a+r.normal(0,.05); off=.0085+.0032*la+.004*a; xb=-.047-.010*a+r.normal(0,.004); ye=1.672-.028*a+.012*r.normal()+(0 if la<2 else .022*r.random()); p=bang(s,u0,sl,off,xb,ye,sg+1); N=norms(p,s.F); p=p.copy(); p[0]-=N[0]*.0045; t=np.linspace(0,1,sg+1)**EW; w=wd*r.uniform(.8,1.2)*(.50+.50*ss(0,.2,t))*(1-.62*ss(.55,1,t)); P,F,U,Nn=card(p,N,w,r.normal(0,.10)*ss(.05,.3,t)+t*r.normal(0,.2),co,tv=t); k=int(r.choice((0,1,2,3) if la==0 else (2,3,4,5) if la==1 else (4,5,6,7))) if lv<2 else int(r.choice((0,1,2))); put(P,F,strip(U,k,0,1,r.random()<.5),Nn,np.repeat((.20-.08*la)*(1-.5*t),co+1))
    P=[];F=[];U=[];N=[];O=[];n=0
    for p,f,u,nn,o in A: P.append(p); F+=[[i+n for i in q] for q in f]; U+=u; N.append(nn); O.append(o); n+=len(p)
    return np.concatenate(P),F,U,np.concatenate(N),np.concatenate(O)
def doku(H=2048,seed=3):  # own strand picture: rgb + coverage, and height for the normals
    r=np.random.default_rng(seed); W=H//NS; C=np.zeros((H,H,3),np.float32); A=np.zeros((H,H),np.float32); Z=np.zeros((H,H),np.float32); y=np.arange(H)/H; base=np.array([.140,.070,.0300])
    for k in range(NS):
        dens=(430,430,410,270,240,200,70,46)[k]; ncl=(15,14,16,13,12,10,10,8)[k]; cx=np.sort(r.uniform(.05,.95,ncl)); cb=np.exp(r.normal(0,.09,ncl)); cph=r.uniform(0,6.28,ncl); cam=r.uniform(.004,.018,ncl); cl=r.uniform(.86,1.0,ncl); q=(k*W)
        a=np.zeros((H,W),np.float32); c=np.zeros((H,W,3),np.float32); z=np.zeros((H,W),np.float32); order=np.arange(dens)
        for i in order:
            g=r.integers(ncl) if i>dens*(.55 if k<3 else .30) else -1; dep=i/dens
            if g<0: x0=r.uniform(.015,.985); b=np.exp(r.normal(-.25,.16)); ln=r.uniform(.66,.96) if k<3 else r.uniform(.5,.95); x=x0+.01*np.sin(y*r.uniform(3,7)+r.uniform(0,6))+(.5-x0)*.05*y
            else: x0=cx[g]+r.normal(0,.030 if k<6 else .10); b=cb[g]*np.exp(r.normal(0,.17))*(.80+.35*dep); ln=min(1.02,cl[g]*r.uniform(.86,1.04)); x=x0+cam[g]*np.sin(y*6+cph[g])+(cx[g]-x0)*(.75*ss(.45,1,y))+r.normal(0,.012)*y*y+.004*np.sin(y*r.uniform(8,16)+r.uniform(0,6))
            x=np.clip(x,.012,.988); wd=r.uniform(.8,1.45)*(1.25 if k<3 else 1.)*(W/256)*(1-.55*ss(.72,1,y/ln)); rows=np.nonzero(y<ln)[0]; X=x[rows]*W; j0=np.floor(X-3).astype(int); tone=b*(.86+.14*np.sin(y[rows]*r.uniform(5,15)+r.uniform(0,6)))*(.70+.42*ss(0,.35,y[rows]))*(1+.10*ss(.6,1,y[rows])); hue=np.array([1+r.normal(0,.035),1.,1-abs(r.normal(0,.10))])
            for d in range(7):
                j=j0+d; ok=(j>=0)&(j<W); e=np.exp(-((j+.5-X)/wd[rows])**2); m=ok&(e>.12); rr=rows[m]; jj=j[m]; ee=e[m]; cov=np.clip(ee*1.7,0,1); lit=(tone[m]*(.62+.45*ee))[:,None]*base*hue; c[rr,jj]=c[rr,jj]*(1-cov[:,None])+lit*cov[:,None]; a[rr,jj]=1-(1-a[rr,jj])*(1-cov); z[rr,jj]=np.maximum(z[rr,jj]*(1-cov),0)+cov*(dep*.7+.3*ee)
        C[:,q:q+W]=c; A[:,q:q+W]=a; Z[:,q:q+W]=z
    ix=nd.distance_transform_edt(A<.35,return_distances=False,return_indices=True); C=C[ix[0],ix[1]]; lu=(C*np.array([.30,.55,.15])).sum(2); m=A>.4; C=C*.86+lu[...,None]*np.array([1.05,.98,.90])*.14; lu=(C*np.array([.30,.55,.15])).sum(2); C*=.0680/lu[m].mean(); C*=np.array([.90,.78,.58]); return C,A,Z  # a warmer brown, like the first dye of the page of looks
def srgb(c): c=np.clip(c,0,1); return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def lin(c): c=np.asarray(c,float); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def objN(name,P,F,U,N,mat):  # mesh with given normals
    me=bpy.data.meshes.new(name); me.from_pydata([(a[0],-a[2],a[1]) for a in P],[],F); l=me.uv_layers.new(name='uv'); l.data.foreach_set('uv',np.concatenate(U).astype(np.float32).ravel()); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update(); me.normals_split_custom_set_from_vertices([(n[0],-n[2],n[1]) for n in N]); return o
