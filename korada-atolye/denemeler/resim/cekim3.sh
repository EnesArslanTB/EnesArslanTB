#!/bin/bash
# the promo pictures that show the castaway, made again with the new one. log: yk/lcekim3.txt
S=/tmp/claude-0/s/501060920150/scratchpad; L=$S/yk/lcekim3.txt; cd $S/stu; rm -f $S/yk/cekim3.tamam; : > $L; export ROOT=$S/regr/neu25son/korada
q() { echo "== $1 $(date -u +%T)" >> $L; timeout $3 bash do.sh ck $1 $3 < $2 >> $L 2>&1; }
bash re.sh ck "q=high&tex=1&res=1&dil=tr" 1280 720 >> $L 2>&1; for l in lib lib2 lib3 lib4; do q $l in/itch/$l.js 60; done
q n2 in/itch/n2.js 900; echo "window.OTO=[1920,1080,'son_otojir',6]; window.OTOL=[0]; return 1" > in/itch/otw.js; q otw in/itch/otw.js 20; q oto in/itch/oto.js 600
q f1 in/itch/f1.js 900; q f2 in/itch/f2.js 600; q son3 in/itch/son3.js 1200
echo "window.WH=[1920,1080]; window.ENV='son_env0'; window.NF=6; return 1" > in/itch/enw.js; q enw in/itch/enw.js 20; q env1 in/itch/env1.js 600; echo "tamam $(date -u +%T)" >> $L; echo tamam > $S/yk/cekim3.tamam
