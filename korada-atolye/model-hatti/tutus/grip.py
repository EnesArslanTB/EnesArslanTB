# finds how the hand closes round a bar of a given radius: joint angles, and where the bar lies in the hand
import json,sys,numpy as np
from scipy.optimize import least_squares
S='/tmp/claude-0/s/501060920150/scratchpad/'
import os; A=np.load(os.environ.get('ARM',S+'out/char/arm.npz')); H=dict(J=A['J'],T=np.array([A['J'][i]-(A['J'][p] if p>=0 else 0) for i,p in enumerate(A['par'])]),gq=A['grip_q'],gp=A['grip_p']-A['J'][3],poses={k[5:]:A[k] for k in A.files if k.startswith('pose_')})  # the first person arm as heroarm.py left it
J=np.array(H['J']); T=np.array(H['T']); PAR=[-1,0,1,2]+[p for i in range(5) for p in (3,4+3*i,5+3*i)]
V=A['pos0'].astype(float); SI=A['ji0'].astype(int); SW=A['jw0'].astype(float); SW/=SW.sum(1,keepdims=True); IX=A['idx0'].astype(int).reshape(-1,3)
dom=SI[np.arange(len(V)),SW.argmax(1)]; print('verts',len(V),V.min(0),V.max(0),{b:int((dom==b).sum()) for b in range(19)})
keep=np.where(((SI>=3)&(SW>.02)).any(1)&(V[:,0]<J[3][0]+.02))[0]; V=V[keep]; SI=SI[keep]; SW=SW[keep]; dom=dom[keep]
norm=lambda v: v/np.linalg.norm(v)
def qm(a,b): x,y,z,w=a; X,Y,Z,W=b; return np.array([w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z])
def qr(q): x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def qa(v): a=np.linalg.norm(v); return np.array([0,0,0,1.]) if a<1e-9 else np.append(v/a*np.sin(a/2),np.cos(a/2))
P={k:np.array(v) for k,v in H['poses'].items()}; ax=lambda q: norm(q[:3]) if np.linalg.norm(q[:3])>1e-3 else np.array([0,0,1.])
AX=[ax(P['fist'][i]) for i in range(19)]
f=norm(J[7]-J[3]); t=norm(J[4]-J[13]); pn=norm(np.cross(t,f)); print('f',f,'t',t,'palm',pn)       # fingers, towards the index side, out of the palm
gq=np.array(H['gq']); gp=np.array(H['gp']); a0=qr(gq)@[0,1,0]; z0=qr(gq)@[0,0,1]; print('axis',a0,'front',z0,'gp along f',gp@f,'palm',gp@pn,'side',gp@t)
def pose(x):
    q=[np.array([0,0,0,1.])]*19
    for k in range(4):
        b=4+3*k; q[b]=qm(qa(AX[b]*x[3*k]),qa(pn*x[17+k])); q[b+1]=qa(AX[b+1]*x[3*k+1]); q[b+2]=qa(AX[b+2]*x[3*k+2])
    q[16]=qa(x[12:15]); q[17]=qa(AX[17]*x[15]); q[18]=qa(AX[18]*x[16]); return q
def joints(q):
    G=[None]*19; O=[None]*19
    for b in range(4): G[b]=np.eye(3); O[b]=J[b]
    for b in range(4,19): p=PAR[b]; G[b]=G[p]@qr(q[b]); O[b]=O[p]+G[p]@T[b]
    return G,O
def skin(G,O):
    out=np.zeros_like(V); Gs=np.array(G); Os=np.array(O)
    for c in range(SI.shape[1]):
        b=SI[:,c]; out+=SW[:,c:c+1]*(np.einsum('nij,nj->ni',Gs[b],V-J[b])+Os[b])
    return out
def axis(x): e1=f; e2=pn; a=norm(a0+x[23]*e1+x[24]*e2); return J[3]+gp+x[21]*e1+x[22]*e2,a
TIP=[J[b+2]+norm(J[b+2]-J[b+1])*.021 for b in (4,7,10,13)]+[J[18]+norm(J[18]-J[17])*.026]
seg=[np.where(dom==b)[0] for b in range(19)]; palm=np.where((dom==3)&(((V-J[3])@f)>.035)&(((V-J[3])@pn)>0))[0]
def capd(a,b,c,d): # distance between two segments
    u=b-a; v=d-c; w=a-c; A=u@u; B=u@v; C=v@v; D=u@w; E=v@w; den=A*C-B*B; s=np.clip((B*E-C*D)/den,0,1) if den>1e-12 else 0; t_=np.clip((B*s+E)/C,0,1); s=np.clip((B*t_-D)/A,0,1); return np.linalg.norm(a+u*s-c-v*t_)
def res(x,r,full=False):
    q=pose(x); G,O=joints(q); W=skin(G,O); c,a=axis(x); d=W-c; al=d@a; s=np.linalg.norm(d-al[:,None]*a,axis=1)-r; R=[]
    pen=np.minimum(0,s+.0014); R.append(pen*90*1.0)
    sm=lambda ii: np.sort(s[ii])[:5].mean() if len(ii) else 0
    for k in range(4):
        b=4+3*k; w=[.9,1.1,1.3]
        for m in range(3): R.append([(sm(seg[b+m])+.0006)*w[m]*160])
    R.append([(sm(palm)+.0006)*260]); R.append([(sm(seg[18])+.0006)*70]); 
    tips=[O[b+2]+G[b+2]@(TIP[k]-J[b+2]) for k,b in enumerate((4,7,10,13,16))]
    th=[(O[17],O[18]),(O[18],tips[4])]
    for (p,q_) in th:
        for k,b in enumerate((4,7)):
            for (m,n) in ((O[b],O[b+1]),(O[b+1],O[b+2]),(O[b+2],tips[k])): R.append([min(0,capd(p,q_,m,n)-.0172)*260])
    # natural hand: joints move together, small spread, the thumb pad over the first joint of the fingers
    for k in range(4): R.append([(x[3*k+2]-.62*x[3*k+1])*.5,max(0,x[3*k]-1.45)*4,max(0,x[3*k+1]-1.6)*4,max(0,x[3*k+2]-1.1)*4,max(0,-x[3*k])*4,max(0,-x[3*k+1])*4,max(0,-x[3*k+2])*4,x[17+k]*2.2])
    for k in range(4): R.append([(x[3*k]-TH1)*.6,(x[3*k+1]-TH2)*.35])
    for k in range(3): R.append([(x[3*k]-x[3*k+3])*.45,(x[3*k+1]-x[3*k+4])*.25])
    R.append((x[12:15]-TH0)*.35); R.append([max(0,x[15]-.9)*3,max(0,-x[15]-.1)*3,max(0,x[16]-1.2)*3,max(0,-x[16]-.15)*3]); R.append([(x[21]+.006)*8,x[22]*4,x[23]*.8,x[24]*1.6])
    target=O[8]*.55+O[5]*.45; R.append((tips[4]-target)@np.array([a,norm(np.cross(a,pn))]).T*14)
    v=np.concatenate([np.ravel(np.asarray(z,float)) for z in R]); return (v,s,W,G,O,c,a,tips) if full else v
def rv(q): w=np.clip(q[3],-1,1); s_=np.linalg.norm(q[:3]); return np.zeros(3) if s_<1e-9 else q[:3]/s_*2*np.arctan2(s_,w)
TH0=rv(P['fist'][16]); an=lambda i: 2*np.arctan2(np.linalg.norm(P['fist'][i][:3]),P['fist'][i][3])
x0=np.array([an(4+i) for i in range(12)]+list(TH0)+[an(17),an(18)]+[0]*4+[0,0,0,0.])
if __name__=='__main__':
    out={}; VIEW={}
    for r in [float(v) for v in sys.argv[1:]] or [.016]:
        TH1=1.05-(r-.016)*14; TH2=1.35-(r-.016)*18
        best=None
        for t0 in (0,1,2):
            x=x0.copy(); x[22]=r-.016; x[21]=-.006; x[0:12]=[TH1,TH2,.6*TH2]*4
            if t0==1: x[12:15]*=.4
            if t0==2: x[12:15]=TH0+pn*.4
            o=least_squares(res,x,args=(r,),method='trf',max_nfev=70,x_scale=np.array([1]*21+[.02,.02,.3,.3])); 
            if best is None or o.cost<best.cost: best=o
        x=best.x; v,s,W,G,O,c,a,tips=res(x,r,True); print(f'r {r:.3f} cost {best.cost:.3f} deepest {s.min()*1000:.1f} mm  under -1mm {int((s<-.001).sum())}  finger',np.round(x[:12],2),'thumb',np.round(x[12:17],2),'spread',np.round(x[17:21],2),'bar',np.round(x[21:],3))
        for k,b in enumerate((4,7,10,13,16)): print('   ',['index','middle','ring','pinky','thumb'][k],[round(float(s[seg[b+m]].min()*1000),1) for m in range(3)])
        g=c-J[3]; z=z0-a*(z0@a); z=norm(z); xx=np.cross(a,z); R=np.array([xx,a,z]).T; out[f'{r:.3f}']={'q':[list(map(float,q)) for q in pose(x)],'p':g.tolist(),'R':R.tolist()}
    json.dump(out,open(S+'grip/out.json','w'))
