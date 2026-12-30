#!/bin/bash
# heads of the castaway in the test game folder: bas.sh <prefix> [script]  -> yk/<prefix>_k0..4.jpg, joined in yk/baslar.jpg under the old ones
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; rm -f $S/yk/bas.tamam; [ -d yk0 ] && echo STOP > yk0/zz.js; ROOT=${R:-$S/yk/oyun} timeout 60 bash re.sh yk1 "q=high&tex=1&res=1&dil=tr" 760 1000 > /dev/null 2>&1
for l in lib lib2; do timeout 20 bash do.sh yk1 $l 18 < in/itch/$l.js > /dev/null; done; echo "window.YKN='$1'; return 1" > in/ykn_t.js; timeout 10 bash do.sh yk1 nn 8 < in/ykn_t.js > /dev/null; timeout 100 bash do.sh yk1 k3 90 < in/${2:-yk3}.js; $S/bl/bin/python $S/yk/basbir.py e $1; echo tamam > $S/yk/bas.tamam
