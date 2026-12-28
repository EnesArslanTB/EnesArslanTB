# island statistics of the supplied trees: how many separate cards, their size and which part of the texture they use
import bpy, sys, glob, numpy as np
from collections import Counter
S='/tmp/claude-0/s/501060920150/scratchpad/'; k=sys.argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
if k=='1': bpy.ops.import_scene.fbx(filepath=S+'src/usertree1/source/Tree.fbx')
else: bpy.ops.wm.open_mainfile(filepath=glob.glob(S+'src/usertree2/source/*.blend')[0],load_ui=False,use_scripts=False)
for o in [o for o in bpy.context.scene.objects if o.type=='MESH']:
    me=o.data; me.calc_loop_triangles(); n=len(me.vertices); P=np.zeros(n*3); me.vertices.foreach_get('co',P); P=P.reshape(-1,3); M=np.array(o.matrix_world); P=P@M[:3,:3].T+M[:3,3]
    T=np.zeros(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('vertices',T); T=T.reshape(-1,3); L=np.zeros(len(T)*3,int); me.loop_triangles.foreach_get('loops',L); L=L.reshape(-1,3); UV=np.zeros(len(me.loops)*2); me.uv_layers[0].data.foreach_get('uv',UV); UV=UV.reshape(-1,2); mi=np.zeros(len(T),int); me.loop_triangles.foreach_get('material_index',mi)
    par=np.arange(n)
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for a,b,c in T:
        a,b,c=f(a),f(b),f(c); par[b]=a; par[c]=a
    r=np.array([f(i) for i in range(n)]); tr=r[T[:,0]]; ids,cnt=np.unique(tr,return_counts=True); print(o.name,'islands',len(ids),'tris per island',Counter(cnt.tolist()).most_common(8),'mat',Counter(mi.tolist()),'uv',UV.min(0).round(2),UV.max(0).round(2))
    for i in ids[:4]:
        t=T[tr==i]; p=P[np.unique(t)]; u=UV[L[tr==i].ravel()]; print('  size',(p.max(0)-p.min(0)).round(2),'uv',u.min(0).round(2),u.max(0).round(2))
    if k=='2' and o.name.startswith('Bark'):
        xs=np.array([P[np.unique(T[tr==i])].mean(0) for i in ids]); base=[(P[np.unique(T[tr==i])][:,2].min(),P[np.unique(T[tr==i])].mean(0).round(1).tolist(),int((tr==i).sum())) for i in ids]; base.sort(key=lambda q:-q[2]); print(' big parts',base[:12])
    if me.shape_keys:
        for kb in me.shape_keys.key_blocks:
            d=np.zeros(n*3); kb.data.foreach_get('co',d); d=d.reshape(-1,3); b=np.zeros(n*3); me.shape_keys.key_blocks[0].data.foreach_get('co',b); print('  key',kb.name,'max shift',np.abs(d-b.reshape(-1,3)).max().round(3))
