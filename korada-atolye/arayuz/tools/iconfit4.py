import sys,math; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/dom/tools')
from iconfit import *; from iconfit3 import down
def tr(v): return int(v*64)/64  # to 1/64, towards zero
def cell(sheet,s,px,py,cw=144,ch=144):
    H,W=sheet.shape[:2]; cols=W//cw; rows=H//ch; tw=s*cols; th=s*rows; ox=-tr((s-tw)*np.float32(px)/np.float32(100)); oy=-tr((s-th)*np.float32(py)/np.float32(100)); u=ox*cw/s; v=oy*ch/s
    x0,y0,x1,y1=math.floor(u),math.floor(v),math.ceil(u+cw),math.ceil(v+ch); x1=min(x1,W); y1=min(y1,H); a=sheet[y0:y1,x0:x1]; sw,sh=x1-x0,y1-y0; t=(round(sw*s/cw),round(sh*s/ch)); lv=0
    if sw>t[0] and sh>t[1]: lv=int(min(math.log2(sw/t[0]),math.log2(sh/t[1])))
    gw,gh=-(-sw>>lv),-(-sh>>lv); q=math.floor(-math.log2(math.sqrt(gw/sw*gh/sh))+1e-9)
    for _ in range(q): a=down(a)
    if a.shape[:2]!=(gh,gw):
        h,w=a.shape[:2]; X=(np.arange(gw)+.5)*w/gw-.5; Y=(np.arange(gh)+.5)*h/gh-.5; ix=np.floor(X).astype(int); iy=np.floor(Y).astype(int); fx=(X-ix)[None,:,None]; fy=(Y-iy)[:,None,None]; c=lambda q,m:np.clip(q,0,m-1)
        a=np.floor(((a[c(iy,h)][:,c(ix,w)]*(1-fx)+a[c(iy,h)][:,c(ix+1,w)]*fx)*(1-fy)+(a[c(iy+1,h)][:,c(ix,w)]*(1-fx)+a[c(iy+1,h)][:,c(ix+1,w)]*fx)*fy)+.5).astype(np.int64)
    h,w=a.shape[:2]; kx=w/sw; ky=h/sh; X=(u-x0)*kx+(np.arange(s)+.5)*(cw*kx/s)-.5; Y=(v-y0)*ky+(np.arange(s)+.5)*(ch*ky/s)-.5
    ix=np.floor(X).astype(int); iy=np.floor(Y).astype(int); fx=np.floor((X-ix)*16).astype(np.int64)[None,:,None]; fy=np.floor((Y-iy)*16).astype(np.int64)[:,None,None]; c=lambda q,m:np.clip(q,0,m-1)
    A=a[c(iy,h)][:,c(ix,w)]; B=a[c(iy,h)][:,c(ix+1,w)]; C=a[c(iy+1,h)][:,c(ix,w)]; E=a[c(iy+1,h)][:,c(ix+1,w)]; xy=fx*fy
    return (A*(256-16*fy-16*fx+xy)+B*(16*fx-xy)+C*(16*fy-xy)+E*xy)>>8
if __name__=='__main__':
    # the lab page
    j,i=np.mgrid[0:2304,0:1440]; one=np.full_like(i,255); A=np.stack([i%144+50,j%144+50,i//144*20,one],2).astype(np.int64); B=np.stack([np.where((i%144==71)|(i%144==20),255,0),np.where(j%144==71,255,0),0*i,one],2).astype(np.int64)
    a=np.array(Image.open(D+'lab/sheet_0.png').convert('RGB')).astype(int); y=4
    for S_ in (A,B):
        for s in (36,58,68,24):
            x=4; out=[]
            for cx,cy in [(0,0),(1,0),(2,0),(3,0),(4,2),(5,3),(8,7),(9,15)]:
                g=cell(S_,s,round(cx/9*100,3),round(cy/15*100,3))[...,:3]; d=np.abs(g-a[y:y+s,x:x+s]); out.append((round(d.mean(),3),int(d.max()))); x+=s+4
            print(s,out); y+=s+4
    for n,x,y,s,cx,cy in (('1920_craft',1350,274,36,0,0),('1920_craft',1350,317,36,1,0),('1920_craft',1350,360,36,2,0)):
        im=np.array(Image.open(D+'ref/'+n+'.png').convert('RGB')).astype(float); bg=im[y,x]; print(n,score(over(cell(P,s,round(cx/9*100,3),round(cy/15*100,3)).astype(float),bg),im[y:y+s,x:x+s]))
