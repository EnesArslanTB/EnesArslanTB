import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/dom/tools')
from iconfit import *
def samp(a,xs,ys):
    h,w=a.shape[:2]; x0=np.floor(xs).astype(int); y0=np.floor(ys).astype(int); fx=(xs-x0)[None,:,None]; fy=(ys-y0)[:,None,None]; c=lambda v,m:np.clip(v,0,m-1); a=a.astype(float)
    A=a[c(y0,h)][:,c(x0,w)]; B=a[c(y0,h)][:,c(x0+1,w)]; C=a[c(y0+1,h)][:,c(x0,w)]; E=a[c(y0+1,h)][:,c(x0+1,w)]; return (A*(1-fx)+B*fx)*(1-fy)+(C*(1-fx)+E*fx)*fy
n,x,y,s,cx,cy=sys.argv[1],*map(int,sys.argv[2:7]); im=np.array(Image.open(D+'ref/'+n+'.png').convert('RGB')).astype(float); want=im[y:y+s,x:x+s]; bg=im[y,x]; res=[]
L=[P]; L.append(half(P)); L.append(half(L[1]))
for lv in range(3):
    f=2**lv; a=L[lv]
    for du in np.arange(-2,2.01,.25):
        for dv in np.arange(-2,2.01,.25):
            for near in (0,1):
                xs=((np.arange(s)+.5)*144/s+cx*144+du)/f-.5; ys=((np.arange(s)+.5)*144/s+cy*144+dv)/f-.5
                if near: xs=np.floor(xs+.5); ys=np.floor(ys+.5)
                g=over(samp(a,xs,ys),bg); m,k=score(g,want); res.append((round(m,3),round(k,1),'level',lv,'d',du,dv,'nearest' if near else 'linear'))
res.sort(); [print(r) for r in res[:5]]
