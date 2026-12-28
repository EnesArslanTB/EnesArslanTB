# folk_prev.py out.png k:clip:frac:yaw:mode[:lod] ...   mode b body, f face, u upper body, h hands
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from PIL import Image, ImageDraw
out=sys.argv[1]; ims=[]; TX=not '-flat' in sys.argv; specs=[a for a in sys.argv[2:] if a[0]!='-']; W,H=460,620
C1=[(.55,.42,.34,1),(.42,.47,.52,1),(.62,.22,.12,1),(.2,.2,.2,1)]
for i,a in enumerate(specs):
    k,c,fr,yaw,mode,*lo=a.split(':'); lod=int(lo[0]) if lo else 0; d=np.load(f'{S}out/char/gezgin_{k}.npz'); par=list(d['par']); J=d['J']; names=[str(x) for x in d['names']]; rt=Retarget(names,par,J,d['T'])
    if c=='rest': L=np.tile([0,0,0,1.],(len(par),1)); hip=J[names.index('pelvis')]
    else: tt,LL,HH=rt.run(C+f'human__animations__{c}.glb'); q=int(float(fr)*(len(tt)-1)); L=LL[q]; hip=HH[q]
    G,P=fk(par,J,L,hip,names.index('pelvis')); V=skin(d[f'pos{lod}'],d[f'ji{lod}'],d[f'jw{lod}'],J,G,P); reset(); me=bpy.data.meshes.new('m'); T=d[f'idx{lod}'].reshape(-1,3); me.from_pydata([(p[0],-p[2],p[1]) for p in V],[],T.tolist()); u=me.uv_layers.new(name='uv'); u.data.foreach_set('uv',d[f'uv{lod}'][T.ravel()].ravel().astype(np.float32)); at=me.color_attributes.new('ao','FLOAT_COLOR','POINT'); oc=1-d[f'col{lod}'][:,0]/255.; at.data.foreach_set('color',np.c_[oc,oc,oc,np.ones(len(oc))].astype(np.float32).ravel()); o=bpy.data.objects.new('m',me); bpy.context.scene.collection.objects.link(o); lay=d[f'lay{lod}'][T[:,0]].astype(int)
    for l in range(4):
        m=bpy.data.materials.new(f'{l}'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; f=S+f'out/char/g{l}_a.png'; b.inputs['Roughness'].default_value=.7
        if TX and os.path.exists(f):
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(f); t.image.alpha_mode='CHANNEL_PACKED'; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=.8; ca=nt.nodes.new('ShaderNodeVertexColor'); ca.layer_name='ao'; nt.links.new(t.outputs[0],mx.inputs[6]); nt.links.new(ca.outputs[0],mx.inputs[7]); nt.links.new(mx.outputs[2],b.inputs['Base Color'])
            if l==2: nt.links.new(t.outputs[1],b.inputs['Alpha'])
        else: b.inputs['Base Color'].default_value=C1[l]
        me.materials.append(m)
    me.polygons.foreach_set('material_index',lay.astype(np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); 
    try: me.normals_split_custom_set_from_vertices([(n[0],-n[2],n[1]) for n in d[f'nrm{lod}']]) if c=='rest' else None
    except Exception as e: print(e)
    me.update(); y=math.radians(float(yaw)); hd=P[names.index('head')]; hm=P[names.index('hand_l')]; q0=dict(b=((hip[0],-hip[2],max(.55,hip[1]-.02)),4.6,58),f=((hd[0],-hd[2]-.03,hd[1]+.065),1.25,70),u=((hd[0],-hd[2],hd[1]-.22),2.3,62),h=((hm[0],-hm[2],hm[1]-.05),1.1,70))[mode]; dd=np.array([math.sin(y),-math.cos(y),.10]); cam_look(np.array(q0[0])+dd*q0[1],q0[0],lens=q0[2]); q=f'{S}prev/_fk{os.getpid()}_{i}.png'; render(q,W,H,samples=10); im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),a,fill=(255,255,0)); ims.append(im); os.remove(q)
cols=min(len(ims),4); rows=(len(ims)+cols-1)//cols; sh=Image.new('RGB',(cols*W,rows*H))
for i,im in enumerate(ims): sh.paste(im,((i%cols)*W,(i//cols)*H))
sh.save(out,quality=88)
