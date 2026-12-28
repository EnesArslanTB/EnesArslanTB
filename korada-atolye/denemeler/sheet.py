import sys
from PIL import Image, ImageDraw
out=sys.argv[1]; cols=int(sys.argv[2]); w=int(sys.argv[3]); fs=sys.argv[4:]
ims=[]
for f in fs:
    try: im=Image.open(f).convert('RGB')
    except Exception as e: print(f,e); continue
    im=im.resize((w,max(1,round(im.height*w/im.width)))); d=ImageDraw.Draw(im); d.rectangle((0,0,9*len(f.split('/')[-1])+4,14),fill=(0,0,0)); d.text((3,1),f.split('/')[-1],fill=(255,255,0)); ims.append(im)
rows=[ims[i:i+cols] for i in range(0,len(ims),cols)]; H=sum(max(i.height for i in r) for r in rows)
S=Image.new('RGB',(w*cols,H)); y=0
for r in rows:
    x=0
    for i in r: S.paste(i,(x,y)); x+=w
    y+=max(i.height for i in r)
S.save(out,quality=85); print(S.size)
