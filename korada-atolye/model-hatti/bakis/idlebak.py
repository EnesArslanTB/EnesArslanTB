import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
S='/tmp/claude-0/s/501060920150/scratchpad/'; D=np.load(S+'yk/out/hero.npz',allow_pickle=True); O=np.load(S+'out/char/hero.npz',allow_pickle=True); n=[str(x) for x in D['names']]; par=list(D['par']); K={'eski':(O['J'],np.load(S+'out/char/hero_clips.npz'),'idle'),'a':(D['J'],np.load(S+'yk/out/klip0.npz'),'idle-a'),'subtle':(D['J'],np.load(S+'yk/out/klip0.npz'),'idle-subtle')}
from scipy.spatial.transform import Rotation as R
for k,(J,c,m) in K.items():
    q=nrm(c['q_'+m].astype(float)); h=c['h_'+m].astype(float); Ps=[];Gs=[]
    for f in range(len(q)): g,p=fk(par,J,q[f],h[f]); Ps.append(p); Gs.append(g)
    P=np.array(Ps); G=np.array(Gs); I=n.index; print(f'== {k}: {len(q)} frames at {float(c["f_"+m]):.1f}/s = {len(q)/float(c["f_"+m]):.1f} s; hip y {h[:,1].min():.3f}..{h[:,1].max():.3f} x sway {np.ptp(h[:,0]):.3f} z sway {np.ptp(h[:,2]):.3f}')
    for b in('hand_l','hand_r','lowerarm_l','lowerarm_r','foot_l','foot_r','ball_l','ball_r','head','clavicle_l','spine_03'): print(f'   {b:11s} mean',P[:,I(b)].mean(0).round(3),'range',np.ptp(P[:,I(b)],axis=0).round(3))
    for b in('pelvis','spine_01','spine_02','spine_03','neck_01','head','upperarm_l','upperarm_r','lowerarm_l','lowerarm_r','hand_l','hand_r','thigh_l','thigh_r','calf_l','calf_r','foot_l','foot_r','index_02_l','thumb_02_l'): e=R.from_quat(G[:,I(b)]).as_euler('yxz',degrees=True); print(f'   {b:11s} yaw/pitch/roll mean',e.mean(0).round(1),'range',np.ptp(e,axis=0).round(1))
