# closes the hand round a bar joint by joint, the way a gripper does, then lays the thumb over
import sys,json,numpy as np
sys.argv=[sys.argv[0]]+sys.argv[1:]; from pathlib import Path
sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/grip'); import grip as g
from scipy.optimize import least_squares
J,T,V,SI,SW,seg,f,t,pn=g.J,g.T,g.V,g.SI,g.SW,g.seg,g.f,g.t,g.pn; n=g.norm; H=J[3]
loc=lambda p:(np.round([(p-H)@f,(p-H)@pn,(p-H)@t],4)); 
for b in (4,7,10,13,16,17,18): print(b,loc(J[b]))
palm=np.where(g.dom==3)[0]; w3=np.array([(SW[i]*(SI[i]==3)).sum() for i in range(len(V))])
SOFT=.0016
def grab(r,back=.010,tilt=0.0,deep=None):
    prev=None
    mi=(J[4]+J[7])/2; pk=J[13]; a=n(n(mi-pk)+tilt*f)                       # the bar runs along the knuckles, a little into the palm on the small finger's side
    c0=mi-f*back; region=np.where((w3>.35)&(((V-c0)@f)<.03))[0]
    lo,hi=0,.08
    for _ in range(30):                                                      # as deep in the palm as the flesh allows
        m=(lo+hi)/2; c=c0+pn*m; d=V[region]-c; s=np.linalg.norm(d-(d@a)[:,None]*a,axis=1)-r; k=np.sort(s)[:6].mean()
        if k<-SOFT: lo=m
        else: hi=m
    c=c0+pn*hi; q=[np.array([0,0,0,1.])]*19
    def S(q): G,O=g.joints(q); W=g.skin(G,O); d=W-c; return np.linalg.norm(d-(d@a)[:,None]*a,axis=1)-r,G,O
    ang=np.zeros(12); lim=-SOFT*.8; low=lambda s,ids: np.sort(s[ids])[:4].mean()
    for k in range(4):
        b=4+3*k; best=None
        for t1 in np.arange(.15,1.5,.05):
            q[b]=g.qa(g.AX[b]*t1); q[b+1]=q[b+2]=g.qa(np.zeros(3)); s,_,_=S(q); g0=low(s,seg[b])
            if g0<lim*1.6 or min(low(s,seg[b+1]),low(s,seg[b+2]))<lim: break
            t2=0
            while t2<1.7:
                q[b+1]=g.qa(g.AX[b+1]*(t2+.04)); s,_,_=S(q)
                if low(s,seg[b+1])<lim or low(s,seg[b+2])<lim: break
                t2+=.04
            q[b+1]=g.qa(g.AX[b+1]*t2); g1=low(S(q)[0],seg[b+1]); t3=0
            while t3<1.05 and t3<.25+t2:
                q[b+2]=g.qa(g.AX[b+2]*(t3+.04)); s,_,_=S(q)
                if low(s,seg[b+2])<lim: break
                t3+=.04
            q[b+2]=g.qa(g.AX[b+2]*t3); g2=low(S(q)[0],seg[b+2]); cost=(g0*300)**2*.6+(g1*300)**2+(g2*300)**2*1.2+(t1-1.0)**2*.25+(t2-1.2)**2*.12+(t3-.6)**2*.15
            if k and prev is not None: cost+=(t1-prev[0])**2*.6+(t2-prev[1])**2*.2
            if best is None or cost<best[0]: best=(cost,t1,t2,t3)
        prev=best[1:]; ang[3*k:3*k+3]=prev
        for m in range(3): q[b+m]=g.qa(g.AX[b+m]*prev[m])
    s,G,O=S(q); tips=[O[b+2]+G[b+2]@(g.TIP[k]-J[b+2]) for k,b in enumerate((4,7,10,13))]
    caps=[(O[b],O[b+1]) for b in (4,7)]+[(O[b+1],O[b+2]) for b in (4,7)]+[(O[b+2],tips[k]) for k,b in enumerate((4,7))]
    goal=(O[6]*.5+O[9]*.5); 
    def th(x,full=False):
        q2=list(q); q2[16]=g.qa(x[:3]); q2[17]=g.qa(g.AX[17]*x[3]); q2[18]=g.qa(g.AX[18]*x[4]); s,G2,O2=S(q2); tip=O2[18]+G2[18]@(g.TIP[4]-J[18]); R=[]
        ids=np.concatenate([seg[17],seg[18]]); R.append(np.minimum(0,s[ids]+SOFT)*60); R.append(np.minimum(0,s[seg[16]]+SOFT)*30)
        for (p,z) in ((O2[17],O2[18]),(O2[18],tip)):
            for (u,v) in caps: R.append([min(0,g.capd(p,z,u,v)-.0168)*220])
        pad=O2[18]*.35+tip*.65; dpad=pad-c; dpad-=a*(dpad@a); R.append([(np.linalg.norm(dpad)-(r+.0095+.004))*60*0+0]); R.append((pad-goal)@np.array([a,n(np.cross(a,pn)),pn]).T*[10,16,16])
        R.append((x[:3]-g.TH0)*.22); R.append([max(0,x[3]-.95)*3,max(0,-x[3])*3,max(0,x[4]-1.15)*3,max(0,-x[4])*3,(x[3]-.35)*.12,(x[4]-.5)*.12])
        v=np.concatenate([np.ravel(np.asarray(z,float)) for z in R]); return (v,q2,s,O2,tip) if full else v
    bst=None
    for st in ([*g.TH0,.3,.5],[*(g.TH0*.4),.4,.6],[*(g.TH0+pn*.35),.3,.5],[*(g.TH0+f*.35),.3,.5],[*(g.TH0-f*.35),.3,.5],[*(g.TH0-t*.35),.3,.5]):
        o=least_squares(th,st,max_nfev=60)
        if bst is None or o.cost<bst.cost: bst=o
    v,q2,s,O2,tip=th(bst.x,True); print(f'r {r*1000:.0f}  bar at',loc(c),'dir',np.round([a@f,a@pn,a@t],3),'finger',np.round(ang,2),'thumb',np.round(bst.x,2),f'cost {bst.cost:.3f} deepest {s.min()*1000:.1f} under -2.5mm {int((s<-.0025).sum())}')
    for k,b in enumerate((4,7,10,13,16)): print('   ',['index','middle','ring','pinky','thumb'][k],[round(float(np.sort(s[seg[b+m]])[:3].mean()*1000),1) for m in range(3)])
    z=g.z0-a*(g.z0@a); z=n(z); xx=np.cross(a,z); return {'q':q2,'c':c,'a':a,'R':np.array([xx,a,z]).T,'s':s,'W':g.skin(*g.joints(q2)),'O':O2}
if __name__=='__main__':
    for r in [float(v) for v in sys.argv[1:]] or [.016]: grab(r)
