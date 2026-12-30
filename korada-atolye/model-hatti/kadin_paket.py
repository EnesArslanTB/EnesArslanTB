# the castaway made here -> hero and wear packs, texture sheets. run: kadin_paket.py hero wear doku   (writes to yk/paket, never into the game)
import sys; A=sys.argv[1:]; sys.argv=sys.argv[:1]; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe')
import pack,small; from pack import *
B=S+'yk/paket/'; pack.G=B; K=('pos','nrm','uv','lay','ji','jw'); g=lambda d: {'names':[str(x) for x in d['names']],'par':[int(x) for x in d['par']],'J':[[round(float(c),5) for c in v] for v in d['J']]}
def hero():
    P=Pack(); X={'rigs':{},'clips':{}}; d=dict(np.load(O+'char/hero.npz'))
    for l in range(3): r=d[f'rg{l}'].astype(float); o=d[f'oc{l}'].astype(float); d[f'col{l}']=np.stack([np.clip(o,0,1)**2.2,(r/255.)**2.2,r*0,r*0],1)
    rigput(P,'hero',d,K+('col',),3); X['rigs']['hero']=g(d); X['clips']['hero']=clipput(P,'hero',{**{k:d[k] for k in('names','par','J')},**np.load(O+'char/hero_clips.npz')}); d=dict(np.load(O+'char/arm.npz')); rigput(P,'arm',d,K,1); X['rigs']['arm']=g(d)
    X['poses']={k[5:]:[[round(float(c),5) for c in q] for q in d[k]] for k in d if k.startswith('pose_')}; X['grip']={'p':[round(float(c),5) for c in d['grip_p']],'q':[round(float(c),5) for c in d['grip_q']]}; X['grips']=json.load(open(S+'grip/grips.json')); P.save('hero',X)
def wear():
    P=Pack(); W=O+'wear/'; hn=[str(x) for x in np.load(O+'char/hero.npz')['names']]
    for n in('krater_govde','krater_bas','krater_ayak','yoruk_govde','yoruk_bas','yoruk_ayak','zirh','maske','bere','krater_kol','yoruk_kol'):
        d=dict(np.load(W+n+'.npz')); nl=sum(1 for q in range(3) if f'idx{q}' in d)
        for l in range(nl):
            d[f'lay{l}']=d[f'lay{l}']-4; c=d[f'col{l}'].astype(np.float32)/255; d[f'col{l}']=np.stack([c[:,0]**2.2,c[:,1]**2.2,c[:,0]*0,c[:,0]*0],1)
            if n.endswith('_kol'): m=np.array([ARMB.index(x) if x in ARMB else 0 for x in hn]); d[f'ji{l}']=m[d[f'ji{l}']].astype(np.uint8)
        rigput(P,n,d,K+('col',),nl)
    P.save('wear',{'layers':WEAR,'region':1})
def unpack(n):  # a sheet out of the game: colour, and the normals put together again (nx, ny, rough, metal)
    G='/home/user/EnesArslanTB/korada/tex/'; a=np.asarray(Image.open(G+n.replace('_n','_a')+'.webp').convert('RGB')).astype(np.float32)/255; q=np.asarray(Image.open(G+n.replace('_a','_n')+'.webp').convert('RGB'))[...,1]; h=q.shape[0]*2//3; w=q.shape[1]//2; up=lambda c: np.asarray(Image.fromarray(c).resize((w,h),Image.BICUBIC)); return a,np.dstack([q[:h,:w],q[:h,w:],up(q[h:,:w//2]),up(q[h:,w//2:w])]).astype(np.float32)/255
def doku():
    small.OUT=B+'tex/'; im=small.im; M=small.M
    for l in range(3): a=im(O+f'char/hero{l}_a.png'); n=im(O+f'char/hero{l}_n.png'); small.save((f'hero_a{l}',f'hero_n{l}'),a if l==2 else a[...,:3],M(n),80,50,40)
    a,n=unpack('h_a2'); print('held sheet',a.shape,n.shape); t=[np.asarray(Image.open(O+f'char/arm0_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']; a=a.copy(); n=n.copy()
    keep=[i for i,x in enumerate(HELD) if x!='crowbar_01']
    for j,i in enumerate(keep[8:10]):
        r=pack.fin(*pack.tile_own(HELD[i],1024)); y,x=(j//2)*1024,(j%2)*1024; m=M(r[1]); e=[np.abs(a[y:y+1024,x:x+1024]-r[0][...,:3]).mean()*255,np.abs(n[y:y+1024,x:x+1024]-m).mean((0,1))*255]; ok=e[0]<6 and e[1].max()<9; print('  tile',HELD[i],'colour',round(float(e[0]),2),'normal',e[1].round(2),'from the source' if ok else 'kept')
        if ok: a[y:y+1024,x:x+1024]=r[0][...,:3]; n[y:y+1024,x:x+1024]=m
    print('  arm before',a[1024:,:1024].mean((0,1)).round(3),'now',t[0][...,:3].mean((0,1)).round(3)); a[1024:2048,:1024]=t[0][...,:3]; n[1024:2048,:1024]=M(t[1]); small.save(('h_a2','h_n2'),a,n,78,46)
for f in A: globals()[f]()
