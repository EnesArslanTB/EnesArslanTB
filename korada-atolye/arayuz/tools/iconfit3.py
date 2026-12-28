import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/dom/tools')
from iconfit import *
def down(a):
    h,w=a.shape[:2]; a=a.astype(np.int64)
    def one(a,n,ax):
        a=np.moveaxis(a,ax,0); m=n//2 if n>1 else 1
        if n==1: r=a; k=0
        elif n%2: r=a[0:2*m:2]+2*a[1:2*m+1:2]+a[2:2*m+2:2]; k=2
        else: r=a[0::2]+a[1::2]; k=1
        return np.moveaxis(r,0,ax),k
    r,k1=one(a,w,1); r,k2=one(r,h,0); return r>>(k1+k2)
if __name__=='__main__':
    n,x,y,s,cx,cy=sys.argv[1],*map(int,sys.argv[2:7]); im=np.array(Image.open(D+'ref/'+n+'.png').convert('RGB')).astype(float); want=im[y:y+s,x:x+s]; bg=im[y,x]; res=[]
    for ax in (0,1):
      for ay in (0,1):
        for bx in (0,1):
          for by in (0,1):
            X=cx*144-ax; Y=cy*144-ay
            if X<0 or Y<0: continue
            a=P[Y:cy*144+144+by,X:cx*144+144+bx]
            for lv in range(1,3):
                a=down(a); g=over(bil(a,s,s) if a.shape[:2]!=(s,s) else a.astype(float),bg); m,k=score(g,want); res.append((round(m,3),round(k,1),'level',lv,'grown left',ax,'top',ay,'right',bx,'bottom',by))
    res.sort(); [print(r) for r in res[:4]]
