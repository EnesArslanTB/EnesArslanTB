import sys
from PIL import Image, ImageDraw, ImageFont
S='/tmp/claude-0/s/501060920150/scratchpad/'; MH=S+'src/mh/'
out=sys.argv[1]; W=int(sys.argv[2]); n=int(sys.argv[3]); L=sys.argv[4:]; F=ImageFont.truetype('/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf',13)
im=Image.new('RGB',(n*W,((len(L)+n-1)//n)*(W+16)),(30,30,30)); dr=ImageDraw.Draw(im)
for i,f in enumerate(L):
    a=Image.open(MH+f).convert('RGBA'); sz=a.size; a.thumbnail((W,W)); b=Image.new('RGBA',a.size,(255,0,255,255)); b.paste(a,(0,0),a); im.paste(b.convert('RGB'),((i%n)*W,(i//n)*(W+16))); dr.text(((i%n)*W+2,(i//n)*(W+16)+W),f.split('/')[-1][:40]+f' {sz}',font=F,fill=(255,255,255))
im.save(S+'prev/'+out,quality=88); print(im.size)
