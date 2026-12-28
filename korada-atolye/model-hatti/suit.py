# the sealed crater suit: body grown and remeshed, then draped with too much cloth so that it creases by itself
from wbase import *
import time
from scipy.spatial import cKDTree
def rm(o,v):
    m=o.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=v; m.use_smooth_shade=True; apply_mod(o,m)
def nrmls(o): n=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('normal',n); return toG(n.reshape(-1,3).astype(float))
def setv(o,P): o.data.vertices.foreach_set('co',toB(P).astype(np.float32).ravel()); o.data.update()
def run():
    reset(); c=comps(); u,n=np.unique(c,return_counts=True); ok=(c==u[np.argmax(n)]); F=T0[ok[T0].all(1)]; used=np.unique(F); mp=np.full(len(P0),-1); mp[used]=np.arange(len(used)); o=mesh('b',P0[used],mp[F]); m=o.modifiers.new('w','WELD'); m.merge_threshold=1e-4; apply_mod(o,m)
    boots,_=body_obj(P0,FEET); o=join([o,boots]); rm(o,.012); P=verts(o); T=cKDTree(P0); dd,ii=T.query(P); WW=W0[ii]; g=lambda *q: WW[:,[i for i,x in enumerate(NM) if x.startswith(q)]].sum(1)
    k=.017+.016*g('spine','pelvis','clavicle')+.007*g('thigh')+.006*g('calf')+.004*g('upperarm','lowerarm'); k=np.where(P[:,1]>1.53,.006,k); setv(o,P+nrmls(o)*k[:,None]); rm(o,.0125); m=o.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=5; apply_mod(o,m)
    P=verts(o); dd,ii=T.query(P); WW=W0[ii]; J=lambda n: JB[bi(n)]; pin=np.zeros(len(P)); r=[]
    def ring(a,b,t,w,s=1.):  # pins a thin slice across the limb a->b
        A,Bn=J(a),J(b); ax=nrm(Bn-A); l=np.linalg.norm(Bn-A); q=((P-A)@ax)/l; dr=np.linalg.norm((P-A)-((P-A)@ax)[:,None]*ax,axis=1); pin[(np.abs(q-t)<w)&(dr<.16)]=s
    for q in 'lr': ring('lowerarm_'+q,'hand_'+q,.84,.05); ring('calf_'+q,'foot_'+q,.55,.05)
    pin[np.abs(P[:,1]-1.075)<.014]=.6; pin[P[:,1]>1.50]=1; pin[P[:,1]<.26]=1; 
    for q in 'lr': A=J('hand_'+q); pin[(P-A)@nrm(J('middle_01_'+q)-A)>-.004]=1
    col,_=body_obj(P0,TORSO|ARMS|HANDS|LEGS|FACE|FEET); decimate(col,16000); F=[list(p.vertices) for p in o.data.polygons]; t=time.time()
    X=cloth(o,col,46,pin,quality=8,mass=.32,tension_stiffness=22,compression_stiffness=22,shear_stiffness=8,bending_stiffness=.35,tension_damping=8,compression_damping=8,shear_damping=8,bending_damping=.5,air_damping=2,shrink_min=-.06,outer=.010,dist=.004,friction=8); print('sim',round(time.time()-t,1),'s verts',len(X),'move',np.linalg.norm(X-P,axis=1).max().round(3)); np.savez(OUT+'suit_sim.npz',X=X,F=np.array(F,dtype=object),start=P)
def look():
    s=np.load(OUT+'suit_sim.npz',allow_pickle=True); reset(); mesh('suit',s['X'],s['F'],mat=simple('canvas',(.10,.19,.17),.62)); sheet('suit.jpg',((20,.95,3.0),(200,.95,3.0),(65,1.2,1.7),(-20,.6,1.9)),440,640,14)
if __name__=='__main__':
    for a in sys.argv[1:]: globals()[a]()
