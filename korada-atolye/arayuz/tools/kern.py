import sys; from PIL import Image; import numpy as np
D='/tmp/claude-0/s/501060920150/scratchpad/dom/lab/kern_'
def rows(name,s,y0=2):
    a=np.array(Image.open(D+name+'.png').convert('RGB')).astype(int); K={}
    for n in range(8):
        x=2+n*(s+2); r=a[y0+s//2,x:x+s]
        for c in range(3): K[n*3+c]=r[:,c]
    return K
def show(name,s,y0=2,lo=0,hi=6):
    K=rows(name,s,y0); W=np.array([K[p] for p in range(24)])  # line p, p+24, ... ; dest pixels
    print(name,s,'sum per dest',W.sum(0)[:12])
    for d in range(lo,hi): print('  dest',d,[(p,int(W[p,d])) for p in range(24) if W[p,d]])
if __name__=='__main__':
    for n,s in (('a36_0',36),('a36_1',36),('a36_2',36),('a58_0',58),('a58_1',58),('a58_2',58),('a24_1',24)): show(n,s,2,3,8)
    y=2
    for s in (36,36,36,58,58): show('b',s,y,3,6); y+=s+4
