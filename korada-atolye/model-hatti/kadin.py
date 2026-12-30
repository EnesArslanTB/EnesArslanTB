# the castaway: MakeHuman (CC0) woman brought to the measures the movements are tuned for. Own shape, own joints, nothing from any other model
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from folkbase import *
from scipy.spatial.transform import Rotation as Rt
T_='macrodetails/'; EX_='expression/units/caucasian/'; YK=S+'yk/'
def both(n,w): return [(n.replace('*',d),w) for d in 'lr']
BODY=[(T_+'universal-female-young-averagemuscle-averageweight',.70),(T_+'universal-female-young-maxmuscle-averageweight',.20),(T_+'universal-female-young-averagemuscle-minweight',.10),(T_+'caucasian-female-young',1.),(T_+'proportions/female-young-averagemuscle-averageweight-idealproportions',.6),(T_+'height/female-young-averagemuscle-averageweight-maxheight',.3),('torso/measure-waist-circ-decr',.25),('stomach/stomach-tone-incr',.4)]
FACE_T=[('head/head-oval',.35),('head/head-fat-decr',.15),('chin/chin-triangle',.25),('chin/chin-width-decr',.25),('chin/chin-prominent-incr',.1),*both('cheek/*-cheek-bones-incr',.25),('nose/nose-scale-horiz-decr',.3),('nose/nose-point-width-decr',.25),('nose/nose-point-up',.2),('nose/nose-volume-decr',.2),*both('eyes/*-eye-scale-incr',.35),*both('eyes/*-eye-corner2-up',.15),('mouth/mouth-lowerlip-volume-incr',.35),('mouth/mouth-upperlip-volume-incr',.3),('mouth/mouth-scale-horiz-decr',.1),('forehead/forehead-temple-decr',.1)]
K0=.9543  # MakeHuman metres -> the height of the game's people
# joints of the finished figure (metres, y up, facing +z); fingers follow from the hand
JT={'Root':(0,0,0),'pelvis':(0,1.040,-.020),'spine_01':(0,1.135,-.030),'spine_02':(0,1.250,-.040),'spine_03':(0,1.380,-.050),'neck_01':(0,1.525,-.062),'head':(0,1.604,-.050),'clavicle':(.055,1.505,-.062),'upperarm':(.163,1.470,-.064),'lowerarm':(.408,1.340,-.080),'hand':(.640,1.228,-.038),'thigh':(.105,.984,-.021),'calf':(.106,.503,-.038),'foot':(.125,.090,-.042),'ball':(.132,.012,.074)}
def seg(a,b,c,d,r=1.,ref=None):  # affine that carries the bone a->b onto c->d: least turn, stretched along the bone, r across it
    a,b,c,d=[np.asarray(x,float) for x in(a,b,c,d)]; u=nrm(b-a); v=nrm(d-c); k=np.linalg.norm(d-c)/np.linalg.norm(b-a); w=np.cross(u,v); s=np.linalg.norm(w); R=np.eye(3) if s<1e-9 else Rt.from_rotvec(w/s*np.arctan2(s,u@v)).as_matrix(); M=R@(np.eye(3)*r+np.outer(u,u)*(k-r)); return np.c_[M,c-M@a]
class Kadin(Man):
    def __init__(s,targets=None,head=1.03,hand=1.04):
        super().__init__(targets or BODY+FACE_T); s.P=s.P*K0; s.J=s.J*K0; s.T=s.T*K0; n=s.names; s.J0=s.J.copy(); s.T0=s.T.copy(); g=lambda q: s.J0[n.index(q)]; A={}; dy=JT['thigh'][1]-g('thigh_l')[1]; s.dy=dy
        z0,z1=JT['thigh'][2]-g('thigh_l')[2],JT['upperarm'][2]-g('upperarm_l')[2]; h0,h1=g('thigh_l')[1],g('upperarm_l')[1]; sh=(z1-z0)/(h1-h0); To=np.array([[1.,0,0,0],[0,1,0,dy-.002],[0,sh,1,z0-sh*h0]])  # trunk: lifted by the longer legs, held a little straighter
        for q in('Root','pelvis','spine_01','spine_02','spine_03'): A[q]=To
        ap=lambda M,p: M[:,:3]@np.asarray(p)+M[:,3]
        c0=np.array([0,1.530,.02]); H=np.eye(3)*head; A['head']=np.c_[H,np.array([0,1.587,.02*head-.088])-H@c0]; hd=ap(A['head'],g('head')); nk=ap(To,g('neck_01')); A['neck_01']=seg(g('neck_01'),g('head'),nk,hd,.97)
        for d,sg in(('l',1.),('r',-1.)):
            t=lambda q: np.array(JT[q])*[sg,1,1]; cl=ap(To,g('clavicle_'+d)); A['clavicle_'+d]=seg(g('clavicle_'+d),g('upperarm_'+d),cl,t('upperarm')); A['upperarm_'+d]=seg(g('upperarm_'+d),g('lowerarm_'+d),t('upperarm'),t('lowerarm'),.98); A['lowerarm_'+d]=seg(g('lowerarm_'+d),g('hand_'+d),t('lowerarm'),t('hand'),1.); 
            w=g('hand_'+d); m=(g('middle_01_'+d)+g('ring_01_'+d)+g('index_01_'+d))/3; fwd=nrm(t('hand')-t('lowerarm')); fwd=nrm(fwd+np.array([0,-.16,.03])); M=seg(w,m,t('hand'),t('hand')+fwd*np.linalg.norm(m-w)*hand,hand); A['hand_'+d]=M
            for f in('index','middle','ring','pinky','thumb'):
                for k in '123': A[f'{f}_0{k}_{d}']=M
            A['thigh_'+d]=seg(g('thigh_'+d),g('calf_'+d),t('thigh'),t('calf'),1.02); A['calf_'+d]=seg(g('calf_'+d),g('foot_'+d),t('calf'),t('foot'),1.); a,b=g('foot_'+d),g('ball_'+d); yaw=math.atan2(sg*.10,1)-math.atan2(b[0]-a[0],b[2]-a[2]); F=Rt.from_rotvec([0,yaw,0]).as_matrix()*1.02; A['foot_'+d]=np.c_[F,t('foot')-F@a]; A['ball_'+d]=A['foot_'+d]
        s.A=np.array([A[q] for q in n]); s.MW=s.W.copy(); s.V0=s.P.copy(); s.P=s.warp(s.P,s.W); s.J=np.array([ap(s.A[i],s.J0[i]) for i in range(len(n))]); s.T=np.array([ap(s.A[i],s.T0[i]) for i in range(len(n))])
        for q,p in JT.items():
            for m,sg in(((q,0.),) if q in n else ((q+'_l',1.),(q+'_r',-1.))): s.J[n.index(m)]=np.array(p)*([1,1,1] if sg==0 else [sg,1,1])
        s.W=s.reweight(s.P,s.W)
    def warp(s,P,W): return np.einsum('vb,bij,vj->vi',W,s.A[:,:,:3],P)+W@s.A[:,:,3]
    def reweight(s,P,W):  # the trunk bends at its own joints: weights by height, the limbs keep theirs
        n=s.names; ix=[n.index(q) for q in('pelvis','spine_01','spine_02','spine_03','neck_01','head')]; W=W.copy(); W[:,ix[0]]+=W[:,0]; W[:,0]=0; t=W[:,ix].sum(1); y=P[:,1]+.35*np.clip(-.03-P[:,2],-.12,.12)*ss(1.42,1.56,P[:,1]); c=[1.085,1.195,1.315,1.505,1.598]; b=[.045,.05,.055,.030,.022]; k=[ss(a-w,a+w,y) for a,w in zip(c,b)]; hw=W[:,ix[5]]/np.maximum(t,1e-9); k[4]=np.maximum(k[4],ss(.75,.98,hw)*(y>1.55)); q=np.stack([1-k[0],k[0]*(1-k[1]),k[0]*k[1]*(1-k[2]),k[0]*k[1]*k[2]*(1-k[3]),k[0]*k[1]*k[2]*k[3]*(1-k[4]),k[0]*k[1]*k[2]*k[3]*k[4]],1); W[:,ix]=q*t[:,None]; return W/np.maximum(W.sum(1,keepdims=True),1e-9)
    def fit(s,kind,name):  # hair, eyes and shoes in MakeHuman's own space first, then through the same change of measures
        p=super().fit(kind,name); p.M=p.W.copy(); p.P=s.warp(p.P*K0,p.W); p.W=s.reweight(p.P,p.W); return p
    def skinpart(s,ok=None): return super().skinpart(ok)
def show(name,obs,views,w=480,h=520,samples=24,sun=2.6):  # obs already in the scene
    ims=[]
    for i,(yaw,cy,dist,lens,*r) in enumerate(views):
        y=math.radians(yaw); c0=np.array([r[0] if r else 0,cy,r[1] if len(r)>1 else 0.]); e=c0+np.array([math.sin(y),r[2] if len(r)>2 else .04,math.cos(y)])*dist; cam_look((e[0],-e[2],e[1]),(c0[0],-c0[2],c0[1]),lens=lens); q=f'{YK}_{name}{os.getpid()}_{i}.png'; render(q,w,h,samples=samples,sunrot=(.75,.15,.5),sky=(.7,.74,.8) if i==0 else None,sun=sun if i==0 else 0); ims.append(Image.open(q).convert('RGB')); os.remove(q)
    o=Image.new('RGB',(w*len(ims),h)); [o.paste(im,(i*w,0)) for i,im in enumerate(ims)]; o.save(YK+name+'.jpg',quality=92)
def imgmat(name,path,rough=.6,alpha=False,sss=0.,tint=None):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(path); t.image.alpha_mode='CHANNEL_PACKED'; out=t.outputs[0]
    if tint: x=nt.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; nt.links.new(out,x.inputs[6]); x.inputs[7].default_value=(*tint,1); out=x.outputs[2]
    nt.links.new(out,b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough
    if sss: b.inputs['Subsurface Weight'].default_value=sss; b.inputs['Subsurface Radius'].default_value=(.012,.004,.002); b.inputs['Subsurface Scale'].default_value=.6
    if alpha: nt.links.new(t.outputs[1],b.inputs['Alpha'])
    return m
def bl(p,mat,smooth=True):  # Part -> blender object
    me=bpy.data.meshes.new(p.name or 'p'); me.from_pydata([(a[0],-a[2],a[1]) for a in p.P],[],p.F); l=me.uv_layers.new(name='uv'); l.data.foreach_set('uv',np.concatenate(p.U).astype(np.float32).ravel()); o=bpy.data.objects.new(p.name or 'p',me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat); me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool)); me.update(); return o
