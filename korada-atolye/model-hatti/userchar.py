# the person's own character (RTC7d.fbx) -> skinned game mesh, retargeted clips, first person arms
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from blc import *; from anim import *
from raider import arrays_id
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
from scipy.spatial.transform import Rotation as Rt
FBX=[a for a in sys.argv if a.endswith('.fbx')][0]; U=S+'src/user/'; OUT=S+'out/char/'
CM=np.array([[-1,0,0],[0,0,1],[0,1,0.]])   # blender world -> game (x right.. y up, facing +z)
MAP={'Hips':'pelvis','Spine':'spine_01','Spine1':'spine_02','Spine2':'spine_03','Neck':'neck_01','Head':'head'}
for a,b in(('Left','l'),('Right','r')):
    MAP.update({a+'Shoulder':'clavicle_'+b,a+'Arm':'upperarm_'+b,a+'ForeArm':'lowerarm_'+b,a+'Hand':'hand_'+b,a+'UpLeg':'thigh_'+b,a+'Leg':'calf_'+b,a+'Foot':'foot_'+b,a+'ToeBase':'ball_'+b})
    for f in('Thumb','Index','Middle','Ring','Pinky'): MAP.update({f'{a}Hand{f}{k}':f'{f.lower()}_0{k}_{b}' for k in(1,2,3)})
def loadfbx():
    reset(); bpy.ops.import_scene.fbx(filepath=FBX); arm=bpy.data.objects['Armature']; mw=np.array(arm.matrix_world); names=['Root'];par=[-1];J=[np.zeros(3)];T=[np.array([0,.1,0])]; src=[None]
    for b in arm.data.bones:
        k=b.name.split(':')[1]
        if k not in MAP: continue
        p=b.parent; names.append(MAP[k]); par.append(names.index(MAP[p.name.split(':')[1]]) if p else 0); g=lambda v: CM@((mw@np.array([*v,1]))[:3]); J.append(g(b.head_local)); T.append(g(b.tail_local)); src.append(b.name)
    return arm,names,par,np.array(J),np.array(T),src
LAY={'set_1':0,'cloth':1,'hair':2}
def body():
    arm,names,par,J,T,src=loadfbx(); arm.data.pose_position='REST'; bpy.context.view_layer.update(); obs=[]
    for o in [o for o in bpy.data.objects if o.type=='MESH' and len(o.data.vertices)]:
        m=np.array(o.matrix_world); v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); v=v.reshape(-1,3)@m[:3,:3].T+m[:3,3]; lay=LAY[o.data.materials[0].name[:5]]
        if not o.vertex_groups: g=o.vertex_groups.new(name='mixamorig:Head'); g.add(list(range(len(v))),1.,'REPLACE')
        for md in list(o.modifiers): o.modifiers.remove(md)
        o.parent=None; o.matrix_world=Matrix.Identity(4); flip=np.linalg.det(m[:3,:3])<0; o.data.vertices.foreach_set('co',v.ravel()); 
        if flip: o.data.flip_normals()
        o.data.materials.clear(); [o.data.materials.append(bpy.data.materials.get(f'L{l}') or bpy.data.materials.new(f'L{l}')) for l in range(3)]; o.data.polygons.foreach_set('material_index',np.full(len(o.data.polygons),lay,np.int32)); o.data.update(); obs.append(o)
    hair=[o for o in obs if o.name=='5.004'][0]; rest=[o for o in obs if o is not hair]; r={}; NB=len(names); o=join(rest)
    def ex(o,k):
        gi=[]
        for g in o.vertex_groups: n=g.name.split(':')[-1]; gi.append(names.index(MAP[n]) if n in MAP else names.index(MAP.get(n[:-1]+'3',MAP['Head'] if 'Head' in n else 'pelvis')) if n[:-1]+'3' in MAP or 'Head' in n else 0)
        me=o.data; W=np.zeros((len(me.vertices),NB),np.float32)
        for v in me.vertices:
            for g in v.groups: W[v.index,gi[g.group]]+=g.weight
        d=arrays_id(o); rot=lambda a: np.stack([-a[:,0],a[:,1],-a[:,2]],1); w=W[d['vid']]; bad=w.sum(1)<1e-4; w[bad,names.index('spine_03')]=1; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-6); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); lay=np.zeros(len(d['pos']),np.uint8); lay[d['idx'].reshape(-1,3).ravel()]=np.repeat(d['mat'],3)
        return dict(pos=rot(d['pos']),nrm=rot(d['nrm']),uv=d['uv'],idx=d['idx'],lay=lay,ji=top.astype(np.uint8),jw=q.astype(np.uint8)),int(bad.sum())
    for k,(tb,th) in enumerate(((10**9,10**9),(7000,3200),(1800,500))):
        decimate(o,tb); decimate(hair,th); a,b1=ex(o,k); h,b2=ex(hair,k); n=len(a['pos']); m={q:np.concatenate([a[q],h[q]+(n if q=='idx' else 0)]) for q in a}; m['idx']=m['idx'].astype(np.uint32); r.update({q+str(k):v for q,v in m.items()}); r[f'nb{k}']=len(a['idx']); print('lod',k,len(m['idx'])//3,'unweighted',b1,b2)
    np.savez_compressed(OUT+'hero.npz',**r,names=np.array(names),par=np.array(par),J=J,T=T); print('height',r['pos0'].max(0).round(3),r['pos0'].min(0).round(3))
def tex():
    rd=lambda n,s: np.asarray(Image.open(U+n+'.webp').convert('RGB').resize((s,s),Image.LANCZOS)).astype(np.float32)/255; sv=lambda a,n: Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUT+n)
    for l,(c,n,ro,me) in enumerate((('2','5','6','7'),('9','1','4','8'))):
        A=rd(c,2048); sv(np.dstack([A,np.ones(A.shape[:2])]),f'hero{l}_a.png'); q=rd(n,1024); sv(np.dstack([q[...,0],q[...,1],rd(ro,1024)[...,0],1-.5*rd(me,1024)[...,0]]),f'hero{l}_n.png')
    im=Image.open(U+'3.webp').convert('RGBA'); print('hair',im.size); a=np.asarray(im.resize((2048,2048),Image.LANCZOS)).astype(np.float32)/255; al=a[...,3]; ix=distance_transform_edt(al<.6,return_distances=False,return_indices=True); rgb=a[...,:3][ix[0],ix[1]]; rgb=gaussian_filter(rgb,(0,3,0))*.35+rgb*.65; sv(np.dstack([rgb*1.25,al]),'hero2_a.png')
    l=np.asarray(Image.fromarray((al*255).astype(np.uint8)).resize((1024,1024))).astype(np.float32)/255; gy=np.gradient(gaussian_filter(l,1.2),axis=0); sv(np.dstack([np.full_like(l,.5),np.clip(.5+gy*1.6,.1,.9),np.full_like(l,.42),np.ones_like(l)]),'hero2_n.png')
HC_="walk walk-cautious walk-backwards jog sprint strafe-left strafe-right crouch-idle crouch-walk rifle-idle rifle-fire rifle-reload rifle-walk rifle-run pistol-idle-aim pistol-shoot pistol-reload pistol-walk idle-torch idle-lantern hit-chest death-a death-b sit-ground-idle sleeping chop-tree mining grenade-throw one-hand-slash-combo sword-regular-a two-handed-horizontal-swing interact hammering spear-thrust pick-up jump-air swim-fwd swim-idle climb-ladder".split()
def clips():
    d=np.load(OUT+'hero.npz'); names=[str(x) for x in d['names']]; par=list(d['par']); J=d['J']; out={}; rt=Retarget(names,par,J,d['T'])
    for c in HC_:
        p=C+f'human__animations__{c}.glb'
        if not os.path.exists(p): print('missing',c); continue
        slow='idle' in c or c=='sleeping'; tt,L,h=rt.run(p,15 if slow else 24)
        if slow and len(L)>60: st=len(L)//60+1; L=L[::st]; h=h[::st]
        out['q_'+c]=np.round(L*32767).astype(np.int16); out['h_'+c]=h.astype(np.float32); out['f_'+c]=np.float32((len(L)-1)/tt[-1])
    # the idle that came with the model
    arm,nm,pr,J2,T2,src=loadfbx(); sc=bpy.context.scene; mw=np.array(arm.matrix_world); mw3=mw[:3,:3]/np.linalg.norm(mw[:3,:3],axis=0); rest=[np.eye(3) if s is None else mw3@np.array(arm.data.bones[s].matrix_local)[:3,:3] for s in src]; Ls=[];Hs=[]; Y=np.diag([-1,1,-1.])
    for f in range(1,661,5):
        sc.frame_set(f); G=[]
        for i,s in enumerate(src):
            if s is None: G.append(np.array([0,0,0,1.])); continue
            m=mw3@np.array(arm.pose.bones[s].matrix)[:3,:3]; m/=np.linalg.norm(m,axis=0); R=Y@CM@(m@np.linalg.inv(rest[i]/np.linalg.norm(rest[i],axis=0)))@CM.T; G.append(m2q(R))
        G=np.array(G); Ls.append([G[i] if par[i]<0 else qmul(qinv(G[par[i]]),G[i]) for i in range(len(G))]); p=(mw@np.array([*arm.pose.bones[src[1]].head,1]))[:3]; Hs.append(Y@CM@p)
    L=quatfix(nrm(np.array(Ls))); H=np.array(Hs); print('own idle hip',H[0].round(3),'rest',J[1].round(3),'sway',np.ptp(H,axis=0).round(3)); H[:,[0,2]]+=J[1][[0,2]]-H[:,[0,2]].mean(0); out['q_idle']=np.round(L*32767).astype(np.int16); out['h_idle']=H.astype(np.float32); out['f_idle']=np.float32(12.)
    np.savez_compressed(OUT+'hero_clips.npz',**out); print('clips',len([k for k in out if k[0]=='q']),'frames',sum(len(v) for k,v in out.items() if k[0]=='q'),os.path.getsize(OUT+'hero_clips.npz'))
if __name__=='__main__':
    a=sys.argv
    if 'body' in a: body()
    if 'tex' in a: tex()
    if 'clips' in a: clips()
