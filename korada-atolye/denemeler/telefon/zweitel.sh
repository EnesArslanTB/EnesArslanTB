#!/bin/bash
# like zwei.sh, but the second player (page a) is on a phone: zweitel.sh [keep]
S=/tmp/claude-0/s/501060920150/scratchpad; cd $S/stu; for d in y a; do [ -d $d ] && { echo STOP > $d/zz.js; }; done; sleep 0.6; for d in y a; do [ -f $d/pid ] && kill $(cat $d/pid) 2>/dev/null; done
if [ "$1" != keep ]; then kill $(cat $S/net/sunucu.pid) 2>/dev/null; sleep 0.4; rm -rf $S/net/kayit; mkdir -p $S/net/kayit; [ -n "$YAS" ] && node -e 'const n=Date.now(); console.log(JSON.stringify([["ada",JSON.stringify({id:"deneme18",t0:n-1000*process.env.YAS,n:0,rot:n})]]))' > $S/net/kayit/ada-1.json; (cd /home/user/EnesArslanTB/korada-sunucu; YONETICI=deneme-kodu-1234-abcd setsid nohup node yerel.mjs 8787 $S/net/kayit > $S/net/sunucu.log 2>&1 & echo $! > $S/net/sunucu.pid); fi
P="online=1&sunucu=ws://127.0.0.1:8787&q=low&tex=0.25&res=0.5&dil=tr"; (./re.sh y "${PC:-$P}" ${BOY:-960 540} > /dev/null) & (ROOT=/home/user/EnesArslanTB/korada GPU=mali ./ret.sh a "${TEL:-$P}" 915 412 > /dev/null) & wait
(bash do.sh y gir 60 < in/net/gir.js | cut -c1-60) & ({ echo "window.AD='Deneme Bora';"; cat in/net/gir.js; } | bash do.sh a gir 60 | cut -c1-60) & wait; cat y/log.txt a/log.txt
