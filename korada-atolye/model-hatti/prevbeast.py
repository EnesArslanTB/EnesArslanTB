import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from PIL import Image, ImageDraw
NM=sys.argv[3]; TX={'wolf':['wolf0','wolf1','wolf2'],'bear':['bear0'],'deer':['deer0']}[NM]; L0={'wolf':0,'bear':3,'deer':4}[NM]; d=np.load(S+f'out/char/{NM}.npz'); par=list(d['par']); J=d['J']; ims=[]; W,H=560,420
def fkt(L,hip,tb,tv):
    n=len(par); G=np.zeros((n,4)); P=np.zeros((n,3)); T=[J[i]-J[max(par[i],0)] for i in range(n)]; T[1]=hip
    for i,v in zip(tb,tv): T[i]=v
    for b in range(n):
        p=par[b]
        if p<0: G[b]=L[b]; P[b]=J[b]
        else: G[b]=qmul(G[p],L[b]); P[b]=P[p]+qrot(G[p],T[b])
    return G,P
for i,a in enumerate(sys.argv[4:]):
    c,fr=a.split(':'); lod=0
    if '@' in c: c,lod=c.split('@')
    if c=='rest': G,P=fk(par,J,np.tile([0,0,0,1.],(len(par),1)),J[1],1)
    else: Q=d['q_'+c]/32767.; q=int(float(fr)*(len(Q)-1)); G,P=fkt(nrm(Q[q]),d['h_'+c][q],d['tb_'+c],d['tv_'+c][q])
    V=skin(d[f'pos{lod}'],d[f'ji{lod}'],d[f'jw{lod}'],J,G,P); T=d[f'idx{lod}'].reshape(-1,3); reset(); me=bpy.data.meshes.new('m'); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); u=me.uv_layers.new(name='uv'); u.data.foreach_set('uv',d[f'uv{lod}'][T.ravel()].astype(np.float32).ravel()); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o)
    for l in range(len(TX)):
        m=bpy.data.materials.new(f'{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(S+f'out/char/{TX[l]}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.8 if l<2 else .3
        if NM=='wolf' and l==1: nt.links.new(t.outputs[1],b.inputs['Alpha'])
        me.materials.append(m)
    me.polygons.foreach_set('material_index',d[f'lay{lod}'][T[:,0]].astype(np.int32)-L0); me.polygons.foreach_set('use_smooth',np.ones(len(T),bool)); me.update()
    y=math.radians(float(sys.argv[2])); ce=(V.max(0)+V.min(0))/2; c0=np.array([ce[0],-ce[2],ce[1]]); dd=np.array([math.sin(y),-math.cos(y),.12]); cam_look(c0+dd*(2.9 if NM=='wolf' else 6.2 if NM=='deer' else 5.4),c0,lens=50); q=f'{S}prev/_w{os.getpid()}.png'; render(q,W,H,samples=12,sunrot=(.7,.3,.5)); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),f'{a} {len(T)}',fill=(255,255,0)); ims.append(im); os.remove(q)
sh=Image.new('RGB',(W*4,H*((len(ims)+3)//4))); [sh.paste(im,((i%4)*W,(i//4)*H)) for i,im in enumerate(ims)]; sh.save(sys.argv[1],quality=87)
