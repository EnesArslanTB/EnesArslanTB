# paints the cloth and metal pictures of the two sets: canvas, gear, felt cloak, nomad cloth
import numpy as np, os, sys, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as nd
S='/tmp/claude-0/s/501060920150/scratchpad/'; OUT=S+'out/wear/'; TX=S+'src/ph/tex/'; R=np.random.default_rng(11)
def ph(n,k,s,c=False):
    for e in('jpg','png'):
        p=f'{TX}{n}/{k}.{e}'
        if os.path.exists(p): a=np.asarray(Image.open(p).convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)/255; return a if c else a.mean(2)
def noise(h,w,lo,hi,seed=0,ani=(1,1)):  # tileable band noise 0..1
    r=np.random.default_rng(seed); f=np.fft.fft2(r.normal(size=(h,w))); y=np.fft.fftfreq(h)[:,None]*h*ani[1]; x=np.fft.fftfreq(w)[None]*w*ani[0]; k=np.sqrt(x*x+y*y); m=((k>=lo)&(k<=hi))/np.maximum(k,1)**1.1; q=np.real(np.fft.ifft2(f*m)); q=(q-q.mean())/(q.std()+1e-9); return np.clip(.5+q*.22,0,1).astype(np.float32)
def ss(a,b,x): t=np.clip((x-a)/(b-a+1e-9),0,1); return t*t*(3-2*t)
def mixc(a,b,t): return a*(1-t[...,None])+np.asarray(b,np.float32)*t[...,None]
def normal(h,k,wrap=True): 
    m='wrap' if wrap else 'nearest'; gx=nd.sobel(h,1,mode=m)/8; gy=nd.sobel(h,0,mode=m)/8; n=np.dstack([-gx*k,gy*k,np.ones_like(h)]); return n/np.linalg.norm(n,axis=2,keepdims=True)
def save(name,alb,h,rough,metal,ao,nk,s=1024,wrap=True,extra=None):
    n=normal(h,nk,wrap); 
    if extra is not None: n=np.dstack([n[...,0]+extra[...,0],n[...,1]+extra[...,1],n[...,2]]); n/=np.linalg.norm(n,axis=2,keepdims=True)
    a=np.dstack([np.clip(alb,0,1),.5+.5*np.clip(ao,0,1)]); q=np.dstack([n[...,0]*.5+.5,n[...,1]*.5+.5,np.clip(rough,.04,1),1-.5*np.clip(metal,0,1)]); rs=lambda x: np.asarray(Image.fromarray((np.clip(x,0,1)*255+.5).astype(np.uint8),'RGBA').resize((s,s),Image.LANCZOS)); Image.fromarray(rs(a),'RGBA').save(OUT+f'{name}_t_a.png'); Image.fromarray(rs(q),'RGBA').save(OUT+f'{name}_t_n.png')
    v=np.clip(alb,0,1)*(.4+.6*np.clip(ao,0,1))[...,None]; Image.fromarray((v*255).astype(np.uint8)).resize((s,s),Image.LANCZOS).save(OUT+f'{name}_a.png'); Image.fromarray((np.dstack([np.clip(rough,0,1),np.clip(metal,0,1),np.zeros_like(rough)])*255).astype(np.uint8)).resize((s,s),Image.LANCZOS).save(OUT+f'{name}_m.png')
def canvas():
    s=2048; w=ph('rough_linen','Diffuse',s); w=(w-nd.gaussian_filter(w,24,mode='wrap')); w/=w.std(); wn=ph('rough_linen','nor_gl',s,True)[...,:2]*2-1; big=noise(s,s,1,5,3); mid=noise(s,s,5,40,4); fine=noise(s,s,40,300,5); wear=ss(.50,.95,mid*.6+big*.4+w*.03); dirt=ss(.45,1.,noise(s,s,2,18,6)*.7+fine*.3)
    c=np.ones((s,s,3),np.float32)*np.array([.165,.265,.225]); c=mixc(c,[.115,.20,.18],ss(.4,.7,big)*.8); wear=wear*(.35+.65*ss(.3,.7,fine+w*.06)); c=mixc(c,[.29,.37,.31],wear*.34); c=mixc(c,[.15,.15,.11],dirt*.30); c*=(1+w*.045+(fine-.5)*.10)[...,None]; h=w*.05+fine*.25; ao=np.ones((s,s),np.float32); y,x=np.mgrid[0:s,0:s]/s
    for u0 in(0,.5):  # welted seams with a double row of stitches
        d=(x-u0+.5)%1-.5; se=np.exp(-(d/.011)**2); h+=se*2.6; ao*=1-.55*np.exp(-((np.abs(d)-.0175)/.004)**2); c=mixc(c,[.10,.155,.14],np.exp(-((np.abs(d)-.018)/.005)**2)*.6)
        for q in(-.0075,.0075): st=np.exp(-((d-q)/.0018)**2)*ss(.25,.4,np.abs((y*64)%1-.5)*2)*1.; c=mixc(c,[.62,.55,.40],st*.85); h+=st*.9
    r=.62-.16*wear+.18*dirt-(w*.01); save('canvas',c,h,r,np.zeros((s,s)),ao,2.4,extra=wn*.75)
FT='/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'
def gear():
    s=2048; A=np.zeros((s,s,3),np.float32); H=np.zeros((s,s),np.float32); RO=np.full((s,s),.6,np.float32); M=np.zeros((s,s),np.float32); AO=np.ones((s,s),np.float32); nb=noise(s,s,2,12,20); nm=noise(s,s,12,60,21); nf=noise(s,s,60,500,22); sc=noise(s,s,30,400,23,(1,.08))
    def put(r,a,h,ro,m,ao=None):
        x0,y0,x1,y1=[int(round(v*s)) for v in r]; k=np.s_[y0:y1,x0:x1]; f=lambda v: v[:y1-y0,:x1-x0] if isinstance(v,np.ndarray) else v; A[k]=f(a); H[k]=f(h)-np.mean(f(h)); RO[k]=f(ro); M[k]=f(m); 
        if ao is not None: AO[k]=f(ao)
    def sub(n,r,o=0): x0,y0,x1,y1=[int(round(v*s)) for v in r]; return np.roll(n,(o*311,o*173),(0,1))[:y1-y0,:x1-x0]
    def metal(r,base,dark,patina,o,ham=1.,pt=.5,sheen=.30):
        b,m_,f,q=sub(nb,r,o),sub(nm,r,o+1),sub(nf,r,o+2),sub(sc,r,o+3); h,w=b.shape; ce=R.random((int(260*h*w/1024**2)+8,2))*[h,w]; from scipy.spatial import cKDTree; yy,xx=np.mgrid[0:h:2,0:w:2]; d,_=cKDTree(ce).query(np.stack([yy,xx],-1).reshape(-1,2),workers=-1); d=np.asarray(Image.fromarray(d.reshape(yy.shape).astype(np.float32)).resize((w,h),Image.BILINEAR)); dim=np.clip(d/42,0,1)**2
        a=np.ones((h,w,3),np.float32)*np.array(base); a=mixc(a,dark,ss(.40,.90,b*.6+m_*.3+q*.1)*.85); p=ss(.67-.06*pt,.90,b*.35+m_*.40+f*.25)*pt*1.5; p=np.clip(p,0,1); a=mixc(a,patina,p); a*=(1+(f-.5)*.10+(q-.5)*.12)[...,None]; put(r,a,dim*2.4*ham+q*.35-p*.4+f*.25,np.clip(sheen+.22*ss(.4,.8,b)+(q-.5)*.22+p*.42,.12,.95),1-p*.85,1-p*.12)
    CU=(0,0,.5,.5); CU2=(0,.5,.25,.75); BR=(.5,0,.75,.25); ST=(.75,0,1,.25); RUB=(.5,.25,.75,.5); LEA=(.75,.25,1,.5); GL=(.75,.5,.875,.625); DI=(.875,.5,1,.625); PL=(.75,.625,1,.75); HO=(.5,.5,.75,.75); GV=(0,.75,.25,1); BO=(.25,.5,.5,1.); PA=(.5,.75,.75,1.); SR=(.75,.75,1.,.8125)
    metal(CU,(.80,.44,.27),(.42,.205,.125),(.22,.40,.34),1,1.,.55); metal(CU2,(.66,.35,.21),(.33,.16,.10),(.20,.37,.31),5,.7,.5); metal(BR,(.80,.62,.30),(.42,.29,.12),(.27,.33,.20),9,.12,.35,.26); metal(ST,(.46,.47,.47),(.20,.20,.205),(.30,.17,.085),13,.10,.55,.36)
    b,m_,f=sub(nb,RUB,2),sub(nm,RUB,3),sub(nf,RUB,4); a=np.ones(b.shape+(3,),np.float32)*np.array([.052,.050,.048]); a=mixc(a,[.17,.155,.13],ss(.55,.85,m_*.6+f*.4)*.8); y=np.arange(b.shape[0])[:,None]/b.shape[0]; put(RUB,a,f*.5+np.where((y*24)%1>.5,1.2,0)*np.ones_like(b)*(y<.5),.72+.1*m_,0)
    lz=lambda r,col,o,st=True,g=1.: leather(r,col,o,st,g)
    def leather(r,col,o,st=True,g=1.):
        x0,y0,x1,y1=[int(round(v*s)) for v in r]; h,w=y1-y0,x1-x0; L=ph('brown_leather','Diffuse',1024); L=np.tile(L,(3,3))[o*37:o*37+h,o*61:o*61+w]; L=L/L.mean(); b,m_,f=sub(nb,r,o),sub(nm,r,o+1),sub(nf,r,o+2); a=np.ones((h,w,3),np.float32)*np.array(col); a*=(L**1.3)[...,None]; a=mixc(a,np.array(col)*1.9+.05,ss(.60,.86,m_*.55+f*.45)*.5); a=mixc(a,np.array(col)*.38,ss(.5,.8,b)*.55); hh=(L-1)*5*g+f*.5; yy,xx=np.mgrid[0:h,0:w]; ao=np.ones((h,w),np.float32)
        if st:
            e=np.minimum(np.minimum(yy,h-1-yy),np.minimum(xx,w-1-xx)); q=np.exp(-((e-22)/3.2)**2)*(((yy+xx)//11)%3>0); a=mixc(a,[.60,.50,.34],q*.8); hh+=q*1.2-np.exp(-((e-22)/6.)**2)*1.; a=mixc(a,np.array(col)*.4,np.exp(-e/7.)*.6)
        put(r,a,hh,np.clip(.58-.12*(L-1)*3+.12*ss(.5,.8,b),.3,.9),0,ao)
    leather(LEA,(.27,.155,.085),1); leather(SR,(.215,.125,.07),5,False)
    # glass: dark, with a faint bowl of light
    g=256; yy,xx=np.mgrid[0:g,0:g]/g*2-1; rr=np.hypot(xx,yy); a=np.ones((g,g,3),np.float32)*np.array([.030,.052,.050]); a=mixc(a,[.10,.17,.155],ss(.2,1.,rr)*.8); a=mixc(a,[.20,.26,.22],np.exp(-(((xx+.35)/.35)**2+((yy+.42)/.16)**2))*.45); a=mixc(a,[.15,.13,.10],ss(.80,1.02,rr)*.8); put(GL,a,np.zeros((g,g),np.float32),.10+.35*ss(.75,1.,rr)+.10*sub(nm,GL,3),0)
    # dial
    k=1024; im=Image.new('RGB',(k,k),(226,214,184)); dr=ImageDraw.Draw(im); c=k/2; F=lambda z: ImageFont.truetype(FT,z) if os.path.exists(FT) else ImageFont.load_default(z)
    dr.ellipse((14,14,k-14,k-14),outline=(60,46,30),width=16)
    for i in range(51):
        t=math.radians(135+270*i/50); L=80 if i%10==0 else 52 if i%5==0 else 30; p=lambda q: (c+math.cos(t)*q,c+math.sin(t)*q); dr.line([p(430),p(430-L)],fill=(38,30,24),width=12 if i%10==0 else 6)
        if i%10==0: x,y=p(296); z=str(i//10*2); f_=F(96); bb=dr.textbbox((0,0),z,font=f_); dr.text((x-(bb[0]+bb[2])/2,y-(bb[1]+bb[3])/2),z,font=f_,fill=(38,30,24))
    dr.arc((60,60,k-60,k-60),352,405,fill=(176,44,26),width=34); t=math.radians(285); dr.line([(c-math.cos(t)*90,c-math.sin(t)*90),(c+math.cos(t)*360,c+math.sin(t)*360)],fill=(150,34,20),width=20); dr.ellipse((c-44,c-44,c+44,c+44),fill=(50,40,32)); f_=F(58); z='HAVA'; bb=dr.textbbox((0,0),z,font=f_); dr.text((c-(bb[0]+bb[2])/2,c+170),z,font=f_,fill=(60,48,36)); a=np.asarray(im.resize((g,g),Image.LANCZOS)).astype(np.float32)/255; a=(a**2.2)**(1/2.2)*(1-.25*sub(nm,DI,7)[...,None]); put(DI,a,np.zeros((g,g),np.float32),.22,0)
    # plate
    w,h=512,256; im=Image.new('L',(w*2,h*2),0); dr=ImageDraw.Draw(im); dr.rounded_rectangle((26,26,w*2-26,h*2-26),24,outline=255,width=8)
    for z,y,f_ in(('KORADA SEFERİ',96,F(104)),('SOLUMA AYGITI No 7',232,F(78)),('32 dk',340,F(88))): bb=dr.textbbox((0,0),z,font=f_); dr.text((w-(bb[0]+bb[2])/2,y),z,font=f_,fill=255)
    t=np.asarray(im.resize((w,h),Image.LANCZOS)).astype(np.float32)/255; a=np.ones((h,w,3),np.float32)*np.array([.70,.54,.27]); a*=(1+(sub(sc,PL,2)-.5)*.3)[...,None]; a=mixc(a,[.09,.065,.04],t*.92); put(PL,a,-t*2.2,np.clip(.34+.3*t,0,1),1-t*.6)
    # hose: ribs come from the shape, here the woven cover
    w=int(.25*s); yy,xx=np.mgrid[0:w,0:w]; wv=np.sin((xx+yy)*2*np.pi/16)*np.sin((xx-yy)*2*np.pi/16); a=np.ones((w,w,3),np.float32)*np.array([.085,.080,.072]); a*=(1+wv*.22)[...,None]; a=mixc(a,[.24,.21,.16],ss(.55,.8,sub(nm,HO,6)*.6+sub(nf,HO,1)*.4)*.55); rib=np.abs(((yy/w*36)%1)-.5)*2; a*=(.55+.45*rib)[...,None]; put(HO,a,wv*.5+rib*3,.66,0,.45+.55*rib)
    leather(GV,(.115,.085,.062),7,False,.9); leather(BO,(.135,.088,.056),9,False,1.)
    # welt lines on the boot shaft and lacing at the front
    x0,y0,x1,y1=[int(v*s) for v in BO]; yy,xx=np.mgrid[y0:y1,x0:x1]; u=(xx-x0)/(x1-x0); v=(yy-y0)/(y1-y0)
    for uu in(.03,.97,.30,.70): q=np.exp(-((u-uu)/.010)**2); A[y0:y1,x0:x1]=mixc(A[y0:y1,x0:x1],[.05,.035,.022],q*.8); H[y0:y1,x0:x1]+=q*2.5
    for k_ in range(13): 
        vv=.10+k_*.045; q=np.exp(-(((v-vv-.02*np.abs(u-.5)*6)/.0065)**2))*(np.abs(u-.5)<.10); A[y0:y1,x0:x1]=mixc(A[y0:y1,x0:x1],[.50,.40,.26],q*.9); H[y0:y1,x0:x1]+=q*3.5; q=np.exp(-(((v-vv-.012)/.007)**2+((np.abs(u-.5)-.115)/.012)**2)); A[y0:y1,x0:x1]=mixc(A[y0:y1,x0:x1],[.62,.46,.22],np.clip(q*1.6,0,1)); M[y0:y1,x0:x1]=np.maximum(M[y0:y1,x0:x1],np.clip(q*1.6,0,1)); H[y0:y1,x0:x1]+=q*2
    # chipped vermilion paint over steel
    b,m_,f,q=sub(nb,PA,4),sub(nm,PA,5),sub(nf,PA,6),sub(sc,PA,7); ch=ss(.63,.665,b*.25+m_*.45+f*.30); yy=np.arange(b.shape[0])[:,None]/b.shape[0]*np.ones_like(b); yy2=yy; a=np.ones(b.shape+(3,),np.float32)*np.array([.56,.185,.085]); a=mixc(a,[.40,.13,.07],ss(.4,.75,b)*.7); a=mixc(a,[.82,.74,.56],((yy2>.60)&(yy2<.665)).astype(np.float32)*.92); a*=(1+(q-.5)*.16)[...,None]; rim=np.clip(nd.gaussian_filter(ch,3)*2.2,0,1)*(1-ch); a=mixc(a,[.21,.10,.06],rim*.8); a=mixc(a,[.33,.315,.30],ch); a=mixc(a,[.12,.09,.065],ss(.55,.85,m_)*.35); put(PA,a,-ch*1.6+f*.15,.46+.16*b+.1*rim,ch*.9,1-.25*rim)
    save('gear',A,H,RO,M,AO,1.5,wrap=False)
def grid_motif(px,rows,pal,cell):  # draws a motif given as text rows; mirrored left-right
    h=len(rows); w=len(rows[0]); a=np.zeros((h,2*w-1),int)
    for y,r in enumerate(rows):
        for x,c in enumerate(r): a[y,x]=a[y,2*w-2-x]=pal[c]
    return np.kron(a,np.ones((cell,cell),int))
# own motifs, drawn from the island: basalt hexagon with an ember, horned ridge, wave steps
EMBER=['.......#','......##','.....##o','....##oo','...##oo*','..##oo**','.##oo**w','##oo**ww','.##oo**w','..##oo**','...##oo*','....##oo','.....##o','......##','.......#']
STEP=['t.......','tt......','ttt.....','tttt....','ttt..o..','tt..ooo.','t..ooooo','..ooooow']
HORN=['............####','.........######.','........###....#','.......###...###','.......###..####','........###...##','.........####..#','....###....#####','...#####.....###','..###..###....##','..##.....##..###','..##..##..#.####','..###.###...##.#','...####....###.#','..........###..#','.........####.##','..##....####.###','.####..####.####','######.###.#####','.####...#..#####','..##......######','.........#######','........######.#','.......#####...#','........######.#','.........#######','..........######','............####']
CK={'.':0,'#':1,'o':2,'*':3,'w':4,'t':5}
COLS=np.array([[0,0,0],[.085,.060,.050],[.52,.115,.065],[.74,.43,.12],[.80,.73,.58],[.10,.27,.27]],np.float32)
def band(w,h,ground,seed):  # kilim band w x h px, motif repeats a whole number of times
    c=max(2,int(h/22)); m=grid_motif(0,EMBER,CK,c); st=grid_motif(0,STEP,CK,c); mh,mw=m.shape; period=mw+st.shape[1]+4*c; n=max(1,int(round(w/period))); im=np.zeros((h,n*period),int); y=(h-mh)//2
    for i in range(n):
        x=i*period; im[y:y+mh,x+2*c:x+2*c+mw]=m; q=x+mw+4*c; hh=st.shape[0]; im[y:y+hh,q:q+st.shape[1]]=st; im[y+mh-hh:y+mh,q:q+st.shape[1]]=np.where(st[::-1]>0,st[::-1],im[y+mh-hh:y+mh,q:q+st.shape[1]])
    im=np.asarray(Image.fromarray(im.astype(np.uint8)).resize((w,h),Image.NEAREST)); g=np.ones((h,w,3),np.float32)*np.array(ground,np.float32); g=np.where((im>0)[...,None],COLS[im],g)
    for yy,cc in((0,1),(2,4),(3,2),(5,1)):
        t=max(2,int(h*.018)); a=int(h*.018*yy*1.0); g[a:a+t]=COLS[cc]; g[h-a-t:h-a]=COLS[cc]
    return g
def felt():  # x: around the body, front edges at 0 and 1; y: neck to hem
    s=2048; f=ph('caban','Diffuse',1024); f=np.tile(f/f.mean(),(2,2)); fn=np.tile(ph('caban','nor_gl',1024,True)[...,:2]*2-1,(2,2,1)); y,x=np.mgrid[0:s,0:s]/s; b,m,n=noise(s,s,2,10,40),noise(s,s,10,70,41),noise(s,s,70,600,42); fib=noise(s,s,60,500,43,(.18,1)); c=np.ones((s,s,3),np.float32)*np.array([.56,.49,.375]); c=mixc(c,[.38,.315,.235],ss(.45,.75,b*.55+m*.45)*.7); c=mixc(c,[.68,.62,.50],ss(.55,.8,m*.5+fib*.5)*.4); c*=(.55+.45*f)[...,None]; h=(f-1)*2.2+fib*.8+n*.4; k=np.zeros((s,s),np.float32); ao=np.ones((s,s),np.float32)
    def lay(x0,y0,g,raise_=3.):
        nonlocal c,h,k; H_,W_=g.shape[:2]; t=np.ones((H_,W_),np.float32); c[y0:y0+H_,x0:x0+W_]=g*(.62+.38*f[:H_,:W_])[...,None]*(1+.18*(fib[:H_,:W_]-.5))[...,None]; k[y0:y0+H_,x0:x0+W_]=t
    hb=int(s*.155); lay(0,int(s*.835),band(s,hb,(.30,.085,.055),1)); eb=int(s*.052)
    for x0 in(0,s-eb): g=np.rot90(band(int(s*.835),eb*2,(.30,.085,.055),2))[:, :eb] if x0==0 else np.rot90(band(int(s*.835),eb*2,(.30,.085,.055),2))[:,-eb:]; lay(x0,0,g[:int(s*.835)])
    lay(0,0,band(s,int(s*.05),(.085,.060,.050),3))
    # the horned ridge on the back, sewn-on dark felt
    mt=grid_motif(0,HORN,CK,1).astype(np.float32); hh=int(s*.50); ww=int(hh*mt.shape[1]/mt.shape[0]*.40/1.0); q=np.asarray(Image.fromarray((mt*255).astype(np.uint8)).resize((ww,hh),Image.NEAREST)).astype(np.float32)/255; q=nd.gaussian_filter(q,13); q=ss(.44,.56,q); x0=(s-ww)//2; y0=int(s*.235); z=np.zeros((s,s),np.float32); z[y0:y0+hh,x0:x0+ww]=q; e=np.clip(nd.gaussian_filter(z,5)-z*.0,0,1); edge=np.exp(-((nd.gaussian_filter(z,4)-.80)/.07)**2)*(z>.5); c=mixc(c,np.array([.20,.075,.05]),z*.93); st=edge*(((x*s+y*s)//9)%2>0); c=mixc(c,[.74,.62,.42],st*.8); h+=z*4.5+st*1.
    di=ss(.62,.98,y)*ss(.40,.75,b*.5+m*.5); c=mixc(c,[.17,.135,.095],di*.55); ao*=1-.25*ss(.93,1.,y)*0; weave=np.sin(x*s*np.pi/3)*np.sin(y*s*np.pi/3); h=np.where(k>0,h*.6+weave*.9,h); c*=(1+k*weave*.07)[...,None]; save('felt',c,h,.93-.05*m,np.zeros((s,s)),ao,2.2,wrap=False,extra=fn*(.55*(1-k))[...,None])
# nomad atlas: scarf (0,0,.5,.5), wraps (.5,0,1,.25), bag (0,.5,.375,.875), strap (.5,.25,1,.3125), leather (.5,.3125,.75,.5), brass (.75,.3125,1,.5), lens (.375,.5,.5,.625), tassel (.375,.625,.5,.875), fleece (.5,.5,1,1), dark cloth (0,.875,.5,1)
def nomad():
    s=2048; A=np.zeros((s,s,3),np.float32); H=np.zeros((s,s),np.float32); RO=np.full((s,s),.9,np.float32); M=np.zeros((s,s),np.float32); AO=np.ones((s,s),np.float32); nb,nm,nf=noise(s,s,2,12,60),noise(s,s,12,60,61),noise(s,s,60,500,62); li=ph('rough_linen','Diffuse',1024); li=np.tile(li/li.mean(),(2,2)); fl=ph('knitted_fleece','Diffuse',1024); fl=np.tile(fl/fl.mean(),(2,2)); wo=ph('caban','Diffuse',1024); wo=np.tile(wo/wo.mean(),(2,2))
    def put(r,a,h,ro,m=0,ao=1): x0,y0,x1,y1=[int(round(v*s)) for v in r]; k=np.s_[y0:y1,x0:x1]; A[k]=a; H[k]=h-np.mean(h); RO[k]=ro; M[k]=m; AO[k]=ao
    def sz(r): x0,y0,x1,y1=[int(round(v*s)) for v in r]; return y1-y0,x1-x0
    r=(0,0,.5,.5); h,w=sz(r); y,x=np.mgrid[0:h,0:w]; a=np.ones((h,w,3),np.float32)*np.array([.60,.52,.40]); p=64; cx=((x+0)%p)/p; cy=((y+0)%p)/p; ck=((np.abs(cx-.5)+np.abs(cy-.5))<.26)|((cx<.10)|(cy<.10)); a=mixc(a,[.235,.055,.045],ck.astype(np.float32)*.9); a=mixc(a,[.10,.06,.05],(((np.abs(cx-.5)+np.abs(cy-.5))<.09)).astype(np.float32)); ed=np.minimum(y,h-1-y)/h; a=mixc(a,[.20,.05,.045],((ed>.04)&(ed<.075)|(ed>.095)&(ed<.105)).astype(np.float32)); wv=np.sin(x*np.pi/3)*np.sin(y*np.pi/3); a*=(li[:h,:w]**.8*(1+.10*wv))[...,None]; a=mixc(a,[.25,.20,.15],ss(.5,.8,nb[:h,:w]*.5+nm[:h,:w]*.5)*.35); put(r,a,wv*1.2+(li[:h,:w]-1)*3,.92)
    r=(.5,0,1,.25); h,w=sz(r); y,x=np.mgrid[0:h,0:w]; tw=((x+np.where((x//32)%2==0,y,-y))%14)/14; a=np.ones((h,w,3),np.float32)*np.array([.36,.315,.25]); a=mixc(a,[.225,.19,.15],(tw<.5).astype(np.float32)*.75); v=y/h; a=mixc(a,[.40,.10,.06],((np.abs(v-.12)<.028)|(np.abs(v-.88)<.028)).astype(np.float32)*.9); a=mixc(a,[.66,.58,.43],((np.abs(v-.185)<.012)|(np.abs(v-.815)<.012)).astype(np.float32)*.9); a*=(wo[:h,:w]**.7)[...,None]; a=mixc(a,[.16,.13,.10],ss(.48,.8,nb[:h,:w]*.5+nm[:h,:w]*.5)*.5); e=np.minimum(v,1-v); put(r,a,(tw<.5)*1.2+(wo[:h,:w]-1)*2-np.exp(-e/.012)*4,.93,0,.35+.65*ss(0,.10,e))
    r=(0,.5,.375,.875); h,w=sz(r); g=np.zeros((h,w,3),np.float32); y0=0
    for i,(q,gr) in enumerate(((.20,(.085,.060,.050)),(.05,(.74,.43,.12)),(.50,(.36,.085,.055)),(.05,(.74,.43,.12)),(.20,(.10,.24,.24)))): z=int(round(h*q)); z=h-y0 if i==4 else z; g[y0:y0+z]=band(w,z,gr,i) if z>60 else np.array(gr); y0+=z
    y,x=np.mgrid[0:h,0:w]; wv=np.sin(y*np.pi/2.5)*(.6+.4*np.sin(x*np.pi/4)); g*=(1+.13*wv)[...,None]*(wo[:h,:w]**.6)[...,None]; g=mixc(g,[.16,.13,.10],ss(.5,.85,nb[:h,:w]*.5+nm[:h,:w]*.5)*.35); put(r,g,wv*1.8,.93)
    r=(.5,.25,1,.3125); h,w=sz(r); g=band(w,h,(.085,.060,.050),5); y,x=np.mgrid[0:h,0:w]; wv=np.sin(x*np.pi/2.5); put(r,g*(1+.12*wv)[...,None],wv*1.5,.92)
    r=(.5,.3125,.75,.5); h,w=sz(r); L=ph('brown_leather','Diffuse',1024)[:h,:w]; L=L/L.mean(); a=np.ones((h,w,3),np.float32)*np.array([.20,.115,.065])*(L**1.3)[...,None]; a=mixc(a,[.42,.28,.17],ss(.6,.86,nm[:h,:w])*.5); put(r,a,(L-1)*5,.55)
    r=(.75,.3125,1,.5); h,w=sz(r); a=np.ones((h,w,3),np.float32)*np.array([.80,.62,.30]); a=mixc(a,[.42,.29,.12],ss(.42,.74,nb[:h,:w]*.5+nm[:h,:w]*.5)*.8); put(r,a,nf[:h,:w]*.4,.28+.25*nm[:h,:w],1)
    r=(.375,.5,.5,.625); h,w=sz(r); y,x=np.mgrid[0:h,0:w]/h*2-1; rr=np.hypot(x,y); a=np.ones((h,w,3),np.float32)*np.array([.10,.075,.045]); a=mixc(a,[.36,.24,.10],ss(.3,1.05,rr)*.7); a=mixc(a,[.50,.46,.36],np.exp(-(((x+.35)/.4)**2+((y+.45)/.15)**2))*.6); put(r,a,np.zeros((h,w)),.10)
    r=(.375,.625,.5,.875); h,w=sz(r); y,x=np.mgrid[0:h,0:w]; st=np.sin(x*np.pi/5+np.sin(y/40.)*1.5); a=np.ones((h,w,3),np.float32)*np.array([.46,.10,.06]); a=mixc(a,[.78,.70,.54],(((y/h)>.55)&((y/h)<.62)).astype(np.float32)); a*=(1+.28*st)[...,None]; put(r,a,st*3,.95,0,.75+.25*st)
    r=(.5,.5,1,1); h,w=sz(r); q=fl[:h,:w]; a=np.ones((h,w,3),np.float32)*np.array([.62,.55,.43])*(q**1.2)[...,None]; a=mixc(a,[.34,.28,.21],ss(.5,.8,nb[:h,:w]*.5+nm[:h,:w]*.5)*.5); put(r,a,(q-1)*9,.95,0,np.clip(.55+.6*(q-.7),.3,1))
    r=(0,.875,.5,1); h,w=sz(r); y,x=np.mgrid[0:h,0:w]; wv=np.sin(x*np.pi/3)*np.sin(y*np.pi/3); a=np.ones((h,w,3),np.float32)*np.array([.19,.15,.115])*(li[:h,:w]**.9)[...,None]; put(r,a,wv*1.2,.92)
    save('nomad',A,H,RO,M,AO,1.4,wrap=False)
if __name__=='__main__':
    for a in sys.argv[1:]: globals()[a]()
