import sys,glob,os
from PIL import Image, ImageDraw, ImageFont
S='/tmp/claude-0/s/501060920150/scratchpad/'; MH=S+'src/mh/'
L=[]
for d in ('clothes','hair','eyebrows','skins'):
    for f in sorted(glob.glob(MH+d+'/*/*.thumb')): L.append((os.path.basename(f)[:-6],f))
W=128; n=14; im=Image.new('RGB',(n*W,((len(L)+n-1)//n)*(W+14)),(30,30,30)); dr=ImageDraw.Draw(im); F=ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf',10)
for i,(t,f) in enumerate(L):
    a=Image.open(f).convert('RGBA'); a.thumbnail((W,W)); b=Image.new('RGBA',(W,W),(90,90,90,255)); b.paste(a,(0,0),a); im.paste(b.convert('RGB'),((i%n)*W,(i//n)*(W+14))); dr.text(((i%n)*W+2,(i//n)*(W+14)+W),t[:24],font=F,fill=(255,255,255))
im.save(S+'prev/fk_thumbs.jpg',quality=85); print(len(L),im.size)
