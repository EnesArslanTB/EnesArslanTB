import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
H="idle-a idle-subtle idle-lantern idle-torch walk walk-cautious walk-backwards jog sprint strafe-left strafe-right crouch-idle crouch-walk rifle-idle rifle-fire rifle-reload rifle-walk rifle-run pistol-idle-aim pistol-shoot pistol-reload pistol-walk hit-chest hit-head death-a death-b death-c death-d sit-ground-idle sleeping chop-tree grenade-throw one-hand-slash-combo sword-regular-a two-handed-horizontal-swing interact shiver hammering spear-thrust".split()
d=np.load(S+'out/char/raider_a.npz'); names=[str(x) for x in d['names']]; rt=Retarget(names,list(d['par']),d['J'],d['T']); out={}
for c in H:
    p=C+f'human__animations__{c}.glb'
    if not os.path.exists(p): print('missing',c); continue
    fps=15 if c in('idle-a','idle-subtle','idle-lantern','idle-torch','sit-ground-idle','sleeping','crouch-idle','rifle-idle','pistol-idle-aim','shiver') else 24
    tt,L,h=rt.run(p,fps); 
    if c in('idle-a','idle-subtle','idle-lantern','idle-torch','sit-ground-idle','sleeping') and len(L)>75: st=len(L)//75+1; L=L[::st]; h=h[::st]; fps=fps/st
    out['q_'+c]=np.round(L*32767).astype(np.int16); out['h_'+c]=h.astype(np.float32); out['f_'+c]=np.float32((len(L)-1)/tt[-1]); print(c,len(L),round(float(tt[-1]),2),'travel',(h[-1]-h[0]).round(2).tolist())
np.savez_compressed(S+'out/char/human_clips.npz',**out)
