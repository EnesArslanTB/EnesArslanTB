# prevchar.py out.png yaw  npz:clip:frac ...
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from PIL import Image, ImageDraw
out=sys.argv[1]; yaw=float(sys.argv[2]); ims=[]; W,H=400,520
for i,a in enumerate(sys.argv[3:]):
    f,c,fr=a.split(':'); lod=0
    if '@' in f: f,lod=f.split('@'); lod=int(lod)
    d=np.load(f'{S}out/char/{f}.npz'); par=list(d['par']); J=d['J']; names=[str(x) for x in d['names']]; k=1
    rt=Retarget(names,par,J,d['T'])
    own=np.load(f'{S}out/char/hero_clips.npz') if f=='hero' else None
    if own is not None and c!='rest': Q=own['q_'+c]/32767.; q=int(float(fr)*(len(Q)-1)); L=Q[q]; hip=own['h_'+c][q]
    elif c=='rest': L=np.tile([0,0,0,1.],(len(par),1)); hip=J[names.index('pelvis')]
    else: tt,LL,HH=rt.run(C+f'human__animations__{c}.glb'); q=int(float(fr)*(len(tt)-1)); L=LL[q]; hip=HH[q]
    G,P=fk(par,J,L,hip,names.index('pelvis')); V=skin(d[f'pos{lod}'],d[f'ji{lod}'],d[f'jw{lod}'],J,G,P); reset(); me=bpy.data.meshes.new('m'); T=d[f'idx{lod}'].reshape(-1,3); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); u=me.uv_layers.new(name='uv'); uv=d[f'uv{lod}'][T.ravel()].copy(); em=uv[:,0]>2; uv[em]=(uv[em]-[2.5,.5])*[1,1]; u.data.foreach_set('uv',uv.ravel().astype(np.float32)); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o); lay=d[f'lay{lod}'][T[:,0]].astype(int); emt=d[f'uv{lod}'][T[:,0]][:,0]>2; lay[emt]=3
    for l in range(4):
        m=bpy.data.materials.new(f'{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; pre='raider' if f.startswith('raider') else f.split('_')[0]
        if l<3 and os.path.exists(S+f'out/char/{pre}{l}_a.png'):
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(S+f'out/char/{pre}{l}_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.75
            if f=='hero' and l==2: nt.links.new(t.outputs[1],b.inputs['Alpha'])
        else: b.inputs['Base Color'].default_value=(.55,.10,.02,1); b.inputs['Roughness'].default_value=.95
        me.materials.append(m)
    me.polygons.foreach_set('material_index',lay.astype(np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update()
    y=math.radians(yaw); c0=(0,0,.95) if c not in('death-a','sleeping') else (0,0,.4); dd=np.array([math.sin(y),-math.cos(y),.12]); cam_look(np.array(c0)+dd*4.4,c0,lens=62); q=f'{S}prev/_c{os.getpid()}_{i}.png'; render(q,W,H,samples=12); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),a,fill=(255,255,0)); ims.append(im); os.remove(q)
cols=min(len(ims),5); rows=(len(ims)+cols-1)//cols; sh=Image.new('RGB',(cols*W,rows*H))
for i,im in enumerate(ims): sh.paste(im,((i%cols)*W,(i//cols)*H))
sh.save(out)
