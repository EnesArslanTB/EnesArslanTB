import sys; from PIL import Image; import numpy as np
f,x,y,w,h=sys.argv[1],*map(int,sys.argv[2:6]); a=np.array(Image.open(f).convert('RGB')).astype(int)[y:y+h,x:x+w]
if len(sys.argv)>6 and sys.argv[6]=='c':
    for r in a: print(' '.join('%02x%02x%02x'%tuple(p) for p in r))
else:
    for r in a: print(' '.join('%3d'%p[1] for p in r))
g=np.abs(a[:,:,0]-a[:,:,1]).max(),np.abs(a[:,:,1]-a[:,:,2]).max(); print('rg/gb max',g)
