#!/bin/bash
# pictures of the cloak in the game: pel.sh <first letters of the picture names> <columns>
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; rm -f $S/yk/$1*.jpg $S/yk/$1.tamam; sed -i "s/window.PLN='[a-z]*_'/window.PLN='$1_'/" $S/yk/plv.js
ROOT=$S/yk/oyun bash re.sh pl "q=high&tex=1&res=1&dil=tr" 420 532 | tail -n 1; for l in lib lib2 lib4; do bash do.sh pl $l 60 < in/itch/$l.js | tail -n 1; done; bash do.sh pl plv 20 < $S/yk/plv.js; timeout 170 bash do.sh pl pel1 160 < in/pel1.js
grep -n -i "error" $S/stu/pl/log.txt | cut -c1-200 | head -5; cd $S/yk; $S/bl/bin/python dizi.py $1.jpg 400 $2 $(ls $1_*.jpg | sort -t_ -k2 -n); echo tamam > $1.tamam
