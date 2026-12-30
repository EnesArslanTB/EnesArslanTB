import sys,os; from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/'; q=sys.argv[1:]; im=Image.new('RGB',(5*400,len(q)*462))
for r,p in enumerate(q):
    for i in range(5):
        f=f'{S}yk/{p}_k{i}.jpg'
        if os.path.exists(f): im.paste(Image.open(f).resize((400,462),Image.LANCZOS),(i*400,r*462))
im.save(S+'yk/baslar.jpg',quality=93)
