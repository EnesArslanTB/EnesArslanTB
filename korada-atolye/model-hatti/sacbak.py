import sys,pickle; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/yk'); from kadin_sac import *; from yuz import F as FV
import time; t0=time.time(); v=sys.argv[1]; lv=int(sys.argv[2]) if len(sys.argv)>2 else 0
if v=='doku':
    C,A,Z=doku(); Image.fromarray((np.dstack([srgb(C),A])*255+.5).astype(np.uint8)).save(YK+'out/sac_a.png'); np.save(YK+'out/sac_z.npy',Z.astype(np.float16)); bg=np.array([.55,.58,.62]); q=srgb(C)*A[...,None]+bg*(1-A[...,None]); Image.fromarray((q*255).astype(np.uint8)).resize((1024,1024),Image.LANCZOS).save(YK+'sac_doku.jpg',quality=90); print('doku',round(time.time()-t0,1)); sys.exit()
from kadin_kumas import kadin; s=kadin(); h=Sac(s); P,F,U,N,O=build(h,lv); P=P*[-1,1,1]; N=N*[-1,1,1]; F=[q[::-1] for q in F]; U=[q[::-1] for q in U]; print('strands',round(time.time()-t0,1),'s; triangles',sum(len(f)-2 for f in F),'points',len(P),'low',P.min(0).round(3),'high',P.max(0).round(3)); pickle.dump((P,F,U,N,O),open(YK+f'out/sac{lv}.pkl','wb'))

if v=='kur': sys.exit()
reset(); b=s.skinpart(); ok=[b.P[f][:,1].mean()>1.40 for f in b.F]; hd=b.copy().keep(ok); bl(hd,imgmat('skin',MH+'skins/young_caucasian_female2/young_lightskinned_female_diffuse2.png',.5,sss=.12))
for p in split(s.fit('eyes','low-poly')): bl(p,imgmat('eye',MH+'eyes/materials/bluegreen_eye.png',.12))
bl(s.fit('eyebrows','eyebrow001'),imgmat('br',MH+'eyebrows/eyebrow001/eyebrow001.png',.8,True,tint=(.55,.38,.25))); bl(s.fit('eyelashes','eyelashes01'),imgmat('la',MH+'eyelashes/eyelashes01/eyelashes01.png',.8,True))
objN('hair',P,F,U,N,imgmat('ha',YK+'out/sac_a.png',.52,True)); V={'on':((0,1.68,.95,80),(38,1.68,.95,80)),'ar':((90,1.68,.95,80),(180,1.68,.95,80)),'sag':((-38,1.68,.95,80),(-90,1.68,.95,80))}[sys.argv[3] if len(sys.argv)>3 else 'on']; show('sac_'+(sys.argv[3] if len(sys.argv)>3 else 'on'),None,V,500,520,14); print('done',round(time.time()-t0,1))
