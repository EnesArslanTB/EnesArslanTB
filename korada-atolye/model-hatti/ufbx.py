# reads the person's binary FBX animals through Blender: mesh in bind pose + global bone matrices per frame, y up, facing +Z
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
AX=np.array([[1,0,0],[0,0,1],[0,-1,0]],float)   # blender (x,y,z) -> ours (x,z,-y)
class U:
    def __init__(s,path,mesh):
        reset(); bpy.ops.import_scene.fbx(filepath=path); s.arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); s.ob=bpy.data.objects[mesh]; s.sc=bpy.context.scene; s.names=[b.name for b in s.arm.data.bones]; s.par=[s.names.index(b.parent.name) if b.parent else -1 for b in s.arm.data.bones]; s.sc.frame_set(0); s.W=np.array(s.arm.matrix_world); s.rest=[s.W@np.array(b.matrix_local) for b in s.arm.data.bones]
        s.acts={a.name.split('|')[1]:a for a in bpy.data.actions if a.name.startswith(s.arm.name+'|')}
    def bind(s):   # vertices in bind pose, world space of blender (the mesh is parented to the armature)
        s.arm.data.pose_position='REST'; bpy.context.view_layer.update(); M=np.array(s.ob.matrix_world); v=np.empty(len(s.ob.data.vertices)*3,np.float32); s.ob.data.vertices.foreach_get('co',v); v=v.reshape(-1,3); s.arm.data.pose_position='POSE'; return v@M[:3,:3].T+M[:3,3]
    def frames(s,act,fr):
        a=s.acts[act]; s.arm.animation_data_create(); s.arm.animation_data.action=a
        if hasattr(a,'slots') and len(a.slots): s.arm.animation_data.action_slot=next((q for q in a.slots if q.target_id_type in('OBJECT','UNSPECIFIED')),a.slots[0])
        out=[]
        for f in fr: s.sc.frame_set(int(f),subframe=float(f)-int(f)); W=np.array(s.arm.matrix_world); out.append([W@np.array(s.arm.pose.bones[n].matrix) for n in s.names])
        return np.array(out)
def weights(u,V):
    W=np.zeros((len(u.ob.data.vertices),len(u.names)),np.float32); gi=[u.names.index(g.name) if g.name in u.names else -1 for g in u.ob.vertex_groups]
    for v in u.ob.data.vertices:
        for g in v.groups:
            if gi[g.group]>=0: W[v.index,gi[g.group]]+=g.weight
    bad=W.sum(1)<1e-4; W[bad,0]=1; return W/W.sum(1,keepdims=True)
def skinG(u,V,W,G):  # one frame of global matrices
    D=np.array([G[i]@np.linalg.inv(u.rest[i]) for i in range(len(G))]); H=np.concatenate([V,np.ones((len(V),1))],1); return np.einsum('vb,bij,vj->vi',W,D,H)[:,:3]
def strip(u,V,W,G,labels,out,cols=10,s=190,side=1):   # quick side view silhouettes
    from PIL import Image,ImageDraw
    F=[list(p.vertices) for p in u.ob.data.polygons]; r=(len(G)+cols-1)//cols; im=Image.new('RGB',(cols*s,r*s),(150,160,170)); d=ImageDraw.Draw(im); a,b=V.min(0),V.max(0); k=s*.62/max(b[1]-a[1],b[2]-a[2])
    for i,g in enumerate(G):
        P=skinG(u,V,W,g); ox,oy=(i%cols)*s+s/2,(i//cols)*s+s*.86; X=ox+(P[:,1]-(a[1]+b[1])/2)*k*side; Y=oy-(P[:,2]-a[2])*k; o=np.argsort([P[f,0].mean() for f in F]); n=[np.cross(P[f[1]]-P[f[0]],P[f[2]]-P[f[0]]) for f in F]
        for j in o:
            q=n[j]; l=abs(q[0])/(np.linalg.norm(q)+1e-12); c=int(60+130*l); d.polygon([(X[v],Y[v]) for v in F[j]],fill=(c,int(c*.8),int(c*.6)))
        d.text(((i%cols)*s+4,(i//cols)*s+3),str(labels[i]),fill=(255,255,0)); d.line([((i%cols)*s,oy),((i%cols)*s+s,oy)],fill=(90,90,90))
    im.save(out,quality=85)
