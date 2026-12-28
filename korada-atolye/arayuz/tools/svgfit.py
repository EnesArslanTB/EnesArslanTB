import json; from PIL import Image; import numpy as np, math
D='/tmp/claude-0/s/501060920150/scratchpad/dom/lab/'; im=np.array(Image.open(D+'svgfit_0.png').convert('L')).astype(float)/255; o=json.load(open(D+'svgfit_.json'))[0]
for x,y,w,h,mx,my,mw,mh,vw,vh,st in o:
    cx=int(mx+mw/2); cy=int(my+mh/2); row=im[cy,int(mx)-6:int(mx+mw)+7]; col=im[int(my)-6:int(my+mh)+7,cx]
    def ed(a,base): n=len(a); m=n//2; return base+m-a[:m].sum(), base+m+a[m:].sum()
    l,r=ed(row,int(mx)-6); t,b=ed(col,int(my)-6); R=lambda v: math.floor(v+.5)
    s=min(w/vw,h/vh); ox=(w-vw*s)/2; oy=(h-vh*s)/2; X0,Y0,X1,Y1=R(x),R(y),R(x+w),R(y+h); kx=(X1-X0)/w; ky=(Y1-Y0)/h
    snap=lambda u,o_,k,b: b+(u*s+o_)*k
    A=[snap(vw*.25,ox,kx,X0),snap(vw*.75,ox,kx,X0),snap(vh*.25,oy,ky,Y0),snap(vh*.75,oy,ky,Y0)]; B=[snap(vw*.25,ox,1,X0),snap(vw*.75,ox,1,X0),snap(vh*.25,oy,1,Y0),snap(vh*.75,oy,1,Y0)]
    f=lambda v:' '.join('%8.3f'%q for q in v); print('box %.3f %.3f %.3f %.3f %s'%(x,y,w,h,st[:12])); print('   seen    ',f([l,r,t,b])); print('   squeezed',f(A)); print('   plain   ',f(B)); print('   exact   ',f([mx,mx+mw,my,my+mh]))
