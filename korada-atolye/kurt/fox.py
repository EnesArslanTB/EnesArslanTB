import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
from scipy.spatial.transform import Rotation as Ro
k=.61
for c in('walk','trot','run','sneak','idle','idle-alert','bite','howl','death','sleep','sit'):
    s=Src(C+f'fox__animations__{c}.glb'); si={n:i for i,n in enumerate(s.names)}; R0,P0=s.rest(); tt,T,Q=s.clip(60); G,P=s.glob(T,Q); dt=tt[1]-tt[0]; print('==',c,'dur',round(tt[-1],3))
    rel=lambda a,b: Ro.from_quat(qmul(qinv(qmul(G[:,si[b]],np.repeat(qinv(R0[si[b]])[None],len(tt),0))),qmul(G[:,si[a]],np.repeat(qinv(R0[si[a]])[None],len(tt),0)))).as_euler('xyz',degrees=True)
    m=rel('mouth','nose'); print('  mouth about x',m[:,0].min().round(1),m[:,0].max().round(1),'others',np.abs(m[:,1:]).max().round(1)); m=rel('nose','head'); print('  nose vs head',np.abs(m).max(0).round(1)); m=rel('ear_1_l','nose'); print('  ear',m.min(0).round(1),m.max(0).round(1))
    if c in('walk','trot','run','sneak','idle'):
        for f in('front_leg_foot_l','front_leg_foot_r','back_leg_foot_l','back_leg_foot_r'):
            p=P[:,si[f]]; j=P[:,si[f.replace('foot','upper')]]; lo=p[:,1]<p[:,1].min()+.02; v=np.gradient(p[:,2],dt); print('  ',f,'y',p[:,1].min().round(3),p[:,1].max().round(3),'z rel joint',(p-j)[:,2].min().round(3),(p-j)[:,2].max().round(3),'stance share',lo.mean().round(2),'speed in stance',np.percentile(-v[lo],[5,50,95]).round(2),'scaled',(np.median(-v[lo])*k).round(2),'x',p[:,0].min().round(3),p[:,0].max().round(3))
