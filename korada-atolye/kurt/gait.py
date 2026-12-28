# own movements for the new wolf: walk, trot, run, sneak made from foot paths and joint angles (planted paws move back at one speed)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); import numpy as np
from anim import qmul,qinv,qrot,nrm,qarc,quatfix
from rig import names, par, J
from scipy.interpolate import PchipInterpolator, CubicSpline
ix=names.index; TAU=2*np.pi; N_=len(names)
def ax(v,deg): a=np.radians(deg)/2; return np.array([v[0]*np.sin(a),v[1]*np.sin(a),v[2]*np.sin(a),np.cos(a)])
RX=lambda d: ax((1,0,0),d); RY=lambda d: ax((0,1,0),d); RZ=lambda d: ax((0,0,1),d)
def mul(*q):
    r=q[0]
    for x in q[1:]: r=qmul(r,x)
    return r
def per(K,smooth=0):   # periodic curve through (phase, value)
    K=np.array(sorted(K),float); t=np.concatenate([K[-2:,0]-1,K[:,0],K[:2,0]+1]); v=np.concatenate([K[-2:,1],K[:,1],K[:2,1]]); f=PchipInterpolator(t,v); return lambda u: float(f(u%1))
def fk(L,hip):
    G=np.zeros((N_,4)); P=np.zeros((N_,3))
    for b in range(N_):
        p=par[b]
        if p<0: G[b]=L[b]; P[b]=J[b]
        else: G[b]=qmul(G[p],L[b]); P[b]=hip if b==1 else P[p]+qrot(G[p],J[b]-J[p])
    return G,P
FL=lambda s: ('front_leg_upper_'+s,'front_leg_lower_'+s,'front_leg_ankle_'+s,'front_leg_foot_'+s); HL=lambda s: ('back_leg_upper_'+s,'back_leg_lower_'+s,'back_leg_ankle_'+s,'back_leg_foot_'+s)
def leg(G,P,L,bones,foot,qm,qd,bend,info=None,up=0.):   # bones upper, lower, ankle, foot; foot = where the foot joint goes, qm = turn of the metapodium, qd = turn of the toes, bend = where knee/elbow points (z sign)
    u,l,a,f=[ix(b) for b in bones]; pa=par[u]; root=P[pa]+qrot(G[pa],J[u]-J[pa]) if pa!=0 else P[u]; ank=foot-qrot(qm,J[f]-J[a]); l1=np.linalg.norm(J[l]-J[u]); l2=np.linalg.norm(J[a]-J[l]); d=ank-root; D=np.linalg.norm(d); R=min(D,(l1+l2)*.997); 
    if info is not None: info.append(D/(l1+l2))
    if D>R: ank=root+d*R/D; d=ank-root   # out of reach: the foot is pulled along
    e=d/np.linalg.norm(d); c=np.clip((l1*l1+R*R-l2*l2)/(2*l1*R),-1,1); s=np.sqrt(1-c*c); side=np.array([0,up,bend],float); side-=e*(side@e); side=side/np.linalg.norm(side); k=root+(e*c+side*s)*l1
    # the plane of the leg stays: x axis of the joint from the leg's own plane
    def orient(p0,p1,q0,q1):   # turn that takes the rest direction to the wished one, keeping the side axis near the plane's normal
        r=nrm(J[p1]-J[p0]); w=nrm(q1-q0); n=-np.cross(e,side)*bend; n=nrm(n if n[0]>0 or up else -n); x0=np.array([1.,0,0]); x0=nrm(x0-r*(x0@r)); n=nrm(n-w*(n@w)); A=np.stack([x0,r,np.cross(x0,r)],1); B=np.stack([n,w,np.cross(n,w)],1); from scipy.spatial.transform import Rotation as Ro; return Ro.from_matrix(B@A.T).as_quat()
    gu=orient(u,l,root,k); gl=orient(l,a,k,ank); L[u]=qmul(qinv(G[pa]),gu); L[l]=qmul(qinv(gu),gl); L[a]=qmul(qinv(gl),qm); L[f]=qmul(qinv(qm),qd)
def herm(s,p0,m0,p1,m1): s2=s*s; s3=s2*s; return (2*s3-3*s2+1)*p0+(s3-2*s2+s)*m0+(-2*s3+3*s2)*p1+(s3-s2)*m1
A0F=np.degrees(np.arctan2(J[ix('front_leg_ankle_l')][2]-J[ix('front_leg_foot_l')][2],J[ix('front_leg_ankle_l')][1]-J[ix('front_leg_foot_l')][1])); A0H=np.degrees(np.arctan2(J[ix('back_leg_ankle_l')][2]-J[ix('back_leg_foot_l')][2],J[ix('back_leg_ankle_l')][1]-J[ix('back_leg_foot_l')][1]))   # rest slope of the metapodia
def foot(u,g,front):   # u = phase since touch down; returns z along the way, height of the foot joint, slope of the metapodium, slope of the toes
    b=g['duty'][0 if front else 1]; Lh=g['V']*g['T']*b/2; k='f' if front else 'h'; y0=J[ix('front_leg_foot_l' if front else 'back_leg_foot_l')][1]; tl=.060
    if u<b:
        s=u/b; z=Lh*(1-2*s); m=np.interp(s,*zip(*g[k+'m'])); m=float(PchipInterpolator(*zip(*g[k+'m']))(s)); d=float(PchipInterpolator(*zip(*g[k+'d']))(s)); r=np.radians(d); y=y0+tl*np.sin(max(r,0))*.9; z+=tl*(1-np.cos(r)); return z,y,m,d
    s=(u-b)/(1-b); Ts=(1-b)*g['T']; d1=g[k+'d'][-1][1]; r=np.radians(d1); zs=-Lh+tl*(1-np.cos(r)); ys=y0+tl*np.sin(r)*.9; z=herm(s,zs,-g['V']*Ts*g.get('a0',.45),Lh,-g['V']*Ts*g.get('a1',.55)); h=g[k+'up']; y=ys*(1-s)**2+y0*(1-(1-s)**2)+h*float(PchipInterpolator([0,.18,.42,.70,.90,1],[0,.55,1,.62,.14,0])(s)); m=float(PchipInterpolator(*zip(*g[k+'sm']))(s)); d=float(PchipInterpolator(*zip(*g[k+'sd']))(s)); return z,y,m,d
def make(g,info=None):
    n=g['N']; q=np.zeros((n+1,N_,4)); H=np.zeros((n+1,3))
    for i in range(n):
        t=i/n; L=np.tile([0,0,0,1.],(N_,1)); r={}
        for s in 'lr':
            for fr in(1,0): r[fr,s]=foot((t-g['ph'][('F' if fr else 'H')+s])%1,g,fr)
        rel=lambda fr,s: r[fr,s][0]/(g['V']*g['T']*g['duty'][0 if fr else 1]/2)
        yh=-(rel(0,'l')-rel(0,'r'))/2; yf=-(rel(1,'l')-rel(1,'r'))/2; B=g['body'](t); hy,hz,hp=B['h']; hip=J[1]+np.array([B.get('sway',0),hy,hz]); L[1]=mul(RY(g['yaw'][0]*yh),RX(hp),RZ(g['roll'][0]*yh))
        sp=B['spine']; y2=(g['yaw'][1]*yf-g['yaw'][0]*yh); L[ix('spine_1')]=mul(RY(y2*.3),RX(sp[0]),RZ(-g['roll'][0]*yh*.5)); L[ix('spine_2')]=mul(RY(y2*.4),RX(sp[1]),RZ((g['roll'][1]*yf-g['roll'][0]*yh*.5)*.5)); L[ix('spine_3')]=mul(RY(y2*.3),RX(sp[2]),RZ((g['roll'][1]*yf-g['roll'][0]*yh*.5)*.5))
        L[ix('spine_4')]=mul(RY(-g['yaw'][1]*yf*.5),RX(sp[3]),RZ(-g['roll'][1]*yf*.5)); L[ix('spine_5')]=mul(RY(-g['yaw'][1]*yf*.5),RX(sp[4]),RZ(-g['roll'][1]*yf*.5)); L[ix('head')]=RX(sp[5]); L[ix('mouth')]=RX(B.get('jaw',-4))
        for s,sg in(('l',1),('r',-1)): e=B.get('ear',(0,0)); L[ix('ear_'+s)]=mul(RX(e[0]),RZ(-sg*e[1]))
        for k,(p,w) in enumerate(B['tail']): L[ix(f'tail_{k+1}')]=mul(RX(p),RY(w))
        for s in 'lr': L[ix('front_leg_shoulder_'+s)]=RX(-g['scap']*np.clip(rel(1,s),-1.2,1.2)+g.get('scap0',0))
        if g.get('level'):   # the middle of the trunk, not the hips, goes evenly
            G,P=fk(L,hip); m=(P[ix('spine_3')]+P[1])/2; m0=(J[ix('spine_3')]+J[1])/2; hip=hip-(m-m0)*[0,1,1]+np.array([0,hy,hz])
        G,P=fk(L,hip)
        for s,sg in(('l',1),('r',-1)):
            for fr in(1,0):
                z,y,m,d=r[fr,s]; ft=np.array([sg*g['wide'][0 if fr else 1],y,g['zc'][0 if fr else 1]+z]); leg(G,P,L,FL(s) if fr else HL(s),ft,RX(m-(A0F if fr else A0H)),RX(d),-1 if fr else 1,info)
        q[i]=L; H[i]=hip
    q[n]=q[0]; H[n]=H[0]; return dict(q=quatfix(nrm(q)),h=H,fps=n/g['T'],V=g['V'])
c_=lambda t,p=0.,k=1: np.cos(TAU*k*(t-p))
WALK=dict(N=26,T=.96,V=.82,duty=(.63,.61),ph=dict(Hl=0,Fl=.22,Hr=.5,Fr=.72),zc=(.322,-.300),wide=(.062,.058),scap=11,scap0=0,yaw=(4,3),roll=(3,2.5),fup=.055,hup=.045,
  fm=[(0,-22),(.25,-17),(.55,-11),(.8,4),(1,34)],fd=[(0,-3),(.08,0),(.72,0),(.88,12),(1,40)],fsm=[(0,34),(.22,78),(.45,72),(.70,18),(.90,-24),(1,-22)],fsd=[(0,40),(.22,96),(.45,88),(.70,30),(.90,-14),(1,-3)],
  hm=[(0,-30),(.3,-20),(.6,-9),(.82,8),(1,34)],hd=[(0,-3),(.08,0),(.72,0),(.88,12),(1,40)],hsm=[(0,34),(.22,50),(.45,34),(.70,2),(.90,-28),(1,-30)],hsd=[(0,40),(.22,84),(.45,66),(.70,20),(.90,-14),(1,-3)],
  body=lambda t: dict(h=(-.022+.006*c_(t,.10,2),0,1.0),sway=.006*c_(t,.30),spine=(0,1,1.5,17+1.6*c_(t,.05,2),10+1.4*c_(t,.05,2),-19-2.2*c_(t,.08,2)),jaw=-4,ear=(-4,0),tail=((6,5*c_(t,.10)),(4,6*c_(t,.18)),(2,7*c_(t,.27)),(-4,8*c_(t,.36)))))
TROT=dict(N=16,T=.54,V=2.25,duty=(.42,.42),ph=dict(Hl=0,Fr=.01,Hr=.5,Fl=.51),zc=(.325,-.300),wide=(.050,.047),scap=13,yaw=(4,2.5),roll=(2,1.5),fup=.085,hup=.070,a0=.35,a1=.45,
  fm=[(0,-26),(.3,-16),(.55,-6),(.8,12),(1,38)],fd=[(0,-3),(.1,0),(.68,0),(.86,14),(1,44)],fsm=[(0,38),(.22,92),(.45,84),(.70,22),(.90,-26),(1,-26)],fsd=[(0,44),(.22,112),(.45,100),(.70,34),(.90,-14),(1,-3)],
  hm=[(0,-34),(.3,-20),(.6,-4),(.82,14),(1,40)],hd=[(0,-3),(.1,0),(.68,0),(.86,14),(1,44)],hsm=[(0,40),(.22,62),(.45,46),(.70,6),(.90,-30),(1,-34)],hsd=[(0,44),(.22,98),(.45,78),(.70,24),(.90,-14),(1,-3)],
  body=lambda t: dict(h=(-.030-.013*c_(t,.17,2),0,1.0),sway=.003*c_(t,.25),spine=(0,1,1,21+1.0*c_(t,.2,2),12+1.0*c_(t,.2,2),-25-2.0*c_(t,.2,2)),jaw=0,ear=(-8,0),tail=((-6+3*c_(t,.25,2),3*c_(t,.10)),(-5+3*c_(t,.33,2),4*c_(t,.2)),(-6+4*c_(t,.41,2),5*c_(t,.3)),(-8+4*c_(t,.5,2),5*c_(t,.4)))))
def _run(t):
    u=(1+c_(t,.93))/2; r=c_(t,.34); return dict(h=(-.050+.016*c_(t,.36,2)+.006*r,0,7-21*u-3*r),spine=(-4+15*u,-4+16*u,-2+7*u,21-10*u,13-6*u+1*r,-29+2*r),jaw=6+2*c_(t,.6),ear=(-26,6),tail=((27+15*u,0),(7-9*c_(t,.03),0),(5-9*c_(t,.15),0),(3-10*c_(t,.27),0)))
RUN=dict(N=16,T=.45,V=6.3,duty=(.185,.190),ph=dict(Hl=.02,Hr=.10,Fr=.47,Fl=.57),zc=(.350,-.290),wide=(.052,.060),scap=20,yaw=(0,0),roll=(0,0),fup=.150,hup=.130,a0=.10,a1=.13,level=1,
  fm=[(0,-34),(.3,-20),(.55,-2),(.8,20),(1,46)],fd=[(0,-4),(.12,0),(.60,0),(.84,16),(1,50)],fsm=[(0,46),(.16,104),(.40,112),(.62,70),(.84,-22),(1,-34)],fsd=[(0,50),(.16,124),(.40,132),(.62,84),(.84,-6),(1,-4)],
  hm=[(0,-42),(.3,-26),(.6,-2),(.82,22),(1,48)],hd=[(0,-4),(.12,0),(.60,0),(.84,16),(1,50)],hsm=[(0,48),(.16,82),(.40,66),(.64,14),(.86,-34),(1,-42)],hsd=[(0,50),(.16,120),(.40,100),(.64,40),(.86,-10),(1,-4)],body=_run)
SNEAK=dict(WALK,N=32,T=1.30,V=.50,duty=(.68,.66),zc=(.330,-.290),scap=9,scap0=-6,fup=.050,hup=.045,body=lambda t: dict(h=(-.125+.004*c_(t,.10,2),0,1.5),sway=.006*c_(t,.30),spine=(0,1,2,30+1.0*c_(t,.05,2),14+1.0*c_(t,.05,2),-34-1.4*c_(t,.08,2)),jaw=-4,ear=(-6,0),tail=((4,4*c_(t,.10)),(2,5*c_(t,.18)),(-4,5*c_(t,.27)),(-14,6*c_(t,.36)))))
GAITS=dict(walk=WALK,trot=TROT,run=RUN,sneak=SNEAK)
if __name__=='__main__':
    from ortho import *; from anim import skin
    z=np.load('/tmp/claude-0/s/501060920150/scratchpad/free/work/w0.npz'); P0,F,W=z['P'],z['F'],z['W']; NF=8; rows=[]; which=sys.argv[2:] or list(GAITS); vw='left'
    for c in which:
        inf=[]; k=make(GAITS[c],inf); inf=np.array(inf).reshape(-1,4); print(c,'reach max (Fl,Hl,Fr,Hr)',inf.max(0).round(3),'min',inf.min(0).round(2)); n=GAITS[c]['N']
        for v,box in((('left',(-.72,.88,-.02,1.0)),) if vw=='left' else ()):
            for j in range(NF):
                i=int(j*n/NF); G,P=fk(k['q'][i],k['h'][i]); Q=np.zeros_like(P0)
                for b in range(N_):
                    w=W[:,b]
                    if w.max()>0: m=w>0; Q[m]+=(qrot(np.repeat(G[b][None],m.sum(),0),P0[m]-J[b])+P[b])*w[m,None]
                rows.append(view(Q,F,v,box,270,step=.1,lab=0)); ImageDraw.Draw(rows[-1]).text((4,4),f'{c} {i}/{n}  y {Q[:,1].min():.3f}',fill=(200,0,0))
    sheet(rows,sys.argv[1],4)
