import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
from PIL import Image
U=S+'src/user/'; from glob import glob
reset(); bpy.ops.import_scene.fbx(filepath=sys.argv[1])
for i in (2,3,9): Image.open(U+f'{i}.webp').convert('RGBA').save(U+f'{i}.png')
T={'set_1':'2','clothes':'9','hair':'3'}
for m in bpy.data.materials:
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],out.inputs[0]); k=[v for n,v in T.items() if m.name.startswith(n)]; 
    if k: t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(U+k[0]+'.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.7
    if m.name.startswith('hair'): nt.links.new(t.outputs[1],b.inputs['Alpha'])
ims=[]
for yaw,c,d in ((25,.95,3.4),(205,.95,3.4),(20,1.62,.95),(110,1.15,2.0)):
    y=math.radians(yaw); dd=np.array([math.sin(y),math.cos(y),.05]); c0=np.array([0,0,c]); cam_look(c0+dd*d,c0,lens=50); q=f'{S}prev/_u{yaw}.png'; render(q,460,640,samples=14,sunrot=(-.8,.2,.4)); ims.append(Image.open(q).convert('RGB'))
sh=Image.new('RGB',(460*4,640)); [sh.paste(im,(i*460,0)) for i,im in enumerate(ims)]; sh.save(S+'prev/user.jpg',quality=88)
