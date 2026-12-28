# Final texture sheets. Colour sheets stay WebP colour pictures (coverage in alpha). Normal maps are stored as grey planes,
# because the colour planes of WebP have half the resolution: [ normal x | normal y ] above [ roughness/2 | metal or height/2 | empty ].
# run: python small.py group...   groups: t h p c w f hero g b v      writes to new/tex and prints sizes and errors
import sys,os,io,json,numpy as np
S='/tmp/claude-0/s/501060920150/scratchpad/'; sys.path.insert(0,S+'pipe'); import pack
from PIL import Image
G='/home/user/EnesArslanTB/korada/tex/'; OUT=S+'new/tex/'; O=S+'out/'; L0=json.load(open(S+'new/layers0.json')); USED=json.load(open(S+'new/layers.json'))
ps=lambda x,y: 10*np.log10(255**2/max(1e-9,((x.astype(float)-y.astype(float))**2).mean()))
im=lambda p,m='RGBA': np.asarray(Image.open(p).convert(m)).astype(np.float32)/255
u8=lambda a: (np.clip(a,0,1)*255+.5).astype(np.uint8)
def cur(n,m='RGBA'): return im(G+n+'.webp',m)
TOT=[0,0]
def save(name,A,N,qa,qn,alpha=0,old=None):   # A: h,w,3|4  N: h,w,4 (nx, ny, rough, extra) both 0..1
    a=u8(A); Image.fromarray(a).save(OUT+name[0]+'.webp',quality=qa,method=6,**({'alpha_quality':alpha,'exact':True} if a.shape[2]==4 else {}))
    n=u8(N); h,w=n.shape[:2]; g=np.full((h+h//2,2*w),128,np.uint8); g[:h,:w]=n[...,0]; g[:h,w:]=n[...,1]; hf=lambda c: np.asarray(Image.fromarray(c).resize((w//2,h//2),Image.BOX)); g[h:,:w//2]=hf(n[...,2]); g[h:,w//2:w]=hf(n[...,3])
    Image.fromarray(np.repeat(g[...,None],3,2)).save(OUT+name[1]+'.webp',quality=qn,method=6)
    d=np.asarray(Image.open(OUT+name[0]+'.webp').convert('RGBA')); r=np.asarray(Image.open(OUT+name[1]+'.webp').convert('RGB'))[...,1]; s=[os.path.getsize(OUT+x+'.webp') for x in name]; o=[os.path.getsize(G+x+'.webp') if os.path.exists(G+x+'.webp') else 0 for x in (old or name)]; TOT[0]+=sum(s); TOT[1]+=sum(o)
    m=a[...,3]>40 if a.shape[2]==4 else np.ones(a.shape[:2],bool); print(f'{name[0]:10s} {o[0]//1024:5d} -> {s[0]//1024:5d} KB  colour {ps(a[...,:3][m],d[...,:3][m]):.1f} dB',f'| {name[1]:10s} {o[1]//1024:5d} -> {s[1]//1024:5d} KB  xy {ps(np.dstack([n[...,0],n[...,1]]),np.dstack([r[:h,:w],r[:h,w:]])):.1f} dB',flush=True)
def sheet(name,tiles,s,qa,qn,alpha=0,first=0):
    per=2048//s; c=0
    for i0 in range(0,len(tiles),per*per):
        T=tiles[i0:i0+per*per]; H=-(-len(T)//per)*s; ch=4 if alpha else 3; A=np.zeros((H,2048,ch),np.float32); A[...,:3]=.5; N=np.zeros((H,2048,4),np.float32); N[...]=(.5,.5,.8,0)
        for i,t in enumerate(T): y,x=(i//per)*s,(i%per)*s; a,n=t(); A[y:y+s,x:x+s]=a[...,:ch]; N[y:y+s,x:x+s]=n
        save((f'{name}_a{c+first}',f'{name}_n{c+first}'),A,N,qa,qn,alpha); c+=1
M=lambda n: np.dstack([n[...,0],n[...,1],n[...,2],np.clip(2-2*n[...,3],0,1)])  # the older sheets kept 1 - metal/2 in alpha
def curtile(name,i,s): per=2048//s; c=i//(per*per); i%=per*per; y,x=(i//per)*s,(i%per)*s; return cur(f'{name}_a{c}')[y:y+s,x:x+s],cur(f'{name}_n{c}')[y:y+s,x:x+s]
def same(a,b,n,lim=3.2):
    d=[np.abs(a[0][...,:3]-b[0][...,:3]).mean()*255,np.abs(a[1][...,:3]-b[1][...,:3]).mean()*255]; e=[np.abs(a[0][...,:3].mean((0,1))-b[0][...,:3].mean((0,1))).max()*255,np.abs(a[1][...,:3].mean((0,1))-b[1][...,:3].mean((0,1))).max()*255]
    if max(e)>lim: print('   changed by hand, taken from the game:',n,[round(float(x),1) for x in d+e])
    return max(e)<=lim
def do_t():
    def t(n):
        a,q=pack.tile_ph(n,1024); a,_=pack.fin(a,q,.5)
        if n=='cliff_side': l=(a*np.array([.42,.46,.12])).sum(2,keepdims=True); l=l/l.mean()*.27; a=np.clip(l**1.08*1.09+(a-a.mean(2,keepdims=True))*np.array([.20,.18,.16]),0,1)*np.array([1.,.985,.97])
        return a,q
    H=im(G+'t_h.webp','RGB')[...,1]
    def tile(i,n):
        r=t(n); c=curtile('t',i,1024); r=r if same(r,c,n) else c; y,x=(i//4)*512,(i%4)*512; h=np.asarray(Image.fromarray(u8(H[y:y+512,x:x+512])).resize((1024,1024),Image.BICUBIC)).astype(np.float32)/255; return r[0],np.dstack([r[1][...,:3],h])
    sheet('t',[(lambda i=i,n=n: tile(i,n)) for i,n in enumerate(pack.TERR)],1024,QA.get('t',76),QN.get('t',28))
    D=S+'src/asph/asphalt_02/'; g=pack.gray; f=lambda p: np.asarray(Image.open(p).convert('RGB').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255; a=f(D+'diff.jpg')*(.6+.4*g(D+'ao.jpg',1024))[...,None]; q=f(D+'nor_gl.jpg'); h=np.asarray(Image.fromarray(u8(H[1024:1536,1536:2048])).resize((1024,1024),Image.BICUBIC)).astype(np.float32)/255; r=(a,np.dstack([q[...,0],q[...,1],g(D+'rough.jpg',1024),h])); c=(cur('t_a3'),cur('t_n3')); r=r if same(r,c,'asphalt') else (c[0],np.dstack([c[1][...,:3],h])); save(('t_a3','t_n3'),r[0][...,:3],r[1],QA.get('t',76)-4,QN.get('t',28))
def do_h():
    keep=[i for i,n in enumerate(pack.HELD) if n!='crowbar_01']+[11]; c=lambda n: [np.asarray(Image.open(O+f'char/{n}_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']
    def tile(i): r=c('arm0') if i==11 else pack.fin(*pack.tile_own(pack.HELD[i],1024)); q=curtile('h',i,1024); r=r if same(r,q,f'held {i}') else q; return r[0],M(r[1])
    sheet('h',[(lambda i=i: tile(i)) for i in keep],1024,QA.get('h',78),QN.get('h',46))
def do_p():
    import pinefine; g=lambda p,m='RGB': np.asarray(Image.open(p).convert(m).resize((512,512),Image.LANCZOS)).astype(np.float32)/255; U2=S+'src/usertree2/textures/Bark'; q=g(U2+'nor.png'); leaf=(g(U2+'.png'),np.dstack([q[...,0],q[...,1],g(U2+'roug@channels=G.png','L'),np.ones((512,512),np.float32)])); a,q=pack.fin(*pack.tile_ph('pine_bark',512),.9); l=a.mean(2,keepdims=True); a=(l+(a-l)*.62)*np.array([.86,.80,.74]); own={'pine_bark':(a,q),'bark_brown_02':leaf}
    def tile(n): r=own[n] if n in own else pack.fin(*(pack.tile_ph(n,512) if n in pack.TILE else pack.tile_own(n,512))); q=curtile('p',L0.index(n),512); r=r if same(r,q,n) else q; return r[0],M(r[1])
    sheet('p',[(lambda n=n: tile(n)) for n in USED],512,QA.get('p',78),QN.get('p',46))
def do_c():
    c=lambda i: [np.asarray(Image.open(O+f'char/raider{i}_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']
    def tile(i): r=pack.fin(*c(i)); q=curtile('c',i,1024); r=r if same(r,q,f'raider {i}') else q; return r[0],M(r[1])
    sheet('c',[(lambda i=i: tile(i)) for i in range(3)],1024,QA.get('c',80),QN.get('c',46))
def do_w():
    def tile(i,n): r=pack.fin(*[im(O+f'wear/{n}_t_{k}.png') for k in 'an']); q=curtile('w',i,1024); r=r if same(r,q,n) else q; return r[0],M(r[1])
    sheet('w',[(lambda i=i,n=n: tile(i,n)) for i,n in enumerate(pack.WEAR)],1024,QA.get('w',78),QN.get('w',40))
def do_f():
    import pinefine
    for n in ('tree','shrub','herb'):
        A=im(O+f'fol/{n}_a.png').copy(); N=im(O+f'fol/{n}_n.png','RGB').copy()
        if n=='tree': c,a,m=pinefine.fine(); A[:512,:512,:3]=c; A[:512,:512,3]=.25+.75*np.clip(a*1.2,0,1); N[:512,:512,:2]=m; N[:512,:512,2]=.72
        q=(cur('f_a_'+n),cur('f_n_'+n)); r=(A,N) if same((A,N),q,n) else q; save((f'f_a_{n}',f'f_n_{n}'),r[0],np.dstack([r[1][...,:3],np.zeros(r[1].shape[:2])]),QA.get('f',80),QN.get('f',45),QL.get('f',35))
def do_hero():
    for l in range(3):
        a=im(O+f'char/hero{l}_a.png'); n=im(O+f'char/hero{l}_n.png'); q=(cur(f'hero_a{l}'),cur(f'hero_n{l}')); s=n.shape[0]; ok=same((a,n),q,f'hero {l}'); a,n=(a,n) if ok else q
        save((f'hero_a{l}',f'hero_n{l}'),a if l==2 else a[...,:3],M(n),QA.get('hero',80),QN.get('hero',50),QL.get('hero',40))
def do_g():
    for l in range(3):
        a=im(O+f'char/g{l}_a.png'); n=im(O+f'char/g{l}_n.png'); q=(cur(f'g_a{l}'),cur(f'g_n{l}')); ok=q[0].shape==a.shape and q[1].shape==n.shape and same((a,n),q,f'folk {l}'); a,n=(a,n) if ok else q
        save((f'g_a{l}',f'g_n{l}'),a if l==2 else a[...,:3],M(n),QA.get('g',78),QN.get('g',46),QL.get('g',35))
def do_b():
    A=cur('b_a'); N=cur('b_n','RGB'); T=[]
    for i,n in enumerate(('wolf0','wolf1','wolf2','bear0','deer0','horse0')):
        r=[np.asarray(Image.open(O+f'char/{n}_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']; y,x=(i//2)*1024,(i%2)*1024; q=(A[y:y+1024,x:x+1024],N[y:y+1024,x:x+1024]); r=r if same(r,q,n) else q; T.append((r[0],np.dstack([r[1][...,:3],np.zeros((1024,1024))])))
    sheet('b',[(lambda t=t: t) for t in T],1024,QA.get('b',80),QN.get('b',46),QL.get('b',40)); TOT[1]+=os.path.getsize(G+'b_a.webp')+os.path.getsize(G+'b_n.webp')
def do_v():
    for j,n in enumerate(pack.CARS):
        a=im(O+f'cars/{n}_a.png'); m=im(O+f'cars/{n}_n.png'); q=(cur(f'v_a{j}'),cur(f'v_n{j}')); ok=same((a,m),q,n); a,m=(a,m) if ok else q; save((f'v_a{j}',f'v_n{j}'),a[...,:3],M(m),QA.get('v',72),QN.get('v',42))
QA={};QN={};QL={}
if __name__=='__main__':
    for a in sys.argv[1:]:
        if '=' in a: k,v=a.split('='); d={'A':QA,'N':QN,'L':QL}[k[0]]; d[k[1:]]=int(v)
        else: TOT[:]=[0,0]; globals()['do_'+a](); print('==',a,TOT[1]//1024,'->',TOT[0]//1024,'KB',flush=True)
