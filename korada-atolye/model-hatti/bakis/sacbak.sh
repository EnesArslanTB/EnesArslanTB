#!/bin/bash
# bak.sh <name> : fresh page with the test game, the head from eight sides, sheets with the old hair above and the new one below
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; ROOT=$S/yk/oyun timeout 60 bash re.sh sc "q=high&tex=1&res=1&dil=tr" 640 640 > /dev/null 2>&1
for f in lib lib2 lib4; do timeout 30 bash do.sh sc $f 25 < in/itch/$f.js > /dev/null 2>&1; done
(echo "window.KAN='$1_';"; cat in/bas.js) > in/_b1.js; timeout 110 bash do.sh sc b1 100 < in/_b1.js | tail -c 200
cd $S/yk; $S/bl/bin/python - "$1" <<'E2'
import sys; from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/yk/'; n=sys.argv[1]
for k,ix in enumerate(((0,1,3,5),(2,4,6,7))):
    W=Image.new('RGB',(4*600,2*646))
    for j,i in enumerate(ix):
        for r,p in enumerate(('be_','%s_'%n)):
            im=Image.open(S+f'{p}{i}.jpg').convert('RGB'); w,h=im.size; c=im.crop((0,int(h*.02),w,h)).resize((600,646),Image.LANCZOS); W.paste(c,(j*600,r*646))
    W.save(S+f'{n}_s{k}.jpg',quality=90)
E2
