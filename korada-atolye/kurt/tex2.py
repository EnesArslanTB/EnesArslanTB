# layer 1: tufts of hair with transparent gaps (4 colours x 4 shapes); layer 2: eye, teeth, claws, tongue. out: work/tuft.npz, work/atlas.npz
import numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter, gaussian_filter1d
S='/tmp/claude-0/s/501060920150/scratchpad/free/'; rs=np.random.RandomState(11); sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
Z=512; COL=[((50,44,41),(92,81,71)),((92,79,67),(142,124,105)),((150,135,117),(203,190,172)),((26,23,22),(50,43,39))]
def cell(c0,c1,rs):
    A=np.zeros((Z,Z,3)); a=np.zeros((Z,Z)); H=np.zeros((Z,Z)); y=(np.arange(Z)+.5)[:,None]/Z; x=(np.arange(Z)+.5)[None]; nl=34; L=[]
    for i in range(nl):
        f=i/(nl-1); ln=(.97-.42*f)*rs.uniform(.86,1.03); x0=rs.uniform(.09,.91)*Z; L.append((ln,x0,rs.uniform(20,40)*(1.15-.3*f),rs.normal(0,30),rs.normal(0,26),rs.uniform(.72,1.22),rs.uniform(.55,.85),f))
    L=[(.40,Z*(.10+.80*j/8),46,0,0,rs.uniform(.80,1.05),.45,-.1) for j in range(9)]+L
    for ln,x0,w,dx,b,br,po,f in L:
        t=np.clip(y/ln,0,1); cx=x0+dx*t+b*t*t; cx=np.clip(cx,14+w*(1-t),Z-14-w*(1-t)); hw=w*np.maximum(1-t,0)**po*(1-.25*sm(.75,1,t))+.8*(t<1); d=(x-cx)/np.maximum(hw,.6); m=np.clip((1-np.abs(d))*np.maximum(hw,.6)+.5,0,1)*(y<ln); st=gaussian_filter1d(rs.rand(Z*2),1.6); st=(st-.5)/st.std()*.5; k=np.clip((d*16+Z),0,2*Z-1).astype(int); s=st[k]; col=np.array(c0)*(1-t[...,None])+np.array(c1)*t[...,None]; col=col*(br*(1+.30*s)*(1-.38*np.abs(d)**2.2)*(.70+.42*t))[...,None]; A=A*(1-m[...,None])+col*m[...,None]; a=np.maximum(a,m); H=H*(1-m)+(f+.25*(1-d*d)+.10*s)*m
    return A,a,H
def tufts():
    A=np.zeros((4*Z,4*Z,3)); a=np.zeros((4*Z,4*Z)); H=np.zeros((4*Z,4*Z))
    for r in range(4):
        for c in range(4): q=cell(*COL[r],rs); s=(slice(r*Z,(r+1)*Z),slice(c*Z,(c+1)*Z)); A[s]=q[0][::-1]; a[s]=q[1][::-1]; H[s]=q[2][::-1]
    from scipy.ndimage import distance_transform_edt; ii=distance_transform_edt(a<.5,return_distances=False,return_indices=True); A=A[ii[0],ii[1]]; dn=lambda q: q.reshape(1024,2,1024,2,-1).mean((1,3)); H=gaussian_filter(H,1.); gx=np.gradient(H,axis=1); gy=np.gradient(H,axis=0); n=np.stack([.5-np.clip(gx*1.7,-.32,.32),.5+np.clip(gy*1.7,-.32,.32)],-1); al=dn(a)[...,0]; np.savez(S+'work/tuft.npz',a=np.clip(dn(A),0,255)/255,al=np.clip(al*1.25-.05,0,1),n=dn(n),r=np.full((1024,1024),.80)); return dn(A),al
def atlas():
    N=1024; y,x=np.mgrid[0:N,0:N]/N+.5/N; y=1-y; m=np.full((N,N,3),30.); r=np.hypot(x-.25,y-.75)/.24; th=np.arctan2(y-.75,x-.25); fib=np.zeros(4096); fib=gaussian_filter1d(rs.rand(4096),4,mode='wrap'); fib=(fib-fib.mean())/fib.std(); fb=fib[((th/np.pi+1)*2048).astype(int)%4096]; mid=np.array([198,146,56]); inn=np.array([222,184,92]); out=np.array([128,82,30]); t=np.clip((r-.10)/.18,0,1)[...,None]; iris=np.where(t<.35,inn*(1-t/.35)+mid*(t/.35),mid*(1-(t-.35)/.65)+out*((t-.35)/.65))*(1+.13*fb*np.clip(1.2-t[...,0],0,1))[...,None]; e=np.where((r<.103)[...,None],np.array([8,7,7]),iris); e=e*(1-sm(.262,.300,r))[...,None]+np.array([26,18,14])*sm(.262,.300,r)[...,None]; w=sm(.33,.45,r)[...,None]; e=e*(1-w)+np.array([62,44,34])*w; q=(x<.5)&(y>=.5); m[q]=e[q]
    g=gaussian_filter(rs.rand(N,N)-.5,(9,2)); g/=g.std(); t=np.clip((y-.04)/.40,0,1)[...,None]; q=(x>=.5)&(y<.5); m[q]=((np.array([172,146,104])*(1-t)+np.array([226,216,192])*t)*(1+.03*g[...,None]))[q]; q=(x<.5)&(y<.5); m[q]=((np.array([40,34,30])*(1-t)+np.array([96,82,68])*t**1.5)*(1+.06*g[...,None]))[q]
    pp=gaussian_filter(rs.rand(N,N)-.5,2.2); pp/=pp.std(); mid_=np.exp(-((x-.75)/.012)**2); q=(x>=.5)&(y>=.5); m[q]=((np.array([170,86,84])*(1-.30*mid_[...,None])*(1+.055*pp[...,None]))*(1-.25*sm(.13,.19,np.abs(x-.75)))[...,None])[q]; ro=np.where((x<.5)&(y>=.5),.09,np.where((x>=.5)&(y<.5),.30,np.where((x>=.5),.34,.42))); nn=np.full((N,N,2),.5); gx=np.gradient(gaussian_filter(pp,1),axis=1); gy=np.gradient(gaussian_filter(pp,1),axis=0); nn[q]=np.stack([.5-gx*.10,.5+gy*.10],-1)[q]; m=np.clip(m,0,255); np.savez(S+'work/atlas.npz',a=m/255,n=nn,r=ro); return m
A,a=tufts(); m=atlas(); bg=np.array([90,110,70]); Image.fromarray(np.concatenate([np.clip(A*a+bg*(1-a) if a.ndim==3 else A*a[...,None]+bg*(1-a[...,None]),0,255),m],1).astype(np.uint8)).save(S+'prev/tuft.png')
