from PIL import Image
import numpy as np, sys
S='/tmp/claude-0/s/501060920150/scratchpad/yk/h/'
for T in ('pc','tel'):
    for n in sys.argv[1:] or ('hepsi','isiltisiz','sissiz'):
        try: a=Image.open(S+T+'_'+n+'.png').convert('RGB')
        except FileNotFoundError: continue
        x=np.asarray(a).astype(float)@[.3,.59,.11]; h,w=x.shape
        r=x[int(h*.44):int(h*.60),int(w*.485):int(w*.517)]
        print(f'{T:4}{n:10} figur ust yarisi: {np.percentile(r,2):4.0f} {np.percentile(r,10):4.0f} {r.mean():4.0f} {np.percentile(r,98):4.0f}   resim', [int(np.percentile(x,p)) for p in (1,5,25,50,75,95)])
