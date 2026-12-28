# view.py out.png w h yaw pitch file.glb[:objfilter] ... -> renders each model in its own cell (columns)
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *
from PIL import Image, ImageDraw
out,w,h,yaw,pitch=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),float(sys.argv[4]),float(sys.argv[5]); files=sys.argv[6:]
ims=[]
for i,f in enumerate(files):
    reset(); p,_,flt=f.partition(':'); obs=meshes(import_gltf(p))
    if flt: obs=[o for o in obs if flt in o.name]
    lo=np.full(3,1e9); hi=-lo; nt=0
    dg=bpy.context.evaluated_depsgraph_get()
    for o in obs:
        e=o.evaluated_get(dg); m=np.array(e.matrix_world); v=np.array([x.co for x in e.data.vertices]) if len(e.data.vertices) else np.zeros((1,3)); v=v@m[:3,:3].T+m[:3,3]
        lo=np.minimum(lo,v.min(0)); hi=np.maximum(hi,v.max(0)); nt+=ntris(o)
    c=(lo+hi)/2; r=np.linalg.norm(hi-lo)/2
    y,pt=math.radians(yaw),math.radians(pitch); d=np.array([math.sin(y)*math.cos(pt),-math.cos(y)*math.cos(pt),math.sin(pt)])
    cam_look(c+d*r*3.2,c,lens=50)
    q=f'{S}prev/_v{os.getpid()}_{i}.png'; render(q,w,h,samples=12)
    im=Image.open(q).convert('RGB'); ImageDraw.Draw(im).text((4,4),f"{os.path.basename(p)} {flt} tris {nt} size {np.round(hi-lo,2)}",fill=(255,255,0)); ims.append(im); os.remove(q)
cols=min(len(ims),4); rows=(len(ims)+cols-1)//cols
sh=Image.new('RGB',(cols*w,rows*h))
for i,im in enumerate(ims): sh.paste(im,((i%cols)*w,(i//cols)*h))
sh.save(out)
