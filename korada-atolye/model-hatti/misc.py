# single pieces cut to the same body: plate armour on a quilted vest, gas mask, knitted cap
from wparts import *
from krater import Mix, disc, orient, suit, cut, bolts, CU,CU2,BRASS,STEEL,RUB,LEA,GLASS,HOSE,PAINT,STRAP,GEAR
from yoruk import NOM,FLC,DRK,sst,ripple,rs
from scipy import ndimage as nd
def loops(F):
    from collections import Counter
    E=Counter(); D={}
    for f in F:
        for a,b in zip(f,list(f[1:])+[f[0]]): E[tuple(sorted((a,b)))]+=1; D[(a,b)]=1
    nx={}
    for (a,b) in D:
        if E[tuple(sorted((a,b)))]==1: nx.setdefault(a,[]).append(b)
    out=[]
    while nx:
        a=next(iter(nx)); L=[a]; b=nx[a].pop(); 
        if not nx[a]: del nx[a]
        while b!=L[0] and b in nx:
            L.append(b); c=nx[b].pop()
            if not nx[b]: del nx[b]
            b=c
        out.append(L)
    return out
def clear(P,F,far):  # keeps the vest this far above the top and the trousers under it
    f=T0[((RG&(TORSO|LEGS))>0)[T0].all(1)]; bv=BVHTree.FromPolygons([tuple(p) for p in P0],[tuple(map(int,q)) for q in f]); E=np.array([[q[i],q[(i+1)%len(q)]] for q in F for i in range(len(q))])
    for k in range(6):
        dx=np.zeros_like(P); n=0
        for i,p in enumerate(P):
            l,nn,_,_=bv.find_nearest(Vector(p),.05)
            if l is None: continue
            l=np.array(l); nn=np.array(nn); o=np.array([p[0],0,p[2]+.03]); nn=nn if nn@o>-.2*np.linalg.norm(o) else -nn; s=(p-l)@nn
            if s<far: dx[i]=nn*(far-s); n+=1
        e=dx.copy()
        for _ in range(4): g=np.zeros_like(e); c=np.zeros(len(e)); np.add.at(g,E[:,0],e[E[:,1]]); np.add.at(g,E[:,1],e[E[:,0]]); np.add.at(c,E.ravel(),1); g/=np.maximum(c,1)[:,None]; m=np.linalg.norm(dx,axis=1,keepdims=True)>0; e=np.where(m&(np.linalg.norm(e,axis=1,keepdims=True)>np.linalg.norm(g,axis=1,keepdims=True)),e,g)
        P=P+e; print('vest out',k,n,round(float(np.linalg.norm(dx,axis=1).max()),4))
        if n<8: break
    return P
def armour():
    K=Mix(); P,F,W=suit(); arm=W[:,[i for i,x in enumerate(NM) if x.startswith(('upperarm','lowerarm','hand'))]].sum(1); keep=(P[:,1]>.985)&(P[:,1]<1.56)&(arm<.40)&(np.abs(P[:,0])<.34)&((np.hypot(P[:,0]*.86,P[:,2]+.035)>.080)|(P[:,1]<1.45)); Pv,Fv,Wv=cut(P,F,W,keep); o=mesh('v',Pv,Fv); m=o.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=7; apply_mod(o,m); Pv=verts(o); nn=np.empty(len(Pv)*3,np.float32); o.data.vertices.foreach_get('normal',nn); nn=toG(nn.reshape(-1,3).astype(float)); bpy.data.objects.remove(o); a=np.arctan2(Pv[:,0],Pv[:,2]+.03); Pv=Pv-nn*.010+nn*(.0055*np.abs(np.cos(a*13))**.7)[:,None]; Pv=clear(Pv,Fv,.009); U=np.stack([DRK[0]+.01+.48*np.abs((a/np.pi)%2-1),1-(DRK[1]+.006+.112*np.clip((1.56-Pv[:,1])/.575,0,1))],1); K.add(Pv,Fv,U,NOM,Wv); S0=Surf(Pv,Fv)
    for L in loops(Fv):
        if len(L)<16: continue
        q=Pv[L]; q=np.stack([nd.gaussian_filter1d(q[:,c],2.2,mode='wrap') for c in range(3)],1); m=max(24,int(np.linalg.norm(np.diff(np.r_[q,q[:1]],axis=0),axis=1).sum()/.012)); u=np.linspace(0,len(q),m+1); q=np.stack([np.interp(u,np.arange(len(q)+1),np.r_[q[:,c],q[:1,c]]) for c in range(3)],1); pt,ft,ut=tube(q,.0075,7,STRAP); K.add(pt,ft,ut,GEAR,smooth_w(bary(S0.bv,Pv,Fv,Wv,pt)[0],[[i,i+1] for i in range(len(pt)-1)],len(pt),1))
    wt=lambda q: smooth_w(bary(S0.bv,Pv,Fv,Wv,q)[0],[[i,i+1] for i in range(len(q)-1)],len(q),6)
    def plate(am,aw,y0,y1,off,na=22,ny=10,rect=STEEL,cutf=None,rim=True,nb=4,curl=0.,w=None):
        G=np.zeros((ny+1,na+1,3)); N=np.zeros_like(G)
        for j in range(ny+1):
            v=j/ny*2-1
            for i in range(na+1):
                u=i/na*2-1; sq=(1-.10*abs(v)**4); t=am+np.radians(aw)*u*sq; top=y1-(cutf(np.degrees(np.radians(aw)*u)) if cutf else 0); y=(y0+(top-y0)*(j/ny)); y=y+(.016*(abs(u)**4))*(1 if v<0 else -1)*abs(v); h,n=S0.cast((0,y,-.025),(np.sin(t),0,np.cos(t)),.5); 
                if h is None: h=np.array([np.sin(t)*.15,y,-.025+np.cos(t)*.12]); n=np.array([np.sin(t),0,np.cos(t)])
                G[j,i]=h; N[j,i]=n
        for c in range(3): G[...,c]=nd.gaussian_filter(G[...,c],(1.6,2.0),mode='nearest'); N[...,c]=nd.gaussian_filter(N[...,c],(2.2,2.6),mode='nearest')
        N=nrm(N); X=G+N*off
        for _ in range(4):  # no fold of the vest may come through the plate
            U_=nd.zoom(X,(3,3,1),order=1); Un=nrm(nd.zoom(N,(3,3,1),order=1)); D_=np.zeros(U_.shape[:2])
            for j in range(U_.shape[0]):
                for i in range(U_.shape[1]):
                    h,n=S0.near(U_[j,i]); n=n if n@Un[j,i]>0 else -n; D_[j,i]=max(0,off*.72-(U_[j,i]-h)@n)
            if D_.max()<.0008: break
            D3=nd.maximum_filter(D_,5)[np.round(np.linspace(0,D_.shape[0]-1,ny+1)).astype(int)][:,np.round(np.linspace(0,D_.shape[1]-1,na+1)).astype(int)]; X=X+N*np.maximum(D3,nd.gaussian_filter(D3,1.))[...,None]
        n=na+1; Q=X.reshape(-1,3); Fq=[[j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i] for j in range(ny) for i in range(na)]; Uq=np.array([(rect[0]+(rect[2]-rect[0])*(.04+.92*i/na),1-(rect[1]+(rect[3]-rect[1])*(.04+.92*(1-j/ny)))) for j in range(ny+1) for i in range(na+1)]); ww=wt(Q) if w is None else np.repeat(w[None],len(Q),0); f0=orient(Q,Fq,np.array([0,(y0+y1)/2,-.02])); K.add(Q,Fq,Uq,GEAR,ww,flip=f0)
        loop=[(0,i) for i in range(na+1)]+[(j,na) for j in range(1,ny+1)]+[(ny,i) for i in range(na-1,-1,-1)]+[(j,0) for j in range(ny-1,-1,-1)]; E=np.array([X[j,i] for j,i in loop]); En=np.array([N[j,i] for j,i in loop]); E=np.concatenate([nd.gaussian_filter1d(E[:-1],.8,axis=0,mode='wrap'),]); E=np.concatenate([E,E[:1]])
        if rim: p,f,u=tube(E+En*.0005,.0052,7,(rect[0]+.01,rect[1]+.01,rect[0]+.05,rect[3]-.01)); K.add(p,f,u,GEAR,wt(p) if w is None else np.repeat(w[None],len(p),0))
        sel=[(int(round(ny*(.12 if k<nb else .88))),int(round(na*(.07+.86*(k%nb)/(nb-1))))) for k in range(2*nb)]; ww=ww.reshape(ny+1,na+1,-1); [bolts(K,[X[j,i]],[N[j,i]],.0062,.0055,ww[j,i],BRASS) for j,i in sel]; return X,N
    ch=bw(spine_03=1.); C,_=plate(0,60,1.232,1.436,.014,26,14,cutf=lambda a: .034*np.exp(-(a/20)**2)+.03*np.clip((abs(a)-46)/14,0,1),nb=5)
    for k,(y0,y1) in enumerate(((1.155,1.245),(1.085,1.172),(1.012,1.100))): plate(0,64-2*k,y0,y1,.0115-.0018*k,24,5,nb=4)
    plate(np.pi,56,1.215,1.470,.014,24,13,cutf=lambda a: .02*np.exp(-(a/20)**2)+.03*np.clip((abs(a)-42)/14,0,1),nb=5); plate(np.pi,60,1.115,1.228,.011,22,6,nb=4)
    # shoulder guards: three overlapping plates around the upper arm
    ok=((RG&(ARMS|TORSO))>0)[T0].all(1); B=Surf(P0,T0[ok])
    for q,sg in(('l',1),('r',-1)):
        A,E_=JB[bi('upperarm_'+q)],JB[bi('lowerarm_'+q)]; ax=nrm(E_-A); L=np.linalg.norm(E_-A); up=nrm(np.array([sg*.35,1.,0])-ax*(ax@np.array([sg*.35,1.,0]))); sd=np.cross(ax,up)
        for k,(t0,t1,off) in enumerate(((.40,.66,.017),(.17,.46,.023),(-.12,.24,.031))):
            na,ny=16,6; X=np.zeros((ny+1,na+1,3)); N=np.zeros_like(X)
            for j in range(ny+1):
                t=t0+(t1-t0)*j/ny; o=A+ax*L*t
                for i in range(na+1): an=np.radians(-78+156*i/na)*(1-.10*(j/ny)**2); dr=up*np.cos(an)+sd*np.sin(an); h,_=B.cast(o,dr,.2); r=min(np.linalg.norm(h-o),.085) if h is not None else .06; X[j,i]=o+dr*(r+off+.006*np.sin(np.pi*j/ny)); N[j,i]=dr
            for c in range(3): X[...,c]=nd.gaussian_filter(X[...,c],(1.2,1.6),mode='nearest')
            n=na+1; Q=X.reshape(-1,3); Fq=[[j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i] for j in range(ny) for i in range(na)]; Uq=np.array([(STEEL[0]+.25*(.05+.9*i/na),1-(STEEL[1]+.25*(.05+.28*k+.26*j/ny))) for j in range(ny+1) for i in range(na+1)]); w=bw(**{'upperarm_'+q:.80 if k<2 else .55,'clavicle_'+q:.20 if k<2 else .45}); K.add(Q,Fq,Uq,GEAR,w,flip=orient(Q,Fq,A+ax*L*.3)); e=np.concatenate([X[-1],X[::-1,-1][1:],X[0,::-1][1:],X[1:,0]]); p,f,u=tube(e,.0046,6,(STEEL[0]+.01,STEEL[1]+.01,STEEL[0]+.05,STEEL[3]-.01)); K.add(p,f,u,GEAR,w); bolts(K,[X[ny//2,i] for i in(1,na-1)],[N[ny//2,i] for i in(1,na-1)],.006,.005,w,BRASS)
        # strap over the shoulder and under the arm
        pts=[];ns=[]
        for t in np.radians(np.linspace(38,142,20)):
            h,n=S0.cast((sg*.105,1.36,-.025),(0,np.sin(t),np.cos(t)),.4)
            if h is not None: pts.append(h); ns.append(n)
        pts=relax(np.array(pts),3); K.add(*ribbon(pts+np.array(ns)*.004,np.array(ns),.040,.005,STRAP),GEAR,np.repeat(wt(pts),6,0))
        for y in(1.17,1.06):
            pts=[];ns=[]
            for t in np.radians(np.linspace(52,128,16)): h,n=S0.cast((0,y,-.025),(sg*np.sin(t),0,np.cos(t)),.4); pts.append(h); ns.append(n)
            pts=relax(np.array(pts),3); ns=np.array(ns); K.add(*ribbon(pts+ns*.004,ns,.030,.0045,STRAP),GEAR,np.repeat(wt(pts),6,0)); i=9; K.add(*box(pts[i]+ns[i]*.010,frame(ns[i]*[1,0,1]),(.030,.036,.006),BRASS,.002),GEAR,wt(pts)[i])
    return K
def mask():
    K=Mix(); ok=(RG==FACE)[T0].all(1)&(L0[T0]<2).all(1); S0=Surf(P0,T0[((RG&(FACE|TORSO))>0)[T0].all(1)]); SA=Surf(P0,T0[((RG&(FACE|TORSO|HAIR))>0)[T0].all(1)]); C=np.array([0,1.682,-.010]); f0=nrm(np.array([0,-.14,1.])); e1=np.array([1.,0,0]); e2=nrm(np.cross(f0,e1)); e2=e2 if e2[1]>0 else -e2; nt,nf=64,16; th=np.linspace(0,2*np.pi,nt+1); lim=np.radians(1/np.sqrt((np.cos(th)/57)**2+(np.sin(th)/np.where(np.sin(th)>0,41,60))**2)); X=np.zeros((nf+1,nt+1,3)); D=np.zeros_like(X); R=np.zeros((nf+1,nt+1))
    for j in range(nf+1):
        for i in range(nt+1): ph=lim[i]*(j/nf); d_=np.cos(ph)*f0+np.sin(ph)*(np.cos(th[i])*e1+np.sin(th[i])*e2); h,_=S0.cast(C,d_,.4); D[j,i]=d_; R[j,i]=min(np.linalg.norm(h-C),.150) if h is not None else .10
    R=np.concatenate([nd.gaussian_filter(R[:,:-1],(1.6,2.2),mode=('nearest','wrap')),R[:,:1]],1); R[:,-1]=R[:,0]; v=np.linspace(0,1,nf+1)[:,None]; R=R+.012+.004*sst(1.,.7,v); X=C+D*R[...,None]; n=nt+1; Q=X.reshape(-1,3); Fq=[[j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i] for j in range(nf) for i in range(nt)]; Uq=np.array([(RUB[0]+.02+.21*i/nt,1-(RUB[1]+.135+.105*j/nf)) for j in range(nf+1) for i in range(nt+1)]); hd=bw(head=1.); K.add(Q,Fq,Uq,GEAR,hd,flip=orient(Q,Fq,C)); K.add(*tube(X[-1],.0062,7,(RUB[0]+.01,RUB[1]+.14,RUB[0]+.04,RUB[3]-.01)),GEAR,hd); S1=Surf(Q,Fq)
    for sx in(-1,1):
        h,_=S1.cast(C,(sx*.40,.13,1.),.4); nn=nrm(np.array([sx*.24,.02,1.])); r=frame(nn); o=h-nn*.006; K.add(*lathe([(.0330,-.012),(.0345,.004),(.0335,.012),(.0275,.013),(.0270,.009)],22,STEEL,o,nn,up=r[:,1]),GEAR,hd); K.add(*disc(o+nn*.0095,r,.0275,GLASS,20,.003,2),GEAR,hd)
        # exhale valve on the cheek
        h,_=S1.cast(C,(sx*.72,-.50,1.),.4); nn=nrm((h-C)); K.add(*lathe([(.018,-.004),(.018,.006),(.014,.009),(.0005,.010)],14,BRASS,h,nn),GEAR,hd)
    h,_=S1.cast(C,(0,-.50,1.),.4); nn=nrm(np.array([0,-.42,1.])); K.add(*lathe([(.030,-.012),(.030,.010),(.026,.014),(.026,.020)],20,BRASS,h,nn),GEAR,hd); K.add(*lathe([(.030,.018),(.043,.021),(.045,.026),(.045,.070),(.043,.075),(.034,.077),(.032,.072),(.0005,.072)],24,PAINT,h,nn),GEAR,hd); 
    for t in(.030,.050,.066): K.add(*lathe([(.0452,t-.002),(.0470,t),(.0452,t+.002)],24,STEEL,h,nn),GEAR,hd)
    # three straps over the hair
    for el0,el1,up in((.30,.62,1),(.02,.10,0),(-.42,-.36,0)):
        for sx in((1,) if up else (1,)):
            pts=[]
            a0=62 if not up else 0
            if up: 
                for t in np.radians(np.linspace(38,178,26)): d_=np.array([0,np.sin(t),np.cos(t)]); h,_=SA.cast(C,d_,.4); pts.append(h if h is not None else C+d_*.12)
            else:
                for t in np.radians(np.linspace(54,306,40)): k=(1-np.cos(np.radians(1)*0+t-0))/2; e=el0+(el1-el0)*k+(.10*np.sin(t/2)); d_=nrm(np.array([np.sin(t),e,np.cos(t)])); h,_=SA.cast(C,d_,.4); pts.append(h if h is not None else C+d_*.11)
            pts=nd.gaussian_filter1d(np.array(pts),1.6,axis=0); ns=nrm(pts-C); K.add(*ribbon(pts+ns*.004,ns,.020,.004,STRAP),GEAR,hd)
    return K
def cap():
    K=Mix(); SA=Surf(P0,T0[((RG&(FACE|HAIR))>0)[T0].all(1)]); C=np.array([0,1.705,-.018]); nt,nf=72,22; X=np.zeros((nf+1,nt+1)); D=np.zeros((nf+1,nt+1,3)); th=np.linspace(0,2*np.pi,nt+1)
    for j in range(nf+1):
        for i in range(nt+1): lo=np.radians(19+9*np.cos(th[i])); el=np.pi/2+(lo-np.pi/2)*(j/nf); D[j,i]=[np.sin(th[i])*np.cos(el),np.sin(el),np.cos(th[i])*np.cos(el)]; h,_=SA.cast(C,D[j,i],.4); X[j,i]=np.linalg.norm(h-C) if h is not None else .11
    X=np.concatenate([nd.gaussian_filter(nd.maximum_filter(X[:,:-1],(3,5),mode=('nearest','wrap')),(1.6,2.4),mode=('nearest','wrap')),X[:,:1]],1); X[:,-1]=X[:,0]; v=np.linspace(0,1,nf+1)[:,None]; T_=np.tile(th,(nf+1,1)); X=X+.008+.014*sst(.75,0,v)+.0016*np.cos(T_*36)*sst(.05,.4,v)+.006*(ripple(T_,v*2,4,5,(2,5),(.5,1.5))-.3)*sst(1,.6,v); P=(C+D*X[...,None]).reshape(-1,3); n=nt+1; F=[[j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i] for j in range(nf) for i in range(nt)]; U=np.array([(FLC[0]+.02+.46*i/nt,1-(FLC[1]+.05+.30*j/nf)) for j in range(nf+1) for i in range(nt+1)]); hd=bw(head=1.); K.add(P,F,U,NOM,hd,flip=orient(P,F,C))
    e=(C+D[-1]*(X[-1]+.004)[:,None]); m=14; Pt=[];Ut=[]  # turned-up cuff
    for i in range(nt+1):
        d_=D[-1,i]; ho=nrm(d_*[1,0,1]); 
        for k in range(m+1): t=k/m; pr=np.array([(0,-.004),(.006,-.010),(.013,-.006),(.016,.010),(.015,.030),(.010,.042),(.002,.044)]); x=np.interp(t*6,range(7),pr[:,0]); y=np.interp(t*6,range(7),pr[:,1]); x+=.0014*np.cos(th[i]*36)*np.sin(np.pi*t); Pt.append(e[i]+ho*x+np.array([0,y,0])); Ut.append((FLC[0]+.02+.46*i/nt,1-(FLC[1]+.37+.09*t)))
    Pt=np.array(Pt); n=m+1; Ft=[[i*n+k,(i+1)*n+k,(i+1)*n+k+1,i*n+k+1] for i in range(nt) for k in range(m)]; K.add(Pt,Ft,Ut,NOM,hd,flip=orient(Pt,Ft,np.array([0,e[:,1].mean(),-.018])) ); return K
def build():
    reset(); body=BVHTree.FromPolygons([tuple(p) for p in P0],[tuple(map(int,f)) for f in T0[((RG&(HAIR|BAGS))==0)[T0].all(1)]]); A=armour(); M=mask(); C=cap(); finish('zirh',A,(11000,3800,1000),extra=(body,)); finish('maske',M,(5000,1700,450),extra=(body,)); finish('bere',C,(3600,1200,320),extra=(body,))
def look():
    reset()
    def gm(n):
        m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+n+'_a.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); q=nt.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(OUT+n+'_m.png'); q.image.colorspace_settings.name='Non-Color'; s=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0],s.inputs[0]); nt.links.new(s.outputs[0],b.inputs['Roughness']); nt.links.new(s.outputs[1],b.inputs['Metallic']); return m
    M=[simple('x',(1,0,1))]*4+[gm(n) for n in('canvas','gear','felt','nomad')]; mm=mats(*pose('idle',0)); hero_view(lbs(P0,W0,mm),BAGS)
    for n in('zirh','maske','bere'):
        e=np.load(OUT+n+'.npz'); P=e['pos0'].astype(float); W=np.zeros((len(P),NB)); [np.add.at(W,(np.arange(len(P)),e['ji0'][:,j]),e['jw0'][:,j]/255.) for j in range(4)]; P=lbs(P,W,mm); F=e['idx0'].reshape(-1,3); o=mesh(n,P,F,e['uv0']); [o.data.materials.append(m) for m in M]; o.data.polygons.foreach_set('material_index',e['lay0'][F[:,0]].astype(np.int32)); o.data.update()
    sheet('misc.jpg',((22,1.28,1.75),(200,1.28,1.75),(20,1.62,.85),(120,1.45,1.5)),460,560,16)
if __name__=='__main__':
    if 'build' in sys.argv: build()
    if 'look' in sys.argv: look()
