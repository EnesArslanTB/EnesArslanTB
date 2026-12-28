# contact sheet of the baked maps: colour, rough, metal, normal
import numpy as np, sys
from PIL import Image
O='/tmp/claude-0/s/501060920150/scratchpad/out/cars/'; N=sys.argv[1:]; W=460
o=Image.new('RGB',(W*4,W*len(N)))
for r,n in enumerate(N):
    m=np.load(O+n+'_maps.npz'); 
    if r==0: print({k:(m[k].shape,str(m[k].dtype),float(np.nanmin(m[k])),float(np.nanmax(m[k]))) for k in m.files})
    for c,k in enumerate(('col','ro','me','nm')):
        a=m[k]; a=np.clip(a,0,1) if a.dtype!=np.uint8 else a/255.
        if a.ndim==2: a=np.repeat(a[...,None],3,2)
        o.paste(Image.fromarray((a[...,:3]*255).astype(np.uint8)).resize((W,W),Image.LANCZOS),(c*W,r*W))
o.save('/tmp/claude-0/s/501060920150/scratchpad/prev/carmaps.jpg',quality=88)
