import sys,os; from PIL import Image  # dizi.py out width cols files...
o,w,c=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); f=[x for x in sys.argv[4:] if os.path.exists(x)]; I=[Image.open(x) for x in f]; h=int(w*I[0].height/I[0].width); im=Image.new('RGB',(w*c,h*((len(I)+c-1)//c)))
for i,q in enumerate(I): im.paste(q.convert('RGB').resize((w,h),Image.LANCZOS),((i%c)*w,(i//c)*h))
im.save(o,quality=92); print(im.size,len(I))
