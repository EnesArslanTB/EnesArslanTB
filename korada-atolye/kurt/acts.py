# own movements of the new wolf that are no gaits: idle, idle-alert, bite, howl, death, sit, sleep. Poses at key times, feet by reach, everything between by smooth curves
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); from gait import *; from gait import _run
FT=[('Fl',FL('l'),1),('Fr',FL('r'),-1),('Hl',HL('l'),1),('Hr',HL('r'),-1)]; R0={k:J[ix(b[3])].copy() for k,b,_ in FT}
DEF=dict(h=(0,0,0),sway=0,roll=0,yaw=0,spine=(0,)*6,turn=(0,)*6,twist=(0,0),jaw=-4,ear=(0,0),tail=((0,0),)*4,Fl=(0,)*5,Fr=(0,)*5,Hl=(0,)*5,Hr=(0,)*5,scap=(0,0),out=(0,0,0,0),knee=(0,0))   # feet: dx dy dz, slope of the metapodium, slope of the toes; out: Fl Fr Hl Hr turned sideways at the top
KEYS=list(DEF); flat=lambda p: np.concatenate([np.ravel(np.array({**DEF,**p}[k],float)) for k in KEYS]); SZ=[np.size(np.array(DEF[k],float)) for k in KEYS]
def unflat(v): r={}; i=0; [r.__setitem__(k,(v[i:i+n].reshape(-1,2) if k=='tail' else v[i:i+n]) if n>1 else float(v[i])) or (i:=i+n) for k,n in zip(KEYS,SZ)]; return r
def pose(p,info=None):
    L=np.tile([0,0,0,1.],(N_,1)); hy,hz,hp=p['h']; hip=J[1]+np.array([p['sway'],hy,hz]); L[1]=mul(RY(p['yaw']),RX(hp)); s=p['spine']; t=p['turn']; w=p['twist']
    for i,n in enumerate(('spine_1','spine_2','spine_3','spine_4','spine_5','head')): L[ix(n)]=mul(RY(t[i]),RX(s[i]),RZ(w[0]/2 if i in(3,4) else w[1] if i==5 else 0))
    L[ix('mouth')]=RX(p['jaw']); e=p['ear']
    for q,sg in(('l',1),('r',-1)): L[ix('ear_'+q)]=mul(RX(e[0]),RZ(-sg*e[1]))
    for i,(a,b) in enumerate(p['tail']): L[ix(f'tail_{i+1}')]=mul(RX(a),RY(b))
    L[ix('front_leg_shoulder_l')]=RX(p['scap'][0]); L[ix('front_leg_shoulder_r')]=RX(p['scap'][1]); G,P=fk(L,hip)
    for i,(k,b,sg) in enumerate(FT):
        f=p[k]; leg(G,P,L,b,R0[k]+np.array([f[0]*sg,f[1],f[2]]),RX(f[3]),RX(f[3]+f[4]),-1 if i<2 else 1,info,p['knee'][i//2]); o=p['out'][i]
        if o: g=G[par[ix(b[0])]]; L[ix(b[0])]=mul(qinv(g),RZ(o),g,L[ix(b[0])])
    if p['roll']: L[1]=mul(RZ(p['roll']),L[1])
    return L,hip
def clip(keys,T,fps,loop,add=None,info=None):   # keys: [(time, pose)]
    n=int(round(T*fps)); ts=np.array([k[0] for k in keys],float); V=np.array([flat(k[1]) for k in keys]); q=np.zeros((n+1,N_,4)); H=np.zeros((n+1,3))
    if loop: ts=np.concatenate([ts[-2:]-T,ts,ts[:2]+T]) if len(ts)>2 else ts; V=np.concatenate([V[-2:],V,V[:2]]) if len(V)>2 else V
    f=PchipInterpolator(ts,V) if len(ts)>1 else (lambda t: V[0])
    for i in range(n+1):
        t=i/n*T; p=unflat(np.array(f(t if not(loop and i==n) else 0.)).copy())
        if add: add(p,(i/n)%1 if loop else t)
        q[i],H[i]=pose(p,info)
    if loop: q[n]=q[0]; H[n]=H[0]
    return dict(q=quatfix(nrm(q)),h=H,fps=n/T,V=0)
def settle(k,P0,W,on=lambda i:True):   # nothing sinks into or floats above the ground
    for i in range(len(k['q'])):
        if not on(i): continue
        G,P=fk(k['q'][i],k['h'][i]); Q=bend(P0,W,G,P); k['h'][i,1]-=Q[:,1].min()-.001
    return k
def bend(P0,W,G,P):
    Q=np.zeros_like(P0)
    for b in range(N_):
        w=W[:,b]; m=w>0
        if m.any(): Q[m]+=(qrot(np.repeat(G[b][None],m.sum(),0),P0[m]-J[b])+P[b])*w[m,None]
    return Q
s_=lambda t,p=0.,k=1: np.sin(TAU*k*(t-p))
def bump(t,c,w): return float(np.exp(-((t-c)/w)**2))
EASY=dict(spine=(0,0,1,7,4,-9),tail=((2,0),(2,0),(0,0),(-6,0)),Fl=(0,0,.014,0,0),Fr=(0,0,-.012,0,0),Hl=(0,0,-.020,0,0),Hr=(0,0,.022,0,0))
def idle_(p,t):
    b=s_(t,0,2); p['h'][0]+=-.004+.0016*b; p['sway']+=.007*s_(t,.1); p['spine'][1]+=.35*b; p['spine'][3]+=-.5*b+1.2*s_(t,.15); p['spine'][5]+=1.6*s_(t,.4)+.4*b; y=9*s_(t,.05)+3.5*s_(t,.3,2); p['turn'][3]+=y*.3; p['turn'][4]+=y*.3; p['turn'][5]+=y*.75; p['twist'][1]+=-1.5*s_(t,.05)
    p['ear'][0]+=-10*bump(t,.62,.022)-7*bump(t,.70,.022); p['ear'][1]+=5*bump(t,.62,.03); [p['tail'].__setitem__((i,1),4*s_(t,.1+.07*i)) for i in range(4)]
ALERT=dict(h=(-.022,.012,1.5),spine=(0,0,1,17,9,-20),jaw=2,ear=(5,-3),tail=((20,0),(12,0),(8,0),(2,0)),Fl=(.006,0,.035,3,-3),Fr=(.006,0,-.020,0,0),Hl=(.004,0,-.045,-4,4),Hr=(.004,0,.012,0,0))
def alert_(p,t):
    b=s_(t,0,2); p['h'][0]+=.0025*b; p['h'][1]+=.006*s_(t,.2); p['spine'][3]+=.8*b; p['spine'][5]+=-.6*b+1.0*s_(t,.3); p['turn'][4]+=2*s_(t,.1); p['turn'][5]+=2.5*s_(t,.18); p['jaw']+=1.5*s_(t,.35); [p['tail'].__setitem__((i,1),3*s_(t,.05+.08*i)) for i in range(4)]
BITE=[(0,ALERT),
 (.13,dict(ALERT,h=(-.060,-.055,-3),spine=(0,1,2,2,-2,4),jaw=10,ear=(-14,4),Fl=(.006,0,.035,3,-3),Fr=(.006,0,.0,0,0))),
 (.29,dict(ALERT,h=(.030,.125,-9),spine=(-2,-2,-1,20,12,-22),jaw=40,ear=(-26,6),tail=((30,0),(10,0),(6,0),(0,0)),Fl=(.010,.120,.215,-26,34),Fr=(.012,.085,.170,-20,30),Hl=(.004,.030,-.020,26,18),Hr=(.004,.028,.020,28,16),scap=(-14,-12))),
 (.41,dict(ALERT,h=(-.020,.150,3),spine=(1,1,2,26,15,-26),jaw=-3,ear=(-24,6),twist=(8,16),turn=(0,0,0,4,5,6),Fl=(.010,.0,.215,-10,10),Fr=(.012,.0,.150,-6,6),Hl=(.004,.012,.010,16,-6),Hr=(.004,.010,.050,18,-8),scap=(-10,-8))),
 (.51,dict(ALERT,h=(-.034,.120,3),spine=(1,1,2,28,16,-24),jaw=-3,ear=(-22,6),twist=(-6,-14),turn=(0,1,2,-9,-10,-10),Fl=(.010,0,.200,-8,8),Fr=(.012,0,.120,-4,4),Hl=(.004,0,.010,4,-4),Hr=(.004,0,.050,6,-6),scap=(-8,-6))),
 (.61,dict(ALERT,h=(-.034,.085,3),spine=(1,1,2,26,14,-22),jaw=-3,ear=(-18,6),twist=(5,10),turn=(0,-1,-2,7,8,8),Fl=(.010,0,.150,-4,4),Fr=(.012,.030,.070,20,20),Hl=(.004,0,-.010,0,0),Hr=(.004,.0,.030,2,-2),scap=(-4,-3))),
 (.86,ALERT)]
UP=dict(h=(-.012,-.010,1),spine=(0,-1,-2,-17,-14,-30),jaw=13,ear=(-30,4),tail=((4,0),(2,0),(0,0),(-4,0)),Fl=(0,0,.020,0,0),Fr=(0,0,.004,0,0),Hl=(0,0,-.020,0,0),Hr=(0,0,.015,0,0),scap=(3,3))
HOWL=[(0,EASY),(.32,dict(EASY,h=(-.012,.004,1),spine=(0,1,3,20,10,-6),jaw=-2,ear=(-6,0))),(.80,UP),(1.35,dict(UP,spine=(0,-1,-2,-18,-15,-33),jaw=16)),(1.95,dict(UP,spine=(0,-1,-2,-17,-14,-31),jaw=14)),(2.35,dict(UP,spine=(0,-1,-1,-12,-10,-22),jaw=7)),(2.95,EASY)]
DIE=[(0,EASY),
 (.12,dict(EASY,h=(-.030,-.020,0),spine=(1,2,2,-8,-6,-8),jaw=14,ear=(-26,8),Fl=(0,0,.014,0,0),Fr=(0,0,-.012,0,0),scap=(-4,4))),
 (.36,dict(h=(-.120,-.010,9),sway=.020,roll=-10,spine=(4,5,6,20,10,-4),turn=(0,0,2,6,6,4),jaw=10,ear=(-30,8),tail=((-4,2),(-4,2),(-4,2),(-6,0)),Fl=(0,.020,-.040,62,30),Fr=(0,.030,-.120,70,34),Hl=(0,0,.010,-14,14),Hr=(0,0,.050,-14,14),scap=(12,14))),
 (.62,dict(h=(-.200,.000,3),sway=.110,roll=-50,yaw=1,spine=(4,5,6,14,6,2),turn=(1,1,2,4,4,3),jaw=8,ear=(-30,8),tail=((4,4),(4,5),(3,6),(0,6)),Fl=(0,.060,-.030,50,44),Fr=(0,.075,.010,46,44),Hl=(0,.030,.070,6,24),Hr=(0,.050,.095,8,24),scap=(6,8),out=(3,6,2,5))),
 (.86,dict(h=(-.130,.010,0),sway=.215,roll=-94,yaw=-3,spine=(2,3,3,2,2,2),turn=(0,0,0,0,-2,-3),jaw=13,ear=(-20,6),tail=((10,6),(6,8),(4,8),(2,6)),Fl=(0,.030,.050,22,38),Fr=(0,.040,.115,14,38),Hl=(0,.016,.045,10,28),Hr=(0,.034,.095,12,28),scap=(-4,-6),out=(10,14,9,13))),
 (1.02,dict(h=(-.115,.012,0),sway=.232,roll=-87,yaw=-3,spine=(2,3,3,0,0,0),turn=(0,1,1,2,3,2),jaw=11,ear=(-16,6),tail=((12,-4),(8,-5),(6,-4),(4,-2)),Fl=(0,.022,.060,18,38),Fr=(0,.030,.130,10,38),Hl=(0,.010,.040,10,28),Hr=(0,.026,.090,12,28),scap=(-5,-7),out=(17,27,15,24))),
 (1.40,dict(h=(-.115,.012,0),sway=.232,roll=-90,yaw=-3,spine=(2,3,3,0,0,0),turn=(0,1,1,2,3,3),jaw=12,ear=(-14,6),tail=((12,-6),(8,-7),(6,-7),(4,-4)),Fl=(0,.020,.060,18,40),Fr=(0,.028,.130,10,40),Hl=(0,.010,.040,10,30),Hr=(0,.024,.090,12,30),scap=(-5,-7),out=(25,38,23,34)))]
SIT=dict(knee=(0,.4),h=(-.425,.105,-44),spine=(6,4,4,14,8,14),jaw=-4,tail=((60,0),(26,6),(12,12),(2,14)),Fl=(0,0,-.060,0,0),Fr=(0,0,-.045,0,0),Hl=(.028,.004,.395,-84,84),Hr=(.028,.004,.385,-84,84),scap=(18,18))
def sit_(p,t): b=s_(t,0,2); p['spine'][2]+=.7*b; p['spine'][3]+=-.8*b; y=10*s_(t,.1)+4*s_(t,.35,2); p['turn'][3]+=y*.3; p['turn'][4]+=y*.3; p['turn'][5]+=y*.7; p['spine'][5]+=2*s_(t,.4); p['ear'][0]+=-9*bump(t,.6,.03); p['tail'][3,1]+=5*s_(t,.2)
LIE=dict(knee=(0,.3),h=(-.385,.020,1),roll=0,spine=(1,3,6,30,22,-46),turn=(0,3,5,8,8,6),jaw=-4,ear=(-8,2),tail=((14,8),(12,16),(12,20),(8,20)),Fl=(.010,-.012,.300,-78,78),Fr=(.010,-.012,.260,-78,78),Hl=(.060,.004,.345,-84,84),Hr=(.060,.004,.325,-84,84),scap=(0,0))
def sleep_(p,t): b=s_(t,0,2); p['spine'][1]+=.9*b; p['spine'][2]+=.7*b; p['spine'][3]+=-1.5*b; p['h'][0]+=.004*b; p['ear'][0]+=-8*bump(t,.55,.015); p['tail'][3,1]+=3*s_(t,.2)
def acts(P0,W):
    r={}; r['idle']=clip([(0,EASY)],4.2,12,1,idle_); r['idle-alert']=clip([(0,ALERT)],2.6,12,1,alert_); r['bite']=clip(BITE,.86,30,0); r['howl']=clip(HOWL,2.95,16,0,lambda p,t: p['spine'].__setitem__(5,p['spine'][5]+.7*np.sin(t*13)*bump(t,1.5,.5))); r['death']=settle(clip(DIE,1.40,24,0),P0,W); r['sit']=settle(clip([(0,SIT)],3.4,10,1,sit_),P0,W); r['sleep']=settle(clip([(0,LIE)],6.0,8,1,sleep_),P0,W); return r
if __name__=='__main__':
    from ortho import *; z=np.load('/tmp/claude-0/s/501060920150/scratchpad/free/work/w0.npz'); P0,F,W=z['P'],z['F'],z['W']; A=acts(P0,W); rows=[]; NF=8; import os; PPM=int(os.environ.get('PPM','250')); FR=[float(x) for x in os.environ.get('FR','').split(',') if x]
    for c in sys.argv[3:]:
        k=A[c]; n=len(k['q'])-1
        for i in ([min(n,int(round(x*k['fps']))) for x in FR] or [int(round(j*n/(NF-1))) if c in('bite','howl','death') else int(j*n/NF) for j in range(NF)]):
            G,P=fk(k['q'][i],k['h'][i]); Q=bend(P0,W,G,P)
            for v in sys.argv[2].split('|'): rows.append(view(Q,F,v,(-.75,.95,-.02,1.12) if v in('left','right') else (-.55,.75,-.02,1.12),PPM,step=.1,lab=0)); ImageDraw.Draw(rows[-1]).text((4,4),f'{c} {i}/{n} {i/k["fps"]:.2f}s y {Q[:,1].min():.3f}',fill=(200,0,0))
    sheet(rows,sys.argv[1],4)
