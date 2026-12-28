import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from anim import *
from PIL import Image, ImageDraw
cl=['walk','trot','run','sneak']; W,H=430,250; im=Image.new('RGB',(W*4,H*len(cl)),(250,250,250)); d=ImageDraw.Draw(im); FT=['front_leg_foot_l','front_leg_foot_r','back_leg_foot_l','back_leg_foot_r']
for r,c in enumerate(cl):
    s=Src(C+f'fox__animations__{c}.glb'); si={n:i for i,n in enumerate(s.names)}; tt,T,Q=s.clip(120); G,P=s.glob(T,Q); n=len(tt)
    for q,f in enumerate(FT):
        x0,y0=q*W,r*H; p=P[:,si[f]]; j=P[:,si[f.replace('foot','upper')]]; t2=P[:,si[f.replace('foot','tip')]]; z=p[:,2]-P[:,si['hips'],2]*0-j[:,2]; X=lambda i: x0+20+i/(n-1)*(W-40); 
        for k in range(11): d.line([X(k/10*(n-1)),y0+10,X(k/10*(n-1)),y0+H-15],fill=(225,225,225)); d.text((X(k/10*(n-1))-4,y0+H-14),f'.{k}',fill=(120,120,120))
        yy=lambda v: y0+H-20-v*260; zz=lambda v: y0+90-v*90
        for i in range(n-1): d.line([X(i),yy(p[i,1]),X(i+1),yy(p[i+1,1])],fill=(200,40,40),width=2); d.line([X(i),yy(t2[i,1]),X(i+1),yy(t2[i+1,1])],fill=(230,150,40)); d.line([X(i),zz(z[i]),X(i+1),zz(z[i+1])],fill=(40,60,200),width=2)
        d.line([x0+20,yy(0),x0+W-20,yy(0)],fill=(160,160,160)); d.line([x0+20,zz(0),x0+W-20,zz(0)],fill=(160,160,220)); d.text((x0+24,y0+2),f'{c} {f} {tt[-1]:.3f}s z {z.min():.2f}..{z.max():.2f}',fill=(0,0,0))
im.save(sys.argv[1],quality=90)
