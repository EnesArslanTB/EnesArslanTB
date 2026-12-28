# step 3: dense half -> game mesh halves (3 levels) with texture coordinates; everything in Blender space (x,-z,y)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); S='/tmp/claude-0/s/501060920150/scratchpad/free/'; sys.path.insert(0,S+'pipe')
from blc import *; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; import bmesh, heapq; from w2 import EYE, NOSE, sm
def tob(P): return np.stack([P[:,0],-P[:,2],P[:,1]],1)
def tog(P): return np.stack([P[:,0],P[:,2],-P[:,1]],1)
def co(o): v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); return tog(v.reshape(-1,3).astype(float))
def new(P,F,n='m'): me=bpy.data.meshes.new(n); me.from_pydata(tob(P).tolist(),[],F.tolist()); o=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(o); return o
def snap(o,e=.0012):
    bm=bmesh.new(); bm.from_mesh(o.data); 
    for v in bm.verts:
        if v.is_boundary or abs(v.co.x)<1e-4: v.co.x=0
    bm.to_mesh(o.data); bm.free()
def keep(P):   # 1 = keep the small forms (face, toes, ears), 0 = decimate freely
    x,y,z=P.T; r=lambda c,a,b: 1-sm(a,b,np.linalg.norm(P-np.asarray(c),axis=1)); k=np.maximum.reduce([r(EYE,.018,.040),r(NOSE,.022,.045),.62*sm(.575,.60,z)*sm(.62,.66,y),.55*sm(.875,.89,y)*sm(.030,.045,x),.42*sm(.47,.53,z)*sm(.64,.70,y),.45*(1-sm(.045,.075,y)),.15*(1-sm(.25,.40,y))]); return k
def dec(o,n,f=1.,g='keep'):
    m=o.modifiers.new('d','DECIMATE'); m.ratio=n/ntris(o); m.use_collapse_triangulate=True
    if g: m.vertex_group=g; m.vertex_group_factor=f
    apply_mod(o,m)
HEAD=lambda P: (P[:,2]>.500)&(P[:,1]>.655)
PAW=lambda P: P[:,1]<.060
def size(P):   # wished edge length of the rest
    x,y,z=P.T; m=np.minimum; mix=lambda lo,hi,t: lo+(hi-lo)*t; l=m(np.full(len(P),.040),mix(.0180,.040,sm(.26,.46,y))); l=np.where(y>.12,m(l,mix(.0142,.05,sm(.055,.12,np.abs(y-.185)))),.0142); t=(z<-.36)&(y>.235); l=np.where(t,mix(.0090,.036,sm(.240,.42,y)),l); h=sm(.42,.51,z)*sm(.60,.68,y); return np.where(h>0,m(l,mix(.040,.0215,h)),l)
def region(o,mask,n):   # reduce one part to n triangles
    k=mask(co(o)); F=np.array([p.vertices[:] for p in o.data.polygons]); c=int(k[F].all(1).sum()); g=o.vertex_groups.get('w') or o.vertex_groups.new(name='w'); g.add([int(i) for i in np.where(k)[0]],1.,'REPLACE'); g.add([int(i) for i in np.where(~k)[0]],0.,'REPLACE'); t=ntris(o)-(c-n); dec(o,t,1.,'w'); snap(o); print('part',c,'->',int(mask(co(o))[np.array([p.vertices[:] for p in o.data.polygons])].all(1).sum()),'all',ntris(o))
def half(nh=1500,np_=300,k=1.):
    from remesh import Surf, remesh
    z=np.load(S+'work/half.npz'); P,F=z['P'],z['F']; o=new(P,F); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-5); bm.to_mesh(o.data); bm.free(); snap(o)
    bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT'); L=sorted(bpy.context.scene.objects,key=lambda q:-len(q.data.vertices)); [bpy.data.objects.remove(q) for q in L[1:]]; o=L[0]
    dec(o,40000,0,None); snap(o); region(o,HEAD,nh); region(o,PAW,np_); region(o,lambda P: ~(HEAD(P)|PAW(P)),5000); P=co(o); F=np.array([p.vertices[:] for p in o.data.polygons]); bpy.data.objects.remove(o); sf=Surf(z['D'],z['o'],float(z['h'])); P,F=remesh(P,F,sf,lambda q: size(q)*k,fix=lambda q: HEAD(q)|PAW(q)); print('half',len(F),len(P)); return P,F,sf
if __name__=='__main__':
    reset(); P,F,sf=half(int(sys.argv[1]),int(sys.argv[2]),float(sys.argv[3])); o=new(P,F); bm=bmesh.new(); bm.from_mesh(o.data); print('open',sum(e.is_boundary for e in bm.edges),'bad',sum(not e.is_manifold and not e.is_boundary for e in bm.edges),'x of open',max(abs(v.co.x) for e in bm.edges if e.is_boundary for v in e.verts)); bm.free(); np.savez(S+'work/h0.npz',P=P,F=F); Pm=P*[-1,1,1]; np.savez(S+'work/l0.npz',P=np.concatenate([P,Pm]),F=np.concatenate([F,F[:,::-1]+len(P)]))
