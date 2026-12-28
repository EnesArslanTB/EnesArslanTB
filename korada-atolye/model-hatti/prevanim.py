# prevanim.py out.jpg yaw pitch dist  name:clip:frac ...
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from PIL import Image, ImageDraw
out=sys.argv[1]; yaw,pit,dist=map(float,sys.argv[2:5]); ims=[]; W,H=560,420
for i,a in enumerate(sys.argv[5:]):
    f,c,fr=a.split(':'); lod=0
    if '@' in f: f,lod=f.split('@'); lod=int(lod)
    d=np.load(f'{S}out/char/{f}.npz'); par=list(d['par']); J=d['J']; names=[str(x) for x in d['names']]; hi=names.index('hips')
    if c=='rest': L=np.tile([0,0,0,1.],(len(par),1)); hip=J[hi]
    else: Q=d['q_'+c]/32767.; q=int(float(fr)*(len(Q)-1)); L=Q[q]; hip=d['h_'+c][q]
    G,P=fk(par,J,L,hip,hi); V=skin(d[f'pos{lod}'],d[f'ji{lod}'],d[f'jw{lod}'],J,G,P); T=d[f'idx{lod}'].reshape(-1,3); reset(); me=bpy.data.meshes.new('m'); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); ca=me.color_attributes.new('Col','FLOAT_COLOR','POINT'); cc=d[f'col{lod}'].copy(); fl=cc[:,3].copy(); cc[:,3]=1; ca.data.foreach_set('color',cc.ravel()); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
    m=bpy.data.materials.new('m'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeVertexColor'); t.layer_name='Col'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.85; me.materials.append(m); me.polygons.foreach_set('use_smooth',np.ones(len(T),bool)); me.update()
    y,pt=math.radians(yaw),math.radians(pit); sc=(V.max(0)-V.min(0)).max(); ce=(V.max(0)+V.min(0))/2; c0=np.array([ce[0],-ce[2],ce[1]]); dd=np.array([math.sin(y)*math.cos(pt),-math.cos(y)*math.cos(pt),math.sin(pt)]); cam_look(c0+dd*sc*dist,c0,lens=60); q=f'{S}prev/_a{os.getpid()}_{i}.png'; render(q,W,H,samples=10,sunrot=(.7,.3,.5)); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),f'{a} {len(T)}',fill=(255,255,0)); ims.append(im); os.remove(q)
cols=min(len(ims),4); rows=(len(ims)+cols-1)//cols; sh=Image.new('RGB',(cols*W,rows*H))
for i,im in enumerate(ims): sh.paste(im,((i%cols)*W,(i//cols)*H))
sh.save(out,quality=86)
