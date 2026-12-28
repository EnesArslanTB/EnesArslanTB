# quick look at the two supplied trees: renders each from two sides
import bpy, sys, math, glob
from mathutils import Vector
S='/tmp/claude-0/s/501060920150/scratchpad/'; k=sys.argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
if k=='1':
    bpy.ops.import_scene.fbx(filepath=S+'src/usertree1/source/Tree.fbx'); T=S+'src/usertree1/textures/'
    def mat(m,col,op=None,nor=None):
        nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(T+col); nt.links.new(t.outputs[0],b.inputs['Base Color'])
        if op: o=nt.nodes.new('ShaderNodeTexImage'); o.image=bpy.data.images.load(T+op); o.image.colorspace_settings.name='Non-Color'; nt.links.new(o.outputs[0],b.inputs['Alpha'])
        b.inputs['Roughness'].default_value=.8
    mat(bpy.data.materials['Leavs'],'Leavs_basecolor_.tga.png','Leavs_Opacity.png'); mat(bpy.data.materials['Trank'],'Trank_basecolor.tga.png')
else: bpy.ops.wm.open_mainfile(filepath=glob.glob(S+'src/usertree2/source/*.blend')[0],load_ui=False,use_scripts=False)
sc=bpy.context.scene; sc.frame_set(0); ms=[o for o in sc.objects if o.type=='MESH']; lo=Vector((1e9,)*3); hi=-lo
dg=bpy.context.evaluated_depsgraph_get()
for o in ms:
    e=o.evaluated_get(dg)
    for v in e.data.vertices:
        p=o.matrix_world@v.co; lo=Vector(map(min,lo,p)); hi=Vector(map(max,hi,p))
print('bounds',[round(v,3) for v in lo],[round(v,3) for v in hi]); c=(lo+hi)/2; r=(hi-lo).length
for o in list(sc.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); sun.data.energy=4; sun.rotation_euler=(.8,.3,.5); sc.collection.objects.link(sun); w=bpy.data.worlds.new('w'); w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.45,.6,.8,1); sc.world=w
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=r*.95; cam.data.clip_end=r*9
sc.render.engine='CYCLES'; sc.cycles.samples=10; sc.cycles.device='CPU'; sc.render.resolution_x=sc.render.resolution_y=520; sc.view_settings.view_transform='Standard'
for i,d in enumerate([(0,-1,.12),(1,0,.12),(0,-.2,1)]):
    d=Vector(d).normalized(); cam.location=c+d*r*2; cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=S+f'prev/_ut{k}{i}.png'; bpy.ops.render.render(write_still=True)
