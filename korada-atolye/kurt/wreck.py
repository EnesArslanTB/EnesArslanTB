# The scrap car of the road: made from "Rusted alfa romeo old car" by mimekiru (CC BY 4.0). Wheels gone, roof pressed in, bonnet open, one corner down, almost all paint turned to rust.
import numpy as np, sys
from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=S+'out/cars/'; W=S+'free/out/cars/'; ss=lambda a,b,x: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1)); R=np.random.default_rng(11)
G=R.random((24,24)); 
def n2(x,z,f):   # smooth value noise, 0..1
    x=x*f+7.3; z=z*f+3.1; i=np.floor(x).astype(int); j=np.floor(z).astype(int); a=ss(0,1,x-i); b=ss(0,1,z-j); g=lambda p,q: G[p%24,q%24]; return (g(i,j)*(1-a)+g(i+1,j)*a)*(1-b)+(g(i,j+1)*(1-a)+g(i+1,j+1)*a)*b
AX=(1.49,-1.17); DOWN=.17
def bonnet(p):   # vertices of the lid: turned up round its rear edge
    return (np.abs(p[:,0])<.56)&(p[:,1]>.735)&(p[:,2]>.955)
def D(p):
    x,y,z=p[:,0].copy(),p[:,1].copy(),p[:,2].copy(); cab=ss(-1.45,-.75,z)*ss(1.0,.35,z); up=ss(.92,1.42,y); hit=np.exp(-((x-.18)/.55)**2-((z+.30)/.62)**2)
    y=y-up*cab*(.10+.26*hit+.07*(n2(x,z,2.3)-.5)); x=x+up*cab*(.05-.09*np.sign(x)*(1-hit)*.6)   # the roof has come down, most over the middle
    d=.045*(n2(z*1.1+y,x*2+y*1.7,2.1)-.5)*2; x=x+np.sign(x)*d*ss(.45,.8,np.abs(x))*ss(.3,.55,y)   # dents along the sides
    f=ss(1.5,2.2,z)*ss(.9,-.1,x); z=z-.17*f*(.6+.5*n2(x,y,3.)); y=y+.05*f   # the left front corner has met something
    y=y-.055*ss(-1.2,2.2,z)*ss(-.8,.8,x)-DOWN; return np.stack([x,y,z],1)
def jac(p,n,e=2e-3):   # normals follow the deformation
    c=[(D(p+np.eye(3)[k]*e)-D(p-np.eye(3)[k]*e))/(2*e) for k in range(3)]; J=np.stack(c,2); m=np.linalg.inv(J).transpose(0,2,1); v=np.einsum('nij,nj->ni',m,n); return v/np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-9)
def lid(p,n,a=np.radians(38)):
    c,s=np.cos(a),np.sin(a); o=np.array([0,.965,.975]); q=p-o; r=np.stack([q[:,0],q[:,1]*c+q[:,2]*s,-q[:,1]*s+q[:,2]*c],1); m=np.stack([n[:,0],n[:,1]*c+n[:,2]*s,-n[:,1]*s+n[:,2]*c],1); return r+o,m
def mesh():
    d=np.load(O+'rusty.npz'); out={}
    for l in range(1):
        p,n,u,I=d[f'pos{l}'].astype(float),d[f'nrm{l}'].astype(float),d[f'uv{l}'],d[f'idx{l}'].reshape(-1,3)
        w=np.zeros(len(p),bool)
        for a in AX: w|=(np.abs(p[:,0])>.55)&(np.hypot(p[:,1]-.336,p[:,2]-a)<.352)
        I=I[~w[I].all(1)]; k=np.round(p/2e-4).astype(np.int64); _,h=np.unique(k,axis=0,return_inverse=True); h=h.ravel(); par=np.arange(h.max()+1)
        def f(a):
            while par[a]!=a: par[a]=par[par[a]]; a=par[a]
            return a
        for t in h[I]: a=f(t[0]); par[f(t[1])]=a; par[f(t[2])]=a
        r=np.array([f(x) for x in h]); b=bonnet(p); L=np.zeros(len(p),bool)
        for c in np.unique(r[I[:,0]]):
            v=np.unique(I[r[I[:,0]]==c]); 
            if b[v].all() and np.ptp(p[v,0])>.8: L[v]=True
        q=D(p); m=jac(p,n); q2,m2=lid(q[L]+[0,DOWN,0],m[L]); q[L]=q2-[0,DOWN,0]; m[L]=m2; use=np.unique(I); mp=np.full(len(p),-1); mp[use]=np.arange(len(use))
        out.update({f'pos{l}':q[use].astype(np.float32),f'nrm{l}':m[use].astype(np.float32),f'uv{l}':u[use],f'idx{l}':mp[I].ravel()}); print('lod',l,'tris',len(I),'lid',L.sum(),'min',q[use].min(0).round(3),'max',q[use].max(0).round(3))
    import subprocess; b=S+'free/work/wreck'; out['pos0'].astype('<f4').tofile(b+'.p'); np.concatenate([out['nrm0'],out['uv0']],1).astype('<f4').tofile(b+'.q'); out['idx0'].astype('<u4').tofile(b+'.i'); print(subprocess.run(['node',S+'free/pipe/lods.mjs',b,'1700','520'],capture_output=True,text=True))
    for l in(1,2): i=np.fromfile(b+f'.l{l}','<u4').astype(np.int64); use=np.unique(i); mp=np.full(len(out['pos0']),-1); mp[use]=np.arange(len(use)); out.update({f'pos{l}':out['pos0'][use],f'nrm{l}':out['nrm0'][use],f'uv{l}':out['uv0'][use],f'idx{l}':mp[i]}); print('lod',l,len(i)//3,len(use))
    np.savez_compressed(W+'wreck.npz',**out)
def tex():
    N=2048; a=np.asarray(Image.open(O+'rusty_a.png').convert('RGB')).astype(np.float32)/255; n=np.asarray(Image.open(O+'rusty_n.png').convert('RGBA')).astype(np.float32)/255; H=n.shape[0]
    def fb(c,o): 
        s=np.zeros((N,N),np.float32); w=0
        for k in range(o): g=R.random((c*2**k,c*2**k)).astype(np.float32); s+=np.asarray(Image.fromarray(g).resize((N,N),Image.BICUBIC))*.55**k; w+=.55**k
        s/=w; return np.clip((s-s.mean())/s.std()*.17+.5,0,1)
    L=a.mean(2); hi=a.max(2); lo=a.min(2); sat=(hi-lo)/np.maximum(hi,1e-3); paint=ss(.30,.46,hi)*1.; rusty=ss(.25,.5,sat)*ss(.12,.22,hi); M=np.clip(np.maximum(paint,rusty),0,1); soft=np.asarray(Image.fromarray(L).resize((N//32,N//32),Image.BOX).resize((N,N),Image.BICUBIC)); det=np.clip(L/np.maximum(soft,.05),.55,1.5)
    A,B,C=fb(9,7),fb(26,6),fb(120,4); base=np.array([.235,.135,.085]),np.array([.44,.245,.125]),np.array([.60,.36,.19]); r=base[0]+(base[1]-base[0])*ss(.38,.62,B)[...,None]; r=r+(base[2]-r)*(ss(.58,.74,A)*ss(.45,.6,C)*.75)[...,None]; r=r*(.72+.56*C)[...,None]*(.55+.45*det)[...,None]
    keep=ss(.60,.68,A*.75+B*.25+.03*(C-.5))*paint; g=np.array([.30,.375,.325])*(.75+.5*C)[...,None]*(.6+.4*det)[...,None]; o=r+(g-r)*keep[...,None]; o=a*(1-M[...,None])+o*M[...,None]; u=lambda q: (np.clip(q,0,1)*255+.5).astype(np.uint8); Image.fromarray(u(o)).save(W+'wreck_a.png'); M,keep,B,C=[np.asarray(Image.fromarray(q.astype(np.float32)).resize((H,H),Image.BOX)) for q in (M,keep,B,C)]; ro=n[...,2]*(1-M)+M*np.clip(.86+.1*(C-.5)-.22*keep,0,1); me=n[...,3]*(1-M)+M*(1-.5*.18*(1-keep))
    h=B*.5+C*.35-keep*.12; gx=np.roll(h,1,1)-np.roll(h,-1,1); gy=np.roll(h,-1,0)-np.roll(h,1,0); nx=n[...,0]+M*np.clip(gx*3.2,-.2,.2); ny=n[...,1]+M*np.clip(gy*3.2,-.2,.2)
    Image.fromarray(u(np.dstack([nx,ny,ro,me]))).save(W+'wreck_n.png'); Image.fromarray(u(o)).resize((900,900),Image.LANCZOS).save(S+'prev/hurda_a.jpg',quality=85); print('paint',float(paint.mean()),'kept',float(keep.mean()))
[globals()[x]() for x in sys.argv[1:]]
