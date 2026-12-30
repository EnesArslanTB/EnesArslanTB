# every point and triangle of the person's original file against every mesh of the game's hero and wear packs. The file is only read for this comparison.
import bpy,sys,json,numpy as np; from scipy.spatial import cKDTree; from mathutils import Matrix
S='/tmp/claude-0/s/501060920150/scratchpad/'; bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='/root/.claude/uploads/d65d79a4-5f34-5f95-aac1-32cdc1cd9cdc/d8992ae4-RTC7d.fbx',use_anim=False)
P=[];T=[];k=0
for o in bpy.data.objects:
    if o.type!='MESH': continue
    m=o.data; m.calc_loop_triangles(); v=np.empty(len(m.vertices)*3); m.vertices.foreach_get('co',v); v=v.reshape(-1,3); M=np.array(o.matrix_world); v=v@M[:3,:3].T+M[:3,3]; t=np.empty(len(m.loop_triangles)*3,int); m.loop_triangles.foreach_get('vertices',t); P.append(v); T.append(t.reshape(-1,3)+k); k+=len(v); print(o.name,len(v),len(m.loop_triangles))
P=np.concatenate(P); T=np.concatenate(T); P=np.stack([P[:,0],P[:,2],-P[:,1]],1); print('original',len(P),'points',P.min(0).round(3),P.max(0).round(3)); np.savez(S+'yk/iz/ozgun.npz',P=P,T=T)
d=np.load(S+'out/char/eski/hero.npz',allow_pickle=True); q=d['pos0']; print('old game model',len(q),q.min(0).round(3),q.max(0).round(3))
