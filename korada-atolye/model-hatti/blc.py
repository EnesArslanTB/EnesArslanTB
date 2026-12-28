# shared helpers for the headless Blender asset pipeline
import bpy, numpy as np, math, os, sys
from mathutils import Matrix, Vector, Euler
S='/tmp/claude-0/s/501060920150/scratchpad/'
PH=S+'src/ph/models/'; TX=S+'src/ph/tex/'
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def import_gltf(p):
    before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=p)
    return [o for o in bpy.data.objects if o not in before]
def meshes(obs): return [o for o in obs if o.type=='MESH']
def bake_xf(o):
    # apply world matrix to the mesh data, drop parent
    m=o.matrix_world.copy(); o.parent=None
    if o.data.users>1: o.data=o.data.copy()
    o.data.transform(m)
    if m.determinant()<0: o.data.flip_normals()
    o.matrix_world=Matrix.Identity(4)
def join(obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]
    if len(obs)>1: bpy.ops.object.join()
    return bpy.context.view_layer.objects.active
def apply_mod(o,m):
    bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier=m.name)
def ntris(o):
    return sum(len(p.vertices)-2 for p in o.data.polygons)
def decimate(o,target):
    n=ntris(o)
    if n<=target: return
    m=o.modifiers.new('d','DECIMATE'); m.ratio=target/n; m.use_collapse_triangulate=True
    apply_mod(o,m)
def bbox(o):
    v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3)
    return v.min(0),v.max(0)
def arrays(o,uvname=None,color=None):
    """indexed arrays in game space (Y up, -Z forward): pos,nrm,uv,idx,(col)"""
    me=o.data; me.calc_loop_triangles()
    nl=len(me.loops); nt=len(me.loop_triangles)
    co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    lv=np.empty(nl,np.int32); me.loops.foreach_get('vertex_index',lv)
    nr=np.empty(nl*3,np.float32); me.corner_normals.foreach_get('vector',nr); nr=nr.reshape(-1,3)
    uv=np.zeros((nl,2),np.float32)
    if me.uv_layers:
        l=me.uv_layers[uvname] if uvname else me.uv_layers.active
        u=np.empty(nl*2,np.float32); l.data.foreach_get('uv',u); uv=u.reshape(-1,2)
    tl=np.empty(nt*3,np.int32); me.loop_triangles.foreach_get('loops',tl)
    cols=[co[lv[tl]],nr[tl],uv[tl]]
    if color and color in me.color_attributes:
        ca=me.color_attributes[color]; c=np.empty(len(ca.data)*4,np.float32); ca.data.foreach_get('color',c); c=c.reshape(-1,4)
        cols.append(c[tl] if ca.domain=='CORNER' else c[lv[tl]])
    mi=np.empty(nt,np.int32); me.loop_triangles.foreach_get('material_index',mi)
    key=np.concatenate([np.round(cols[0]*20000),np.round(cols[1]*200),np.round(cols[2]*8192)]+([np.round(cols[3]*255)] if len(cols)>3 else []),axis=1).astype(np.int64)
    _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1)
    # order vertices by first use
    order=np.full(len(first),-1,np.int64); seen=0
    ff=np.full(len(first),1<<60,np.int64); np.minimum.at(ff,inv,np.arange(len(inv)))
    rank=np.argsort(ff); newid=np.empty(len(first),np.int64); newid[rank]=np.arange(len(first))
    idx=newid[inv].astype(np.uint32); src=ff[rank]
    P=cols[0][src]; N=cols[1][src]; U=cols[2][src]
    toY=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1)
    r=dict(pos=toY(P).astype(np.float32),nrm=toY(N).astype(np.float32),uv=U.astype(np.float32),idx=idx,mat=mi)
    if len(cols)>3: r['col']=cols[3][src]
    return r
# ---- preview rendering
def cam_look(loc,target,lens=50,ortho=None):
    c=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',c); bpy.context.scene.collection.objects.link(o)
    d=Vector(target)-Vector(loc); o.location=loc; o.rotation_euler=d.to_track_quat('-Z','Y').to_euler(); c.lens=lens
    c.clip_end=5000
    if ortho: c.type='ORTHO'; c.ortho_scale=ortho
    bpy.context.scene.camera=o; return o
def render(path,w=640,h=480,samples=16,transparent=False,denoise=True,sky=(0.55,0.65,0.8),strength=0.8,sun=3.0,sunrot=(0.8,0.2,0.6),view='AgX'):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=samples
    sc.cycles.use_denoising=denoise; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.render.resolution_percentage=100
    sc.render.film_transparent=transparent; sc.render.threads_mode='AUTO'
    if sky is not None:
        wd=bpy.data.worlds.new('w'); wd.use_nodes=True; b=wd.node_tree.nodes['Background']; b.inputs[0].default_value=(*sky,1); b.inputs[1].default_value=strength; sc.world=wd
    if sun:
        l=bpy.data.lights.new('s','SUN'); l.energy=sun; l.angle=0.05; o=bpy.data.objects.new('s',l); o.rotation_euler=sunrot; sc.collection.objects.link(o)
    sc.view_settings.view_transform=view; sc.render.image_settings.file_format='PNG'; sc.render.filepath=path
    bpy.ops.render.render(write_still=True)
