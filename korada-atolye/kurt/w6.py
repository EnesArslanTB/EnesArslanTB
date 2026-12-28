# step 6: all levels of the wolf put together: body, eyes, teeth, tongue, claws, fur cards; skin weights, fur lengths; clips. out: out/char/wolf.npz (same fields as before)
import sys, os; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); import numpy as np
from acts import *; import w2, coat as CT; from coat import vn, h3, nrm as unitv; from remesh import Surf; from ortho import vnorm
from scipy.spatial import cKDTree
from scipy import ndimage as ni
S='/tmp/claude-0/s/501060920150/scratchpad/free/'; SHIFT=np.array([0,0,.08]); sm=CT.sm; B=lambda n: names.index(n)
def nearest(P,F,Q):   # closest point of a triangle mesh: face, barycentric
    c=P[F].mean(1); t=cKDTree(c); _,k=t.query(Q,24); best=np.full(len(Q),1e9); fi=np.zeros(len(Q),int); bc=np.zeros((len(Q),3))
    for j in range(k.shape[1]):
        T=P[F[k[:,j]]]; a,b,c_=T[:,0],T[:,1],T[:,2]; v0,v1,v2=b-a,c_-a,Q-a; d00=(v0*v0).sum(1); d01=(v0*v1).sum(1); d11=(v1*v1).sum(1); d20=(v2*v0).sum(1); d21=(v2*v1).sum(1); q=np.maximum(d00*d11-d01*d01,1e-18); v=(d11*d20-d01*d21)/q; w=(d00*d21-d01*d20)/q; W=np.clip(np.stack([1-v-w,v,w],1),0,None); W/=W.sum(1,keepdims=True); X=(T*W[...,None]).sum(1); d=np.linalg.norm(X-Q,axis=1); m=d<best; best[m]=d[m]; fi[m]=k[m,j]; bc[m]=W[m]
    return fi,bc,best
def furlen(P,L,N):   # metres
    x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; f=np.full(len(P),.026); f+=.008*sm(.12,.02,.735-y)*0; f=np.where(L==0,f+.004*sm(.62,.70,y),f); f+=.013*sm(.30,.40,z)*(1-sm(.47,.51,z))*(L<=1); f=np.where(L==0,f*(1-.35*(1-sm(.42,.46,y))*(1-sm(.24,.30,z))),f)
    hd=sm(.478,.52,z+.30*(y-.75))*(y>.60); h=.0075+.0085*(1-sm(.735,.79,y+.2*(z-.56)))*(1-sm(.555,.60,z)); h=h*(1-sm(.575,.625,z))+.0024*sm(.575,.625,z); h=np.where(np.linalg.norm(np.stack([x,y,z],1)-w2.EYE,axis=1)<.023,.0014,h); f=f*(1-hd)+h*hd
    f=np.where(L==5,.0035,np.where(L==6,.0050,f)); lg=(L==2)|(L==3); ly=np.where(L==2,sm(.20,.39,y),sm(.20,.34,y)); f=np.where(lg,.0062+.0120*ly,f); f=np.where(lg&(y<.075),.0040,f); f=np.where(L==4,.034*(1-.25*sm(.52,.60,y)),f); f=np.where((L>=7),0,f)
    nz=(z>.652)&(y>.700)&(x<.024); ul=w2.pch(np.minimum(z,.70),w2.UPL)[...,0]; lip=(np.abs(y-ul)<.0075)&(z>.574)&(L==1); return np.where(nz|lip,0,f)
def part(P,N,uv,lay,W,I,col=None): return dict(P=np.asarray(P,float),N=np.asarray(N,float),uv=np.asarray(uv,float),lay=np.full(len(P),lay) if np.isscalar(lay) else lay,W=W,I=np.asarray(I,int).reshape(-1,3),a=np.zeros(len(P)) if col is None else col)
def one(n,b): W=np.zeros((n,len(names))); W[:,B(b)]=1; return W
SW=[names.index(n[:-2]+('_r' if n.endswith('_l') else '_l')) if n[-2:] in('_l','_r') else i for i,n in enumerate(names)]
def mirror(p): q=dict(p); q['P']=p['P']*[-1,1,1]; q['N']=p['N']*[-1,1,1]; q['W']=p['W'][:,SW]; q['I']=p['I'][:,::-1]; return q
def body(P,F,uv,L,W,N):   # corners -> vertices; the other half with the same texture places
    key=np.concatenate([F.reshape(-1,1),np.round(uv.reshape(-1,2)*8192)],1).astype(np.int64); _,fi,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); v=F.reshape(-1)[fi]; lab=np.repeat(L,3)[fi]; n=N[v]; h=part(P[v],n,uv.reshape(-1,2)[fi],0,W[v],inv.reshape(-1,3),furlen(P[v],lab,n)); return [h,mirror(h)]
def eye(seg,rng,r,out=0.):
    ax=unitv(np.array(w2.EAX,float)); e1=unitv(np.cross([0,1,0],ax)); e2=np.cross(ax,e1); c=np.array(w2.EYE)+ax*out; A=np.linspace(0,np.radians(112),rng+1)[1:]; P=[ax]; uv=[(.25,.75)]
    for a in A:
        for s in range(seg): t=TAU*s/seg; d=ax*np.cos(a)+(e1*np.cos(t)+e2*np.sin(t))*np.sin(a); P.append(d); uv.append((.25+.24*a/np.pi*np.cos(t),.75+.24*a/np.pi*np.sin(t)))
    I=[(0,1+s,1+(s+1)%seg) for s in range(seg)]
    for q in range(rng-1):
        for s in range(seg): a,b=1+q*seg+s,1+q*seg+(s+1)%seg; I+=[(a,a+seg,b+seg),(a,b+seg,b)]
    P=np.array(P); return part(c+P*r,P,uv,2,one(len(P),'head'),I)
def cone(base,d,l,r,seg,rows,uvb,bone,bend=None,flat=1.):   # tooth or claw: base centre, direction, length, radius; uv box
    d=unitv(np.asarray(d,float)); e1=unitv(np.cross(d,[0,0,1] if abs(d[2])<.9 else [0,1,0])); e2=np.cross(d,e1); P=[];uv=[];N=[]; u0,v0,u1,v1=uvb; bend=np.zeros(3) if bend is None else np.asarray(bend,float)
    for k in range(rows):
        t=k/rows; w=r*(1-t)**.75
        for s in range(seg): a=TAU*s/seg; q=e1*np.cos(a)*flat+e2*np.sin(a); P.append(base+d*l*t+bend*t*t+q*w); N.append(unitv(q+d*.25)); uv.append((u0+(u1-u0)*(s+.5)/seg,v0+(v1-v0)*t))
    P.append(base+d*l+bend); N.append(d); uv.append(((u0+u1)/2,v1)); I=[]
    for k in range(rows-1):
        for s in range(seg): a,b=k*seg+s,k*seg+(s+1)%seg; I+=[(a,b,b+seg),(a,b+seg,a+seg)]
    I+=[((rows-1)*seg+s,(rows-1)*seg+(s+1)%seg,rows*seg) for s in range(seg)]; P=np.array(P); I=np.array(I); n=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); flip=(n*np.array(N)[I].mean(1)).sum()<0; return part(P,N,uv,2,one(len(P),bone),I[:,::-1] if flip else I)
def halfwidth(sf,y,z): X=np.linspace(0,.06,121); d=sf.d(np.stack([X,np.full(121,y),np.full(121,z)],1)); i=np.where(d<0)[0]; return X[i[-1]] if len(i) else 0.
IV=(.54,.04,.96,.44); CL=(.04,.04,.44,.44)
def teeth(sf,lod):
    r=[]; ulip=lambda z: float(w2.pch(np.array([min(z,.70)]),w2.UPL)[0,0]) if np.ndim(w2.pch(np.array([.6]),w2.UPL))==2 else float(w2.pch(np.array([min(z,.70)]),w2.UPL)); llip=lambda z: ulip(z)-(z-.548)*np.tan(w2.JO)-.0012
    up=lambda z,ins: np.array([max(.004,halfwidth(sf,ulip(z)+.004,z)-ins),ulip(z)+.0035,z]); lo=lambda z,ins: np.array([max(.004,halfwidth(sf,llip(z)-.004,z)-ins),llip(z)-.0035,z]); s,q=(6,3) if lod==0 else (3,1)
    r+=[cone(up(.6465,.0055),(.10,-1,.10),.0225,.0036,s,q,IV,'head',(0,-.001,-.004)),cone(lo(.6400,.0050),(.12,1,.16),.0205,.0032,s,q,IV,'mouth',(0,.001,-.003))]
    if lod==0:
        for z,h in((.632,.0065),(.620,.0085),(.607,.0100),(.594,.0110)): r.append(cone(up(z,.0052),(.05,-1,0),h+.004,.0052,4,1,IV,'head',flat=.45))
        for z,h in((.626,.0060),(.614,.0080),(.601,.0095),(.589,.0100)): r.append(cone(lo(z,.0052),(.05,1,0),h+.004,.0050,4,1,IV,'mouth',flat=.45))
        zu=.6595
        for i,(x,h) in enumerate(((.0022,.0062),(.0064,.0066),(.0104,.0078))): r.append(cone(np.array([x,ulip(zu)+.0030,zu+.0015-.0016*i*i*.5]),(.02,-1,.10),h+.003,.0022,4,1,IV,'head')); r.append(cone(np.array([x*.92,llip(.654)-.0030,.6545-.0016*i*i*.5]),(.02,1,.22),h*.85+.003,.0020,4,1,IV,'mouth'))
    return r,llip
def tongue(sf,llip):
    n,m=7,4; P=[];uv=[]; Z=np.linspace(.572,.6475,n)
    for i,z in enumerate(Z):
        t=i/(n-1); hw=(.0135*(1-.18*t))*(1-max(0,(t-.80)/.2)**2*.55)
        for k in range(m+1): u=k/m; P.append((hw*u,llip(z)+.0015+.0030*np.sin(t*2.6)-.0045*u**2.2-.0010*(1-min(1,u*3)),z)); uv.append((.75+.19*u*(1 if 1 else 0),.56+.38*t))
    I=[]
    for i in range(n-1):
        for k in range(m): a=i*(m+1)+k; I+=[(a,a+m+1,a+m+2),(a,a+m+2,a+1)]
    P=np.array(P); I=np.array(I); N=vnorm(P,I); N=N if N[:,1].mean()>0 else -N; g=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]); I=I if g[:,1].mean()>0 else I[:,::-1]; N[P[:,0]<1e-9,0]=0; return part(P,unitv(N),uv,2,one(len(P),'mouth'),I)
def claws(sf,lod):
    r=[]
    for (c,yaw,s,bone) in(((.092,0,.330),.05,1.,'front_leg_foot_l'),((.090,0,-.372),.03,.93,'back_leg_foot_l')):
        for lx,lz in((-.0265,.017),(-.0112,.034),(.0112,.034),(.0265,.017)):
            ca,sa=np.cos(yaw),np.sin(yaw); X=lambda a,b: np.array([c[0]+(a*ca+b*sa)*s,0,c[2]+(-a*sa+b*ca)*s]); q=np.linspace(0,.05,101); L=X(lx,lz)+np.outer(q,[sa+.10*np.sign(lx)*abs(lx)/.03,0,ca])+[0,.0125,0]; d=sf.d(L); i=np.where(d<0)[0]; e=L[i[-1]] if len(i) else L[0]; r.append(cone(e+np.array([0,.0005,-.0035]),(0,-.42,1),.0145,.0030,4 if lod==0 else 3,2 if lod==0 else 1,CL,bone,(0,-.0035,0)))
    return r
# ---- fur cards
def cards(P,F,N,W,L,sf,col,lod,rs):   # P,F: half body of level 0; col: colour of the coat at the vertices
    a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]]; ar=np.linalg.norm(np.cross(b-a,c-a),axis=1)/2; f=rs.choice(len(F),60000,p=ar/ar.sum()); u=rs.rand(60000,2); u=np.where((u.sum(1)>1)[:,None],1-u,u); bc=np.stack([1-u.sum(1),u[:,0],u[:,1]],1); Q=(P[F[f]]*bc[...,None]).sum(1); lab=L[f]; n=unitv((N[F[f]]*bc[...,None]).sum(1)); w=(W[F[f]]*bc[...,None]).sum(1); cc=(col[F[f]]*bc[...,None]).sum(1); x,y,z=Q.T
    ln=np.zeros(len(Q)); sp=np.full(len(Q),1.); wd=np.full(len(Q),.050); lift=np.full(len(Q),.28)
    def reg(m,l,s,ww,lf):
        k=m&(ln==0); ln[k]=l; sp[k]=s; wd[k]=ww; lift[k]=lf
    tr=(lab==0); reg((lab==4),.062,.030,.040,.26); reg(tr&(z<-.335)&(y>.52),.060,.034,.044,.26); reg((lab<=1)&(z>.375)&(z<.497)&(y>.545)&(y<.80)&(x>.045),.088,.040,.062,.30); reg((lab<=1)&(z>.455)&(z<.505)&(y>.665)&(y<.775)&(x>.06),.052,.030,.044,.36); reg((lab<=1)&(z>.34)&(y>.415)&(y<.665)&(n[:,2]>-.2),.082,.041,.060,.27); reg((lab<=1)&(z>.12)&(z<.475)&(n[:,1]>.55)&(y>.70),.068,.040,.056,.22); reg(tr&(z>.20)&(z<=.375)&(y>.53)&(y<.74),.078,.052,.060,.20)
    reg(tr&(y<.425)&(z<.26)&(z>-.16)&(n[:,1]<-.35),.046,.036,.050,.34); reg(tr&(z>-.20)&(z<-.10)&(y<.50)&(y>.40)&(n[:,1]<.2),.046,.036,.046,.30); reg(tr&(z<-.28)&(y<.52)&(y>.33)&(n[:,2]<-.25),.048,.032,.044,.26); reg((lab==2)&(y>.27)&(n[:,2]<-.45),.034,.026,.032,.26); reg((lab==3)&(y>.26)&(n[:,2]<-.45)&(z>-.36),.036,.026,.034,.24)
    k=np.where(ln>0)[0]; keep=[]; cell={}; gs=.03
    for i in k:   # even spacing
        s=sp[i]*(1.0 if lod==0 else 1.42); g=tuple((Q[i]//gs).astype(int)); ok=True
        for dx in(-2,-1,0,1,2):
            for dy in(-2,-1,0,1,2):
                for dz in(-2,-1,0,1,2):
                    for j in cell.get((g[0]+dx,g[1]+dy,g[2]+dz),()):
                        if ((Q[i]-Q[j])**2).sum()<s*s: ok=False
        if ok: keep.append(i); cell.setdefault(g,[]).append(i)
    out=[]; lum=cc.mean(1)
    for i in keep:
        D=CT.flow(Q[i][None],np.array([lab[i]]))[0]; d=unitv(D-n[i]*(D@n[i])); side=unitv(np.cross(n[i],d)); rot=rs.uniform(-.22,.22); d,side=d*np.cos(rot)+side*np.sin(rot),side*np.cos(rot)-d*np.sin(rot); l=ln[i]*rs.uniform(.82,1.18)*(1 if lod==0 else 1.12); ww=wd[i]*rs.uniform(.85,1.12)*(1 if lod==0 else 1.35); lf=lift[i]; segs=2 if lod==0 else 1; rt=Q[i]+n[i]*.004-d*.012
        t4=lab[i]==4 and ((.62-y[i])/.36>.66); cls=3 if t4 else 0 if lum[i]<74 else 1 if lum[i]<118 else 2; v=rs.randint(4); u0,u1=(v+.03)/4,(v+.97)/4; vb,vt=(3-cls+.02)/4,(3-cls+.97)/4; u0,u1=(u1,u0) if rs.rand()<.5 else (u0,u1); PP=[];UV=[]
        for s in range(segs+1):
            t=s/segs; h=l*(lf*(t if segs==1 else t*(1.75-.75*t))); p=rt+d*l*t+n[i]*h+np.array([0,-.16,0])*l*t*t; q=side*ww*.5*(1.-.10*t); PP+=[p-q,p+q]; UV+=[(u0,vb+(vt-vb)*t),(u1,vb+(vt-vb)*t)]
        I=[]; [I.extend([(2*s,2*s+1,2*s+3),(2*s,2*s+3,2*s+2)]) for s in range(segs)]; PP=np.array(PP); I=np.array(I); g=np.cross(PP[I[0,1]]-PP[I[0,0]],PP[I[0,2]]-PP[I[0,0]]); I=I if g@n[i]>0 else I[:,::-1]; nn=unitv(n[i]*1.+np.array([0,.12,0])); out.append(part(PP,np.repeat(nn[None],len(PP),0),UV,1,np.repeat(w[i][None],len(PP),0),I))
    print('cards',lod,len(out),'per half'); return out
def join(parts):
    o=0; I=[]; 
    for p in parts: I.append(p['I']+o); o+=len(p['P'])
    c=lambda k: np.concatenate([p[k] for p in parts]); return dict(P=c('P'),N=c('N'),uv=c('uv'),lay=c('lay'),W=c('W'),a=c('a'),I=np.concatenate(I))
def write(r,k,m):
    W=m['W']; top=np.argsort(-W,1)[:,:4]; ww=np.take_along_axis(W,top,1); ww[ww<.02]=0; ww/=ww.sum(1,keepdims=True); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); fl=np.clip(m['a']/.06,0,1); fl=np.where(m['lay']>0,0,fl); r.update({f'pos{k}':(m['P']+SHIFT).astype(np.float32),f'nrm{k}':unitv(m['N']).astype(np.float32),f'uv{k}':m['uv'].astype(np.float32),f'lay{k}':m['lay'].astype(np.uint8),f'col{k}':np.concatenate([np.ones((len(fl),3)),fl[:,None]],1).astype(np.float32),f'ji{k}':top.astype(np.uint8),f'jw{k}':q.astype(np.uint8),f'idx{k}':m['I'].astype(np.uint32).ravel()}); print('level',k,'triangles',len(m['I']),'vertices',len(m['P']),'box',m['P'].min(0).round(3),m['P'].max(0).round(3))
def build():
    rs=np.random.RandomState(5); z=np.load(S+'work/h0uv.npz'); P,F,uv,L=z['P'],z['F'],z['uv'],z['L']; v=np.load(S+'work/half.npz'); sf=Surf(v['D'],v['o'],float(v['h'])); w=np.load(S+'work/w0.npz'); W=w['W'][:len(P)]; fixn=lambda P,N: unitv(np.where((np.abs(P[:,:1])<1e-6)*np.array([[1,0,0]],bool),0,N)); N0=fixn(P,sf.n(P)); co=np.load(S+'work/coat.npz')['a']*255; r={}
    pu=np.zeros((len(P),2)); pu[F.reshape(-1)]=uv.reshape(-1,2); cv=co[np.clip(((1-pu[:,1])*1024).astype(int),0,1023),np.clip((pu[:,0]*1024).astype(int),0,1023)]; cv=ni.gaussian_filter1d(cv,0) if 0 else cv; ld=np.load(S+'work/lod.npz')
    for k in range(3):
        if k==0: h=body(P,F,uv,L,W,N0)
        else:
            Pk,Fk,uk,Lk=[ld[f'{q}{k}'] for q in('P','F','uv','L')]; fi,bc,d=nearest(P,F,Pk); Wk=(W[F[fi]]*bc[...,None]).sum(1); Wk/=Wk.sum(1,keepdims=True); full=np.concatenate([Pk,Pk*[-1,1,1]]); m=np.where(np.abs(Pk[:,0])<1e-7,np.arange(len(Pk)),np.arange(len(Pk))+len(Pk)); nk=vnorm(full,np.concatenate([Fk,m[Fk][:,::-1]]))[:len(Pk)]; nk=fixn(Pk,unitv(nk+.35*sf.n(Pk))); h=body(Pk,Fk,uk,Lk,Wk,nk); print('level',k,'weights taken over at most',d.max().round(4),'m away')
        ex=[]
        if k<2:
            ex.append(eye(12,5,w2.ER*.985) if k==0 else eye(6,2,w2.ER*1.05,.0015)); t,ll=teeth(sf,k); ex+=t+claws(sf,k)
            if k==0: ex.append(tongue(sf,ll))
            ex+=cards(P,F,N0,W,L,sf,cv,k,rs); n0=sum(len(e['I']) for e in ex)*2; print('extra triangles',n0)
        write(r,k,join(h+ex+[mirror(e) for e in ex]))
    return r,w['P'],w['F'],w['W']
def movements(P0,W):
    r={}; A={**{c:make(g) for c,g in GAITS.items()},**acts(P0,W)}
    for c,k in A.items(): r['q_'+c]=np.round(k['q']*32767).astype(np.int16); r['h_'+c]=(k['h']+SHIFT).astype(np.float32); r['f_'+c]=np.float32(k['fps']); r['tb_'+c]=np.zeros(0,np.int32); r['tv_'+c]=np.zeros((len(k['q']),0,3),np.float32)
    return r,A
if __name__=='__main__':
    os.makedirs(S+'out/char',exist_ok=True); r,P0,F0,W0=build(); c,A=movements(P0,W0); np.savez_compressed(S+'out/char/wolf.npz',**r,**c,names=np.array(names),par=np.array(par),J=J+np.where(np.arange(len(J))[:,None]>0,SHIFT,0)); print('saved',os.path.getsize(S+'out/char/wolf.npz')//1024,'KB')
