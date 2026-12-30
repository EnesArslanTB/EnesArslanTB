# the castaway's things: flat sewing patterns, headset, straps, pouches, holster, knee and elbow pieces, socks, boots (all own work)
from scipy.spatial import cKDTree
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_kumas import *
from scipy.sparse import coo_matrix,csr_matrix
from scipy.sparse.linalg import spsolve,splu
# places in the pictures, units of 1024 (x0,y0,x1,y1, y down)
TR=[(2+220*i,514,218+220*i,1022) for i in range(4)]; TOPF=(2,2,296,362); TOPB=(300,2,594,362); BOOT=(598,2,846,254); SOLE=(598,258,846,286); COLLAR=(598,290,846,322); HEM=(598,326,846,340); WEB=(2,366,258,390); WEBY=(2,394,258,416); BELT=(262,366,594,400); STEEL=(2,420,66,484); STRAPL=(70,420,258,442); RUBBER=(70,446,130,484); LEATH=(134,446,258,508); BUCKLE=(262,404,342,468); NET=(346,404,470,508); PLAINO=(474,404,594,508)
PF=(850,2,1022,102); PFL=(850,106,1022,176); PS=(850,180,934,276); HOL=(938,180,1022,362); HOLS=(850,280,934,362); POCK=(598,344,718,484); POCF=(722,344,842,400); KPL=(884,514,1022,694); KSL=(884,698,1022,858); CUFF=(884,862,1022,892); SOCK=(884,896,1022,950); BOOT2=(722,404,846,508); GLOV=(850,366,1022,508); SPARE=(884,954,1022,1022)
FACE=(0,0,620,594); HAND=(624,0,924,290); EYE=(928,0,1022,94); BLACK=(928,98,1022,128); WIRE=(928,132,1022,162); FOAM=(928,166,1022,196); CUP=(624,294,824,494); ELB=(828,294,1022,424); CUSH=(828,428,1022,456); BAND=(828,460,1022,494); NECK=(624,498,1022,612); ARM=(0,616,640,960); SHIN=(644,616,900,790); SCALP=(904,616,1022,790)
HAIR,FACER,TORSO,ARMS,HANDS,LEGS,FEET,BAGS=1,2,4,8,16,32,64,128
_c0=Part.copy
def _c1(s,**k): q=_c0(s,**k); [setattr(q,a,getattr(s,a)) for a in('rg','k') if hasattr(s,a) and a not in k]; return q
Part.copy=_c1  # a cut piece keeps its region
def lscm(P,T):
    n=len(P); a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]; X=nrm(b-a); N=nrm(np.cross(b-a,c-a)); Y=np.cross(N,X); z=np.zeros(len(T)); x=np.stack([z,((b-a)*X).sum(1),((c-a)*X).sum(1)],1); y=np.stack([z,((b-a)*Y).sum(1),((c-a)*Y).sum(1)],1); A2=np.abs(x[:,1]*y[:,2]); d=np.sqrt(np.maximum(A2,1e-14)); R=[];C=[];V=[]; m=len(T); q=np.arange(m)
    for j in range(3):
        wr=(x[:,(j+2)%3]-x[:,(j+1)%3])/d; wi=(y[:,(j+2)%3]-y[:,(j+1)%3])/d; v=T[:,j]; R+=[q,q,q+m,q+m]; C+=[v,v+n,v,v+n]; V+=[wr,-wi,wi,wr]
    M=coo_matrix((np.concatenate(V),(np.concatenate(R),np.concatenate(C))),shape=(2*m,2*n)).tocsc(); i=int(np.argmin(P[:,1])); k=int(np.argmax(np.linalg.norm(P-P[i],axis=1))); L=np.linalg.norm(P[k]-P[i]); pin=[i,k,i+n,k+n]; val=np.array([0,0,0,L]); free=np.setdiff1d(np.arange(2*n),pin); B=-M[:,pin]@val; Mf=M[:,free]; s=spsolve((Mf.T@Mf+csr_matrix((np.full(len(free),1e-9),(np.arange(len(free)),)*2),shape=(len(free),)*2)).tocsc(),Mf.T@B); o=np.zeros(2*n); o[free]=s; o[pin]=val; return np.stack([o[:n],o[n:]],1)
def arap(P,T,U,it=12):  # as flat as cloth: every triangle keeps its size as well as it can
    n=len(P); a,b,c=P[T[:,0]],P[T[:,1]],P[T[:,2]]; X=nrm(b-a); N=nrm(np.cross(b-a,c-a)); Y=np.cross(N,X); z=np.zeros(len(T)); Q=np.stack([np.stack([z,z],1),np.stack([((b-a)*X).sum(1),z],1),np.stack([((c-a)*X).sum(1),((c-a)*Y).sum(1)],1)],1); ct=[]
    for j in range(3): u=Q[:,(j+1)%3]-Q[:,j]; v=Q[:,(j+2)%3]-Q[:,j]; ct.append(np.clip((u*v).sum(1)/np.maximum(np.abs(u[:,0]*v[:,1]-u[:,1]*v[:,0]),1e-12),.03,20))
    R=[];C=[];V=[]
    for j in range(3): i0,i1=T[:,(j+1)%3],T[:,(j+2)%3]; w=ct[j]; R+=[i0,i1,i0,i1]; C+=[i0,i1,i1,i0]; V+=[w,w,-w,-w]
    L=coo_matrix((np.concatenate(V),(np.concatenate(R),np.concatenate(C))),shape=(n,n)).tocsc(); L=L+coo_matrix(([1.],([0],[0])),shape=(n,n)).tocsc(); lu=splu(L); A3=lambda W: (W[:,1,0]-W[:,0,0])*(W[:,2,1]-W[:,0,1])-(W[:,2,0]-W[:,0,0])*(W[:,1,1]-W[:,0,1]); k=np.sqrt(np.abs(A3(Q)).sum()/max(1e-12,np.abs(A3(U[T])).sum())); U=U*k
    if A3(U[T]).sum()<0: U=U*[-1,1]
    for _ in range(it):
        S=np.zeros((len(T),2,2)); W=U[T]
        for j in range(3): e=W[:,(j+2)%3]-W[:,(j+1)%3]; g=Q[:,(j+2)%3]-Q[:,(j+1)%3]; S+=ct[j][:,None,None]*np.einsum('ni,nj->nij',e,g)
        th=np.arctan2(S[:,1,0]-S[:,0,1],S[:,0,0]+S[:,1,1]); co,si=np.cos(th),np.sin(th); Rm=np.stack([np.stack([co,-si],1),np.stack([si,co],1)],1); B=np.zeros((n,2))
        for j in range(3): i0,i1=T[:,(j+1)%3],T[:,(j+2)%3]; g=np.einsum('nij,nj->ni',Rm,Q[:,(j+2)%3]-Q[:,(j+1)%3])*ct[j][:,None]; np.add.at(B,i1,g); np.add.at(B,i0,-g)
        B[0]+=U[0]; U=np.stack([lu.solve(B[:,0]),lu.solve(B[:,1])],1)
    return U
def lid(P,l):  # triangles over an opening: the upper and the lower edge joined from corner to corner
    l=list(l); x=P[l][:,0]; a,b=int(np.argmin(x)),int(np.argmax(x)); n=len(l); A=[l[(a+k)%n] for k in range(((b-a)%n)+1)]; B=[l[(a-k)%n] for k in range(((a-b)%n)+1)]; i=j=0; T=[]
    while i<len(A)-1 or j<len(B)-1:
        if j>=len(B)-1 or (i<len(A)-1 and P[A[i+1]][0]<=P[B[j+1]][0]): t=[A[i],A[i+1],B[j]]; i+=1
        else: t=[A[i],B[j+1],B[j]]; j+=1
        if len(set(t))==3: T.append(t)
    return T
def flat(p,rect,up=None,it=12,caps=()):  # Part -> its own flat pattern, upright in the rectangle; returns units per metre
    T=tris(p.F); C=[t for l in caps for t in lid(p.P,l)]; T=np.r_[T,np.array(C,int).reshape(-1,3)] if C else T; U=arap(p.P,T,lscm(p.P,T),it); y=p.P[:,1] if up is None else up(p.P); A=np.c_[U-U.mean(0),np.ones(len(U))]; g=np.linalg.lstsq(A,y,rcond=None)[0][:2]; a=np.arctan2(g[0],g[1]); c,s=np.cos(a),np.sin(a); U=(U-U.mean(0))@np.array([[c,s],[-s,c]]); lo,hi=U.min(0),U.max(0); x0,y0,x1,y1=rect; k=min((x1-x0-4)/(hi[0]-lo[0]),(y1-y0-4)/(hi[1]-lo[1])); m=(lo+hi)/2; V=np.stack([((x0+x1)/2+(U[:,0]-m[0])*k)/1024,1-((y0+y1)/2-(U[:,1]-m[1])*k)/1024],1); p.U=[V[f] for f in p.F]; p.k=k; return p
# ---- small shapes
def part(G,W,L,rg,name): P,F,U=G; W=np.asarray(W,float); q=Part(P,F,U,np.repeat(W[None],len(P),0) if W.ndim==1 else W,L,name=name); q.rg=rg; return q
def sup(t,n=2.6): c,s=np.cos(t),np.sin(t); return (np.abs(c)**n+np.abs(s)**n)**(-1/n)
def rbox(o,R,s,r,rects,n=2,bulge=0.,taper=0.,skip=()):  # rounded box; R columns: right, up, outwards; rects: front,side,top (others reuse them)
    h=np.array(s,float)/2; r=np.broadcast_to(np.asarray(r,float),(3,)); P=[];F=[];U=[]; k=0
    for nm,ax,(a,b),sg in(('front',2,(0,1),1),('back',2,(0,1),-1),('right',0,(2,1),1),('left',0,(2,1),-1),('top',1,(0,2),1),('bottom',1,(0,2),-1)):
        if nm in skip: continue
        ga=np.r_[-1,np.linspace(-(1-r[a]/h[a]),1-r[a]/h[a],n+1),1]; gb=np.r_[-1,np.linspace(-(1-r[b]/h[b]),1-r[b]/h[b],n+1),1]; x0,y0,x1,y1=[v/1024 for v in rects.get(nm) or rects.get('side' if ax==0 else 'top' if ax==1 else 'front') or rects['front']]; na,nb=len(ga),len(gb)
        for j in range(nb):
            for i in range(na):
                q=np.zeros(3); q[a]=ga[i]*h[a]; q[b]=gb[j]*h[b]; q[ax]=sg*h[ax]; c=np.clip(q,-(h-r),h-r); d=(q-c)/r; e=np.linalg.norm(d); v=c+(d/e if e>1e-9 else d)*r
                if bulge: v[2]+=bulge*(1-min(1,abs(v[0]/h[0]))**2.2)*(1-min(1,abs(v[1]/h[1]))**2.2)*(1 if v[2]>0 else 0)
                v[0]*=1-taper*(.5-v[1]/(2*h[1])); P.append(v)
        for j in range(nb-1):
            for i in range(na-1):
                f=[k+j*na+i,k+j*na+i+1,k+(j+1)*na+i+1,k+(j+1)*na+i]; ta=lambda g,m: (g[m]+1)/2; u0,u1,v0,v1=ta(ga,i),ta(ga,i+1),ta(gb,j),ta(gb,j+1); F.append(f); U.append(np.array([(x0+(x1-x0)*uu,1-(y1+(y0-y1)*vv)) for uu,vv in((u0,v0),(u1,v0),(u1,v1),(u0,v1))]))
        k+=na*nb
    P=np.array(P); m=np.zeros(3)
    for i,f in enumerate(F):
        c=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]])
        if c@(P[f].mean(0)-m)<0: F[i]=f[::-1]; U[i]=U[i][::-1]
    return P@np.asarray(R).T+np.asarray(o),F,U
def lath(c,X,Y,Z,prof,seg,rect,shape=None,uv='polar',a0=0.):  # turned body: X axis, profile (radius share, height); polar picture or a strip
    pr=np.array(prof,float); l=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pr*[.045,1],axis=0),axis=1))]; l/=l[-1]; x0,y0,x1,y1=[v/1024 for v in rect]; P=[];F=[];U=[]; n=len(pr); tip=pr[-1,0]<1e-6
    for j,(r,h) in enumerate(pr):
        for i in range(seg): t=2*np.pi*i/seg+a0; s=shape(t) if shape else np.array([np.cos(t),np.sin(t)])*.04; P.append(np.asarray(c)+X*h+(Y*s[1]+Z*s[0])*r)
    for j in range(n-1):
        for i in range(seg):
            k=(i+1)%seg; f=[j*seg+i,j*seg+k,(j+1)*seg+k,(j+1)*seg+i]; t0,t1=2*np.pi*i/seg+a0,2*np.pi*(i+1)/seg+a0
            if uv=='polar': q=[((x0+x1)/2+(x1-x0)/2*(1-l[a])*.98*np.cos(t),1-((y0+y1)/2-(y1-y0)/2*(1-l[a])*.98*np.sin(t))) for a,t in((j,t0),(j,t1),(j+1,t1),(j+1,t0))]
            else: q=[(x0+(x1-x0)*b,1-(y1+(y0-y1)*l[a])) for a,b in((j,i/seg),(j,(i+1)/seg),(j+1,(i+1)/seg),(j+1,i/seg))]
            if tip and j==n-2: f=f[:3]; q=q[:3]
            F.append(f); U.append(np.array(q))
    P=np.array(P); m=np.asarray(c)+X*(pr[:,1].min()+pr[:,1].max())/2; return outward(P,F,U,m)
def pipe(pts,r,seg,rect,n=None,rep=1):  # round wire or hose
    p=np.asarray(pts,float) if n is None else resample(np.asarray(pts,float),n); m=len(p); r=np.broadcast_to(np.asarray(r,float),(m,)); T=nrm(np.gradient(p,axis=0)); x=nrm(np.cross(T[0],(0.03,1,.2))); R=[]
    for i in range(m): x=nrm(x-T[i]*(x@T[i])); y=np.cross(T[i],x); a=np.arange(seg+1)/seg*2*np.pi; R.append(p[i]+(np.outer(np.cos(a),x)+np.outer(np.sin(a),y))*r[i])
    G=grid(seg,m-1,lambda u,v: R[int(round(v*(m-1)))][int(round(u*seg))],rect,(1,rep)); return outward(*G,lambda q: p[np.argmin(((p-q)**2).sum(1))])
def curve(c,n): return resample(np.array([spl(c,t) for t in np.linspace(0,1,120)]),n)
def spl(c,t):
    c=np.array(c,float); c=np.concatenate([[2*c[0]-c[1]],c,[2*c[-1]-c[-2]]]); m=len(c)-3; x=min(t*m,m-1e-9); i=int(x)+1; t=x-int(x); a,b,q,e=c[i-1:i+3]; return .5*((2*b)+(-a+q)*t+(2*a-5*b+4*q-e)*t*t+(-a+3*b-3*q+e)*t**3)
def hullz(y,z):  # taut line over a profile: upper hull of z over y
    o=[]
    for p in sorted(zip(y,z)):
        while len(o)>1 and (o[-1][1]-o[-2][1])*(p[0]-o[-2][0])<=(p[1]-o[-2][1])*(o[-1][0]-o[-2][0]): o.pop()
        o.append(p)
    return np.interp(y,[a for a,_ in o],[b for _,b in o])
def mirror(p,names,name=None):  # the same piece on the other side of the body
    q=p.copy(); q.P=q.P*[-1,1,1]; ix=[names.index(n[:-2]+('_r' if n.endswith('_l') else '_l')) if n[-2:] in('_l','_r') else i for i,n in enumerate(names)]; q.W=q.W[:,ix]; q.flip(); q.rg=p.rg; q.name=name or p.name; return q
def wt(s,**k): w=np.zeros(len(s.names)); [w.__setitem__(s.names.index(n),v) for n,v in k.items()]; return w/w.sum()
# ---- headset
CC=np.array([.0872,1.688,-.030])
def headset(s):
    out=[]; w=wt(s,head=1); X=nrm(np.array([1,.05,-.03])); Y=nrm(np.array([-.05,1,0])); Y=nrm(Y-X*(X@Y)); Z=np.cross(X,Y); osh=lambda t: np.array([np.cos(t)*.0345,np.sin(t)*.0445])*sup(t,2.7); b=[]
    b.append(part(lath(CC,X,Y,Z,[(.50,-.0125),(.78,-.0145),(.96,-.0105),(1.03,-.0035),(.98,.0045)],20,CUSH,osh,'strip'),w,0,HAIR,'yastik'))
    b.append(part(lath(CC,X,Y,Z,[(.94,.0030),(1.055,.0045),(1.085,.0080),(1.075,.0122),(1.00,.0188),(.84,.0242),(.66,.0272),(.60,.0266),(.55,.0284),(.30,.0301),(0,.0304)],22,CUP,osh),w,0,HAIR,'fincan'))
    for g in(1,-1): b.append(part(pipe(curve([(.0975,1.758,-.030),(.1025,1.7535,-.030+g*.014),(.1085,1.735,-.030+g*.0335),(.1090,1.708,-.030+g*.0425),(.1072,1.690,-.030+g*.0435)],8),.00165,5,WIRE),w,0,HAIR,'tel')); b.append(part(lath(np.array([.1022,1.688,-.030+g*.0395]),nrm(np.array([.75,0,g*.66])),Y,nrm(np.cross(nrm(np.array([.75,0,g*.66])),Y)),[(1,-.002),(1,.0035),(.7,.0052),(0,.0055)],8,WIRE,lambda t: np.array([np.cos(t),np.sin(t)])*.0050),w,0,HAIR,'vida'))
    b.append(part(rbox((.0962,1.7600,-.030),np.stack([Z,Y,X],1),(.026,.020,.0085),.003,dict(front=BLACK),1),w,0,HAIR,'mandal'))
    out+=b+[mirror(p,s.names) for p in b]
    H=pickle.load(open(YK+'out/sac0.pkl','rb'))[0]; H=H[np.abs(H[:,2]+.028)<.016]; ta=np.radians(np.array([26,44,62,78,90])); hr=[np.percentile((lambda q: q[:,0]*np.cos(t)+(q[:,1]-1.70)*np.sin(t))(np.r_[H,H*[-1,1,1]]),99.7)+.0030 for t in ta]; print('  hair under the band',np.round(hr,4)); c=[(.0950,1.745,-.030)]+[(r*np.cos(t),1.70+r*np.sin(t),-.029) for t,r in zip(ta,hr)]; c=c+[(-x,y,z) for x,y,z in c[-2::-1]]; p=curve(c,23); n=np.gradient(p,axis=0); n=nrm(np.stack([-n[:,1],n[:,0],np.zeros(len(p))],1)); n=np.where((n*(p-[0,1.70,0])).sum(1,keepdims=True)<0,-n,n); a=np.abs(np.linspace(-1,1,23)); out.append(part(ribbon(p,n,.026-.007*ss(.6,1,a),.0042,BAND,2),w,0,HAIR,'taç'))
    m=curve([(.1105,1.664,-.018),(.1120,1.646,.002),(.1035,1.626,.034),(.0850,1.6120,.058),(.0640,1.6055,.0735)],12); out.append(part(pipe(m,np.r_[.0034,np.full(11,.0023)],6,BLACK),w,0,HAIR,'mikrofon kolu')); d=nrm(m[-1]-m[-2]); e=np.cross(d,[0,1,0]); out.append(part(lath(m[-1],d,np.cross(e,d),nrm(e),[(.3,-.002),(.85,.001),(1,.006),(1,.012),(.8,.0165),(0,.0185)],9,FOAM,lambda t: np.array([np.cos(t),np.sin(t)])*.0054),w,0,HAIR,'mikrofon'))
    return out
# ---- cloth pieces from the draped results
def settle(X,P,F,sf):  # no step at the shoulder where the cloth was held; the armhole lies on the skin
    y=P[:,1]; k=ss(1.455,1.512,y); X=X*(1-k[:,None])+P*k[:,None]; m=np.exp(-((y-1.490)/.030)**2)*(P[:,2]<-.02); X=smooth(X,F,22,.5,m); a=ip(X[:,1],*ARMH)-np.abs(X[:,0]); w=np.where(X[:,1]>1.345,1-ss(.004,.040,a),0)
    for i in np.nonzero(w>.01)[0]:
        l,n,_,_=sf.near(X[i]); d=(X[i]-l)@n
        if d>.0032: X[i]-=n*(d-.0032)*w[i]
    return X
def lift(P,sf,d,only=None):  # nothing sinks into the surface below
    P=P.copy()
    for i,p in enumerate(P):
        l,n,_,e=sf.near(p); k=(p-l)@n; t=d if np.isscalar(d) else d[i]
        if e<.03 and k<t and (only is None or only[i]): P[i]=p+n*(t-k)
    return P
def panels(s,b,sf):  # trousers cut into four sewing panels, top into front and back
    X,F,_=pickle.load(open(YK+'out/pantolon.pkl','rb')); q=Part(X,F,[np.zeros((len(f),2)) for f in F],np.zeros((len(X),1))); q=clip(q,q.P[:,1]-.383); q=clip(q,1.160-q.P[:,1]); q=split(weld(q))[0]; q.P=smooth(q.P,q.F,1,.35); W=carry(sf,b.W,q.P); arm=[i for i,n in enumerate(s.names) if n.startswith(('upperarm','lowerarm','hand','clavicle','index','middle','ring','pinky','thumb','foot','ball'))]; W[:,arm]=0; W/=W.sum(1,keepdims=True); A=adj(q.F,len(q.P)); D=np.asarray(A.sum(1)).ravel()[:,None]
    for _ in range(8): W=W*.5+.5*(A@W)/D
    q.W=W; N=vnorm(q.P,q.F); q.W=np.c_[q.W,N]; q.L=1; out=[]; zs=lambda P: P[:,2]-ip(P[:,1],(.38,-.045),(.50,-.032),(.75,-.030),(.90,-.024),(1.0,-.022),(1.09,-.030),(1.17,-.034)); k=0
    for sg,zz in((1,1),(1,-1),(-1,1),(-1,-1)):
        r=clip(q,q.P[:,0]*sg); r=clip(r,zs(r.P)*zz); r=split(r)[0]; flat(r,TR[k]); r.N=nrm(r.W[:,-3:]); r.W=r.W[:,:-3]; r.L=1; r.rg=LEGS; r.name=f'pantolon{k}'; out.append(r); k+=1
    X,F,X0=pickle.load(open(YK+'out/ust.pkl','rb')); X=settle(X,X0,F,sf)
    for _ in range(7): X=smooth(smooth(X,F,1,.55),F,1,-.58)  # takes the ripple of the net away, leaves the folds
    q=Part(X,F,[np.zeros((len(f),2)) for f in F],np.zeros((len(X),1))); q=clip(q,q.P[:,1]-1.132); q=clip(q,topcut(q.P)[0]); q=clip(q,topcut(q.P)[1]); q=split(weld(q))[0]; W=carry(sf,b.W,q.P); hand=[i for i,n in enumerate(s.names) if n.startswith(('lowerarm','hand','index','middle','ring','pinky','thumb','thigh','calf','foot'))]; W[:,hand]*=.0; W/=np.maximum(W.sum(1,keepdims=True),1e-9); A=adj(q.F,len(q.P)); D=np.asarray(A.sum(1)).ravel()[:,None]
    for _ in range(6): W=W*.5+.5*(A@W)/D
    N=vnorm(q.P,q.F); q.W=np.c_[W,N]; zt=lambda P: P[:,2]-ip(P[:,1],(1.05,-.040),(1.20,-.045),(1.35,-.040),(1.42,-.048),(1.50,-.062),(1.60,-.062))
    for zz,rc in((1,TOPF),(-1,TOPB)): r=split(clip(q,zt(q.P)*zz))[0]; flat(r,rc); r.N=nrm(r.W[:,-3:]); r.W=r.W[:,:-3]; r.L=1; r.rg=TORSO; r.name='ust'+('_on' if zz>0 else '_arka'); out.append(r)
    return out
def edgeband(P,N,w,h,rect,rep,W,rg,name,closed=True): r=ribbon(P,N,w,h,rect,rep,closed); return part(r,W(r[0]),1,rg,name)
def ringp(sf,y,off,a0,a1,n,cx=0.,cz=-.03,far=.35):  # points round the body at a height; angles from the front towards her left
    o=[]
    for a in np.linspace(a0,a1,n):
        t=np.radians(a); d=np.array([np.sin(t),0,np.cos(t)]); yy=y(a) if callable(y) else y; h=sf.cast([cx,yy,cz],d,far); o.append(np.array([cx,yy,cz])+d*(np.linalg.norm(h-[cx,yy,cz])+off if h is not None else np.nan))
    o=np.array(o); b=np.isnan(o[:,0])
    if b.any(): 
        for k in range(3): o[b,k]=np.interp(np.nonzero(b)[0],np.nonzero(~b)[0],o[~b,k])
    return o
def loopsm(p,it=2):
    for _ in range(it): p=p*.5+(np.roll(p,1,0)+np.roll(p,-1,0))*.25
    return p
def outn(p,c): v=p-np.asarray(c); v[:,1]*=.0; return nrm(v)
def gear(s,b,cl):  # belt, straps, pouches, holster, pockets, knee pieces; cl: the draped cloth
    tr=Surf(*cl[:4]); trl=Surf(*cl[:2]); trr=Surf(*cl[2:4]); tp=Surf(*cl[4:6]); al=Surf(*cl); body=Surf(b); Wc=np.concatenate([p.W for p in cl]); near=lambda P: carry(al,Wc,P); out=[]; stiff=lambda P: (lambda w: w/w.sum())(near(np.atleast_2d(P)).mean(0)*np.array([n in('pelvis','spine_01','spine_02') for n in s.names]))
    R=np.stack([ringp(al,y,.0026,0,360,45)[:-1] for y in(1.127,1.135,1.146,1.156,1.165)]); C=np.array([0,0,-.03]); rr=np.linalg.norm((R-C)[:,:,[0,2]],axis=2).max(0); dd=nrm((R[2]-C)*[1,0,1]); p=loopsm(C+dd*rr[:,None]+[0,1.146,0],2); out.append(edgeband(p,outn(p.copy(),(0,1.146,-.03)),.042,.0042,BELT,2,near,BAGS,'kemer')); pel=stiff(p[:1])
    f=p[0]+[0,0,.0060]; out.append(part(rbox(f,np.eye(3),(.056,.044,.009),.0035,dict(front=BUCKLE,side=STEEL,top=STEEL),1,skip=('back',)),pel,1,BAGS,'toka'))
    # suspenders: taut from the belt over the shoulder and down the back
    for sg in(1,-1):
        ys=np.linspace(1.163,1.492,30); xf=lambda y: ip(y,(1.163,.071),(1.24,.083),(1.33,.0965),(1.42,.0985),(1.50,.0965)); xb=lambda y: ip(y,(1.163,.060),(1.27,.075),(1.38,.090),(1.50,.0955)); Q=[]
        zf=np.array([ (tp.cast([xf(y),y,0.],[0,0,1],.4) if tp.cast([xf(y),y,0.],[0,0,1],.4) is not None else np.array([0,0,np.nan]))[2] for y in ys]); zf=np.interp(ys,ys[~np.isnan(zf)],zf[~np.isnan(zf)]); zf=hullz(ys,zf); zb=np.array([(tp.cast([xb(y),y,0.],[0,0,-1],.4) if tp.cast([xb(y),y,0.],[0,0,-1],.4) is not None else np.array([0,0,np.nan]))[2] for y in ys]); zb=np.interp(ys,ys[~np.isnan(zb)],zb[~np.isnan(zb)]); zb=-hullz(ys,-zb)
        P=[(xf(y),y,z) for y,z in zip(ys,zf)]; top_=[]; z0,z1=zf[-1],zb[-1]
        for z in np.linspace(z0,z1,9)[1:-1]: h=al.cast([.0965,1.40,z],[0,1,0],.4); h=h if h is not None else body.cast([.0965,1.40,z],[0,1,0],.4); top_.append((.0965,h[1],z))
        P=np.array(P+top_+[(xb(y),y,z) for y,z in zip(ys[::-1],zb[::-1])]); 
        for _ in range(3): P[1:-1]=P[1:-1]*.5+(P[:-2]+P[2:])*.25
        P=resample(P,46); T=nrm(np.gradient(P,axis=0)); N=nrm(np.cross(np.tile([1.,0,0],(len(P),1)),T)); c=np.array([.0965,1.36,-.045]); N=np.where((N*(P-c)).sum(1,keepdims=True)<0,-N,N); Ns=np.array([al.near(q)[1] for q in P]); kn=np.array([al.near(q)[3] for q in P]); N=N+Ns*(.85*np.clip(1-kn/.02,0,1))[:,None]
        for _ in range(3): N[1:-1]=N[1:-1]*.5+(N[:-2]+N[2:])*.25
        N=nrm(N-T*(N*T).sum(1,keepdims=True)); P=P+N*.0028
        for i,q in enumerate(P):  # never inside the cloth
            l,n,_,dd=al.near(q); 
            if (q-l)@N[i]<.0022: P[i]=q+N[i]*(.0022-(q-l)@N[i])
        P[1:-1]=P[1:-1]*.5+(P[:-2]+P[2:])*.25; r=ribbon(P,N,.030,.0030,WEB,4); r=(r[0]*[sg,1,1],[f_[::-1] for f_ in r[1]] if sg<0 else r[1],[u[::-1] for u in r[2]] if sg<0 else r[2]); Pm=P*[sg,1,1]; Nm=N*[sg,1,1]; i=cKDTree(Pm).query(r[0])[1]; up=((r[0]-Pm[i])*Nm[i]).sum(1)>.0015; r=(lift(r[0],al,np.where(up,.0038,.0008)),r[1],r[2]); out.append(part(r,near(r[0]),1,BAGS,'askı'))
        for k_,(xx,yy) in enumerate(((xf(1.175),1.179),(xb(1.175),1.179))): z=np.interp(1.179,ys,zf if k_==0 else zb); o=np.array([sg*xx,yy,z+(.0065 if k_==0 else -.0065)]); R=np.eye(3) if k_==0 else np.diag([-1,1,-1.]); out.append(part(rbox(o,R,(.036,.024,.006),.002,dict(front=STEEL,side=STEEL,top=STEEL),1,skip=('back',)),pel,1,BAGS,'halka'))
    # one strap across the chest with one buckle, one plain strap across the back
    for sg,y,xe in((1,1.4100,.090),(-1,1.392,.084)):
        xs=np.linspace(-xe,xe,17); z=np.array([al.cast([x,y,0.],[0,0,sg],.4)[2] for x in xs])*sg; z=hullz(xs,z)+.0045; P=np.stack([xs,np.full(17,y),z*sg],1); P[1:-1]=P[1:-1]*.5+(P[:-2]+P[2:])*.25; N=np.tile([0,0,float(sg)],(17,1)); N[:,0]=xs*3; N=nrm(N); r=ribbon(P,N,.0245,.0030,WEBY,2); out.append(part(r,near(r[0]),1,BAGS,'göğüs kayışı')); m=P[8]+[0,0,sg*.0055]; R=np.eye(3) if sg>0 else np.diag([-1,1,-1.]); wq=near(m[None])[0]
        if sg>0: out.append(part(rbox(m,R,(.050,.036,.0085),.003,dict(front=BUCKLE,side=STEEL,top=STEEL),1,skip=('back',)),wq,1,BAGS,'göğüs tokası'))
        else: out.append(part(rbox(m,R,(.030,.032,.006),.002,dict(front=PLAINO,side=PLAINO,top=PLAINO),1,skip=('back',)),wq,1,BAGS,'sırt parçası'))
    # three pouches at the back
    for a,(w,h,d),y in((180,(.146,.112,.056),1.116),(101,(.118,.122,.060),1.132),(-101,(.118,.122,.060),1.132)):
        t=np.radians(a); o=np.array([np.sin(t),0,np.cos(t)]); q=al.cast([0,y,-.03],o,.4); q0=al.cast([0,y+.035,-.03],o,.4); q=q if np.linalg.norm(q)>np.linalg.norm(q0) else np.array([q0[0],y,q0[2]]); c=q+o*(d/2+.004); pel=stiff(q); R=np.stack([np.cross([0,1,0],o),[0,1,0],o],1); out.append(part(rbox(c,R,(w,h,d),(.016,.018,.016),dict(front=PF,side=PS,top=PFL),2,bulge=.009,skip=('back',)),pel,1,BAGS,'çanta'))
        nu,nv=6,6; fl=[(-d*.46,h*.505),(-d*.10,h*.545),(d*.30,h*.545),(d*.50+.002,h*.47),(d*.5+.0075,h*.28),(d*.5+.0105,h*.08),(d*.5+.0100,-h*.10)]
        def fn(u,v,w=w,c=c,R=R,h=h): i=int(round(v*nv)); z,yy=fl[i]; x=(u-.5)*(w+.006); e=abs(2*u-1); yy=yy+(.012*e**3 if i>=5 else 0)-(.004*e**4 if i<3 else 0); z=z-.006*e**4*(1 if i>2 else 0); return c+R@np.array([x,yy,z])
        G=outward(*grid(nu,nv,fn,PFL),c-o*.01); out.append(part(G,pel,1,BAGS,'kapak')); P=np.array([c+R@np.array([0,yy,z+.0035]) for z,yy in fl[2:]]+[c+R@np.array([0,-h*.26,d*.5+.0105])]); N=nrm(np.gradient(P,axis=0)); N=nrm(np.cross(R[:,0],N)); N=np.where((N@o)[:,None]<0,-N,N); r=ribbon(P,N,.020,.0026,WEB,1); out.append(part(r,pel,1,BAGS,'kapak kayışı')); m=c+R@np.array([0,-h*.13,d*.5+.0155]); out.append(part(rbox(m,R,(.028,.020,.006),.002,dict(front=STEEL,side=STEEL,top=STEEL),1,skip=('back',)),pel,1,BAGS,'tokacık'))
    # holster on the right thigh
    th=np.array(JT['thigh'])*[-1,1,1]; kn=np.array(JT['calf'])*[-1,1,1]; ax=lambda y: th+(kn-th)*((th[1]-y)/(th[1]-kn[1])); a=np.radians(-84); o=np.array([np.sin(a),0,np.cos(a)]); c0,c1=ax(.960),ax(.800); q0=trr.cast(c0,o,.25); q1=trr.cast(c1,o,.25); up=nrm(q0-q1); o=nrm(o-up*(o@up)); c=(q0+q1)/2+o*.024; R=np.stack([np.cross(up,o),up,o],1); wh=wt(s,thigh_r=1); out.append(part(rbox(c,R,(.072,.212,.046),(.015,.018,.014),dict(front=HOL,side=HOLS,top=HOLS),2,bulge=.004,taper=.24,skip=('back',)),wh,1,BAGS,'kılıf')); fl=[(-.018,.109),(.006,.117),(.0245,.104),(.0295,.064),(.0295,.032)]
    def fn(u,v): i=int(round(v*4)); z,yy=fl[i]; e=abs(2*u-1); return c+R@np.array([(u-.5)*.079,yy+(.014*e**2.5 if i==4 else 0),z-.004*e**4])
    out.append(part(outward(*grid(5,4,fn,LEATH),c),wh,1,BAGS,'kılıf kapağı')); m=c+R@np.array([0,.048,.033]); out.append(part(rbox(m,R,(.016,.016,.005),.002,dict(front=STEEL,side=STEEL,top=STEEL),1,skip=('back',)),wh,1,BAGS,'çıtçıt'))
    for y,w in((.852,.042),(.785,.030)):
        cy=ax(y); p=loopsm(ringp(trr,y,.0034,0,360,33,cy[0],cy[2],.22)[:-1],2); r=ribbon(p,outn(p.copy(),cy),w,.0032,WEB,3,True); out.append(part(r,near(r[0]),1,BAGS,'bacak kayışı'))
    yy=np.linspace(1.136,.985,12); P=np.array([ringp(al,y_,.0030,-84,-84,1,ax(y_)[0]*ss(1.0,.93,y_),-.026,.25)[0] for y_ in yy]); P[-2:]+=o*[[.003],[.010]]; P[1:-1]=P[1:-1]*.5+(P[:-2]+P[2:])*.25; P=resample(P,14); N=np.tile(o,(14,1)); r=ribbon(P,N,.030,.0030,WEB,1); out.append(part(r,near(r[0]),1,BAGS,'kılıf askısı'))
    # pocket on the left thigh
    th=np.array(JT['thigh']); kn=np.array(JT['calf']); ax=lambda y: th+(kn-th)*((th[1]-y)/(th[1]-kn[1]))
    def patch(y0,y1,a0,a1,off,bul,nu,nv,rect,rim=.010,shape=None,name='',rg=LEGS,src=tr,axis=ax,rigid=None,far=.22):
        def fn(u,v):
            uu=np.clip(u,0,1); x=2*uu-1; yv=2*v-1; e=max(abs(x),abs(yv)); k=1. if shape is None else shape(yv); a=np.radians((a0+a1)/2+(a1-a0)/2*x*k); y=y1+(y0-y1)*v; cc=axis(y); d=np.array([np.sin(a),0,np.cos(a)]); h=src.cast(cc,d,far); rr=np.linalg.norm(h-cc) if h is not None else .07; ed=float(e>.999); return cc+d*(rr+off*(1-ed)-.002*ed+bul*(1-abs(x)**2.4)*(1-abs(yv)**2.4))
        G=grid(nu,nv,fn,rect); G=outward(*G,lambda m: axis(m[1])); W=near(G[0]) if rigid is None else rigid; return part(G,W,1,rg,name)
    def nonuni(f,xs,ys): return lambda u,v: f(np.interp(u,np.linspace(0,1,len(xs)),xs),np.interp(v,np.linspace(0,1,len(ys)),ys))
    out.append(patch(.742,.872,66,126,.0085,.0060,7,7,POCK,name='cep',src=trl)); out.append(patch(.838,.880,63,129,.0125,.0060,7,3,POCF,name='cep kapağı',src=trl))
    # knee: steel plate on the right, knitted sleeve on the left
    thr=th*[-1,1,1]; knr=kn*[-1,1,1]; ftr=np.array(JT['foot'])*[-1,1,1]; kx=lambda y: knr+(ftr-knr)*((knr[1]-y)/(knr[1]-ftr[1])) if y<knr[1] else thr+(knr-thr)*((thr[1]-y)/(thr[1]-knr[1])); kw=wt(s,calf_r=.62,thigh_r=.38); out.append(patch(.425,.556,-58,58,.0100,.0085,8,8,KPL,shape=lambda v: 1-.30*max(0,v)**1.6-.10*max(0,-v)**3,name='dizlik',axis=kx,rigid=kw,src=trr))
    for y in(.524,.452): cy=kx(y); p=loopsm(ringp(trr,y,.0034,0,360,29,cy[0],cy[2],.2)[:-1],2); r=ribbon(p,outn(p.copy(),cy),.022,.0028,WEB,2,True); out.append(part(r,near(r[0]),1,LEGS,'dizlik kayışı'))
    kl=lambda y: kx(y)*[-1,1,1]
    def tubep(src,axis,ys,offs,n,rect,rg,name,W=None,rep=1,far=.2,L=1,lo=0.,hi=9.):  # below lo and above hi the surface has ended: its last ring goes on
        R=[loopsm(ringp(src,min(hi,max(lo,y)),o,0,360,n+1,axis(y)[0],axis(y)[2],far)[:-1],1)*[1,0,1]+[0,y,0] for y,o in zip(ys,offs)]; R=[np.r_[r,r[:1]] for r in R]; m=len(R)-1; G=grid(n,m,lambda u,v: R[int(round(v*m))][int(round(u*n))],rect,(rep,1)); G=outward(*G,lambda q: np.array([*axis(q[1])])*[1,0,1]+[0,q[1],0]); return part(G,W(G[0]) if callable(W) else W if W is not None else near(G[0]),L,rg,name)
    out.append(tubep(trl,kl,(.558,.562,.555,.541,.518,.496,.474,.452,.436,.425,.420,.423),(.000,.0045,.0070,.0062,.0058,.0056,.0056,.0058,.0060,.0068,.0042,.000),20,KSL,LEGS,'diz örgüsü'))
    for ax_,sf_ in((kx,trr),(kl,trl)): out.append(tubep(sf_,ax_,(.412,.4145,.410,.398,.386,.378,.3765,.380),(.001,.0045,.0072,.0078,.0078,.0066,.0030,-.004),18,CUFF,LEGS,'paça',rep=1,lo=.394))
    return out,dict(tr=tr,tp=tp,al=al,body=body,near=near,tubep=tubep,kx=kx,kl=kl)
