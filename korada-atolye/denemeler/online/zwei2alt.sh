#!/bin/bash
# like zwei2.sh (pages y2, a2, server 8788, scripts with PAIR=2), the second page runs an older game: ROOT=<new game> ALT=<old game> zwei2alt.sh
S=/tmp/claude-0/s/501060920150/scratchpad
cd $S/stu
for d in y2 a2; do [ -d $d ] && echo STOP > $d/zz.js; done
sleep 0.6
for d in y2 a2; do [ -f $d/pid ] && kill $(cat $d/pid) 2>/dev/null; done
[ -f $S/net/sunucu2.pid ] && kill $(cat $S/net/sunucu2.pid) 2>/dev/null
sleep 0.4
K=$S/net/kayit2-$(date +%s)
mkdir -p $K
cd /home/user/EnesArslanTB/korada-sunucu
YONETICI=deneme-kodu-1234-abcd setsid nohup node yerel.mjs 8788 $K > $S/net/sunucu2.log 2>&1 &
echo $! > $S/net/sunucu2.pid
cd $S/stu
P="online=1&sunucu=ws://127.0.0.1:8788&q=low&tex=0.25&res=0.5&dil=tr"
./re.sh y2 "$P" 960 540 > /dev/null &
A=$!
ROOT=$ALT ./re.sh a2 "$P" 960 540 > /dev/null &
B=$!
wait $A $B
bash do.sh y2 gir 60 < in/net/gir.js | cut -c1-60 &
A=$!
{ echo "window.AD='Deneme Bora';"; cat in/net/gir.js; } | bash do.sh a2 gir 60 | cut -c1-60 &
B=$!
wait $A $B
cat y2/log.txt a2/log.txt
