# pictures of the travellers: layer 0 skin, 1 suits/boots/metal, 2 cloth and hair with cut edges
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); import pickle; from folk import *; import folk_people as fp; import weartex as wt; from weartex import noise,mixc,normal,band,grid_motif,EMBER,STEP,HORN,COLS,CK,ph
from scipy.spatial import cKDTree
_band=band
def band(w,h,g,sd): k=int(np.ceil(90/h)); return np.asarray(Image.fromarray((np.clip(_band(w*k,h*k,g,sd),0,1)*255+.5).astype(np.uint8)).resize((w,h),Image.LANCZOS)).astype(np.float32)/255
A=np.zeros((3,1024,1024,3),np.float32); AL=np.ones((3,1024,1024),np.float32); NM=np.zeros((3,1024,1024,3),np.float32); NM[...,2]=1; RO=np.full((3,1024,1024),.75,np.float32); ME=np.zeros((3,1024,1024),np.float32); SK={'a':MH+'skins/old_caucasian_female/old_lightskinned_female_diffuse.png','b':MH+'skins/middleage_caucasian_male/middleage_lightskinned_male_diffuse.png','c':MH+'skins/young_caucasian_male/young_lightskinned_male_diffuse.png'}
def put(l,r,a,n=None,ro=None,me=None,al=None):
    x0,y0,x1,y1=r; k=np.s_[y0:y1,x0:x1]; A[l][k]=np.clip(a,0,1)
    if n is not None: NM[l][k]=n
    if ro is not None: RO[l][k]=ro
    if me is not None: ME[l][k]=me
    if al is not None: AL[l][k]=al
def fan(P,F,U,old,N): return np.array([[ [*(U[i][k]*1024),*old[i][k],*P[f[k]],*N[f[k]]] for k in t] for i,f in enumerate(F) for t in [(0,j,j+1) for j in range(1,len(f)-1)]])
def lines(L,n=1024,box=None):  # distance picture to polylines in front coordinates (metres)
    x0,x1,y0,y1=box; yy,xx=np.mgrid[0:n,0:n]; gx=x0+(xx+.5)/n*(x1-x0); gy=y1-(yy+.5)/n*(y1-y0); H=np.zeros((n,n),np.float32)
    for pts,w,d in L:
        p=np.array(pts,float); q=np.concatenate([np.linspace(p[i],p[i+1],24,endpoint=False) for i in range(len(p)-1)]+[p[-1:]]); t=np.linspace(0,1,len(q)); m=(gx>q[:,0].min()-.006)&(gx<q[:,0].max()+.006)&(gy>q[:,1].min()-.006)&(gy<q[:,1].max()+.006); di,i=cKDTree(q).query(np.stack([gx[m],gy[m]],1)); H[m]=np.maximum(H[m],np.exp(-(di/w)**2)*d*np.sin(np.pi*np.clip(t[i]*.92+.04,0,1))**.5)
    return H
def front(B,n=1024):  # brows and lashes seen from the front
    EY=B['EY']; box=(-.085,.085,EY-.10,EY+.07); X=lambda p: np.stack([(p[:,0]-box[0])/(box[1]-box[0])*n,(box[3]-p[:,1])/(box[3]-box[2])*n],1); br=np.zeros((n,n)); la=np.zeros((n,n))
    for key,pic,out in(('brow',MH+'eyebrows/eyebrow009/eyebrow009.png',br),('lash',MH+'eyelashes/eyelashes01/eyelashes01.png',la)):
        im=rgba(pic)
        for P,F,U in B[key]:
            T=[(f[0],f[j],f[j+1]) for f in F for j in range(1,len(f)-1)]; V=[(u[0],u[j],u[j+1]) for u in U for j in range(1,len(u)-1)]; pic_=np.zeros((n,n,2)); cov=np.zeros((n,n)); raster((n,n),[X(P[list(t)]) for t in T],[np.array(v) for v in V],pic_,cov); m=cov>0; out[m]=np.maximum(out[m],sample(im,pic_[m])[:,3])
    return box,nd.gaussian_filter(br,1.),nd.gaussian_filter(la,.7)
def look(box,img,P): n=img.shape[0]; x=(P[...,0]-box[0])/(box[1]-box[0])*n-.5; y=(box[3]-P[...,1])/(box[3]-box[2])*n-.5; return nd.map_coordinates(img,[y,x],order=1,mode='constant')
TONE=dict(a=(.93,.83,.74),b=(.80,.675,.575),c=(.87,.755,.655)); HAIR=dict(a=(.50,.48,.46),b=(.115,.088,.068),c=(.085,.060,.045))
def skin(k):
    B=pickle.load(open(OUT+f'gezgin_{k}_bake.pkl','rb')); img=rgb(SK[k]); EY,EX,ncz=B['EY'],B['EX'],B['ncz']; box,br,la=front(B); mk=lambda w,h,sd,an: noise(h,w,6,200,sd,an)
    s=type('S',(),{})(); 
    for n,P,F,U,old,N in B['bakes']:
        T=fan(P,F,U,old,N); uv=T[...,:2].copy(); uv[...,1]=1024-uv[...,1]; out=np.zeros((1024,1024,8),np.float64); cov=np.zeros((1024,1024)); fl=np.ones(len(T),bool)
        if n=='head' and k in EARS: r_=EARS[k]; e_=(uv[:,:,0].min(1)>r_[0]-2)&(uv[:,:,1].min(1)>r_[1]-2); fl=~e_|(T[:,:,7].mean(1)*np.sign(T[:,:,4].mean(1))>.12)
        raster((1024,1024),uv[fl],T[fl][...,2:],out,cov); m=cov>0; c=np.zeros((1024,1024,3),np.float32); c[m]=sample(img,out[m][:,:2]); X=out[...,2:5]; nz=out[...,7]; lum=c.mean(2); c=c*np.array(TONE[k],np.float32); g=c.mean(2,keepdims=True); c=g+(c-g)*.92
        h=np.zeros((1024,1024),np.float32); ro=np.full((1024,1024),.56,np.float32)
        if n=='head':
            MY,CY,NB=B['MY'],B['CY'],B['NB']; x,y,z=X[...,0],X[...,1],X[...,2]-ncz; fz=ss(.10,.45,nz)
            strand=noise(1024,1024,24,300,5,(1.,.16) if k=='a' else (.16,1.)); strand2=noise(1024,1024,20,260,8,(.22,1.)); patch=noise(1024,1024,4,24,9)
            # wrinkles
            L=[]; sx=EX/.03; a=dict(a=1.,b=.62,c=.12)[k]
            for q in(.030,.0375,.045): L.append(([(i*.0095,EY+q+.0022*np.sin(i*1.3+q*300)-.00016*i*i) for i in range(-4,5)],.0011,.75*a))
            for sg in(1,-1):
                ox=(EX+.0165)*sg
                for j,(ex,ey) in enumerate(((.012,.0085),(.015,.003),(.015,-.0035),(.011,-.009))): L.append(([(ox,EY-.001+ey*.25),(ox+sg*ex*.55,EY-.001+ey*.62),(ox+sg*ex,EY-.001+ey)],.0009,.8*a))
                L.append(([(.0165*sg,NB+.006),(.0235*sg,NB-.003),(.0290*sg,MY+.006),(.0300*sg,MY-.006)],.0017,1.0*max(a,.35))); L.append(([((EX-.013)*sg,EY-.0125),(EX*sg,EY-.0165),((EX+.014)*sg,EY-.0125)],.0012,.7*max(a,.25))); L.append(([((EX-.011)*sg,EY-.0165),((EX+.002)*sg,EY-.0215),((EX+.017)*sg,EY-.0185)],.0011,.5*a)); L.append(([(.0045*sg,EY+.012),(.0055*sg,EY+.021)],.0010,.75*a)); L.append(([(.027*sg,MY-.004),(.029*sg,MY-.013),(.0275*sg,MY-.021)],.0012,.6*a))
                for j in range(3): L.append(([((.004+.0058*j)*sg,MY+.012-j*.001),((.0045+.0056*j)*sg,MY+.006-j*.0008)],.0006,.55*a if k=='a' else 0))
            wr=lines(L,1024,box); w=look(box,wr,X)*fz; h-=w*2.2; c*=(1-.26*w)[...,None]; c[...,1:]*=(1-.05*w)[...,None]
            # natural variation: cheeks, nose and the sun
            bl=np.exp(-(((np.abs(x)-.040)/.018)**2+((y-(EY-.036))/.016)**2))+.8*np.exp(-((x/.014)**2+((y-(EY-.034))/.011)**2)); c=mixc(c,c*np.array([1.05,.80,.76]),np.clip(bl*fz,0,1)*dict(a=.50,b=.42,c=.25)[k]); ro-=.07*np.exp(-((x/.03)**2+((y-EY-.03)/.02)**2))*fz+.05*np.exp(-((x/.012)**2+((y-(EY-.030))/.014)**2))*fz
            lip=np.exp(-((x/.0235)**4+((y-MY)/.0082)**4))*fz; red=np.clip((c[...,0]-c[...,1]*1.42)/.10,0,1)*lip; c=mixc(c,g*np.array([1.13,.83,.76])*.93,np.clip(lip*.75,0,1)*red); ro-=.10*lip*red; c*=(1-.45*np.exp(-((y-MY)/.0011)**2)*(np.abs(x)<.024)*fz)[...,None]
            # hair of the head: the painted stubble shows where it grows
            ref=np.percentile(lum[m&(fz>.8)],60); hd=ss(.03,.16,ref-lum)*((y>EY+.030)|((z<.030)&(y>EY-.075))); hd=nd.gaussian_filter(hd.astype(np.float32),5)*m; hd=ss(.30,.70,hd+(strand-.5)*.5); hc=np.array(HAIR[k])*(.62+.76*strand)[...,None]
            ear=np.zeros((1024,1024),bool)
            if k in EARS: r_=EARS[k]; ear[r_[1]:r_[3],r_[0]:r_[2]]=1; zf=np.interp(y,[EY-.032,EY-.004,EY+.030,EY+.045,EY+.062],[.016,.026,.030,.044,.060]); hd=np.maximum(hd,ss(.004,-.006,z-zf+(strand-.5)*.010)*ss(EY-.036,EY-.020,y)*(np.abs(x)>.03)); hd=np.where(ear,0,hd)
            if k=='a': hd=np.maximum(hd,ss(EY+.0415,EY+.0465,y+(strand-.5)*.004+.10*np.abs(x)**1.0*0)*ss(.0,.02,z)); hc=np.array([.56,.54,.52])*(.42+1.05*strand)[...,None]*(1-.35*np.exp(-(x/.0016)**2))[...,None]
            c=mixc(c,hc,hd*.96); h+=hd*(strand-.5)*3.4; ro=ro*(1-hd)+.55*hd
            if k!='a':
                bm=fp.beardmask(X.reshape(-1,3),EY,MY,CY,ncz,.030 if k=='b' else .024).reshape(1024,1024); mu=fp.stachemask(X.reshape(-1,3),MY,ncz).reshape(1024,1024) if k=='c' else 0; bm=np.where(ear,0,np.maximum(bm,mu*.8)); e=nd.gaussian_filter(bm.astype(np.float32),3); bd=ss(.28,.70,e+(strand2-.5)*(.55 if k=='b' else .75)-(1-e)*.05)*(e>.02); gr=ss(.62,.8,patch)*(.55 if k=='b' else 0); bc=np.array(HAIR[k])*(.55+.95*strand2)[...,None]; bc=mixc(bc,np.array([.36,.33,.30])*(.6+.8*strand2)[...,None],gr); den=(.95 if k=='b' else .66); c=mixc(c,bc,bd*den); c=mixc(c,c*.80,np.clip(e*(1-bd),0,1)*.6); h+=bd*(strand2-.5)*3.6; ro=ro*(1-bd)+.62*bd
            b_=look(box,br,X)*fz; bcol=np.array({'a':(.40,.37,.34),'b':(.085,.062,.048),'c':(.075,.052,.040)}[k]); c=mixc(c,bcol*(.7+.6*strand)[...,None],np.clip(b_*(.62 if k=='a' else 1.5),0,.95)); h+=b_*1.2
            l_=look(box,la,X)*ss(-.05,.25,nz); c=mixc(c,np.array([.045,.032,.026]),np.clip(l_*(1.0 if k!='a' else .75),0,.9)); 
            for sg in(1,-1): d=np.sqrt(((x-EX*sg)/.0185)**2+((y-EY-.0015)/.0085)**2); c*=(1-.30*np.exp(-((d-1.02)/.13)**2)*fz*ss(-.010,.004,y-EY+.004))[...,None]
        hp=lum-nd.gaussian_filter(lum,5); h+=np.where(m,np.clip(hp,-.09,.09)*13*dict(a=1.1,b=.9,c=.7)[k]+(noise(1024,1024,120,360,12)-.5)*.5,0)
        c=spread(c,cov); h=spread(h,cov); ro=spread(ro,cov); nn=normal(h.astype(np.float32),.85,False); keep=nd.binary_dilation(m,iterations=14)
        if n=='head': qx,qy=Q[k]; z_=np.zeros((1024,1024),bool); z_[qy:qy+512,qx:qx+512]=1; keep=z_
        if n=='head' and k in EARS: r_=EARS[k]; keep[r_[1]:r_[3],r_[0]:r_[2]]=1
        A[0][keep]=c[keep]; NM[0][keep]=nn[keep]; RO[0][keep]=np.clip(ro,.3,.9)[keep]
def eye():
    im=rgb(MH+'eyes/materials/brown_eye.png'); u0,v0=.705,.298; n=1024; r=int(.30*n); cx,cy=int(u0*n),int(v0*n); p=np.pad(im,((r,r),(r,r),(0,0)),'edge')[cy:cy+2*r,cx:cx+2*r]; p=np.asarray(Image.fromarray((p*255).astype(np.uint8)).resize((128,128),Image.LANCZOS)).astype(np.float32)/255; y,x=np.mgrid[0:128,0:128]/64.-1; d=np.hypot(x,y); ir=1-ss(.34,.40,d); p=mixc(p*np.array([.86,.83,.80]),p*np.array([.66,.80,.95])*1.15,ir); p*=(1-.62*ss(.02,-.42,y))[...,None]*(1-.40*ss(.45,.95,np.abs(x)))[...,None]; p=mixc(p,[.02,.015,.012],ss(.135,.105,d)); hl=np.exp(-(((x+.13)/.055)**2+((y+.17)/.05)**2)); p=mixc(p,[.95,.95,.92],hl*.85); put(0,EYE,p,ro=.10)
def mask_uv(F,U,n): out=np.zeros((n,n,1)); cov=np.zeros((n,n)); T=[np.stack([u[[0,j,j+1],0]*n,(1-u[[0,j,j+1],1])*n],1) for u in U for j in range(1,len(u)-1)]; raster((n,n),T,np.ones((len(T),3,1)),out,cov); return cov>0
def flowers(n,ground,seed,cnt,cols,size=9,leaf=(.16,.26,.13)):
    r=np.random.default_rng(seed); g=np.ones((n,n,3),np.float32)*np.array(ground,np.float32); yy,xx=np.mgrid[0:n,0:n]; k=int(np.sqrt(cnt)); 
    for i in range(k):
        for j in range(k):
            cx,cy=((i+.5+(j%2)*.5)/k%1)*n+r.uniform(-2,2),((j+.5)/k)*n+r.uniform(-2,2); c=cols[r.integers(len(cols))]; t0=r.uniform(0,6.28); s=size*r.uniform(.8,1.15); R=int(s*2.2)+2; y0,x0=int(cy)-R,int(cx)-R; ii=np.arange(y0,y0+2*R)%n; jj=np.arange(x0,x0+2*R)%n; dy,dx=np.mgrid[y0:y0+2*R,x0:x0+2*R]; dx=dx-cx; dy=dy-cy; d=np.hypot(dx,dy); a=np.arctan2(dy,dx); pet=ss(1.,-.4,(d-s*(.72+.28*np.cos(5*(a+t0))))/1.1); lf=ss(.8,-.3,np.abs(np.hypot(dx-np.cos(t0)*s*1.25,dy-np.sin(t0)*s*1.25)-0)-s*.42); q=g[np.ix_(ii,jj)]; q=mixc(q,leaf,lf*.9); q=mixc(q,c,pet); q=mixc(q,(.86,.66,.22),ss(1.,-.5,d-s*.24)); g[np.ix_(ii,jj)]=q
    return g
def suits():
    p=MH+'clothes/male_casualsuit03/male_casualsuit03'; v,vt,f,_=obj(p+'.obj'); pt=split(Part(v,[[i for i,_ in q] for q in f],[np.array([vt[t] for _,t in q]) for q in f],np.zeros((len(v),1)))); N=1024; m=[nd.binary_dilation(mask_uv(q.F,q.U,N),iterations=8) for q in pt[:2]]; dif=rgb(p+'_diffuse.png',N); ao=np.asarray(Image.open(p+'_ao.png').convert('L').resize((N,N),Image.LANCZOS)).astype(np.float32)/255; ao=np.maximum(ao,.55); nm=np.asarray(Image.open(p+'_normal.png').convert('RGB').resize((N,N),Image.LANCZOS)).astype(np.float32)/255*2-1; bad=nm[...,2]<.2; nm[bad]=(0,0,1); nm/=np.linalg.norm(nm,axis=2,keepdims=True); L=dif.mean(2); jl=L/np.mean(L[m[1]]); st=ss(.22,.42,nd.gaussian_filter(L,.8)); lin=ph('rough_linen','Diffuse',512); lin=np.tile(lin/lin.mean(),(2,2)); big=noise(N,N,2,14,31); fine=noise(N,N,60,400,32); fold=np.clip(1+nm[...,1]*.55+nm[...,0]*.18,.6,1.3)
    def mk(k,shirt,trous,rs,rt):
        c=np.zeros((N,N,3),np.float32); c[m[1]]=trous[m[1]]; c[m[0]&~m[1]]=shirt[m[0]&~m[1]]; q=m[0]|m[1]; di=ss(.5,.85,big*.7+fine*.3); c=mixc(c,c*np.array([.66,.60,.52]),di*.45); c*=((.45+.55*ao)*fold*(.80+.20*lin)*(1+(fine-.5)*.14))[...,None]; c=spread(c,q.astype(np.uint8)); r=np.where(m[1],rt,rs); hs=lambda a: np.asarray(Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).resize((512,512),Image.LANCZOS)).astype(np.float32)/255; w=normal(((lin-1)*2+fine*.6).astype(np.float32),.8); nn=np.dstack([nm[...,0]*.9+w[...,0]*.5,nm[...,1]*.9+w[...,1]*.5,nm[...,2]]); nn/=np.linalg.norm(nn,axis=2,keepdims=True); nn=np.asarray(hs(nn*.5+.5))*2-1; x,y=Q[k]; put(1,(x,y,x+512,y+512),hs(c),nn,hs(r))
    o=np.ones((N,N,3),np.float32); mkc=lambda g,t,s: mixc(o*np.array(g,np.float32),t,s)
    fl=flowers(256,(.74,.665,.50),3,49,[(.62,.13,.10),(.70,.32,.10),(.16,.25,.38),(.62,.13,.10)],7.5); fl=np.tile(fl,(4,4,1)); dk=flowers(256,(.145,.155,.25),4,36,[(.72,.20,.14),(.80,.55,.18),(.78,.72,.60)],8.5,(.20,.33,.20)); dk=np.tile(dk,(4,4,1))
    mk('a',fl,dk,.86,.84); mk('b',mkc((.63,.555,.43),(.40,.255,.185),st*.75),np.array([.235,.185,.140])*np.clip(jl,.45,1.7)[...,None]**.75,.86,.90); mk('c',mkc((.215,.330,.350),(.40,.47,.45),st*.42),np.array([.335,.290,.185])*np.clip(jl,.5,1.6)[...,None]**.7,.86,.88)
    # boots, straps, coins, cartridges
    p=MH+'clothes/shoes01/shoes01'; d=rgb(p+'_diffuse.png',256); n=rgb(p+'_normal.png',256)*2-1; n[n[...,2]<.2]=(0,0,1); n/=np.linalg.norm(n,axis=2,keepdims=True); l=d.mean(2); yy,xx=np.mgrid[0:256,0:256]/256; sock=(xx>.83)&(yy<.275); a=d*np.array([.66,.56,.50]); kn=band(48,72,(.80,.75,.63),5); kn=np.asarray(Image.fromarray((np.clip(np.rot90(kn),0,1)*255).astype(np.uint8)).resize((44,71))).astype(np.float32)/255; a[:71,212:256]=kn*(.75+.4*l[:71,212:256,None]); put(1,BOOTA,a,n,np.where(sock,.92,.55)); b=np.ones((256,256,3))*np.clip(l*.42,0,1)[...,None]*np.array([1.05,.88,.76]); put(1,BOOTB,b,n,np.where(sock,.9,.46))
    le=ph('brown_leather','Diffuse',512); le=le/le.mean(); g=wt.noise(512,512,6,60,50); 
    def leather(r,col,stitch,seed,ro=.55):
        w,h_=r[2]-r[0],r[3]-r[1]; q=np.roll(le,seed*37,(0,1))[:h_,:w]; z=np.roll(g,seed*53,(0,1))[:h_,:w]; a=np.ones((h_,w,3),np.float32)*np.array(col,np.float32)*(q**1.2)[...,None]; a=mixc(a,np.array(col)*1.8+.04,ss(.62,.85,z)*.45); a=mixc(a,np.array(col)*.4,ss(.55,.25,z)*.4); hh=(q-1)*3.5; yy,xx=np.mgrid[0:h_,0:w]; 
        if stitch: e=np.minimum(yy,h_-1-yy); t=np.exp(-((e-6)/1.3)**2)*((xx//5)%3>0); a=mixc(a,[.62,.52,.36],t*.8); hh=hh+t*1.2; a*=(1-.45*np.exp(-e/2.5))[...,None]
        return a,hh.astype(np.float32),np.full((h_,w),ro,np.float32)
    a,h,r=leather(STRAP,(.20,.115,.065),True,1); put(1,STRAP,a,normal(h,1.5),r)
    a,h,r=leather(CARTR,(.215,.125,.07),False,2); yy,xx=np.mgrid[0:64,0:256]; me=np.zeros((64,256),np.float32); q=((xx%16)-7.5)/5.2; ins=(np.abs(q)<1)&(yy>5)&(yy<59); br=np.sqrt(np.clip(1-q*q,0,1)); loop=(yy>22)&(yy<42); tip=yy<18; c=np.where(tip[...,None],np.array([.62,.36,.22]),np.array([.78,.58,.27]))*(.35+.75*br*(1+.35*q*-1))[...,None]; sh=ins&~loop; a[sh]=c[sh]; me[sh]=.95; r[sh]=.30; h=np.where(ins,br*5+np.where(loop,1.2,0),h*.4); a[ins&loop]*=(.55+.6*br[ins&loop])[...,None]; e=np.minimum(yy,63-yy); a*=(1-.5*np.exp(-e/1.6))[...,None]; put(1,CARTR,a,normal(h.astype(np.float32),1.2),r,me)
    a=np.ones((64,256,3),np.float32)*np.array([.40,.065,.055]); a*=(.85+.3*fine[:64,:256])[...,None]; h=np.zeros((64,256),np.float32); r=np.full((64,256),.85,np.float32); me=np.zeros((64,256),np.float32); a[:7]=(.74,.43,.12); a[7:9]=(.09,.06,.05); 
    for i in range(16):
        d=np.hypot(xx-(i*16+8),yy-38)/9.2; m_=d<1; a[m_]=(np.array([.86,.66,.28])*(1.05-.35*d**4)[...,None])[m_]; me[m_]=1; r[m_]=.27; h[m_]=(2.2-1.2*np.abs(d-.78)*4*(d>.6)+.6*np.sin(np.arctan2(yy-38,xx-(i*16+8))*4)*(d<.55))[m_]; d2=np.hypot(xx-(i*16),yy-17)/3.6; m2=d2<1; bc=[(.10,.30,.33),(.80,.73,.58)][i%2]; a[m2]=(np.array(bc)*(1.15-.5*d2**2)[...,None])[m2]; r[m2]=.25; h[m2]=(2.5*np.sqrt(np.clip(1-d2**2,0,1)))[m2]
    put(1,COINS,a,normal(h,1.3),r,me); g2=noise(64,64,3,30,60); put(1,BRASS,np.ones((64,64,3))*np.array([.74,.55,.27])*(.7+.6*g2)[...,None],ro=.36,me=.95)
    yy,xx=np.mgrid[0:64,0:192]; s1=ss(.35,.6,np.sin(xx/192*2*np.pi*18)*.5+.5); a=mixc(np.ones((64,192,3),np.float32)*np.array([.63,.555,.43],np.float32),(.40,.255,.185),s1*.6)*(.72+.4*lin[:64,:192]*(.8+.3*np.sin(yy/64*2*np.pi*2+xx*.05)))[...,None]; put(1,CUFF,a,normal((lin[:64,:192]*2+np.sin(yy/64*6.28*2+xx*.08)*1.5).astype(np.float32),.8),.88)
def cloth():
    fe=ph('caban','Diffuse',512); fe=fe/fe.mean(); lin=ph('rough_linen','Diffuse',512); lin=lin/lin.mean(); fi=noise(512,512,40,250,71); bg=noise(512,512,3,20,72); wv=lambda h,w: (np.sin(np.arange(w)*np.pi/1.5)[None]*np.sin(np.arange(h)*np.pi/1.5)[:,None]).astype(np.float32)
    # a: madder felt with kilim border
    h_,w=256,512; a=np.ones((h_,w,3),np.float32)*np.array([.330,.075,.060]); a=mixc(a,[.215,.045,.042],ss(.45,.75,bg[:h_,:w])*.6); a*=((.58+.42*fe[:h_,:w])*(1+.2*(fi[:h_,:w]-.5)))[...,None]; H=(fe[:h_,:w]-1)*2+fi[:h_,:w]*.5; b=band(w,50,(.085,.060,.050),1); a[h_-52:h_-2]=b*(.72+.28*fe[:50,:w])[...,None]; a[h_-2:]=(.08,.05,.045)
    ey=np.rot90(band(204,30,(.085,.060,.050),2)); a[:204,:30]=ey*.95; a[:204,-30:]=ey[:,::-1]*.95; mt=grid_motif(0,HORN,CK,1).astype(np.float32); q=np.asarray(Image.fromarray((mt*255).astype(np.uint8)).resize((74,118),Image.LANCZOS)).astype(np.float32)/255; q=ss(.40,.6,nd.gaussian_filter(q,.8)); z=np.zeros((h_,w),np.float32); z[50:168,219:293]=q; a=mixc(a,[.76,.60,.33],z*.92); H+=z*2; put(2,VESTA,a,normal(H.astype(np.float32),1.4),.62)
    # yazma: white cotton with printed flowers, lace edge
    h_,w=256,512; f=np.tile(flowers(128,(.80,.765,.68),11,9,[(.68,.12,.12),(.80,.36,.12),(.20,.32,.50)],9.5,(.20,.36,.18)),(2,4,1)); a=f*((.80+.20*lin[:h_,:w])*(1-.16*ss(.5,.85,bg[:h_,:w])))[...,None]; al=np.ones((h_,w),np.float32); yy,xx=np.mgrid[0:h_,0:w]; a[214:219]=(.62,.10,.09); a[222:224]=(.10,.27,.27); c=(xx%16)-7.5; oy=(yy>=228); ring=np.abs(np.hypot(c,(yy-236)*1.0)-6)<2.2; al=np.where(oy,np.where(ring|(np.hypot(c,yy-247)<4.2)|(yy<231),1.,0.),1.); col=np.where(((xx//16)%2)[...,None]>0,np.array([.72,.16,.12]),np.array([.84,.60,.16])); a=np.where(oy[...,None],col*(.8+.3*lin[:h_,:w,None]),a); put(2,YAZ,a,normal((wv(h_,w)*.5+(lin[:h_,:w]-1)*2.5).astype(np.float32),1.1),.62,al=al)
    # c: sheepskin, leather side out, stitched
    le=ph('brown_leather','Diffuse',512); le=le/le.mean(); a=np.ones((256,512,3),np.float32)*np.array([.50,.335,.185]); a=mixc(a,[.33,.205,.11],ss(.45,.8,bg[256:512,:512])*.65); a=mixc(a,[.66,.49,.30],ss(.6,.85,fi[:256,:512]*.5+bg[:256,:512]*.5)*.5); ls=np.tile(np.asarray(Image.fromarray(le.astype(np.float32)).resize((256,256),Image.LANCZOS)),(2,2)); a*=(ls[:256,:512]**.45)[...,None]; H=(ls[:256,:512]-1)*1.3+fi[:256,:512]*.6; yy,xx=np.mgrid[0:256,0:512]
    for x0 in(128,384): d=np.abs(xx-x0); t=np.exp(-((d-4)/1.2)**2)*((yy//5)%3>0); a=mixc(a,[.74,.62,.42],t*.8); a*=(1-.35*np.exp(-(d/2.)**2))[...,None]; H+=t*1.5-np.exp(-(d/2.)**2)*2
    mt=grid_motif(0,EMBER,CK,1); q=np.asarray(Image.fromarray(mt.astype(np.uint8)).resize((mt.shape[1]*3,mt.shape[0]*3),Image.NEAREST)); 
    for cx,cy in((64,70),(448,70),(256,86),(64,176),(448,176)): y0,x0=cy-q.shape[0]//2,cx-q.shape[1]//2; k=np.s_[y0:y0+q.shape[0],x0:x0+q.shape[1]]; a[k]=np.where((q>0)[...,None],COLS[q]*(.8+.2*lin[:q.shape[0],:q.shape[1],None]),a[k]); H[k]+=(q>0)*1.5
    b=band(512,26,(.30,.085,.055),4); a[214:240]=b*(.8+.2*lin[:26,:512])[...,None]; put(2,VESTC,a,normal(H.astype(np.float32),1.2),.62)
    # hair of the young man
    bx=np.load(OUT+'folk_hairbox.npy'); im=rgba(MH+'hair/short02/short02_diffuse.png'); n=im.shape[0]
    for (x0,y0,x1,y1),r in zip(bx,(HAIR0,HAIR1)): p=Image.fromarray((np.clip(im,0,1)*255).astype(np.uint8),'RGBA').crop((int(x0*n),int((1-y1)*n),int(x1*n),int((1-y0)*n))).resize((256,256),Image.LANCZOS); p=np.asarray(p).astype(np.float32)/255; l=p[...,:3].mean(2); al=p[...,3]; l=spread(l[...,None],(al>.6).astype(np.uint8))[...,0]; l=l/np.median(l[al>.6]); a=np.array([.105,.072,.050])*np.clip(l,.25,3.)[...,None]**1.7; put(2,r,a,normal((nd.gaussian_filter(l,.6)*6).astype(np.float32),1.),.62,al=al)
    # skirt stripes (kutnu), apron kilim, scarf, leather apron
    yy,xx=np.mgrid[0:256,0:256]; cs=[(.42,.075,.065),(.70,.44,.13),(.42,.075,.065),(.10,.20,.19),(.42,.075,.065),(.78,.69,.50),(.33,.055,.075),(.70,.44,.13)]; ws=[30,8,22,20,22,6,14,6]; a=np.zeros((256,256,3),np.float32); x=0
    while x<256:
        for c,w in zip(cs,ws): a[:,x:x+w]=c; x+=w
    a*=((.78+.22*lin[:256,:256])*(1+.12*np.sin(yy*.09+np.sin(xx*.05)*1.5)*0+.14*(fi[:256,:256]-.5)))[...,None]; a[226:250]=band(256,24,(.085,.06,.05),7); put(2,SKIRT,a,normal((wv(256,256)*.6+lin[:256,:256]*2).astype(np.float32),1.),.62)
    a=np.ones((256,256,3),np.float32)*np.array([.36,.085,.06]); rows=[(0,22,(.085,.06,.05)),(26,62,(.30,.085,.055)),(92,30,(.10,.27,.27)),(126,62,(.52,.115,.065)),(192,30,(.085,.06,.05))]; 
    for i,(y0,hh,g) in enumerate(rows): a[y0:y0+hh]=band(256,hh,g,i)
    a[222:228]=(.74,.43,.12); al=np.ones((256,256),np.float32); fr=yy>=228; tw=(np.abs((xx%8)-3.5+np.sin(yy*.5+xx//8)*.6)<2.6); al=np.where(fr,(tw&(yy<252+2*np.sin(xx//8*2.1))).astype(np.float32),1.); a=np.where(fr[...,None],np.where(((xx//8)%3==0)[...,None],np.array([.74,.43,.12]),np.array([.48,.09,.065])),a); a*=((.75+.25*lin[:256,:256])*(1+.10*wv(256,256)))[...,None]; put(2,APRON,a,normal((wv(256,256)*.9+lin[:256,:256]*1.5).astype(np.float32),1.1),.62,al=al)
    nom=np.asarray(Image.open(S+'out/wear/nomad_t_a.png')).astype(np.float32)/255; sc=nom[:512,:512,:3]; a=np.asarray(Image.fromarray((sc*255).astype(np.uint8)).resize((256,256),Image.LANCZOS)).astype(np.float32)/255; l=a.mean(2); a=np.where((l>.36)[...,None],a*np.array([1.16,.80,.36]),a*np.array([1.1,.7,.7])); a=a*1.12; put(2,SCARFC,a,normal((wv(256,256)*.6+lin[:256,:256]*2).astype(np.float32),1.),.62)
    a=np.ones((256,256,3),np.float32)*np.array([.300,.175,.095]); z=bg[:256,256:512]; a*=(ls[:256,:256]**.75)[...,None]; a=mixc(a,[.52,.35,.21],ss(.58,.85,z*.5+fi[:256,:256]*.5)*.55); a=mixc(a,[.095,.065,.045],ss(.50,.80,noise(256,256,2,9,90)*.6+z*.4)*.75); e=np.minimum(np.minimum(xx,255-xx),np.minimum(yy,255-yy)); t=np.exp(-((e-6)/1.2)**2)*(((xx+yy)//5)%3>0); a=mixc(a,[.66,.55,.38],t*.75); a*=(1-.4*np.exp(-e/2.))[...,None]; put(2,LAPR,a,normal(((ls[:256,:256]-1)*2+t*1.5).astype(np.float32),1.4),.62)
    # socks, fleece, tweed, bands, fringe
    kn=ph('knitted_fleece','Diffuse',512); kn=kn/kn.mean(); 
    def sock(r,g,sd): 
        b1=band(128,40,g,sd); b2=band(128,22,(.52,.115,.065),sd+1); a=np.ones((256,128,3),np.float32)*np.array(g); y=10
        for q in(b2,b1,b2,b1,b2): a[y:y+len(q)]=q; y+=len(q)+8
        v=np.abs(((np.arange(128)%6)-2.5))/2.5; rib=(v[None]+((np.arange(256)[:,None]+v[None]*2)%4)/4).astype(np.float32); a*=(.62+.30*rib)[...,None]; put(2,r,a,normal(rib*1.2,1.),.62)
    sock(SOCKA,(.78,.72,.58),5); sock(SOCKC,(.70,.63,.49),8)
    fl=ph('curly_teddy_natural','Diffuse',256); fl=fl/fl.mean(); a=np.ones((256,128,3),np.float32)*np.array([.72,.64,.50]); q=fl[:256,:128]; a*=np.clip(q,.35,1.6)[...,None]**1.25; put(2,FLEECE,a,normal((nd.gaussian_filter(q,1)*7).astype(np.float32),1.3),.62)
    yy,xx=np.mgrid[0:256,0:128]; hb=(((xx+np.where((yy//8)%2>0,yy,-yy))%8)<4).astype(np.float32); a=mixc(np.ones((256,128,3),np.float32)*np.array([.255,.195,.145],np.float32),(.40,.32,.24),hb*.55); a=mixc(a,[.42,.16,.09],(np.abs((xx%32)-16)<.8)*.6+(np.abs((yy%32)-16)<.8)*.5); a*=(.8+.4*fi[:256,:128])[...,None]; put(2,TWEED,a,normal((hb*.6+fi[:256,:128]*2).astype(np.float32),1.),.62)
    put(2,KBAND,band(512,48,(.30,.085,.055),3)*(.76+.24*lin[:48,:512])[...,None],normal(wv(48,512),.9),.62); ln=lambda h: (np.sin(np.arange(h)/h*np.pi*2*9)[:,None]*np.ones((1,512))).astype(np.float32)
    def sash(r,cols): 
        a=np.zeros((64,512,3),np.float32); y=0
        for c,w in cols: a[y:y+w]=c; y+=w
        a*=((.70+.30*lin[:64,:512])*(1+.16*ln(64))*(1+.15*(fi[:64,:512]-.5)))[...,None]; put(2,r,a,normal(ln(64)*1.4+lin[:64,:512],1.),.62)
    sash(SASHA,[((.72,.46,.13),10),((.42,.075,.065),14),((.11,.25,.25),10),((.78,.70,.52),6),((.42,.075,.065),14),((.72,.46,.13),10)]); sash(SASHB,[((.33,.055,.050),18),((.24,.035,.04),6),((.36,.06,.055),20),((.70,.46,.16),4),((.33,.055,.050),16)])
    yy,xx=np.mgrid[0:80,0:256]; al=(np.abs((xx%8)-3.5+np.sin(yy*.3+xx//8)*.8)<2.4)|(yy<8); put(2,FRINGE,np.ones((80,256,3))*np.array([.48,.09,.065])*(.6+.6*(1-np.abs((xx%8)-3.5)/4))[...,None],al=al.astype(np.float32),ro=.62)
    st=noise(128,128,10,64,95,(1.,.10)); gr=noise(128,128,2,12,96); a=np.array(HAIR['b'])*1.25*(.45+1.1*st)[...,None]; a=mixc(a,np.array([.40,.37,.34])*(.5+st)[...,None],ss(.55,.80,gr)*.5); put(2,STRAND,a[:80],normal(st*3.5,1.)[:80],.62); a=np.ones((80,128,3))*np.array([.5,.4,.3]); put(2,PLAIN,a)
if __name__=='__main__':
    for k in 'abc': skin(k)
    eye(); suits(); cloth()
    for l in range(3):
        a=np.dstack([np.clip(A[l],0,1),AL[l] if l==2 else np.ones((1024,1024))]); n=np.dstack([NM[l][...,0]*.5+.5,NM[l][...,1]*.5+.5,np.clip(RO[l],.04,1),1-.5*np.clip(ME[l],0,1)]); Image.fromarray((a*255+.5).astype(np.uint8),'RGBA').save(OUT+f'g{l}_a.png'); Image.fromarray((np.clip(n,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUT+f'g{l}_n.png')
    print('pictures ready')
