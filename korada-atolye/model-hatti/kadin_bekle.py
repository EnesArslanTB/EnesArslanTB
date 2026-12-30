# the quiet standing of the castaway, set by hand: waits, looks about, folds her hands behind her back, shifts her weight, scuffs the ground with a boot. Own work, no recorded data
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
from scipy.interpolate import PchipInterpolator
from scipy.spatial.transform import Rotation as R
D_=11.; FPS=12; NF=132
# every track: (second, value) ...; it runs in a ring
K=dict(
 hx=[(0,-.050),(1.1,-.022),(2.3,.078),(3.5,.090),(4.7,-.070),(6.3,-.082),(7.4,-.045),(8.5,.080),(9.4,.066),(10.2,-.022)], hy=[(0,-.020),(1.1,-.017),(2.3,-.027),(3.5,-.024),(4.6,-.026),(5.6,-.030),(6.8,-.022),(8.5,-.028),(9.8,-.018)], hz=[(0,0),(2.4,-.006),(5.5,-.014),(7.4,.004),(9.6,-.004)],
 py=[(0,4),(1.1,9),(2.3,-6),(3.5,-9),(4.6,8),(6.4,10),(7.6,-3),(8.6,-9),(9.8,-1)], pr=[(0,-3.0),(1.1,-1),(2.3,5.0),(3.5,5.6),(4.6,-4.6),(6.4,-5.0),(7.4,-2.6),(8.5,5.2),(9.6,2.5)], pp=[(0,1),(2.3,3),(5.4,4),(7.4,-1),(9.6,1)],
 sy=[(0,-3),(1.1,13),(2.2,5),(3.5,9),(5.0,-4),(6.6,-12),(7.8,10),(9.2,6),(10.3,-2)], sp=[(0,1),(1.1,5),(2.3,6),(3.6,8),(5.4,9),(6.7,-1),(7.8,-3),(9.2,3),(10.3,2)], sr=[(0,3.2),(1.1,1),(2.3,-6),(3.5,-7),(4.6,5),(6.4,6),(7.4,3),(8.5,-6),(9.6,-2.5)],
 ny=[(0,-3),(.95,42),(1.7,34),(2.6,8),(3.7,-16),(4.8,6),(5.6,12),(6.6,-42),(7.1,-38),(7.9,30),(8.4,26),(9.4,-6),(10.3,-8)], np=[(0,2),(.95,17),(1.7,22),(2.6,27),(3.7,24),(4.8,28),(5.6,31),(6.6,2),(7.9,-5),(8.6,2),(9.4,11),(10.3,4)], nr=[(0,0),(1.0,-6),(2.7,5),(3.7,-6),(5.6,-4),(6.6,5),(7.9,-5),(9.4,3)],
 cu=[(0,-4),(1.5,1),(2.3,-1),(3.0,1),(5.0,0),(6.7,2),(9.8,2),(10.5,-4)], cb=[(0,0),(1.5,6),(2.3,15),(5.0,14),(8.5,15),(9.7,9),(10.5,0)],
 kl=[(0,0),(1.15,.03),(1.75,.55),(2.35,1),(9.45,1),(10.0,.5),(10.6,.02)], kr=[(0,0),(1.05,.02),(1.65,.55),(2.25,1),(9.55,1),(10.15,.5),(10.75,.02)], sw=[(0,0),(1.0,.02),(3.0,-.012),(4.6,.012),(6.5,-.010),(8.6,.012),(10.4,-.022)],
 # feet: place of the ankle to the side and to the front, turn, heel up, whole foot up
 lx=[(0,.118),(4.4,.118),(5.0,.128),(5.5,.120),(6.1,.132),(6.7,.122),(10.9,.118)], lz=[(0,-.022),(4.5,-.022),(5.05,.085),(5.5,-.055),(6.05,.105),(6.75,-.018),(10.9,-.022)], ly=[(0,11),(4.5,11),(5.05,2),(5.5,14),(6.05,-4),(6.75,12),(10.9,11)], lh=[(0,0),(4.35,0),(4.65,16),(5.05,6),(5.5,30),(6.05,5),(6.45,10),(6.8,0),(10.9,0)], lu=[(0,0),(4.5,0),(4.8,.022),(5.05,.004),(5.28,.020),(5.5,.004),(5.8,.024),(6.05,.004),(6.4,.024),(6.75,0),(10.9,0)],
 rx=[(0,-.112),(1.7,-.112),(2.4,-.100),(3.9,-.100),(4.4,-.112),(7.9,-.112),(8.5,-.135),(9.1,-.135),(9.6,-.112)], rz=[(0,-.040),(1.7,-.040),(2.4,-.030),(3.9,-.030),(4.4,-.040),(7.9,-.040),(8.5,-.075),(9.1,-.075),(9.6,-.040)], ry=[(0,-13),(1.7,-13),(2.4,4),(3.9,6),(4.4,-13),(7.9,-13),(8.5,-34),(9.1,-32),(9.6,-13)], rh=[(0,0),(1.6,0),(2.3,27),(3.4,31),(4.0,16),(4.4,0),(7.8,0),(8.35,24),(9.0,29),(9.6,0)], ru=[(0,0),(1.9,0),(2.1,.006),(2.4,0),(3.9,0),(4.15,.008),(4.4,0),(7.9,0),(8.2,.020),(8.5,0),(9.1,0),(9.35,.020),(9.6,0)],
 br=[(0,0),(1.4,1),(3.4,0),(5.0,1),(7.0,0),(8.9,1)], cl=[(0,0),(1.7,.2),(2.4,1),(9.4,1),(10.3,.1)])
def track(k,t):
    a=np.array(K[k],float); a=a[np.argsort(a[:,0])]; x=np.r_[a[:,0]-D_,a[:,0],a[:,0]+D_]; return PchipInterpolator(x,np.r_[a[:,1],a[:,1],a[:,1]])(t)
def rot(y,x,z): return R.from_euler('YXZ',[y,x,z],degrees=True)
def frm(a,b): x=nrm(a); z=nrm(np.cross(x,b)); return np.stack([x,np.cross(z,x),z],1)  # x along a, y towards b
def two(S,H,a,b,pole):  # middle joint of a two-boned limb
    d=H-S; l=np.linalg.norm(d); m=a+b-.0015; 
    if l>m: d=d*m/l; l=m; H=S+d
    u=d/l; q=nrm(pole-u*(pole@u)); c=(a*a+l*l-b*b)/(2*a*l); return S+u*a*c+q*a*math.sqrt(max(0,1-c*c)),H
import math
def build(names,par,J):
    I=names.index; T=np.arange(NF)/FPS; V={k:track(k,T) for k in K}; Lq=np.zeros((NF,len(names),4)); Hp=np.zeros((NF,3)); n=len(names); sc=.985; warn=0
    rl=lambda b,c: J[I(c)]-J[I(b)]; PN={}
    for d,sg in(('l',1),('r',-1)): f=nrm(rl('hand_'+d,'middle_01_'+d)); side=rl('pinky_01_'+d,'index_01_'+d); PN[d]=(f,nrm(np.cross(f,side))*sg)
    for f in range(NF):
        v={k:float(V[k][f]) for k in V}; t=T[f]; w=2*np.pi*t/D_; small=lambda a,b,c: a*math.sin(b*w+c); G=[None]*n; P=np.zeros((n,3)); br=v['br']
        G[0]=R.identity(); hip=J[1]+np.array([v['hx']+small(.003,5,1.),v['hy']+.002*br,v['hz']+small(.004,3,.4)]); Hp[f]=hip; P[1]=hip; G[1]=rot(v['py']+small(.8,4,2.),v['pp'],v['pr'])
        c=[.28,.36,.36]
        for b,k in zip(('spine_01','spine_02','spine_03'),c): i=I(b); p=par[i]; P[i]=P[p]+G[p].apply(J[i]-J[p]); G[i]=G[p]*rot(v['sy']*k,v['sp']*k-(1.5*br if b=='spine_03' else 0),v['sr']*k+small(.4,3,1.2)*k)
        for b,k in(('neck_01',.42),('head',.58)): i=I(b); p=par[i]; P[i]=P[p]+G[p].apply(J[i]-J[p]); G[i]=G[p]*rot(v['ny']*k+small(.9,6,.5)*k,(v['np']-v['sp']*.5+1.0*br)*k+small(.7,5,2.4)*k,v['nr']*k)
        for d,sg in(('l',1),('r',-1)):
            i=I('clavicle_'+d); p=par[i]; P[i]=P[p]+G[p].apply(J[i]-J[p]); G[i]=G[p]*rot(sg*(v['cb']-1.),0,sg*(v['cu']+1.6*br)); ua,la,ha=I('upperarm_'+d),I('lowerarm_'+d),I('hand_'+d); S=P[ua]=P[i]+G[i].apply(J[ua]-J[i]); k=v['kl' if d=='l' else 'kr']; body=R.from_euler('y',v['py']+.45*v['sy'],degrees=True)
            an=np.radians(np.interp(k,[0,.3,.6,1],[86,112,138,160])); r=np.interp(k,[0,.3,.6,1],[.258,.285,.272,.218] if d=='l' else [.300,.312,.286,.240]); y=np.interp(k,[0,.3,.6,1],[-.092,-.070,-.052,-.052 if d=='l' else -.036]); H=hip*[1,0,1]+[0,J[1][1]+v['hy']+y,0]+body.apply([sg*r*math.sin(an),0,r*math.cos(an)+v['sw']*(1-k)*(1 if d=='l' else -.8)+.008*(1-k)]); H[0]-=.40*v['hx']*(1-k); pole=body.apply([sg*np.interp(k,[0,1],[.30,1.]),0,np.interp(k,[0,1],[-1.,-.30])]); a,b=np.linalg.norm(rl('upperarm_'+d,'lowerarm_'+d)),np.linalg.norm(rl('lowerarm_'+d,'hand_'+d)); E,H=two(S,H,a,b,pole)
            fw=np.array([0,0,1.]); q=nrm(pole-nrm(H-S)*(pole@nrm(H-S))); G[ua]=R.from_matrix(frm(E-S,-q)@frm(rl('upperarm_'+d,'lowerarm_'+d),fw).T); P[la]=E; g0=R.from_matrix(frm(H-E,-q)@frm(rl('lowerarm_'+d,'hand_'+d),fw).T); P[ha]=H
            f0,p0=PN[d]; hang=R.from_matrix(frm(body.apply([-sg*.02,-1,.16]),body.apply([-sg,0,-.30]))@frm(f0,p0).T); back=R.from_matrix(frm(body.apply([-sg*.80,-.52,-.12]),body.apply([sg*.10,-.10,-1]))@frm(f0,p0).T); e=max(0,min(1,k)); e=e*e*(3-2*e); hq=hang*R.from_rotvec((hang.inv()*back).as_rotvec()*e); G[ha]=hq
            u=nrm(H-E); tw=(hq*g0.inv()).as_quat(); tw=tw if tw[3]>=0 else -tw; an_=2*math.atan2(tw[:3]@u,tw[3]); G[la]=R.from_rotvec(u*an_*.62)*g0
            ax=nrm(np.cross(f0,p0)); cu=v['cl']
            for m,(nm,c0) in enumerate((('index',(15,22,14)),('middle',(19,26,16)),('ring',(23,29,17)),('pinky',(27,31,18)))):
                for j in(1,2,3): x=I(f'{nm}_0{j}_{d}'); p=par[x]; P[x]=P[p]+G[p].apply(J[x]-J[p]); G[x]=G[p]*R.from_rotvec(ax*np.radians(c0[j-1]*(1+.75*cu)+small(1.2,2+m,m)))
            for j,c0 in((1,8),(2,14),(3,16)): x=I(f'thumb_0{j}_{d}'); p=par[x]; P[x]=P[p]+G[p].apply(J[x]-J[p]); th=nrm(rl('thumb_01_'+d,'thumb_02_'+d)); G[x]=G[p]*R.from_rotvec(nrm(np.cross(th,nrm(p0+f0*.4)))*np.radians(c0*(1+.8*cu)))
            # leg
            th,ca,fo,ba=[I(q+'_'+d) for q in('thigh','calf','foot','ball')]; g=lambda q: v[d+q]; A=P[th]=P[1]+G[1].apply(J[th]-J[1]); yaw=R.from_euler('y',g('y'),degrees=True); he=R.from_euler('x',g('h'),degrees=True); ball0=np.array([g('x'),J[ba][1]+g('u'),g('z')])+yaw.apply((J[ba]-J[fo])*[1,0,1]); an0=ball0+yaw.apply(he.apply(J[fo]-J[ba])); a,b=np.linalg.norm(rl('thigh_'+d,'calf_'+d)),np.linalg.norm(rl('calf_'+d,'foot_'+d)); pole=nrm(R.from_euler('y',.65*g('y')+.35*v['py'],degrees=True).apply([sg*.02,0,1.])); KN,an1=two(A,an0,a,b,pole)
            if np.linalg.norm(an1-an0)>.004: warn+=1
            q=nrm(pole-nrm(an1-A)*(pole@nrm(an1-A))); G[th]=R.from_matrix(frm(KN-A,q)@frm(rl('thigh_'+d,'calf_'+d),fw).T); P[ca]=KN; G[ca]=R.from_matrix(frm(an1-KN,q)@frm(rl('calf_'+d,'foot_'+d),fw).T); P[fo]=an1; G[fo]=yaw*he; P[ba]=an1+G[fo].apply(J[ba]-J[fo]); G[ba]=yaw*R.from_euler('x',-min(12,g('u')*400),degrees=True)
        for b in range(n): Lq[f,b]=(G[b] if par[b]<0 else G[par[b]].inv()*G[b]).as_quat()
    print('  legs too short in',warn,'of',NF*2); return quatfix(nrm(Lq)),Hp
if __name__=='__main__':
    d=np.load(S+'yk/out/hero.npz',allow_pickle=True); names=[str(x) for x in d['names']]; L,H=build(names,[int(x) for x in d['par']],d['J']); z=dict(np.load(S+'yk/out/klip0.npz')); z['q_idle']=np.round(L*32767).astype(np.int16); z['h_idle']=H.astype(np.float32); z['f_idle']=np.float32(FPS); [z.pop(k+c) for k in('q_','h_','f_') for c in('idle-a','idle-subtle') if k+c in z]; np.savez_compressed(S+'yk/out/hero_clips.npz',**z); j=np.degrees(2*np.arccos(np.clip(np.abs((nrm(L)*nrm(np.roll(L,-1,0))).sum(-1)),0,1))); print('largest step between frames',j.max().round(1),'deg',names[j.max(0).argmax()],'at',int(j.max(1).argmax()))
