# the wolf's coat: every texel is painted from its place on the body (rest pose), hair strokes follow the lie of the fur. out: work/coat.npz (a, n, r) 1024
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); import numpy as np, numba as nb, time
from scipy import ndimage as ni
from PIL import Image
from remesh import Surf
import w2, rig
S='/tmp/claude-0/s/501060920150/scratchpad/free/'; R=int(sys.argv[1]) if len(sys.argv)>1 and sys.argv[1].isdigit() else 2048
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
@nb.njit(cache=True)
def ras(U,PF,NF,L,R):   # U: nf,3,2 texel coordinates
    pos=np.zeros((R,R,3),np.float32); nor=np.zeros((R,R,3),np.float32); fi=np.full((R,R),-1,np.int32)
    for t in range(len(U)):
        ax,ay=U[t,0]; bx,by=U[t,1]; cx,cy=U[t,2]; d=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay)
        if abs(d)<1e-9: continue
        x0=max(0,int(min(ax,bx,cx)-1)); x1=min(R-1,int(max(ax,bx,cx)+1)); y0=max(0,int(min(ay,by,cy)-1)); y1=min(R-1,int(max(ay,by,cy)+1))
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                px=x+.5; py=y+.5; s=((px-ax)*(cy-ay)-(cx-ax)*(py-ay))/d; q=((bx-ax)*(py-ay)-(px-ax)*(by-ay))/d; e=-1e-3
                if s>=e and q>=e and s+q<=1-e:
                    fi[y,x]=t
                    for k in range(3): pos[y,x,k]=PF[t,0,k]*(1-s-q)+PF[t,1,k]*s+PF[t,2,k]*q; nor[y,x,k]=NF[t,0,k]*(1-s-q)+NF[t,1,k]*s+NF[t,2,k]*q
    return pos,nor,fi
@nb.njit(cache=True)
def h3(i,j,k,s):
    n=(i*374761393+j*668265263+k*2147483647+s*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; n^=n>>16; return (n&0xffffff)/16777215.
@nb.njit(cache=True)
def vn(x,y,z,s):
    i=int(np.floor(x)); j=int(np.floor(y)); k=int(np.floor(z)); u=x-i; v=y-j; w=z-k; u=u*u*(3-2*u); v=v*v*(3-2*v); w=w*w*(3-2*w); r=0.
    for a in range(2):
        for b in range(2):
            for c in range(2): r+=(u if a else 1-u)*(v if b else 1-v)*(w if c else 1-w)*h3(i+a,j+b,k+c,s)
    return r
@nb.njit(cache=True)
def noise(P,f,s):
    o=np.empty(len(P),np.float32)
    for i in range(len(P)): o[i]=vn(P[i,0]*f,P[i,1]*f,P[i,2]*f,s)
    return o
@nb.njit(cache=True)
def strokes(P,D,f,ln,n,s):   # noise smeared along the hair
    o=np.empty(len(P),np.float32)
    for i in range(len(P)):
        r=0.; w=0.
        for k in range(n):
            t=(k+.5)/n*2-1; g=1-t*t; r+=g*vn((P[i,0]+D[i,0]*t*ln)*f,(P[i,1]+D[i,1]*t*ln)*f,(P[i,2]+D[i,2]*t*ln)*f,s); w+=g
        o[i]=r/w
    return o
def unit(o): return (o-o.mean())/max(o.std(),1e-9)
nrm=lambda v: v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def flow(P,L):   # where the hair points to
    x,y,z=P.T; n=len(P); F=np.tile([.0,-.34,-1.],(n,1)); mix=lambda F,v,w: F*(1-w[:,None])+np.asarray(v,float)*w[:,None]
    F=mix(F,[.0,-.75,-.70],sm(.30,.42,z)*sm(.42,.55,y)); F=mix(F,[0,-1.,-.12],sm(.33,.41,z)*(1-sm(.50,.62,y))); F=mix(F,[0,-.05,-1.],(1-sm(.42,.50,y))*(1-sm(.22,.30,z))*sm(-.20,-.12,z)); F=mix(F,[0,-1.,-.42],(1-sm(-.24,-.12,z))*(1-sm(.52,.64,y)))
    lg=(L==2)|(L==3); F[lg]=[0,-1.,-.16]; pw=lg&(y<.075); F[pw]=[0,-.45,.9]; hk=(L==3)&(y<.26)&(y>.075); F[hk]=[0,-1.,.02]
    hd=(L==1)|(L==8); f=np.stack([.32*sm(.0,.05,x)*np.ones(n),.55-.85*sm(.02,.07,x)-.35*(1-sm(.70,.78,y)),-np.ones(n)*.95],1); f=np.where((z>.60)[:,None],np.stack([.10*np.ones(n),.12-.3*(1-sm(.70,.735,y)),-np.ones(n)],1),f); F[hd]=f[hd]; ch=hd&(z<.53)&(y<.80); F[ch]=[.25,-.62,-.72]
    er=(L==5)|(L==6); F[er]=[.22,.95,-.1]; t=L==4; F[t]=[0,-.80,-.60]; tp=t&(y>.52); F[tp]=[0,-.62,-.78]; return F
def paint(P,N,L,sf):   # colours 0..255 (sRGB) and height field
    x,y,z=P.T; F=flow(P,L); F=nrm(F-N*(F*N).sum(1,keepdims=True)); t0=time.time()
    s1=unit(strokes(P,F,950.,.0085,18,1)); s2=unit(strokes(P,F,430.,.013,12,2)); tf=unit(strokes(P,F,105.,.020,8,3)); bl=noise(P,26.,4)*.6+noise(P,55.,5)*.4-.5; print('noise',round(time.time()-t0,1),flush=True)
    # places where two colours meet: shifted along the hair, so that the light hair lies over the dark one in tufts
    j=(s1*.0035+s2*.006+tf*.010)[:,None]; Q=P+F*j+np.stack([noise(P,34.,6)-.5,noise(P,34.,7)-.5,noise(P,34.,8)-.5],1)*.030; hq=P+F*j*.45+np.stack([noise(P,80.,6)-.5,noise(P,80.,7)-.5,noise(P,80.,8)-.5],1)*.008
    X,Y,Z=Q.T; hx,hy,hz=hq.T; C=lambda *c: np.array(c,float)
    back=C(70,63,58); saddle=C(43,39,37); flank=C(108,95,83); buff=C(138,119,99); cream=C(176,162,145); white=C(202,191,176); rust=C(122,92,66); dark=C(30,27,26)
    c=np.tile(flank,(len(P),1)); mix=lambda c,v,w: c*(1-w[:,None])+v*w[:,None]
    top=np.interp(Z,[-.40,-.30,-.10,.10,.25,.36,.46],[.60,.66,.695,.705,.72,.765,.80])   # height of the back line without fur
    d=top-Y   # depth below the back
    c=mix(c,back,1-sm(.05,.15,d)); c=mix(c,saddle,.85*(1-sm(.015,.085,d+.02*np.abs(Z-.05)))*sm(-.36,-.26,Z)); c=mix(c,saddle,.60*(1-sm(.0,.055,np.abs(d-.115-.10*sm(.20,.34,Z))))*sm(.16,.24,Z)*(1-sm(.33,.40,Z)))   # cape behind the shoulder
    c=mix(c,buff,.62*sm(.13,.21,d)*(1-sm(.34,.44,Z))); low=1-sm(.425,.505,Y+.25*np.abs(X)*0); c=mix(c,cream,.85*low*(1-sm(.40,.46,Z))); c=mix(c,cream,.80*sm(.33,.43,Z)*(1-sm(.50,.60,Y))*(1-.6*sm(.05,.12,X))); c=mix(c,buff,.45*sm(.30,.40,Z)*sm(.56,.62,Y)*(1-sm(.70,.76,Y)))
    # neck: grizzled with a lighter ruff below the cheeks
    c=mix(c,flank*.92,.7*sm(.36,.44,Z)*sm(.70,.76,Y)); c=mix(c,cream*.96,.62*sm(.40,.46,Z)*(1-sm(.66,.73,Y))*sm(.52,.60,Y))
    # legs
    lf=(1-sm(.40,.48,Y))*sm(.20,.24,Z)*(1-sm(.36,.42,Z)); lh=(1-sm(.36,.46,Y))*(1-sm(-.16,-.10,Z)); leg=np.where(L==2,1.,np.where(L==3,1.,np.maximum(lf*(X>.055),lh*(X>.045))*(Y<.46))); tan_=C(150,129,105); out=sm(-.35,.45,N[:,0]); c=mix(c,tan_,.85*leg*(.35+.65*out)); c=mix(c,cream,.80*leg*(1-out)); c=mix(c,C(178,166,150),.75*leg*(1-sm(.06,.17,Y)))
    st=np.exp(-((X-.095)/.011)**2)*sm(.15,.7,N[:,2])*sm(.13,.20,Y)*(1-sm(.36,.42,Y))*(L==2); c=mix(c,back*.9,.60*st); c=mix(c,flank*.85,.55*leg*sm(.24,.34,Y)*out*(L==3))
    # tail
    t=L==4; ax=np.clip((.62-Y)/.36,0,1); up=sm(-.2,.6,N[:,1]*.77-N[:,2]*.63+.25); tc=buff*np.ones((len(P),1)); tc=mix(tc,back*.95,.75*up); tc=mix(tc,cream*.92,.55*(1-up)*(1-sm(.6,.8,ax))); tc=mix(tc,saddle*.8,.75*np.exp(-((ax-.24)/.07)**2)*up); tc=mix(tc,dark,.93*sm(.70,.84,ax)); w=np.where(t,1.,(1-sm(-.375,-.340,Z))*sm(.50,.58,Y)*(L==0)); c=mix(c,tc,w)
    # head
    hd=(L==1)|(L==8)|(L==5)|(L==6); H=np.tile(C(112,99,85),(len(P),1)); mz=sm(.575,.625,hz)
    H=mix(H,C(84,75,67),.75*sm(.825,.865,hy)*(1-sm(.045,.075,hx))); H=mix(H,C(74,65,59),.45*np.exp(-(hx/.010)**2)*sm(.79,.82,hy)); H=mix(H,C(150,134,116),.80*np.exp(-(((hx-.040)/.016)**2+((hy-.830)/.013)**2+((hz-.560)/.030)**2)))   # light spots over the eyes
    ck=1-sm(.742,.795,hy+.16*(hz-.56)); H=mix(H,C(190,177,160),.88*ck*sm(.47,.50,hz)*(1-.35*np.exp(-((hz-.505)/.020)**2))); H=mix(H,C(126,104,82),.80*mz*sm(.722,.748,hy)*(1-sm(.018,.032,hx)*(1-sm(.738,.75,hy)))); H=mix(H,C(200,190,175),.86*mz*(1-sm(.716,.738,hy))); H=mix(H,C(116,90,68),.50*np.exp(-(((hx-.036)/.020)**2+((hy-.768)/.014)**2+((hz-.592)/.024)**2)))
    H=mix(H,C(92,80,70),.65*np.exp(-((hz-.492)/.018)**2)*sm(.02,.06,hx)*sm(.735,.80,hy)*(1-sm(.86,.89,hy)))   # dark edge of the cheek
    e=P-np.array(w2.EYE); re=np.linalg.norm(e,axis=1); al=e@np.array([-.35,.12,.93]); lo=e@np.array([.60,.45,-.66]); rim=1-sm(w2.ER+.0022,w2.ER+.0068,re+.10*np.maximum(0,-np.abs(e[:,1])+0)); H=mix(H,C(24,20,19),.95*rim); tear=np.exp(-((e[:,1]+.40*al+.004)/.0028)**2)*sm(.008,.013,al)*(1-sm(.020,.034,al))*(re<.045); H=mix(H,C(38,31,28),.80*tear); tail_=np.exp(-((e[:,1]-.28*lo)/.0036)**2)*sm(.009,.014,lo)*(1-sm(.022,.042,lo))*(re<.05); H=mix(H,C(56,47,41),.75*tail_)
    H[L==8]=C(16,13,12); 
    # ears
    eh=np.clip((hy-.888)/.055,0,1); ex=C(118,93,70)*np.ones((len(P),1)); ex=mix(ex,C(70,58,49),.7*eh); H=np.where((L==6)[:,None],ex,H); inn=C(172,154,134)*np.ones((len(P),1)); ec=np.array([.074,.905,.540]); ed=np.linalg.norm((P-ec)*[1.35,.72,.6],axis=1); inn=mix(inn,C(92,70,60),.70*(1-sm(.006,.020,ed))); H=np.where((L==5)[:,None],inn,H)
    H=mix(H,C(66,56,49),.55*sm(.86,.885,hy)*(1-sm(.892,.905,hy))*(L==1)*sm(.03,.05,hx)*(N[:,2]<.2)); hw=np.where(hd,1.,0.)*sm(.455,.485,Z+.35*(Y-.75)); c=mix(c,H,hw)
    # strokes: every hair with a darker root and a lighter end, more contrast on the back
    k=np.where(hd,.115,.165)*np.where(L==4,1.1,1.)*np.where((L==2)|(L==3),.62,1.); k=k*(1-.45*sm(150,195,c.mean(1))); g=1+k*(s1*.60+s2*.62)+np.where(hd,.03,.085)*tf*np.where((L==2)|(L==3),.4,1.)+.10*bl; c=c*np.clip(g,.38,1.75)[:,None]; c+=(np.array([5,1,-5])*bl[:,None]*1.6+np.array([2.2,.2,-2.2])*s2[:,None])
    hgt=(s1*.55+s2*.65)*.00042+tf*.0011; hgt=np.where(hd,hgt*.55,hgt); hgt=np.where((L==2)|(L==3),hgt*.6,hgt); ro=np.full(len(P),.82)
    # bare skin: nose, lips, mouth, soles
    nz=sm(.6540,.6585,z+.30*(y-.72)-.10*x)*sm(.7010,.7055,y)*(1-sm(.0195,.0225,x+.25*np.abs(y-.72))); grain=noise(P,900.,9)-.5; skin=C(27,25,26)*np.ones((len(P),1))*(1+.5*grain)[:,None]; c=mix(c,skin,nz); ro=ro*(1-nz)+.42*nz; hgt=hgt*(1-nz)+nz*grain*.0006
    ul=w2.pch(np.minimum(z,.70),w2.UPL)[...,0]; ll=ul-(z-.548)*np.tan(w2.JO)-.0012; lip=(np.exp(-np.maximum(0,y-ul)/.0030)*(y>ul-.004)+np.exp(-np.maximum(0,ll-y)/.0030)*(y<ll+.004))*sm(.572,.584,z)*(1-sm(.690,.70,z)*0); lip=np.clip(lip,0,1)*(L==1); c=mix(c,C(30,25,25),.95*sm(.35,.75,lip)); ro=ro*(1-lip)+.5*lip; cor=np.exp(-(((z-.575)/.016)**2+((y-.7125)/.0035)**2))*(L==1); c=mix(c,C(34,28,27),.85*np.clip(cor*1.3,0,1))
    m=L==7; if_=C(116,52,50)*np.ones((len(P),1)); if_=if_*(1+.35*grain+.18*np.sin(z*900)*(y>ul-.012))[:,None]; if_=mix(if_,C(52,26,26),1-sm(.555,.62,z)); c[m]=if_[m]; ro[m]=.38; hgt[m]=0
    so=L==9; pad=C(38,34,33)*(1+.4*grain)[:,None]; c[so]=pad[so]; ro[so]=.75
    # shade in the hollows
    ao=np.ones(len(P)); 
    for q,wq in((.006,.20),(.014,.24),(.030,.26),(.060,.24)): dd=sf.d(P+N*q); ao-=wq*np.clip(1-dd/q,0,1.)
    ao=np.clip(ao,.25,1); ao=np.where(m,np.clip(ao*1.1,.3,1),ao); c=c*(.40+.60*ao)[:,None]; under=.90+.10*sm(-.8,.5,N[:,1]); c=c*under[:,None]; return np.clip(c,4,250),hgt,ro,ao
def main():
    z=np.load(S+'work/h0uv.npz'); P,F,uv,L=z['P'],z['F'],z['uv'],z['L']; v=np.load(S+'work/half.npz'); sf=Surf(v['D'],v['o'],float(v['h'])); Nv=sf.n(P); x0=P[:,0]<1e-6; Nv[x0,0]=0; Nv=nrm(Nv)
    U=np.stack([uv[...,0]*R,(1-uv[...,1])*R],-1); pos,nor,fi=ras(U,P[F],Nv[F],L,R); m=fi>=0; p=pos[m].astype(float); n=nrm(nor[m].astype(float)); lab=L[fi[m]]; print('texels',m.mean().round(3),flush=True)
    pt=sf.proj(p.copy(),2); nt=sf.n(pt); nt=np.where(((nt*n).sum(1)>.2)[:,None],nt,n); c,h,ro,ao=paint(pt,nt,lab,sf)
    # directions of u and v on the surface, face by face
    a,b,cc=P[F[:,0]],P[F[:,1]],P[F[:,2]]; e1,e2=b-a,cc-a; fn=np.cross(e1,e2); d2=(fn**2).sum(1,keepdims=True); gu=np.cross(e2,fn)/d2; gv=np.cross(fn,e1)/d2; du1=uv[:,1]-uv[:,0]; du2=uv[:,2]-uv[:,0]; Tu=nrm(gu*du1[:,:1]+gv*du2[:,:1]); Tv=nrm(gu*du1[:,1:]+gv*du2[:,1:]); f=fi[m]
    T=nrm(Tu[f]-n*(Tu[f]*n).sum(1,keepdims=True)); B=nrm(Tv[f]-n*(Tv[f]*n).sum(1,keepdims=True)); q=np.stack([(nt*T).sum(1),(nt*B).sum(1)],1); q=np.where(np.isin(lab,[7,8])[:,None],0,q)
    H=np.zeros((R,R)); H[m]=h; ii=ni.distance_transform_edt(~m,return_distances=False,return_indices=True); H=H[ii[0],ii[1]]; gy,gx=np.gradient(H); den=np.sqrt(np.abs(np.cross(du1,du2))/np.sqrt(d2[:,0]))*R; den=den[f]; q[:,0]-=gx[m]*den; q[:,1]+=gy[m]*den; l=np.linalg.norm(q,axis=1,keepdims=True); q=q*np.minimum(1,.75/np.maximum(l,1e-9))
    A=np.zeros((R,R,3)); A[m]=c; NN=np.full((R,R,2),.5); NN[m]=q*.5+.5; Q=np.zeros((R,R)); Q[m]=ro; A=A[ii[0],ii[1]]; NN=NN[ii[0],ii[1]]; Q=Q[ii[0],ii[1]]; k=R//1024; dn=lambda a: a.reshape(1024,k,1024,k,-1).mean((1,3)); lin=(A/255)**2.2; A=dn(lin)**(1/2.2); np.savez(S+'work/coat.npz',a=A.astype(np.float32),n=dn(NN).astype(np.float32),r=dn(Q)[...,0].astype(np.float32),m=dn(m.astype(float))[...,0]>.01); print('mean',(A.reshape(-1,3)[(dn(m.astype(float))[...,0]>.5).ravel()].mean(0)*255).round(),'normal std',dn(NN).std((0,1))*255)
    Image.fromarray((np.concatenate([A,np.concatenate([dn(NN),dn(Q)],-1)],1)*255).astype(np.uint8)).save(S+'prev/coat.png')
if __name__=='__main__': main()
