# the outfits on the new castaway, hidden parts as in the game: giysibak.py <name> <parts,comma> <clip:frame[:yaw[:y[:dist]]]> ...
import sys; sys.argv,A=sys.argv[:1],sys.argv[1:]
sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from wbase import *
from PIL import ImageDraw
HIDE=dict(yoruk_bas=1,yoruk_govde=128,yoruk_ayak=0,krater_bas=3,krater_govde=188,krater_ayak=64,bere=0,maske=0,zirh=128); TEX={0:None,3:'yoruk',4:'canvas',5:'gear',6:'felt',7:'nomad'}
name,parts=A[0],[p for p in A[1].split(',') if p!='-']; ims=[]
def gm(n):
    m=bpy.data.materials.new(n); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(OUT+n+'_a.png'); nt.links.new(t.outputs[0],b.inputs['Base Color']); q=nt.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(OUT+n+'_m.png'); q.image.colorspace_settings.name='Non-Color'; s=nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(q.outputs[0],s.inputs[0]); nt.links.new(s.outputs[0],b.inputs['Roughness']); nt.links.new(s.outputs[1],b.inputs['Metallic']); return m
h=0
for p in parts: h|=HIDE[p]
for i,v in enumerate(A[2:]):
    v=v.split(':'); c,f=v[0],int(v[1]); yaw=float(v[2]) if len(v)>2 else 25; cy=float(v[3]) if len(v)>3 else .93; ds=float(v[4]) if len(v)>4 else 3.0
    reset(); mm=mats(*pose(c,f)); hero_view(lbs(P0,W0,mm),h); M=[simple('x',(1,0,1))]*3+[gm(n) if os.path.exists(OUT+n+'_a.png') else simple('x',(1,0,1)) for n in('yoruk','canvas','gear','felt','nomad')]
    for n in parts:
        e=np.load(OUT+n+'.npz'); P=e['pos0'].astype(float); W=np.zeros((len(P),NB)); [np.add.at(W,(np.arange(len(P)),e['ji0'][:,j]),e['jw0'][:,j]/255.) for j in range(4)]; P=lbs(P,W,mm); F=e['idx0'].reshape(-1,3); o=mesh(n,P,F,e['uv0']); [o.data.materials.append(m) for m in M]; o.data.polygons.foreach_set('material_index',e['lay0'][F[:,0]].astype(np.int32)); o.data.update()
    sheet(f'_g_{name}.jpg',((yaw,cy,ds),),400,560,10); im=Image.open(S+f'prev/_g_{name}.jpg').copy(); ImageDraw.Draw(im).text((6,6),' '.join(v),fill=(20,20,20)); ims.append(im)
w=min(len(ims),5); r=(len(ims)+w-1)//w; o=Image.new('RGB',(400*w,560*r)); [o.paste(im,((i%w)*400,(i//w)*560)) for i,im in enumerate(ims)]; o.save(S+f'yk/g_{name}.jpg',quality=88); os.remove(S+f'prev/_g_{name}.jpg'); print('ok')
