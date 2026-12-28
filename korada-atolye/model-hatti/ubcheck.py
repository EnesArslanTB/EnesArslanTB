from ufbx import *
u=U(S+'src/userbear/inner/04_Bear.fbx','bear'); V=u.bind(); W=weights(u,V)
G=[];lab=[]
for a,fr in(('run_fast',(1,4,7,10,13,16)),('attack_02',(1,12,20,26,34,45)),('butting_heads',(1,12,20,26,34,45)),('attack_01',(1,8,14,18,24,30))):
    g=u.frames(a,fr); G+=list(g); lab+=[f'{a[:6]}{f}' for f in fr]
strip(u,V,W,G,lab,S+'prev/ubc.jpg',cols=6,s=230)
ix=u.names.index
for a in('stand_pose','run_fast','attack_02','butting_heads'):
    x0,x1=u.acts[a].frame_range; g=u.frames(a,np.linspace(x0,x1,8)); 
    for b,p in(('Bip01 Neck','Bip01 Spine1'),('Bip01 Head','Bip01 Neck'),('Bip01 Ponytail1','Bip01 Head'),('Bip01 L Forearm','Bip01 L UpperArm'),('Bip01 L UpperArm','Bip01 L Clavicle')):
        d=np.linalg.norm(g[:,ix(b),:3,3]-g[:,ix(p),:3,3],axis=1)*53.1; r=np.linalg.norm(u.rest[ix(b)][:3,3]-u.rest[ix(p)][:3,3])*53.1; print(a,b,'rest',round(r,3),'anim',d.round(3)[:8])
