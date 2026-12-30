# what is seen of her body (face, neck, arms, hands, shins), eyes and lashes, elbow pads, socks, collar, hems and boots
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_parca import *
from scipy.spatial import cKDTree
HAIRV=.935; LASH=(4,964,252,1020)
def clean(p,e=2e-10):
    ok=[]
    for f in p.F: q=p.P[f]; a=sum(np.linalg.norm(np.cross(q[k]-q[0],q[k+1]-q[0])) for k in range(1,len(f)-1)); ok.append(a>e)
    return p.keep(ok)
def open_(p,d,keep):  # tube -> one open sheet: cut along d=0 where keep says no
    e=1e-7; a=clean(clip(p,d(p.P)+e)); c=clean(clip(p,-d(p.P)-e)); n=len(a.P); P=np.r_[a.P,c.P]; m=np.arange(len(P)); on=np.nonzero((np.abs(d(a.P))<4e-6)&keep(a.P))[0]; t=cKDTree(a.P[on]); D,I=t.query(c.P)
    for i in np.nonzero(D<4e-6)[0]: m[n+i]=on[I[i]]
    q=p.copy(); q.P=P; q.W=np.r_[a.W,c.W]; q.F=[[int(m[i]) for i in f] for f in a.F+[[i+n for i in f] for f in c.F]]; q.U=a.U+c.U; return q.tidy()
def chart(p,rect,up=None,it=14,name='',rg=0,caps=None):  # flat pattern; the place in the skin picture stays in O
    p=split(p)[0]; p.O=[u[:,-2:].copy() for u in p.U]; T=tris(p.F); flat(p,rect,up,it,caps(p) if caps else ()); q=np.concatenate(p.U); V=np.zeros((len(p.P),2)); [V.__setitem__(f,u) for f,u in zip(p.F,p.U)]; t=V[T]; A=(t[:,1,0]-t[:,0,0])*(t[:,2,1]-t[:,0,1])-(t[:,2,0]-t[:,0,0])*(t[:,1,1]-t[:,0,1]); p.L=0; p.rg=rg; p.name=name; print(f'  {name}: {len(p.F)} faces, {p.k:.0f} units/m, flipped {np.sum(A*np.sign(A.sum())<0)} of {len(A)}'); return p
def nowt(s,W,*q): W=W.copy(); W[:,[i for i,x in enumerate(s.names) if x.startswith(q)]]=0; return W/np.maximum(W.sum(1,keepdims=True),1e-9)
def skins(s,b):
    n=s.names; b=b.copy(); b.U=[np.c_[u,u] for u in b.U]; P=b.P; hw=limb(s,b.W,'head','neck'); fing=limb(s,b.W,'hand','index','middle','ring','pinky','thumb'); out=[]; C=np.array([P[f].mean(0) for f in b.F]); u=np.array([q[:,:2].mean(0) for q in b.U])
    mouth=(u[:,0]>.755)&(u[:,0]<.93)&(u[:,1]<.138); sock=(u[:,0]<.153)&(u[:,1]>.545)&(u[:,1]<.635); hand=(u[:,1]<.18)&(u[:,0]>.35)&(u[:,0]<.765)&(C[:,1]<1.4)&(C[:,1]>.9)
    e0=s.moved('ears/l-ear-scale-incr')|s.moved('ears/r-ear-scale-incr'); ear=cKDTree(s.P[e0]).query(P)[0]<1e-7; ear&=np.abs(P[:,0])>.0725; er=np.array([ear[f].any() for f in b.F]); ca=np.abs(np.degrees(np.arctan2(C[:,0],C[:,2]+.030)))
    hd=(C[:,1]>1.50)&np.array([hw[f].mean()>.02 for f in b.F])&~mouth&~sock&~er; under=1.5965-.020*ss(.0,.05,C[:,2]); fc=hd&(ca<82)&(C[:,1]>under)&(C[:,1]<1.800)&(C[:,2]>-.022); f=split(b.copy().keep(fc))[0]; balls=[q for q in split(s.fit('eyes','low-poly'))]; ok=visible(f,Surf(f,*balls),rays=40,far=.25); lo_=[f.P[g][:,1].mean() for g in f.F]; ok=closing(f,[o or not(1.60<y_<1.645) for o,y_ in zip(ok,lo_)],3); f=split(f.keep(ok))[0]
    for sg in(1,-1):  # the inside of the lids: three rings of faces lying on the ball
        for _ in range(3):
            l=[l for l in loops(f.F) if len(l)>12 and .01<f.P[l][:,0].mean()*sg<.055 and np.ptp(f.P[l][:,0])<.05 and f.P[l][:,1].mean()>1.66][0]; st=set(l); f=f.keep([not(st&set(g)) for g in f.F])
    def holes(p): return [l[:-1] for l in loops(p.F) if len(l)>9 and np.ptp(p.P[l][:,0])<.075 and np.abs(p.P[l][:,0]).mean()<.05 and p.P[l][:,2].min()>.02]
    print('  openings',[(len(l),f.P[l].mean(0).round(3),np.ptp(f.P[l],axis=0).round(4)) for l in holes(f)]); f=chart(f,FACE,name='yüz',rg=FACER,caps=holes); out.append(f)
    # the ears are under the cups: closed with a plain patch
    sc=b.copy().keep(hd&~fc&(C[:,1]>1.632)); 
    for sg in(1,-1):
        L=[l for l in loops(b.copy().keep(hd).F) ]; q=b.copy().keep(hd); g=[l for l in loops(q.F) if len(l)>12 and np.mean(q.P[l][:,0])*sg>.05 and q.P[l][:,1].min()>1.58][:1]
        if g: l=g[0][:-1] if g[0][0]==g[0][-1] else g[0]; k=len(sc.P); m=q.P[l].mean(0); sc.P=np.r_[sc.P,q.P[l],m[None]]; sc.W=np.r_[sc.W,q.W[l],q.W[l].mean(0)[None]]; j=len(l); sc.F+=[[k+(i+1)%j,k+i,k+j] for i in range(j)]; sc.U+=[np.tile([.80,.40,.80,.40],(3,1)) for _ in range(j)]
    x0,y0,x1,y1=SCALP; U=[]
    for f in sc.F: q=sc.P[f]; a=np.arctan2(q[:,0],q[:,2]+.03); a=np.where((a<-2.2)&(np.mean(a)>0),a+2*np.pi,np.where((a>2.2)&(np.mean(a)<0),a-2*np.pi,a)); U.append(np.stack([(x0+4+(x1-x0-8)*np.clip((a+3.6)/7.2,0,1))/1024,1-(y1-4-(y1-y0-8)*np.clip((q[:,1]-1.62)/.21,0,1))/1024],1))
    sc.O=[u_[:,-2:] for u_ in sc.U]; sc.U=U; sc.L=0; sc.rg=FACER; sc.name='saç dibi'; out.append(sc)
    nk=b.copy().keep(hd&~fc&(C[:,1]<=1.632)); nk=clip(nk,nk.P[:,1]-1.523); nk=open_(nk,lambda P: P[:,0],lambda P: P[:,2]>-.05); nk=chart(nk,NECK,name='boyun',rg=FACER); nk.W=nowt(s,nk.W,'clavicle','upperarm'); out.append(nk)
    # arm (left; the right one is its mirror): from under the armhole to the wrist
    a,_=topcut(P); a=np.where(np.abs(P[:,0])>.19,-1.,a); aw=limb(s,b.W,'upperarm','lowerarm','hand','index','middle','ring','pinky','thumb'); yb=lambda x: ip(x,(.10,1.475),(.163,1.470),(.408,1.340),(.640,1.228),(.70,1.20)); zb=lambda x: ip(x,(.10,-.060),(.163,-.064),(.408,-.080),(.640,-.038),(.70,-.03)); ok=np.array([(a[f]<np.where(P[f][:,1]<1.43,.066,.046)).all() and P[f][:,0].min()>.05 and P[f][:,1].min()>1.0 for f in b.F])&~hand&(C[:,1]>1.05)&(C[:,1]<1.535); q=split(b.copy().keep(ok))[0]; q=open_(q,lambda P: P[:,2]-zb(P[:,0]),lambda P: P[:,1]>yb(P[:,0])); ar=chart(q,ARM,up=lambda P: P[:,0]*.0+P[:,2],name='kol',rg=ARMS); out+=[ar]
    h=b.copy().keep(hand&(C[:,0]>0)); O=np.concatenate([w[:,:2] for w in h.U]); lo,hi=O.min(0),O.max(0); x0,y0,x1,y1=HAND; k=min((x1-x0-4)/(hi[0]-lo[0]),(y1-y0-4)/(hi[1]-lo[1])); m=(lo+hi)/2; h.O=[w[:,:2].copy() for w in h.U]; h.U=[np.stack([((x0+x1)/2+(w[:,0]-m[0])*k)/1024,1-((y0+y1)/2-(w[:,1]-m[1])*k)/1024],1) for w in h.U]; h.L=0; h.rg=HANDS; h.name='el'; out.append(h); print('  el:',len(h.F),'faces',round(k),'units per picture')
    ax=lambda y: np.array([.106,0,-.038])+(np.array([.125,0,-.042])-np.array([.106,0,-.038]))*np.clip((.503-np.asarray(y))/.413,0,1)[...,None]; q=b.copy().keep(np.array([(P[f][:,1]<.44).all() and (P[f][:,1]>.15).all() and P[f][:,0].min()>0 for f in b.F])); q=clip(q,q.P[:,1]-.222); q=clip(q,.410-q.P[:,1]); q=open_(q,lambda P: P[:,0]-ax(P[:,1])[:,0],lambda P: P[:,2]>-.04); sh=chart(q,SHIN,name='baldır',rg=LEGS); out.append(sh)
    for p in out:
        if not hasattr(p,'O'): print('no O',p.name)
    mir=[]
    for p in out:
        if p.name in('kol','el','baldır'): m=mirror(p,n); m.O=[o[::-1] for o in p.O]; mir.append(m)
    return out+mir
def eyes(s):
    out=[]; x0,y0,x1,y1=EYE; n,m=18,7
    for sg in(1,-1):
        q=[p for p in split(s.fit('eyes','low-poly')) if p.P[:,0].mean()*sg>0][0]; c=(q.P.min(0)+q.P.max(0))/2; r=(q.P.max(0)-q.P.min(0))/2; print('  eye half sizes',r.round(5)); P=[[0,0,1.]]; U=[(.5,.5)]; F=[]
        for j in range(1,m+1):
            a=np.radians(82)*(j/m)**.92
            for i in range(n): t=2*np.pi*i/n; P.append([np.sin(a)*np.cos(t),np.sin(a)*np.sin(t),np.cos(a)]); U.append((.5+.5*a/np.radians(84)*np.cos(t),.5+.5*a/np.radians(84)*np.sin(t)))
        for i in range(n): F.append([0,1+i,1+(i+1)%n])
        for j in range(m-1):
            for i in range(n): a=1+j*n; F.append([a+i,a+n+i,a+n+(i+1)%n,a+(i+1)%n])
        P=np.array(P); d=np.hypot(P[:,0],P[:,1]); P=P*(1+.045*np.exp(-(d/.42)**4))[:,None]; g_=np.radians(2.6); P=np.stack([P[:,0],P[:,1]*np.cos(g_)+P[:,2]*np.sin(g_),P[:,2]*np.cos(g_)-P[:,1]*np.sin(g_)],1); P=c+P*r*.985; U=np.array(U); U=np.stack([(x0+(x1-x0)*U[:,0])/1024,1-(y1-(y1-y0)*U[:,1])/1024],1); out.append(part((P,F,[U[f] for f in F]),wt(s,head=1),0,FACER,'göz')); out[-1].c=c; out[-1].r=r
    q=s.fit('eyelashes','eyelashes01'); q=q.copy().keep(upper(q)); u=np.concatenate(q.U); x0,y0,x1,y1=LASH; q.U=[np.stack([(x0+(x1-x0)*w[:,0])/1024,1-(y1-(y1-y0)*w[:,1])/1024],1) for w in q.U]; q.L=2; q.rg=FACER; q.name='kirpik'; q.W=np.repeat(wt(s,head=1)[None],len(q.P),0); print('  lashes',q.nt(),'triangles, picture',u.min(0).round(3),u.max(0).round(3)); return out+[q]
def upper(q):  # the lashes of the upper lids only: those below look like a doll's
    r=[False]*len(q.F)
    for sg in(1,-1):
        k=[i for i,f in enumerate(q.F) if q.P[f][:,0].mean()*sg>0]; y=np.array([q.P[q.F[i]][:,1].mean() for i in k]); m=(q.P[np.concatenate([q.F[i] for i in k])][:,1]); mid=(m.min()+m.max())/2
        for i,b in zip(k,y>mid-.0012): r[i]=bool(b)
    print('  lashes kept',sum(r),'of',len(r)); return r
def tubeax(src,cen,tan,offs,n,rect,ref,far=.2,rep=1,sm=1):  # rings square to an axis; ref: where the seam lies
    R=[]
    for c,t,o in zip(cen,tan,offs):
        t=nrm(np.asarray(t,float)); x=nrm(np.asarray(ref,float)-t*(np.asarray(ref,float)@t)); y=np.cross(t,x); g=[]
        for i in range(n): a=2*np.pi*i/n; d=x*np.cos(a)+y*np.sin(a); h=src.cast(c,d,far); g.append(np.asarray(c)+d*(np.linalg.norm(h-c)+o) if h is not None else np.full(3,np.nan))
        g=np.array(g); bad=np.isnan(g[:,0]); 
        if bad.any(): gi=np.nonzero(~bad)[0]; r=np.linalg.norm(g[gi]-c,axis=1); [g.__setitem__(i,np.asarray(c)+(x*np.cos(2*np.pi*i/n)+y*np.sin(2*np.pi*i/n))*np.interp(i,gi,r,period=n)) for i in np.nonzero(bad)[0]]
        R.append(np.r_[loopsm(g,sm),loopsm(g,sm)[:1]])
    m=len(R)-1; G=grid(n,m,lambda u,v: R[int(round(v*m))][int(round(u*n))],rect,(rep,1)); cen=np.asarray(cen,float); return outward(*G,lambda q: cen[np.argmin(((cen-q)**2).sum(1))])
def bits(s,b,H,cl):  # elbow pads, socks, collar, hems
    out=[]; body=H['body']; n=s.names; Wb=b.W; A=np.array(JT['upperarm']); E=np.array(JT['lowerarm']); HN=np.array(JT['hand']); a1=nrm(E-A); a2=nrm(HN-E); l=np.array([-.069,-.0705,-.066,-.058,-.040,-.020,0,.020,.040,.058,.064,.0665,.064]); of=np.array([0,.0030,.0052,.0050,.0050,.0062,.0070,.0062,.0050,.0050,.0050,.0028,-.0005]); cen=[E+(a1 if x<0 else a2)*x for x in l]; tan=[a1*(1-ss(-.03,.03,x))+a2*ss(-.03,.03,x) for x in l]; G=tubeax(body,cen,tan,of,18,ELB,(0,-1,.0)); q=part(G,np.zeros(len(n)),0,ARMS,'dirseklik'); q.P=lift(q.P,body,np.where(np.arange(len(q.P))<19,.0004,np.where(np.arange(len(q.P))>=19*12,-.001,.0030))); q.W=carry(body,Wb,q.P); out+=[q,mirror(q,n)]
    ax=lambda y: np.array([.106,0,-.038])+(np.array([.125,0,-.042])-np.array([.106,0,-.038]))*np.clip((.503-y)/.413,0,1); y=[.150,.170,.190,.206,.220,.229,.2355,.2365,.232]; q=H['tubep'](body,ax,y,[.002,.0030,.0036,.0040,.0042,.0046,.0048,.0032,.0002],20,SOCK,FEET,'çorap',W=lambda P: carry(body,Wb,P),rep=2); q.P=lift(q.P,body,np.where(q.P[:,1]>.2355,.0022,.0034),q.P[:,1]>.2325); q.P=lift(q.P,body,.0034,q.P[:,1]<=.2325); out+=[q,mirror(q,n)]
    # polo neck: a band folded over
    t=nrm(np.array([0,1,.17])); c0=np.array([0,1.532,-.060]); d=nrm(np.array([0,1,.14])); h=[.004,.010,.020,.030,.040,.0465,.049,.0475,.040]; o=[.0052,.0074,.0076,.0074,.0070,.0062,.0044,.0024,.0010]; G=tubeax(body,[c0+d*x for x in h],[t]*len(h),o,26,COLLAR,(0,0,-1),sm=2); q=part(G,np.zeros(len(n)),1,TORSO,'balıkçı yaka'); q.P=lift(q.P,H['tp'],.0024,np.arange(len(q.P))<27*7); q.W=nowt(s,carry(body,Wb,q.P),'clavicle','upperarm'); out.append(q)
    q=weld(Part(np.r_[cl[4].P,cl[5].P],cl[4].F+[[i+len(cl[4].P) for i in f] for f in cl[5].F],cl[4].U+cl[5].U,np.r_[cl[4].W,cl[5].W]),1e-5); N=vnorm(q.P,q.F)
    for g in loops(q.F):
        p=q.P[g[:-1]]
        if len(g)>24 and abs(p[:,0].mean())>.08: k=resample(p,40,True); i=cKDTree(q.P).query(k)[1]; m=N[i]; m=loopsm(m,3); r=ribbon(k,m,.0125,.0022,HEM,4,True); z=part(r,np.zeros(len(n)),1,TORSO,'kol oyuğu'); z.W=carry(H['al'],np.concatenate([w.W for w in cl]),z.P); out.append(z)
    return out
# ---- boots: own shape, sections turn from the toe round the heel to the rim
TB=np.array([(.1870,.031,.1870,.023,.008,.006,.5),(.181,.044,.178,.0185,.024,.019,.4),(.166,.0535,.158,.0175,.035,.032,.35),(.142,.0605,.132,.0175,.0415,.042,.32),(.116,.067,.104,.0175,.0425,.0465,.30),(.092,.076,.074,.0175,.038,.0445,.30),(.070,.089,.042,.0175,.0345,.040,.30),(.053,.105,.008,.0175,.0335,.0375,.32),(.042,.123,-.026,.0185,.0335,.0375,.38),(.036,.141,-.049,.030,.0335,.0375,.45),(.033,.156,-.0565,.062,.0335,.038,.5),(.032,.169,-.0535,.100,.034,.039,.5),(.032,.180,-.0525,.140,.035,.0405,.5),(.0335,.189,-.0555,.170,.036,.042,.5),(.0345,.196,-.0590,.190,.0365,.043,.5)])
def boot(s,nv=25,nu=22):
    n=s.names; o=np.array([.125,0,-.042]); c,q=np.cos(.10),np.sin(.10); X=np.array([c,0,-q]); Z=np.array([q,0,c]); to=lambda p: o+np.outer(p[:,0],X)+np.outer(p[:,1],[0,1,0])+np.outer(p[:,2],Z); K=np.array([spl(TB,t) for t in np.linspace(0,1,200)]); m=(K[:,:2]+K[:,2:4])/2; l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(K[:,:2],axis=0),axis=1)+np.linalg.norm(np.diff(K[:,2:4],axis=0),axis=1))]; l/=l[-1]; tt=np.linspace(0,1,nv); K=np.stack([np.interp(tt,l,K[:,j]) for j in range(7)],1); R=[]
    th=2*np.pi*(np.arange(nu+1)/nu)-np.pi/2
    for k,(tz,ty,bz,by_,xi,xo,tw) in enumerate(K):
        fr=1-ss(.30,.62,tt[k]); co,si=np.cos(th),np.sin(th); e=np.where(si<0,2.3+1.9*fr,2.3); x=np.sign(co)*np.abs(co)**(2/e); d=np.sign(si)*np.abs(si)**(2/e); t=((d+1)/2)**(np.log(tw)/np.log(.5)); w=np.where(x>0,xo,xi); R.append(np.stack([x*w,by_+(ty-by_)*t,bz+(tz-bz)*t],1))
    cr=R[-1].mean(0); inn=lambda r,a,dy: (r-cr)*[1-a/.040,1,1-a/.046]+cr+[0,dy,0]; R+=[inn(R[-1],.0018,.0022),inn(R[-1],.0042,.0012),inn(R[-1],.0060,-.014)]; m=len(R)-1; L=np.r_[0,np.cumsum([np.linalg.norm(R[i+1]-R[i],axis=1).mean() for i in range(m)])]; L/=L[-1]; x0,y0,x1,y1=BOOT; G=grid(nu,m,lambda u,v: to(R[int(round(v*m))])[int(round(u*nu))],BOOT); P,F,U=G; vv=lambda a: np.interp(a,np.arange(m+1)/m,L); U=[np.stack([u[:,0],1-(y0+(y1-y0)*vv(((1-u[:,1])*1024-y0)/(y1-y0)))/1024],1) for u in U]
    k=len(P); P=np.r_[P,to(R[0].mean(0)[None]+[0,0,.0015])]; F+=[[i,i+1,k] for i in range(nu)]; U+=[np.array([((x0+(x1-x0)*i/nu)/1024,1-y0/1024),((x0+(x1-x0)*(i+1)/nu)/1024,1-y0/1024),((x0+(x1-x0)*(i+.5)/nu)/1024,1-y0/1024)]) for i in range(nu)]
    ax=to(np.stack([K[:,4]*0,(K[:,1]+K[:,3])/2,(K[:,0]+K[:,2])/2],1)); G=outward(P,F,U,lambda q_: ax[np.argmin(((ax-q_)**2).sum(1))]); up=part(G,np.zeros(len(n)),1,FEET,'bot'); sf=Surf(up)
    def W(P):  # sole and toe bend at the ball, the shaft at the ankle
        z=(P-o)@Z; y=P[:,1]; b=ss(.092,.132,z-.25*np.clip(y-.03,0,1)); a=ss(.095,.170,y+.25*np.clip(-z,-.1,.1)); w=np.zeros((len(P),len(n))); w[:,n.index('calf_l')]=a; w[:,n.index('ball_l')]=(1-a)*b; w[:,n.index('foot_l')]=(1-a)*(1-b); return w
    up.W=W(up.P); out=[up]
    # sole
    from scipy.spatial import ConvexHull
    lo=np.concatenate(R); lo=lo[lo[:,1]<.040][:,[0,2]]; H=lo[ConvexHull(lo).vertices]; H=resample(np.c_[H,H[:,0]*0],36,True)[:,:2]; H=loopsm(np.c_[H,H[:,0]*0],2)[:,:2]; mid=H.mean(0); T=np.roll(H,-1,0)-np.roll(H,1,0); N=np.stack([T[:,1],-T[:,0]],1); N/=np.linalg.norm(N,axis=1,keepdims=True); N=np.where(((H-mid)*N).sum(1,keepdims=True)<0,-N,N); H=H+N*(.0032*ss(.135,.175,H[:,1]))[:,None]-N*(.0065*np.exp(-((H[:,1]-.040)/.030)**2)*(H[:,0]<0))[:,None]; z=H[:,1]; arch=.0065*np.exp(-((z-.018)/.017)**4); spring=.0075*ss(.125,.190,z); S_=[]
    for of,y,f in((.0008,.0310,.0),(.0040,.0270,.3),(.0048,.0150,.6),(.0040,.0022,1.),(.0005,0.,1.)): p=H+N*of; S_.append(np.stack([p[:,0],y+spring*(.6+.4*f)+arch*f*(y<.01),p[:,1]],1))
    S_=[to(np.r_[p,p[:1]]) for p in S_]; G=grid(36,4,lambda u,v: S_[int(round(v*4))][int(round(u*36))],SOLE); P,F,U=G; k=len(P); base=S_[-1][:-1]; mz=((base-o)@Z); cen=base.copy(); cen=o+np.outer(mz,Z)+np.outer(base[:,1],[0,1,0])+np.outer(np.full(len(base),.001),X)
    j0=4*37; P=np.r_[P,cen]; x0,y0,x1,y1=RUBBER; pu=lambda q_: np.stack([(x0+4+(x1-x0-8)*np.clip((((q_-o)@X)+.05)/.1,0,1))/1024,1-(y0+4+(y1-y0-8)*np.clip((((q_-o)@Z)+.06)/.26,0,1))/1024],1)
    for i in range(36): f=[j0+i,j0+i+1,k+(i+1)%36,k+i]; F.append(f); U.append(pu(P[f]))
    P,F,U=outward(P,F,U,to(np.array([[0,.014,.06]]))[0]); so=part((P,F,U),np.zeros(len(n)),1,FEET,'taban'); so.W=W(so.P); so=clean(so); out.append(so)
    # strap with buckle, zip cover, padded rim, pull loop
    c0=to(np.array([[0,.0,-.006]]))[0]; y=lambda a: .1180+.0085*np.cos(np.radians(a)); p=loopsm(ringp(sf,y,.0022,0,360,29,c0[0],c0[2],.2)[:-1],1); q_=part(ribbon(p,outn(p.copy(),c0),.0215,.0032,STRAPL,2,True),np.zeros(len(n)),1,FEET,'bot kayışı'); out.append(q_); f=ringp(sf,y,.0062,52,52,1,c0[0],c0[2],.2)[0]; dr=nrm((f-c0)*[1,0,1]); rr=np.stack([np.cross([0,1,0],dr),[0,1,0],dr],1); out.append(part(rbox(f,rr,(.020,.0265,.0055),.0018,dict(front=STEEL,side=STEEL,top=STEEL),1,skip=('back',)),np.zeros(len(n)),1,FEET,'bot tokası'))
    pr=np.stack([np.full(20,.002),np.interp(np.linspace(.30,.985,20),tt,K[:,1]),np.interp(np.linspace(.30,.985,20),tt,K[:,0])],1); pr=resample(to(pr),14); t=nrm(np.gradient(pr,axis=0)); N=nrm(np.cross(X[None],t)); N=np.where((N@Z)[:,None]<0,-N,N); out.append(part(ribbon(pr+N*.0008,N,.024,.0026,STRAPL,2),np.zeros(len(n)),1,FEET,'fermuar kapağı'))
    p=to(inn(R[nv-1],-.0004,-.0080)[:-1]); p=loopsm(p,1); out.append(part(ribbon(p,outn(p.copy(),to(cen_:=np.array([[0,.0,-.012]]))[0]),.0150,.0028,STRAPL,2,True),np.zeros(len(n)),1,FEET,'bilek bandı'))
    lp=to(np.array([(0,.172,-.0585),(0,.188,-.0640),(0,.207,-.0655),(0,.2085,-.0600),(0,.198,-.0535)])); lp=curve(lp,9); t=nrm(np.gradient(lp,axis=0)); N=nrm(np.cross(t,X[None])); out.append(part(ribbon(lp,N,.0135,.0024,WEB,1),np.zeros(len(n)),1,FEET,'çekme halkası'))
    for p in out[2:]: p.W=W(p.P)
    return out+[mirror(p,n) for p in out]
def look(parts,name,views,w=480,h=640,samples=12,cols=None,skin=None):
    C=dict(yastik=(.03,.03,.035),fincan=(.08,.17,.42),tel=(.4,.4,.4),vida=(.4,.4,.4),mandal=(.03,.03,.04),toka=(.4,.4,.4),taban=(.05,.045,.04),göz=(.7,.7,.7),kirpik=(.02,.015,.01),çorap=(.45,.45,.44),dirseklik=(.09,.10,.06),bot=(.13,.075,.04)); C.update({'göğüs kayışı':(.22,.15,.05),'saç dibi':(.12,.08,.05),'dizlik':(.25,.25,.26),'diz örgüsü':(.05,.06,.045)}); C.update(cols or {})
    for p in parts:
        k=p.name.rstrip('0123456789'); c=C.get(k)
        if c is None:
            r=np.random.default_rng(sum(map(ord,k))%99); c={LEGS:(.13,.14,.08),TORSO:(.5,.5,.45),BAGS:(.17,.17,.07),FEET:(.14,.08,.045),HAIR:(.05,.07,.13)}.get(p.rg,(.55,.36,.28)); c=(.55,.36,.28) if k in('kol','el','baldır','yüz','boyun') else tuple(np.array(c)*r.uniform(.75,1.25))
        m=bpy.data.materials.new(k); m.use_nodes=True; q=m.node_tree.nodes['Principled BSDF']; q.inputs['Base Color'].default_value=(*c,1); q.inputs['Roughness'].default_value=.6; o=bl(p,m); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50))
    show(name,None,views,w,h,samples)
def merge(a,b): n=len(a.P); q=a.copy(P=np.r_[a.P,b.P],W=np.r_[a.W,b.W],F=a.F+[[i+n for i in f] for f in b.F],U=a.U+b.U); [setattr(q,k,getattr(a,k)) for k in('rg','k') if hasattr(a,k)]; return q
def everything():
    import time; t=time.time(); s=kadin(); b=weld(s.skinpart()); sf=Surf(b); cl=panels(s,b,sf); print('panels',round(time.time()-t,1),[(p.name,len(p.F),round(p.k)) for p in cl]); g,H=gear(s,b,cl); hs=headset(s); sk=skins(s,b); ey=eyes(s); bt=bits(s,b,H,cl); bo=boot(s); y=lambda p: p.P[:,1]; cl[0],cl[1]=[merge(clip(c,.428-y(c)),clip(c,y(c)-.547)) for c in cl[:2]]; G=dict(kumaş=cl,takım=g,kulaklık=hs,deri=sk,göz=ey,küçük=bt,bot=bo); print('all',round(time.time()-t,1),{k:sum(p.nt() for p in v) for k,v in G.items()}); return s,G
if __name__=='__main__':
    s,G=everything(); pickle.dump({k:v for k,v in G.items()},open(YK+'out/parca.pkl','wb'))
    if 'v' in sys.argv:
        for k,v in G.items():
            for p in v: print(f'  {k:9s} {p.name:16s} {p.nt():5d}',p.P.min(0).round(3),p.P.max(0).round(3))
