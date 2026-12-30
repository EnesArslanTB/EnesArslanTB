# many moments of one movement side by side: python serit.py <name> <eski|yeni> <clip file> <clip> <yaw> f0 f1 ...
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin import *; from anim import fk,skin,nrm as _n
from PIL import Image
name,src,cf,cl,yaw=sys.argv[1:6]; fr=[int(x) for x in sys.argv[6:]]; D=S+('out/char/eski/' if src=='eski' else 'yk/out/'); d=np.load(D+'hero.npz',allow_pickle=True); ci=np.load(cf); k=1; reset()
def mt(l):
    m=bpy.data.materials.new(f'F{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(D+f'hero{l}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.7
    if l==2: nt.links.new(t.outputs[1],b.inputs['Alpha'])
    return m
M=[mt(l) for l in range(3)]; P0_=d[f'pos{k}'].astype(float); T=d[f'idx{k}'].reshape(-1,3).astype(int); uv=d[f'uv{k}']; lay=d[f'lay{k}']; n=len(fr); step=.95; y=math.radians(float(yaw)); R=np.array([[math.cos(y),0,math.sin(y)],[0,1,0],[-math.sin(y),0,math.cos(y)]])
for i,f in enumerate(fr):
    f=f%len(ci['q_'+cl]); L=_n(ci['q_'+cl][f].astype(float)/32767); GQ,GP=fk(list(d['par']),d['J'],L,ci['h_'+cl][f].astype(float)); P=skin(P0_,d[f'ji{k}'],d[f'jw{k}'],d['J'],GQ,GP)@R.T+[(i-(n-1)/2)*step,0,0]; me=bpy.data.meshes.new('h'); me.from_pydata([(a[0],-a[2],a[1]) for a in P],[],T.tolist()); u=me.uv_layers.new(name='uv'); u.data.foreach_set('uv',uv[T.ravel()].astype(np.float32).ravel()); o=bpy.data.objects.new('h',me); bpy.context.scene.collection.objects.link(o); [me.materials.append(m) for m in M]; me.polygons.foreach_set('material_index',lay[T[:,0]].astype(np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(T),bool)); me.update()
W=n*160; H=330; w=n*step; cam_look((0,-30,1.0),(0,0,.93),lens=36*30/w); render(YK+name+'.png',W,H,samples=8,sunrot=(.75,.15,.5),sky=(.7,.74,.8),sun=2.4); Image.open(YK+name+'.png').convert('RGB').save(YK+name+'.jpg',quality=90)
