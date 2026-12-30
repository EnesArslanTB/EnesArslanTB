# the felt cloak (kepenek): pattern, drape over the idle pose, weights, back to the rest pose
from wbase import *
import time
NU,NV,OPEN=112,46,27   # columns, rows, rows sewn shut at the front
def pattern(nk):
    P=[]; UV=[]
    for j in range(NV+1):
        v=j/NV; s=v*.86
        r=.082+min(s,.235)*np.sin(np.radians(74))+max(0,min(s,.235+.0)-.0)*0+max(0,s-.235)*np.sin(np.radians(15)); y=.030-min(s,.235)*np.cos(np.radians(74))-max(0,s-.235)*np.cos(np.radians(15))
        for i in range(NU+1):
            u=i/NU; a=np.pi+(u-.5)*2*np.pi*.9985; k=min(1,s/.235); rx=r*(1+.13*k); rz=r*(1-.13*k); P.append(nk+[rx*np.sin(a)*-1,y,rz*np.cos(a)*1.0]); UV.append((u,v))
    return np.array(P),np.array(UV)
def faces():
    F=[]; mp=np.arange((NU+1)*(NV+1))
    for j in range(OPEN+1): mp[j*(NU+1)+NU]=j*(NU+1)
    for j in range(NV):
        for i in range(NU): a=j*(NU+1)+i; F.append([mp[a],mp[a+NU+1],mp[a+NU+2],mp[a+1]])
    return F,mp
def run():
    reset(); G,GP=pose('idle',0); M=mats(G,GP); B=lbs(P0,W0,M); nk=GP[bi('neck_01')]+np.array([0,.0,.012]); P,UV=pattern(nk); F,mp=faces(); used=np.unique(mp); rev=np.full(len(P),-1); rev[used]=np.arange(len(used)); F2=[[rev[q] for q in f] for f in F]; Pu=P[used]
    c1,_=body_obj(B,TORSO|ARMS|HANDS|LEGS|FACE); col=join([c1,mesh('k',lbs(PM,WM,M),TM)]); decimate(col,18000); o=mesh('cape',Pu,F2); v=used//(NU+1); pin=np.where(v==0,1.,np.where(v==1,.6,0)); t=time.time()
    X=cloth(o,col,70,pin,quality=9,mass=.55,tension_stiffness=60,compression_stiffness=60,shear_stiffness=30,bending_stiffness=9,tension_damping=18,compression_damping=18,shear_damping=18,bending_damping=2,air_damping=3,outer=.012,dist=.006,friction=20); print('sim',round(time.time()-t,1),'s',X.min(0).round(2),X.max(0).round(2))
    ok=((RG&(ARMS|TORSO|LEGS))>0)[T0].all(1); Fb=T0[ok]; bv=BVHTree.FromPolygons([tuple(p) for p in B],[tuple(map(int,f)) for f in Fb]); A=smooth_w
    far=.013+.017*np.clip((1.02-X[:,1])/.12,0,1)  # more room over the thighs: they swing under it
    for k in range(5):
        dx=np.zeros_like(X); n=0
        for i,p in enumerate(X):
            l,nn,f,dist=bv.find_nearest(Vector(p),.06)
            if l is None: continue
            l=np.array(l); nn=np.array(nn); sd=(p-l)@nn
            if sd<far[i]: dx[i]=nn*(far[i]-sd); n+=1
        e=dx.copy()
        for _ in range(3): mx=np.linalg.norm(e,axis=1,keepdims=True); g=np.zeros_like(e); c=np.zeros(len(e)); fa=np.array(F2); [(np.add.at(g,fa[:,a],e[fa[:,b_]]),np.add.at(c,fa[:,a],1)) for a,b_ in((0,1),(1,2),(2,3),(3,0),(1,0),(2,1),(3,2),(0,3))]; g/=np.maximum(c,1)[:,None]; e=np.where(np.linalg.norm(dx,axis=1,keepdims=True)>0,np.where(mx>np.linalg.norm(g,axis=1,keepdims=True),e,g),g)
        X=X+e; print('push',k,n,round(float(np.linalg.norm(dx,axis=1).max()),4))
        if n<12: break
    np.savez(OUT+'cape_sim.npz',X=X,F=np.array(F2),used=used,UV=UV,rev=rev,mp=mp)
def weights():
    s=np.load(OUT+'cape_sim.npz'); X=s['X']; F=s['F']; G,GP=pose('idle',0); M=mats(G,GP); B=lbs(P0,W0,M); ok=(RG&(TORSO|ARMS|LEGS|FACE))>0; Fb=T0[ok[T0].all(1)]; bv=BVHTree.FromPolygons([tuple(p) for p in B],[tuple(map(int,f)) for f in Fb]); W,D=bary(bv,B,Fb,W0,X)
    I=bi
    for q in 'lr':
        lo=W[:,I('lowerarm_'+q)]+sum(W[:,i] for i,n in enumerate(NM) if n.endswith('_'+q) and n.startswith(('hand','index','middle','ring','pinky','thumb')))
        for i,n in enumerate(NM):
            if n.endswith('_'+q) and n.startswith(('lowerarm','hand','index','middle','ring','pinky','thumb')): W[:,i]=0
        W[:,I('upperarm_'+q)]+=lo*.72; W[:,I('spine_01')]+=lo*.28; c=W[:,I('calf_'+q)]; W[:,I('calf_'+q)]=0; W[:,I('thigh_'+q)]+=c; t=W[:,I('thigh_'+q)]; W[:,I('pelvis')]+=t*.28; W[:,I('thigh_'+q)]=t*.72
    W[:,I('spine_03')]+=W[:,I('head')]+W[:,I('neck_01')]*.6; W[:,I('neck_01')]*=.4; W[:,I('head')]=0; W=smooth_w(W,F,len(X),34); v=s['used']//(NU+1); R=unlbs(X,W,M); np.savez(OUT+'cape_rest.npz',P=R,W=W,F=F,uv=s['UV'][s['used']],v=v); print('rest',R.min(0).round(2),R.max(0).round(2),'dist',D.max().round(3))
def look():
    s=np.load(OUT+'cape_rest.npz'); H=None; ims=[]
    for c,f in (('idle',0),('sprint',4),('rifle-idle',0),('mining',9),('crouch-idle',0),('walk',6)):
        reset(); M=mats(*pose(c,f)); hm=hero_mats(); hero_view(lbs(P0,W0,M),BAGS,hm); mesh('cape',lbs(s['P'],s['W'],M),s['F'],mat=simple('felt',(.42,.37,.29),.95)); y0=lbs(P0,W0,M)[:,1].max()/2; sheet('_c.jpg',((28,y0,3.3),(205,y0,3.3)),300,420,8); ims.append(Image.open(S+'prev/_c.jpg').copy())
    sh=Image.new('RGB',(1800,840)); [sh.paste(im,((i%3)*600,(i//3)*420)) for i,im in enumerate(ims)]; sh.save(S+'prev/cape.jpg',quality=88)
if __name__=='__main__':
    for a in sys.argv[1:]: globals()[a]()
