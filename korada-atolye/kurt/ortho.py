# quick measuring pictures: straight views with a grid in metres
import numpy as np, numba as nb, sys
from PIL import Image, ImageDraw
@nb.njit(cache=True)
def _ras(U,V,D,C,F,w,h):
    z=np.full((h,w),-1e9); im=np.zeros((h,w,3)); 
    for t in range(len(F)):
        a,b,c=F[t]; x0=max(0,int(min(U[a],U[b],U[c]))); x1=min(w-1,int(max(U[a],U[b],U[c]))+1); y0=max(0,int(min(V[a],V[b],V[c]))); y1=min(h-1,int(max(V[a],V[b],V[c]))+1); d=(U[b]-U[a])*(V[c]-V[a])-(U[c]-U[a])*(V[b]-V[a])
        if d==0: continue
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                s=((x-U[a])*(V[c]-V[a])-(U[c]-U[a])*(y-V[a]))/d; q=((U[b]-U[a])*(y-V[a])-(x-U[a])*(V[b]-V[a]))/d
                if s>=-1e-9 and q>=-1e-9 and s+q<=1+1e-9:
                    e=D[a]+s*(D[b]-D[a])+q*(D[c]-D[a])
                    if e>z[y,x]:
                        z[y,x]=e
                        for k in range(3): im[y,x,k]=C[a,k]+s*(C[b,k]-C[a,k])+q*(C[c,k]-C[a,k])
    return z,im
def vnorm(P,F):
    a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]]; n=np.cross(b-a,c-a); N=np.zeros_like(P); [np.add.at(N,F[:,k],n) for k in range(3)]; return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
VW={'left':(2,1,0,-1,1),'right':(2,1,0,1,-1),'front':(0,1,2,1,1),'back':(0,1,2,-1,-1),'top':(2,0,1,-1,1),'bottom':(2,0,1,-1,-1)}   # u axis, v axis, depth axis, sign u, sign depth
def view(P,F,v,box,ppm,col=None,N=None,step=.05,pts=None,lab=1):   # box = (u0,u1,v0,v1) in metres
    au,av,ad,su,sd=VW[v]; N=vnorm(P,F) if N is None else N; L=np.array([.35*(1 if v!='right' else 1),.75,.55]); L=np.eye(3)[ad]*sd*.62+np.array([0,.55,0])+np.eye(3)[au]*su*-.35; L/=np.linalg.norm(L); l=np.clip(N@L,0,1)*.8+.2; C=np.repeat(l[:,None],3,1) if col is None else col*l[:,None]*1.2
    u0,u1,v0,v1=box; w=int((u1-u0)*ppm); h=int((v1-v0)*ppm); U=((P[:,au]-u0) if su>0 else (u1-P[:,au]))*ppm; Vv=(v1-P[:,av])*ppm; z,im=_ras(U,Vv,P[:,ad]*sd,C.astype(float),F.astype(np.int64),w,h); im=np.where((z>-1e8)[...,None],im,.86); I=Image.fromarray((np.clip(im,0,1)**(1/2.2)*255).astype(np.uint8)); d=ImageDraw.Draw(I)
    for k in range(int(np.ceil(u0/step)),int(u1/step)+1):
        x=((k*step-u0) if su>0 else (u1-k*step))*ppm; d.line([x,0,x,h],fill=(90,120,220) if k%2==0 else (150,170,230)); lab and k%2==0 and d.text((x+2,h-12),f'{k*step:.2f}',fill=(200,30,30))
    for k in range(int(np.ceil(v0/step)),int(v1/step)+1):
        y=(v1-k*step)*ppm; d.line([0,y,w,y],fill=(90,120,220) if k%2==0 else (150,170,230)); lab and k%2==0 and d.text((2,y+1),f'{k*step:.2f}',fill=(200,30,30))
    if pts is not None:
        for n,p in pts.items():
            x=((p[au]-u0) if su>0 else (u1-p[au]))*ppm; y=(v1-p[av])*ppm; d.ellipse([x-3,y-3,x+3,y+3],fill=(255,40,40)); d.text((x+4,y-5),n,fill=(0,90,0))
    return I
def sheet(L,out,cols=2):
    n=cols; rows=[L[i:i+n] for i in range(0,len(L),n)]; W=max(sum(a.width for a in r) for r in rows); H=sum(max(a.height for a in r) for r in rows); s=Image.new('RGB',(W,H),(255,255,255)); y=0
    for r in rows:
        x=0
        for a in r: s.paste(a,(x,y)); x+=a.width
        y+=max(a.height for a in r)
    s.save(out,quality=90)
if __name__=='__main__':
    z=np.load(sys.argv[1]); P,F=z['P'],z['F']; C=z['C'] if 'C' in z.files else None
    sheet([view(P,F,'right',(-.75,.70,0,.96),900,C),view(P,F,'front',(-.24,.24,0,.96),900,C),view(P,F,'top',(-.75,.70,-.24,.24),900,C),view(P,F,'back',(-.24,.24,0,.96),900,C)],sys.argv[2],2)
