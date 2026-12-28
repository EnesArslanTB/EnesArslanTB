# splits the broad needles of the supplied pine picture into fine ones along their own direction; keeps outline and layout
import numpy as np, sys
from PIL import Image
from scipy import ndimage as nd
S='/tmp/claude-0/s/501060920150/scratchpad/'; T1=S+'src/usertree1/textures/'
def fine(size=512,ss=3,seed=3):
    W=512*ss//1; f=lambda p,m: np.asarray(Image.open(p).convert(m).resize((W,W),Image.BICUBIC)).astype(np.float32)/255
    c=f(T1+'Leavs_basecolor_.tga.png','RGB'); a=f(T1+'Leavs_Opacity.png','L'); R=np.random.default_rng(seed); g=nd.gaussian_filter(a*.7+c.mean(2)*1.6*a,ss*.6)
    gx=np.gradient(g,axis=1); gy=np.gradient(g,axis=0); s=ss*2.6; xx,yy,xy=[nd.gaussian_filter(q,s) for q in(gx*gx,gy*gy,gx*gy)]; th=.5*np.arctan2(2*xy,xx-yy)+np.pi/2; dx,dy=np.cos(th),np.sin(th); coh=np.sqrt((xx-yy)**2+4*xy**2)/(xx+yy+1e-9)
    n=nd.gaussian_filter(R.random((W,W)).astype(np.float32),ss*.42); n=(n-n.mean())/n.std(); yy0,xx0=np.mgrid[0:W,0:W].astype(np.float32); acc=n.copy(); L=int(ss*11)
    for sg in(1,-1):
        x,y=xx0.copy(),yy0.copy(); px,py=dx*sg,dy*sg
        for i in range(L):
            x+=px; y+=py; xi=np.clip(x.round().astype(int),0,W-1); yi=np.clip(y.round().astype(int),0,W-1); acc+=n[yi,xi]*(1-i/L); qx,qy=dx[yi,xi],dy[yi,xi]; k=np.sign(qx*px+qy*py); k[k==0]=1; px,py=qx*k,qy*k
    r=np.argsort(np.argsort(acc.ravel())).reshape(W,W)/(W*W); in_=nd.distance_transform_edt(a>.5)/ss
    # needles: keep the middle of each old blade, open thin gaps, let a few hairs reach past its edge
    gap=np.where(in_>0,np.clip(1.15-in_*.18,.25,1.),1.); keep=(a>.5)&(r>.36*gap); fr=nd.binary_dilation(a>.5,iterations=int(ss*1.7))&(r>.80); al=(keep|fr).astype(np.float32)
    wood=(c[...,0]>c[...,1]*1.12)&(a>.5)&(yy0<W*.22)&(xx0<W*.63)&(c[...,0]>.12); al[wood]=1; i=nd.distance_transform_edt(a<.5,return_distances=False,return_indices=True); c=c[i[0],i[1]]; wd=wood[i[0],i[1]]
    lum=(c@np.array([.35,.55,.1],np.float32)); lum=np.maximum(lum/np.percentile(lum[a>.5],92),.16+.25*(xx0+yy0)/W*.0); v=r[...,None]; big=nd.gaussian_filter(R.random((W,W)).astype(np.float32),ss*22); big=((big-big.min())/np.ptp(big))[...,None]
    col=(np.array([.150,.205,.100])*(1-v)+np.array([.315,.385,.165])*v); col=col*(1-big*.35)+np.array([.235,.345,.215])*(big*.35); col=col*(.30+.85*lum[...,None]); tip=np.clip(1-in_/3.,0,1)[...,None]*v; col=col+tip*np.array([.045,.035,.0]); g0=col.mean(2,keepdims=True); col=(g0+(col-g0)*.86)*.88; col=np.where(wd[...,None],c*np.array([.9,.86,.9]),col)
    hgt=nd.gaussian_filter(r*.5+np.clip(in_/6,0,1)*.8,ss*.35); nx=np.gradient(hgt,axis=1)*ss*1.1; ny=-np.gradient(hgt,axis=0)*ss*1.1; N=np.dstack([.5-nx*.5,.5-ny*.5]).clip(0,1); d=lambda q: np.asarray(Image.fromarray((np.clip(q,0,1)*255).astype(np.uint8)).resize((size,size),Image.LANCZOS)).astype(np.float32)/255
    return d(col),d(al),np.dstack([d(np.dstack([N,np.full((W,W),.5)]))[...,:2]])
if __name__=='__main__':
    c,a,n=fine(); o=np.array([.6,.68,.75])*(1-a[...,None])+c*a[...,None]; Image.fromarray((np.concatenate([o,np.dstack([n,np.ones(a.shape)])],1)*255).astype(np.uint8)).resize((2048,1024)).save(S+'prev/pinefine.png')
