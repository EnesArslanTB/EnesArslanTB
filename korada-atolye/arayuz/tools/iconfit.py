import json,re,itertools,sys
from PIL import Image; import numpy as np
D='/tmp/claude-0/s/501060920150/scratchpad/dom/'
S=np.array(Image.open(D+'snap/sheet.png').convert('RGBA')).astype(np.int64)
def premul(a): 
    r=a.copy(); al=a[...,3:4]; p=a[...,:3]*al+128; r[...,:3]=(p+(p>>8))>>8; return r
P=premul(S)
def half(a): h,w=a.shape[:2]; a=a[:h//2*2,:w//2*2]; return (a[0::2,0::2]+a[1::2,0::2]+a[0::2,1::2]+a[1::2,1::2])>>2
def bil(a,W,H):
    h,w=a.shape[:2]; xs=(np.arange(W)+.5)*w/W-.5; ys=(np.arange(H)+.5)*h/H-.5
    x0=np.floor(xs).astype(int); y0=np.floor(ys).astype(int); fx=(xs-x0)[None,:,None]; fy=(ys-y0)[:,None,None]; c=lambda v,m:np.clip(v,0,m-1)
    a=a.astype(float); A=a[c(y0,h)][:,c(x0,w)]; B=a[c(y0,h)][:,c(x0+1,w)]; C=a[c(y0+1,h)][:,c(x0,w)]; E=a[c(y0+1,h)][:,c(x0+1,w)]
    return (A*(1-fx)+B*fx)*(1-fy)+(C*(1-fx)+E*fx)*fy
def over(p,bg): return p[...,:3]+bg*(255-p[...,3:4])/255
def score(got,want): return np.abs(got-want).mean(), np.abs(got-want).max()
if __name__=='__main__':
    n,x,y,s,cx,cy=sys.argv[1],*map(int,sys.argv[2:7]); im=np.array(Image.open(D+'ref/'+n+'.png').convert('RGB')).astype(float); want=im[y:y+s,x:x+s]; bg=im[y,x]
    print('bg',bg); res=[]
    for lv in range(0,3):
        for u in range(-2,3):
            for v in range(-2,3):
                X=cx*144+u; Y=cy*144+v
                if X<0 or Y<0: continue
                a=P[Y:Y+144,X:X+144]
                for _ in range(lv): a=half(a)
                g=over(bil(a,s,s) if a.shape[0]!=s else a.astype(float),bg); m,k=score(g,want); res.append((m,k,lv,u,v))
    res.sort(); print(res[:6])
