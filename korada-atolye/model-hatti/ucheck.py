import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
from PIL import Image
U=S+'src/user/'
reset(); bpy.ops.import_scene.fbx(filepath=sys.argv[1]); arm=bpy.data.objects['Armature']; sc=bpy.context.scene
def ev(o): dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); m=np.array(e.matrix_world); v=np.array([x.co for x in e.data.vertices]); return v@m[:3,:3].T+m[:3,3]
for mode in('REST','POSE'):
    arm.data.pose_position=mode; sc.frame_set(1); bpy.context.view_layer.update()
    for n in('Sphere','Plane.003','Cube.001','5.004'):
        v=ev(bpy.data.objects[n]); print(mode,n,v.min(0).round(3),v.max(0).round(3))
    mw=arm.matrix_world; print(mode,'head',[round(x,3) for x in mw@arm.pose.bones['mixamorig:Head'].head],'Ltoe',[round(x,3) for x in mw@arm.pose.bones['mixamorig:LeftToeBase'].head],'Lhand',[round(x,3) for x in mw@arm.pose.bones['mixamorig:LeftHand'].head],'mods',[(m.type,m.object.name if m.object else None) for m in bpy.data.objects['Plane.003'].modifiers])
print('hair parent',bpy.data.objects['5.004'].parent_type,bpy.data.objects['5.004'].parent_bone,'mods',[m.type for m in bpy.data.objects['5.004'].modifiers])
for n in ('Sphere','Cube.001','Cube.003','Cube.004','Plane.001'): print(n,[g.name for g in bpy.data.objects[n].vertex_groups])
print('fps',sc.render.fps)
arm.data.pose_position='REST'; bpy.context.view_layer.update()
Image.open(U+'2.webp').convert('RGB').save(U+'2.png')
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],out.inputs[0]); k={'set_1':'2','cloth':'9','hair':'3'}[m.name[:5]]; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(U+k+'.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6
v=ev(bpy.data.objects['Plane.003']); hx=v[:,0].max(); sel=v[v[:,0]>hx-.10]; c=sel.mean(0); ims=[]
for dd in ((.5,-.8,.5),(-.2,.5,-.8),(.2,.2,1)):
    dd=np.array(dd)/np.linalg.norm(dd); cam_look(c+dd*.42,c,lens=60); q=f'{S}prev/_uh.png'; render(q,520,460,samples=14,sunrot=(.5,.3,.4)); ims.append(Image.open(q).convert('RGB'))
sh=Image.new('RGB',(1560,460)); [sh.paste(im,(i*520,0)) for i,im in enumerate(ims)]; sh.save(S+'prev/userhand.jpg',quality=88)
