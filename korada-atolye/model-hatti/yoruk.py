# Yoruk takimi: felt cloak with kilim borders, saddle bag, headscarf with goggles, wool wraps
from wparts import *
from krater import Mix, disc, orient
from cape import NU,NV,OPEN,faces
from scipy import ndimage as nd
FELT,NOM=6,7
SC=(0,0,.5,.5); WR=(.5,0,1,.25); BAG=(0,.5,.375,.875); STP=(.5,.25,1,.3125); LEA=(.5,.3125,.75,.5); BR=(.75,.3125,1,.5); LENS=(.375,.5,.5,.625); TAS=(.375,.625,.5,.875); FLC=(.5,.5,1,1); DRK=(0,.875,.5,1)
rs=lambda i: np.random.default_rng(i)
def sst(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def ripple(a,b,seed,n=7,fa=(1,5),fb=(1.5,5)):  # smooth folds, periodic in a (radians)
    r=rs(seed); h=np.zeros(np.broadcast(a,b).shape)
    for i in range(n): k=r.integers(fa[0],fa[1]+1); w=r.uniform(*fb); p=r.uniform(0,6.28); h+=(1-np.abs(np.sin(.5*(k*a+w*b*3.1+1.1*np.sin(a*r.integers(1,3)+p)+p))))**1.6*r.uniform(.6,1)
    return h/n
def skinof(): ok=((RG&(HAIR|BAGS))==0)[T0].all(1); return Surf(np.concatenate([P0,PM]),np.concatenate([T0[ok],TM+len(P0)]))  # with the closed body: under the hair she has no scalp of her own
def head():
    K=Mix(); S0=skinof(); C=np.array([0,1.700,-.012]); f0=nrm(np.array([0,-.16,1.])); e1=np.array([1.,0,0]); e2=np.cross(f0,e1); e2=e2 if e2[1]>0 else -e2; nt,nf=96,44; th=np.linspace(0,2*np.pi,nt+1); lim=np.radians(170.); A=np.zeros((nf+1,nt+1,3)); Rr=np.zeros((nf+1,nt+1)); D=np.zeros((nf+1,nt+1,3)); PH=np.zeros((nf+1,nt+1))
    p0=np.radians(1/np.sqrt((np.cos(th)/50)**2+(np.sin(th)/np.where(np.sin(th)>0,37,60))**2))
    for j in range(nf+1):
        ph=p0+(np.pi-p0)*(j/nf)**1.1; PH[j]=ph; D[j]=np.cos(ph)[:,None]*f0+np.sin(ph)[:,None]*(np.cos(th)[:,None]*e1+np.sin(th)[:,None]*e2)
        for i in range(nt+1): h,_=S0.cast(C,D[j,i],.5); r=np.linalg.norm(h-C) if h is not None else .11; dy=-D[j,i,1]; sa=np.sqrt(max(1e-6,1-dy*dy)); cap=.070/sa if dy>.35 else 9; Rr[j,i]=min(r,cap,.205)
    Rr=nd.gaussian_filter(Rr[:,:-1],(1.6,2.2),mode=('nearest','wrap')); Rr=np.concatenate([Rr,Rr[:,:1]],1); back=sst(np.radians(62),np.radians(125),PH)*sst(-.55,.0,D[...,1]); up=sst(.2,.8,D[...,1]); T_=np.tile(th,(nf+1,1)); fo=ripple(T_,PH,5,9,(2,9),(.6,2.4)); Rr=Rr+.0085+.020*back+.012*up+(fo-.3)*.020*sst(0,.18,PH-p0); 
    Rr[0]-=.004; A=C+D*Rr[...,None]; P=A.reshape(-1,3); F=[[j*(nt+1)+i,(j+1)*(nt+1)+i,(j+1)*(nt+1)+i+1,j*(nt+1)+i+1] for j in range(nf) for i in range(nt)]; U=np.stack([SC[0]+.012+.476*(T_/(2*np.pi)*1.),1-(SC[1]+.012+.476*np.clip(PH/np.pi,0,1))],-1).reshape(-1,2); w=np.zeros((len(P),NB)); y=P[:,1]; k=sst(1.575,1.635,y); w[:,bi('head')]=k; w[:,bi('neck_01')]=1-k; K.add(P,F,U,NOM,w,flip=orient(P,F,C))
    # rolled edge around the face
    e=np.concatenate([A[0,:-1],A[0,:1]])+D[0]*.001; p,f,u=tube(e,.0062,7,(SC[0],SC[1],SC[0]+.03,SC[1]+.48)); K.add(p,f,u,NOM,np.repeat(np.where(e[:,1:2]>1.60,1,0)*bw(head=1)[None]+np.where(e[:,1:2]>1.60,0,1)*bw(neck_01=.6,head=.4)[None],8,0))
    S1=Surf(P,F)
    # twisted band around the crown
    az=np.linspace(0,2*np.pi,97); el=np.radians(43+8*np.cos(az)); dr=np.stack([np.sin(az)*np.cos(el),np.sin(el),np.cos(az)*np.cos(el)],1); h=[S1.cast(C,q,.5) for q in dr]; c=np.array([a for a,_ in h]); n=np.array([b for _,b in h]); c=nd.gaussian_filter1d(c[:-1],2,axis=0,mode='wrap'); c=np.concatenate([c,c[:1]]); c=c+n*.008; t=nrm(np.gradient(c,axis=0)); t[0]=t[-1]=nrm(c[1]-c[-2]); sd=nrm(np.cross(t,n)); seg=12; P2=[];U2=[]
    for i in range(97):
        for q in range(seg+1): a=2*np.pi*q/seg; r=.0165*(1+.17*np.cos(3*a+az[i]*16)+.05*np.sin(az[i]*5)); P2.append(c[i]+n[i]*np.cos(a)*r*.86+sd[i]*np.sin(a)*r*1.12); U2.append((SC[0]+.02+.46*(i/96*3%1 if i<96 else .999),1-(SC[1]+.02+.13*q/seg+.0*i)))
    F2=[[i*(seg+1)+q,(i+1)*(seg+1)+q,(i+1)*(seg+1)+q+1,i*(seg+1)+q+1] for i in range(96) for q in range(seg)]; P2=np.array(P2); Uc=[]
    for i in range(96):
        for q in range(seg): b=(i%32)/32; Uc.append([(SC[0]+.02+.46*b,1-(.06+.10*q/seg)),(SC[0]+.02+.46*(b+1/32),1-(.06+.10*q/seg)),(SC[0]+.02+.46*(b+1/32),1-(.06+.10*(q+1)/seg)),(SC[0]+.02+.46*b,1-(.06+.10*(q+1)/seg))])
    a=F2[0]; fl=np.cross(P2[a[1]]-P2[a[0]],P2[a[2]]-P2[a[0]])@(P2[a].mean(0)-c[0])<0; K.add(P2,F2,np.array(Uc).reshape(-1,2),NOM,bw(head=1),flip=fl)
    # cloth over the nape
    ra,rb_=40,12; Pn=[];Un=[]; ys=np.linspace(1.655,1.490,rb_+1); az=np.radians(np.linspace(58,302,ra+1)); G=np.zeros((rb_+1,ra+1))
    for j,y in enumerate(ys):
        o=np.array([0,y,-.030-.0*j])
        for i,q in enumerate(az): h,_=S0.cast(o,(np.sin(q),0,np.cos(q)),.3); G[j,i]=min(np.linalg.norm(h-o),.115) if h is not None else .07
    G=nd.gaussian_filter(G,(1.2,2.),mode='nearest'); T2=np.tile(az,(rb_+1,1)); Y2=np.tile(ys[:,None],(1,ra+1)); G=G+.012+.010*sst(1.60,1.50,Y2)+ripple(T2,Y2*9,8,7,(3,9),(.4,1.2))*.012
    for j,y in enumerate(ys):
        for i,q in enumerate(az): Pn.append([np.sin(q)*G[j,i],y,-.030+np.cos(q)*G[j,i]]); Un.append((SC[0]+.02+.40*i/ra,1-(SC[1]+.10+.26*j/rb_)))
    Pn=np.array(Pn); Fn=[[j*(ra+1)+i,(j+1)*(ra+1)+i,(j+1)*(ra+1)+i+1,j*(ra+1)+i+1] for j in range(rb_) for i in range(ra)]; w=np.zeros((len(Pn),NB)); k=sst(1.50,1.63,Pn[:,1]); w[:,bi('head')]=k; w[:,bi('neck_01')]=1-k; K.add(Pn,Fn,Un,NOM,w,flip=orient(Pn,Fn,np.array([0,1.57,-.030])))
    # knot and two hanging ends
    k0=c[60]+n[60]*.012; K.add(*lathe([(.0005,-.022),(.016,-.018),(.022,-.004),(.021,.006),(.014,.018),(.0005,.022)],10,(.02,.30,.20,.45),k0,n[60]),NOM,bw(head=1))
    for q,(dx,ln,wd) in enumerate(((-.022,.27,.058),(.016,.22,.050))):
        rows=16; cols=8; P3=[];U3=[]
        for j in range(rows+1):
            v=j/rows; base=k0+n[60]*(.012+.035*np.sin(v*2.2))+sd[60]*0+np.array([dx*(.3+v),-ln*v,-.018*v]); wdt=wd*(.28+.72*sst(0,.45,v))
            for i in range(cols+1): s=i/cols-.5; P3.append(base+np.array([s*wdt*.86,0,s*wdt*.45])+n[60]*(.010*np.sin(s*13+q*2+v*3)*(.4+v))); U3.append((SC[0]+.03+.16*(i/cols)+.2*q,1-(SC[1]+.02+.46*v)))
        P3=np.array(P3); F3=[[j*(cols+1)+i,(j+1)*(cols+1)+i,(j+1)*(cols+1)+i+1,j*(cols+1)+i+1] for j in range(rows) for i in range(cols)]; vv=np.repeat(np.linspace(0,1,rows+1),cols+1)[:,None]; K.add(P3,F3,U3,NOM,(1-sst(.1,.9,vv))*bw(head=1)[None]+sst(.1,.9,vv)*bw(neck_01=.4,spine_03=.6)[None],flip=orient(P3,F3,C)); lo=P3[-(cols+1):]
        for i in range(cols+1): K.add(*tube([lo[i],lo[i]+[0,-.014,0],lo[i]+[.003*np.sin(i*3.),-.034,-.002]],[.0034,.0028,.0008],4,TAS),NOM,bw(neck_01=.3,spine_03=.7))
    # cowl around the neck
    m,b=112,40; N=np.array([0,1.508,-.030]); P4=[];U4=[]; pr=spline([(.060,.062),(.074,.072),(.098,.060),(.122,.028),(.140,-.012),(.150,-.050),(.146,-.080),(.128,-.092)],8); idx=np.linspace(0,len(pr)-1,b+1); pr=np.stack([np.interp(idx,np.arange(len(pr)),pr[:,q]) for q in(0,1)],1); ph_=nd.gaussian_filter1d(rs(9).normal(size=m),6,mode='wrap')*6
    for i in range(m+1):
        a=2*np.pi*i/m; fr=max(0,np.cos(a))**1.6; q=ph_[i%m]
        for j in range(b+1): v=j/b; r,y=pr[j]; tr=2.7*v+.30*np.sin(a+.8)+.16*np.sin(2*a+2.)+.10*q; roll=np.abs(np.sin(np.pi*tr))**.62*.0215-.010; fine=.0042*np.sin(a*9+v*17+2.2*np.sin(a*3)+q)*np.sin(np.pi*min(1,v+.12))+.0030*np.sin(v*47+3*np.sin(a*2)+q*2); en=np.sin(np.pi*np.clip(v*1.05+.03,0,1))**.6; r=r+roll*en+fine+.020*fr*v; X=r*(1.10-.10*fr); Z=r*(1.0+.26*fr); P4.append(N+[X*np.sin(a),y+(roll*.55+fine*.5)*en-fr*.070*v**1.3+.012*max(0,-np.cos(a)),Z*np.cos(a)]); U4.append((SC[0]+.01+.48*abs(((i/m*2)%2)-1),1-(SC[1]+.01+.48*v)))
    F4=[[i*(b+1)+j,(i+1)*(b+1)+j,(i+1)*(b+1)+j+1,i*(b+1)+j+1] for i in range(m) for j in range(b)]; P4=np.array(P4); vv=np.tile(np.linspace(0,1,b+1),m+1); w=np.zeros((len(P4),NB)); k=sst(.0,.45,vv); w[:,bi('neck_01')]=1-k*.85; w[:,bi('spine_03')]=k*.85; K.add(P4,F4,U4,NOM,w,flip=orient(P4[:],[f for f in F4],N+np.array([0,-.02,0])))
    # goggles pushed up on the band
    S2=Surf(np.concatenate([P,P2]),F+[[i+len(P) for i in f] for f in F2]); 
    for sx in(-1,1):
        di=nrm(np.array([sx*.36,.60,1.])); h,nn=S2.cast(C,di,.5); nn=nrm(nrm(di*[1,.65,1])+np.array([-sx*.10,0,0])); R=frame(nn); o=h+nn*.004; K.add(*lathe([(.0345,-.014),(.0350,.000),(.0335,.010),(.0330,.020),(.0345,.022),(.0345,.028),(.0300,.030),(.0285,.026)],22,BR,o,nn,up=R[:,1]),NOM,bw(head=1)); K.add(*disc(o+nn*.0265,R,.0290,LENS,20,.004,2),NOM,bw(head=1)); K.add(*lathe([(.0350,-.016),(.0400,-.014),(.0400,-.004),(.0350,-.001)],20,LEA,o,nn,up=R[:,1]),NOM,bw(head=1))
    a,_=S2.cast(C,nrm(np.array([-.10,.60,1.])),.5); b_,_=S2.cast(C,nrm(np.array([.10,.60,1.])),.5); K.add(*tube([a+[0,0,.014],(a+b_)/2+[0,0,.020],b_+[0,0,.014]],.0042,7,BR),NOM,bw(head=1))
    az=np.linspace(.50,2*np.pi-.50,64); el=np.radians(24.0+4.0*np.cos(az)); el=np.arctan2(.60-.22*sst(.5,-.8,np.cos(az)),1.05); h=[S2.cast(C,np.array([np.sin(q)*np.cos(e),np.sin(e),np.cos(q)*np.cos(e)]),.5) for q,e in zip(az,el)]; p=nd.gaussian_filter1d(np.array([a for a,_ in h]),1.5,axis=0); nn=np.array([nrm(p_-C) for p_ in p]); K.add(*ribbon(p+nn*.003,nn,.024,.0035,LEA),NOM,bw(head=1))
    return K
def limb_wrap(K,S0,a,b,t0,t1,turns,off,wfun,seg=30,rows=44,rect=WR,seed=1,axis=None,flare=0):
    A,B=JB[bi(a)],JB[bi(b)]; ax=nrm(B-A); e1=nrm(np.cross(ax,(0,0,1.) if abs(ax[1])<.9 else (1.,0,0))); e2=np.cross(ax,e1); L=np.linalg.norm(B-A); rad=np.zeros((rows+1,seg))
    for j in range(rows+1):
        o=A+ax*L*(t0+(t1-t0)*j/rows)
        for i in range(seg): q=2*np.pi*i/seg; h,_=S0.cast(o,e1*np.cos(q)+e2*np.sin(q),.16); rad[j,i]=np.linalg.norm(h-o) if h is not None else np.nan
    m=np.nanmedian(rad); rad=np.where(np.isnan(rad)|(rad>m*1.9),m,rad); rad=nd.gaussian_filter(rad,(2.2,1.6),mode=('nearest','wrap')); P=[];U=[];F=[]; k=0; sg=1
    for j in range(rows+1):
        for i in range(seg+1):
            q=2*np.pi*i/seg; v=j/rows; s=v*turns+i/seg; fr=s%1; o=A+ax*L*(t0+(t1-t0)*v); r=rad[j,i%seg]+off+.0065*(1-fr)**1.0+.002*np.sin(q*3+s*5+seed)+flare*v; P.append(o+(e1*np.cos(q)+e2*np.sin(q))*r)
    P=np.array(P); Uc=[]; 
    for j in range(rows):
        for i in range(seg):
            F.append([j*(seg+1)+i,(j+1)*(seg+1)+i,(j+1)*(seg+1)+i+1,j*(seg+1)+i+1]); b0=(( (j+.5)/rows*turns+(i+.5)/seg)); w0=np.floor(b0); 
            for (jj,ii) in((j,i),(j+1,i),(j+1,i+1),(j,i+1)): s=jj/rows*turns+ii/seg-w0; Uc.append((rect[0]+(rect[2]-rect[0])*((ii/seg*.5+w0*.13)%1 if ii<seg else ((.5+w0*.13)%1 if (w0*.13)%1<.5 else ((w0*.13)%1+.5)))*.98,1-(rect[1]+(rect[3]-rect[1])*np.clip(s,.01,.99))))
    Uc=np.array(Uc).reshape(-1,4,2)
    for q in Uc:  # keep faces from running over the end of the strip
        if q[:,0].max()-q[:,0].min()>.2: q[:,0]=np.where(q[:,0]<q[:,0].max()-.2,q[:,0].max(),q[:,0])
    t=np.repeat(t0+(t1-t0)*np.linspace(0,1,rows+1),seg+1); K.add(P,F,Uc.reshape(-1,2),NOM,np.array([wfun(x) for x in t]),flip=orient(P,F,(A+ax*L*(t0+t1)/2))); return P
def cloak():
    K=Mix(); s=np.load(OUT+'cape_rest.npz'); P,W,F=s['P'],s['W'],[list(f) for f in s['F']]; F0=[]
    for j in range(NV):
        for i in range(NU): a=j*(NU+1)+i; F0.append([a,a+NU+1,a+NU+2,a+1])
    uv=np.load(OUT+'cape_sim.npz')['UV']; uv=np.stack([uv[:,0],1-uv[:,1]],1); Uc=np.concatenate([uv[f] for f in F0]); o=mesh('c',P,F); nn=np.empty(len(P)*3,np.float32); o.data.vertices.foreach_get('normal',nn); nn=toG(nn.reshape(-1,3).astype(float)); bpy.data.objects.remove(o); cen=np.array([0,1.2,0]); out=np.sign(np.sum(nn*(P-cen)*[1,0,1],1).sum()); nn*=out; fl=out<0; K.add(P,F,Uc,FELT,W,flip=fl)
    mp=np.load(OUT+'cape_sim.npz')['mp']; rev=np.load(OUT+'cape_sim.npz')['rev']; ix=lambda j,i: rev[mp[j*(NU+1)+i]]; T=.0085
    def rim(ids,uvs,inw,flip):  # turned-in edge: thickness then a strip on the inside
        q=[P[ids],P[ids]-nn[ids]*T,P[ids]-nn[ids]*T+inw]; n=len(ids); V=np.concatenate(q); Uq=np.concatenate([uvs,uvs+[0,.004],uvs+[0,.03]]); G=[[a*n+i,(a+1)*n+i,(a+1)*n+i+1,a*n+i+1] for a in(0,1) for i in range(n-1)]; K.add(V,G,np.clip(Uq,.002,.998),FELT,np.concatenate([W[ids]]*3),flip=flip)
    hem=np.array([ix(NV,i) for i in range(NU+1)]); up=P[[ix(NV-1,i) for i in range(NU+1)]]-P[hem]; rim(hem,uv[NV*(NU+1):NV*(NU+1)+NU+1],up*.98,not fl)
    for c,fp in((0,fl),(NU,not fl)): ids=np.array([ix(j,c) for j in range(OPEN,NV+1)]); d=P[[ix(j,1 if c==0 else NU-1) for j in range(OPEN,NV+1)]]-P[ids]; rim(ids,uv[[j*(NU+1)+c for j in range(OPEN,NV+1)]],d*.98,fp)
    top=np.array([ix(0,i) for i in range(NU+1)]); d=P[[ix(1,i) for i in range(NU+1)]]-P[top]; rim(top,uv[:NU+1],d*.98,fl)
    # horn buttons with loops at the closed front
    S1=Surf(P,F); 
    for j in(4,10,16,22): a=P[ix(j,0)]; h=a+nn[ix(j,0)]*.004; R=frame(nn[ix(j,0)]); w=W[ix(j,0)]; K.add(*tube([h+R@np.array([x,.004*np.cos(x*60),.006+.006*(1-(x/.030)**2)]) for x in np.linspace(-.030,.030,7)],[.002,.0058,.0072,.0076,.0072,.0058,.002],7,(.76,.33,.9,.42)),NOM,w); K.add(*tube([h+R@np.array([.040*np.cos(q),.016*np.sin(q),.003]) for q in np.linspace(0,2*np.pi,15)],.0032,5,LEA),NOM,w)
    # bag: laid over the posed cloak, then taken back to the rest pose with the cloak's weights
    sm=np.load(OUT+'cape_sim.npz'); X=sm['X']; Sx=Surf(X,F); M=mats(*pose('idle',0)); piv=GPv(M,'spine_02'); Y=Mix(); hip=np.array([piv[0],1.04,piv[2]]); h,_=Sx.cast(hip,nrm(np.array([.95,0,.30])),.6); od=nrm((h-hip)*[1,0,1]); R=frame(od); c=h+od*.050+np.array([0,-.115,0])
    def pillow(c,R,w,h_,d,rect,n=14,m=12,flat=.55):
        V=[];U=[]; 
        for side in(1,-1):
            for j in range(m+1):
                for i in range(n+1): x=i/n*2-1; y=j/m*2-1; b=((1-abs(x)**3.2)*(1-abs(y)**3.2))**flat if abs(x)<1 and abs(y)<1 else 0; V.append(c+R@np.array([x*w/2*(1-.05*b*0-.04*abs(y)**2),y*h_/2-(.012*(1-x*x) if y<0 else 0)*abs(y),side*(d/2*b+.0015)])); U.append((rect[0]+(rect[2]-rect[0])*(.03+.94*(x*.5+.5)),1-(rect[1]+(rect[3]-rect[1])*(.03+.94*(.5-y*.5)))))
        k=(n+1)*(m+1); G=[]
        for s_ in(0,1):
            for j in range(m):
                for i in range(n): a=s_*k+j*(n+1)+i; q=[a,a+1,a+n+2,a+n+1]; G.append(q if s_==0 else q[::-1])
        return np.array(V),G,np.array(U)
    ps=[]; ps.append((*pillow(c,R,.255,.235,.085,BAG),)); 
    ps.append((*pillow(c+R@np.array([0,.055,.022]),R,.262,.125,.070,(0,.5,.375,.68)),))
    for i in range(7): x=(i-3)*.036; b0=c+R@np.array([x,-.119-.010*(1-(i-3)**2/9),0]); ps.append((*lathe([(.0004,0),(.0052,-.003),(.0060,-.012),(.0036,-.016),(.0068,-.026),(.0082,-.062),(.0004,-.064)],7,TAS,b0),))
    ps.append((*lathe([(.011,0),(.011,.005),(.0005,.007)],12,BR,c+R@np.array([0,.004,.060]),R[:,2]),))
    a0=np.array([piv[0]-.135,1.545,piv[2]]); a1=c+np.array([0,.115,0])-od*.045; mid=(a0+a1)/2; u=nrm(a1-a0); q=np.linspace(0,2*np.pi,90); pts=[];ns=[]
    for t in np.radians(np.linspace(30,330,78)):
        d=u*np.cos(t)+np.array([0,0,1.])*np.sin(t); a_,b_=Sx.cast(mid,d,.8)
        if a_ is not None: pts.append(a_); ns.append(b_)
    ex=R[:,0]*(1 if (R[:,0]@np.array([0,0,1.]))>0 else -1); e0=c+np.array([0,.098,0])+ex*.080; e1_=c+np.array([0,.098,0])-ex*.080
    def join_(p0,n0,p1,n1,k=9):  # eased bridge that stays outside of the cloak
        o=[];m=[]
        for i in range(k):
            t=i/k; q=p0*(1-t)+p1*t; a_,b_=Sx.cast(np.array([piv[0],q[1],piv[2]]),nrm((q-piv)*[1,0,1]),.8); n_=nrm(n0*(1-t)+n1*t)
            if a_ is not None and (a_-q)@n_>-.004: q=q+n_*((a_-q)@n_+.004)
            o.append(q); m.append(n_)
        return o,m
    pts=np.array(pts); ns=nrm(np.array(ns)); j0,m0=join_(e0,od,pts[0],ns[0]); j1,m1=join_(e1_,od,pts[-1],ns[-1]); pts=np.array(j0+list(pts)+j1[::-1]); ns=np.array(m0+list(ns)+m1[::-1]); pts[3:-3]=nd.gaussian_filter1d(pts,2.4,axis=0)[3:-3]
    ns=nrm(nd.gaussian_filter1d(ns,4,axis=0)); ps.append((*ribbon(pts+ns*.0115,ns,.052,.0055,STP),))
    from scipy.spatial import cKDTree; tr=cKDTree(X); wb=None
    for i,(V,G,U) in enumerate(ps):
        dd,ii=tr.query(V,k=6); w=1/(dd+.01); w/=w.sum(1,keepdims=True); w4=np.einsum('vk,vkb->vb',w,W[ii])
        if i<len(ps)-1:
            if wb is None: _,i0=tr.query((c+np.array([0,.08,0]))[None],k=40); wb=W[i0[0]].mean(0)
            w4=np.repeat(wb[None],len(V),0)
        K.add(unlbs(V,w4,M),G,U,NOM,w4)
    wraps(K); return K
def wraps(K):
    for q in 'lr': wf=lambda t,q=q: bw(**{'lowerarm_'+q:1.0,'hand_'+q:max(1e-4,min(.35,(t-.80)*2.))}); limb_wrap(K,Surf(P0,T0[((RG==ARMS)|(RG==HANDS))[T0].all(1)]),'lowerarm_'+q,'hand_'+q,.34,.985,4.6,.0035,wf,24,34,seed=3 if q=='l' else 8)
    return K
def GPv(M,n): i=bi(n); return M[i][:,:3]@JB[i]+M[i][:,3]
def legs():
    K=Mix(); S0=Surf(P0,T0[((RG==LEGS)|(RG==FEET))[T0].all(1)])
    for q in 'lr':
        wf=lambda t,q=q: bw(**{'calf_'+q:1.0,'foot_'+q:max(1e-4,min(.45,(t-.80)*2.6))}); wt=lambda t,q=q: bw(**{'calf_'+q:1.}); P=limb_wrap(K,S0,'calf_'+q,'foot_'+q,.13,.86,6.2,.0050,wf,30,52,seed=2 if q=='l' else 6)
        # fleece cuff under the knee, tied with a cord
        A,B=JB[bi('calf_'+q)],JB[bi('foot_'+q)]; ax=nrm(B-A); L=np.linalg.norm(B-A); seg=30; e1=nrm(np.cross(ax,(1.,0,0))); e2=np.cross(ax,e1); P2=[];U2=[]; r=rs(4); pr=[(.085,.000),(.075,.016),(.100,.026),(.140,.029),(.180,.026),(.205,.014),(.198,.002)]; o1=A+ax*L*.14; r0=[]
        for i in range(seg): h,_=S0.cast(o1,e1*np.cos(2*np.pi*i/seg)+e2*np.sin(2*np.pi*i/seg),.16); r0.append(np.linalg.norm(h-o1) if h is not None else .06)
        r0=nd.gaussian_filter1d(np.array(r0),2,mode='wrap'); nz=nd.gaussian_filter(r.normal(size=(len(pr),seg)),(.6,.8),mode='wrap')*.0062
        for j,(t,g) in enumerate(pr):
            for i in range(seg+1): a=2*np.pi*i/seg; P2.append(A+ax*L*t+(e1*np.cos(a)+e2*np.sin(a))*(r0[i%seg]+.004+g+nz[j,i%seg])); U2.append((FLC[0]+.02+.40*i/seg,1-(FLC[1]+.03+.10*j)))
        F2=[[j*(seg+1)+i,(j+1)*(seg+1)+i,(j+1)*(seg+1)+i+1,j*(seg+1)+i+1] for j in range(len(pr)-1) for i in range(seg)]; P2=np.array(P2); K.add(P2,F2,U2,NOM,wt(0),flip=orient(P2,F2,o1))
        for t in(.235,.80):
            o=A+ax*L*t; h=[]
            for i in range(33): a=2*np.pi*i/32; b,_=Surf_cache(P).cast(o,e1*np.cos(a)+e2*np.sin(a),.16); h.append(b if b is not None else o+(e1*np.cos(a)+e2*np.sin(a))*.055)
            K.add(*tube(relax(np.array(h),1),.0042,6,LEA),NOM,wf(t))
    return K
_sc={}
def Surf_cache(P):
    if id(P) not in _sc: n=31; F=[[j*n+i,(j+1)*n+i,(j+1)*n+i+1,j*n+i+1] for j in range(52) for i in range(30)]; _sc[id(P)]=Surf(P,F)
    return _sc[id(P)]
def build():
    reset(); H=head(); C=cloak(); L=legs(); bs=lambda k: BVHTree.FromPolygons([tuple(p) for p in k.get()[0]],k.F); body=BVHTree.FromPolygons([tuple(p) for p in P0],[tuple(map(int,f)) for f in T0[((RG&(HAIR|BAGS))==0)[T0].all(1)]])
    A=Mix(); wraps(A); sleeve('yoruk_kol',A,None); finish('yoruk_bas',H,(9000,3000,800),extra=(body,)); finish('yoruk_govde',C,(15000,5200,1400),extra=(bs(H),)); finish('yoruk_ayak',L,(5200,2000,500),extra=(body,))
def look():
    pz=[a for a in sys.argv[sys.argv.index('look')+1:] if a[0]!='-']; ps=[(pz[0],int(pz[1]) if len(pz)>1 else 0)] if pz else [('idle',0)]; ims=[]
    for c,fr in ps:
        reset()
        def gm(n):
            m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+n+'_a.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); q=nt.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(OUT+n+'_m.png'); q.image.colorspace_settings.name='Non-Color'; s=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0],s.inputs[0]); nt.links.new(s.outputs[0],b.inputs['Roughness']); nt.links.new(s.outputs[1],b.inputs['Metallic']); return m
        M=[simple('x',(1,0,1))]*6+[gm('felt'),gm('nomad')]; mm=mats(*pose(c,fr)); hero_view(lbs(P0,W0,mm),HAIR|BAGS)
        for n in('govde','bas','ayak'):
            e=np.load(OUT+f'yoruk_{n}.npz'); k=0; P=e[f'pos{k}'].astype(float); W=np.zeros((len(P),NB)); [np.add.at(W,(np.arange(len(P)),e[f'ji{k}'][:,j]),e[f'jw{k}'][:,j]/255.) for j in range(4)]; P=lbs(P,W,mm); F=e[f'idx{k}'].reshape(-1,3); o=mesh(n,P,F,e[f'uv{k}']); [o.data.materials.append(m) for m in M]; o.data.polygons.foreach_set('material_index',e[f'lay{k}'][F[:,0]].astype(np.int32)); o.data.update()
        sheet('_y.jpg',((22,.93,3.0),(205,.93,3.0),(26,1.55,1.25),(-32,1.62,1.0)) if '-c' not in sys.argv else ((60,1.35,1.0,.15),(75,1.05,1.2,.15),(100,1.3,1.2,.15),(160,1.35,1.3)),460,640,16); ims.append(Image.open(S+'prev/_y.jpg').copy())
    ims[0].save(S+'prev/yoruk.jpg',quality=90)
if __name__=='__main__':
    if 'build' in sys.argv: build()
    if 'look' in sys.argv: look()
