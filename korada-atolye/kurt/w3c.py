# levels 1 and 2: the finished half of level 0 reduced together with its texture coordinates. out: work/lod.npz (P,F,uv,L per level)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); from w3 import *; S='/tmp/claude-0/s/501060920150/scratchpad/free/'
from w4 import unwrap; from coat import ras; from ortho import *
z=np.load(S+'work/h0uv.npz'); P0,F0,U0,L0=z['P'],z['F'],z['uv'],z['L']; R=1024; pos,_,fi=ras(np.stack([U0[...,0]*R,(1-U0[...,1])*R],-1),P0[F0],P0[F0],L0,R); from scipy import ndimage as ni; ii=ni.distance_transform_edt(fi<0,return_distances=False,return_indices=True); r={}; pics=[]
for lv,n in((1,int(sys.argv[1])),(2,int(sys.argv[2]))):
    reset(); o=new(P0,F0); me=o.data; ul=me.uv_layers.new(name='uv'); ul.data.foreach_set('uv',U0.astype(np.float32).ravel()); [me.materials.append(bpy.data.materials.new(f'p{i}')) for i in range(10)]; me.polygons.foreach_set('material_index',L0.astype(np.int32)); me.update()
    x,y,q=P0.T; k=np.full(len(P0),.12); k=np.where((q>.50)&(y>.66),.30,k); k=np.where((np.abs(y-.19)<.10)|(y<.30),.34,k); k=np.where((q<-.36)&(y>.24),.36,k); k=np.where((y>.885)&(x>.035)&(q>.45),.75,k); k=np.where((np.linalg.norm(P0-w3eye,axis=1)<.03) if False else np.zeros(len(P0),bool),.5,k); r_=z['L']; g=o.vertex_groups.new(name='w'); [g.add([i],float(1-w),'REPLACE') for i,w in enumerate(k)]
    dec(o,n,1.,'w'); 
    for v in me.vertices:
        if abs(v.co.x)<2e-3 and False: v.co.x=0
    P=co(o); F=np.array([p.vertices[:] for p in me.polygons]); L=np.empty(len(F),np.int32); me.polygons.foreach_get('material_index',L); u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get('uv',u); u=u.reshape(-1,3,2).astype(float)
    E={}; [E.setdefault(tuple(sorted((int(f[i]),int(f[(i+1)%3])))),[]).append(0) for f in F for i in range(3)]; b=np.unique([v for e,c in E.items() if len(c)==1 for v in e]); print('level',lv,len(F),len(P),'open vertices',len(b),'their largest x',np.abs(P[b,0]).max().round(5)); P[b,0]=0
    ti=np.clip((u[...,0]*R).astype(int),0,R-1),np.clip(((1-u[...,1])*R).astype(int),0,R-1); q=pos[ii[0][ti[1],ti[0]],ii[1][ti[1],ti[0]]]; d=np.linalg.norm(q-P[F],axis=-1); print('  texture place off by m: median, 95%, max',np.percentile(d,[50,95,100]).round(4)); r.update({f'P{lv}':P,f'F{lv}':F,f'uv{lv}':u,f'L{lv}':L}); pics+=[view(P,F,'left',(-.62,.72,0,.98),700),view(P,F,'front',(-.05,.22,0,.98),700)]
np.savez(S+'work/lod.npz',**r); sheet(pics,S+'prev/h12.jpg',4)
