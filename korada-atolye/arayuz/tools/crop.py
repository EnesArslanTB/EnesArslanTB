import sys; from PIL import Image
o=sys.argv[1]; k=int(sys.argv[2]); x,y,w,h=map(int,sys.argv[3:7]); ims=[Image.open(f).convert('RGB').crop((x,y,x+w,y+h)).resize((w*k,h*k),Image.NEAREST) for f in sys.argv[7:]]
W=sum(i.width for i in ims)+8*(len(ims)-1) if ims[0].width<900 else ims[0].width; H=ims[0].height if ims[0].width<900 else sum(i.height for i in ims)+8*(len(ims)-1)
O=Image.new('RGB',(W,H),(255,0,255)); p=0
for i in ims:
    if ims[0].width<900: O.paste(i,(p,0)); p+=i.width+8
    else: O.paste(i,(0,p)); p+=i.height+8
O.save(o)
