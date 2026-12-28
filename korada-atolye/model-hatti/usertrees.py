# converts the two supplied trees (pine, animated broadleaf x3) to packed meshes with two detail levels, one leaf sheet and two bark tiles
import sys, glob, os; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe')
import numpy as np
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=S+'out/fol/'; what=sys.argv[1:]
if 'tex' in what:
    from PIL import Image
    from scipy import ndimage as nd
    T1=S+'src/usertree1/textures/'; T2=S+'src/usertree2/textures/'
    def dil(rgb,a):   # carry colours outwards under the transparent parts
        i=nd.distance_transform_edt(a<.5,return_distances=False,return_indices=True); return rgb[i[0],i[1]]
    f=lambda p,s,m='RGB': np.asarray(Image.open(p).convert(m).resize(s,Image.LANCZOS)).astype(np.float32)/255
    A=np.zeros((1024,1024,4),np.float32); N=np.full((1024,1024,3),.5,np.float32); N[...,2]=.78
    def put(x,y,rgb,al,nor=None,ro=None):
        h,w=al.shape; A[y:y+h,x:x+w,:3]=dil(rgb,al); A[y:y+h,x:x+w,3]=al
        if nor is not None: N[y:y+h,x:x+w,:2]=dil(nor[...,:2],al)
        if ro is not None: N[y:y+h,x:x+w,2]=np.clip(ro,.45,.95)
    pc=f(T1+'Leavs_basecolor_.tga.png',(512,512)); pa=f(T1+'Leavs_Opacity.png',(512,512),'L'); g=nd.gaussian_filter(pc.mean(2),1.2); gx=np.gradient(g,axis=1)*7; gy=-np.gradient(g,axis=0)*7; pn=np.dstack([.5-gx,.5-gy]); put(0,0,pc**.86,pa,np.clip(pn,0,1))
    lc=f(T2+'Leaf.png',(512,512),'RGBA'); put(512,0,lc[...,:3],lc[...,3],.5+(f(T2+'Leaf_nor2.png',(512,512))[...,:2]-.5)*.6,f(T2+'LeafORM@channels=G.png',(512,512),'L'))
    bc=f(T2+'Branch.png',(276,512),'RGBA'); put(0,512,bc[...,:3],bc[...,3],f(T2+'Branchnor.png',(276,512))[...,:2])
    # flat olive to a slightly fresher, more varied green so the crown does not read as one block
    A[...,3]=.25+.75*np.clip(A[...,3]*1.15,0,1); Image.fromarray((np.clip(A,0,1)*255).astype(np.uint8),'RGBA').save(O+'tree_a.png'); Image.fromarray((np.clip(N,0,1)*255).astype(np.uint8),'RGB').save(O+'tree_n.png'); print('sheet ok')
if 'mesh' in what:
    import bpy
    from mathutils import Matrix
    def arrays(o,dec=None):   # evaluated mesh -> split vertices, y up
        if dec: m=o.modifiers.new('d','DECIMATE'); m.ratio=dec
        dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); me=e.to_mesh(); me.calc_loop_triangles(); n=len(me.vertices); nl=len(me.loops); P=np.zeros(n*3); me.vertices.foreach_get('co',P); M=np.array(o.matrix_world); P=P.reshape(-1,3)@M[:3,:3].T+M[:3,3]
        LN=np.zeros(nl*3); me.corner_normals.foreach_get('vector',LN); LN=LN.reshape(-1,3)@np.linalg.inv(M[:3,:3]); LN/=np.linalg.norm(LN,axis=1,keepdims=True)+1e-9; V=np.zeros(nl,int); me.loops.foreach_get('vertex_index',V); UV=np.zeros(nl*2); me.uv_layers[0].data.foreach_get('uv',UV); UV=UV.reshape(-1,2); L=np.zeros(len(me.loop_triangles)*3,int); me.loop_triangles.foreach_get('loops',L); mi=np.zeros(len(me.loop_triangles),int); me.loop_triangles.foreach_get('material_index',mi)
        key=np.concatenate([V[:,None],np.round(UV*4096).astype(int),np.round(LN*20).astype(int)],1); _,fi,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.ravel(); up=lambda a: np.stack([a[:,0],a[:,2],-a[:,1]],1)
        if dec: o.modifiers.remove(m)
        return dict(p=up(P[V[fi]]),n=up(LN[fi]),u=UV[fi],i=inv[L].reshape(-1,3),m=mi,v=V[fi])
    def comps(d):   # connected cards
        n=int(d['v'].max())+1; par=np.arange(n)
        def f(a):
            while par[a]!=a: par[a]=par[par[a]]; a=par[a]
            return a
        for a,b,c in d['v'][d['i']]: a,b,c=f(a),f(b),f(c); par[b]=a; par[c]=a
        r=np.array([f(x) for x in d['v'][d['i'][:,0]]]); _,k=np.unique(r,return_inverse=True); return k
    def join(l):
        o={k:[] for k in('p','n','u','l','c','i')}; b=0
        for d in l:
            for k in('p','n','u','l','c'): o[k].append(d[k])
            o['i'].append(d['i']+b); b+=len(d['p'])
        return {k:np.concatenate(v) for k,v in o.items()}
    R=np.random.default_rng(4); out={}
    def leafy(d,cx,cy,cz,rad,hgt,cell,flut,keep=1.,grow=1.):
        k=comps(d); nk=k.max()+1; tri=np.ones(len(k),bool)
        if keep<1: on=R.random(nk)<keep; tri=on[k]
        I=d['i'][tri]; use=np.unique(I); mp=np.full(len(d['p']),-1); mp[use]=np.arange(len(use)); vk=np.zeros(len(d['p']),int); vk[d['i'].ravel()]=np.repeat(k,3); p=d['p'][use].copy(); vk=vk[use]
        if grow!=1: c=np.stack([np.bincount(vk,p[:,a],nk)/np.maximum(np.bincount(vk,minlength=nk),1) for a in range(3)],1)[vk]; p=c+(p-c)*grow
        ct=np.array([cx,cy,cz]); r=(p-ct)/np.array([rad,hgt,rad]); q=np.linalg.norm(r,axis=1); ra=r/(q[:,None]+1e-6); ra[:,1]+=.25; ra/=np.linalg.norm(ra,axis=1,keepdims=True); n=d['n'][use]; n=n*np.sign((n*ra).sum(1,keepdims=True)+1e-6); n=n*.38+ra*.75; n/=np.linalg.norm(n,axis=1,keepdims=True)
        u=d['u'][use]; m=np.zeros(len(d['p']),int); m[d['i'].ravel()]=np.repeat(d['m'],3); m=m[use]; uv=cell(u,m); hue=R.random(nk)[vk]; occ=np.clip(1.05-q*1.05,0,.9); return dict(p=p,n=n,u=uv,l=np.full(len(p),200),c=np.stack([occ,hue,np.full(len(p),.25),np.clip(flut(p,q,use),0,1)],1),i=mp[I])
    def bark(d,layer,occ,uvs):
        c=np.zeros((len(d['p']),4)); c[:,0]=occ(d['p']); c[:,2]=.25; return dict(p=d['p'],n=d['n'],u=d['u']*uvs,l=np.full(len(d['p']),layer),c=c,i=d['i'])
    # pine
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=S+'src/usertree1/source/Tree.fbx'); lv=next(o for o in bpy.data.objects if o.name.startswith('Leav')); tr=next(o for o in bpy.data.objects if o.name.startswith('Trank')); K=13.6/3.078
    pc=lambda u,m: np.stack([u[:,0]*.5,.5+u[:,1]*.5],1)
    for l,(dl,dt) in enumerate([(None,None),(.36,.3)]):
        a=arrays(lv,dl); b=arrays(tr,dt); a['p']*=K; b['p']*=K; h=a['p'][:,1].max(); rr=lambda y: np.maximum((h-y)*.42,.35)
        fl=lambda p,q,use: np.hypot(p[:,0],p[:,2])/4.8*.55
        A=leafy(a,0,0,0,1,1,pc,fl); r=np.hypot(A['p'][:,0],A['p'][:,2])/rr(A['p'][:,1]); A['c'][:,0]=np.clip(.95-r*.95,0,.9); rd=np.stack([A['p'][:,0],np.full(len(r),.55)*rr(A['p'][:,1]),A['p'][:,2]],1); rd/=np.linalg.norm(rd,axis=1,keepdims=True); o=a['n'][np.unique(a['i'])]; o=o*np.sign((o*rd).sum(1,keepdims=True)+1e-6); n=o*.5+rd*.6; A['n']=n/np.linalg.norm(n,axis=1,keepdims=True)
        out[f'pine.{l}']=join([bark(b,29,lambda p: np.clip(.15+.5*(p[:,1]>1.9),0,.6),np.array([5.,7.])),A]); print('pine',l,len(out[f'pine.{l}']['i']),'tris',out[f'pine.{l}']['p'].min(0).round(2),out[f'pine.{l}']['p'].max(0).round(2))
    # broadleaf, three trees standing in a row
    bpy.ops.wm.open_mainfile(filepath=glob.glob(S+'src/usertree2/source/*.blend')[0],load_ui=False,use_scripts=False); bpy.context.scene.frame_set(0); lf=bpy.data.objects['Leaf_6']; bk=bpy.data.objects['Bark_9']; lf.modifiers.clear(); kb=lf.data.shape_keys.key_blocks; nv=len(lf.data.vertices); g=lambda k: (lambda d: (kb[k].data.foreach_get('co',d),d.reshape(-1,3))[1])(np.zeros(nv*3)); base=g('Basis'); amp=np.max([np.linalg.norm(g(k)-base,axis=1) for k in('1','2','3','a','b')],0); amp/=np.percentile(amp,98)
    for k in kb: k.value=0
    for k in kb: k.mute=k.name!='Basis'
    K=11.5/75; X=[-147.4,-68.6,0.]; cell=lambda u,m: np.where((m==0)[:,None],np.stack([.5+u[:,0]*.5,.5+u[:,1]*.5],1),np.stack([u[:,0]*276/1024,u[:,1]*.5],1))
    for l in range(2):
        a=arrays(lf); b=arrays(bk,None if l==0 else .34); ka=comps(a); kb2=comps(b)
        def part(d,k,t):
            c=np.zeros(k.max()+1); w=np.bincount(k); c=np.bincount(k,d['p'][d['i']].mean(1)[:,0])/w; near=np.argmin(np.abs(c[:,None]-np.array(X)[None]),1); s=near[k]==t; I=d['i'][s]; use=np.unique(I); mp=np.full(len(d['p']),-1); mp[use]=np.arange(len(use)); r={q:d[q][use] for q in('p','n','u','v')}; r['p']=(r['p']-np.array([X[t],-.6,0]))*K; r['i']=mp[I]; r['m']=d['m'][s]; return r
        for t in range(3):
            A=part(a,ka,t); B=part(b,kb2,t); lo,hi=A['p'].min(0),A['p'].max(0); ct=(lo+hi)/2; ct[1]=lo[1]+(hi[1]-lo[1])*.42; vv=A['v']; fl=lambda p,q,use: amp[vv[use]]*.8+.1
            Q=leafy(A,ct[0],ct[1],ct[2],(hi[0]-lo[0]+hi[2]-lo[2])/4,(hi[1]-lo[1])*.55,cell,fl,*( (1.,1.) if l==0 else (.36,1.62))); out[f'leaf{t}.{l}']=join([bark(B,30,lambda p: np.clip((p[:,1]-3)*.12,0,.55),np.array([1.,1.])),Q]); print('leaf',t,l,len(out[f'leaf{t}.{l}']['i']),'tris',out[f'leaf{t}.{l}']['p'].min(0).round(2),out[f'leaf{t}.{l}']['p'].max(0).round(2))
    np.savez_compressed(S+'out/props_trees.npz',**{f'{k}|{q}':v for k,d in out.items() for q,v in d.items()})
if 'pack' in what:
    import pack as pk
    from PIL import Image
    d=np.load(S+'out/props_trees.npz'); P=pk.Pack(); names=sorted({k.split('|')[0] for k in d.files}); info={}
    for n in names:
        g={q:d[f'{n}|{q}'] for q in('p','n','u','l','c','i')}; r,i=pk.reorder({'pos0':g['p'],'nrm0':g['n'],'uv0':g['u'],'lay0':g['l'],'col0':g['c'],'idx0':g['i'].ravel()},'0',('pos','nrm','uv','lay','col')); k=n+'.'; P.q16(k+'p',r['pos']); P.oct(k+'n',r['nrm']); P.q16(k+'u',r['uv']); P.u8(k+'l',r['lay']); P.u8(k+'c',np.round(np.clip(r['col'],0,1)*255)); P.idx(k+'i',i); info[n]={'a':[round(float(x),2) for x in r['pos'].min(0)],'b':[round(float(x),2) for x in r['pos'].max(0)]}
    P.save('trees',{'info':info})
    for k in 'an': Image.open(O+f'tree_{k}.png').save(pk.G+f'tex/f_{k}_tree.webp',quality=86 if k=='a' else 80,method=5,**({'alpha_quality':80,'exact':True} if k=='a' else {}))
    # bark tiles go into the places of two generic barks, sheet 1 of the prop textures
    def ut(col,nor,ro=None):
        f=lambda p,m='RGB': np.asarray(Image.open(p).convert(m).resize((512,512),Image.LANCZOS)).astype(np.float32)/255
        a=f(col); q=f(nor); r=f(ro,'L') if ro else np.full((512,512),.88,np.float32); return a,np.dstack([q[...,0],q[...,1],r,np.ones((512,512),np.float32)])
    U1=S+'src/usertree1/textures/Trank_'; U2=S+'src/usertree2/textures/Bark'; own={'pine_bark':lambda: ut(U1+'basecolor.tga.png',U1+'normal.tga.png'),'bark_brown_02':lambda: ut(U2+'.png',U2+'nor.png',U2+'roug@channels=G.png')}
    L=pk.layers(); A=np.zeros((2048,2048,3),np.float32); N=np.zeros((2048,2048,4),np.float32)
    for i,n in enumerate(L[16:32]): y,x=(i//4)*512,(i%4)*512; a,q=own[n]() if n in own else pk.fin(*pk.tile_ph(n,512)); A[y:y+512,x:x+512]=a[...,:3]; N[y:y+512,x:x+512]=q
    Image.fromarray((np.clip(A,0,1)*255+.5).astype(np.uint8)).save(pk.G+'tex/p_a1.webp',quality=82,method=5); Image.fromarray((np.clip(N,0,1)*255+.5).astype(np.uint8),'RGBA').save(pk.G+'tex/p_n1.webp',quality=84,method=5,alpha_quality=60,exact=True); print('tiles',L[29],L[30])
