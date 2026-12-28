# packs meshes, clips and textures into web files (JSON with deflated base64, WebP sheets)
import numpy as np, json, zlib, base64, os, glob, sys
from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=S+'out/'; G='/home/user/EnesArslanTB/korada/'; TX=S+'src/ph/tex/'
def zz(d): d=d.astype(np.int64); return ((d<<1)^(d>>63))
def planes(u): u=u.astype(np.uint16); return (u&255).astype(np.uint8).tobytes()+(u>>8).astype(np.uint8).tobytes()
class Pack:
    def __init__(s): s.b=[]; s.m={}; s.o=0
    def put(s,k,by,**i): s.m[k]={'o':s.o,**i}; s.b.append(by); s.o+=len(by)
    def q16(s,k,a,step=None):   # float vectors -> 16 bit with per component range, delta coded planes
        a=np.asarray(a,np.float64); a=a.reshape(len(a),-1); lo=a.min(0); hi=a.max(0); sc=np.maximum(hi-lo,1e-9)/65535; q=np.round((a-lo)/sc).astype(np.int64); d=np.diff(q,axis=0,prepend=0)&0xffff; d=np.where(d>32767,d-65536,d); s.put(k,b''.join(planes(zz(d[:,c])&0xffff) for c in range(a.shape[1])),t='q',n=len(a),c=a.shape[1],lo=[round(float(x),6) for x in lo],sc=[float(f'{x:.7g}') for x in sc])
    def oct(s,k,n):
        n=n/np.maximum(np.abs(n).sum(1,keepdims=True),1e-9); x,y=n[:,0].copy(),n[:,2].copy(); m=n[:,1]<0; ox=np.where(m,(1-np.abs(y))*np.where(x>=0,1,-1),x); oy=np.where(m,(1-np.abs(x))*np.where(y>=0,1,-1),y); q=np.clip(np.round(np.stack([ox,oy],1)*127),-127,127).astype(np.int64); d=np.diff(q,axis=0,prepend=0)&255; s.put(k,b''.join(d[:,c].astype(np.uint8).tobytes() for c in(0,1)),t='o',n=len(n))
    def idx(s,k,i):
        i=np.asarray(i,np.int64); hw=np.maximum.accumulate(np.concatenate([[-1],i[:-1]]))+1; s.put(k,planes(np.minimum(hw-i,65535)),t='i',n=len(i)); assert (hw-i).min()>=0 and (hw-i).max()<65536,(k,(hw-i).min(),(hw-i).max())
    def u8(s,k,a): a=np.asarray(a,np.uint8); a=a.reshape(len(a),-1); d=np.diff(a.astype(np.int64),axis=0,prepend=0)&255; s.put(k,b''.join(d[:,c].astype(np.uint8).tobytes() for c in range(a.shape[1])),t='b',n=len(a),c=a.shape[1])
    def i16(s,k,a):  # [frames,...] delta along frames
        a=np.asarray(a,np.int64); f=a.reshape(len(a),-1); d=np.diff(f,axis=0,prepend=0)&0xffff; d=np.where(d>32767,d-65536,d); s.put(k,planes((zz(d)&0xffff).T.ravel()),t='s',n=len(f),c=f.shape[1])
    def f32(s,k,a): a=np.asarray(a,np.float32); s.put(k,a.tobytes(),t='f',n=a.size)
    def save(s,name,extra={}):
        z=zlib.compress(b''.join(s.b),9); j=json.dumps({'m':s.m,**extra,'z':base64.b64encode(z).decode()},separators=(',',':')); open(G+'data/'+name+'.json','w').write(j); print(name,'raw',s.o,'file',len(j)); [print('  ',n,{c:v[2] for c,v in q.items() if v[2]}) for n,q in extra.get('clips',{}).items()]
def reorder(d,k,keys):   # vertices in first-use order
    i=d['idx'+k].astype(np.int64); _,f=np.unique(i,return_index=True); od=i[np.sort(f)]; mp=np.full(len(d['pos'+k]),-1); mp[od]=np.arange(len(od)); return {q:d[q+k][od] for q in keys},mp[i]
HELD=['wooden_axe_03','picke_dirty_01','cross_pein_hammer','machete','bolt_action_rifle_7_62','service_pistol','stick_grenade','crowbar_01','rusted_spade_01','old_gas_mask','vintage_binocular']
TILE=['weathered_brown_planks','weathered_planks','wood_trunk_wall','old_planks_02','rock_wall_08','rock_wall_13','metal_plate_02','rusty_metal_04','roof_slates_03','thatch_roof_angled','hessian_380','white_plaster_rough_01','worn_mossy_plasterwall','factory_wall','rusty_corrugated_iron','corrugated_iron_02','worn_corrugated_iron','blue_painted_planks','green_rough_planks','distressed_painted_planks','dark_brick_wall','monastery_stone_floor','rust_coarse_01','metal_plate','concrete_wall_006','worn_concrete_floor','brown_leather','rough_wood','medieval_wood','pine_bark','bark_brown_02','tree_bark_03','knotted_pine_bark','bark_willow','caban','rough_linen','dark_rock','dark_rock_02','knitted_fleece']
def ftex(n):
    for e in('jpg','png'):
        if os.path.exists(n+'.'+e): return n+'.'+e
def gray(p,s): return np.asarray(Image.open(p).convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)[...,0]/255
def tile_ph(n,s):
    p=TX+n+'/'; a=np.asarray(Image.open(ftex(p+'Diffuse')).convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)/255; q=np.asarray(Image.open(ftex(p+'nor_gl')).convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)/255
    ao=gray(ftex(p+'AO'),s) if ftex(p+'AO') else np.ones((s,s),np.float32); ro=gray(ftex(p+'Rough'),s) if ftex(p+'Rough') else np.full((s,s),.85,np.float32); me=gray(ftex(p+'Metal'),s) if ftex(p+'Metal') else np.zeros((s,s),np.float32); return np.dstack([a,.5+.5*ao]),np.dstack([q[...,0],q[...,1],ro,1-.5*me])
def tile_own(n,s):
    r=[np.asarray(Image.open(O+f'tiles/{n}_{k}.png').convert('RGBA').resize((s,s),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']; return r
def fin(a,n,k=.65):  # ao into colour
    ao=np.clip(a[...,3]*2-1,0,1); return a[...,:3]*(1-k+k*ao)[...,None],n
def sheets(name,tiles,s,qa=82,qn=84):
    per=2048//s; cnt=(len(tiles)+per*per-1)//(per*per); tot=0
    for c in range(cnt):
        A=np.zeros((2048,2048,3),np.float32); N=np.zeros((2048,2048,4),np.float32); N[...,:]=(.5,.5,.8,1)
        for i,t in enumerate(tiles[c*per*per:(c+1)*per*per]): y,x=(i//per)*s,(i%per)*s; a,n=t(); A[y:y+s,x:x+s]=a[...,:3]; N[y:y+s,x:x+s]=n
        h=2048 if c<cnt-1 else -(-(len(tiles)-c*per*per)//per)*s
        Image.fromarray((np.clip(A[:h],0,1)*255+.5).astype(np.uint8)).save(G+f'tex/{name}_a{c}.webp',quality=qa,method=5); Image.fromarray((np.clip(N[:h],0,1)*255+.5).astype(np.uint8),'RGBA').save(G+f'tex/{name}_n{c}.webp',quality=qn,method=5,alpha_quality=60,exact=True); tot+=os.path.getsize(G+f'tex/{name}_a{c}.webp')+os.path.getsize(G+f'tex/{name}_n{c}.webp')
    print(name,len(tiles),'tiles',cnt,'sheets',tot//1024,'KB')
def layers():
    use=set()
    for f in glob.glob(O+'props/*.npz'): use|={str(t) for t in np.load(f,allow_pickle=True)['tex'] if t and t[0]!='@'}
    return TILE+sorted(use)
def do_tex():
    L=layers(); sheets('p',[(lambda n=n: fin(*(tile_ph(n,512) if n in TILE else tile_own(n,512)))) for n in L],512)
def do_held():
    c=lambda n: [np.asarray(Image.open(O+f'char/{n}_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']
    sheets('h',[(lambda n=n: fin(*tile_own(n,1024))) for n in HELD]+[(lambda: c('arm0')),(lambda n='brown_leather': fin(*tile_ph(n,1024))),(lambda n='rough_wood': fin(*tile_ph(n,1024))),(lambda n='metal_plate_02': fin(*tile_ph(n,1024))),(lambda n='rust_coarse_01': fin(*tile_ph(n,1024)))],1024,84,86)
    sheets('c',[(lambda i=i: fin(*c(f'raider{i}'))) for i in range(3)],1024)
    for l in range(3):
        a=Image.open(O+f'char/hero{l}_a.png'); (a if l==2 else a.convert('RGB')).save(G+f'tex/hero_a{l}.webp',quality=86,method=5,**({'alpha_quality':80,'exact':True} if l==2 else {})); Image.open(O+f'char/hero{l}_n.png').save(G+f'tex/hero_n{l}.webp',quality=86,method=5,alpha_quality=70,exact=True)
TERR=['coast_sand_05','rocks_ground_09','leafy_grass','forrest_ground_01','forest_leaves_04','forest_ground_06','cliff_side','rock_ground','ground_grey','rocky_trail','mud_cracked_dry_03','mossy_rock']
def do_terr():
    def t(n):
        a,q=tile_ph(n,1024); a,_=fin(a,q,.5)
        if n=='cliff_side': l=(a*np.array([.42,.46,.12])).sum(2,keepdims=True); l=l/l.mean()*.27; a=np.clip(l**1.08*1.09+(a-a.mean(2,keepdims=True))*np.array([.20,.18,.16]),0,1)*np.array([1.,.985,.97])
        return a,np.dstack([q[...,0],q[...,1],q[...,2],np.ones(q.shape[:2],np.float32)])
    sheets('t',[(lambda n=n: t(n)) for n in TERR],1024,84,86); H=np.zeros((1536,2048),np.float32)
    for i,n in enumerate(TERR): h=gray(ftex(TX+n+'/Displacement'),512); l,u=np.percentile(h,[1,99]); y,x=(i//4)*512,(i%4)*512; H[y:y+512,x:x+512]=np.clip((h-l)/(u-l+1e-6),0,1)
    Image.fromarray((H*255).astype(np.uint8)).save(G+'tex/t_h.webp',quality=80,method=5)
def do_fol():
    for n in('fir','pine','birch','shrub','herb'):
        for k in 'an': Image.open(O+f'fol/{n}_{k}.png').save(G+f'tex/f_{k}_{n}.webp',quality=84 if k=='a' else 80,method=5,**({'alpha_quality':75,'exact':True} if k=='a' else {}))
def do_props():
    L=layers(); P=Pack(); info={}
    for f in sorted(glob.glob(O+'props/*.npz')):
        n=os.path.basename(f)[:-4]
        if n=='rk_a': continue
        d=dict(np.load(f,allow_pickle=True)); tx=[str(t) for t in d['tex']]; nl=sum(1 for q in range(3) if f'idx{q}' in d); info[n]={'a':[round(float(x),3) for x in d['pos0'].min(0)],'b':[round(float(x),3) for x in d['pos0'].max(0)],'l':nl}
        for l in range(nl):
            I=d[f'idx{l}'].reshape(-1,3).astype(np.int64); m=d[f'mat{l}']; ok=np.array([tx[int(q)]!='' for q in m]); I=I[ok]; m=m[ok]
            lay=np.zeros(len(d[f'pos{l}']),np.int64); lay[I.ravel()]=np.repeat([L.index(tx[int(q)].lstrip('@')) for q in m],3); d[f'lay{l}']=lay; d[f'idx{l}']=I.ravel(); v,i=reorder(d,str(l),('pos','nrm','uv','lay')); k=f'{n}.{l}.'; P.q16(k+'p',v['pos']); P.oct(k+'n',v['nrm']); P.q16(k+'u',v['uv']); P.u8(k+'l',v['lay']); P.idx(k+'i',i)
    P.save('props',{'layers':L,'info':info,'held':HELD})
def rigput(P,n,d,keys,nl):
    for l in range(nl):
        v,i=reorder(d,str(l),keys); k=f'{n}.{l}.'; P.q16(k+'p',v['pos']); P.oct(k+'n',v['nrm']); P.idx(k+'i',i); P.u8(k+'j',v['ji']); P.u8(k+'w',v['jw'])
        if 'uv' in v: P.q16(k+'u',v['uv']); P.u8(k+'l',v['lay'])
        if 'col' in v: P.u8(k+'c',np.round(np.clip(np.concatenate([np.clip(v['col'][:,:3],0,1)**(1/2.2),v['col'][:,3:]],1),0,1)*255))
def speed(d,c):   # ground speed implied by the planted feet of a clip
    if not any(q in c for q in('walk','jog','sprint','run','trot','sneak','strafe')): return 0
    if 'names' not in d: return 0
    sys.path.insert(0,S+'pipe'); from anim import qmul,qrot,nrm
    nm=[str(x) for x in d['names']]; par=d['par']; J=d['J']; L=nrm(d['q_'+c]/32767.); H=d['h_'+c]; F=len(L); hi=next(i for i,x in enumerate(nm) if x in('hips','pelvis','Becken','Bip01','Bip001')); T=np.repeat((J-J[np.maximum(par,0)])[None],F,0); T[:,hi]=H
    if 'tb_'+c in d and len(d['tb_'+c]): T[:,d['tb_'+c]]=d['tv_'+c]
    G=np.zeros_like(L); P=np.zeros((F,len(nm),3))
    for b in range(len(nm)):
        p=par[b]
        if p<0: G[:,b]=L[:,b]; P[:,b]=J[b]
        else: G[:,b]=qmul(G[:,p],L[:,b]); P[:,b]=P[:,p]+qrot(G[:,p],T[:,b]) if b!=hi else T[:,b]
    v=[]
    for i,x in enumerate(nm):
        if x.startswith(('ball_','front_leg_foot','back_leg_foot','front_leg_ankle','Vorderpfote','Pfote2')) or x.endswith((' Hand',' Foot')):
            y=P[:,i,1]; q=np.gradient(P[:,i],axis=0)*float(d['f_'+c]); lo=y<y.min()+.25*(np.ptp(y)+1e-6); 
            if lo.sum()>1: v.append(np.median(np.hypot(q[lo,0],q[lo,2])))
    return round(float(np.median(v)),2) if v else 0
def clipput(P,n,d):
    r={}
    for k in sorted(d):
        if k[:2]=='q_':
            c=k[2:]; P.i16(f'{n}@{c}.q',d[k]); P.i16(f'{n}@{c}.h',np.round(d['h_'+c]*4096)); r[c]=[len(d[k]),round(float(d['f_'+c]),3),speed(d,c)]
            if 'tb_'+c in d and len(d['tb_'+c]): P.i16(f'{n}@{c}.t',np.round(d['tv_'+c]*4096)); r[c].append([int(x) for x in d['tb_'+c]])
    return r
def do_chars():
    P=Pack(); X={'rigs':{},'clips':{}}; K=('pos','nrm','uv','lay','ji','jw'); g=lambda d: {'names':[str(x) for x in d['names']],'par':[int(x) for x in d['par']],'J':[[round(float(c),5) for c in v] for v in d['J']]}
    for n in('raider_a','raider_b','raider_c'): d=dict(np.load(O+f'char/{n}.npz')); rigput(P,n,d,K,3); X['rigs']['raider']=g(d)
    X['clips']['raider']=clipput(P,'raider',{**{k:d[k] for k in('names','par','J')},**np.load(O+'char/human_clips.npz')}); P.save('raiders',X)
    P=Pack(); X={'rigs':{},'clips':{}}; d=dict(np.load(O+'char/hero.npz')); rg=np.load(O+'wear/region.npz'); [d.__setitem__(f'col{l}',np.stack([np.zeros(len(rg[f'r{l}'])),(rg[f'r{l}']/255.)**2.2,np.zeros(len(rg[f'r{l}'])),np.zeros(len(rg[f'r{l}']))],1)) for l in range(3)]; rigput(P,'hero',d,K+('col',),3); X['rigs']['hero']=g(d); X['clips']['hero']=clipput(P,'hero',{**{k:d[k] for k in('names','par','J')},**np.load(O+'char/hero_clips.npz')}); d=dict(np.load(O+'char/arm.npz')); rigput(P,'arm',d,K,1); X['rigs']['arm']=g(d); X['poses']={k[5:]:[[round(float(c),5) for c in q] for q in d[k]] for k in d if k.startswith('pose_')}; X['grip']={'p':[round(float(c),5) for c in d['grip_p']],'q':[round(float(c),5) for c in d['grip_q']]}; X['grips']=json.load(open('/tmp/claude-0/s/501060920150/scratchpad/grip/grips.json')); P.save('hero',X)
WEAR=['canvas','gear','felt','nomad']; ARMB=['clavicle_r','upperarm_r','lowerarm_r','hand_r']+[f'{f}_0{k}_r' for f in('index','middle','ring','pinky','thumb') for k in(1,2,3)]
def do_wear():
    P=Pack(); K=('pos','nrm','uv','lay','ji','jw','col'); W=O+'wear/'; hn=[str(x) for x in np.load(O+'char/hero.npz')['names']]
    for n in('krater_govde','krater_bas','krater_ayak','yoruk_govde','yoruk_bas','yoruk_ayak','zirh','maske','bere','krater_kol','yoruk_kol'):
        d=dict(np.load(W+n+'.npz')); nl=sum(1 for q in range(3) if f'idx{q}' in d)
        for l in range(nl):
            d[f'lay{l}']=d[f'lay{l}']-4; c=d[f'col{l}'].astype(np.float32)/255; d[f'col{l}']=np.stack([c[:,0]**2.2,c[:,0]*0,c[:,0]*0,c[:,0]*0],1)
            if n.endswith('_kol'): m=np.array([ARMB.index(x) if x in ARMB else 0 for x in hn]); d[f'ji{l}']=m[d[f'ji{l}']].astype(np.uint8)
        rigput(P,n,d,K,nl)
    sys.path.insert(0,S+'pipe');
    P.save('wear',{'layers':WEAR,'region':1})
    t=lambda n: [np.asarray(Image.open(W+f'{n}_t_{k}.png').convert('RGBA')).astype(np.float32)/255 for k in 'an']; sheets('w',[(lambda n=n: fin(*t(n))) for n in WEAR],1024,84,84)
CARS=['burnt','rusty','old','wreck','kamyon','pikap','ambulans','asker']
def do_cars():
    P=Pack(); info={}
    for j,n in enumerate(CARS):
        d=dict(np.load(O+f'cars/{n}.npz')); info[n]={'a':[round(float(x),3) for x in d['pos0'].min(0)],'b':[round(float(x),3) for x in d['pos0'].max(0)],'l':3}
        for l in range(3): d[f'uv{l}']=np.c_[d[f'uv{l}'][:,0],1-d[f'uv{l}'][:,1]]; d[f'lay{l}']=np.full(len(d[f'pos{l}']),j); v,i=reorder(d,str(l),('pos','nrm','uv','lay')); k=f'{n}.{l}.'; P.q16(k+'p',v['pos']); P.oct(k+'n',v['nrm']); P.q16(k+'u',v['uv']); P.u8(k+'l',v['lay']); P.idx(k+'i',i)
    P.save('cars',{'info':info}); t=0
    for j,n in enumerate(CARS):
        Image.open(O+f'cars/{n}_a.png').convert('RGB').save(G+f'tex/v_a{j}.webp',quality=78,method=5); Image.open(O+f'cars/{n}_n.png').save(G+f'tex/v_n{j}.webp',quality=78,method=5,alpha_quality=60,exact=True); z=[os.path.getsize(G+f'tex/v_{q}{j}.webp')//1024 for q in 'an']; t+=sum(z); print(n,z)
    print('cars',t,'KB')
def do_road():  # one more ground tile: cracked asphalt; its height goes into the free row of t_h
    D=S+'src/asph/asphalt_02/'; a=np.asarray(Image.open(D+'diff.jpg').convert('RGB').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255; q=np.asarray(Image.open(D+'nor_gl.jpg').convert('RGB').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255; ao=gray(D+'ao.jpg',1024); ro=gray(D+'rough.jpg',1024); a=a*(.6+.4*ao)[...,None]
    Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(G+'tex/t_a3.webp',quality=74,method=5); Image.fromarray((np.dstack([q[...,0],q[...,1],ro])*255+.5).astype(np.uint8)).save(G+'tex/t_n3.webp',quality=74,method=5); print('road',[os.path.getsize(G+f'tex/t_{k}3.webp')//1024 for k in 'an'],'KB',a.mean((0,1)),ro.mean())
def do_beasts():
    P=Pack(); X={'rigs':{},'clips':{}}; g=lambda d: {'names':[str(x) for x in d['names']],'par':[int(x) for x in d['par']],'J':[[round(float(c),5) for c in v] for v in d['J']]}
    for n in('wolf','boar','bear','deer','goat','horse'): d=dict(np.load(O+f'char/{n}.npz')); rigput(P,n,d,('pos','nrm','col','ji','jw')+(('uv','lay') if n in('wolf','bear','deer','horse') else ()),3); X['rigs'][n]=g(d); X['clips'][n]=clipput(P,n,d)
    rigput(P,'eyer',dict(np.load(O+'char/eyer.npz')),('pos','nrm','col','ji','jw','uv','lay'),3)
    P.save('beasts',X)
    A=Image.new('RGBA',(2048,3072)); N=Image.new('RGB',(2048,3072))   # 1024 tiles: wolf coat, wolf fur cards, wolf eyes+teeth+claws, bear, deer
    for i,n in enumerate(('wolf0','wolf1','wolf2','bear0','deer0','horse0')):
        q=((i%2)*1024,(i//2)*1024); A.paste(Image.open(O+f'char/{n}_a.png').convert('RGBA').resize((1024,1024),Image.LANCZOS),q); N.paste(Image.open(O+f'char/{n}_n.png').convert('RGB').resize((1024,1024),Image.LANCZOS),q)
    A.save(G+'tex/b_a.webp',quality=86,method=5,alpha_quality=75,exact=True); N.save(G+'tex/b_n.webp',quality=84,method=5); print('b sheet',os.path.getsize(G+'tex/b_a.webp')//1024,os.path.getsize(G+'tex/b_n.webp')//1024,'KB')
ISTH=[(-482,455.7,8.4),(-489,469,3.4),(-496,484,1.7),(-499,504,1.35),(-494.5,524,1.45),(-493,539,2.3),(-500,556,8.2),(-512,572,15.4),(-525,586,21.8),(-538,594,24.7)]
def isthmus(h,pl,m,m2):   # a ridge of rock that joins the lighthouse to the land, with a path on it
    from scipy.interpolate import CubicSpline
    a=np.array(ISTH,float); u=np.r_[0,np.cumsum(np.hypot(*np.diff(a[:,:2],axis=0).T))]; f=CubicSpline(u,a); t=np.linspace(0,u[-1],420); c=f(t); c[:,2]=np.interp(t,u,a[:,2]); c[:,2]=np.convolve(np.pad(c[:,2],8,mode='edge'),np.ones(17)/17,'valid')
    n=h.shape[0]; C=2048/n; z,x=np.meshgrid((np.arange(n)+.5)*C-1024,(np.arange(n)+.5)*C-1024,indexing='ij'); B=(x>-600)&(x<-430)&(z>410)&(z<650); X,Z=x[B],z[B]; D=np.full(len(X),1e9); Y=np.zeros(len(X))
    for i in range(0,len(c),40): q=c[i:i+40]; e=np.hypot(X[:,None]-q[None,:,0],Z[:,None]-q[None,:,1]); j=e.argmin(1); v=e[np.arange(len(X)),j]; k=v<D; D[k]=v[k]; Y[k]=q[j[k],2]
    w=2.7+.7*np.sin(X*.31+Z*.17)+.5*np.sin(Z*.53-X*.2); r=np.clip(D-w,0,99); rough=.5*np.sin(X*.9)*np.sin(Z*.8)+.35*np.sin(X*.37+1)*np.sin(Z*.41+2); lo=Y-r*(.85+.25*np.sin(X*.23+Z*.29))+np.clip(r,0,1)*rough; hi=Y+r*1.5; H=h[B]; g=np.where(D<34,np.minimum(np.maximum(H,lo),np.where(r<14,hi,1e9)),H); h=h.copy(); h[B]=g
    keep=np.ones(len(pl),bool)
    for i in range(0,len(c),30): q=c[i:i+30]; keep&=(np.hypot(pl[:,1:2]-q[None,:,0],pl[:,2:3]-q[None,:,1]).min(1)>5.5)
    im=np.array(m2); k=im.shape[0]; s=2048/k; zz_,xx_=np.meshgrid((np.arange(k)+.5)*s-1024,(np.arange(k)+.5)*s-1024,indexing='ij'); b=(xx_>-600)&(xx_<-430)&(zz_>410)&(zz_<650); dd=np.full(b.sum(),1e9)
    for i in range(0,len(c),40): q=c[i:i+40]; dd=np.minimum(dd,np.hypot(xx_[b][:,None]-q[None,:,0],zz_[b][:,None]-q[None,:,1]).min(1))
    v=im[...,0].astype(float); v[b]=np.maximum(v[b]*np.where(dd<40,0,1),255*np.clip(1.45-dd/2.4,0,1)); im[...,0]=v.astype(np.uint8); from PIL import Image as I2
    m['paths'][18]=np.round(np.c_[c[::16,0],c[::16,1]],1).tolist(); print('isthmus',round(u[-1]),'m, plants removed',int((~keep).sum())); return h,pl[keep],I2.fromarray(im)
def do_world():
    d=np.load(O+'world/final.npz'); h=d['h']; m=json.load(open(O+'world/meta.json')); P=Pack(); M2=Image.open(O+'world/m2.png').convert('RGB'); h,PLS,M2=isthmus(h,d['pl'],m,M2); q=np.clip(np.round((h+64)*200),0,65535).astype(np.int64)   # 5 mm steps from -64 m
    a=np.pad(q,((1,0),(1,0)),mode='constant'); pr=a[1:,:-1]+a[:-1,1:]-a[:-1,:-1]; e=(q-pr); e=((e+32768)&0xffff)-32768; P.put('h',planes(zz(e)&0xffff),t='h',n=h.shape[0])
    pl=PLS; P.u8('k',pl[:,0]); P.u8('s',np.clip(pl[:,3]*64,1,255)); P.u8('r',(pl[:,4]%(2*np.pi))/(2*np.pi)*255); xz=np.clip(np.round((pl[:,1:3]+1024)*32),0,65535).astype(np.int64); P.put('x',planes(xz[:,0]),t='w',n=len(xz)); P.put('z',planes(xz[:,1]),t='w',n=len(xz)); P.save('world',{'meta':m})
    for n in('m1','m2'): (M2 if n=='m2' else Image.open(O+f'world/{n}.png')).save(G+f'tex/{n}.webp',lossless=True,method=6); print(n,os.path.getsize(G+f'tex/{n}.webp'))
if __name__=='__main__':
    for a in sys.argv[1:]: globals()['do_'+a]()
