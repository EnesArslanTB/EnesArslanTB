# KORADA island: height field, material maps, stream, placements (offline)
import numpy as np, numba as nb, heapq, sys, json
from scipy.ndimage import gaussian_filter, map_coordinates, distance_transform_edt, zoom, minimum_filter, maximum_filter
from PIL import Image, ImageDraw
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=S+'out/world/'; N=1024; CELL=2.; HALF=1024.
ax=-HALF+CELL*(np.arange(N)+.5); X,Z=np.meshgrid(ax,ax)     # H[z,x]
def spec(seed,beta,lo=0,hi=1e9):  # gaussian field with power law spectrum, unit variance; lo/hi: wavelength limits in metres
    r=np.random.default_rng(seed); f=np.fft.fftfreq(N,CELL); k=np.hypot(*np.meshgrid(f,f)); k[0,0]=1; a=k**(-beta/2); a[(k>1/max(lo,1e-6)) if lo else k>1e9]=0; a[k<1/hi]=0; a[0,0]=0; x=np.fft.ifft2(np.fft.fft2(r.normal(size=(N,N)))*a).real; return x/x.std()
sm=lambda a,b,x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def warp(f,wx,wz): return map_coordinates(f,[(Z+wz+HALF)/CELL-.5,(X+wx+HALF)/CELL-.5],order=1,mode='nearest')
def ridged(seed,beta,lo,hi): n=np.abs(spec(seed,beta,lo,hi)); return 1-n/1.6
@nb.njit(fastmath=True,cache=True)
def erode(h,hard,n,seed,cap=6.,dep=.18,ero=.32,ev=.018,life=70):
    np.random.seed(seed); R,Cc=h.shape; rad=3; W=np.zeros((2*rad+1,2*rad+1)); s=0.
    for i in range(-rad,rad+1):
        for j in range(-rad,rad+1): w=max(0.,rad-np.sqrt(i*i+j*j)); W[i+rad,j+rad]=w; s+=w
    W/=s
    for _ in range(n):
        x=np.random.random()*(Cc-10)+5; y=np.random.random()*(R-10)+5
        if h[int(y),int(x)]<1: continue
        dx=dy=0.; v=1.; w=1.; sd=0.
        for _l in range(life):
            ix,iy=int(x),int(y); fx,fy=x-ix,y-iy; a=h[iy,ix];b=h[iy,ix+1];c=h[iy+1,ix];d=h[iy+1,ix+1]; gx=(b-a)*(1-fy)+(d-c)*fy; gy=(c-a)*(1-fx)+(d-b)*fx; H0=(a*(1-fx)+b*fx)*(1-fy)+(c*(1-fx)+d*fx)*fy
            dx=dx*.08-gx*.92; dy=dy*.08-gy*.92; l=np.sqrt(dx*dx+dy*dy)
            if l<1e-6: break
            dx/=l; dy/=l; x2=x+dx; y2=y+dy
            if x2<rad+1 or y2<rad+1 or x2>Cc-rad-3 or y2>R-rad-3: break
            jx,jy=int(x2),int(y2); fx2,fy2=x2-jx,y2-jy; H1=(h[jy,jx]*(1-fx2)+h[jy,jx+1]*fx2)*(1-fy2)+(h[jy+1,jx]*(1-fx2)+h[jy+1,jx+1]*fx2)*fy2; dh=H1-H0; cp=max(-dh,.012)*v*w*cap
            if sd>cp or dh>0:
                q=min(dh,sd) if dh>0 else (sd-cp)*dep; sd-=q; h[iy,ix]+=q*(1-fx)*(1-fy); h[iy,ix+1]+=q*fx*(1-fy); h[iy+1,ix]+=q*(1-fx)*fy; h[iy+1,ix+1]+=q*fx*fy
            else:
                q=min((cp-sd)*ero*hard[iy,ix],-dh)
                for i in range(-rad,rad+1):
                    for j in range(-rad,rad+1): h[iy+i,ix+j]-=q*W[i+rad,j+rad]
                sd+=q
            v=np.sqrt(max(v*v-dh*4,.05)); w*=(1-ev); x,y=x2,y2
            if h[jy,jx]<-3: break
    return h
@nb.njit(cache=True)
def thermal(h,it,tal):
    R,C=h.shape
    for _ in range(it):
        d=np.zeros_like(h)
        for y in range(1,R-1):
            for x in range(1,C-1):
                for dy,dx in((0,1),(1,0),(0,-1),(-1,0)):
                    q=h[y,x]-h[y+dy,x+dx]-tal[y,x]
                    if q>0: m=q*.12; d[y,x]-=m; d[y+dy,x+dx]+=m
        h+=d
    return h
VOL=(-70.,-300.); LAKE=(170.,95.,58.)
SITES={ # name: x,z,radius of the levelled ground, falloff
 'spawn':(95,600,0,0),'wreck':(-30,600,0,0),'lighthouse':(-560,600,20,34),'village':(560,392,58,60),'salt':(-640,215,52,50),'observatory':(395,-452,34,46),'geo':(430,-70,46,50),'mine':(-455,20,40,44),'airship':(-215,205,0,0),'camp1':(120,395,17,26),'camp2':(-330,-120,16,24),'camp3':(230,-262,16,24),'chapel':(-60,470,14,22),'radio':(300,215,14,22),'spring':(545,-215,22,30),'cove':(-300,-640,16,24)}
def height():
    ang=np.arctan2(Z,X); wx=warp(spec(1,3,60,900),0,0)*46; wz=spec(2,3,60,900)*46; d=np.hypot(X+wx,(Z+wz)*1.06); lob=70*np.sin(2*ang+.6)+44*np.sin(3*ang-1.1)+26*np.sin(5*ang+.4); r0=745+lob
    for cx,cz,rr,am in((70,850,230,115),(745,470,190,130),(-860,330,200,80),(330,-880,220,70)): r0-=am*np.exp(-((X-cx)**2+(Z-cz)**2)/(2*rr*rr))*1.5
    for cx,cz,rr,am in((-585,625,70,175),(-330,-690,90,70),(690,-240,110,60)): r0+=am*np.exp(-((X-cx)**2+(Z-cz)**2)/(2*rr*rr))*1.5   # headlands
    s=r0-d; cliff=np.clip(.95*sm(-.2,.7,np.cos(ang-np.pi))+.75*sm(.2,.9,-np.sin(ang)),0,1)*(1-np.exp(-((X+660)**2+(Z-230)**2)/(2*120**2))); cliff=np.clip(cliff+.27*spec(5,2.6,80,700)-1.25*np.exp(-((ang-1.42)/.40)**2)-.9*np.exp(-((ang-.55)/.20)**2),0,1)
    beach=np.where(s<0,-np.minimum(np.maximum(-s,0)*.046+np.maximum(-s,0)**1.25*.004,48),3.2*sm(0,70,s)+.012*np.clip(s,0,400)); shelf=np.where(s<0,-np.minimum((-s)*.11+4*sm(0,12,-s),52),23*sm(2,24+16*(1-cliff),s)+.02*np.clip(s,0,400)); h=beach*(1-cliff)+shelf*cliff
    inl=sm(40,330,s); hills=spec(6,3.1,30,620); rid=ridged(7,3.0,24,420); h+=inl*(15+11*hills+12*(rid-.35)*sm(0,1.2,hills+.6))+sm(6,60,s)*1.3*spec(8,2.6,14,160)
    # volcano: concave cone, ribs, crater
    dx,dz=X-VOL[0],Z-VOL[1]; r=np.hypot(dx+12*spec(9,3,40,300),dz+12*spec(10,3,40,300)); a=np.arctan2(dz,dx); cone=192*np.exp(-(r/255)**1.12)+26*np.exp(-(r/520)**2); rib=(np.abs(np.sin(a*5.5+1.8*spec(11,3,120,900)))-.5)*18*np.exp(-((r-190)/120)**2); h+=(cone+rib)*sm(-10,90,s); cr=sm(74,40,r+6*spec(12,2.6,16,120)); lvl=150.; h=h*(1-cr)+(lvl-14*sm(40,10,r))*cr; notch=np.exp(-((a-2.35)/.30)**2)*sm(120,55,r); h-=notch*13*(1-cr)
    h+=58*np.exp(-(((X-395)/150)**2+((Z+452)/120)**2)); h-=9*np.exp(-(((X-170)/170)**2+((Z-95)/150)**2)); h+=16*np.exp(-(((X+455)/110)**2+((Z-20)/100)**2))
    return h.astype(np.float64),s,cliff,r
def level(h,m):
    for n,(x,z,r,f) in SITES.items():
        if r==0: continue
        d=np.hypot(X-x,Z-z); k=d<r; t={'village':3.0,'salt':2.1,'lighthouse':None,'observatory':None}.get(n); t=float(np.median(h[k])) if t is None else t
        if n=='lighthouse': t=max(t,17.)
        w=1-sm(r,r+f,d+3*spec(33,2.6,12,80)); h=h*(1-w)+(t+.18*spec(34,2.4,6,60))*w
        m[n]=round(t,2)
    return h
def stream(h):
    # lake basin, then least cost channel to the bay
    lx,lz,lr=LAKE; d=np.hypot((X-lx)*(1+.18*np.sin(3*np.arctan2(Z-lz,X-lx))),Z-lz)+5*spec(40,2.8,20,140); lev=float(np.percentile(h[(d<lr*1.25)&(d>lr*.9)],22)); w=1-sm(lr*.75,lr*1.7,d); h=h*(1-w)+np.minimum(h,lev+1.6)*w; h=np.where(d<lr*1.02,np.minimum(h,lev-5.2*sm(lr*1.02,lr*.45,d)+.2),h); rim=(d>=lr*1.02)&(d<lr*1.5); h=np.where(rim,np.maximum(h,lev+.55),h)
    g=gaussian_filter(h,3); ij=lambda x,z: (int((z+HALF)/CELL),int((x+HALF)/CELL)); 
    def path(a,b):
        D=np.full((N,N),1e18); P={}; D[a]=0; q=[(0.,a)]; nz=np.exp(spec(41,2.8,30,300)*.60)
        while q:
            c,u=heapq.heappop(q)
            if u==b: break
            if c>D[u]: continue
            for dy in(-1,0,1):
                for dx in(-1,0,1):
                    if dx or dy:
                        v=(u[0]+dy,u[1]+dx)
                        if not(4<v[0]<N-4 and 4<v[1]<N-4): continue
                        l=np.hypot(dx,dy); c2=c+l*(nz[v]*1.1+max(0,g[v])*.05+14*max(0,g[v]-g[u]))
                        if c2<D[v]: D[v]=c2; P[v]=u; heapq.heappush(q,(c2,v))
        L=[b]
        while L[-1]!=a: L.append(P[L[-1]])
        return np.array(L[::-1],float)
    out=[]
    for a,b,top,wd in((ij(lx+30,lz+lr*.92),ij(285,690),lev-.05,3.1),(ij(10,-140),ij(lx-28,lz-lr*.90),None,1.9)):
        p=path(a,b); q=np.stack([gaussian_filter(p[:,i],7,mode='nearest') for i in(0,1)],1); q[0],q[-1]=p[0],p[-1]; y=map_coordinates(h,q.T,order=1); s=gaussian_filter(y,6,mode='nearest')-1.0
        if top is not None: s[:]=np.minimum(s,top); s[0]=top
        for i in range(1,len(s)): s[i]=min(s[i],s[i-1]-.004)
        if top is None: s=np.maximum(s,lev)
        s=np.maximum(s,-.2); s=np.minimum.accumulate(s); xs=(q[:,1]+.5)*CELL-HALF; zs=(q[:,0]+.5)*CELL-HALF; t=np.linspace(0,1,len(q)); wid=wd*(.75+.6*t); out.append(np.stack([xs,s,zs,wid],1))
        # carve
        rr=np.full((N,N),1e9); sy=np.zeros((N,N)); ww=np.zeros((N,N))
        for x,yv,z,wv in out[-1]:
            j,i=int((x+HALF)/CELL),int((z+HALF)/CELL); R=9; a0,a1,b0,b1=max(i-R,0),min(i+R+1,N),max(j-R,0),min(j+R+1,N); dd=np.hypot(X[a0:a1,b0:b1]-x,Z[a0:a1,b0:b1]-z); k=dd<rr[a0:a1,b0:b1]; rr[a0:a1,b0:b1][k]=dd[k]; sy[a0:a1,b0:b1][k]=yv; ww[a0:a1,b0:b1][k]=wv
        k=rr<18; bed=sy-1.05*np.clip(1-(rr/(ww+.6))**2,0,1); bank=sy+.28+np.clip(rr-ww,0,99)*.42; tgt=np.where(rr<ww+.6,bed,bank); h=np.where(k,np.where(rr<ww+.6,np.minimum(h,tgt),np.minimum(h,np.maximum(tgt,sy+.25))),h); low=(rr>=ww)&(rr<ww+4); h=np.where(low,np.maximum(h,sy+.22),h)
    return h,lev,d,out
def main():
    h,s,cliff,rv=height(); hard=np.clip(.9-.35*spec(20,2.6,40,400)*.5,.35,1.2); h=erode(h,hard,520000,3); tal=np.full((N,N),1.55)+cliff*4.5*np.exp(-np.clip(s,0,99)/40)+2.2*sm(1,-.2,np.abs(rv-70)/40); h=thermal(h,26,tal); meta={}; h=level(h,meta); h,lev,dl,st=stream(h)
    a=np.array([-505.,560.]); g0=[(x,z) for x in range(-480,-360,4) for z in range(430,560,4) if h[int((z+HALF)/2),int((x+HALF)/2)]>2.2]; e=np.array(min(g0,key=lambda q: np.hypot(q[0]-a[0],q[1]-a[1])),float); ab=e-a; L=np.hypot(*ab); t=np.clip(((X-a[0])*ab[0]+(Z-a[1])*ab[1])/L**2,0,1); off=10*np.sin(t*5.2)+4*spec(50,2.6,14,120); dd=np.abs((X-a[0])*ab[1]/L-(Z-a[1])*ab[0]/L+off); ends=np.hypot(X-a[0]-t*ab[0],Z-a[1]-t*ab[1]); cw=(1.05+.35*spec(51,2.4,6,50))-np.clip(dd-3.2,0,99)*.30; h=np.where((ends<60)&(t>0)&(t<1),np.maximum(h,np.minimum(cw,1.7)),h); h=np.where(s<-3,np.minimum(h,-.35-np.clip(-s-3,0,60)*.02),h); np.savez(O+'raw.npz',h=h,s=s,cliff=cliff,rv=rv,dl=dl); json.dump({'sites':meta,'lake':lev,'streams':[np.round(q[::3],2).tolist() for q in st]},open(O+'meta.json','w')); print('max',h.max().round(1),'lake',round(lev,2),meta,'streams',[len(q) for q in st],[q[:,1][[0,-1]].round(1).tolist() for q in st])
def view():
    d=np.load(O+'raw.npz'); h=d['h']; gy,gx=np.gradient(h,CELL); n=np.stack([-gx,np.ones_like(h),-gy],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); sh=np.clip(n@(np.array([-.55,.62,-.56])),0,1); sl=np.degrees(np.arccos(n[...,1])); c=np.zeros((N,N,3)); c[:]=[.42,.50,.28]; c=np.where((h<3.2)[...,None],[.25,.24,.24],c); c=np.where((sl>33)[...,None],[.38,.36,.35],c); v=sm(80,130,h)[...,None]; c=c*(1-v)+np.array([.30,.24,.22])*v; w=h<0; c=np.where(w[...,None],np.array([.10,.32,.38])*np.exp(np.minimum(h,0)/25)[...,None]+[.02,.08,.12],c*(.25+.95*sh[...,None])); im=Image.fromarray((np.clip(c,0,1)**(1/1.4)*255).astype(np.uint8)); D=ImageDraw.Draw(im); m=json.load(open(O+'meta.json'))
    for q in m['streams']: D.line([((x+HALF)/2,(z+HALF)/2) for x,_,z,_ in q],fill=(90,170,220),width=2)
    D.ellipse([(LAKE[0]-LAKE[2]+HALF)/2,(LAKE[1]-LAKE[2]+HALF)/2,(LAKE[0]+LAKE[2]+HALF)/2,(LAKE[1]+LAKE[2]+HALF)/2],outline=(90,170,220))
    for k,(x,z,*_) in SITES.items(): D.ellipse([(x+HALF)/2-3,(z+HALF)/2-3,(x+HALF)/2+3,(z+HALF)/2+3],fill=(255,90,30)); D.text(((x+HALF)/2+5,(z+HALF)/2-5),f'{k} {h[int((z+HALF)/2),int((x+HALF)/2)]:.0f}',fill=(255,255,255))
    im.save(S+'prev/island.jpg',quality=90)


LINKS=[('spawn','chapel'),('chapel','camp1'),('camp1','lakeS'),('lakeS','radio'),('radio','village'),('spawn','village'),('radio','geo'),('geo','spring'),('geo','camp3'),('camp3','observatory'),('spring','observatory'),('chapel','airship'),('airship','lakeS'),('airship','mine'),('mine','salt'),('mine','camp2'),('camp2','crater'),('airship','causeway'),('causeway','lighthouse'),('salt','causeway')]
def shore(h,x,lvl):
    j=int((x+HALF)/CELL); c=h[:,j]
    for i in range(N-1,0,-1):
        if c[i]>lvl: return (i+.5)*CELL-HALF
def maps():
    d=np.load(O+'raw.npz'); h=d['h'].copy(); s=d['s']; cliff=d['cliff']; rv=d['rv']; m=json.load(open(O+'meta.json')); H=lambda x,z: float(map_coordinates(h,[[(z+HALF)/CELL-.5],[(x+HALF)/CELL-.5]],order=1)[0]); P={k:(v[0],v[1]) for k,v in SITES.items()}
    P['spawn']=(95.,shore(h,95,1.55)); P['wreck']=(-42.,shore(h,-42,-.55)); P['lakeS']=(LAKE[0]-60,LAKE[1]+78); P['causeway']=(-452.,520.); P['crater']=(VOL[0]+58*np.cos(2.35),VOL[1]+58*np.sin(2.35))
    g=[(x,z) for x in range(-480,-380,4) for z in range(440,560,4) if H(x,z)>2.4]; P['causeway']=min(g,key=lambda q: np.hypot(q[0]+505,q[1]-560))
    # paths on an 8 m grid, then drawn and slightly benched into the slope
    c=zoom(h,.25,order=1); n=256; sl=np.hypot(*np.gradient(c,8.)); sd=np.full((N,N),1e9)
    for q in m['streams']:
        for x,y,z,w in q: j,i=int((x+HALF)/CELL),int((z+HALF)/CELL); a0,a1,b0,b1=max(i-40,0),min(i+41,N),max(j-40,0),min(j+41,N); sd[a0:a1,b0:b1]=np.minimum(sd[a0:a1,b0:b1],np.hypot(X[a0:a1,b0:b1]-x,Z[a0:a1,b0:b1]-z)-w)
    lk=np.hypot(X-LAKE[0],Z-LAKE[1])-LAKE[2]; water=np.minimum(sd,lk); wt=zoom(water,.25,order=1); cost=1+26*sl**1.5+np.where(c<.7,60,0)+np.where(wt<3,14,0)+np.where(wt<-4,80,0)+.5*np.exp(zoom(spec(60,2.6,30,300),.25,order=1)*.5); ij=lambda q:(int((q[1]+HALF)/8),int((q[0]+HALF)/8)); used=np.zeros((n,n)); paths=[]
    def go(a,b):
        D=np.full((n,n),1e18); pr={}; D[a]=0; q=[(0.,a)]
        while q:
            k,u=heapq.heappop(q)
            if u==b: break
            if k>D[u]: continue
            for dy in(-1,0,1):
                for dx in(-1,0,1):
                    v=(u[0]+dy,u[1]+dx)
                    if (dx or dy) and 2<v[0]<n-2 and 2<v[1]<n-2:
                        l=np.hypot(dx,dy); gr=abs(c[v]-c[u])/(8*l); k2=k+l*(cost[v]*(1-.55*used[v])+30*max(0,gr-.22))
                        if k2<D[v]: D[v]=k2; pr[v]=u; heapq.heappush(q,(k2,v))
        L=[b]
        while L[-1]!=a: L.append(pr[L[-1]])
        return L[::-1]
    for a,b in LINKS:
        L=go(ij(P[a]),ij(P[b]));
        for q in L: used[q]=1
        q=np.array([[(j+.5)*8-HALF,(i+.5)*8-HALF] for i,j in L]); q[0]=P[a]; q[-1]=P[b]; t=np.linspace(0,len(q)-1,max(2,int(len(q)*4))); q=np.stack([np.interp(t,range(len(q)),q[:,k]) for k in(0,1)],1); q=np.stack([gaussian_filter(q[:,k],5,mode='nearest') for k in(0,1)],1); paths.append(q)
    pd=np.full((N,N),1e9); py=np.zeros((N,N))
    for q in paths:
        y=gaussian_filter(map_coordinates(h,[(q[:,1]+HALF)/CELL-.5,(q[:,0]+HALF)/CELL-.5],order=1),5,mode='nearest')
        for (x,z),yy in zip(q,y):
            j,i=int((x+HALF)/CELL),int((z+HALF)/CELL); a0,a1,b0,b1=max(i-5,0),min(i+6,N),max(j-5,0),min(j+6,N); dd=np.hypot(X[a0:a1,b0:b1]-x,Z[a0:a1,b0:b1]-z); k=dd<pd[a0:a1,b0:b1]; pd[a0:a1,b0:b1][k]=dd[k]; py[a0:a1,b0:b1][k]=yy
    w=sm(6.5,1.6,pd)*(water>2)*(h>.4)*(lk>4); h=h*(1-w*.85)+(py-.06)*w*.85; path=sm(3.0,.7,pd+.6*spec(61,2.2,4,40))*(water>.5)*(h>.8)
    gy,gx=np.gradient(h,CELL); sl=np.hypot(gx,gy); n1=spec(70,3.0,70,620); n2=spec(71,2.9,50,420); n3=spec(72,2.4,10,120); site=np.full((N,N),1e9)
    for k,(x,z,r,f) in SITES.items():
        if r: site=np.minimum(site,np.hypot(X-x,Z-z)-r)
    ash=sm(-6,14,(h-104)/3.2+n3*3+4*sm(330,120,rv))*sm(640,420,rv); geo=np.minimum(np.hypot(X-430,Z+70)/118,np.minimum(np.hypot(X-545,Z+215)/74,np.abs(rv-66)/34+.2)); sul=sm(1.05,.45,geo+.22*n3+.12*n2); band=sm(5,12,h)*sm(122,88,h+5*n3); low=sm(.95,.55,sl)
    forest=band*low*sm(-.55,.75,n1+.35*n3+.45*np.exp(-((X+260)**2+(Z-190)**2)/(2*210**2))-.7*np.exp(-((X-430)**2+(Z+70)**2)/(2*150**2)))*(1-ash)*(1-sul)*sm(2,14,site); birch=band*low*sm(.25,1.0,n2-.25*n1+.8*np.exp(-((X-LAKE[0])**2+(Z-LAKE[1])**2)/(2*110**2)))*(1-ash)*(1-sul)*sm(1,8,site); forest=forest*(1-.75*birch); moist=np.clip(np.exp(-np.clip(water,0,99)/9)+.55*sm(1.9,.2,h)*(h<4),0,1)
    sv=lambda a,b,c_,nme: Image.fromarray((np.clip(np.stack([a,b,c_],-1),0,1)*255+.5).astype(np.uint8)).save(O+nme)
    sv(gaussian_filter(forest,1.5),gaussian_filter(birch,1.5),gaussian_filter(ash,.8),'m1.png'); sv(path,gaussian_filter(sul,.8),moist,'m2.png')
    # placements: jittered grids; kinds: see KIND
    r=np.random.default_rng(77); B=lambda f,x,z: map_coordinates(f,[(z+HALF)/CELL-.5,(x+HALF)/CELL-.5],order=1,mode='nearest'); out=[]
    def grid(step): g=np.arange(-960,960,step); x,z=np.meshgrid(g,g); x=(x+r.uniform(0,step,x.shape)).ravel(); z=(z+r.uniform(0,step,z.shape)).ravel(); return x,z,B(h,x,z)
    def put(k,x,z,sc,rot=None,yo=None): out.append(np.stack([np.full(len(x),k,float),x,z,sc,r.uniform(0,6.283,len(x)) if rot is None else rot],1))
    x,z,y=grid(4.9); F=B(forest,x,z); Bi=B(birch,x,z); pt=B(path,x,z); wa=B(water,x,z); si=B(site,x,z); q=B(sl,x,z); ok=(y>4.6)&(pt<.12)&(wa>1.6)&(si>3)&(q<.92); u=r.uniform(size=len(x)); fir=B(sm(-.3,.5,n2+.02*(h-55)),x,z); a=ok&(u<F*.60); b=ok&~a&(u<F*.60+Bi*.52); isf=r.uniform(size=len(x))<fir; put(0,x[a&isf],z[a&isf],r.uniform(.72,1.28,(a&isf).sum())); put(1,x[a&~isf],z[a&~isf],r.uniform(.75,1.25,(a&~isf).sum())); put(2,x[b],z[b],r.uniform(.72,1.22,b.sum()))
    As=B(ash,x,z); dt=ok&~a&~b&(u>.985-.05*((As>.12)&(As<.8))-.03*(B(sul,x,z)>.2)); put(3,x[dt],z[dt],r.uniform(.7,1.2,dt.sum()))
    x,z,y=grid(11.); q=B(sl,x,z); As=B(ash,x,z); wa=B(water,x,z); pt=B(path,x,z); si=B(site,x,z); u=r.uniform(size=len(x)); ok=(y>-3.5)&(pt<.1)&(si>4); a=ok&(u<.10+.22*sm(.4,1.1,q)+.16*As+.18*(wa<7)*(wa>-1)+.16*(y<1.8)); put(4,x[a],z[a],.45+2.0*r.uniform(size=a.sum())**2.6)
    x,z,y=grid(8.); cl=B(cliff,x,z); s_=B(s,x,z); q=B(sl,x,z); u=r.uniform(size=len(x)); a=(cl>.35)&(y>-2.5)&(y<17)&(q>.45)&(u<.62)&(B(site,x,z)>2); gx_,gz_=B(gx,x,z),B(gy,x,z); put(5,x[a],z[a],r.uniform(.8,1.35,a.sum()),np.arctan2(-gx_[a],-gz_[a]))
    x,z,y=grid(26.); q=B(sl,x,z); si=B(site,x,z); wa=B(water,x,z); pt=B(path,x,z); u=r.uniform(size=len(x)); u2=r.uniform(size=len(x)); ok=(y>2.5)&(q<.85)&(si>5)&(wa>3)&(pt<.1); mine=np.exp(-((x+455)**2+(z-20)**2)/(2*170**2)); Su=B(sul,x,z); As=B(ash,x,z); a=ok&(u<.20+.35*mine+.12*As); fe=a&(u2<.36+.3*mine); su=ok&~a&(u<.24+.75*(Su>.25)+.1*As)&((Su>.1)|(As>.4)); st_=a&~fe; put(6,x[st_],z[st_],r.uniform(.85,1.15,st_.sum())); put(7,x[fe],z[fe],r.uniform(.85,1.15,fe.sum())); put(8,x[su],z[su],r.uniform(.85,1.15,su.sum()))
    x,z,y=grid(15.); u=r.uniform(size=len(x)); a=(y>.3)&(y<2.6)&(u<.26)&(B(cliff,x,z)<.5); put(9,x[a],z[a],r.uniform(.8,1.2,a.sum())); F=B(forest,x,z); Bi=B(birch,x,z); wa=B(water,x,z); pt=B(path,x,z); si=B(site,x,z); ok=(y>4)&(wa>2)&(pt<.1)&(si>3)&(B(sl,x,z)<.7); a=ok&(u<.055*F+.02); put(10,x[a],z[a],r.uniform(.8,1.2,a.sum())); u=r.uniform(size=len(x)); a=ok&(u<.10*np.maximum(F,Bi)+.02); put(11,x[a],z[a],r.uniform(.8,1.2,a.sum())); u=r.uniform(size=len(x)); a=ok&(u<.10*Bi+.05*F+.015); put(12,x[a],z[a],r.uniform(.8,1.2,a.sum())); u=r.uniform(size=len(x)); a=ok&(u<.085); put(13,x[a],z[a],r.uniform(.8,1.2,a.sum()))
    pl=np.concatenate(out); o=np.lexsort((pl[:,2]//64,pl[:,1]//64)); pl=pl[o]; K=['fir','pine','birch','dead','rock','column','nstone','niron','nsulph','drift','stump','mush','berry','fibre']; print({K[i]:int((pl[:,0]==i).sum()) for i in range(len(K))},len(pl))
    m['pos']={k:[round(v[0],1),round(H(*v),2),round(v[1],1)] for k,v in P.items()}; m['paths']=[np.round(q[::6],1).tolist() for q in paths]; m['kinds']=K; json.dump(m,open(O+'meta.json','w')); np.savez(O+'final.npz',h=h,pl=pl); view2(h,pl,m,forest,birch,ash,path,sul)
def view2(h,pl,m,forest,birch,ash,path,sul):
    gy,gx=np.gradient(h,CELL); n=np.stack([-gx,np.ones_like(h),-gy],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); sh=np.clip(n@(np.array([-.55,.62,-.56])),0,1); sl=np.hypot(gx,gy); mix=lambda c,k,a: c*(1-a[...,None])+np.array(k)*a[...,None]; c=np.zeros((N,N,3))+[.43,.47,.27]; c=mix(c,[.20,.27,.17],forest); c=mix(c,[.62,.33,.14],birch*.8); c=mix(c,[.25,.22,.21],ash); c=mix(c,[.66,.62,.30],sul); c=mix(c,[.34,.33,.32],sm(.65,.95,sl)); c=mix(c,[.20,.19,.20],sm(3.2,2.2,h)); c=mix(c,[.50,.40,.28],path); w=h<0; c=np.where(w[...,None],np.array([.10,.34,.40])*np.exp(np.minimum(h,0)/20)[...,None]+[.02,.08,.12],c*(.25+.95*sh[...,None])); im=Image.fromarray((np.clip(c,0,1)**(1/1.5)*255).astype(np.uint8)); D=ImageDraw.Draw(im)
    for q in m['streams']: D.line([((x+HALF)/2,(z+HALF)/2) for x,_,z,_ in q],fill=(90,170,220),width=2)
    D.ellipse([(LAKE[0]-LAKE[2]+HALF)/2,(LAKE[1]-LAKE[2]+HALF)/2,(LAKE[0]+LAKE[2]+HALF)/2,(LAKE[1]+LAKE[2]+HALF)/2],fill=(70,140,180))
    for k,(x,y,z) in m['pos'].items(): D.ellipse([(x+HALF)/2-3,(z+HALF)/2-3,(x+HALF)/2+3,(z+HALF)/2+3],fill=(255,90,30)); D.text(((x+HALF)/2+5,(z+HALF)/2-5),f'{k} {y:.0f}',fill=(255,255,255))
    im.save(S+'prev/island.jpg',quality=90)
if __name__=='__main__':
    if 'main' in sys.argv: main()
    if 'maps' in sys.argv: maps()
