# all movements on the castaway's own joints, straight from the free Mesh2Motion clips; the quiet standing is built here from the free "idle" clips
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
HC_="walk walk-cautious walk-backwards jog sprint strafe-left strafe-right crouch-idle crouch-walk rifle-idle rifle-fire rifle-reload rifle-walk rifle-run pistol-idle-aim pistol-shoot pistol-reload pistol-walk idle-torch idle-lantern hit-chest death-a death-b sit-ground-idle sleeping chop-tree mining grenade-throw one-hand-slash-combo sword-regular-a two-handed-horizontal-swing interact hammering spear-thrust pick-up jump-air swim-fwd swim-idle climb-ladder".split()
OUT=S+'yk/out/'
def thinf(L,h,tt,n):  # at most n frames
    if len(L)<=n: return L,h,tt
    i=np.round(np.linspace(0,len(L)-1,n)).astype(int); return L[i],h[i],tt[i]
if __name__=='__main__':
    d=np.load(OUT+'hero.npz',allow_pickle=True); names=[str(x) for x in d['names']]; rt=Retarget(names,list(d['par']),d['J'],d['T']); o=np.load(S+'out/char/hero_clips.npz'); print(len(HC_))
    for c in HC_+['idle-a','idle-subtle']:
        p=C+f'human__animations__{c}.glb'; print(c,os.path.exists(p),o['q_'+c].shape if 'q_'+c in o.files else '',o['f_'+c] if 'q_'+c in o.files else '')
    out={}
    for c in HC_+['idle-a','idle-subtle']:
        slow='idle' in c or c=='sleeping'; tt,L,h=rt.run(C+f'human__animations__{c}.glb',15 if slow else 24)
        if slow and len(L)>60: st=len(L)//60+1; L=L[::st]; h=h[::st]
        out['q_'+c]=np.round(L*32767).astype(np.int16); out['h_'+c]=h.astype(np.float32); out['f_'+c]=np.float32((len(L)-1)/tt[-1])
        if 'q_'+c in o.files:
            a=nrm(out['q_'+c].astype(float)); b=nrm(o['q_'+c].astype(float)); w=2*np.degrees(np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1))); 
            if w[:,1:].max()>9: print(c,'largest turn between old and new',w.max(0).max().round(1),names[w.max(0).argmax()],'mean',w.mean().round(2))
    np.savez_compressed(S+'yk/out/klip0.npz',**out); print('done',len(out)//3)
