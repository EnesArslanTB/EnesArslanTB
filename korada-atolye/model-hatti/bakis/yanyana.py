# old and new side by side with captions: python yanyana.py <out> old1 new1 [old2 new2 ...]
import sys,glob; from PIL import Image,ImageDraw,ImageFont
D='/tmp/claude-0/s/501060920150/scratchpad/yk/'; q=sys.argv[2:]; R=[[Image.open(D+a+'.jpg').convert('RGB') for a in q[i:i+2]] for i in range(0,len(q),2)]; F=ImageFont.truetype([p for p in glob.glob('/usr/share/fonts/**/*.ttf',recursive=True) if 'DejaVuSans-Bold.ttf' in p or 'LiberationSans-Bold.ttf' in p][0],34); w=R[0][0].width; hs=[int(r[0].height*w/r[0].width) for r in R]; im=Image.new('RGB',(2*w+20,70+sum(hs)+20*(len(R)-1)),(32,36,34)); d=ImageDraw.Draw(im); y=70
for i,t in enumerate(('ESKİ','YENİ')): d.text((i*(w+20)+w/2-d.textlength(t,font=F)/2,16),t,font=F,fill=(240,240,232))
for r,h in zip(R,hs):
    for i,a in enumerate(r): im.paste(a.resize((w,h),Image.LANCZOS),(i*(w+20),y))
    y+=h+20
im.save(D+sys.argv[1]+'.jpg',quality=92); print(im.size)
