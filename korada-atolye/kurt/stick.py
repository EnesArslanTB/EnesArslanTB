# stick figures of the CC0 fox clips
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe')
from anim import *
from PIL import Image, ImageDraw
cl=sys.argv[2:] or ['walk','trot','run','sneak','idle','idle-alert','bite','howl','death','sleep','sit']; NF=8; W,H=230,190; im=Image.new('RGB',(W*NF,H*len(cl)),(245,245,245)); d=ImageDraw.Draw(im)
for r,c in enumerate(cl):
    s=Src(C+f'fox__animations__{c}.glb'); tt,T,Q=s.clip(30); G,P=s.glob(T,Q); n=len(tt)
    for k in range(NF):
        f=int(round(k*(n-1)/NF)) if c in('walk','trot','run','sneak') else int(round(k*(n-1)/(NF-1))); ox,oy=k*W+W*.55,(r+1)*H-14; X=lambda p:(ox+p[2]*62,oy-p[1]*92)
        d.line([k*W,oy,(k+1)*W,oy],fill=(180,180,180))
        for i in range(len(s.names)):
            p=s.par[i]
            if p<0 or s.names[i] in('root','hips','Armature'): continue
            col=(200,60,40) if s.names[i].endswith('_l') else (40,80,200) if s.names[i].endswith('_r') else (20,20,20); d.line([X(P[f,p]),X(P[f,i])],fill=col,width=2)
        d.text((k*W+4,r*H+4),f'{c} {f}/{n-1}',fill=(0,0,0))
im.save(sys.argv[1],quality=88)
