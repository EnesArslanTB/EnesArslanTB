# Krater takimi: sealed canvas suit, copper helmet, chest box, hoses, cylinders, gauntlets, boots
from wparts import *
SUIT,GEAR=4,5
# places of the materials in the gear picture (x0,y0,x1,y1)
CU=(0,0,.5,.5); CU2=(0,.5,.25,.75); BRASS=(.5,0,.75,.25); STEEL=(.75,0,1,.25); RUB=(.5,.25,.75,.5); LEA=(.75,.25,1,.5); GLASS=(.75,.5,.875,.625); DIAL=(.875,.5,1,.625); PLATE=(.75,.625,1,.75); HOSE=(.5,.5,.75,.75); GLOVE=(0,.75,.25,1); BOOT=(.25,.5,.5,1.); PAINT=(.5,.75,.75,1.); STRAP=(.75,.75,1.,.8125)
HC=JB[bi('head')]+np.array([0,.098,.008]); SP=bw(spine_03=.85,neck_01=.15); HD=bw(head=.55,neck_01=.45); CH=bw(spine_03=.6,spine_02=.4)
def calm(P,F):
    fa=np.array(F); n=len(P); c=np.zeros(n); 
    def avg(X): g=np.zeros_like(X); c=np.zeros(n); [(np.add.at(g,fa[:,a],X[fa[:,b]]),np.add.at(c,fa[:,a],1)) for a,b in((0,1),(1,2),(2,3),(3,0),(1,0),(2,1),(3,2),(0,3))]; return g/np.maximum(c,1)[:,None]
    r=np.linalg.norm(avg(P)-P,axis=1); k=np.clip((r-.0012)/.0035,0,1); k=avg(np.repeat(k[:,None],1,1))[:,0]*.9+.06
    for _ in range(4): P=P+(avg(P)-P)*np.clip(k,0,.75)[:,None]
    return P
def suit():
    s=np.load(OUT+'suit_sim.npz',allow_pickle=True); P=s['X']; F=[list(f) for f in s['F']]; P=calm(P,F); bv=BVHTree.FromPolygons([tuple(p) for p in PM],[tuple(map(int,f)) for f in TM]); W,D=bary(bv,PM,TM,WM,P); W=smooth_w(W,F,len(P),9); return P,F,W
def cut(P,F,W,keep): F=[f for f in F if keep[f].all()]; u=np.unique(np.concatenate(F)); m=np.full(len(P),-1); m[u]=np.arange(len(u)); return P[u],[[int(m[i]) for i in f] for f in F],W[u]
def suit_uv(P,F,W):  # cylinder charts per limb, metres * 1.35 so that the weave stays even; per vertex with seams at the inside
    U=np.zeros((len(P),2)); k=1.35; g=lambda *q: W[:,[i for i,x in enumerate(NM) if x.startswith(q)]].sum(1)
    part=np.zeros(len(P),int)
    for i,q in enumerate('lr'):
        A,B=JB[bi('upperarm_'+q)],JB[bi('hand_'+q)]; ax=nrm(B-A); m=sum(W[:,bi(n+q)] for n in('upperarm_','lowerarm_','hand_'))>.5; v=P-A; t=v@ax; e1=nrm(np.cross(ax,(0,0,1.))); e2=np.cross(ax,e1); a=np.arctan2(v@e1,v@e2); U[m]=np.stack([a[m]*.075*k,t[m]*k],1); part[m]=1+i
        m=(sum(W[:,bi(n+q)] for n in('thigh_','calf_','foot_','ball_'))>.5); c=JB[bi('thigh_'+q)]; a=np.arctan2(P[:,0]-c[0],P[:,2]-c[2]); U[m]=np.stack([a[m]*.10*k+.31*i,P[m,1]*k],1); part[m]=3+i
    m=part==0; a=np.arctan2(P[:,0],P[:,2]+.03); U[m]=np.stack([a[m]*.17*k,P[m,1]*k],1); return U,part
def uv_corners(P,F,U,part):  # opens the wrap of every cylinder
    span={0:2*np.pi*.17*1.35,1:2*np.pi*.075*1.35,2:2*np.pi*.075*1.35,3:2*np.pi*.10*1.35,4:2*np.pi*.10*1.35}; r=[]
    for f in F:
        p=part[f[0]]; u=U[f].copy(); s=span[p]; d=u[:,0]-u[0,0]; u[:,0]-=np.round(d/s)*s; r.append(u)
    return np.concatenate(r)
class Mix(Parts):  # parts may bring uv per vertex or per corner
    def add(s,P,F,U,lay,W,flip=False):
        U=np.asarray(U,float); nc=sum(len(f) for f in F)
        if len(U)==len(P) and len(U)!=nc: U=np.concatenate([U[f] for f in F])
        F2=[f[::-1] for f in F] if flip else F
        if flip: k=0; q=[]; 
        if flip:
            for f in F: q.append(U[k:k+len(f)][::-1]); k+=len(f)
            U=np.concatenate(q)
        P=np.asarray(P,float); W=np.asarray(W,float); W=np.repeat(W[None],len(P),0) if W.ndim==1 else W; s.P.append(P); s.F+=[[int(i)+s.n for i in f] for f in F2]; s.U.append(U); s.L+=[lay]*len(F); s.W.append(W); s.n+=len(P); return s
def bolts(K,pts,ns,r,h,W,rect=BRASS):
    for p,n in zip(pts,ns): K.add(*lathe([(r,-.002),(r,h*.7),(r*.7,h),(0.0004,h)],7,rect,p,n,up=(0,1,.3)),GEAR,W)
def body():
    P,F,W=suit(); hd=W[:,[i for i,x in enumerate(NM) if x.startswith(('hand','index','middle','ring','pinky','thumb'))]].sum(1); keep=(P[:,1]<1.545)&(hd<.62)&(P[:,1]>.215)
    for q in 'lr': B=JB[bi('hand_'+q)]; ax=nrm(B-JB[bi('lowerarm_'+q)]); keep&=~(((P-B)@ax>-.040)&((P[:,0]>0)==(q=='l'))&(np.abs(P[:,0])>.4))  # the sleeve ends inside the glove's cuff
    Ps,Fs,Ws=cut(P,F,W,keep); U,part=suit_uv(Ps,Fs,Ws); K=Mix(); K.add(Ps,Fs,uv_corners(Ps,Fs,U,part),SUIT,Ws); S0=Surf(P,F)
    # belt and harness
    def ring(y,n=64,z0=-.03):
        q=[S0.cast((0,y,z0),(np.sin(a),0,np.cos(a))) for a in np.linspace(0,2*np.pi,n+1)]; return relax([a for a,_ in q],3),[nrm(b*[1,.2,1]) for _,b in q]
    p,n=ring(1.082); wb=lambda p: smooth_w(bary(S0.bv,P,F,W,p)[0],[[i,i+1] for i in range(len(p)-1)],len(p),2)
    def strap(p,n,w,h,rect=STRAP,lay=GEAR):
        a,f,u=ribbon(np.asarray(p)+np.asarray(n)*.002,n,w,h,rect); K.add(a,f,u,lay,np.repeat(wb(np.asarray(p)),6,0))
    strap(p,n,.052,.006); y=1.082; fz=S0.cast((0,y,-.03),(0,0,1))[0][2]; K.add(*box((0,y,fz+.009),np.eye(3),(.062,.058,.008),BRASS,.003),GEAR,bw(pelvis=.4,spine_01=.6)); K.add(*box((0,y,fz+.014),np.eye(3),(.030,.034,.006),STEEL,.002),GEAR,bw(pelvis=.4,spine_01=.6))
    for sx in(-1,1):
        q=[]; m=[]
        for t in np.linspace(np.radians(-62),np.radians(236),58):
            a,b=S0.cast((sx*(.088+.012*np.sin(t)),1.30,-.035),(0,np.sin(t),np.cos(t)))
            if a is not None and a[1]>1.085: q.append(a); m.append(b)
        strap(relax(q,4),relax(m,4),.036,.004)
    # pouch and tool on the belt
    for a,(w,h,z) in((1.15,(.075,.10,.036)),(2.35,(.10,.085,.04)),(-2.2,(.085,.11,.036))):
        c,nn=S0.cast((0,1.03,-.03),(np.sin(a),0,np.cos(a))); nn=nrm(nn*[1,0,1]); R=frame(nn); K.add(*box(c+nn*(z/2+.002),R,(w,h,z),LEA,.009),GEAR,wb(c[None])[0]); K.add(*box(c+nn*(z/2+.006)+[0,h*.24,0],R,(w+.006,h*.5,z+.008),LEA,.008),GEAR,wb(c[None])[0]); K.add(*lathe([(.007,0),(.007,.004),(.0004,.005)],8,BRASS,c+nn*(z+.008)+[0,h*.06,0],nn),GEAR,wb(c[None])[0])
    # chest box with dial, valve and plate
    cz=max(S0.cast((x,1.285,0),(0,0,1))[0][2] for x in(-.07,0,.07))+.030; o=np.array([0,1.262,cz]); R=frame((0,.10,1)); K.add(*box(o,R,(.205,.142,.070),PAINT,.010),GEAR,CH); K.add(*box(o+R@np.array([0,.0,.037]),R,(.180,.118,.006),STEEL,.003),GEAR,CH)
    fr=lambda x,y,z=.040: o+R@np.array([x,y,z]); K.add(*lathe([(.034,0),(.034,.011),(.030,.013),(.029,.009)],22,BRASS,fr(-.046,.018),R[:,2],up=R[:,1]),GEAR,CH); K.add(*disc(fr(-.046,.018,.0485),R,.0295,DIAL),GEAR,CH); K.add(*lathe([(.010,0),(.010,.010),(.024,.012),(.026,.020),(.022,.026),(.0004,.027)],12,BRASS,fr(.044,.022),R[:,2]),GEAR,CH); K.add(*box(fr(.044,-.034,.001),R,(.074,.026,.004),PLATE,.0015),GEAR,CH)
    for x in(-.066,-.046,-.026): K.add(*lathe([(.006,0),(.006,.012),(.0004,.013)],8,STEEL,fr(x,-.036),R[:,2]),GEAR,CH)
    bolts(K,[fr(x,y,.040) for x in(-.084,.084) for y in(-.052,.052)],[R[:,2]]*4,.0045,.004,CH)
    for sx in(-1,1): K.add(*box(o+R@np.array([sx*.108,.02,-.012]),R,(.016,.05,.030),BRASS,.004),GEAR,CH)
    # cylinders on the back
    bz=min(S0.cast((x,yy,0),(0,0,-1))[0][2] for x in(-.06,.06) for yy in(1.16,1.38))-.058; BK=bw(spine_03=.55,spine_02=.45)
    for sx in(-1,1):
        c=np.array([sx*.062,1.045,bz]); K.add(*lathe([(.0004,0),(.030,.004),(.047,.016),(.053,.035),(.053,.345),(.047,.368),(.030,.384),(.016,.390),(.016,.412),(.0004,.413)],20,PAINT,c),GEAR,BK); K.add(*lathe([(.019,0),(.019,.016),(.010,.020),(.010,.034),(.0004,.035)],10,BRASS,c+[0,.408,0]),GEAR,BK); K.add(*lathe([(.0125,0),(.0125,.030),(.0004,.032)],9,BRASS,c+[0,.426,0],(sx,0,0)),GEAR,BK)
        for yy in(.075,.285): K.add(*lathe([(.0545,0),(.0565,.002),(.0565,.024),(.0545,.026)],20,STEEL,c+[0,yy,0]),GEAR,BK)
    for yy in(1.13,1.34): K.add(*box((0,yy,bz+.038),np.eye(3),(.15,.030,.030),STEEL,.004),GEAR,BK)
    K.add(*box((0,1.235,bz+.050),np.eye(3),(.175,.30,.014),LEA,.006),GEAR,BK)
    # wrist rings
    for q in 'lr':
        A,B=JB[bi('lowerarm_'+q)],JB[bi('hand_'+q)]; ax=nrm(B-A); w=bw(**{'lowerarm_'+q:.7,'hand_'+q:.3}); K.add(*lathe([(.040,-.012),(.0465,-.010),(.0465,.010),(.040,.012)],20,BRASS,B-ax*.030,ax,sx=.94,sz=1.04),GEAR,w)
    return K,S0
def disc(o,R,r,rect,n=24,dome=0.,rings=1):
    P=[np.asarray(o)+R[:,2]*dome]; U=[((rect[0]+rect[2])/2,1-(rect[1]+rect[3])/2)]; F=[]
    for q in range(1,rings+1):
        f=q/rings
        for i in range(n): a=2*np.pi*i/n; P.append(np.asarray(o)+R@np.array([np.cos(a)*r*f,np.sin(a)*r*f,dome*(1-f*f)])); U.append(((rect[0]+rect[2])/2+np.cos(a)*f*.49*(rect[2]-rect[0]),1-((rect[1]+rect[3])/2-np.sin(a)*f*.49*(rect[3]-rect[1]))))
    for i in range(n): F.append([0,1+i,1+(i+1)%n])
    for q in range(rings-1):
        for i in range(n): a=1+q*n; F.append([a+i,a+n+i,a+n+(i+1)%n,a+(i+1)%n])
    return np.array(P),F,np.array(U)
def helmet(S0):
    K=Mix(); C=HC; rx,ry,rz=.140,.158,.152; DM=lambda di: C+di*(1/np.sqrt((di[0]/rx)**2+(di[1]/ry)**2+(di[2]/rz)**2))
    prof=[]; n=20
    for i in range(n+1): a=np.radians(-46+136*i/n); prof.append((np.cos(a),np.sin(a)))
    P,F,U=lathe([(max(r,.002)*rx,h*ry) for r,h in prof],36,CU,C,sz=rz/rx); K.add(P,F,U,GEAR,HD); low=C[1]+ry*np.sin(np.radians(-46)); rb=np.cos(np.radians(-46))
    K.add(*lathe([(rb*rx+.001,-.004),(rb*rx+.013,-.002),(rb*rx+.013,.014),(rb*rx+.001,.018)],36,BRASS,(C[0],low,C[2]),sz=(rb*rz+.006)/(rb*rx+.006)),GEAR,HD)
    def port(di,r,ring,W=HD,bars=0,nb=8,lift=0.):
        di=nrm(np.array(di,float)); p=DM(di); nn=nrm(di/np.array([rx,ry,rz])**2); R=frame(nn); base=p-nn*(r*r/(2*.145)+.004-lift); K.add(*lathe([(r+ring,-.012-lift*1.4),(r+ring,.012),(r+ring*.72,.019),(r+ring*.2,.019),(r,.014),(r-.002,.004)],30,BRASS,base,nn,up=R[:,1]),GEAR,W); K.add(*disc(base+nn*(.007-lift*.2),R,r+.001,GLASS,26,.010+lift*.4,3),GEAR,W)
        for i in range(nb): a=2*np.pi*(i+.5)/nb; q=base+R@np.array([np.cos(a)*(r+ring*.55),np.sin(a)*(r+ring*.55),.018]); bolts(K,[q],[nn],.0052,.006,W,CU2)
        for b in range(bars): x=(b-(bars-1)/2)*r*.62; h=np.sqrt(max(0,r*r-x*x)); K.add(*tube([base+R@np.array([x,y,.020+.010*(1-(y/h)**2)]) for y in np.linspace(-h-.004,h+.004,9)],.0032,6,BRASS),GEAR,W)
        return base,R
    fp,fR=port((0,-.06,1),.073,.017,nb=10,lift=.011); port((1,.05,.22),.036,.012); port((-1,.05,.22),.036,.012); port((0,.80,.62),.024,.010,nb=6)
    # keel over the crown
    a=np.radians(np.linspace(62,196,22)); q=np.array([DM(np.array([0,np.sin(t),np.cos(t)])) for t in a]); nn=np.array([nrm((v-C)/np.array([rx,ry,rz])**2) for v in q]); K.add(*ribbon(q-nn*.001,nn,.013,.016,CU2),GEAR,HD); bolts(K,[v+np.array([sx*.013,0,0]) for v in q[2:-1:3] for sx in(-1,1)],[m for m in nn[2:-1:3] for _ in(0,1)],.0036,.003,HD,CU2)
    # collar plate resting on the shoulders
    m=72; prof=[]; top=low-.004; r0x,r0z=rb*rx+.012,rb*rz+.012; P=[];U=[];F=[]; rows=8
    for j in range(rows+1):
        t=j/rows
        for i in range(m+1):
            a=2*np.pi*i/m; s,c=np.sin(a),np.cos(a); ex=.196-.030*abs(c)**2; ez=.150+.018*(c>0)*c+.020*(c<0)*-c; X=r0x+(ex-r0x)*t**.9; Z=r0z+(ez-r0z)*t**.9; p=np.array([C[0]+X*s,0,C[2]-.012*t+Z*c]); h,_=S0.cast((p[0],p[1]+1.2,p[2]),(0,1,0),1.) ; hy=h[1] if h is not None else 1.42; y=top-.002 if j==0 else max(hy+.016+.010*(c<-.2),top-.135*t**1.35-.0); y=min(y,top-.003*j); P.append((p[0],y,p[2])); U.append((CU[0]+(CU[2]-CU[0])*i/m,1-(CU[1]+.18*t)))
    P=np.array(P)
    for _ in range(3):
        G=P.reshape(rows+1,m+1,3); y=G[...,1]; y[1:]=(np.roll(y[1:,:-1],1,1)+np.roll(y[1:,:-1],-1,1)+2*y[1:,:-1])[:,list(range(m))+[0]]/4
    for j in range(rows):
        for i in range(m): a=j*(m+1)+i; F.append([a,a+m+1,a+m+2,a+1])
    bv=BVHTree.FromPolygons([tuple(p) for p in P],F); K.add(P,F,U,GEAR,SP); rim=P[-(m+1):]; ce=np.array([C[0],0,C[2]]); out=nrm((rim-ce)*[1,0,1]); K.add(*ribbon(rim+np.array([0,.001,0]),np.tile([0,1.,0],(m+1,1))*.8+out*.6,.016,.007,BRASS),GEAR,SP)
    sel=[int(round(i*m/12+m/24)) for i in range(12)]; G=P.reshape(rows+1,m+1,3); bolts(K,[G[6,i]*.55+G[7,i]*.45 for i in sel],[nrm(np.array([out[i][0]*.55,1,out[i][2]*.55])) for i in sel],.0082,.010,SP); K.add(*lathe([(r0x+.004,-.010),(r0x+.010,-.008),(r0x+.010,.006),(r0x+.002,.008)],36,BRASS,(C[0],top,C[2]),sz=(r0z+.006)/(r0x+.006)),GEAR,SP)
    # hoses: chest box -> cheeks, neck -> cylinders
    fz=S0.cast((0,1.285,0),(0,0,1))[0][2]
    for sx in(-1,1):
        di=nrm(np.array([sx*.62,-.52,.72])); e=DM(di); en=nrm(di/np.array([rx,ry,rz])**2); K.add(*lathe([(.021,-.006),(.021,.012),(.016,.014),(.016,.022)],14,BRASS,e,en),GEAR,HD); a=np.array([sx*.070,1.338,fz+.030]); K.add(*lathe([(.019,-.006),(.019,.012),(.015,.014),(.015,.020)],14,BRASS,a,(sx*.2,1,.1)),GEAR,CH)
        c=spline([a+[0,.012,0],a+[sx*.030,.055,.030],e+en*.055+[0,-.030,0],e+en*.018],14); n=len(c); r=.0145+.0022*(np.arange(n)%2); p,f,u=tube(c,r,10,HOSE); t=np.repeat(np.linspace(0,1,n),11)[:,None]; K.add(p,f,u,GEAR,(1-t)*CH[None]+t*HD[None])
        di=nrm(np.array([sx*.45,-.30,-.85])); e=DM(di); en=nrm(di/np.array([rx,ry,rz])**2); K.add(*lathe([(.018,-.006),(.018,.012),(.013,.014),(.013,.020)],12,BRASS,e,en),GEAR,HD); a=np.array([sx*.062,1.488,min(S0.cast((x,yy,0),(0,0,-1))[0][2] for x in(-.06,.06) for yy in(1.16,1.38))-.058]); BK=bw(spine_03=.55,spine_02=.45)
        c=spline([a,a+[sx*.012,.045,-.022],e+en*.050+[0,-.012,0],e+en*.016],12); n=len(c); r=.0105+.0018*(np.arange(n)%2); p,f,u=tube(c,r,9,HOSE); t=np.repeat(np.linspace(0,1,n),10)[:,None]; K.add(p,f,u,GEAR,(1-t)*BK[None]+t*HD[None])
    return K
def gloves(K):
    ok=(RM==HANDS)|((RM==ARMS)&((WM[:,bi('lowerarm_l')]+WM[:,bi('lowerarm_r')]+WM[:,bi('hand_l')]+WM[:,bi('hand_r')])>.9)); 
    for i,q in enumerate('lr'):
        A,B=JB[bi('lowerarm_'+q)],JB[bi('hand_'+q)]; ax=nrm(B-A); t=(PM-B)@ax; side=(PM[:,0]>0) if q=='l' else (PM[:,0]<0); m=ok&side&(t>-.075); F=TM[m[TM].all(1)]; u=np.unique(F); mp=np.full(len(PM),-1); mp[u]=np.arange(len(u)); o=mesh('g',PM[u],mp[F]); w=o.modifiers.new('w','WELD'); w.merge_threshold=1e-4; apply_mod(o,w); P=verts(o); nn=np.empty(len(P)*3,np.float32); o.data.vertices.foreach_get('normal',nn); nn=toG(nn.reshape(-1,3).astype(float)); t=(P-B)@ax; cuff=np.clip((-t-.012)/.05,0,1); dr=(P-B)-t[:,None]*ax; Q=P+nn*(.0042+.0*cuff)[:,None]; Q=Q+nrm(dr)*(np.maximum(0,.043+.012*cuff-np.linalg.norm(Q-B-((Q-B)@ax)[:,None]*ax,axis=1))*np.clip(cuff*2,0,1))[:,None]; F=[list(p.vertices) for p in o.data.polygons]; bv=BVHTree.FromPolygons([tuple(p) for p in PM],[tuple(map(int,f)) for f in TM[m[TM].all(1)]]); W,_=bary(bv,PM,TM[m[TM].all(1)],WM,P)
        s_=nrm(np.cross(ax,(0,1,0))); U=np.stack([GLOVE[0]+.125+np.clip((Q-B)@s_*1.0,-.12,.12),1-(GLOVE[1]+.06+np.clip(t*.75,-.05,.18))],1); K.add(Q,F,U,GEAR,W); bpy.data.objects.remove(o)
        an=nrm(np.cross(ax,s_)); 
def boots():
    P,F,W=suit(); K=Mix(); keep=(P[:,1]<.335); 
    for i,q in enumerate('lr'):
        side=P[:,0]>0 if q=='l' else P[:,0]<0; Q,G,V=cut(P,F,W,keep&side); o=mesh('b',Q,G); nn=np.empty(len(Q)*3,np.float32); o.data.vertices.foreach_get('normal',nn); nn=toG(nn.reshape(-1,3).astype(float)); bpy.data.objects.remove(o); ank=JB[bi('foot_'+q)]; shaft=np.clip((Q[:,1]-.13)/.10,0,1); X=Q+nn*(.006+.008*shaft+.0*Q[:,1:2].ravel())[:,None]; lo=X[:,1].min(); X[:,1]=np.maximum(X[:,1],lo+.016); X[:,1]+=.0-lo-.004
        c=np.array([X[:,0].mean(),0,X[:,2].mean()]); a=np.arctan2(X[:,0]-ank[0],X[:,2]-ank[2]); U=np.stack([BOOT[0]+.125+a/np.pi*.12,1-(BOOT[1]+.03+(.36-X[:,1])*1.18)],1); G2=[f for f in G if max(U[f][:,0])-min(U[f][:,0])<.12]; G3=[f for f in G if max(U[f][:,0])-min(U[f][:,0])>=.12]
        Uc=[]; 
        for f in G: u=U[f].copy(); u[:,0]=np.where(u[:,0]-u[:,0].max()<-.12,BOOT[2]-.004,u[:,0]) if u[:,0].max()-u[:,0].min()>.12 else u[:,0]; Uc.append(u)
        K.add(X,G,np.concatenate(Uc),GEAR,V)
        # sole from the outline of the foot
        low=X[X[:,1]<.05][:,[0,2]]; from_c=low.mean(0); th=np.linspace(0,2*np.pi,41); D=np.stack([np.sin(th),np.cos(th)],1); rad=np.array([max(((low-from_c)@v).max(),.02) for v in D]); prof=[]; sole=[]
        for (y,g) in((-.001,-.030),(0,.004),(.020,.007),(.028,.004),(.034,-.010)): sole.append([(from_c[0]+v[0]*(sup+g),y,from_c[1]+v[1]*(sup+g)) for v,sup in zip(D,ellip(low-from_c,D))])
        L=np.array(sole).reshape(-1,3); n=len(D); Fs=[[j*n+k,j*n+k+1,(j+1)*n+k+1,(j+1)*n+k] for j in range(4) for k in range(n-1)]; Us=np.array([(RUB[0]+.25*k/(n-1),1-(RUB[1]+.02+.05*j)) for j in range(5) for k in range(n)]); w=np.zeros((len(L),NB)); fr=np.clip((L[:,2]-JB[bi('ball_'+q)][2]+.03)/.05,0,1); w[:,bi('ball_'+q)]=fr; w[:,bi('foot_'+q)]=1-fr; K.add(L,Fs,Us,GEAR,w,flip=orient(L,Fs,np.array([from_c[0],.015,from_c[1]])))
        # copper toe cap and straps
        S1=Surf(X,G); bl=JB[bi('ball_'+q)]; P2=[];U2=[]; nu,nv=22,7
        for j in range(nv+1):
            for k in range(nu+1): az=np.radians(-72+144*k/nu); el=np.radians(4+80*j/nv); di=np.array([np.sin(az)*np.cos(el),np.sin(el),np.cos(az)*np.cos(el)]); a_,b_=S1.cast((bl[0],.035,bl[2]-.012),di,.4); P2.append(a_+di*.0045 if a_ is not None else np.array([bl[0],.05,bl[2]])); U2.append((CU2[0]+.25*k/nu,1-(CU2[1]+.25*j/nv)))
        F2=[[j*(nu+1)+k,(j+1)*(nu+1)+k,(j+1)*(nu+1)+k+1,j*(nu+1)+k+1] for j in range(nv) for k in range(nu)]; P2=np.array(P2); K.add(P2,F2,U2,GEAR,bw(**{'ball_'+q:1.}),flip=orient(P2,F2,np.array([bl[0],.02,bl[2]-.02])))
        for y,wd in((.150,.024),(.275,.026)):
            z0=JB[bi('calf_'+q)]*((y-ank[1])/(JB[bi('calf_'+q)][1]-ank[1]))+ank*(1-(y-ank[1])/(JB[bi('calf_'+q)][1]-ank[1])); h=[S1.cast((z0[0],y,z0[2]),(np.sin(a),0,np.cos(a)),.4) for a in np.linspace(0,2*np.pi,33)]; h=[(a,b) for a,b in h if a is not None]; p=relax([a for a,_ in h],2); nn=[nrm(b*[1,0,1]) for _,b in h]; K.add(*ribbon(p,nn,wd,.004,STRAP),GEAR,bw(**{'calf_'+q:.75,'foot_'+q:.25})); sd=1 if q=='l' else -1; a_,b_=S1.cast((z0[0],y,z0[2]),(sd,0,.25),.4); K.add(*box(a_+nrm(b_*[1,0,1])*.006,frame(b_*[1,0,1]),(.030,.034,.006),BRASS,.002),GEAR,bw(**{'calf_'+q:.75,'foot_'+q:.25}))
    return K
def ellip(L,D):  # support of the outline: farthest point in each direction, pulled to the real outline
    r=[]
    for v in D: t=L@v; pr=np.abs(L@np.array([-v[1],v[0]])); m=pr<.012; r.append(t[m].max() if m.any() and t[m].max()>.015 else t.max()*.8)
    r=np.array(r); return np.convolve(np.r_[r[-3:-1],r,r[1:3]],[.1,.2,.4,.2,.1],'valid')
def orient(P,F,c):
    s=0
    for f in F[::3]: a=np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]); s+=a@(P[f].mean(0)-c)
    return s<0
def build():
    reset(); K,S0=body(); H=helmet(S0); gloves(K); B=boots(); bs=lambda k: BVHTree.FromPolygons([tuple(p) for p in k.get()[0]],k.F); hb,bb,kb=bs(H),bs(B),bs(K); t=(None,6500,1500)
    sleeve('krater_kol',K,9000); finish('krater_govde',K,(17000,6500,1700),extra=(hb,bb)); finish('krater_bas',H,(9000,3200,800),extra=(kb,)); finish('krater_ayak',B,(6000,2400,600),extra=(kb,))
def look():
    reset(); C={4:simple('canvas',(.055,.125,.105),.6),5:None}
    im=bpy.data.images.load(OUT+'gear_a.png') if os.path.exists(OUT+'gear_a.png') else None
    def gm(l):
        n={4:'canvas',5:'gear',3:'yoruk'}[l]
        if not os.path.exists(OUT+n+'_a.png'): return simple(n,(.055,.125,.105) if l==4 else (.45,.25,.14),.5,0 if l==4 else .8)
        m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+n+'_a.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); q=nt.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(OUT+n+'_m.png'); q.image.colorspace_settings.name='Non-Color'; s=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0],s.inputs[0]); nt.links.new(s.outputs[0],b.inputs['Roughness']); nt.links.new(s.outputs[1],b.inputs['Metallic']); return m
    M=[gm(l) if l in(3,4,5) else simple('x',(1,0,1)) for l in range(6)]
    pz=sys.argv[sys.argv.index('look')+1:] if 'look' in sys.argv else []; c=pz[0] if pz else 'rest'; mm=mats(*pose(c,int(pz[1]) if len(pz)>1 else 0)) if c!='rest' else None
    for n in('govde','bas','ayak'):
        e=np.load(OUT+f'krater_{n}.npz'); k=0; P=e[f'pos{k}'].astype(float); 
        if mm is not None: W=np.zeros((len(P),NB)); [np.add.at(W,(np.arange(len(P)),e[f'ji{k}'][:,j]),e[f'jw{k}'][:,j]/255.) for j in range(4)]; P=lbs(P,W,mm)
        F=e[f'idx{k}'].reshape(-1,3); o=mesh(n,P,F,e[f'uv{k}']); [o.data.materials.append(m) for m in M]; o.data.polygons.foreach_set('material_index',e[f'lay{k}'][F[:,0]].astype(np.int32)); a=o.data.color_attributes.new('ao','FLOAT_COLOR','POINT'); o.data.normals_split_custom_set_from_vertices(toB(e[f'nrm{k}'].astype(float)).tolist()); o.data.update()
    sheet('krater.jpg',((22,.93,3.0),(205,.93,3.0),(28,1.45,1.35),(150,1.4,1.5)),460,640,16)
if __name__=='__main__':
    if 'build' in sys.argv: build()
    if 'look' in sys.argv: look()
