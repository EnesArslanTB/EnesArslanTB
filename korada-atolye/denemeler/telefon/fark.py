# fark.py <prefix a> <prefix b> : pairs of pictures, how far apart they are
from PIL import Image; import numpy as np, glob, os, sys
D='/tmp/claude-0/s/501060920150/scratchpad/yk/h/'; a,b=sys.argv[1:3]
for f in sorted(glob.glob(D+a+'_*.jpg')):
    g=D+b+os.path.basename(f)[len(a):]
    if not os.path.exists(g): continue
    x=np.asarray(Image.open(f).convert('RGB')).astype(int); y=np.asarray(Image.open(g).convert('RGB')).astype(int); d=abs(x-y); print(os.path.basename(f),x.shape,'ort',round(d.mean(),2),'en cok',d.max(),'>16 %',round((d.max(2)>16).mean()*100,2))
