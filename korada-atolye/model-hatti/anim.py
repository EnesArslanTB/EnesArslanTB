# retarget Mesh2Motion (CC0) clips onto the MakeHuman game rig
import numpy as np, glob, os, sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe')
from skel import load, acc
S='/tmp/claude-0/s/501060920150/scratchpad/'; C=S+'src/clips/'
def qmul(a,b):
    ax,ay,az,aw=np.moveaxis(a,-1,0); bx,by,bz,bw=np.moveaxis(b,-1,0)
    return np.stack([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz],-1)
def qinv(q): return q*np.array([-1,-1,-1,1.])
def qrot(q,v): v4=np.concatenate([v,np.zeros(v.shape[:-1]+(1,))],-1); return qmul(qmul(q,v4),qinv(q))[...,:3]
def nrm(v): return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-12)
def qarc(a,b):
    a=nrm(np.asarray(a,float)); b=nrm(np.asarray(b,float)); d=a@b; c=np.cross(a,b); return nrm(np.array([*c,1+d])) if d>-.9999 else np.array([1.,0,0,0])
def m2q(m):
    from scipy.spatial.transform import Rotation as R; return R.from_matrix(m).as_quat()
def frame(a,b):  # orthonormal frame from two vectors
    x=nrm(a); z=nrm(np.cross(x,b)); y=np.cross(z,x); return np.stack([x,y,z],1)
class Src:
    def __init__(s,path):
        s.j,s.b=load(path); n=s.j['nodes']; s.names=[x.get('name',f'n{i}') for i,x in enumerate(n)]; s.par=[-1]*len(n)
        for i,x in enumerate(n):
            for c in x.get('children',[]): s.par[c]=i
        s.T=np.array([x.get('translation',[0,0,0]) for x in n],float); s.R=np.array([x.get('rotation',[0,0,0,1]) for x in n],float); s.Sc=np.array([x.get('scale',[1,1,1]) for x in n],float)
        s.order=[]; 
        def walk(i): s.order.append(i); [walk(c) for c in n[i].get('children',[])]
        [walk(i) for i in range(len(n)) if s.par[i]<0]
    def glob(s,T,R):
        F=R.shape[0]; GR=np.zeros_like(R); GP=np.zeros((F,len(s.par),3)); GS=np.ones((F,len(s.par),1))
        for i in s.order:
            p=s.par[i]; sc=s.Sc[i][0]
            if p<0: GR[:,i]=R[:,i]; GP[:,i]=T[:,i]; GS[:,i]=sc
            else: GR[:,i]=qmul(GR[:,p],R[:,i]); GP[:,i]=GP[:,p]+qrot(GR[:,p],T[:,i]*GS[:,p]); GS[:,i]=GS[:,p]*sc
        return GR,GP
    def rest(s): r,p=s.glob(s.T[None],s.R[None]); return r[0],p[0]
    def clip(s,fps=24):
        a=s.j['animations'][0]; ch=[]; dur=0
        for c in a['channels']:
            q=a['samplers'][c['sampler']]; t=acc(s.j,s.b,q['input'])[:,0].astype(float); v=acc(s.j,s.b,q['output']).astype(float); ch.append((c['target']['node'],c['target']['path'],t,v)); dur=max(dur,t[-1])
        F=max(2,int(round(dur*fps))+1); tt=np.linspace(0,dur,F); T=np.repeat(s.T[None],F,0); R=np.repeat(s.R[None],F,0)
        for n,p,t,v in ch:
            if p=='scale': continue
            i=np.clip(np.searchsorted(t,tt,side='right')-1,0,len(t)-1); k=np.minimum(i+1,len(t)-1); f=np.where(k>i,(tt-t[i])/np.maximum(t[k]-t[i],1e-9),0)[:,None]; A=v[i]; B=v[k].copy()
            if p=='rotation': B[(A*B).sum(1)<0]*=-1; R[:,n]=nrm(A*(1-f)+B*f)
            else: T[:,n]=A*(1-f)+B*f
        return tt,T,R
def quatfix(q):
    for f in range(1,len(q)): m=(q[f]*q[f-1]).sum(-1)<0; q[f][m]*=-1
    return q
class Retarget:
    def __init__(s,names,par,J,T):
        s.names=list(names); s.par=list(par); s.J=np.array(J,float); s.T=np.array(T,float); s.A={}
    def setup(s,src):
        sR,sP=src.rest(); si={n.lower():i for i,n in enumerate(src.names)}; s.map=[si.get(n.lower(),-1) for n in s.names]; s.si=si; s.sR0=sR; ti=s.names.index; s.Aq=np.tile([0,0,0,1.],(len(s.names),1))
        J=s.J; sp=lambda n: sP[si[n]]; tj=lambda n: J[ti(n)]
        kids={i:[k for k,p in enumerate(s.par) if p==i] for i in range(len(s.names))}
        main={'pelvis':'spine_01','spine_01':'spine_02','spine_02':'spine_03','spine_03':'neck_01','neck_01':'head'}
        for sd in 'lr':
            main.update({f'clavicle_{sd}':f'upperarm_{sd}',f'upperarm_{sd}':f'lowerarm_{sd}',f'lowerarm_{sd}':f'hand_{sd}',f'thigh_{sd}':f'calf_{sd}',f'calf_{sd}':f'foot_{sd}'})
            for f in('index','middle','ring','pinky','thumb'): main.update({f'{f}_01_{sd}':f'{f}_02_{sd}',f'{f}_02_{sd}':f'{f}_03_{sd}'})
        for a,b in main.items():
            if a in s.names and b in s.names and a in si and b in si: s.Aq[ti(a)]=qarc(tj(b)-tj(a),sp(b)-sp(a))
        s.Aq[ti('head')]=[0,0,0,1]
        for sd in 'lr':
            for q,(m,u,v) in {f'hand_{sd}':(f'middle_01_{sd}',f'index_01_{sd}',f'pinky_01_{sd}'),}.items():
                Ft=frame(tj(m)-tj(q),tj(v)-tj(u)); Fs=frame(sp(m)-sp(q),sp(v)-sp(u)); s.Aq[ti(q)]=m2q(Fs@Ft.T)
                hq=s.Aq[ti(q)]
                # fingers: hand frame first, then the remaining arc, keeps the curl axes right
                for f in('index','middle','ring','pinky','thumb'):
                    for k in(1,2,3):
                        a=f'{f}_0{k}_{sd}'; b=f'{f}_0{k+1}_{sd}'
                        if a in s.names and a in si:
                            if k<3: s.Aq[ti(a)]=qmul(qarc(qrot(hq,tj(b)-tj(a)),sp(b)-sp(a)),hq)
                            else: s.Aq[ti(a)]=s.Aq[ti(f'{f}_02_{sd}')]
            a,b=f'foot_{sd}',f'ball_{sd}'
            if b in si: d1=tj(b)-tj(a); d2=sp(b)-sp(a); yaw=lambda d: np.arctan2(d[0],d[2]); w=yaw(d2)-yaw(d1); s.Aq[ti(a)]=[0,np.sin(w/2),0,np.cos(w/2)]; s.Aq[ti(b)]=s.Aq[ti(a)]
        leg=lambda P,I: np.linalg.norm(P[I('thigh_l')]-P[I('calf_l')])+np.linalg.norm(P[I('calf_l')]-P[I('foot_l')])
        s.k=leg(J,ti)/leg(sP,lambda n:si[n]); s.hip0=sP[si['pelvis']]; s.toe0=min(sP[si['ball_l']][1],sP[si['foot_l']][1])
    def run(s,path,fps=24):
        src=Src(path); 
        if not hasattr(s,'k'): s.setup(src)
        tt,T,R=src.clip(fps); GR,GP=src.glob(T,R); F=len(tt); n=len(s.names); G=np.zeros((F,n,4)); L=np.zeros((F,n,4))
        for b in range(n):
            m=s.map[b]
            if m<0: G[:,b]=G[:,s.par[b]] if s.par[b]>=0 else [0,0,0,1]
            else: G[:,b]=qmul(qmul(GR[:,m],np.repeat(qinv(s.sR0[m])[None],F,0)),np.repeat(s.Aq[b][None],F,0))
            L[:,b]=G[:,b] if s.par[b]<0 else qmul(qinv(G[:,s.par[b]]),G[:,b])
        h=GP[:,s.si['pelvis']]; hip=s.J[s.names.index('pelvis')]+(h-s.hip0)*s.k
        return tt,quatfix(nrm(L)),hip
def fk(par,J,L,hip,pel=1):
    n=len(par); G=np.zeros((n,4)); P=np.zeros((n,3))
    for b in range(n):
        p=par[b]
        if p<0: G[b]=L[b]; P[b]=J[b]
        else: G[b]=qmul(G[p],L[b]); P[b]=P[p]+qrot(G[p],J[b]-J[p])
        if b==pel and hip is not None: P[b]=hip
    return G,P
def skin(P,ji,jw,J,G,GP):
    r=np.zeros_like(P,dtype=float)
    for k in range(4):
        b=ji[:,k]; r+=(qrot(G[b],P-J[b])+GP[b])*(jw[:,k:k+1]/255)
    return r
