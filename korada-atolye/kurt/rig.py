# skeleton of the new wolf (names after the CC0 fox rig) and skin weights
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); import numpy as np
BN=[('root',None,(0,0,0)),('hips','root',(0,.640,-.262)),('spine_1','hips',(0,.655,-.125)),('spine_2','spine_1',(0,.660,.030)),('spine_3','spine_2',(0,.665,.190)),('spine_4','spine_3',(0,.712,.315)),('spine_5','spine_4',(0,.770,.395)),('head','spine_5',(0,.822,.470)),('mouth','head',(0,.712,.548)),
 ('ear_l','head',(.070,.878,.532)),('ear_r','head',(-.070,.878,.532)),('tail_1','hips',(0,.640,-.318)),('tail_2','tail_1',(0,.595,-.392)),('tail_3','tail_2',(0,.505,-.472)),('tail_4','tail_3',(0,.385,-.535))]
for s,q in((1,'l'),(-1,'r')):
    BN+=[(f'front_leg_shoulder_{q}','spine_3',(.048*s,.715,.225)),(f'front_leg_upper_{q}',f'front_leg_shoulder_{q}',(.085*s,.560,.345)),(f'front_leg_lower_{q}',f'front_leg_upper_{q}',(.088*s,.425,.262)),(f'front_leg_ankle_{q}',f'front_leg_lower_{q}',(.089*s,.150,.285)),(f'front_leg_foot_{q}',f'front_leg_ankle_{q}',(.091*s,.046,.310)),
         (f'back_leg_upper_{q}','hips',(.082*s,.600,-.262)),(f'back_leg_lower_{q}',f'back_leg_upper_{q}',(.098*s,.375,-.205)),(f'back_leg_ankle_{q}',f'back_leg_lower_{q}',(.088*s,.188,-.405)),(f'back_leg_foot_{q}',f'back_leg_ankle_{q}',(.089*s,.048,-.388))]
names=[b[0] for b in BN]; par=[-1 if b[1] is None else names.index(b[1]) for b in BN]; J=np.array([b[2] for b in BN],float)
TIP={'head':(0,.74,.66),'mouth':(0,.672,.640),'ear_l':(.092,.945,.545),'ear_r':(-.092,.945,.545),'tail_4':(0,.250,-.582),'hips':(0,.655,-.125),'spine_1':(0,.660,.030),'spine_2':(0,.665,.190),'spine_3':(0,.712,.315),'spine_4':(0,.770,.395),'spine_5':(0,.822,.470),'root':(0,.12,0)}
for s,q in((1,'l'),(-1,'r')): TIP[f'front_leg_foot_{q}']=(.092*s,.012,.372); TIP[f'back_leg_foot_{q}']=(.090*s,.012,-.335)
def tail_of(i):
    if names[i] in TIP: return np.array(TIP[names[i]],float)
    k=[c for c,p in enumerate(par) if p==i]; return J[k[0]]
if __name__=='__main__':
    from ortho import *; z=np.load(sys.argv[1]); P,F=z['P'],z['F']; pt={n:J[i] for i,n in enumerate(names) if not n.endswith('_r')}; pt.update({n+' .':np.array(t) for n,t in TIP.items() if not n.endswith('_r')})
    sheet([view(P,F,'left',(-.62,.72,0,.98),1150,pts=pt),view(P,F,'front',(-.22,.22,0,.98),1150,pts=pt)],sys.argv[2],2)
